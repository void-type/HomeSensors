namespace HomeSensors.Web.Health;

public class HealthChecksSettings
{
    /// <summary>
    /// Turn off the readings check when no worker records temperature readings, such as when MQTT isn't used.
    /// </summary>
    public bool IsReadingsCheckEnabled { get; init; } = true;

    public int MaxReadingAgeMinutes { get; init; } = 30;

    /// <summary>
    /// Turn off the summaries check when old readings aren't summarized on purpose.
    /// </summary>
    public bool IsSummariesCheckEnabled { get; init; } = true;

    /// <summary>
    /// How long a reading can stay unsummarized after the summarize worker's SummarizeCutoffDays. Use at least 1,
    /// because readings pass the cutoff between runs of the worker.
    /// </summary>
    public int SummaryGraceDays { get; init; } = 1;

    /// <summary>
    /// Turn off the camera snapshots check when nothing uploads snapshots on a schedule.
    /// </summary>
    public bool IsCameraSnapshotsCheckEnabled { get; init; } = true;

    public int MaxSnapshotAgeMinutes { get; init; } = 240;

    /// <summary>
    /// How long to reuse a scan of the snapshot folders. Anyone can request the health endpoint.
    /// </summary>
    public int SnapshotScanCacheSeconds { get; init; } = 60;
}
