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
    public async Task<List<UtilityResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await cache.GetOrCreateAsync(
            GetCaller(),
            async cancel => (await data.Utilities
                .TagWith(GetTag())
                .AsNoTracking()
                .OrderBy(x => x.IsHidden)
                .ThenBy(x => x.Order)
                .ThenBy(x => x.Name)
                .ToListAsync(cancel))
                .ConvertAll(ToResponse),
            tags: [CacheHelpers.UtilityAllCacheTag],
            cancellationToken: cancellationToken);
    }

    public async Task<IResult<EntityMessage<long>>> SaveAsync(UtilitySaveRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        var failures = await ValidateAsync(request, name, cancellationToken);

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
        utility.UsageUnit = request.UsageUnit.Trim();
        utility.Color = request.Color.Trim();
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

    private async Task<List<IFailure>> ValidateAsync(UtilitySaveRequest request, string name, CancellationToken cancellationToken)
    {
        var failures = new List<IFailure>();

        if (name.IsNullOrWhiteSpace())
        {
            failures.Add(new Failure("Utility requires a name.", "name"));
        }

        if (request.UsageUnit.IsNullOrWhiteSpace())
        {
            failures.Add(new Failure("Utility requires a usage unit.", "usageUnit"));
        }

        if (name.Length > 100)
        {
            failures.Add(new Failure("Name must be 100 characters or fewer.", "name"));
        }

        if (request.UsageUnit.Trim().Length > 30)
        {
            failures.Add(new Failure("Usage unit must be 30 characters or fewer.", "usageUnit"));
        }

        if (request.Color.Trim().Length > 20)
        {
            failures.Add(new Failure("Color must be 20 characters or fewer.", "color"));
        }

        var nameUsedByAnother = await data.Utilities
            .AnyAsync(x => x.Name == name && x.Id != request.Id, cancellationToken);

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
