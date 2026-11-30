using HomeSensors.Model.Utilities.Entities;
using HomeSensors.Model.Utilities.Helpers;
using Xunit;

namespace HomeSensors.Test.Model;

public class UtilityReportBuilderTests
{
    private const long Gas = 1;
    private const long Electric = 2;

    private static UtilityBill Bill(long utilityId, int year, int month, decimal? cost, decimal? usage = null)
    {
        return new UtilityBill { UtilityId = utilityId, Year = year, Month = month, Cost = cost, Usage = usage };
    }

    [Fact]
    public void Monthly_for_a_utility_leaves_missing_months_null()
    {
        var bills = new[]
        {
            Bill(Gas, 2025, 1, 164.08m, 141.84m),
            Bill(Gas, 2025, 3, 91.85m, 72.65m),
            Bill(Electric, 2025, 1, 98.16m, 610),
        };

        var report = UtilityReportBuilder.BuildMonthly(bills, Gas, []);

        var year = Assert.Single(report.Years);
        Assert.Equal(2025, year.Year);
        Assert.Equal(12, year.Cost.Count);
        Assert.Equal(164.08m, year.Cost[0]);
        Assert.Null(year.Cost[1]);
        Assert.Equal(91.85m, year.Cost[2]);
        Assert.Equal(141.84m, year.Usage[0]);
    }

    [Fact]
    public void Monthly_without_a_utility_combines_cost_and_omits_usage()
    {
        var bills = new[]
        {
            Bill(Gas, 2025, 1, 100m, 10m),
            Bill(Electric, 2025, 1, 50.5m, 500m),
        };

        var report = UtilityReportBuilder.BuildMonthly(bills, null, []);

        var year = Assert.Single(report.Years);
        Assert.Equal(150.5m, year.Cost[0]);
        Assert.All(year.Usage, Assert.Null);
    }

    [Fact]
    public void Monthly_limits_to_requested_years()
    {
        var bills = new[]
        {
            Bill(Gas, 2023, 1, 1m),
            Bill(Gas, 2024, 1, 2m),
            Bill(Gas, 2025, 1, 3m),
        };

        var report = UtilityReportBuilder.BuildMonthly(bills, Gas, [2023, 2025]);

        Assert.Equal([2023, 2025], report.Years.Select(x => x.Year));
    }

    [Fact]
    public void Monthly_ignores_bills_without_cost_or_usage()
    {
        var bills = new[] { Bill(Gas, 2025, 1, null, null) };

        var report = UtilityReportBuilder.BuildMonthly(bills, Gas, []);

        Assert.Empty(report.Years);
    }

    [Fact]
    public void Yearly_totals_each_utility_and_all_utilities()
    {
        var bills = new[]
        {
            Bill(Gas, 2025, 1, 100m, 10m),
            Bill(Gas, 2025, 2, 50m, 5m),
            Bill(Electric, 2025, 1, 25m, 250m),
        };

        var report = UtilityReportBuilder.BuildYearly(bills, null);

        var year = Assert.Single(report.Years);
        Assert.Equal(175m, year.TotalCost);
        Assert.Equal(2, year.MonthsWithData);

        var gas = year.Utilities.Single(x => x.UtilityId == Gas);
        Assert.Equal(150m, gas.Cost);
        Assert.Equal(15m, gas.Usage);
        Assert.Equal(2, gas.MonthsWithData);

        var electric = year.Utilities.Single(x => x.UtilityId == Electric);
        Assert.Equal(25m, electric.Cost);
        Assert.Equal(1, electric.MonthsWithData);
    }

    [Fact]
    public void Yearly_reports_latest_month_with_data()
    {
        var bills = new[]
        {
            Bill(Gas, 2025, 12, 1m),
            Bill(Gas, 2026, 6, 1m),
            Bill(Electric, 2026, 7, 1m),
            Bill(Gas, 2026, 8, null),
        };

        var report = UtilityReportBuilder.BuildYearly(bills, null);

        Assert.Equal(2026, report.LatestYear);
        Assert.Equal(7, report.LatestMonth);
    }

    [Fact]
    public void Yearly_through_month_compares_the_same_months_and_keeps_empty_years()
    {
        var bills = new[]
        {
            Bill(Gas, 2025, 1, 10m),
            Bill(Gas, 2025, 11, 90m),
            Bill(Gas, 2026, 1, 20m),
            Bill(Gas, 2026, 2, 30m),
            Bill(Gas, 2024, 12, 5m),
        };

        var report = UtilityReportBuilder.BuildYearly(bills, 2);

        Assert.Equal([2024, 2025, 2026], report.Years.Select(x => x.Year));
        Assert.Null(report.Years[0].TotalCost);
        Assert.Equal(10m, report.Years[1].TotalCost);
        Assert.Equal(50m, report.Years[2].TotalCost);
    }
}
