using Deliverance.Model.SearchObjects;
using Deliverance.Model.Responses;
using Deliverance.Services.Database;
using MapsterMapper;

namespace Deliverance.Services
{
    public class DeviceTypeService : BaseReadService<DeviceType, DeviceTypeResponse, DeviceTypeSearchObject>, IDeviceTypeService
    {
        public DeviceTypeService(IMapper mapper, DeliveranceDbContext dbContext)
            : base(mapper, dbContext)
        {
        }

        protected override IQueryable<DeviceType> ApplyFilters(IQueryable<DeviceType> query, DeviceTypeSearchObject? search, Guid userId = default, bool isAdmin = false)
        {
            if (!string.IsNullOrWhiteSpace(search?.Name))
            {
                query = query.Where(t => t.Name.Contains(search.Name));
            }
            return query;
        }
    }
}
