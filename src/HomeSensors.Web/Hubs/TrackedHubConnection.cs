using Microsoft.AspNetCore.SignalR;

namespace HomeSensors.Web.Hubs;

/// <summary>
/// An open hub connection. A connection is only authenticated when it connects, so what it needs to be checked again later is kept here.
/// </summary>
/// <param name="Context">The connection and the person or API key it connected as.</param>
/// <param name="ApiKeyHash">The hash of the API key the connection was opened with, when it was opened with one.</param>
public sealed record TrackedHubConnection(HubCallerContext Context, string? ApiKeyHash);
