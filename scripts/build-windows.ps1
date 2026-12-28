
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

if (-not (Test-Path $Unity)) { throw 'Unity 6000.7.1f1 not found.' }
$logDir = Join-Path $RepoRoot 'playtest-output'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$log = Join-Path $logDir 'build-windows.log'
$args2 = @('-batchmode','-quit','-projectPath',('"' + $Project + '"'),'-executeMethod','HardWinterCamp.Editor.SceneGenerator.BuildWindows','-logFile',('"' + $log + '"'))
$p = Start-Process -FilePath $Unity -ArgumentList $args2 -PassThru -Wait
"Unity exit code: $($p.ExitCode)"
$errors = Select-String -Path $log -Pattern 'error CS|Build Finished, Result: Failure|Exception:' | ForEach-Object { $_.Line }
if ($errors) { $errors }
$exe = Join-Path $Project 'Builds\Windows\HardWinterCamp.exe'
if ($p.ExitCode -ne 0 -or -not (Test-Path $exe)) {
  "Build failed. See $log"
  exit 1
}
"Build OK: $exe"
