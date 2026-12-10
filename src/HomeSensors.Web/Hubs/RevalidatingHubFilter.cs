using HomeSensors.Model.Auth;
using HomeSensors.Web.Auth;
using Microsoft.AspNetCore.SignalR;

namespace HomeSensors.Web.Hubs;

/// <summary>
/// Tracks hub connections and checks the caller is still allowed before each hub method runs. Connections that only receive pushes
/// never call a method, so <see cref="HubConnectionSweeper"/> checks those.
/// </summary>
public class RevalidatingHubFilter(HubConnectionRegistry registry, HubConnectionValidator validator, AuthenticationSettings settings) : IHubFilter
{
    public Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        registry.Add(new TrackedHubConnection(context.Context, GetApiKeyHash(context.Context)));

        return next(context);
    }

    public Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
    {
        registry.Remove(context.Context.ConnectionId);

        return next(context, exception);
    }

    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        if (registry.TryGet(invocationContext.Context.ConnectionId, out var connection)
            && !await validator.IsValidAsync(connection, invocationContext.Context.ConnectionAborted))
        {
            registry.Remove(invocationContext.Context.ConnectionId);
            invocationContext.Context.Abort();

            throw new HubException("You're no longer signed in.");
        }

        return await next(invocationContext);
    }

    // The key is only in the request that opened the connection, so keep its hash to check the key again later.
    private string? GetApiKeyHash(HubCallerContext context)
    {
        if (context.User?.HasClaim(AuthConstants.Claims.Method, AuthConstants.Methods.ApiKey) != true)
        {
            return null;
        }

        var key = context.GetHttpContext()?.Request.Headers[settings.ApiKeyHeader].ToString().Trim();

        return string.IsNullOrEmpty(key) ? null : ApiKeyGenerator.Hash(key);
    }
}
