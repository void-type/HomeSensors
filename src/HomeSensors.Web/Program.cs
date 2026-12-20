using HomeSensors.Model;
using HomeSensors.Model.ApiKeys;
using HomeSensors.Model.Auth;
using HomeSensors.Model.Data;
using HomeSensors.Model.Users;
using HomeSensors.Web.Auth;
using HomeSensors.Web.Hubs;
using HomeSensors.Web.Startup;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Globalization;
using VoidCore.AspNet.Auth;
using VoidCore.AspNet.Configuration;
using VoidCore.AspNet.Health;
using VoidCore.AspNet.Logging;
using VoidCore.AspNet.Routing;
using VoidCore.AspNet.Security;
using VoidCore.Model.Configuration;

try
{
    var builder = WebApplication.CreateBuilder(args);
    var env = builder.Environment;
    var config = builder.Configuration;
    var services = builder.Services;

    builder.Host.UseDefaultServiceProvider((_, options) =>
    {
        options.ValidateScopes = true;
        options.ValidateOnBuild = true;
    });

    Log.Logger = new LoggerConfiguration()
        // Set a default logger if none configured or configuration not found.
        .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
        .ReadFrom.Configuration(config)
        .CreateLogger();

    builder.Host.UseSerilog();

    Log.Information("Configuring host for {Name} v{Version}", ThisAssembly.AssemblyTitle, ThisAssembly.AssemblyInformationalVersion);

    // Settings
    var settings = services.AddSettingsSingleton<WebApplicationSettings>(config, true);
    settings.Validate();
    services.AddSingleton<ApplicationSettings>(settings);

    // Authentication must be configured on purpose: either a provider or an explicit Disabled. A missing section stops the app from starting.
    var authenticationSettings = services.AddSettingsSingleton<AuthenticationSettings>(config);

    // The section is optional because an app with no policies only needs a signed-in user.
    var authorizationSettings = config.GetSection("Authorization").Get<AuthorizationSettings>() ?? new();
    services.AddSingleton(authorizationSettings);

    if (authenticationSettings.Disabled)
    {
        Log.Warning("Authentication is disabled. Every request acts as {User} with every role.", authenticationSettings.DisabledUserEmail);
    }

    // Infrastructure
    services.AddHttpContextAccessor();
    services.AddControllers();
    services.AddSpaSecurityServices(env);
    services.AddApiProblemDetails();
    services.AddSwagger(env);
    services.AddReverseProxySupport(config);
    services.AddSignalR(options => options.AddFilter<RevalidatingHubFilter>());

    // Authentication and authorization
    services.AddScoped<IAuthUserStore, AppUserAuthStore>();
    services.AddScoped<IApiKeyStore, ApiKeyStore>();
    services.AddAppAuthentication(env, authenticationSettings, authorizationSettings);

    // Dependencies
    services.AddHomeSensorsCommonServices(config);
    services.AddHomeSensorsWebServices(config);
    services.AddHomeSensorsHealthChecks(config);

    var app = builder.Build();

    // Apply pending migrations before hosted services (workers) start.
    // EF tooling aborts the host at Build(), so this doesn't run during dotnet ef commands.
    var contextFactory = app.Services.GetRequiredService<IDbContextFactory<HomeSensorsContext>>();
    await using (var context = await contextFactory.CreateDbContextAsync())
    {
        Log.Information("Applying database migrations.");
        await context.Database.MigrateAsync();
    }

    await app.EnsureBootstrapUsersAsync();

    // Middleware pipeline
    // First, so everything after it sees the scheme and IP address that the client used.
    app.UseForwardedHeaders();
    app.UseAlwaysOnShortCircuit();
    app.UseSpaExceptionPage(env);
    app.UseSecureTransport(env);
    app.UseSecurityHeaders(env, config);
    // The sign-in and signed-out pages need the styles before anyone is signed in.
    app.MapStaticAssets().AllowAnonymous();
    app.UseRouting();
    app.UseRequestLoggingScope();
    app.UseSerilogRequestLogging();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseCurrentUserLogging();
    app.UseSwaggerAndUi();
    app.MapHub<TemperaturesHub>("/hub/temperatures");
    // Anyone can see if the app is up. Details are only for signed-in users.
    app.MapHealthEndpoint(includeDetails: HealthCheckDetails.AuthenticatedUsers).AllowAnonymous();
    app.UseSpaEndpoints();

    Log.Information("Starting host.");
    await app.RunAsync();
    return 0;
}
catch (HostAbortedException)
{
    // For EF tooling, let the exception throw and the tooling will catch it.
    throw;
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly.");
    return 1;
}
finally
{
    Log.Information("Stopping host.");
    await Log.CloseAndFlushAsync();
}
