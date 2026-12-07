using Deliverance.Model.Enums;

namespace Deliverance.Model.Responses
{
    public class ChatBotStatusResponse
    {
        public ChatBotStatusEnum Status { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
