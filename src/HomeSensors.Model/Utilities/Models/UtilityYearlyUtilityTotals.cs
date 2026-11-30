namespace HomeSensors.Model.Utilities.Models;

public class UtilityYearlyUtilityTotals(long utilityId, int monthsWithData, decimal? cost, decimal? usage)
{
    public long UtilityId { get; } = utilityId;

    public int MonthsWithData { get; } = monthsWithData;

    public decimal? Cost { get; } = cost;

    public decimal? Usage { get; } = usage;
}
