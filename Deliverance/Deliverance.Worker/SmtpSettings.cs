using Deliverance.Services.Configuration;

namespace Deliverance.Worker
{
    public sealed class SmtpSettings
    {
        public required string Host { get; init; }
        public required int Port { get; init; }
        public required string FromAddress { get; init; }
        public string FromName { get; init; } = "Deliverance";
        public string? UserName { get; init; }
        public string? Password { get; init; }

        public static SmtpSettings Load(IConfiguration configuration) => new()
        {
            Host = configuration.GetRequired("SMTP_HOST"),
            Port = configuration.GetRequiredInt("SMTP_PORT"),
            FromAddress = configuration.GetRequired("SMTP_FROM_ADDRESS"),
            UserName = configuration["SMTP_USERNAME"],
            Password = configuration["SMTP_PASSWORD"],
        };
    }
}
