namespace HomeSensors.Model.Users.Models;

public class UserResponse(long id, string email, string? displayName, DateTimeOffset? lastSignInOn)
{
    public long Id { get; } = id;

    public string Email { get; } = email;

    public string? DisplayName { get; } = displayName;

    public DateTimeOffset? LastSignInOn { get; } = lastSignInOn;
}
