using HomeSensors.Model.ApiKeys.Entities;
using HomeSensors.Model.ApiKeys.Models;
using HomeSensors.Model.Auth;
using HomeSensors.Model.Data;
using Microsoft.EntityFrameworkCore;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;

namespace HomeSensors.Model.ApiKeys.Repositories;

public class ApiKeyRepository(HomeSensorsContext data, TimeProvider timeProvider) : RepositoryBase
{
    public async Task<List<ApiKeyResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await data.ApiKeys
            .TagWith(GetTag())
            .AsNoTracking()
            .OrderBy(k => k.Name)
            .Select(k => new ApiKeyResponse(k.Id, k.Name, k.KeyPrefix, k.CreatedOn, k.LastUsedOn))
            .ToListAsync(cancellationToken);
    }

    public async Task<IResult<ApiKeyCreateResponse>> CreateAsync(ApiKeyCreateRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        if (name.Length == 0)
        {
            return Result.Fail<ApiKeyCreateResponse>(new Failure("Name is required.", "name"));
        }

        if (name.Length > 200)
        {
            return Result.Fail<ApiKeyCreateResponse>(new Failure("Name can't be longer than 200 characters.", "name"));
        }

        if (await data.ApiKeys.TagWith(GetTag()).AnyAsync(k => k.Name == name, cancellationToken))
        {
            return Result.Fail<ApiKeyCreateResponse>(new Failure("API key name already exists.", "name"));
        }

        var generated = ApiKeyGenerator.Generate();

        var apiKey = new ApiKey
        {
            Name = name,
            KeyHash = generated.Hash,
            KeyPrefix = generated.Prefix,
            CreatedOn = timeProvider.GetUtcNow(),
        };

        data.ApiKeys.Add(apiKey);

        await data.SaveChangesAsync(cancellationToken);

        return Result.Ok(new ApiKeyCreateResponse(apiKey.Id, "API key created. Copy it now because it can't be shown again.", generated.Key));
    }

    public async Task<IResult<EntityMessage<long>>> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        var apiKey = await data.ApiKeys
            .TagWith(GetTag())
            .FirstOrDefaultAsync(k => k.Id == id, cancellationToken);

        if (apiKey is null)
        {
            return Result.Fail<EntityMessage<long>>(new Failure("API key not found."));
        }

        data.ApiKeys.Remove(apiKey);

        await data.SaveChangesAsync(cancellationToken);

        return Result.Ok(EntityMessage.Create("API key deleted.", apiKey.Id));
    }
}
