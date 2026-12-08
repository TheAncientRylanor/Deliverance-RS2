using Deliverance.Model.Enums;
using Deliverance.Model.Exceptions;
using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Services.Database;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Deliverance.Services.ReportStateMachine;

public class BaseReportState
{
    public BaseReportState(DeliveranceDbContext dbContext, IMapper mapper, IServiceProvider serviceProvider)
    {
        DbContext = dbContext;
        Mapper = mapper;
        ServiceProvider = serviceProvider;
    }

    protected DeliveranceDbContext DbContext { get; }
    protected IMapper Mapper { get; }
    protected IServiceProvider ServiceProvider { get; }

    public virtual Task<ReportResponse> UpdateAsync(int id, ReportUpdateRequest request, Guid userId)
        => throw new BusinessException("This report can't be edited anymore.");

    public virtual Task<ReportResponse> SeenAsync(int id, Guid adminId, bool isAdmin = false)
        => throw new BusinessException("Only a sent report that no admin has seen yet can be marked as seen.");

    public virtual Task<ReportResponse> ClearAsync(int id, ReportClearRequest request, Guid adminId, bool isAdmin = false)
        => throw new BusinessException("Only a report an admin has seen can be cleared.");

    public virtual Task<ReportResponse> SetDeviceOutcomeAsync(int id, int deviceId, DeviceOutcomeRequest request, Guid adminId, bool isAdmin = false)
        => throw new BusinessException("A device outcome can only be recorded on a report an admin has seen and not cleared yet.");

    public virtual Task DeleteAsync(int id)
        => throw new BusinessException("Only draft reports can be deleted. This report has already been sent.");

    public BaseReportState GetReportState(string stateName) => stateName switch
    {
        nameof(DraftReportState) => ServiceProvider.GetRequiredService<DraftReportState>(),
        nameof(UnseenReportState) => ServiceProvider.GetRequiredService<UnseenReportState>(),
        nameof(SeenReportState) => ServiceProvider.GetRequiredService<SeenReportState>(),
        nameof(ClearedReportState) => ServiceProvider.GetRequiredService<ClearedReportState>(),
        _ => throw new InvalidOperationException($"Unknown report state: {stateName}"),
    };

    protected async Task<Report> LoadReportAsync(int id)
        => await DbContext.Reports
               .Include(x => x.OfficeReports)
                   .ThenInclude(x => x.DeviceReports)
                   .ThenInclude(x => x.Device)
               .Include(x => x.ReportOccurrences)
                   .ThenInclude(x => x.Occurrence)
               .FirstOrDefaultAsync(x => x.Id == id)
           ?? throw new NotFoundException($"Report with id {id} was not found.");

    protected Task<string?> GetUsernameAsync(Guid userId)
        => DbContext.Users
            .Where(x => x.UUID == userId)
            .Select(x => x.Username)
            .FirstOrDefaultAsync();

    protected static void AddStatusChange(Report entity, string? fromStatus, string? toStatus, Guid userId,
        DateTime changedAt, string? reason = null, ReportOutcomeEnum? outcome = null, int? deviceId = null)
    {
        entity.StatusChanges.Add(new ReportStatusChange
        {
            ReportId = entity.Id,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            DeviceId = deviceId,
            Outcome = outcome,
            ChangedByUserUUID = userId,
            ChangedAt = changedAt,
            Reason = reason,
        });
    }

    protected static string? CleanText(string? text)
        => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    protected async Task<ReportResponse> ApplyUpdateAsync(int id, ReportUpdateRequest request, string status, Guid userId)
    {
        var entity = await LoadReportAsync(id);
        var previousStatus = entity.Status;
        Mapper.Map(request, entity);

        CollectionSync.Sync(
            entity.OfficeReports,
            request.OfficeReports,
            officeReport => officeReport.OfficeId.ToString(),
            officeReportRequest => officeReportRequest.OfficeId.ToString(),
            officeReportRequest => new OfficeReport
            {
                ReportId = entity.Id,
                OfficeId = officeReportRequest.OfficeId,
                NumReportedDevices = officeReportRequest.DeviceReports.Count,
                DeviceReports = officeReportRequest.DeviceReports
                    .Select(deviceReportRequest => new DeviceReport
                    {
                        Occurrence = deviceReportRequest.Occurrence,
                        Detail = deviceReportRequest.Detail,
                        DeviceId = deviceReportRequest.DeviceId,
                    })
                    .ToList(),
            },
            (existingOfficeReport, officeReportRequest) =>
            {
                existingOfficeReport.NumReportedDevices = officeReportRequest.DeviceReports.Count;

                CollectionSync.Sync(
                    existingOfficeReport.DeviceReports,
                    officeReportRequest.DeviceReports,
                    deviceReport => deviceReport.DeviceId.ToString(),
                    deviceReportRequest => deviceReportRequest.DeviceId.ToString(),
                    deviceReportRequest => new DeviceReport
                    {
                        OfficeReportId = existingOfficeReport.Id,
                        Occurrence = deviceReportRequest.Occurrence,
                        Detail = deviceReportRequest.Detail,
                        DeviceId = deviceReportRequest.DeviceId,
                    },
                    (existingDeviceReport, deviceReportRequest) =>
                    {
                        existingDeviceReport.Occurrence = deviceReportRequest.Occurrence;
                        existingDeviceReport.Detail = deviceReportRequest.Detail;
                    });
            });

        CollectionSync.Sync(
            entity.ReportOccurrences,
            request.ReportOccurrences.Where(answer => answer.Answer != null),
            reportOccurrence => reportOccurrence.OccurrenceId.ToString(),
            answer => answer.OccurrenceId.ToString(),
            answer => new ReportOccurrence
            {
                ReportId = entity.Id,
                OccurrenceId = answer.OccurrenceId,
                Answer = answer.Answer!.Value,
            },
            (existingAnswer, answer) => existingAnswer.Answer = answer.Answer!.Value);

        entity.Status = status;
        if (previousStatus != status)
        {
            AddStatusChange(entity, previousStatus, status, userId, DateTime.UtcNow);
        }
        await DbContext.SaveChangesAsync();
        return Mapper.Map<ReportResponse>(entity);
    }
}
