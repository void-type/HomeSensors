namespace HomeSensors.Model.ApiKeys.Models;

public class ApiKeyResponse(long id, string name, string keyPrefix, DateTimeOffset createdOn, DateTimeOffset? lastUsedOn)
{
    public long Id { get; } = id;

    public string Name { get; } = name;

    public string KeyPrefix { get; } = keyPrefix;

    public DateTimeOffset CreatedOn { get; } = createdOn;

    public DateTimeOffset? LastUsedOn { get; } = lastUsedOn;
}
