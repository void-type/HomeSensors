namespace HomeSensors.Model.Utilities.Models;

/// <summary>
/// Twelve values per metric, January first. A null value means no data for that month.
/// </summary>
public class UtilityMonthlyYearSeries(int year, List<decimal?> cost, List<decimal?> usage)
{
    public int Year { get; } = year;

    public List<decimal?> Cost { get; } = cost;

    public List<decimal?> Usage { get; } = usage;
}
