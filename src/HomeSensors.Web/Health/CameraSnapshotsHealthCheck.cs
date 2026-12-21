using HomeSensors.Model.Cameras.Helpers;
using HomeSensors.Model.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HomeSensors.Web.Health;

/// <summary>
/// Reports degraded when a visible camera has no recent snapshot. Snapshots are uploaded by an outside automation, so
/// this is the only sign that it stopped.
/// </summary>
public class CameraSnapshotsHealthCheck(
    IDbContextFactory<HomeSensorsContext> contextFactory,
    TimeProvider timeProvider,
    HybridCache cache,
    HealthChecksSettings settings) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var expiration = TimeSpan.FromSeconds(settings.SnapshotScanCacheSeconds);

        var latestSnapshots = await cache.GetOrCreateAsync(
            nameof(CameraSnapshotsHealthCheck),
            async cancel => await GetLatestSnapshotsAsync(cancel),
            options: new()
            {
                Expiration = expiration,
                LocalCacheExpiration = expiration,
            },
            cancellationToken: cancellationToken);

        return Evaluate(latestSnapshots, timeProvider.GetUtcNow(), TimeSpan.FromMinutes(settings.MaxSnapshotAgeMinutes));
    }

    public static HealthCheckResult Evaluate(IReadOnlyList<LatestSnapshot> latestSnapshots, DateTimeOffset now, TimeSpan maxAge)
    {
        var stale = latestSnapshots
            .Where(x => x.Time is null || now - x.Time.Value > maxAge)
            .Select(x => x.Time is null
                ? $"{x.CameraName} has no snapshots."
                : $"{x.CameraName}'s latest snapshot is {(int)(now - x.Time.Value).TotalMinutes} minutes old.")
            .ToArray();

        return stale.Length > 0
            ? HealthCheckResult.Degraded($"{string.Join(" ", stale)} The limit is {(int)maxAge.TotalMinutes} minutes.")
            : HealthCheckResult.Healthy("Every visible camera has a recent snapshot.");
    }

    private async Task<List<LatestSnapshot>> GetLatestSnapshotsAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);

        var cameras = await dbContext.Cameras
            .TagWith($"Query called from {nameof(CameraSnapshotsHealthCheck)}.")
            .AsNoTracking()
            .Where(x => !x.IsHidden)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return cameras.ConvertAll(x => new LatestSnapshot(x.Name, GetLatestSnapshotTime(x.SnapshotsPath)));
    }

    private static DateTimeOffset? GetLatestSnapshotTime(string snapshotsPath)
    {
        if (!Directory.Exists(snapshotsPath))
        {
            return null;
        }

        return CameraHelpers.GetSnapshotFileNames(snapshotsPath)
            .Select(CameraHelpers.ParseTimestamp)
            .Max();
    }

    public sealed record LatestSnapshot(string CameraName, DateTimeOffset? Time);
}
