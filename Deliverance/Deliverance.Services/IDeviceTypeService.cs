using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;

namespace Deliverance.Services
{
    public interface IDeviceTypeService :
        IBaseReadService<DeviceTypeResponse, DeviceTypeSearchObject>
    {
    }
}
