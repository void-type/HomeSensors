namespace HomeSensors.Model.Users.Models;

public class UserSaveRequest
{
    public long Id { get; init; }

    public string Email { get; init; } = string.Empty;
}
