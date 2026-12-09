using Deliverance.Model.Enums;
using Deliverance.Model.RabbitMessages;
using Deliverance.Services.Database;
using Deliverance.Services.Messaging;
using Deliverance.Services.ReportStateMachine;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

namespace Deliverance.Worker
{
    public class ReportStatisticsConsumer : RabbitMqConsumer<ReportChangedMessage>
    {
        public ReportStatisticsConsumer(RabbitMqConnectionProvider connectionProvider, IServiceScopeFactory scopeFactory,
            IHostApplicationLifetime lifetime, ILogger<ReportStatisticsConsumer> logger)
            : base(connectionProvider, scopeFactory, lifetime, logger)
        {
        }

        protected override string Name => "Report statistics consumer";
        protected override string QueueName => RabbitMqConstants.ReportStatisticsQueue;
        protected override string FailedQueueName => RabbitMqConstants.ReportStatisticsFailedQueue;

        protected override Task DeclareTopologyAsync(IChannel channel, CancellationToken cancellationToken)
            => RabbitMqTopology.DeclareReportEventsAsync(channel, cancellationToken);

        protected override string Describe(ReportChangedMessage message)
            => $"statistics for report {message.ReportId} ({message.Type})";

        protected override async Task ProcessAsync(ReportChangedMessage message, CancellationToken cancellationToken)
        {
            using var scope = ScopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DeliveranceDbContext>();

            var existingRows = await dbContext.ReportStatistics
                .Where(x => x.ReportId == message.ReportId)
                .ToListAsync(cancellationToken);
            dbContext.ReportStatistics.RemoveRange(existingRows);

            if (message.Type != ChangeType.Removed)
            {
                var report = await dbContext.Reports
                    .Include(x => x.OfficeReports)
                        .ThenInclude(x => x.DeviceReports)
                    .FirstOrDefaultAsync(x => x.Id == message.ReportId, cancellationToken);

                if (report != null && report.Status != nameof(DraftReportState))
                {
                    foreach (var officeReport in report.OfficeReports)
                    {
                        foreach (var deviceReport in officeReport.DeviceReports)
                        {
                            dbContext.ReportStatistics.Add(new ReportStatistics
                            {
                                ReportId = report.Id,
                                OfficeReportId = officeReport.Id,
                                OfficeId = officeReport.OfficeId,
                                DeviceId = deviceReport.DeviceId,
                                DateReported = report.DateReported,
                                UserId = report.UserUUID,
                            });
                        }
                    }
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
