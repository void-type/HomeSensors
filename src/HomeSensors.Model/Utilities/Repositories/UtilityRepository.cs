using HomeSensors.Model.Data;
using HomeSensors.Model.Helpers;
using HomeSensors.Model.Utilities.Entities;
using HomeSensors.Model.Utilities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;
using VoidCore.Model.Text;

namespace HomeSensors.Model.Utilities.Repositories;

public class UtilityRepository(HomeSensorsContext data, HybridCache cache) : RepositoryBase
{
    /// <summary>
    /// Every utility including hidden ones, for editing.
    /// </summary>
    public Task<List<UtilityResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return GetCachedAsync(GetCaller(), GetTag(), includeHidden: true, cancellationToken);
    }

    /// <summary>
    /// Utilities that are not hidden, for entering bills and reporting.
    /// </summary>
    public Task<List<UtilityResponse>> GetActiveAsync(CancellationToken cancellationToken)
    {
        return GetCachedAsync(GetCaller(), GetTag(), includeHidden: false, cancellationToken);
    }

    public async Task<IResult<EntityMessage<long>>> SaveAsync(UtilitySaveRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        var usageUnit = request.UsageUnit?.Trim() ?? string.Empty;
        var color = request.Color?.Trim() ?? string.Empty;

        var failures = await ValidateAsync(request.Id, name, usageUnit, color, cancellationToken);

        if (failures.Count > 0)
        {
            return Result.Fail<EntityMessage<long>>(failures);
        }

        var utility = await data.Utilities
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (utility is null)
        {
            utility = new Utility();
            await data.Utilities.AddAsync(utility, cancellationToken);
        }

        utility.Name = name;
        utility.UsageUnit = usageUnit;
        utility.Color = color;
        utility.Order = request.Order;
        utility.IsHidden = request.IsHidden;

        await data.SaveChangesAsync(cancellationToken);

        await cache.RemoveByTagAsync(CacheHelpers.UtilityAllCacheTag, cancellationToken);

        return Result.Ok(EntityMessage.Create("Utility saved.", utility.Id));
    }

    public async Task<IResult<EntityMessage<long>>> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        var utility = await data.Utilities
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (utility is null)
        {
            return Result.Fail<EntityMessage<long>>(new Failure("Utility not found."));
        }

        var hasBills = await data.UtilityBills
            .AnyAsync(x => x.UtilityId == id, cancellationToken);

        if (hasBills)
        {
            return Result.Fail<EntityMessage<long>>(new Failure("Utility has bills and cannot be deleted. Mark it hidden to retire it."));
        }

        data.Utilities.Remove(utility);

        await data.SaveChangesAsync(cancellationToken);

        await cache.RemoveByTagAsync(CacheHelpers.UtilityAllCacheTag, cancellationToken);

        return Result.Ok(EntityMessage.Create("Utility deleted.", utility.Id));
    }

    private async Task<List<UtilityResponse>> GetCachedAsync(string cacheKey, string queryTag, bool includeHidden, CancellationToken cancellationToken)
    {
        return await cache.GetOrCreateAsync(
            cacheKey,
            async cancel => (await data.Utilities
                .TagWith(queryTag)
                .AsNoTracking()
                .Where(x => includeHidden || !x.IsHidden)
                .OrderBy(x => x.IsHidden)
                .ThenBy(x => x.Order)
                .ThenBy(x => x.Name)
                .ToListAsync(cancel))
                .ConvertAll(ToResponse),
            tags: [CacheHelpers.UtilityAllCacheTag],
            cancellationToken: cancellationToken);
    }

    private async Task<List<IFailure>> ValidateAsync(long id, string name, string usageUnit, string color, CancellationToken cancellationToken)
    {
        var failures = new List<IFailure>();

        if (name.IsNullOrWhiteSpace())
        {
            failures.Add(new Failure("Utility requires a name.", "name"));
        }

        if (usageUnit.IsNullOrWhiteSpace())
        {
            failures.Add(new Failure("Utility requires a usage unit.", "usageUnit"));
        }

        if (name.Length > 100)
        {
            failures.Add(new Failure("Name must be 100 characters or fewer.", "name"));
        }

        if (usageUnit.Length > 30)
        {
            failures.Add(new Failure("Usage unit must be 30 characters or fewer.", "usageUnit"));
        }

        if (color.Length > 20)
        {
            failures.Add(new Failure("Color must be 20 characters or fewer.", "color"));
        }

        var nameUsedByAnother = await data.Utilities
            .AnyAsync(x => x.Name == name && x.Id != id, cancellationToken);

        if (nameUsedByAnother)
        {
            failures.Add(new Failure("Name already exists.", "name"));
        }

        return failures;
    }

    private static UtilityResponse ToResponse(Utility x)
    {
        return new UtilityResponse(
            id: x.Id,
            name: x.Name,
            usageUnit: x.UsageUnit,
            color: x.Color,
            order: x.Order,
            isHidden: x.IsHidden);
    }
}
