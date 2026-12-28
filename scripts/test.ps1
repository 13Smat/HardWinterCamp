
$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $RepoRoot 'HardWinterCamp'
$Unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
if (-not (Test-Path $Unity)) { $Unity = 'C:\Users\andys\Unity\6000.7.1f1\Editor\Unity.exe' }
$BundledDotnet = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Data\DotNetSdk\dotnet.exe'

function Get-Dotnet {
  $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
  if ($cmd) { return $cmd.Source }
  if (Test-Path $BundledDotnet) { return $BundledDotnet }
  throw 'No dotnet SDK found. Install the .NET 8 SDK or Unity 6000.7.1f1.'
}

$dotnet = Get-Dotnet
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
# The bundled SDK is .NET 10; the test project targets net8.0.
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'
& $dotnet test (Join-Path $RepoRoot 'tests\HardWinterCamp.Tests\HardWinterCamp.Tests.csproj') --nologo
exit $LASTEXITCODE
