using RabbitMQ.Client;

namespace Deliverance.Services.Messaging
{
    public static class RabbitMqTopology
    {
        public static async Task DeclareReportEventsAsync(IChannel channel, CancellationToken cancellationToken)
        {
            await channel.ExchangeDeclareAsync(RabbitMqConstants.ReportEventsExchange, ExchangeType.Fanout,
                durable: true, cancellationToken: cancellationToken);
            await channel.QueueDeclareAsync(RabbitMqConstants.ReportStatisticsQueue, durable: true, exclusive: false,
                autoDelete: false, cancellationToken: cancellationToken);
            await channel.QueueBindAsync(RabbitMqConstants.ReportStatisticsQueue, RabbitMqConstants.ReportEventsExchange,
                routingKey: string.Empty, cancellationToken: cancellationToken);
            await channel.QueueDeclareAsync(RabbitMqConstants.ReportStatisticsFailedQueue, durable: true, exclusive: false,
                autoDelete: false, cancellationToken: cancellationToken);
        }

        public static async Task DeclareEmailAsync(IChannel channel, CancellationToken cancellationToken)
        {
            await channel.QueueDeclareAsync(RabbitMqConstants.EmailQueue, durable: true, exclusive: false,
                autoDelete: false, cancellationToken: cancellationToken);
            await channel.QueueDeclareAsync(RabbitMqConstants.EmailFailedQueue, durable: true, exclusive: false,
                autoDelete: false, cancellationToken: cancellationToken);
        }
    }
}
