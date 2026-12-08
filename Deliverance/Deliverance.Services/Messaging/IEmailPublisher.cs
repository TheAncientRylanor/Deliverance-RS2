using Deliverance.Model.RabbitMessages;

namespace Deliverance.Services.Messaging
{
    public interface IEmailPublisher
    {
        Task PublishPasswordResetAsync(PasswordResetEmailMessage message);
    }
}
