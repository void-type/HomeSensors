using HomeSensors.Model.Data;
using HomeSensors.Model.Temperature.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HomeSensors.Web.Health;

/// <summary>
/// Reports degraded when readings older than the summarize cutoff haven't been summarized. This catches a summarize
/// worker that is stopped or failing.
/// </summary>
public class TemperatureSummariesHealthCheck(
    IDbContextFactory<HomeSensorsContext> contextFactory,
    TimeProvider timeProvider,
    SummarizeTemperatureReadingsSettings summarizeSettings,
    HealthChecksSettings settings) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);

        var oldest = await dbContext.TemperatureReadings
            .TagWith($"Query called from {nameof(TemperatureSummariesHealthCheck)}.")
            .Where(x => !x.IsSummary)
            .MinAsync(x => (DateTimeOffset?)x.Time, cancellationToken);

        var maxAge = TimeSpan.FromDays(summarizeSettings.SummarizeCutoffDays + settings.SummaryGraceDays);

        return Evaluate(oldest, timeProvider.GetUtcNow(), maxAge);
    }

    public static HealthCheckResult Evaluate(DateTimeOffset? oldestUnsummarizedReading, DateTimeOffset now, TimeSpan maxAge)
    {
        if (oldestUnsummarizedReading is null)
        {
            return HealthCheckResult.Healthy("There are no unsummarized readings.");
        }

        var age = now - oldestUnsummarizedReading.Value;
        var description = $"The oldest unsummarized reading is {(int)age.TotalDays} days old. The limit is {(int)maxAge.TotalDays} days.";

        return age > maxAge
            ? HealthCheckResult.Degraded(description)
            : HealthCheckResult.Healthy(description);
    }
}
