namespace HomeSensors.Model.Utilities.Models;

/// <summary>
/// Monthly cost and usage for one utility, or combined cost for all utilities when <see cref="UtilityId"/> is null.
/// </summary>
public class UtilityMonthlyReportResponse(long? utilityId, List<UtilityMonthlyYearSeries> years)
{
    public long? UtilityId { get; } = utilityId;

    public List<UtilityMonthlyYearSeries> Years { get; } = years;
}
