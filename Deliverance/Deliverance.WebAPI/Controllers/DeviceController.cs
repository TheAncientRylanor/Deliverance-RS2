using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Deliverance.WebAPI.Controllers
{
    public class DeviceController : BaseCRUDController<DeviceResponse, DeviceSearchObject,
        DeviceInsertRequest, DeviceUpdateRequest, IDeviceService>
    {
        public DeviceController(IDeviceService deviceService) : base(deviceService)
        {

        }

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<ActionResult<DeviceResponse>> Create([FromBody] DeviceInsertRequest request)
            => base.Create(request);

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<ActionResult<DeviceResponse>> Update(int id, [FromBody] DeviceUpdateRequest request)
            => base.Update(id, request);

        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public override Task<IActionResult> Delete(int id)
            => base.Delete(id);

        [HttpPut("{id}/Scout/Disable")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<IActionResult> DisableScout(int id)
        {
            await _service.SetScoutDisabledAsync(id, true, User.IsAdmin());
            return NoContent();
        }

        [HttpPut("{id}/Scout/Enable")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<IActionResult> EnableScout(int id)
        {
            await _service.SetScoutDisabledAsync(id, false, User.IsAdmin());
            return NoContent();
        }

        [HttpGet("{id}/Logs")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<PageResult<DeviceEvidenceLogResponse>> GetRecentLogs(int id)
        {
            return await _service.GetRecentLogsAsync(id, User.IsAdmin());
        }

        [HttpPost("{id}/Ping")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<DevicePingResponse> Ping(int id)
        {
            return await _service.PingAsync(id, User.IsAdmin());
        }

        [HttpGet("{id}/ScoutConnection")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<ScoutConnectionResponse> GetScoutConnection(int id)
        {
            return await _service.GetScoutConnectionAsync(id, User.IsAdmin());
        }

        [HttpPost("ScoutCommand")]
        [Authorize(Policy = AuthorizationPolicies.Admin)]
        public async Task<ScoutCommandResponse> CommandInsert(ScoutCommandInsertRequest command)
        {
            var result = await _service.SendDeviceCommand(command, User.GetUserId(), User.IsAdmin());
            return result;
        }
    }
}
