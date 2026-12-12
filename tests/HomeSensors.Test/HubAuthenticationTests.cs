using HomeSensors.Model.Auth;
using HomeSensors.Web.Auth;
using HomeSensors.Web.Hubs;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using VoidCore.AspNet.Auth;
using VoidCore.AspNet.Security;
using Xunit;

namespace HomeSensors.Test;

public sealed class HubAuthenticationTests : IAsyncLifetime
{
    private const string ApiKey = "vk_hub-test-key";

    private readonly HubTestStore _store = new();
    private IHost _host = null!;
    private TestServer _server = null!;

    public async Task InitializeAsync()
    {
        _host = await new HostBuilder()
            .ConfigureWebHost(webHost => webHost
                .UseTestServer()
                .UseEnvironment(Environments.Production)
                .ConfigureServices((context, services) => ConfigureServices(context.HostingEnvironment, services))
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseAuthentication();
                    app.UseAuthorization();
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.MapControllers();
                        endpoints.MapHub<TestHub>("/hub/test");
                    });
                }))
            .StartAsync();

        _server = _host.GetTestServer();
    }

    public async Task DisposeAsync()
    {
        await _host.StopAsync();
        _host.Dispose();
    }

    [Fact]
    public async Task An_anonymous_connection_is_refused()
    {
        await using var connection = CreateConnection();

        await Assert.ThrowsAnyAsync<Exception>(() => connection.StartAsync());
    }

    [Fact]
    public async Task A_removed_user_is_stopped_on_their_next_call_and_disconnected()
    {
        var closed = new TaskCompletionSource();
        await using var connection = CreateConnection(cookie: await SignIn("jeff@example.com"));
        connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        await connection.StartAsync();

        Assert.Equal("pong", await connection.InvokeAsync<string>("Ping"));

        _store.Emails.Clear();

        // The connection is closed with the call, so the client sees it fail instead of an error message.
        await Assert.ThrowsAnyAsync<Exception>(() => connection.InvokeAsync<string>("Ping"));
        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HubConnectionState.Disconnected, connection.State);
    }

    [Fact]
    public async Task A_removed_user_who_only_listens_is_disconnected_by_the_sweep()
    {
        var closed = new TaskCompletionSource();
        await using var connection = CreateConnection(cookie: await SignIn("jeff@example.com"));
        connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        await connection.StartAsync();

        // StartAsync returns once the handshake completes, which can be before the server registers the connection. A call only runs after.
        Assert.Equal("pong", await connection.InvokeAsync<string>("Ping"));
        var sweeper = _host.Services.GetRequiredService<HubConnectionSweeper>();

        await sweeper.SweepAsync(CancellationToken.None);
        Assert.False(closed.Task.IsCompleted);

        _store.Emails.Clear();
        await sweeper.SweepAsync(CancellationToken.None);

        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(HubConnectionState.Disconnected, connection.State);
    }

    [Fact]
    public async Task An_api_key_can_connect_but_cannot_call_interactive_methods_and_is_dropped_when_deleted()
    {
        var closed = new TaskCompletionSource();
        await using var connection = CreateConnection(apiKey: ApiKey);
        connection.Closed += _ =>
        {
            closed.TrySetResult();
            return Task.CompletedTask;
        };
        await connection.StartAsync();

        Assert.Equal("pong", await connection.InvokeAsync<string>("Ping"));
        await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync<string>("Manage"));

        _store.ApiKeyExists = false;
        await _host.Services.GetRequiredService<HubConnectionSweeper>().SweepAsync(CancellationToken.None);

        await closed.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public async Task A_person_can_call_interactive_methods()
    {
        await using var connection = CreateConnection(cookie: await SignIn("jeff@example.com"));
        await connection.StartAsync();

        Assert.Equal("ok", await connection.InvokeAsync<string>("Manage"));
    }

    private async Task<string> SignIn(string email)
    {
        using var client = _server.CreateClient();
        var response = await client.GetAsync(new Uri($"/api/auth-test/sign-in?email={email}", UriKind.Relative));

        return response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
    }

    private HubConnection CreateConnection(string? cookie = null, string? apiKey = null)
    {
        return new HubConnectionBuilder()
            .WithUrl(new Uri(_server.BaseAddress, "/hub/test"), options =>
            {
                // WebSockets authenticate once when they connect, like the browser's default transport. Long polling sends every message as
                // a normal request, which the cookie check already covers.
                options.Transports = HttpTransportType.WebSockets;
                options.HttpMessageHandlerFactory = _ => _server.CreateHandler();
                options.WebSocketFactory = async (context, cancellationToken) =>
                {
                    var client = _server.CreateWebSocketClient();
                    client.ConfigureRequest = request =>
                    {
                        if (cookie is not null)
                        {
                            request.Headers.Cookie = cookie;
                        }

                        if (apiKey is not null)
                        {
                            request.Headers["X-Api-Key"] = apiKey;
                        }
                    };

                    return await client.ConnectAsync(context.Uri, cancellationToken);
                };

                if (cookie is not null)
                {
                    options.Headers["Cookie"] = cookie;
                }

                if (apiKey is not null)
                {
                    options.Headers["X-Api-Key"] = apiKey;
                }
            })
            .Build();
    }

    private void ConfigureServices(IHostEnvironment environment, IServiceCollection services)
    {
        var settings = new AuthenticationSettings
        {
            Authority = "https://idp.example.com",
            ClientId = "id",
            ClientSecret = "secret",
            UserRefreshInterval = TimeSpan.Zero,
        };

        services.AddSpaSecurityServices(environment);
        services.AddControllers().AddApplicationPart(typeof(HubAuthenticationTests).Assembly);
        services.AddSingleton<IAuthUserStore>(_store);
        services.AddSingleton<IApiKeyStore>(_store);
        services.AddAppAuthentication(environment, settings, new AuthorizationSettings());

        // Skips fetching the provider's discovery document, which isn't reachable from tests.
        services.PostConfigure<OpenIdConnectOptions>(AuthConstants.Schemes.Oidc, options =>
            options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                new OpenIdConnectConfiguration { AuthorizationEndpoint = "https://idp.example.com/authorize" }));

        services.AddSignalR(options => options.AddFilter<RevalidatingHubFilter>());
        services.AddSingleton<HubConnectionRegistry>();
        services.AddSingleton<HubConnectionValidator>();
        services.AddSingleton<HubConnectionSweeper>();
    }

    private sealed class HubTestStore : IAuthUserStore, IApiKeyStore
    {
        public HashSet<string> Emails { get; } = ["jeff@example.com"];

        public bool ApiKeyExists { get; set; } = true;

        public Task<AuthUser?> SignInAsync(ExternalLogin login, CancellationToken cancellationToken)
        {
            return FindAsync(login.Email, cancellationToken);
        }

        public Task<AuthUser?> FindAsync(string email, CancellationToken cancellationToken)
        {
            return Task.FromResult(Emails.Contains(email) ? new AuthUser(email, null, []) : null);
        }

        public Task EnsureUsersAsync(IReadOnlyCollection<string> emails, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        Task<ApiKeyIdentity?> IApiKeyStore.FindAsync(string keyHash, CancellationToken cancellationToken)
        {
            return Task.FromResult(ApiKeyExists && keyHash == ApiKeyGenerator.Hash(ApiKey) ? new ApiKeyIdentity("Script", []) : null);
        }
    }
}

public class TestHub : Hub
{
    public string Ping() => "pong";

    [InteractiveOnly]
    public string Manage() => "ok";
}
