namespace HomeSensors.Model.Utilities.Entities;

public class Utility
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The unit that usage is measured in, like kWh or CCF.
    /// </summary>
    public string UsageUnit { get; set; } = string.Empty;

    public string Color { get; set; } = string.Empty;

    public int Order { get; set; }

    public bool IsHidden { get; set; }

    public virtual List<UtilityBill> Bills { get; } = [];
}
