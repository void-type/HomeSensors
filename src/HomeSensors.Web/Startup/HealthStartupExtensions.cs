using HomeSensors.Model.Data;
using HomeSensors.Web.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HomeSensors.Web.Startup;

public static class HealthStartupExtensions
{
    public static IServiceCollection AddHomeSensorsHealthChecks(this IServiceCollection services, IConfiguration config)
    {
        // The section is optional so existing deployments get the defaults.
        var settings = config.GetSection("HealthChecks").Get<HealthChecksSettings>() ?? new();
        services.AddSingleton(settings);

        var builder = services.AddHealthChecks()
            .AddDbContextCheck<HomeSensorsContext>("database");

        if (settings.IsReadingsCheckEnabled)
        {
            builder.AddCheck<TemperatureReadingsHealthCheck>("temperature-readings");
        }

        if (settings.IsSummariesCheckEnabled)
        {
            // Degraded also when the check itself throws. These problems don't make the app unavailable.
            builder.AddCheck<TemperatureSummariesHealthCheck>("temperature-summaries", HealthStatus.Degraded);
        }

        if (settings.IsCameraSnapshotsCheckEnabled)
        {
            builder.AddCheck<CameraSnapshotsHealthCheck>("camera-snapshots", HealthStatus.Degraded);
        }

        return services;
    }
}
