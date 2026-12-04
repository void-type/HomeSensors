# Browser regression suites

Self-checking browser tests for UI flows that unit tests can't cover. They drive a local app with
[`playwright-cli`](https://github.com/microsoft/playwright-cli).

| Suite      | File                       | Covers |
|------------|----------------------------|--------|
| `lists`    | `list-pages.js`            | Every page loads with no error message and no failed API call, including a utility id left unset. Creates no data. |
| `errors`   | `error-responses.js`       | How the client shows a domain failure and a validation problem (both 400 problem details with `errors`), an unhandled exception (500 problem details with a trace ID), and a 500 with no body. Those responses are stubbed, nothing is saved. Also checks the server's 400 shapes with requests that are rejected before they save anything: a domain failure is `application/problem+json` keyed by the failure's UI handle (the camera upload without a file), a POST without the antiforgery token has a "security token" title, and binding errors are keyed by camelCase property names without `$.` (the empty key for the body). Also that a camera upload that isn't multipart reaches the action's own validation. |
| `guard`    | `unsaved-changes-guard.js` | Leave/unload prompt on the admin list pages and the utility bills grid, and that saving a new record leaves the page clean. |
| `shortcut` | `save-shortcut.js`         | Ctrl+S saves from inside a field on the same pages, and is ignored with a dialog open. |

## Running

1. Build the client into `src/HomeSensors.Web/wwwroot` (`build/build.ps1`, or `pnpm run build-only` in `src/ClientApp` after changing it).
2. Install the CLI once: `npm install -g @playwright/cli@latest`.
3. Run:

```powershell
./tests/e2e/run.ps1                       # all suites
./tests/e2e/run.ps1 -Suite errors         # one suite
./tests/e2e/run.ps1 -Suite guard -Only 'category,device'   # only some pages (guard and shortcut suites)
./tests/e2e/run.ps1 -NoPublish            # reuse the app published by the previous run
./tests/e2e/run.ps1 -Suite none -KeepRunning   # just start and seed the app, for manual checks
```

The runner prints each check as `PASS`/`FAIL` and exits non-zero if any check fails or a suite doesn't finish.

## Isolation

`run.ps1` starts the app itself, so a suite can't run against a development or production instance:

- It publishes the app and runs it with `ASPNETCORE_ENVIRONMENT=E2E`. User secrets only load in `Development`, so none do.
  Settings come from `src/HomeSensors.Web/appsettings.E2E.json`, which has no secrets: notifications and every worker
  (MQTT, Home Assistant, camera, alerts) are off and every host is invalid, so nothing is sent or read outside the machine.
- It uses its own LocalDB database, `HomeSensorsE2E`. The runner drops it, lets the app create it, and loads `seed.sql`
  (recent readings, utilities, bills and so on, relative to the current time) before each run. The database name and
  URL (`https://localhost:5003`) are fixed because the script drops the database.
- It refuses to start if something is already listening on that port, and stops unless the app returns the seeded data.
- It uses its own `playwright-cli` session (`homesensors-e2e`), so it doesn't touch a browser another project is using.

The app's output is in `artifacts/e2e` (`app-console.log` and the Serilog file).

## How it works

- Each suite is one `async (page) => { ... }` function run with `playwright-cli run-code`.
- The CLI can return before a script finishes (native `beforeunload` dialogs make it report a pending modal), so
  scripts save their results to `localStorage` under `e2eResults` and the runner polls that until it sees `DONE`.
- A fresh browser is opened per suite so one suite can't leave a dirty page behind for the next.
- Suites that save edit the seeded records and put them back, or create `zz-e2e-<timestamp>` records and delete them.

## Adding a suite

1. Copy the structure of an existing script: log with `PASS`/`FAIL` lines, `flush()` results, end with `DONE`.
2. Register it in the `$suites` table in `run.ps1` and the `-Suite` `ValidateSet`.
3. Make it clean up everything it creates, and prefer in-place cleanup over navigating away from a dirty page.
4. Add data it needs to `seed.sql`.
