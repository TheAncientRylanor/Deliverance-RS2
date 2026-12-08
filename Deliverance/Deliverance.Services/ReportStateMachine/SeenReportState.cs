using Deliverance.Model.Exceptions;
using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Services.Database;
using MapsterMapper;

namespace Deliverance.Services.ReportStateMachine;

public class SeenReportState : BaseReportState
{
    public SeenReportState(DeliveranceDbContext dbContext, IMapper mapper, IServiceProvider serviceProvider)
        : base(dbContext, mapper, serviceProvider)
    {
    }

    public override Task<ReportResponse> UpdateAsync(int id, ReportUpdateRequest request, Guid userId)
        => throw new BusinessException("This report has already been seen by an admin and can't be edited.");

    public override async Task<ReportResponse> ClearAsync(int id, ReportClearRequest request, Guid adminId, bool isAdmin = false)
    {
        if (!isAdmin)
        {
            throw new ForbiddenException("Only an admin can clear a report.");
        }
        var entity = await LoadReportAsync(id);
        var clearedAt = DateTime.UtcNow;
        var comment = CleanText(request.Comment);
        entity.Comment = comment;
        if (request.IssueType != null)
        {
            entity.IssueType = request.IssueType;
        }
        entity.Status = nameof(ClearedReportState);
        entity.Outcome = request.Outcome;
        entity.DateCleared = clearedAt;
        entity.ReportClearedBy = await GetUsernameAsync(adminId);

        foreach (var deviceReport in entity.OfficeReports.SelectMany(x => x.DeviceReports).Where(x => x.Outcome == null))
        {
            deviceReport.Outcome = request.Outcome;
            deviceReport.OutcomeReason = comment;
            deviceReport.OutcomeAt = clearedAt;
            deviceReport.OutcomeByUserUUID = adminId;
        }

        AddStatusChange(entity, nameof(SeenReportState), nameof(ClearedReportState), adminId, clearedAt,
            reason: comment, outcome: request.Outcome);
        await DbContext.SaveChangesAsync();
        return Mapper.Map<ReportResponse>(entity);
    }

    public override async Task<ReportResponse> SetDeviceOutcomeAsync(int id, int deviceId, DeviceOutcomeRequest request, Guid adminId, bool isAdmin = false)
    {
        if (!isAdmin)
        {
            throw new ForbiddenException("Only an admin can record a device outcome.");
        }
        var entity = await LoadReportAsync(id);
        var deviceReport = entity.OfficeReports
            .SelectMany(x => x.DeviceReports)
            .FirstOrDefault(x => x.DeviceId == deviceId)
            ?? throw new NotFoundException("This device is not part of the report.");

        var changedAt = DateTime.UtcNow;
        var reason = CleanText(request.Reason);
        deviceReport.Outcome = request.Outcome;
        deviceReport.OutcomeReason = reason;
        deviceReport.OutcomeAt = changedAt;
        deviceReport.OutcomeByUserUUID = adminId;

        AddStatusChange(entity, null, null, adminId, changedAt,
            reason: reason, outcome: request.Outcome, deviceId: deviceId);
        await DbContext.SaveChangesAsync();
        return Mapper.Map<ReportResponse>(entity);
    }
}
