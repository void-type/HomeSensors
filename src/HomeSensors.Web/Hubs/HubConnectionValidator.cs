using HomeSensors.Model.Auth;
using HomeSensors.Web.Auth;
using System.Security.Claims;

namespace HomeSensors.Web.Hubs;

/// <summary>
/// Decides whether an open hub connection is still allowed: the person is still on the user list or the API key still exists.
/// </summary>
public class HubConnectionValidator(IServiceScopeFactory scopeFactory, AuthenticationSettings settings)
{
    public async Task<bool> IsValidAsync(TrackedHubConnection connection, CancellationToken cancellationToken)
    {
        var user = connection.Context.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        switch (user.FindFirstValue(AuthConstants.Claims.Method))
        {
            case AuthConstants.Methods.Disabled:
                return true;

            case AuthConstants.Methods.User:
                var email = user.FindFirstValue(ClaimTypes.Email);

                if (string.IsNullOrWhiteSpace(email))
                {
                    return false;
                }

                using (var scope = scopeFactory.CreateScope())
                {
                    return await AuthenticationEvents.FindUserAsync(scope.ServiceProvider, settings, email, cancellationToken) is not null;
                }

            case AuthConstants.Methods.ApiKey:
                if (connection.ApiKeyHash is null)
                {
                    return false;
                }

                using (var scope = scopeFactory.CreateScope())
                {
                    return await scope.ServiceProvider.GetRequiredService<IApiKeyStore>().FindAsync(connection.ApiKeyHash, cancellationToken) is not null;
                }

            default:
                return false;
        }
    }
}
