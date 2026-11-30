using HomeSensors.Model.Data;
using HomeSensors.Model.Utilities.Entities;
using HomeSensors.Model.Utilities.Helpers;
using HomeSensors.Model.Utilities.Models;
using Microsoft.EntityFrameworkCore;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;

namespace HomeSensors.Model.Utilities.Repositories;

public class UtilityBillRepository(HomeSensorsContext data, TimeProvider timeProvider) : RepositoryBase
{
    private const int MinYear = 2000;
    private const int MaxNotesLength = 500;

    public async Task<List<UtilityBillResponse>> GetYearAsync(int year, CancellationToken cancellationToken)
    {
        return (await data.UtilityBills
            .TagWith(GetTag())
            .AsNoTracking()
            .Where(x => x.Year == year)
            .OrderBy(x => x.Month)
            .ThenBy(x => x.UtilityId)
            .ToListAsync(cancellationToken))
            .ConvertAll(x => new UtilityBillResponse(
                id: x.Id,
                utilityId: x.UtilityId,
                year: x.Year,
                month: x.Month,
                cost: x.Cost,
                usage: x.Usage,
                notes: x.Notes));
    }

    /// <summary>
    /// Create, update, or remove the given bills for a year. A bill with no cost, usage, or notes is removed.
    /// </summary>
    public async Task<IResult<EntityMessage<int>>> SaveYearAsync(UtilityBillYearSaveRequest request, CancellationToken cancellationToken)
    {
        var failures = await ValidateAsync(request, cancellationToken);

        if (failures.Count > 0)
        {
            return Result.Fail<EntityMessage<int>>(failures);
        }

        var utilityIds = request.Bills.Select(x => x.UtilityId).Distinct().ToList();

        var existingBills = await data.UtilityBills
            .Where(x => x.Year == request.Year && utilityIds.Contains(x.UtilityId))
            .ToListAsync(cancellationToken);

        foreach (var item in request.Bills)
        {
            decimal? cost = item.Cost is null ? null : decimal.Round(item.Cost.Value, 2);
            decimal? usage = item.Usage is null ? null : decimal.Round(item.Usage.Value, 2);
            var notes = string.IsNullOrWhiteSpace(item.Notes) ? null : item.Notes.Trim();

            var bill = existingBills.Find(x => x.UtilityId == item.UtilityId && x.Month == item.Month);
            var isEmpty = cost is null && usage is null && notes is null;

            if (isEmpty)
            {
                if (bill is not null)
                {
                    data.UtilityBills.Remove(bill);
                }

                continue;
            }

            if (bill is null)
            {
                bill = new UtilityBill
                {
                    UtilityId = item.UtilityId,
                    Year = request.Year,
                    Month = item.Month,
                };

                await data.UtilityBills.AddAsync(bill, cancellationToken);
            }

            bill.Cost = cost;
            bill.Usage = usage;
            bill.Notes = notes;
        }

        await data.SaveChangesAsync(cancellationToken);

        return Result.Ok(EntityMessage.Create("Utility bills saved.", request.Year));
    }

    /// <summary>
    /// Month-by-month report for one utility, or combined cost across utilities when no utility is given.
    /// </summary>
    public async Task<UtilityMonthlyReportResponse> GetMonthlyReportAsync(long? utilityId, IReadOnlyCollection<int> years, CancellationToken cancellationToken)
    {
        var bills = await data.UtilityBills
            .TagWith(GetTag())
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return UtilityReportBuilder.BuildMonthly(bills, utilityId, years);
    }

    /// <summary>
    /// Yearly totals per utility, optionally limited to months up to <paramref name="throughMonth"/> in every year.
    /// </summary>
    public async Task<UtilityYearlyReportResponse> GetYearlyReportAsync(int? throughMonth, CancellationToken cancellationToken)
    {
        var bills = await data.UtilityBills
            .TagWith(GetTag())
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return UtilityReportBuilder.BuildYearly(bills, throughMonth);
    }

    private async Task<List<IFailure>> ValidateAsync(UtilityBillYearSaveRequest request, CancellationToken cancellationToken)
    {
        var failures = new List<IFailure>();

        var maxYear = timeProvider.GetUtcNow().Year + 1;

        if (request.Year < MinYear || request.Year > maxYear)
        {
            failures.Add(new Failure($"Year must be between {MinYear} and {maxYear}.", "year"));
        }

        var knownUtilityIds = await data.Utilities
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var seen = new HashSet<(long UtilityId, int Month)>();

        foreach (var item in request.Bills)
        {
            var handle = $"{item.UtilityId}-{item.Month}";

            if (!knownUtilityIds.Contains(item.UtilityId))
            {
                failures.Add(new Failure("Utility not found.", $"utility-{handle}"));
                continue;
            }

            if (item.Month is < 1 or > 12)
            {
                failures.Add(new Failure("Month must be between 1 and 12.", $"month-{handle}"));
            }

            if (!seen.Add((item.UtilityId, item.Month)))
            {
                failures.Add(new Failure("A utility can only appear once per month.", $"month-{handle}"));
            }

            if (item.Cost is < 0)
            {
                failures.Add(new Failure("Cost cannot be negative.", $"cost-{handle}"));
            }

            if (item.Usage is < 0)
            {
                failures.Add(new Failure("Usage cannot be negative.", $"usage-{handle}"));
            }

            if (item.Notes?.Length > MaxNotesLength)
            {
                failures.Add(new Failure($"Notes must be {MaxNotesLength} characters or fewer.", $"notes-{handle}"));
            }
        }

        return failures;
    }
}
