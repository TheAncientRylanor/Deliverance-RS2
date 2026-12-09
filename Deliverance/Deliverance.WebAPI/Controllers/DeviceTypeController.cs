using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services;

namespace Deliverance.WebAPI.Controllers
{
    public class DeviceTypeController : BaseReadController<DeviceTypeResponse, DeviceTypeSearchObject, IDeviceTypeService>
    {
        public DeviceTypeController(IDeviceTypeService deviceTypeService) : base(deviceTypeService)
        {
        }
    }
}
