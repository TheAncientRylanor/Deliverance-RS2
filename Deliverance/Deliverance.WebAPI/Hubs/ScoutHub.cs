using Deliverance.Model.Responses;
using Deliverance.Services;
using Deliverance.Services.Database;
using Deliverance.Services.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Deliverance.WebAPI.Hubs;

[Authorize(AuthenticationSchemes = ScoutAuthDefaults.Scheme)]
public class ScoutHub : Hub
{
    public const string CommandQueuedEvent = "CommandQueued";

    private readonly IScoutConnectionTracker _connectionTracker;
    private readonly IDeviceNotifier _deviceNotifier;
    private readonly DeliveranceDbContext _dbContext;

    public ScoutHub(IScoutConnectionTracker connectionTracker, IDeviceNotifier deviceNotifier,
        DeliveranceDbContext dbContext)
    {
        _connectionTracker = connectionTracker;
        _deviceNotifier = deviceNotifier;
        _dbContext = dbContext;
    }

    public static string GroupName(int scoutId) => $"scout-{scoutId}";

    public override async Task OnConnectedAsync()
    {
        var scoutId = Context.User!.GetScoutId();
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(scoutId));
        if (_connectionTracker.Connected(scoutId))
        {
            await NotifyDeviceAsync(scoutId, isConnected: true);
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var scoutId = Context.User!.GetScoutId();
        if (_connectionTracker.Disconnected(scoutId))
        {
            await NotifyDeviceAsync(scoutId, isConnected: false);
        }
        await base.OnDisconnectedAsync(exception);
    }

    private async Task NotifyDeviceAsync(int scoutId, bool isConnected)
    {
        var deviceId = await _dbContext.Scouts
            .Where(s => s.Id == scoutId)
            .Select(s => (int?)s.DeviceId)
            .FirstOrDefaultAsync();
        if (deviceId is null)
        {
            return;
        }
        await _deviceNotifier.ScoutConnectionChanged(new ScoutConnectionResponse
        {
            DeviceId = deviceId.Value,
            IsConnected = isConnected,
        });
    }
}
