namespace HomeSensors.Model.Utilities.Entities;

/// <summary>
/// The cost and usage of one utility for one calendar month.
/// </summary>
public class UtilityBill
{
    public long Id { get; set; }

    public long UtilityId { get; set; }

    public virtual Utility Utility { get; set; } = null!;

    public int Year { get; set; }

    /// <summary>
    /// Calendar month, 1 through 12.
    /// </summary>
    public int Month { get; set; }

    public decimal? Cost { get; set; }

    public decimal? Usage { get; set; }

    public string? Notes { get; set; }
}
