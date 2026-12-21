# HomeSensors

[![License](https://img.shields.io/github/license/void-type/HomeSensors.svg)](https://github.com/void-type/HomeSensors/blob/main/LICENSE.txt)
[![ReleaseVersion](https://img.shields.io/github/release/void-type/HomeSensors.svg)](https://github.com/void-type/HomeSensors/releases)
[![Build Status](https://github.com/void-type/HomeSensors/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/void-type/HomeSensors/actions/workflows/build.yml)

A solution to gather data from various sensors and display it. Built using ASP.NET Core and Vue.

## Features

HomeSensors.Web - A web app that gathers the data and works with it.

Background workers:

- Gathers temperature data from an external MQTT feed using MQTTnet.
    - To add a device, find its topic under Admin > MQTT discovery, which accepts wildcards such as "rtl_433/#". Then add a temperature device with that exact topic and give it a location. Readings from other topics are ignored.
    - There are scripts to setup an SDR, RTL_433 and Mosquitto on a Raspberry PI in the build folder.
    - Home Assistant entities can be published to the same feed. See the automation in `build/home-assistant`.
- Performs temperature limit checks per-location. Will notify via email when limit is exceeded.
- Alerts by email when a temperature device goes inactive or has a low battery. Individual devices can be excluded from inactive alerts.
- Watches water leak sensors (such as Zigbee2MQTT devices) on the MQTT feed and emails on a leak, a low battery or an inactive sensor.
- Records heating and cooling (HVAC) actions from a Home Assistant thermostat entity.
- Compresses historical data (> 30 days ago) into 5 minute interval averages. This can save significant space as some of these sensors can poll every few seconds.

Web UI and API:

- Shows live current readings on a dashboard via SignalR. If a reading is out of limit, a warning indicator flashes.
- Locations can be grouped into categories, given a graph color, and hidden.
- Time series line graph with selectable date range and locations using Chart.js, with optional humidity and shaded heating and cooling periods.
- Time series also populates a table showing min, max and average temps of each location queried.
- Camera snapshots: Home Assistant (or anything that can post a file) uploads interval snapshots for each camera through the API. A snapshot page browses them on a timeline with thumbnails, which are generated in the background. See the automation in `build/home-assistant`.
- Tracks monthly utility cost and usage (gas, electric, water, or any utility you add under Admin > Utility Setup). Enter bills on a year grid, then compare months across years and years against each other on the Utilities page.
  - To load history from a spreadsheet, see `build/import/importUtilities.ps1`.
- Admin pages for temperature devices and locations, categories, water leak devices, cameras, email recipients and MQTT discovery.
- Sign in with any OpenID Connect provider, such as Google. Manage who can sign in and API keys for Home Assistant and scripts from the user menu.
- API data is cached using FusionCache.
- Web API is automatically documented using Swagger.

ClientApp - A browser frontend for HomeSensors.Web.

- Uses swagger-typescript-api to generate an API client from the swagger endpoint.
- Settings under the user name for temperature unit, show/hide humidity, and dark theme.
- Responsive UI made with Bootstrap grid.

## Build tools

You can use the [.NET SDK](https://dot.net/download), [Node.js](https://nodejs.org/) 24 or newer and [pnpm](https://pnpm.io/installation) to build and run the source. The pnpm version is pinned in `src/ClientApp/package.json` and pnpm switches to it automatically.

The client app uses pnpm with supply-chain settings in `src/ClientApp/pnpm-workspace.yaml`: new releases wait 3 days before they install, dependency build scripts are blocked unless allowed, and the build fails on known vulnerabilities and bad registry signatures. Run `./build/updateDependencies.ps1` to update dependencies.

## Tests

`./build/build.ps1` runs the unit tests. Browser regression suites in `tests/e2e` run the published web app against its own seeded LocalDB database with notifications and every worker turned off, so nothing leaves the machine. See [tests/e2e/README.md](tests/e2e/README.md).

## Database

This project uses Entity Framework Code First.

Pending migrations are applied automatically when the web app starts, including after deployment.

Use the `dbApplyMigration.ps1` script to create or update the database without starting the web app.

Use the `dbCreateMigration.ps1` script to create a migration after you make changes to the DbContext or models.

## Deploy initial

Run `build/mqtt-server/setup.sh` by hand, section-by-section, to set up an MQTT server, RTL_433 and Zigbee2MQTT. This can be on a remote device. I'm using a Raspberry Pi with Nooelec NESDR Mini 2+.

Run `./build/build.ps1`.

Run the web deploy script from the code repo to get the code and settings on an app server with .NET, SQL Server and IIS. For the deployment script to work, you'll need the file shares for the deployed files and settings. I use Windows File Shares. You can adjust these paths in the `buildSettings.ps1` script.

On the app server, run `build/setupWebServer.ps1` to enable IIS, then `build/setupWebSite.ps1` to make the website. The workers run inside the web app, so IIS has to keep it running: the script sets the app pool to always running with no idle timeout or scheduled recycle, turns off overlapped recycle, and preloads the site.

The first start creates the database (see the database section above). On the first deploy, the deploy script's health warning is expected because the site doesn't exist yet.

## Deploy updates

CI runs on [GitHub Actions](https://github.com/void-type/HomeSensors/actions/workflows/build.yml). To tag and create a GitHub release, run the Release workflow manually on main. The release notes list the commit subjects since the previous release tag (`build/releaseNotes.ps1`). Start a commit subject with `[skip notes]` to leave it out. Deployment is done from a local build.

Run `./build/build.ps1`, then `./build/deployWebToProduction.ps1`.

The deploy script requests `/health` afterward, because IIS doesn't preload the app again after a deploy and the workers stay stopped until a request arrives.

Migrations are applied when the web app starts after deployment. Be sure to try these in a test environment in case there's data loss!

### Upgrading from version 20 or older

Version 21 removes HomeSensors.Service. The web app runs all of the workers.

1. On the server, stop and delete the service. Running both records data twice and sends duplicate emails.

   Use PowerShell 7 as an administrator.

   ```powershell
   Stop-Service HomeSensors; Remove-Service HomeSensors
   ```

2. In the web app's production settings, make sure `Mqtt`, `HomeAssistant`, `Notifications` and `Workers` hold what the service's settings had, and that no worker the service ran has `IsEnabled` set to `false`. Edit the settings file that the deploy script copies, not the deployed copy. The thermostat worker's section is `Workers:HvacActions`.
3. Make sure IIS keeps the web app running. For a site made before version 21, enable the `IIS-ApplicationInit` Windows feature, set the app pool's start mode to `AlwaysRunning`, its idle timeout and regular recycle interval to 0, and disable overlapped recycle. Then turn on preload for the site. Overlapped recycle would run two sets of workers at once.
4. Delete the service's deployed folder and settings.

## Maintenance

`build/cleanup/removeDuplicateSnapshots.ps1` removes camera snapshots that repeat the one before them, along with their thumbnails. Run it on the server with the snapshots folder and the thumbnail cache, first with `-WhatIf`:

```powershell
./build/cleanup/removeDuplicateSnapshots.ps1 -OriginalsPath <snapshots> -ThumbnailsPath <thumbnail cache> -WhatIf
```

## Authentication

Sign-in uses OpenID Connect with a cookie session, so any provider with a discovery document works (Google, Pocket ID, Authentik, Keycloak, and others). The provider proves who someone is and the app's own user list decides who has access. Manage the list from the user menu. The first user comes from `Authentication:BootstrapEmails`, which adds missing emails at startup. Bootstrap users are permanent: the app can't delete them or change their email until you remove them from the setting and restart.

Set these in user secrets or the production environment, not in source control:

```jsonc
"Authentication": {
  "Authority": "https://accounts.google.com",
  "ClientId": "...",
  "ClientSecret": "...",
  "BootstrapEmails": ["you@example.com"]
}
```

Register `https://<host>/signin-oidc` as the redirect URI at the provider. Optional settings are in `AuthenticationSettings`, including the scopes, the email and name claims, `RequireVerifiedEmail`, `Prompt`, `SessionLifetime`, and `DataProtectionKeysPath`. Set `DataProtectionKeysPath` where the default key location doesn't last, such as a container, or everyone is signed out on each deploy.

The web app won't start unless a provider is configured or `Authentication:Disabled` is `true`. Disabled mode treats every request as `Authentication:DisabledUserEmail` with every role, for local development and the E2E tests. Swagger is protected like everything else, so set `Authentication:Disabled` when running `pnpm generate-api-client`.

Home Assistant and scripts use an API key instead of signing in. Create one from the user menu and send it in the `X-Api-Key` header, as in `build/home-assistant`. Only a hash is stored, so the key is shown once. Requests with a key skip the antiforgery token and can't use the endpoints that manage users and keys (`[InteractiveOnly]`). The SignalR hub uses the sign-in cookie.

The web app can run behind a proxy that ends TLS, such as Caddy. It reads `X-Forwarded-Proto` and `X-Forwarded-For` from trusted proxies only, and the proxy must pass the original `Host` header. A proxy on the same machine is trusted without any settings. When the proxy is on another machine or the app runs in a container, add the proxy's IP address or network to `ReverseProxy:TrustedProxies`, for example `["192.168.1.10", "172.16.0.0/12"]`. If the provider rejects sign-in because the redirect URI starts with `http://`, the proxy isn't trusted or isn't sending `X-Forwarded-Proto`.

## Health Check

`GET /health` on the web app returns 200 when healthy or degraded and 503 when unhealthy. A monitor has to read `status` in the JSON body to catch a degraded check. The body lists each check. Anyone can request it so external monitors work without signing in, but the description and any error message of each check are only included for signed-in users, including a request with an API key. VoidCore 18 hides them by default; `MapHealthEndpoint(includeDetails: HealthCheckDetails.AuthenticatedUsers)` in `Program.cs` turns them on for signed-in users.

- `database` verifies the database connection.
- `temperature-readings` verifies that a reading was recorded recently. This also detects a stopped MQTT worker. The default limit is 30 minutes (`MaxReadingAgeMinutes`).
- `temperature-summaries` reports degraded when a reading is still unsummarized `SummaryGraceDays` (default 1) after `Workers:SummarizeTemperatureReadings:SummarizeCutoffDays`. Use at least 1 grace day.
- `camera-snapshots` reports degraded when a camera that isn't hidden has no snapshot newer than `MaxSnapshotAgeMinutes` (default 240). The folder scan is reused for `SnapshotScanCacheSeconds` (default 60). The upload rejects an image identical to the camera's previous snapshot, so a camera that keeps sending the same picture counts as stale. Snapshot file names hold the uploader's local time, so run the web app in the same time zone, for example by setting `TZ` in a container.

The last three checks are on by default. Turn them off and set their limits under `HealthChecks` (see appsettings.example.json).

The error messages can include server names, so only expose this endpoint to trusted monitors.
