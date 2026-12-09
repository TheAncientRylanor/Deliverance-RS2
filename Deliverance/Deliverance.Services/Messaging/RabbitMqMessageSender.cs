using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace Deliverance.Services.Messaging
{
    public sealed class RabbitMqMessageSender : IAsyncDisposable
    {
        private readonly RabbitMqConnectionProvider _connectionProvider;
        private readonly ILogger<RabbitMqMessageSender> _logger;
        private readonly SemaphoreSlim _channelLock = new(1, 1);
        private IChannel? _channel;

        public RabbitMqMessageSender(RabbitMqConnectionProvider connectionProvider, ILogger<RabbitMqMessageSender> logger)
        {
            _connectionProvider = connectionProvider;
            _logger = logger;
        }

        public async Task SendWithRetryAsync(OutgoingMessage message, CancellationToken cancellationToken)
        {
            try
            {
                await RetryBackoff.ExecuteAsync(
                    () => SendOnceAsync(message, cancellationToken),
                    (ex, attempt, delay) => _logger.LogWarning(ex,
                        "Publishing {Description} failed (attempt {Attempt} of {MaxAttempts}), retrying in {Delay}s",
                        message.Description, attempt, RetryBackoff.MaxAttempts, delay.TotalSeconds),
                    cancellationToken);
                _logger.LogInformation("Published {Description}", message.Description);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Gave up publishing {Description} after {MaxAttempts} attempts.",
                    message.Description, RetryBackoff.MaxAttempts);
            }
        }

        private async Task SendOnceAsync(OutgoingMessage message, CancellationToken cancellationToken)
        {
            await _channelLock.WaitAsync(cancellationToken);
            try
            {
                if (_channel is null || _channel.IsClosed)
                {
                    if (_channel is not null)
                    {
                        await _channel.DisposeAsync();
                    }
                    var connection = await _connectionProvider.GetConnectionAsync(cancellationToken);
                    _channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
                    await RabbitMqTopology.DeclareReportEventsAsync(_channel, cancellationToken);
                    await RabbitMqTopology.DeclareEmailAsync(_channel, cancellationToken);
                }

                await _channel.BasicPublishAsync(
                    exchange: message.Exchange,
                    routingKey: message.RoutingKey,
                    mandatory: false,
                    basicProperties: new BasicProperties { Persistent = true },
                    body: message.Body,
                    cancellationToken: cancellationToken);
            }
            finally
            {
                _channelLock.Release();
            }
        }

        public async ValueTask DisposeAsync()
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
            }
            _channelLock.Dispose();
        }
    }
}
