namespace Deliverance.Model.SearchObjects
{
    public class OccurrenceSearchObject : BaseSearchObject
    {
        public string? Question { get; set; }
        public bool IncludeRetired { get; set; }
    }
}
