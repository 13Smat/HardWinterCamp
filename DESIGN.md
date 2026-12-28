# Hard Winter Camp demo design

Hard Winter Camp is a single-player, turn-based settlement survival game. The player runs a small mountain camp through one hard winter, one day per turn. This document covers the free itch.io demo only.

Unity version: **6000.7.1f1** (Unity 6.7 LTS, changeset `d6f3d73be958`).

## Daily loop

Each day is one turn.

1. Read the morning report: day number, food, wood, warmth, weather, and who is sick or hurt.
2. Assign every living survivor to one job: gather wood, gather food, keep the camp warm, scout, or rest.
3. End the day. On a storm day the storm choice comes first, then jobs resolve under that choice. On other days jobs resolve, the camp eats, and the fire burns wood.
4. After a clear day, sickness or strangers may fire. Choose one option before the next morning.
5. Repeat until day 20 ends, or the camp fails.

There are no real-time timers. The player can save, quit, and resume on the same day.

## Starting resources and balance

The camp starts on day 1 with these values.

| Resource | Start | Notes |
| --- | --- | --- |
| Food | 14 | Five people eat 5 food per day if everyone is present. |
| Wood | 10 | The hearth burns wood every night. |
| Warmth | 62 | Range 0 to 100. Cold nights and storms pull it down. |
| Survivors | 5 | All start healthy. |

Daily yields and costs, before events and traits:

| Action | Effect |
| --- | --- |
| Gather wood | +3 wood per healthy worker. Sick or hurt workers produce half, rounded down. |
| Gather food | +2 food per healthy worker. Same half-yield rule. |
| Keep warm | Each healthy stoker adds 10 warmth and burns 1 wood. Sick stokers add 5 warmth. |
| Scout | Marks tomorrow as scouted. 35% chance to find 2 food or 2 wood. |
| Rest | +12 health. A sick rester has a 50% chance to recover that night. |

Night upkeep:

- Each living survivor eats 1 food. Unfed survivors lose 18 health.
- The hearth burns 2 wood if that much is in the pile. A fed hearth loses 8 warmth. An unfed hearth loses 22 warmth.
- Warmth below 35 costs every survivor 8 health. Warmth at 0 costs 18 health.
- A sick survivor who worked loses 6 health. A sick survivor who rested loses 2 health.
- Health at 0 is death.

Scouted days add +1 to each gatherer's yield and warn of a storm one day ahead.

These numbers are the starting point. The balance runner in `tools/HardWinterCamp.Balance` is the check. Sensible play should win most seeded winters. Careless play should lose most of them.

On seeds 1 through 200, the sensible policy won 132 winters and lost 68. The careless policy won 4 and lost 196.

## Survivors

Five named people start the run. Traits are small and visible.

| Name | Trait | Effect |
| --- | --- | --- |
| Mara Venn | Steady | No bonus. |
| Bren Holt | Woodwise | +1 wood when gathering wood. |
| Sila Ren | Forager | +1 food when gathering food. |
| Rook Adel | Pathfinder | Scout finds are 55% instead of 35%. |
| Nell Quill | Hearthwise | +4 warmth when keeping warm. |

A sixth survivor can join if the player takes in strangers. The newcomer has no trait. The camp cannot grow past 6.

Sick survivors still take a job. Rest is the safe job. Working while sick risks spreading the illness.

## Events

About half the days after day 2 carry an event. A seeded generator picks the type. The same seed and the same choices replay the same winter.

### Storm

Storms can start from day 3. A scouted camp sees the warning in the morning. The storm choice happens before work resolves. Outdoor work is dangerous.

- **Shelter everyone.** No gathering today. Burn 3 extra wood if available. Warmth drops only 4.
- **Work through it.** Jobs resolve at half yield. Each outdoor worker has a 35% chance to lose 15 health.
- **Send a scout, shelter the rest.** Scouting still runs. Other jobs do not. The scout has a 25% chance to lose 12 health and a 40% chance to find 3 wood.

A scouted camp sees the storm in the morning report and can assign rest or indoor work before the choice.

### Sickness

One healthy survivor falls ill. If everyone is already sick, the event becomes a hard night instead: warmth -10.

- **Bed rest.** The sick survivor is forced to rest tomorrow. Recovery chance rises to 80% that night. No spread.
- **Keep working.** The sick survivor keeps today's assignment. 40% chance a second survivor falls ill.
- **Extra rations.** Spend 3 food if the camp has them. The sick survivor recovers at once.

### Strangers

Two travelers wait at the gate.

- **Share food.** Give 4 food if the camp has them. Warmth +6. The travelers leave a gift of 2 wood the next morning.
- **Turn them away.** Warmth -4. If the camp is not scouted, 30% chance they steal 3 food overnight.
- **Take them in.** If the camp has fewer than 6 people and at least 6 food, add one survivor. They eat from tonight onward and can work tomorrow. If the camp cannot take them, this choice is refused and the player must pick another.

## Win and lose rules

- **Win.** Finish day 20 with at least one living survivor.
- **Lose.** Every survivor is dead. The run ends on the day the last person dies.
- **Quit.** The player closes the game or returns to the menu while a run is still in progress. Quit is not a loss and not a win.

A finished run stays finished. Restart starts a new winter with a new seed. Continue loads the last save.

## Architecture

Simulation lives in plain C# with no `UnityEngine` references. Unity only draws state and forwards input.

```
Assets/HardWinterCamp/Simulation/   pure C# rules, save, tracking
Assets/HardWinterCamp/Presentation/ Unity UI, tiles, bootstrap
Assets/HardWinterCamp/Editor/       scene generator
tests/HardWinterCamp.Tests/         dotnet tests against Simulation sources
tools/HardWinterCamp.Balance/       seeded policy runner
```

Core types:

- `GameState` holds day, phase, resources, survivors, pending event, scout flags, and the RNG seed plus draw count.
- `DayPhase` is a state machine: `Planning`, `AwaitingEvent`, `Won`, `Lost`.
- `Job` is `Wood`, `Food`, `Heat`, `Scout`, `Rest`.
- `GameSim` applies assignments, resolves a day, applies an event choice, saves, and loads.
- `SaveGame` writes JSON the sim can read without Unity.
- `Telemetry` records local events and never sends them.

`GameSim` is the only writer of `GameState`. Presentation reads a snapshot. Tests drive `GameSim` directly.

Runtime bootstrap builds the camera, canvas, and map if the open scene is empty. An editor menu item, **Hard Winter Camp / Generate Play Scene**, writes `Assets/Scenes/Camp.unity` and adds it to Build Settings.

Save files and telemetry live under the Unity persistent data path in a player build, and under a temp folder in tests.

## Tracking

Local anonymous data only. Nothing is uploaded. There is no collector in this demo.

On first launch the game creates a random install id. It does not read the machine name, account, or hardware ids.

Recorded events:

| Event | When |
| --- | --- |
| `session_start` | Game boot |
| `session_end` | Quit or process exit, with `duration_seconds` |
| `run_start` | New winter, with `run_index` |
| `day_complete` | A day resolved, with `day` |
| `run_won` | Day 20 survived |
| `run_lost` | Last survivor died, with `day` |
| `run_quit` | Session ended or player left to the menu during an unfinished run, with `day` |
| `second_run_start` | A new winter starts after at least one earlier run on this install |
| `tracking_opt_out` | Player turns tracking off |
| `tracking_opt_in` | Player turns tracking back on |

`run_quit` fires only for an unfinished run. A win or a loss writes `run_won` or `run_lost` and does not also write `run_quit`. Closing the game after the win or lose screen is a session end, not a quit mid-run.

The settings panel has **Share anonymous play data**. Default is on. Opt-out stops new writes except the opt-out event itself.

A later remote collector can read the same event names and fields. Adding it is out of scope. Before an itch.io test, decide the collector, the privacy text, and how players download or delete the local log. itch.io does not provide these metrics. The demo must record them itself, then either keep them local for a supervised test or add a collector later.

Success checks for that later test:

- Median session length at least 20 minutes.
- At least 15% of players start a second run.
- Stop if most players quit before day 10. Measure that from `run_quit.day` and from the last `day_complete` of unfinished sessions. Do not count `run_lost` as a quit.

## Build order

1. Write this design.
2. Implement `GameState`, jobs, upkeep, win, and lose in plain C#.
3. Add the three events and their choices.
4. Add save, resume, and restart.
5. Add local telemetry and the opt-out.
6. Cover those behaviors with dotnet tests.
7. Run the balance policies across many seeds and retune if needed.
8. Build the Unity presentation, placeholder tiles, and bootstrap.
9. Write the README and Windows build steps.

## Remaining steps toward an itch.io test

These steps are not part of this build.

1. Open the project in Unity 6000.7.1f1 on Windows and play a full winter.
2. Make a Windows Development or Release player and confirm save, resume, restart, and tracking files.
3. Play a few winters for feel. Adjust yields only if sensible play cannot finish or careless play cannot fail.
4. Write a short itch.io page, privacy note, and known-issues list.
5. Decide whether the first test is local-log only or uses a collector. Do not add a collector until that decision.
6. Upload a free Windows zip to itch.io only after an explicit publish decision. This demo does not publish, deploy, or pay fees.
7. After the test, compute median session length, second-run rate, and quit-before-day-10 rate. Apply the stop rule above.

WebGL is optional. A browser build would need a WebGL template, compressed audio off, and a check that `Application.persistentDataPath` still stores the save. Windows desktop is the target.

## Out of scope

Unlockable camps, multiple camp types, multiplayer, monetization, final art, Steamworks, and any remote analytics service.
