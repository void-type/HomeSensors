namespace HomeSensors.Model.Utilities.Models;

/// <summary>
/// One utility-month of the year grid. If cost, usage, and notes are all empty, the bill is removed.
/// </summary>
public class UtilityBillSaveItem
{
    public long UtilityId { get; init; }

    public int Month { get; init; }

    public decimal? Cost { get; init; }

    public decimal? Usage { get; init; }

    public string? Notes { get; init; }
}
