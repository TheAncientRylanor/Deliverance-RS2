using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deliverance.WebAPI.Controllers
{
    public class OfficeController : BaseCRUDController<OfficeResponse, OfficeSearchObject,
        OfficeInsertRequest, OfficeUpdateRequest, IOfficeService>
    {
        public OfficeController(IOfficeService officeService) : base(officeService)
        {

        }

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<ActionResult<OfficeResponse>> Create([FromBody] OfficeInsertRequest request)
            => base.Create(request);

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<ActionResult<OfficeResponse>> Update(int id, [FromBody] OfficeUpdateRequest request)
            => base.Update(id, request);

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<IActionResult> Delete(int id)
            => base.Delete(id);

        [HttpGet("FromReport")]
        public async Task<ActionResult<OfficeResponse>> GetFromReport([FromQuery] int id, [FromQuery] int officeReportId)
        {
            var userId = User.GetUserId();
            var result = await _service.GetFromReport(officeReportId, id, userId, User.IsAdmin());
            return result;
        }
    }
}
