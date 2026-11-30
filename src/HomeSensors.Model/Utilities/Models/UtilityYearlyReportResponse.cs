namespace HomeSensors.Model.Utilities.Models;

public class UtilityYearlyReportResponse(int? latestYear, int? latestMonth, List<UtilityYearlyTotals> years)
{
    /// <summary>
    /// The most recent year with any data.
    /// </summary>
    public int? LatestYear { get; } = latestYear;

    /// <summary>
    /// The most recent month with data within <see cref="LatestYear"/>.
    /// </summary>
    public int? LatestMonth { get; } = latestMonth;

    public List<UtilityYearlyTotals> Years { get; } = years;
}
