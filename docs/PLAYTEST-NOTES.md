# Playtest Critique Notes (Fresh-Eyes Pass)

Two full playthroughs were run through the live Windows build via `scripts/hwc-playtest.ps1` (isolated data directories, reading every story beat, expedition report, nightly journal entry, and camp log line):

- **Run A (Seed 19, Open Door style):** Reached Day 20 and won (*An Empty Chair*, Bond 98) after taking in Elias and Nora and running expeditions across Frozen Creek, Stranded Bus, Ranger Station, Collapsed Ski Lodge, and Old Mine.
- **Run B (Seed 42, Family-First style):** Played cautiously without taking joiners in; pushed into Act 3 and fell on Day 17 (*Lost to the Pass*, Bond 92) during a late-winter cold/wood squeeze.

---

## Top Findings

### 1. [Bug — Fixed] Mourning journal entries were silently swallowed on the night someone died
- **What happened:** In Run A on Night 20, David died. The journal title correctly read `Night 20 — David`, but the body fell back to *"The stove is banked and the pass is quiet for the night"* instead of mourning him.
- **Root cause:** `JournalGenerator.BuildMiddle` passed the mourning lines through `PickUnused`, which rejects any line matching `MentionsDeadCharacter`—and David was already marked dead by the time the night journal ran.
- **Fix:** Mourning lines for `ctx.DiedName` now select directly without being filtered out by `MentionsDeadCharacter`. Added regression test `Mourning_entry_actually_mourns_the_fallen_instead_of_falling_back`.

### 2. [Narrative — Fixed] Third-person self-references and 2nd-person narrator leaks in personal journals
- **What happened:** Story beat `OutcomeText` lines (written in 3rd/2nd-person narrator voice) were pasted verbatim into Clara's, David's, and Milo's first-person diaries:
  - Night 2 (David): *"David and Clara splice the lead by hearthlight..."* (David calling himself "David").
  - Night 17 (David): *"Your shelves will last to the plow..."* (2nd-person narrator voice).
  - Night 19 (Clara): *"Clara laughs once, softly, and rests her forehead against his wrist."* (Clara calling herself "Clara").
- **Fix:** Added `JournalGenerator.PersonalizeStoryOutcome(outcome, author)` to translate 3rd-person author references and 2nd-person narrator phrasing into each writer's first-person voice. Added regression test `Personalized_story_outcomes_have_no_self_references_or_second_person_narrator_voice` covering all 60+ story outcome lines across all 3 authors.

### 3. [Repeated Text — Fixed] Night 14 doubled Milo's courage payoff in the same paragraph
- **What happened:** In Run B Night 14 (David), the story outcome (*"Milo stands steady through the smoke and sparks until the flue seats tight..."*) was immediately followed by a closing line repeating the same image (*"Milo stood right beside the sparks without flinching tonight..."*).
- **Fix:** Tightened the Day 14 `milo_arc_brave` closing reflection so it builds on the scene rather than repeating the sparks/flue detail.

### 4. [Pacing Dead Spots — Fixed] Day 1, Day 20, and quiet mornings had no camp flavor
- **What happened:** Day 1 had only the setup objective line; Day 20 had no morning flavor before the climax; any day where a beat was skipped (e.g., if a character was lost) and no expedition ran had zero human moment in the camp log.
- **Fix:** Added `StoryCatalog.DailyVignette(state)` wired into Day 1, Day 20, and quiet mornings so every day of the 20-day winter logs at least one grounded, atmospheric camp moment. Added regression test `Daily_vignette_provides_flavor_on_day1_day20_and_quiet_days`.

### 5. [Observation — Noted] Day 17 option ordering (*The Padlocked Larder*)
- **What happened:** On Day 17, Option 1 is the harsh pragmatic choice (*Padlock the larder*), whereas most earlier beats put the cooperative choice first. A player skimming Option 1 could padlock the larder by habit.
- **Takeaway:** All three choices carry distinct, meaningful mechanical and narrative stakes (+4 food / -10 bond vs. +6 bond vs. +8 bond / +10 morale), and the hint text clearly flags the cost, so the dilemma itself works well—worth keeping an eye on during human playtesting to see if players read carefully or click Option 1 out of reflex.
---

## Overnight Playtest & Verification Pass (Dec 30, 2026 — Days 1–70)

### 1. [Fixed] Need bar legibility at 1280×720 and Large Text
- **What happened:** The previous 3 micro-bars tucked under HP were ~18×4 px and unlabeled, making them unreadable at 1280×720.
- **Fix:** Expanded survivor rows to 60 virtual px with a dedicated labeled `Hunger | Cold/Heat | Injury` gauge strip with bordered tracks and numeric values. Caught and fixed a 1 px descender clip on the `g` in `Hunger` under Large text. Added regression test `Survivor_need_gauges_are_legible_and_non_overlapping`.

### 2. [Fixed] Spring frost-chill bug & journal sentence wraparound
- **What happened:** Running full 45-day Spring exposed (a) moderate Spring warmth (< 48) still firing Winter's `"catches a deep chill in the frost"` sickness roll, and (b) Spring journal pools wrapping around on Days 44–45.
- **Fix:** Scoped frost-chill to Winter (< 48) and cold Spring nights (< 24), expanded Spring and Summer journal opener/closer pools, and added regression test `Spring_moderate_warmth_does_not_trigger_winter_frost_chill`.

### 3. [Fixed] Chapter card eyebrow label on Season III
- **What happened:** Visual inspection of the Day 46 transition screenshot caught `ACT III` in the gold eyebrow above *Season III: High Summer* (hardcoded 3-act ternary in `DrawChapterCard`).
- **Fix:** Updated `DrawChapterCard` to display `ACT I–III`, `SEASON II`, `SEASON III`, and `CHAPTER 6` accurately; recaptured and verified the screenshot.

### 4. Balance Snapshot (100 seeds each, commit `5dfda5d`)
- **Winter (Days 1–20):** sensible 78%, family 85%, hardliner 58%, careless 0%.
- **Full Campaign (Days 1–70, Winter + Spring + Summer):** sensible 76%, family 77%, hardliner 28%, careless 0%.

---

## Season IV: Autumn & Balance Verification Pass (Dec 30, 2026 — Days 1–95)

### 1. [Fixed] Hardliner campaign cliff (26% → 44.0%)
- **Root cause:** Tracing failing Hardliner seeds (e.g., Seeds 6 and 8) showed that small 1–2 person Hardliner camps entering Spring after an Empty Chair winter were hitting a death spiral in Spring: `GameSim` applied `coldThreshold = 20`, `freezeDmg = 10` HP/night, and deep-winter Cold gain (+20/+28/night) whenever Warmth hit 0 in **Spring** — and even dealt 10 HP freeze damage at Warmth 0 in **High Summer**. Once a lone/pair survivor dropped below 55 HP, rest logic kept them off wood duty, locking Warmth at 0 until they froze to death in May.
- **Fix:** Scaled night cold/freeze thresholds and Cold-need gain honestly by season (Winter unchanged; Spring damp chill gentler: Early Thaw 6 HP / Late Spring 4 HP; Summer never freezes at Warmth 0; Autumn ramps from crisp early nights to biting frost on Day 86+). Added regression tests `Summer_zero_warmth_does_not_deal_winter_freeze_damage` and `Spring_damp_chill_is_gentler_than_deep_winter_freeze`.
- **Result (200 seeds):**
  - **Winter (Days 1–20):** Sensible 74.5%, Family 77.0%, Hardliner 52.5%, Careless 0.0% (unchanged).
  - **Full Campaign (Days 1–95):** Sensible 74.5%, Family 75.0%, Hardliner 44.0%, Careless 0.0% (0 unfinished). Hardliner remains clearly harder than cooperative strategies due to turning away joiners and low family bond, without an artificial Spring/Summer freeze cliff.

### 2. [Fixed] Visual & UI polish items
- **Seasonal mountain snow line & roofs:** Added `SeasonCalendar.MountainSnowLine` (unit-tested) and season-aware sky, mountain rock, ridge base, pines, bushes, cabin roofs, and lookout roof across all 6 visual stages (Winter → Late Autumn Frost).
- **Wildfire smoke haze:** Added `SeasonCalendar.IsWildfireSmokeDay` and layered ochre smoke bands + ash/ember motes on both the camp scene and modal backdrop on Days 58–66 / Summer storms.
- **Stale footer during modals / day jumps:** Added pure-simulation `CampUiLayout.FooterLabel` with regression tests so active story/event modals always display today's event (e.g. `Day 58 — Smoke Over Pine Ridge`) instead of a stale earlier journal entry.
- **Late Autumn frost & Day 95 epilogue layout:** Replaced striping hash on Stage 5 morning rime frost with an organic scatter hash, and expanded the epilogue body rect height from 112px to 134px after visual inspection caught the last line of paragraph 2 clipping on Day 95.
