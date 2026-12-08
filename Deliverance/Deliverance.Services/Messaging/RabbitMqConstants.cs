namespace Deliverance.Services.Messaging
{
    public static class RabbitMqConstants
    {
        public const string ReportEventsExchange = "report-events";
        public const string ReportStatisticsQueue = "report-statistics-queue";
        public const string ReportStatisticsFailedQueue = "report-statistics-failed";
        public const string EmailQueue = "email-queue";
        public const string EmailFailedQueue = "email-failed";
    }
}
