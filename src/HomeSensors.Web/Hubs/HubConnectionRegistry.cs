using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace HomeSensors.Web.Hubs;

/// <summary>
/// The open hub connections, so they can be checked again after they connect.
/// </summary>
public class HubConnectionRegistry
{
    private readonly ConcurrentDictionary<string, TrackedHubConnection> _connections = new(StringComparer.Ordinal);

    public void Add(TrackedHubConnection connection)
    {
        _connections[connection.Context.ConnectionId] = connection;
    }

    public void Remove(string connectionId)
    {
        _connections.TryRemove(connectionId, out _);
    }

    public bool TryGet(string connectionId, [NotNullWhen(true)] out TrackedHubConnection? connection)
    {
        return _connections.TryGetValue(connectionId, out connection);
    }

    public IReadOnlyCollection<TrackedHubConnection> Snapshot()
    {
        return [.. _connections.Values];
    }
}
