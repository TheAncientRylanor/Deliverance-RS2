namespace Deliverance.Model.Responses
{
    public class RecommendationTrainingResponse
    {
        public DateTime? TrainedAt { get; set; }
        public int? Rows { get; set; }
        public int? TrainRows { get; set; }
        public int? TestRows { get; set; }
        public DateTime? TestFrom { get; set; }
        public double? MicroAccuracy { get; set; }
        public double? MacroAccuracy { get; set; }
        public double? LogLoss { get; set; }
        public bool NotEnoughHistory { get; set; }
    }
}