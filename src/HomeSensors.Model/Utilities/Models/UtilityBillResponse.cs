namespace HomeSensors.Model.Utilities.Models;

public class UtilityBillResponse(long id, long utilityId, int year, int month, decimal? cost, decimal? usage, string? notes)
{
    public long Id { get; } = id;

    public long UtilityId { get; } = utilityId;

    public int Year { get; } = year;

    public int Month { get; } = month;

    public decimal? Cost { get; } = cost;

    public decimal? Usage { get; } = usage;

    public string? Notes { get; } = notes;
}
