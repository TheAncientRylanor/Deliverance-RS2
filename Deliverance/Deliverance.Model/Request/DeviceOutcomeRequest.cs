using Deliverance.Model.Enums;

namespace Deliverance.Model.Request
{
    public class DeviceOutcomeRequest
    {
        public ReportOutcomeEnum Outcome { get; set; }

        public string? Reason { get; set; }
    }
}
