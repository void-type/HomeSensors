using HomeSensors.Web.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace HomeSensors.Test;

public class CameraSnapshotsHealthCheckTests
{
    private static readonly DateTimeOffset _now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan _maxAge = TimeSpan.FromMinutes(240);

    [Fact]
    public void Evaluate_is_healthy_without_cameras()
    {
        var result = CameraSnapshotsHealthCheck.Evaluate([], _now, _maxAge);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public void Evaluate_is_healthy_at_the_limit()
    {
        var result = CameraSnapshotsHealthCheck.Evaluate([new("Porch", _now.AddMinutes(-240))], _now, _maxAge);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public void Evaluate_is_degraded_when_one_camera_is_stale()
    {
        var result = CameraSnapshotsHealthCheck.Evaluate(
            [new("Porch", _now.AddMinutes(-5)), new("Yard", _now.AddMinutes(-241))], _now, _maxAge);

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("Yard's latest snapshot is 241 minutes old.", result.Description);
        Assert.DoesNotContain("Porch", result.Description);
    }

    [Fact]
    public void Evaluate_is_degraded_when_a_camera_has_no_snapshots()
    {
        var result = CameraSnapshotsHealthCheck.Evaluate([new("Yard", null)], _now, _maxAge);

        Assert.Equal(HealthStatus.Degraded, result.Status);
        Assert.Contains("Yard has no snapshots.", result.Description);
    }
}
