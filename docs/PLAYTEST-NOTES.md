# Playtest Critique Notes (Fresh-Eyes Pass)

## Real-Mouse UI Matrix, Epilogue, Guidance Tips & Perf Pass (Dec 30, 2026)

- **Real-Mouse Matrix (1280x720, 1920x1080, 2560x1440 — Normal & Large text):**
  - **Bug found & fixed:** Bottom-bar buttons (*Save*, *Menu*, *Restart*, *Camp*, *Journal*) remained clickable while modals (Chapter 1 card, Story scenes, Epilogue) were open. Fixed via `CampUiLayout.BottomBarInteractive(modal)` + regression test.
  - **Bug found & fixed:** Opening the Camp Build/Craft drawer left `DrawAssignments` rendering underneath, causing mini-portraits to peek out 3px past the drawer edge and David's Cold need-gauge tooltip to leak over the Craft tab. Fixed via `CampUiLayout.ShouldRenderAssignments(_buildOpen)` and gated need-gauge tooltips + regression tests.
  - **Bug found & fixed:** Craft tab subtitle clipped "crafting." at 1280x720 Large text, and 9 buildings + active builder bar risked clipping in Large text. Fixed with `GUI.BeginScrollView` and Large-text-safe header heights in both tabs.
  - **Bug found & fixed:** Day 95 epilogue hard-truncated `springEp.Paragraphs` to 2 paragraphs, hiding the seasonal expedition recap paragraph. Replaced with `CampUiLayout.JoinEpilogueParagraphs` inside a scrollable epilogue viewport + regression test.
  - **Verified via SendInput (`scripts\hwc-mouse.ps1`):** Menu difficulty toggle + *Choose Your Pace* tip, Settings (*Guidance tips* On/Off + *Reset tips*), Endings gallery, modal bottom-bar gating, Build/Craft tabs with zero click-through/hover-leak, inline Spring expedition picker selecting *Flooded Logging Road*, Nora's Day 12 arrival story modal portrait (`act2_nora`), and scrollable Day 95 epilogue.
- **Save Compatibility:** Fixture-based tests pass for pre-seasons v2, pre-expeditions v1 (with unknown JSON fields), and early-spring v3 saves (legacy Winter expedition auto-maps to Spring).
- **Perf Sanity (2560x1440 Fullscreen, 5 survivors, Autumn Day 85 with frost/leaves):** 5 samples of smoothed `frameMs` = **6.94, 6.94, 6.94, 6.94, 6.94 ms/frame** (~144 FPS VSync).
- **Checks:** 258/258 tests pass; 0 C# compiler warnings; full-campaign balance unchanged (sensible 76.5%, family 77.0%, hardliner 44.0%, careless 0.0%).

---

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


---

## Full-Year QA Sweep, Epilogue Consistency & Character Art Pass (Dec 30, 2026)

Ran an automated **45-run full-year QA sweep** (`--qa 15`, 15 seeds each across Sensible, Family, and Hardliner, Days 1–95; 39 full-year wins, 3,777 journal entries analyzed) plus live Windows build verification at **1280x720**, **1920x1080**, and **2560x1440** in isolated data directories.

### 1. [Fixed] Ending, Epilogue, Character Arc & Vignette State Consistency
- Rewrote `AutumnStoryCatalog.BuildCampaignEpilogue` to be strictly state-aware: omits zero counts (never *"0 structures"* or *"0 workshop tools"*), uses proper singular/plural grammar, only cites forestry radio / smokehouse / root cellar when actually repaired/built/stocked, respects dead family members in the down-valley ending, and removes the contradictory Day 21 plow epilogue from Day 95 wins.
- Added season-aware `CampLost` subtitles/epilogues for Spring, Summer, and Autumn losses, updated `CharacterArcEpilogues` so Day 95 stay-on-pass runs don't say the family *"left the pass"* or *"all spring"*, and filtered Spring/Summer/Autumn `QuietVignette` pools against dead Milo or unbuilt Weir/Rain Barrel.
- Regression suite: `EpilogueConsistencyTests.cs` (8 tests).

### 2. [Fixed] Seasonal Journal Leaks, Grammar & Story Beat Pacing
- **Fixed `"for I"` grammar bug** in `JournalGenerator` (switched `"for " + fWho` to `"for " + foodObj`).
- **Fixed seasonal journal leaks:** Winter-only foraging/wood/quiet lines (*"snow crust"*, *"frozen brambles"*) were firing in Spring/Summer/Autumn, and Autumn (Days 71–95) was falling into Summer's `BuildClosing` (*"Long June light"*, *"July sun"*). Added dedicated Spring, Summer, and Autumn work/forage/quiet pools plus a 20-line Autumn closing pool, cutting within-run repeated sentences by **42%** (from 2,321 to 1,338 across 45 runs) with **0 duplicate full journal bodies** and **0 dead-author journals**.
- **Beat spacing per season (after adding Summer Day 55 beat *Low Water at the Bend*):**
  - **Winter (Days 1–20):** 20 authored beats (18 per run) — max quiet gap **2 days**
  - **Spring (Days 21–45):** 9 beats — max quiet gap **2 days**
  - **Summer (Days 46–70):** 9 beats (was 8, max gap 4d on Days 54–57) — max quiet gap **3 days**
  - **Autumn (Days 71–95):** 8 beats — max quiet gap **3 days**
- **Runtime stability:** 0 exceptions across all 45 automated runs and 0 exceptions in live Windows playtest runs.
- Regression suite: `FullYearQaTests.cs` (3 tests).

### 3. [Upgraded] Procedural Character Portraits & Seasonal On-Map Sprites
- Added pure-simulation `CharacterArt` (`CharacterKind`, `ClothingTier`, condition helpers) in `CampSceneLayout.cs` with unit tests (`CharacterArtTests.cs`, 3 tests).
- Upgraded `DrawPortrait` and `DrawPerson` for David, Clara, Milo, Elias, and Nora with distinct silhouettes, seasonal clothing (Winter Heavy, Layered Spring/Early Autumn, Summer Light), and condition cues (injured bandages/sling, cold shiver/frost, tired heavy lids/slouch, sick fever cloth/cross). Verified cleanly at **1280x720** and **2560x1440**.

### 4. Realistic Human Play-Time Estimate (Full 95-Day Campaign)
Based on measured per-run content (43.8 story beats averaging **~6,265 story words** + 95 nightly journal entries averaging **~4,569 journal words** = **~10,834 words** of reading, plus 8 chapter cards, ~15–25 random events, expeditions, Camp Build & Workshop Craft decisions):
- **Daily planning & camp management** (95 days x ~60–110s): **~95–175 min (1.6–2.9 hrs)**
- **Reading & deciding 43–44 story beats** (~6,265 words @ 180–220 wpm + choices): **~35–55 min**
- **Reading 95 nightly journals & expedition logs** (~4,569 words): **~25–35 min**
- **Random events, chapter transitions, cold open & Day 95 epilogue**: **~15–25 min**
- **Estimated single full-year playthrough:** **~2.8–4.8 hours** (fast replay: ~2.0–2.5 hrs; thorough first-time player or Story-mode reloads: **~4.0–5.5 hours**; multi-ending replay across 2+ runs: **6–10+ hours**).
- **Assessment vs. 4–8 hr target:** A thorough first run reaches the lower end of the 4–8 hour target (**~3–5 hrs**). Adding mid-season expedition sites (Spring/Summer/Autumn) and deeper multi-day workshop/homestead projects would comfortably push a single playthrough into the **5–7+ hour** range without filler.

---

## Seasonal Expeditions, Footer/Epilogue Fixes & Live Joiner Art Pass

- **Commits:** `8d0d1a8` (footer & epilogue fixes) and `a054012` (seasonal expeditions).
- **Automated Checks:** **245/245 tests passing**, **0 C# warnings** in `playtest-output\build-windows.log`.
- **Full-Campaign Balance (200 seeds, Days 1–95):**
  - `sensible`: **76.5%** (153/200)
  - `family`: **77.0%** (154/200)
  - `hardliner`: **44.0%** (88/200)
  - `careless`: **0.0%** (0/200)
- **Winter-Only Balance (200 seeds, Days 1–20):** `sensible` 76.5%, `family` 78.0%, `hardliner` 53.0%, `careless` 0.0%.
- **Full-Year QA Sweep (`--qa 10`, 30 runs / 26 wins):** 0 exceptions, 0 epilogue bugs, 0 dead-author journals, 0 duplicate full bodies; max quiet beat gaps Winter 2d, Spring 2d, Summer 3d, Autumn 3d.
- **Live Visual Verification (1920x1080 isolated playtest):**
  - Confirmed mid-summer Day 55 idle footer shows current-day status/log instead of stale Day 1 text.
  - Confirmed clean, uncluttered seasonal expedition picker bars in Spring (`Log Rd | Orchard | Bridge`) and Summer (`Lookout | Homestead | Burn Scar`).
  - Confirmed live seasonal expedition story payoff on Day 58 (*Smoke Over Pine Ridge* referencing the *Fire Lookout* weather log).
  - Confirmed Elias Vance (surveyor hat, white beard, seasonal coat/sun hat) and Nora Hale (dark hair, purple jacket, fever cue) render distinctly on-map, in row mini-portraits, and in full story-modal portraits with all 5 survivors active.
  - Confirmed Day 95 full-year epilogue subtitle reads `Ironwood Homestead · Days 1-95 · All Four Seasons · Ironwood` with no `Winter Milestone` label.
- **Updated Single Full-Year Playtime Estimate:** With 10 new seasonal expedition sites, discoveries, tool synergies, and story callbacks adding ~15–25 minutes of tactical scouting and reading across Spring, Summer, and Autumn, a single 95-day campaign now runs **~3.2–5.3 hours** (fast replay ~2.3–2.8 hrs; thorough first playthrough **~4.2–5.8 hours**; multi-ending replay across 2+ runs **~6.5–11+ hours**), landing squarely inside the 4–8 hour target for a thorough first run.
