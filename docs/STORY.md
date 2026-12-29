# Hard Winter Camp — Story Design

## Premise

When an early November blizzard buries **Ironwood Pass**, the Mercer family's truck throws a rod two miles below the summit. They hike to a shuttered timber camp—two log cabins, a stone hearth, a smokehouse, and a lookout tower—and must hold out for **20 winter days** until the county plow can break through the high road.

## Starting Family (3 Survivors)

| Name | Age | Role & Trait | Gameplay Identity |
| --- | --- | --- | --- |
| **David Mercer** | 38 | Parent · `Woodwise` | Former county timber cruiser. +1 wood when chopping. |
| **Clara Mercer** | 36 | Parent · `Hearthwise` (Nurse) | Former clinic nurse. +4 warmth tending fire; while healthy, boosts camp sick recovery by +15%. |
| **Milo Mercer** | 11 | Child · `Child` | Quick hands for foraging and tending fire, but lighter yields (2 wood / 2 food / 9 warmth), cannot **Scout** alone, loses health hauling heavy wood (-5 hp) or working 3+ days straight (-3 hp), and recovers faster on Rest (+16 hp). Visibly smaller on the camp map. |

### Story Joiners (Up to 6 Total)

- **Elias Vance** (54, `Pathfinder`, Day 5): County surveyor lost on the high fork. Boosts scouting find chance to 55% and knows the Act 3 forestry cache.
- **Nora Hale** (41, `Forager`, Day 12): Lower-creek trapper whose roof collapsed. Arrives sick; once nursed back to health, adds +1 food when foraging.

## Three-Act Structure

Each act opens with a **Chapter Title Card** (`State.PendingChapter`), and scheduled story beats never collide with random storms.

### Act 1: Arrival (Days 1–6) — *Ironwood Pass*
- **Day 1:** Chapter 1 card. Establishing the hearth and learning the family's limits.
- **Day 2 — The Dead Radio (`act1_radio`):** David finds a hand-crank forestry radio in the lookout. Repair it (`radio_repaired`), let Milo tinker with it (`radio_milo`), or strip the cedar case for kindling (`radio_stripped`).
- **Day 5 — Footprints at the Gate (`act1_elias`):** Elias Vance arrives frostbitten at the palisade. Take him in (`elias_joined`), feed him and send him down-valley (`elias_helped`), or bar the gate (`elias_refused`).

### Act 2: The Long Cold (Days 7–13) — *Snow to the Sills*
- **Day 7:** Chapter 2 card.
- **Day 8 — The Locked Pantry (`act2_pantry`):** Milo finds a narrow crawlspace hatch under the foreman's cabin. Lower Milo in on a rope (`milo_sent_crawlspace`), spend wood to pry the floorboards from above (`pried_pantry`), or leave it sealed (`pantry_left`).
- **Day 10 — Voice on the Ridge (`act2_signal`):** **Pays off Day 2's radio choice.** With `radio_repaired` or `radio_milo`, the county plow crew breaks through the static; otherwise, only a distant flare arcs over the ridge. Burn a signal fire (`plow_signaled`), hike for the east-ridge crate (`took_crate`), or conserve (`kept_quiet`).
- **Day 12 — The Trapper's Sled (`act2_nora`):** Nora Hale arrives with snares and a wet cough. Take her in (`nora_joined`), barter firewood for her snares (`nora_traded`), or turn her away (`nora_refused`).

### Act 3: The Breaking Point (Days 14–20) — *Six Days to the Plow*
- **Day 14:** Chapter 3 card.
- **Day 15 — The Debt of Winter (`act3_debt`):** **Pays off Elias & Nora.** If `elias_joined` or `elias_helped`, Elias's map or gatepost sack unlocks a cache of dried beans and dry cedar; if you turned Elias or Nora away, someone raids the outer pile in the dark. Haul/secure stores, cook a double meal (`shared_feast`), or tighten rations (`strict_rations`).
- **Day 18 — The Last Two Nights (`act3_whiteout`):** A whiteout locks the valley as a distant diesel rumble rolls up from the south. Burn the spare bunks (`burned_camp`), send a parent to mark Milepost 12 (`guided_plow`), or huddle by the coals (`huddled_together`).

## Morale, Family Bond, and Nightly Journal

- **Per-person Morale (0–100, starts at 70):** Drops on hunger, cold, sickness, overwork, harsh choices, and deaths; rises on warm well-fed nights, rest days, and caring choices. At `<= 25` morale, gathering yields drop by 1 (min 1); at `>= 80`, sick recovery gets +15%.
- **Family Bond (0–100, starts at 65):** Tracks how closely the Mercers hold together through hard choices. Shapes journal closing tone and the final ending.
- **Nightly Journal (`JournalGenerator.cs`):** Writes a short diary entry every night from **Clara's** perspective (most nights), **Milo's** perspective (every 3rd night while alive), or **David's** (if Clara is gone). Shown on the end-of-day transition card and saved in the scrollable **Journal** drawer.

## Five Endings

| Ending | Condition |
| --- | --- |
| **The Open Door** (`TheOpenDoor`) | Survived Day 20, all 3 Mercers alive, nobody died, at least 1 joiner alive, `FamilyBond >= 55`. |
| **Home Together** (`HomeTogether`) | Survived Day 20, all 3 Mercers alive, nobody died, no living joiners, `FamilyBond >= 65` (and not weighed down by unamended harsh choices). |
| **A Hard Bargain** (`HardBargain`) | Survived Day 20, all 3 Mercers alive, nobody died, but `FamilyBond < 65` or harsh choices left a chill between them. |
| **An Empty Chair** (`EmptyChair`) | Survived Day 20 with at least one survivor, but someone in camp died during the winter. |
| **Lost to the Pass** (`CampLost`) | Everyone died before Day 20. |

Every ending screen shows the written epilogue plus **Choices That Mattered**, derived from `State.StoryFlags`.

## Adding New Content

All story content lives in pure C# data classes with zero `UnityEngine` references:
1. **Add a story beat:** Add a `StoryBeatDef` entry to `StoryCatalog.Beats` in `HardWinterCamp/Assets/HardWinterCamp/Simulation/StoryCatalog.cs`. Include at least one unconditional option (zero resource/slot requirements) so players can never soft-lock, and keep prose under 90 words.
2. **Add flag payoffs:** Add a `BodyVariant` with `RequiredFlag` (or `BonusIfFlag` on an option) referencing a flag set by an earlier beat's `SetFlag`.
3. **Add journal lines:** Extend the opener pools or reaction branches in `HardWinterCamp/Assets/HardWinterCamp/Simulation/JournalGenerator.cs`.
4. **Verify:** Run `scripts\test.ps1`. `StoryCatalogTests` automatically verifies unique IDs/days, word counts, unconditional fallbacks, zero dangling flags, and reachability of all 5 endings.
