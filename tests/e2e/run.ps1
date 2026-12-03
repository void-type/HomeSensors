<#
.SYNOPSIS
  Runs the browser regression suites in this folder against an isolated local HomeSensors.

.DESCRIPTION
  Starts the web app itself in the E2E environment (appsettings.E2E.json). That environment doesn't load user secrets,
  uses the HomeSensorsE2E LocalDB database, and has notifications and every worker turned off, so nothing reaches the
  MQTT broker, Home Assistant or SMTP. The database is dropped and recreated (the app applies its migrations at
  startup), then seeded with seed.sql, before each run.

  Requires `playwright-cli` on the PATH and the client built into src\HomeSensors.Web\wwwroot
  (build\build.ps1, or `pnpm run build-only` in src\ClientApp after changing the client).

.PARAMETER Suite
  Which suite to run. Defaults to all. "none" only starts and seeds the app (use with -KeepRunning).

.PARAMETER Only
  Comma-separated entity keys to restrict the guard and shortcut suites to while iterating.

.PARAMETER TimeoutMinutes
  How long to wait for each suite before giving up.

.PARAMETER KeepRunning
  Leave the app running after the suites finish, for manual checks against the seeded E2E database.

.PARAMETER NoPublish
  Reuse the app published by the previous run instead of publishing again. Only for iterating on the suites.
#>
[CmdletBinding()]
param(
  [ValidateSet('all', 'none', 'lists', 'errors', 'guard', 'shortcut')]
  [string] $Suite = 'all',
  [string] $Only = '',
  [int] $TimeoutMinutes = 10,
  [switch] $KeepRunning,
  [switch] $NoPublish
)

$suites = [ordered]@{
  lists    = 'list-pages.js'
  errors   = 'error-responses.js'
  guard    = 'unsaved-changes-guard.js'
  shortcut = 'save-shortcut.js'
}

# The database name and URL are fixed on purpose: this script drops the database.
$databaseName = 'HomeSensorsE2E'
$masterConnection = 'Server=(LocalDb)\MSSQLLocalDB;Database=master;Integrated Security=true;'
$baseUrl = 'https://localhost:5003'
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot '../..')
$webFolder = Join-Path $repoRoot 'src/HomeSensors.Web'
$e2eFolder = Join-Path $repoRoot 'artifacts/e2e'

if (-not (Get-Command playwright-cli -ErrorAction SilentlyContinue)) {
  throw 'playwright-cli was not found on the PATH. Install it with: npm install -g @playwright/cli@latest'
}

if (-not (Test-Path (Join-Path $webFolder 'wwwroot/.vite/manifest.json'))) {
  throw 'The client is not built into src/HomeSensors.Web/wwwroot. Run build/build.ps1, or `pnpm run build-only` in src/ClientApp.'
}

if (Get-NetTCPConnection -LocalPort ([uri]$baseUrl).Port -State Listen -ErrorAction SilentlyContinue) {
  throw "Something is already listening on $baseUrl. Stop it first so the suites can't run against another instance."
}

function Invoke-Sql([string] $connectionString, [string] $sql) {
  $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
  try {
    $connection.Open()
    $command = $connection.CreateCommand()
    $command.CommandText = $sql
    $command.CommandTimeout = 120
    [void] $command.ExecuteNonQuery()
  } finally {
    $connection.Dispose()
  }
}

New-Item -ItemType Directory -Path $e2eFolder -Force | Out-Null
$snapshotsFolder = Join-Path $e2eFolder 'snapshots'
New-Item -ItemType Directory -Path $snapshotsFolder -Force | Out-Null

Write-Host "== Resetting $databaseName"
Invoke-Sql $masterConnection @"
IF DB_ID(N'$databaseName') IS NOT NULL
BEGIN
  ALTER DATABASE [$databaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
  DROP DATABASE [$databaseName];
END
"@

Write-Host '== Starting the app (E2E environment)'
# Run the published output: that is how the app is deployed, and static asset compression only works from a publish folder.
# appsettings.*.json files are never published, so copy the E2E settings in.
$appFolder = Join-Path $e2eFolder 'app'
if (-not $NoPublish) {
  Remove-Item $appFolder -Recurse -Force -ErrorAction SilentlyContinue
  # Work around dotnet build crashing on NBGV's shared PrivateP2PCaching.proj (dotnet/sdk#54552).
  $env:NBGV_CacheMode = 'None'
  dotnet publish (Join-Path $repoRoot 'src/HomeSensors.Web') --configuration Release --output $appFolder --nologo --verbosity quiet
  if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
}
Copy-Item (Join-Path $webFolder 'appsettings.E2E.json') $appFolder -Force

$env:ASPNETCORE_ENVIRONMENT = 'E2E'
# Environment variables outrank appsettings.E2E.json, so one set in the caller's shell (a connection string, a worker or
# notification switch, an MQTT or Home Assistant host) would defeat the isolation. Start the app without them.
$overrides = Get-ChildItem Env: | Where-Object { $_.Name -match '^(ConnectionStrings|Workers|Mqtt|Notifications|HomeAssistant|CameraSnapshots|HealthChecks|Serilog|VueDevServer)__|^(Name|BaseUrl)$' }
foreach ($override in $overrides) {
  Write-Warning "Ignoring the $($override.Name) environment variable for the E2E app."
  Remove-Item "Env:$($override.Name)"
}
$appLog = Join-Path $e2eFolder 'app-console.log'
$app = Start-Process dotnet -ArgumentList 'HomeSensors.Web.dll', '--urls', $baseUrl `
  -WorkingDirectory $appFolder -PassThru -WindowStyle Hidden `
  -RedirectStandardOutput $appLog -RedirectStandardError (Join-Path $e2eFolder 'app-console-error.log')

$failed = $false

# A named session, so the suites never share (or close) the default browser another project's runs may be using.
$session = '-s=homesensors-e2e'

# playwright-cli writes snapshots and logs into the current directory, so keep them out of the repo.
Push-Location ([System.IO.Path]::GetTempPath())

try {
  $deadline = (Get-Date).AddMinutes(3)
  $ready = $false
  while ((Get-Date) -lt $deadline -and -not $app.HasExited) {
    Start-Sleep -Seconds 2
    try {
      $ready = (Invoke-WebRequest "$baseUrl/api/app/version" -SkipCertificateCheck -TimeoutSec 5).StatusCode -eq 200
    } catch {
      $ready = $false
    }
    if ($ready) { break }
  }
  if (-not $ready) { throw "The app did not start. See $appLog" }

  Write-Host '== Seeding'
  $seed = (Get-Content (Join-Path $PSScriptRoot 'seed.sql') -Raw).Replace('__SNAPSHOTS_PATH__', $snapshotsFolder.Replace("'", "''"))
  Invoke-Sql ($masterConnection.Replace('Database=master', "Database=$databaseName")) $seed

  # Prove the app is on the seeded E2E database before anything runs against it.
  $categories = (Invoke-WebRequest "$baseUrl/api/categories/all" -SkipCertificateCheck).Content
  if ($categories -notmatch 'e2e-seed') {
    throw 'The app did not return the seeded E2E data. Refusing to run the suites.'
  }

  $selected = switch ($Suite) { 'all' { $suites.Keys } 'none' { @() } default { @($Suite) } }

  foreach ($name in $selected) {
    $script = Join-Path $PSScriptRoot $suites[$name]
    Write-Host "== $name ($($suites[$name]))"

    # A fresh browser per suite, so a suite that stops mid-way can't leave a dirty page or dialog behind.
    playwright-cli $session close 2>&1 | Out-Null
    playwright-cli $session open $baseUrl 2>&1 | Out-Null
    playwright-cli $session localstorage-delete e2eResults 2>&1 | Out-Null
    if ($Only) {
      playwright-cli $session localstorage-set e2eOnly $Only 2>&1 | Out-Null
    }
    # run-code can return before the script ends (native dialogs make the CLI report a modal state),
    # so run it in the background and poll the results the script saves to localStorage.
    $job = Start-Job -ScriptBlock {
      param($file, $session)
      playwright-cli $session run-code --filename=$file 2>&1 | Out-Null
    } -ArgumentList $script, $session

    $results = ''
    $suiteDeadline = (Get-Date).AddMinutes($TimeoutMinutes)
    while ((Get-Date) -lt $suiteDeadline) {
      Start-Sleep -Seconds 5
      $results = (playwright-cli $session localstorage-get e2eResults 2>&1 | Out-String)
      if ($results -match '(?m)^DONE\s*$') { break }
    }

    Remove-Job $job -Force -ErrorAction SilentlyContinue

    $lines = ($results -replace '^e2eResults=', '') -split "`r?`n" | Where-Object { $_ -match '^(PASS|FAIL)' }
    $lines | ForEach-Object { Write-Host $_ -ForegroundColor $(if ($_ -like 'FAIL*') { 'Red' } else { 'DarkGreen' }) }

    $failures = @($lines | Where-Object { $_ -like 'FAIL*' }).Count
    $finished = $results -match '(?m)^DONE\s*$'
    Write-Host ("{0}: {1} passed, {2} failed{3}" -f $name, ($lines.Count - $failures), $failures, $(if ($finished) { '' } else { ' (timed out before finishing)' }))

    if ($failures -gt 0 -or -not $finished) { $failed = $true }
  }
} finally {
  playwright-cli $session close 2>&1 | Out-Null
  Pop-Location
  if ($KeepRunning -and -not $app.HasExited) {
    Write-Host "== Leaving the app running at $baseUrl (stop process $($app.Id) when finished)"
  } elseif (-not $app.HasExited) {
    # dotnet run starts the app as a child process, so stop the whole tree.
    Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
    Get-CimInstance Win32_Process -Filter "ParentProcessId=$($app.Id)" -ErrorAction SilentlyContinue |
      ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
  }
}

if ($failed) { exit 1 }
