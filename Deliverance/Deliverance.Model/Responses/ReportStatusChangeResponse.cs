using Deliverance.Model.Enums;

namespace Deliverance.Model.Responses
{
    public class ReportStatusChangeResponse
    {
        public int Id { get; set; }
        public string? FromStatus { get; set; }
        public string? ToStatus { get; set; }
        public int? DeviceId { get; set; }
        public string? DeviceName { get; set; }
        public ReportOutcomeEnum? Outcome { get; set; }
        public string? ChangedBy { get; set; }
        public DateTime ChangedAt { get; set; }
        public string? Reason { get; set; }
    }
}
