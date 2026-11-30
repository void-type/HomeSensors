using HomeSensors.Model.Utilities.Entities;
using HomeSensors.Model.Utilities.Models;

namespace HomeSensors.Model.Utilities.Helpers;

public static class UtilityReportBuilder
{
    private const int MonthsInYear = 12;

    /// <summary>
    /// Build month-by-month cost and usage for each year.
    /// Without a utility id, cost is combined across all utilities and usage is left empty because units differ.
    /// </summary>
    /// <param name="bills">All bills to consider.</param>
    /// <param name="utilityId">Limit to one utility, or null for the combined cost of all utilities.</param>
    /// <param name="years">Years to include, or empty for every year with data.</param>
    public static UtilityMonthlyReportResponse BuildMonthly(IEnumerable<UtilityBill> bills, long? utilityId, IReadOnlyCollection<int> years)
    {
        var relevantBills = bills
            .Where(x => HasData(x) && (utilityId is null || x.UtilityId == utilityId))
            .Where(x => years.Count == 0 || years.Contains(x.Year))
            .ToList();

        var series = relevantBills
            .GroupBy(x => x.Year)
            .OrderBy(x => x.Key)
            .Select(yearGroup =>
            {
                var cost = new List<decimal?>(MonthsInYear);
                var usage = new List<decimal?>(MonthsInYear);

                for (var month = 1; month <= MonthsInYear; month++)
                {
                    var monthBills = yearGroup.Where(x => x.Month == month).ToList();
                    cost.Add(SumOrNull(monthBills.Select(x => x.Cost)));
                    usage.Add(utilityId is null ? null : SumOrNull(monthBills.Select(x => x.Usage)));
                }

                return new UtilityMonthlyYearSeries(yearGroup.Key, cost, usage);
            })
            .ToList();

        return new UtilityMonthlyReportResponse(utilityId, series);
    }

    /// <summary>
    /// Build per-year totals for every utility.
    /// </summary>
    /// <param name="bills">All bills to consider.</param>
    /// <param name="throughMonth">When set, only months up to and including this month count, to compare years like for like.</param>
    public static UtilityYearlyReportResponse BuildYearly(IEnumerable<UtilityBill> bills, int? throughMonth)
    {
        var billsWithData = bills.Where(HasData).ToList();

        var latest = billsWithData
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .FirstOrDefault();

        var utilityIds = billsWithData
            .Select(x => x.UtilityId)
            .Distinct()
            .Order()
            .ToList();

        var years = billsWithData
            .GroupBy(x => x.Year)
            .OrderBy(x => x.Key)
            .Select(yearGroup =>
            {
                var inRange = yearGroup
                    .Where(x => throughMonth is null || x.Month <= throughMonth)
                    .ToList();

                var utilityTotals = utilityIds
                    .Select(id =>
                    {
                        var utilityBills = inRange.Where(x => x.UtilityId == id).ToList();

                        return new UtilityYearlyUtilityTotals(
                            utilityId: id,
                            monthsWithData: utilityBills.Select(x => x.Month).Distinct().Count(),
                            cost: SumOrNull(utilityBills.Select(x => x.Cost)),
                            usage: SumOrNull(utilityBills.Select(x => x.Usage)));
                    })
                    .ToList();

                return new UtilityYearlyTotals(
                    year: yearGroup.Key,
                    monthsWithData: inRange.Select(x => x.Month).Distinct().Count(),
                    totalCost: SumOrNull(utilityTotals.Select(x => x.Cost)),
                    utilities: utilityTotals);
            })
            .ToList();

        return new UtilityYearlyReportResponse(latest?.Year, latest?.Month, years);
    }

    private static bool HasData(UtilityBill bill) => bill.Cost is not null || bill.Usage is not null;

    private static decimal? SumOrNull(IEnumerable<decimal?> values)
    {
        var present = values.Where(x => x is not null).ToList();
        return present.Count == 0 ? null : present.Sum(x => x!.Value);
    }
}
