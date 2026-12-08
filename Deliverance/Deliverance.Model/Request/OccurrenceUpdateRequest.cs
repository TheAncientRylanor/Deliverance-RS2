namespace Deliverance.Model.Request
{
    public class OccurrenceUpdateRequest
    {
        public string Question { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
