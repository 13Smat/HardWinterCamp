# Agent notes

Use poteto-mode for work in this repo.

At the beginning of a session, before other pstack work, run `/setup-pstack`. That setup is one-time per repo. Rerun it only to change the reasoning budget or to pick up new models.

Vendored pstack lives in `vendor/pstack`. Read skills from that tree when the plugin is not installed in the editor.

Keep simulation rules, story data (`StoryCatalog.cs`), and journal generation (`JournalGenerator.cs`) in `HardWinterCamp/Assets/HardWinterCamp/Simulation`. Do not put `UnityEngine` references in that folder. See `docs/STORY.md` for story structure and content rules.

Run `dotnet test tests/HardWinterCamp.Tests/HardWinterCamp.Tests.csproj` after simulation changes. Run the balance tool after number changes.

Do not publish, deploy, or upload telemetry.

## Local git and playtesting

This repo is local only for now. Do not add a remote or push unless Andy asks. Commit in small, meaningful steps.

Playtest workflow, screenshot capture, and isolated test saves: see `docs/PLAYTESTING.md`.

Checks: `scripts\test.ps1` and `scripts\build-windows.ps1`.
