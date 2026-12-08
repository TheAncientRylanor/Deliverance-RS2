using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deliverance.WebAPI.Controllers
{
    public class ReportController : BaseCRUDController<ReportResponse, ReportSearchObject,
        ReportInsertRequest, ReportUpdateRequest, IReportService>
    {
        public ReportController(IReportService reportService) : base(reportService)
        {
        }

        [HttpPut("Seen/{id}")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<ActionResult<ReportResponse>> Seen(int id)
        {
            var userId = User.GetUserId();
            var result = await _service.SeenAsync(id, userId, User.IsAdmin());
            return result;
        }

        [HttpPut("Clear/{id}")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<ActionResult<ReportResponse>> Clear(int id, [FromBody] ReportClearRequest request)
        {
            var userId = User.GetUserId();
            var result = await _service.ClearAsync(id, request, userId, User.IsAdmin());
            return result;
        }

        [HttpPut("{id}/DeviceOutcome/{deviceId}")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<ActionResult<ReportResponse>> SetDeviceOutcome(int id, int deviceId, [FromBody] DeviceOutcomeRequest request)
        {
            var userId = User.GetUserId();
            var result = await _service.SetDeviceOutcomeAsync(id, deviceId, request, userId, User.IsAdmin());
            return result;
        }
    }
}
