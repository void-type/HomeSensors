namespace HomeSensors.Model.ApiKeys.Entities;

/// <summary>
/// A key that lets a script or integration call the API without a signed-in person. Only the hash of the key is stored.
/// </summary>
public class ApiKey
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public string KeyHash { get; set; } = null!;

    public string KeyPrefix { get; set; } = null!;

    public DateTimeOffset CreatedOn { get; set; }

    public DateTimeOffset? LastUsedOn { get; set; }
}
