namespace HomeSensors.Model.ApiKeys.Models;

/// <summary>
/// The only time the full key is available. Only its hash is stored.
/// </summary>
public class ApiKeyCreateResponse(long id, string message, string key)
{
    public long Id { get; } = id;

    public string Message { get; } = message;

    public string Key { get; } = key;
}
