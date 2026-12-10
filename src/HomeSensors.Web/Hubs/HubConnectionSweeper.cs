using HomeSensors.Web.Auth;

namespace HomeSensors.Web.Hubs;

/// <summary>
/// Periodically checks every open hub connection and closes the ones that are no longer allowed, such as after a user is removed or an
/// API key is deleted. Server pushes go to every connection, so without this a removed user would keep receiving them.
/// </summary>
public partial class HubConnectionSweeper(
    HubConnectionRegistry registry,
    HubConnectionValidator validator,
    AuthenticationSettings settings,
    ILogger<HubConnectionSweeper> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = settings.UserRefreshInterval > TimeSpan.Zero ? settings.UserRefreshInterval : TimeSpan.FromMinutes(1);

        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await SweepAsync(stoppingToken);
        }
    }

    public async Task SweepAsync(CancellationToken cancellationToken)
    {
        foreach (var connection in registry.Snapshot())
        {
            try
            {
                if (await validator.IsValidAsync(connection, cancellationToken))
                {
                    continue;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A failed check, like the database being down, isn't a reason to disconnect everyone.
                LogCheckFailed(logger, ex, connection.Context.ConnectionId);
                continue;
            }

            LogClosed(logger, connection.Context.ConnectionId);
            registry.Remove(connection.Context.ConnectionId);
            connection.Context.Abort();
        }
    }

    [LoggerMessage(0, LogLevel.Information, "Closing hub connection {ConnectionId} because its user or API key is no longer allowed.")]
    private static partial void LogClosed(ILogger logger, string connectionId);

    [LoggerMessage(1, LogLevel.Warning, "Couldn't check hub connection {ConnectionId}. It was left open.")]
    private static partial void LogCheckFailed(ILogger logger, Exception exception, string connectionId);
}
