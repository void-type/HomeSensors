namespace HomeSensors.Model.Utilities.Models;

public class UtilityYearlyTotals(int year, int monthsWithData, decimal? totalCost, List<UtilityYearlyUtilityTotals> utilities)
{
    public int Year { get; } = year;

    /// <summary>
    /// How many distinct months of the year have data for any utility. Fewer than 12 means a partial year.
    /// </summary>
    public int MonthsWithData { get; } = monthsWithData;

    public decimal? TotalCost { get; } = totalCost;

    public List<UtilityYearlyUtilityTotals> Utilities { get; } = utilities;
}
