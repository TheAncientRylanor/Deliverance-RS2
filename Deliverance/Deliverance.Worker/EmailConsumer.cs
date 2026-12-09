using Deliverance.Model.RabbitMessages;
using Deliverance.Services.Messaging;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using RabbitMQ.Client;

namespace Deliverance.Worker
{
    public class EmailConsumer : RabbitMqConsumer<PasswordResetEmailMessage>
    {
        private readonly SmtpSettings _smtpSettings;

        public EmailConsumer(RabbitMqConnectionProvider connectionProvider, IServiceScopeFactory scopeFactory,
            IHostApplicationLifetime lifetime, SmtpSettings smtpSettings, ILogger<EmailConsumer> logger)
            : base(connectionProvider, scopeFactory, lifetime, logger)
        {
            _smtpSettings = smtpSettings;
        }

        protected override string Name => "Email consumer";
        protected override string QueueName => RabbitMqConstants.EmailQueue;
        protected override string FailedQueueName => RabbitMqConstants.EmailFailedQueue;
        protected override bool ShouldLogBody => false;

        protected override Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
            => RabbitMqTopology.DeclareEmailAsync(channel, cancellationToken);

        protected override string Describe(PasswordResetEmailMessage message)
            => $"password reset email for {message.Username}";

        protected override async Task ProcessAsync(PasswordResetEmailMessage message, CancellationToken cancellationToken)
        {
            var email = new MimeMessage();
            email.From.Add(new MailboxAddress(_smtpSettings.FromName, _smtpSettings.FromAddress));
            email.To.Add(new MailboxAddress(message.Username, message.Email));
            email.Subject = "Your Deliverance password reset code";
            email.Body = new BodyBuilder
            {
                TextBody =
                    $"Hi {message.Username},\n\n" +
                    $"Your password reset code is {message.Code}.\n" +
                    $"Enter it in the Deliverance app within {message.ExpiresInMinutes} minutes to set a new password.\n\n" +
                    "If you didn't ask to reset your password, you can ignore this email. Your password stays the same.",
                HtmlBody =
                    $"<p>Hi {System.Net.WebUtility.HtmlEncode(message.Username)},</p>" +
                    $"<p>Your password reset code is:</p>" +
                    $"<p style=\"font-size:28px;font-weight:bold;letter-spacing:6px\">{message.Code}</p>" +
                    $"<p>Enter it in the Deliverance app within {message.ExpiresInMinutes} minutes to set a new password.</p>" +
                    "<p>If you didn't ask to reset your password, you can ignore this email. Your password stays the same.</p>",
            }.ToMessageBody();

            using var client = new SmtpClient();
            await client.ConnectAsync(_smtpSettings.Host, _smtpSettings.Port, SecureSocketOptions.Auto, cancellationToken);
            if (!string.IsNullOrEmpty(_smtpSettings.UserName))
            {
                await client.AuthenticateAsync(_smtpSettings.UserName, _smtpSettings.Password ?? string.Empty, cancellationToken);
            }
            await client.SendAsync(new SmtpSendRequest(email), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
    }
}
