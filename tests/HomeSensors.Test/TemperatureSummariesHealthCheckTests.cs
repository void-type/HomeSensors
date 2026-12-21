using HomeSensors.Web.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace HomeSensors.Test;

public class TemperatureSummariesHealthCheckTests
{
    private static readonly DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan _maxAge = TimeSpan.FromDays(31);

    [Fact]
    public void Evaluate_is_healthy_without_unsummarized_readings()
    {
        var result = TemperatureSummariesHealthCheck.Evaluate(null, _now, _maxAge);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public void Evaluate_is_healthy_at_the_limit()
    {
        var result = TemperatureSummariesHealthCheck.Evaluate(_now.AddDays(-31), _now, _maxAge);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public void Evaluate_is_degraded_when_a_reading_is_past_the_limit()
    {
        var result = TemperatureSummariesHealthCheck.Evaluate(_now.AddDays(-32), _now, _maxAge);

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("32 days", result.Description);
    }
}
