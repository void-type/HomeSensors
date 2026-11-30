namespace HomeSensors.Model.Utilities.Models;

public class UtilityResponse(long id, string name, string usageUnit, string color, int order, bool isHidden)
{
    public long Id { get; } = id;

    public string Name { get; } = name;

    public string UsageUnit { get; } = usageUnit;

    public string Color { get; } = color;

    public int Order { get; } = order;

    public bool IsHidden { get; } = isHidden;
}
