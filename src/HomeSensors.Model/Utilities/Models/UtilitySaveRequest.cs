namespace HomeSensors.Model.Utilities.Models;

public class UtilitySaveRequest
{
    public long Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string UsageUnit { get; init; } = string.Empty;

    public string Color { get; init; } = string.Empty;

    public int Order { get; init; }

    public bool IsHidden { get; init; }
}
