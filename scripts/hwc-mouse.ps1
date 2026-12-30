param(
  [Parameter(Position = 0)] [string] $Action = 'info',
  [string] $Run,
  [double] $X = 0,
  [double] $Y = 0,
  [double] $ToX = 0,
  [double] $ToY = 0,
  [switch] $Virtual,
  [string] $Key = '',
  [int] $Steps = 12,
  [int] $DelayMs = 80
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$RunsRoot = Join-Path $RepoRoot 'playtest-runs'

if (-not ('HwcMouseNative' -as [type])) {
Add-Type @"
using System;
using System.Runtime.InteropServices;

public static class HwcMouseNative {
  [StructLayout(LayoutKind.Sequential)]
  public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

  [StructLayout(LayoutKind.Sequential)]
  public struct POINT { public int X; public int Y; }

  [StructLayout(LayoutKind.Sequential)]
  public struct INPUT {
    public uint type;
    public InputUnion U;
  }

  [StructLayout(LayoutKind.Explicit)]
  public struct InputUnion {
    [FieldOffset(0)] public MOUSEINPUT mi;
    [FieldOffset(0)] public KEYBDINPUT ki;
  }

  [StructLayout(LayoutKind.Sequential)]
  public struct MOUSEINPUT {
    public int dx;
    public int dy;
    public uint mouseData;
    public uint dwFlags;
    public uint time;
    public IntPtr dwExtraInfo;
  }

  [StructLayout(LayoutKind.Sequential)]
  public struct KEYBDINPUT {
    public ushort wVk;
    public ushort wScan;
    public uint dwFlags;
    public uint time;
    public IntPtr dwExtraInfo;
  }

  public const uint INPUT_MOUSE = 0;
  public const uint INPUT_KEYBOARD = 1;
  public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
  public const uint MOUSEEVENTF_LEFTUP = 0x0004;
  public const uint KEYEVENTF_KEYUP = 0x0002;

  [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref POINT pt);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT pt);
  [DllImport("user32.dll")] public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
  [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint uCode, uint uMapType);

  public static void EnableDpiAwareness() {
    try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }
  }

  public static void MouseButton(bool down) {
    var inp = new INPUT[1];
    inp[0].type = INPUT_MOUSE;
    inp[0].U.mi.dwFlags = down ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP;
    SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
  }

  public static void SendKey(ushort vk, bool up) {
    var inp = new INPUT[1];
    inp[0].type = INPUT_KEYBOARD;
    inp[0].U.ki.wVk = vk;
    inp[0].U.ki.wScan = (ushort)MapVirtualKey(vk, 0);
    inp[0].U.ki.dwFlags = up ? KEYEVENTF_KEYUP : 0;
    SendInput(1, inp, Marshal.SizeOf(typeof(INPUT)));
  }
}
"@
}

[HwcMouseNative]::EnableDpiAwareness()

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

function Get-GameWindow([string] $name) {
  $dir = Get-RunDir $name
  $pidFile = Join-Path $dir 'pid.txt'
  if (-not (Test-Path $pidFile)) { throw "No pid.txt in $dir" }
  $procId = [int](Get-Content $pidFile -Raw).Trim()
  $proc = Get-Process -Id $procId -ErrorAction SilentlyContinue
  if (-not $proc -or $proc.ProcessName -ne 'HardWinterCamp') { throw "Playtest process $procId is not running." }
  $proc.Refresh()
  $h = $proc.MainWindowHandle
  if ($h -eq [IntPtr]::Zero) { throw "Playtest process $procId has no main window handle." }
  if ([HwcMouseNative]::IsIconic($h)) { throw "Playtest window is minimized." }

  $rect = New-Object HwcMouseNative+RECT
  if (-not [HwcMouseNative]::GetClientRect($h, [ref]$rect)) { throw 'GetClientRect failed.' }
  $origin = New-Object HwcMouseNative+POINT
  $origin.X = 0; $origin.Y = 0
  if (-not [HwcMouseNative]::ClientToScreen($h, [ref]$origin)) { throw 'ClientToScreen failed.' }

  $cw = $rect.Right - $rect.Left
  $ch = $rect.Bottom - $rect.Top
  $scale = [Math]::Min($cw / 1280.0, $ch / 720.0)
  if ($scale -lt 0.5) { $scale = 0.5 }

  return [PSCustomObject]@{
    Dir           = $dir
    Pid           = $procId
    Hwnd          = $h
    ClientLeft    = $origin.X
    ClientTop     = $origin.Y
    ClientWidth   = $cw
    ClientHeight  = $ch
    UiScale       = [Math]::Round($scale, 6)
    VirtualWidth  = [Math]::Round($cw / $scale, 3)
    VirtualHeight = [Math]::Round($ch / $scale, 3)
  }
}

function Resolve-ScreenPoint($win, [double] $px, [double] $py, [bool] $isVirtual) {
  $cx = if ($isVirtual) { $px * $win.UiScale } else { $px }
  $cy = if ($isVirtual) { $py * $win.UiScale } else { $py }
  return [PSCustomObject]@{
    ScreenX = [int][Math]::Round($win.ClientLeft + $cx)
    ScreenY = [int][Math]::Round($win.ClientTop + $cy)
  }
}

$win = Get-GameWindow $Run

switch ($Action.ToLowerInvariant()) {
  'info' {
    $win | Select-Object Pid, ClientLeft, ClientTop, ClientWidth, ClientHeight, UiScale, VirtualWidth, VirtualHeight | ConvertTo-Json -Compress
  }
  'focus' {
    [HwcMouseNative]::SetForegroundWindow($win.Hwnd) | Out-Null
    Start-Sleep -Milliseconds $DelayMs
    $win | Select-Object Pid, ClientLeft, ClientTop, ClientWidth, ClientHeight, UiScale | ConvertTo-Json -Compress
  }
  'move' {
    [HwcMouseNative]::SetForegroundWindow($win.Hwnd) | Out-Null
    $pt = Resolve-ScreenPoint $win $X $Y $Virtual.IsPresent
    [HwcMouseNative]::SetCursorPos($pt.ScreenX, $pt.ScreenY) | Out-Null
    Start-Sleep -Milliseconds $DelayMs
    [PSCustomObject]@{ action = 'move'; screenX = $pt.ScreenX; screenY = $pt.ScreenY; virtual = $Virtual.IsPresent } | ConvertTo-Json -Compress
  }
  'click' {
    [HwcMouseNative]::SetForegroundWindow($win.Hwnd) | Out-Null
    $pt = Resolve-ScreenPoint $win $X $Y $Virtual.IsPresent
    [HwcMouseNative]::SetCursorPos($pt.ScreenX, $pt.ScreenY) | Out-Null
    Start-Sleep -Milliseconds $DelayMs
    [HwcMouseNative]::MouseButton($true)
    Start-Sleep -Milliseconds 60
    [HwcMouseNative]::MouseButton($false)
    Start-Sleep -Milliseconds ($DelayMs + 80)
    [PSCustomObject]@{ action = 'click'; screenX = $pt.ScreenX; screenY = $pt.ScreenY; virtual = $Virtual.IsPresent } | ConvertTo-Json -Compress
  }
  'drag' {
    [HwcMouseNative]::SetForegroundWindow($win.Hwnd) | Out-Null
    $p0 = Resolve-ScreenPoint $win $X $Y $Virtual.IsPresent
    $p1 = Resolve-ScreenPoint $win $ToX $ToY $Virtual.IsPresent
    [HwcMouseNative]::SetCursorPos($p0.ScreenX, $p0.ScreenY) | Out-Null
    Start-Sleep -Milliseconds $DelayMs
    [HwcMouseNative]::MouseButton($true)
    Start-Sleep -Milliseconds 60
    $n = [Math]::Max(2, $Steps)
    for ($i = 1; $i -le $n; $i++) {
      $t = $i / [double]$n
      $ix = [int][Math]::Round($p0.ScreenX + ($p1.ScreenX - $p0.ScreenX) * $t)
      $iy = [int][Math]::Round($p0.ScreenY + ($p1.ScreenY - $p0.ScreenY) * $t)
      [HwcMouseNative]::SetCursorPos($ix, $iy) | Out-Null
      Start-Sleep -Milliseconds 25
    }
    Start-Sleep -Milliseconds 40
    [HwcMouseNative]::MouseButton($false)
    Start-Sleep -Milliseconds ($DelayMs + 80)
    [PSCustomObject]@{ action = 'drag'; fromX = $p0.ScreenX; fromY = $p0.ScreenY; toX = $p1.ScreenX; toY = $p1.ScreenY; virtual = $Virtual.IsPresent } | ConvertTo-Json -Compress
  }
  'key' {
    [HwcMouseNative]::SetForegroundWindow($win.Hwnd) | Out-Null
    Start-Sleep -Milliseconds $DelayMs
    $vkMap = @{
      'escape' = [uint16]0x1B
      'esc'    = [uint16]0x1B
      'f11'    = [uint16]0x7A
      'enter'  = [uint16]0x0D
      'space'  = [uint16]0x20
    }
    $k = $Key.ToLowerInvariant()
    if (-not $vkMap.ContainsKey($k)) { throw "Unsupported key '$Key'. Supported: escape, f11, enter, space" }
    $vk = $vkMap[$k]
    [HwcMouseNative]::SendKey($vk, $false)
    Start-Sleep -Milliseconds 60
    [HwcMouseNative]::SendKey($vk, $true)
    Start-Sleep -Milliseconds ($DelayMs + 80)
    [PSCustomObject]@{ action = 'key'; key = $k } | ConvertTo-Json -Compress
  }
  default {
    'Usage: scripts\hwc-mouse.ps1 info|focus|move|click|drag|key [-Run name] [-X n] [-Y n] [-ToX n] [-ToY n] [-Virtual] [-Key escape]'
  }
}
