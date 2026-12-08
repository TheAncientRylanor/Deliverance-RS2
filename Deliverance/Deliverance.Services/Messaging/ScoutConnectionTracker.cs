using System.Collections.Concurrent;

namespace Deliverance.Services.Messaging;

public interface IScoutConnectionTracker
{
    bool IsConnected(int scoutId);
    bool Connected(int scoutId);
    bool Disconnected(int scoutId);
}

public class ScoutConnectionTracker : IScoutConnectionTracker
{
    private readonly ConcurrentDictionary<int, int> _connections = new();

    public bool IsConnected(int scoutId)
        => _connections.TryGetValue(scoutId, out var count) && count > 0;

    public bool Connected(int scoutId)
        => _connections.AddOrUpdate(scoutId, 1, (_, count) => count + 1) == 1;

    public bool Disconnected(int scoutId)
    {
        var remaining = _connections.AddOrUpdate(scoutId, 0, (_, count) => Math.Max(count - 1, 0));
        if (remaining == 0)
        {
            _connections.TryRemove(new KeyValuePair<int, int>(scoutId, 0));
        }
        return remaining == 0;
    }
}
