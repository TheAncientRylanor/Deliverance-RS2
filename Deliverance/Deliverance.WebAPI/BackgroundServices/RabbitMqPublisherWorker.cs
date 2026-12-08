using Deliverance.Services.Messaging;

namespace Deliverance.WebAPI.BackgroundServices
{
    public class RabbitMqPublisherWorker : BackgroundService
    {
        private readonly OutgoingMessageQueue _queue;
        private readonly RabbitMqMessageSender _sender;
        private readonly ILogger<RabbitMqPublisherWorker> _logger;

        public RabbitMqPublisherWorker(OutgoingMessageQueue queue, RabbitMqMessageSender sender,
            ILogger<RabbitMqPublisherWorker> logger)
        {
            _queue = queue;
            _sender = sender;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("RabbitMQ publisher started");
            try
            {
                await foreach (var message in _queue.Reader.ReadAllAsync(stoppingToken))
                {
                    await _sender.SendWithRetryAsync(message, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                var left = _queue.Reader.CanCount ? _queue.Reader.Count : 0;
                if (left > 0)
                {
                    _logger.LogWarning("RabbitMQ publisher stopped with {Count} unsent message(s)", left);
                }
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "RabbitMQ publisher stopped unexpectedly. Events and emails won't be sent until the API restarts.");
            }
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _queue.Complete();
            return base.StopAsync(cancellationToken);
        }
    }
}
