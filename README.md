# HomeSensors

[![License](https://img.shields.io/github/license/void-type/HomeSensors.svg)](https://github.com/void-type/HomeSensors/blob/main/LICENSE.txt)
[![ReleaseVersion](https://img.shields.io/github/release/void-type/HomeSensors.svg)](https://github.com/void-type/HomeSensors/releases)
[![Build Status](https://github.com/void-type/HomeSensors/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/void-type/HomeSensors/actions/workflows/build.yml)

A solution to gather data from various sensors and display it. Built using ASP.NET Core and Vue.

## Features

HomeSensors.Service - A service for performing scheduled or continuous actions.

- Gathers temperature data from an external MQTT feed using MQTTnet.
    - Can auto discover new devices if subscribed to a parent topic such as "rtl_433/#" or a make/model like "rtl_433/Acurite-986/#". You just need to add a location once the device is discovered. To disable auto-discovery, subscribe to your particular device's feed.
    - There are scripts to setup an SDR, RTL_433 and Mosquitto on a Raspberry PI in the build folder.
    - Home Assistant entities can be published to the same feed. See the automation in `build/home-assistant`.
- Performs temperature limit checks per-location. Will notify via email when limit is exceeded.
- Alerts by email when a temperature device goes inactive or has a low battery. Individual devices can be excluded from inactive alerts.
- Watches water leak sensors (such as Zigbee2MQTT devices) on the MQTT feed and emails on a leak, a low battery or an inactive sensor.
- Records heating and cooling (HVAC) actions from a Home Assistant thermostat entity.
- Compresses historical data (> 30 days ago) into 5 minute interval averages. This can save significant space as some of these sensors can poll every few seconds.

HomeSensors.Web - A web app for working with the data.

- Shows live current readings on a dashboard via SignalR. If a reading is out of limit, a warning indicator flashes.
- Locations can be grouped into categories, given a graph color, and hidden.
- Time series line graph with selectable date range and locations using Chart.js, with optional humidity and shaded heating and cooling periods.
- Time series also populates a table showing min, max and average temps of each location queried.
- Camera snapshots: Home Assistant (or anything that can post a file) uploads interval snapshots for each camera through the API. A snapshot page browses them on a timeline with thumbnails, which are generated in the background. See the automation in `build/home-assistant`.
- Tracks monthly utility cost and usage (gas, electric, water, or any utility you add under Admin > Utility Setup). Enter bills on a year grid, then compare months across years and years against each other on the Utilities page.
  - To load history from a spreadsheet, see `build/import/importUtilities.ps1`.
- Admin pages for temperature devices and locations, categories, water leak devices, cameras, email recipients and MQTT discovery.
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

Pending migrations are applied automatically when the web app starts, including after deployment. The service doesn't migrate, so start the web app before the service.

Use the `dbApplyMigration.ps1` script to create or update the database without starting the web app.

Use the `dbCreateMigration.ps1` script to create a migration after you make changes to the DbContext or models.

## Deploy initial

Run the rtl_433.sh script by hand, section-by-section to setup RTL_433 as a service and an MQTT server. This can be on a remote device. I'm using a Raspberry Pi with Nooelec NESDR Mini 2+.

Run ./build/build.ps1.

Run the web and service deploy scripts from the code repo to get the code and settings on an app server with .NET, SQL Server and IIS. For the deployment scripts to work, you'll need the file shares for the deployed files and settings. I use Windows File Shares. You can adjust these paths in the buildSettings.ps1 script.

Start the web app to create the database (see the database section above).

Run the registerService script on the server to get the service going to read the MQTT feed.

Make an IIS website pointing to the web app folder.

## Deploy updates

CI runs on [GitHub Actions](https://github.com/void-type/HomeSensors/actions/workflows/build.yml). To tag and create a GitHub release, run the Release workflow manually on main. The release notes list the commit subjects since the previous release tag (`build/releaseNotes.ps1`). Start a commit subject with `[skip notes]` to leave it out. Deployment is done from a local build.

Run ./build/build.ps1

Migrations are applied when the web app starts after deployment. Be sure to try these in a test environment in case there's data loss!

Run the following  on the service server as an administrator. This will stop the service and pause so you can deploy, then it will restart the service.

```PowerShell
Get-Service HomeSensors | Stop-Service; pause; Get-Service HomeSensors | Start-Service
```

Run the web and service deploy scripts from the code repo to get the code and settings on the app server.

The web app should come online after the deployment and apply any migrations. Load the site once if it's idle, then hit enter on your "Get-Service" prompt to start the service.

## Health Check

`GET /health` on the web app returns 200 when healthy and 503 when unhealthy. The JSON body lists each check. The description and any error message of each check are included, so an external monitor can alert on it and relay the details. VoidCore 18 hides them by default; `MapHealthEndpoint(includeDetails: HealthCheckDetails.Everyone)` in `Program.cs` turns them on for everyone until the app has authentication. Then switch it to `HealthCheckDetails.AuthenticatedUsers`.

- `database` verifies the database connection.
- `temperature-readings` verifies that a reading was recorded recently. Because the service has no endpoint of its own, this also detects a stopped service or MQTT worker. Configure it under `HealthChecks` (see appsettings.example.json). The defaults are enabled with a 30 minute limit.

The error messages can include server names, so only expose this endpoint to trusted monitors.
