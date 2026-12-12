namespace HomeSensors.Model.Users.Entities;

/// <summary>
/// A person who is allowed to sign in. Access is granted by email and the identity provider's issuer and subject are bound on first sign-in.
/// </summary>
public class AppUser
{
    public long Id { get; set; }

    public string Email { get; set; } = null!;

    public string? DisplayName { get; set; }

    public string? ExternalIssuer { get; set; }

    public string? ExternalSubject { get; set; }

    public DateTimeOffset? LastSignInOn { get; set; }
}
