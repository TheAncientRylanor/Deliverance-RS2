namespace Deliverance.Model.Responses
{
    public class OccurrenceResponse
    {
        public int Id { get; set; }
        public string Question { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
