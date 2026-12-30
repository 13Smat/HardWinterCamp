param(
  [Parameter(Position = 0)] [string] $Action = 'help',
  [Parameter(Position = 1, ValueFromRemainingArguments = $true)] [string[]] $Rest,
  [string] $Run,
  [int] $TimeoutSec = 60,
  [int] $Width = 1280,
  [int] $Height = 720,
  [switch] $Fullscreen
)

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


$RunsRoot = Join-Path $RepoRoot 'playtest-runs'
$Exe = Join-Path $Project 'Builds\Windows\HardWinterCamp.exe'


Add-Type -AssemblyName System.Drawing
if (-not ('HwcWindowCapture' -as [type])) {
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class HwcWindowCapture {
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
  public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }
}
"@
}

function Save-HwcWindow([string] $dir, [string] $shot) {
  # Capture the game window itself. PrintWindow reads the window's own content,
  # so other windows in front are not included, and it includes the IMGUI interface
  # that the in-game capture missed.
  $pidFile = Join-Path $dir 'pid.txt'
  if (-not (Test-Path $pidFile)) { return $false }
  $procId = [int](Get-Content $pidFile -Raw).Trim()
  $proc = Get-Process -Id $procId -ErrorAction SilentlyContinue
  if (-not $proc -or $proc.ProcessName -ne 'HardWinterCamp') { return $false }
  $proc.Refresh()
  $h = $proc.MainWindowHandle
  if ($h -eq [IntPtr]::Zero) { return $false }
  if ([HwcWindowCapture]::IsIconic($h)) { return $false }
  $r = New-Object HwcWindowCapture+RECT
  [HwcWindowCapture]::GetWindowRect($h, [ref]$r) | Out-Null
  $w = $r.Right - $r.Left
  $hh = $r.Bottom - $r.Top
  if ($w -lt 100 -or $hh -lt 100) { return $false }
  $bmp = New-Object System.Drawing.Bitmap $w, $hh
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $hdc = $g.GetHdc()
  $ok = [HwcWindowCapture]::PrintWindow($h, $hdc, 2)
  $g.ReleaseHdc($hdc)
  if ($ok) { $bmp.Save($shot, [System.Drawing.Imaging.ImageFormat]::Png) }
  $g.Dispose(); $bmp.Dispose()
  return $ok
}

function Get-RunDir([string] $name) {
  if (-not $name) {
    $pointer = Join-Path $RunsRoot 'current.txt'
    if (-not (Test-Path $pointer)) { throw 'No current playtest run. Start one with: scripts\hwc-playtest.ps1 start' }
    $name = (Get-Content $pointer -Raw).Trim()
  }
  $dir = Join-Path $RunsRoot $name
  if (-not (Test-Path $dir)) { throw "Playtest run not found: $dir" }
  return $dir
}

function Send-HwcCommand([string] $dir, [string] $command) {
  $io = Join-Path $dir 'io'
  $inbox = Join-Path $io 'inbox'
  $outbox = Join-Path $io 'outbox'
  $seqFile = Join-Path $dir 'seq.txt'
  $seq = 0
  if (Test-Path $seqFile) { $seq = [int](Get-Content $seqFile -Raw).Trim() }
  $seq++
  Set-Content -Path $seqFile -Value $seq
  $id = '{0:D4}' -f $seq
  $tmp = Join-Path $inbox ($id + '.tmp')
  Set-Content -Path $tmp -Value $command -Encoding UTF8
  Move-Item $tmp (Join-Path $inbox ($id + '.cmd'))
  $result = Join-Path $outbox ($id + '.json')
  $deadline = (Get-Date).AddSeconds($TimeoutSec)
  while (-not (Test-Path $result)) {
    if ((Get-Date) -gt $deadline) { throw "Timed out waiting for result of '$command' ($id)." }
    Start-Sleep -Milliseconds 200
  }
  Start-Sleep -Milliseconds 100
  $json = Get-Content $result -Raw
  $json
  $shot = Join-Path $outbox ($id + '.png')
  Start-Sleep -Milliseconds 300
  $windowShot = Save-HwcWindow $dir $shot
  if (Test-Path $shot) {
    if ($windowShot) { "screenshot: $shot" } else { "screenshot (in-game capture, window capture unavailable): $shot" }
  }
  $parsed = $json | ConvertFrom-Json
  if (-not $parsed.ok) { exit 2 }
}

switch ($Action.ToLowerInvariant()) {
  'start' {
    if (-not (Test-Path $Exe)) { throw "Build the game first: scripts\build-windows.ps1" }
    if (-not $Run) { $Run = Get-Date -Format 'yyyyMMdd-HHmmss' }
    $dir = Join-Path $RunsRoot $Run
    if (Test-Path $dir) { throw "Run already exists: $dir" }
    $data = Join-Path $dir 'data'
    $io = Join-Path $dir 'io'
    New-Item -ItemType Directory -Force -Path $data, (Join-Path $io 'inbox'), (Join-Path $io 'outbox') | Out-Null
    $playerLog = Join-Path $dir 'player.log'
    if ($Width -lt 640) { $Width = 640 }
    if ($Height -lt 480) { $Height = 480 }
    $args2 = @('-screen-width', "$Width", '-screen-height', "$Height", '-screen-fullscreen', $(if ($Fullscreen) { '1' } else { '0' }),
      '-hwc-auto',
      '-hwc-data-dir', ('"' + $data + '"'),
      '-hwc-io-dir', ('"' + $io + '"'),
      '-logFile', ('"' + $playerLog + '"'))
    $p = Start-Process -FilePath $Exe -ArgumentList $args2 -PassThru
    Set-Content -Path (Join-Path $dir 'pid.txt') -Value $p.Id
    New-Item -ItemType Directory -Force -Path $RunsRoot | Out-Null
    Set-Content -Path (Join-Path $RunsRoot 'current.txt') -Value $Run
    $ready = Join-Path $io 'ready.txt'
    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while (-not (Test-Path $ready)) {
      if ($p.HasExited) { throw "Game exited early. See $playerLog" }
      if ((Get-Date) -gt $deadline) { throw "Game did not become ready. See $playerLog" }
      Start-Sleep -Milliseconds 250
    }
    "started run $Run (pid $($p.Id))"
    "data dir: $data"
    Send-HwcCommand $dir 'state'
  }
  'send' {
    $dir = Get-RunDir $Run
    $command = ($Rest -join ' ').Trim()
    if (-not $command) { throw 'Usage: send <command>' }
    Send-HwcCommand $dir $command
  }
  'stop' {
    $dir = Get-RunDir $Run
    $pidFile = Join-Path $dir 'pid.txt'
    if (Test-Path $pidFile) {
      $procId = [int](Get-Content $pidFile -Raw).Trim()
      $proc = Get-Process -Id $procId -ErrorAction SilentlyContinue
      if ($proc -and $proc.ProcessName -eq 'HardWinterCamp') {
        try { Send-HwcCommand $dir 'quit' | Out-Null } catch { }
        Start-Sleep -Seconds 2
        $proc = Get-Process -Id $procId -ErrorAction SilentlyContinue
        if ($proc -and $proc.ProcessName -eq 'HardWinterCamp') { Stop-Process -Id $procId }
      }
    }
    "stopped"
  }
  'status' {
    $dir = Get-RunDir $Run
    "run dir: $dir"
    $pidFile = Join-Path $dir 'pid.txt'
    if (Test-Path $pidFile) {
      $procId = [int](Get-Content $pidFile -Raw).Trim()
      $proc = Get-Process -Id $procId -ErrorAction SilentlyContinue
      "running: " + [bool]($proc -and $proc.ProcessName -eq 'HardWinterCamp')
    }
    Get-ChildItem (Join-Path $dir 'io\outbox') -Filter *.png | Sort-Object Name | Select-Object -ExpandProperty FullName
  }
  default {
    'Usage:'
    '  scripts\hwc-playtest.ps1 start [-Run name]'
    '  scripts\hwc-playtest.ps1 send "<command>" [-Run name]'
    '  scripts\hwc-playtest.ps1 status [-Run name]'
    '  scripts\hwc-playtest.ps1 stop [-Run name]'
    'Commands: state | screenshot | new [seed] | assign <id|name> <wood|food|heat|scout|rest> | endday | choose <choice> | save | menu | continue | restart | quit'
  }
}
