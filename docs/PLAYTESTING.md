# Playtesting Hard Winter Camp

Local workflow for screenshots and scripted play. Nothing here uploads anything.

## Rules

- Keep this repo local. Do not add a remote or push unless Andy asks.
- Commit in small, meaningful steps.
- Before calling a change done, run the real checks: `scripts\test.ps1` and `scripts\build-windows.ps1`.
- Every bug you fix gets a regression test.
- Never point a test run at Andy's save folder:
  `%USERPROFILE%\AppData\LocalLow\Hard Winter Camp\Hard Winter Camp`
  The game refuses `-hwc-auto` unless `-hwc-data-dir` is set to a different folder. The scripts always use `playtest-runs\<run>\data`.
- Do not close Andy's own game window or terminals. `stop` only ends the process started by that playtest run.

## Commands

From the repo root, in PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\build-windows.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 start
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 send "new 7"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 send "assign 1 wood"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 send "screenshot"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 status
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 stop
```

`start` launches the built Windows player in a window and prints the first state. Each `send` waits for the game to apply the command, then prints a JSON result and the screenshot path. The script then captures that game window with PrintWindow, which reads the window's own pixels. Other windows in front of the game are not included, and the capture includes the IMGUI interface. The game also writes a PNG itself, but that capture missed the IMGUI interface and came out as a blank background, so the script overwrites it with the window capture. If the game window is minimized, the window capture is skipped.

Use `-Run <name>` to address a specific run. Without it, commands use the latest started run.

## Game commands

- `state` reads the current screen and run.
- `screenshot` captures the current screen without changing it.
- `new [seed]` starts a winter. A seed makes the run repeatable.
- `assign <id|name> <wood|food|heat|scout|rest>` assigns one survivor. Names match the full name or first name.
- `endday` ends the day once everyone alive is assigned.
- `choose <choice>` answers a random event (`shelter`, `work`, `scout`, `bedrest`, `keepworking`, `rations`, `share`, `turnaway`, `takein`) OR a story scene by option ID (e.g. `milo_radio`, `elias_join`) or 1-based index (`1`, `2`, `3`).
- `next` advances the Cold Open or dismisses a Night Journal card / Chapter Title Card.
- `intro [0-3]` starts a new winter on a specific Cold Open card; `skip` skips the Cold Open straight to Day 1.
- `expedition <creek|bus|ranger|lodge|mine>` selects the scouting destination (must be unlocked for the current day).
- `rations <full|short|meager>` sets the daily ration level.
- `pause [open|close]` opens or closes the in-game Pause Menu.
- `textsize <normal|large>` switches the accessibility text size (in-memory during `-hwc-auto`, never writes `PlayerPrefs`).
- `settings [open|close]` opens or closes the Settings panel (audio, display, text size).
- `repeat`, `save`, `menu`, `continue`, `restart`, `quit`.

The JSON `run` object exposes full story state for automated testing: `act`, `pendingChapter`, `pendingJournal`, `pendingStoryId`, `familyBond`, `paused`, `textSize`, `rations`, `meagerRationDays`, `selectedExpedition`, `unlockedExpeditions`, `lastExpeditionSite`, `lastExpeditionReport`, `ending`, `storyFlags`, `journalCount`, `journal` (recent entries), `choices` (active random or story options), and per-survivor `morale` and `isChild`.

A failed command still writes a screenshot and returns exit code 2, with `ok: false` and an `error` string.

## Where files go

`playtest-runs/<run>/`:
- `data/` isolated save, profile, and telemetry for that run
- `io/outbox/0001.json` and `0001.png` results, in command order
- `player.log`

`playtest-runs/` and `playtest-output/` are gitignored.

## Audio in playtest mode

When launched with `-hwc-auto`, `CampAudioEngine` starts muted and never writes to `PlayerPrefs`. To export an 18-second WAV preview of the procedural ambient mix, run:

```powershell
dotnet run --project tools\HardWinterCamp.Balance -- --export-audio playtest-output\ambient-sample.wav
```

## Real mouse verification (`scripts\hwc-mouse.ps1`)

Automated playtest commands (`assign`, `choose`, `endday`) drive the simulation directly and skip mouse hit-testing. To verify real OS cursor clicks, drags, and hover tooltips under `GUI.matrix` scaling (including native 2560x1440 fullscreen):

```powershell
# Launch an isolated run at native 2560x1440 borderless fullscreen
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 start -Run mouse-check -Width 2560 -Height 1440 -Fullscreen

# Inspect client rect, UI scale, and virtual dimensions
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-mouse.ps1 info -Run mouse-check

# Move, click, or drag in virtual 1280x720 coordinates (-Virtual scales automatically)
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-mouse.ps1 click -Run mouse-check -X 994 -Y 106 -Virtual
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-mouse.ps1 move  -Run mouse-check -X 548 -Y 28  -Virtual
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-mouse.ps1 drag  -Run mouse-check -X 700 -Y 247 -ToX 500 -ToY 247 -Virtual

# Stop when finished
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\hwc-playtest.ps1 stop -Run mouse-check
```

`hwc-mouse.ps1` enables Per-Monitor V2 DPI awareness and uses `GetClientRect` + `ClientToScreen` + `SetCursorPos` + `SendInput`, so coordinates always align with Unity's client area regardless of Windows display scaling. Note that `Esc` hotkey handling in `GameController.Update()` is intentionally disabled under `-hwc-auto`; use `send "pause"` to open the Pause modal during automated runs, then click its buttons and Settings sliders with `hwc-mouse.ps1`.
