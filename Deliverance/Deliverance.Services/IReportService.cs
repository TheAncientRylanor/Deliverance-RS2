using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;

namespace Deliverance.Services
{
    public interface IReportService :
        IBaseCRUDService<ReportResponse, ReportSearchObject, ReportInsertRequest, ReportUpdateRequest>
    {
        Task<ReportResponse> SeenAsync(int id, Guid userId, bool isAdmin = false);
        Task<ReportResponse> ClearAsync(int id, ReportClearRequest request, Guid userId, bool isAdmin = false);
        Task<ReportResponse> SetDeviceOutcomeAsync(int id, int deviceId, DeviceOutcomeRequest request, Guid userId, bool isAdmin = false);

    }
}
