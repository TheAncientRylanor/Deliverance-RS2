using Deliverance.Services.Messaging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Deliverance.Worker
{
    public abstract class RabbitMqConsumer<TMessage> : BackgroundService where TMessage : class
    {
        private const int MaxLoggedBodyLength = 1000;

        private readonly RabbitMqConnectionProvider _connectionProvider;
        private readonly IHostApplicationLifetime _lifetime;
        private IChannel? _channel;

        protected RabbitMqConsumer(RabbitMqConnectionProvider connectionProvider, IServiceScopeFactory scopeFactory,
            IHostApplicationLifetime lifetime, ILogger logger)
        {
            _connectionProvider = connectionProvider;
            _lifetime = lifetime;
            ScopeFactory = scopeFactory;
            Logger = logger;
        }

        protected IServiceScopeFactory ScopeFactory { get; }
        protected ILogger Logger { get; }

        protected abstract string Name { get; }
        protected abstract string QueueName { get; }
        protected abstract string FailedQueueName { get; }
        protected abstract Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken);
        protected abstract Task ProcessAsync(TMessage message, CancellationToken cancellationToken);
        protected abstract string Describe(TMessage message);

        protected virtual bool ShouldLogBody => true;

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                await RetryBackoff.ExecuteAsync(
                    () => StartConsumingAsync(stoppingToken),
                    (ex, attempt, delay) => Logger.LogWarning(ex,
                        "{Name} could not start (attempt {Attempt} of {MaxAttempts}), retrying in {Delay}s",
                        Name, attempt, RetryBackoff.MaxAttempts, delay.TotalSeconds),
                    stoppingToken);
                Logger.LogInformation("{Name} is consuming {Queue}", Name, QueueName);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                Logger.LogInformation("{Name} stopped before it started consuming", Name);
            }
            catch (Exception ex)
            {
                Logger.LogCritical(ex,
                    "{Name} could not start after {MaxAttempts} attempts. Stopping so the container restarts the worker.",
                    Name, RetryBackoff.MaxAttempts);
                Environment.ExitCode = 1;
                _lifetime.StopApplication();
            }
        }

        private async Task StartConsumingAsync(CancellationToken stoppingToken)
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
            }
            var connection = await _connectionProvider.GetConnectionAsync(stoppingToken);
            var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
            _channel = channel;
            channel.ChannelShutdownAsync += (_, args) =>
            {
                if (args.Initiator == ShutdownInitiator.Application)
                {
                    Logger.LogInformation("{Name} channel closed by the app", Name);
                }
                else
                {
                    Logger.LogWarning(args.Exception,
                        "{Name} channel closed ({Initiator}, {ReplyCode} {ReplyText}). It reopens if the connection recovers.",
                        Name, args.Initiator, args.ReplyCode, args.ReplyText);
                }
                return Task.CompletedTask;
            };
            channel.CallbackExceptionAsync += (_, args) =>
            {
                Logger.LogError(args.Exception, "Error in a {Name} channel callback", Name);
                return Task.CompletedTask;
            };

            await DeclareTopologyAsync(channel, stoppingToken);
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += async (_, eventArgs) =>
            {
                try
                {
                    await HandleAsync(channel, eventArgs, stoppingToken);
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex, "{Name}: unexpected error handling message {DeliveryTag}. Body: {Body}",
                        Name, eventArgs.DeliveryTag, BodyForLog(eventArgs.Body));
                }
            };

            await channel.BasicConsumeAsync(QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        }

        private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs eventArgs, CancellationToken stoppingToken)
        {
            TMessage? message = null;
            JsonException? readError = null;
            try
            {
                message = JsonSerializer.Deserialize<TMessage>(eventArgs.Body.Span);
            }
            catch (JsonException ex)
            {
                readError = ex;
            }

            if (message is null)
            {
                Logger.LogError(readError, "{Name}: message {DeliveryTag} can't be read, moving it to {FailedQueue}. Body: {Body}",
                    Name, eventArgs.DeliveryTag, FailedQueueName, BodyForLog(eventArgs.Body));
                await MoveToFailedQueueAsync(channel, eventArgs);
                return;
            }

            var description = Describe(message);
            try
            {
                await RetryBackoff.ExecuteAsync(
                    () => ProcessAsync(message, stoppingToken),
                    (ex, attempt, delay) => Logger.LogWarning(ex,
                        "{Name}: {Description} failed (attempt {Attempt} of {MaxAttempts}, redelivered: {Redelivered}), retrying in {Delay}s",
                        Name, description, attempt, RetryBackoff.MaxAttempts, eventArgs.Redelivered, delay.TotalSeconds),
                    stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                Logger.LogInformation("{Name}: stopping during {Description}; the message goes back on the queue", Name, description);
                await RequeueAsync(channel, eventArgs);
                return;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "{Name}: gave up on {Description} after {MaxAttempts} attempts, moving it to {FailedQueue}. Body: {Body}",
                    Name, description, RetryBackoff.MaxAttempts, FailedQueueName, BodyForLog(eventArgs.Body));
                await MoveToFailedQueueAsync(channel, eventArgs);
                return;
            }

            await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
            Logger.LogInformation("{Name}: done with {Description}", Name, description);
        }

        private async Task MoveToFailedQueueAsync(IChannel channel, BasicDeliverEventArgs eventArgs)
        {
            try
            {
                await channel.BasicPublishAsync(
                    exchange: string.Empty,
                    routingKey: FailedQueueName,
                    mandatory: false,
                    basicProperties: new BasicProperties { Persistent = true },
                    body: eventArgs.Body);
                await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "{Name}: could not move message {DeliveryTag} to {FailedQueue}; it goes back on {Queue}",
                    Name, eventArgs.DeliveryTag, FailedQueueName, QueueName);
                await RequeueAsync(channel, eventArgs);
            }
        }

        private async Task RequeueAsync(IChannel channel, BasicDeliverEventArgs eventArgs)
        {
            try
            {
                await channel.BasicNackAsync(eventArgs.DeliveryTag, multiple: false, requeue: true);
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "{Name}: could not requeue message {DeliveryTag}; RabbitMQ requeues it when the channel closes",
                    Name, eventArgs.DeliveryTag);
            }
        }

        private string BodyForLog(ReadOnlyMemory<byte> body)
        {
            if (!ShouldLogBody)
            {
                return "(hidden)";
            }
            var text = Encoding.UTF8.GetString(body.Span);
            return text.Length <= MaxLoggedBodyLength ? text : text[..MaxLoggedBodyLength] + "...";
        }

        public override void Dispose()
        {
            _channel?.Dispose();
            base.Dispose();
        }
    }
}
