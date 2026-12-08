namespace Deliverance.Model.RabbitMessages;

public class PasswordResetEmailMessage
{
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int ExpiresInMinutes { get; set; }
}
