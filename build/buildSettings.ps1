$shortAppName = 'HomeSensors'
$projectName = "$shortAppName"

$webClientProjectFolder = './src/ClientApp'
$testProjectFolder = "./tests/$projectName.Test"
$modelProjectFolder = "./src/$projectName.Model"
$webProjectFolder = "./src/$projectName.Web"

$webReleaseFolder = './artifacts/dist/release/web'

# Packages stay within their current major version, so moving to a new target framework generation is a deliberate edit.
$outdatedArgs = @('--version-lock', 'Major')

$webDirectoryProduction = "\\server2\DeployedApps\apps\$projectName.Web"
$webSettingsProduction = "\\server2\Servers\AppConfigs\$projectName\Web\appsettings.Production.json"

$dbMigrationArgs = @(
  '--project', (Resolve-Path "$PSScriptRoot/../$modelProjectFolder" | Select-Object -ExpandProperty Path),
  '--startup-project', (Resolve-Path "$PSScriptRoot/../$webProjectFolder" | Select-Object -ExpandProperty Path)
)
