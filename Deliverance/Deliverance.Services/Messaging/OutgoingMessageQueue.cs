using Deliverance.Model.RabbitMessages;
using System.Text.Json;
using System.Threading.Channels;

namespace Deliverance.Services.Messaging
{
    public sealed record OutgoingMessage(string Exchange, string RoutingKey, byte[] Body, string Description);

    public sealed class OutgoingMessageQueue : IReportEventPublisher, IEmailPublisher
    {
        private readonly Channel<OutgoingMessage> _channel = Channel.CreateUnbounded<OutgoingMessage>(
            new UnboundedChannelOptions { SingleReader = true });

        public ChannelReader<OutgoingMessage> Reader => _channel.Reader;

        public Task PublishAsync(ReportChangedMessage message)
            => EnqueueAsync(new OutgoingMessage(
                RabbitMqConstants.ReportEventsExchange,
                string.Empty,
                JsonSerializer.SerializeToUtf8Bytes(message),
                $"{message.Type} event for report {message.ReportId}"));

        public Task PublishPasswordResetAsync(PasswordResetEmailMessage message)
            => EnqueueAsync(new OutgoingMessage(
                string.Empty,
                RabbitMqConstants.EmailQueue,
                JsonSerializer.SerializeToUtf8Bytes(message),
                $"password reset email for {message.Username}"));

        private Task EnqueueAsync(OutgoingMessage message)
        {
            if (!_channel.Writer.TryWrite(message))
            {
                throw new InvalidOperationException("The outgoing message queue is closed because the app is shutting down.");
            }
            return Task.CompletedTask;
        }

        public void Complete() => _channel.Writer.TryComplete();
    }
}
