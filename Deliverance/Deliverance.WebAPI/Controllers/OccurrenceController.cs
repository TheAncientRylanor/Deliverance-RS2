using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deliverance.WebAPI.Controllers
{
    public class OccurrenceController : BaseCRUDController<OccurrenceResponse, OccurrenceSearchObject,
        OccurrenceInsertRequest, OccurrenceUpdateRequest, IOccurrenceService>
    {
        public OccurrenceController(IOccurrenceService occurrenceService) : base(occurrenceService)
        {
        }

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<ActionResult<OccurrenceResponse>> Create([FromBody] OccurrenceInsertRequest request)
            => base.Create(request);

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<ActionResult<OccurrenceResponse>> Update(int id, [FromBody] OccurrenceUpdateRequest request)
            => base.Update(id, request);

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<IActionResult> Delete(int id)
            => base.Delete(id);
    }
}
