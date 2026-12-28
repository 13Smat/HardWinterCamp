# Hard Winter Camp demo

Single-player, turn-based winter survival demo. One camp, 20 days, placeholder tiles.

Unity version: **6000.7.1f1** (Unity 6.7 LTS, changeset `d6f3d73be958`).

Simulation rules live in plain C# under `HardWinterCamp/Assets/HardWinterCamp/Simulation`. Unity only draws the camp and forwards input.

## Open and run

1. Install Unity Hub and Unity **6000.7.1f1**.
2. In Unity Hub, choose **Add** and open the `HardWinterCamp` folder.
3. Open any scene, or use **Hard Winter Camp / Generate Play Scene**.
4. Press Play. Runtime bootstrap builds the camp UI even if the scene is empty.

Windows is the target player. WebGL is optional and is not required for this demo.

## Test without Unity

Install the .NET 8 SDK, then from the repo root:

```bat
dotnet test tests\HardWinterCamp.Tests\HardWinterCamp.Tests.csproj
dotnet run --project tools\HardWinterCamp.Balance\HardWinterCamp.Balance.csproj -- 200
```

The tests cover assignments, storms, sickness, strangers, win, loss, save and resume, restart, and tracking. The balance runner plays many seeded winters with a sensible policy and a careless policy.

## Build a Windows player

In the editor, use **Hard Winter Camp / Build Windows Player**. The player writes to `HardWinterCamp/Builds/Windows/HardWinterCamp.exe`.

From a Windows command prompt, with Unity on the path:

```bat
"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -quit -batchmode -projectPath HardWinterCamp -executeMethod HardWinterCamp.Editor.SceneGenerator.BuildWindows
```

Adjust the Unity path if Hub installed the editor somewhere else.

## Save, restart, and tracking

Saves, the profile, and the local telemetry log live in the Unity persistent data folder for the player. On Windows that is usually:

`%USERPROFILE%\AppData\LocalLow\Hard Winter Camp\Hard Winter Camp\`

- **Continue** loads `hard-winter-camp-save.json`.
- **Restart** starts a new winter.
- **Share anonymous play data** writes `hard-winter-camp-telemetry.jsonl` on this computer only. Nothing is uploaded.

Tracked events: `session_start`, `session_end` (with `duration_seconds`), `run_start`, `day_complete`, `run_won`, `run_lost`, `run_quit`, `second_run_start`, `tracking_opt_out`, `tracking_opt_in`.

A mid-run quit writes `run_quit` with the day. A win writes `run_won`. A loss writes `run_lost`. Those three endings stay separate.

## Playtest metrics before an itch.io release

itch.io does not report session length, quit day, or second runs. Collect those from the demo log.

For a supervised test, ask players to send `hard-winter-camp-telemetry.jsonl` after play, or read the file on the test machine. Do not add a remote collector until there is an explicit decision, a privacy note, and a way to opt out.

Compute:

- Median of `session_end.duration_seconds`.
- Share of installs with `second_run_start`.
- Share of unfinished runs whose `run_quit.day` is less than 10. Do not count `run_lost` as a quit.

Stop the test if most players quit before day 10. The later success bar is a median session of 20 minutes or more and at least 15% of players starting a second run.

This repository does not publish the demo, create a store page, or send telemetry anywhere.
