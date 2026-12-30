# Hard Winter Camp — Multi-Hour Campaign Roadmap

## 1. Vision & Tone

Hard Winter Camp is a **grounded, realistic survival story game for PC** (targeting Steam and itch.io). It begins with the Mercer family—David, Clara, and 11-year-old Milo—stranded in an abandoned timber camp in Ironwood Pass during a brutal early winter, and expands across a full year of seasons as survival turns into rebuilding a home.

- **Tone:** Grounded, human, and quiet. No supernatural threats, no comic exaggeration, no UI clutter. Tension comes from weather, hunger, injury, hard tradeoffs, and keeping a family whole.
- **Target playtime:** **4–8+ hours** for a full four-season campaign (~95 in-game days, ~2.5–5 minutes per day with story beats, building, crafting, expeditions, and nightly journals).
- **Platform:** PC only (1280x720 through 2560x1440 / 4K responsive layout, keyboard + mouse).

---

## 2. Season Structure

The existing 20-day winter story is preserved as **Season 1**—not thrown away. Surviving Winter now transitions into **Spring** via a story moment instead of hard-ending the campaign (while still recording Season 1 milestones in the Endings Gallery).

| Season | Days | Approx. Length | Core Theme | Key Pressures |
|---|---|---|---|---|
| **1. Winter** | Days 1–20 (extendable to 25) | ~60–90 min | *Hold out until the plow.* Three acts, 20+ story beats, 5 expedition sites. | Extreme cold, firewood squeeze, ration choices, isolation, family bond. |
| **2. Thaw & Spring** | Days 21–45 (Early Spring playable slice: Days 21–35) | ~75–105 min | *The pass opens; decide to stay and rebuild.* Snowmelt, mud, planting, new neighbors. | Leaky roofs, mud/flooded creek, planting deadlines, injuries from heavy labor, food transition from stores to foraging/traps/garden. |
| **3. Summer** | Days 46–70 | ~75–105 min | *Grow the camp into a homestead.* Long days, open road, trade, newcomers. | Drought or wildfire risk, community friction, trade bargains, scaling food preservation. |
| **4. Autumn** | Days 71–95 | ~75–105 min | *Prepare for the second winter.* Harvest, smoking meat, insulating cabins. | Early frosts, harvest race, stockpiling wood/medicine/food, campaign finale (and optional Year 2+). |

---

## 3. Core Gameplay Loops

### Daily Jobs
Each living survivor takes one job per day:
- **Wood** — Fell and haul timber (winter firewood, spring/summer lumber).
- **Food** — Forage, fish, tend snares/traps, or harvest the garden.
- **Heat** — Tend the hearth and stoves (critical in Winter/Autumn; lighter in Spring).
- **Scout** — Run expeditions to named sites around Ironwood Pass.
- **Build** — Advance the active camp construction or upgrade project.
- **Craft** — Work at the Workshop to produce tools, gear, and medicine.
- **Rest** — Recover health, cold, hunger stress, and injury (Clara's nursing accelerates recovery for others).

### Per-Person Survival Needs
Every survivor tracks **Hunger**, **Cold**, and **Injury** (0–100) alongside **Health** and **Morale**:
- **Hunger** rises on Short/Meager rations or food shortages; high hunger drains health and morale.
- **Cold** rises when camp warmth drops or during storms/outdoor work; Warm Clothing and Insulated Cabins blunt it.
- **Injury** comes from risky jobs (storm work, heavy chopping, dangerous expeditions); injured survivors work slower and risk worsening unless rested or treated with Medicine/Clara's nursing.
- **Child vulnerability:** Milo (11) takes heavier cold/hunger/injury impact from harsh conditions and heavy labor, reinforcing protective parenting choices.
- **UI rule:** Compact need indicators (small colored bars/pips) on each survivor row with exact numbers and status on hover—never cluttered walls of text.

### Camp Building & Upgrades
Constructed via resource costs + multi-day labor using the **Build** job, housed in a calm **Camp / Build** drawer so the main screen stays uncluttered:
1. **Insulated Cabin** — Cuts nightly wood use and reduces per-person cold gain.
2. **Smokehouse** — Boosts daily food yield and preserves surplus food.
3. **Trap Line** — Passive daily food trickle (stronger with Snares).
4. **Rain Barrel & Well** — Reduces sickness/infection risk and supports the Spring Garden.
5. **Workshop** — Unlocks tool and medicine crafting.
6. **Garden Plot** *(Spring+)* — Planted in Spring; produces steady fresh food once established.

Each completed structure appears visually in the camp scene (with under-construction scaffolding while in progress).

### Crafting & Tools (Workshop)
Data-driven recipes crafted using Wood/Food + a Craft day:
- **Snares** — Increases passive and forage food yield.
- **Snowshoes** — Eases deep-winter and far-site expeditions (higher find rate, lower injury risk).
- **Axe Upgrade** — Increases Wood job yield (+1 wood per chopper).
- **Medicine / Poultices** — Consumable stock that heals Injury and Sickness faster (auto-used on rest/treatment).
- **Warm Clothing** — Reduces per-person Cold gain across the camp.

---

## 4. Story Arc Across Seasons

- **Winter (Acts 1–3):** Existing Mercer story—the broken truck, Elias Vance and Nora Hale at the gate, expedition discoveries (Frozen Creek, Stranded Bus, Ranger Station, Ski Lodge, Old Mine), Milo's courage, and David & Clara's marriage.
- **Winter -> Spring Transition:** Surviving Day 20 triggers a season-transition story beat (*The Plow Breaks Through*). Rather than ending the run, the family decides how to meet the thaw, records their Winter milestone, and enters **Day 21 (Spring Day 1)**.
- **Spring (Early Slice, Days 21–35):** Thaw beats—muddy road & first county supply truck, roof leak repair, creek fishing & wild greens, planting the garden, a returning neighbor/trader, and a spring squall. Reaching the end of the Early Spring slice presents a clear **End of Early-Spring Demo** epilogue summarizing the family's state, camp structures, and tools.
- **Summer & Autumn (Future Content Packs):** Trade relationships, county land claim / timber rights, wildfire smoke, harvest festival, and the Second Winter readiness verdict.

---

## 5. Save System & Difficulty Modes

- **New-Game Difficulty Choice:**
  - **Ironwood (Permanent):** Single autosave slot. Decisions and losses are permanent; no day reload.
  - **Story (Gentler):** Automatically snapshots the start of each morning so the player can choose **Reload Start of Day** from the pause menu or loss screen.
- **Save Versioning & Migration:**
  - Save format bumped from Version 2 to Version 3 (adding Season, Difficulty, Per-Person Needs, Buildings, Crafting/Tools, and Start-of-Day snapshot).
  - Existing Version 2 saves load cleanly with sensible defaults (Winter, Ironwood, zeroed needs/buildings).
  - Corrupt or unsupported future versions fail gracefully with a readable message—never crashing and never overwriting the user's save.

---

## 6. Art & Presentation Plan

- **Seasonal Camp Scene:** Dynamic ground/sky palette and weather—deep snow and blizzards in Winter; melting snow patches, dark mud, rain, and emerging green grass in Spring; lush greens in Summer; warm russet/gold in Autumn.
- **Camp Structures:** Visual upgrades on the camp map (insulated cabin roof/chimney, smokehouse chimney smoke, trap line stakes, well/barrel, workshop bench, garden beds with sprouts).
- **Character Portraits & Sprites:** Procedural pixel-art portraits for David, Clara, Milo, Elias, and Nora with distinct faces, hair, coat collars, and mood/health expressions (steady, worried, cold/hurt), plus improved in-camp character sprites.

---

## 7. Milestone Order & Cut Lines

| Milestone | Scope | Cut Line |
|---|---|---|
| **M1 — Roadmap** | docs/ROADMAP.md | Planning baseline |
| **M2 — Season Framework + Early Spring Slice** | Calendar/seasons, Winter->Spring transition, Spring weather/palette, food sources, Spring story beats, end-of-demo epilogue, Save v3 migration | **Minimum multi-season foundation** |
| **M3 — Per-Person Needs** | Hunger, Cold, Injury per survivor; Clara's nursing; Milo vulnerability; compact row bars + hover details; winter rebalance | **Core survival depth** |
| **M4 — Camp Building & Upgrades** | 6 structures, Build job, calm Build drawer, camp map visuals & progress | **Foundation cut line (M1–M4)** |
| **M5 — Workshop Crafting & Tools** | 5 craftable items (Snares, Snowshoes, Axe Upgrade, Medicine, Warm Clothing) wired into jobs, expeditions, and recovery | **Full gameplay loop** |
| **M6 — Difficulty & Loss Modes** | Ironwood (permanent) vs Story (reload start of day) in New Game + Pause/Loss UI | **Player accessibility** |
| **M7 — Character Portraits & Art** | Upgraded procedural pixel portraits with expressions + sharper camp sprites | **Visual polish** |
| **M8 — Need Gauge Readability & Full Spring (Days 36–45)** | Labeled per-person Hunger/Cold/Injury gauges across 1280/1920/2560 + Large text; 4 late-spring beats, spring balance & journal variety | **Complete** |
| **M9 — Season III: High Summer (Days 46–70)** | Spring→Summer transition, Chapters 5 & 6 (*High Summer* / *Dry Lightning*), 8 Summer story beats, Heat stress & wildfire smoke, 2 Summer buildings (Fishing Weir, Shade Canopy), 2 recipes (Creek Tackle, Canteens & Hats), sunlit summer visuals | **Complete** |
| **M10 — Season IV: Autumn Harvest (Days 71–95)** | Summer→Autumn transition, Chapters 7 & 8 (*The Turning Leaves* / *First Frost*), 8 Autumn story beats, harvest & preserving systems, Root Cellar & Larder, Salt & Smoke Rack + Yew Hunting Bow, autumn foliage/frost visuals, Day 95 full-year endings | **Complete** |
| **M11 — Full-Year QA, Epilogue Consistency & Character Art Pass** | State-aware full-year epilogues/arcs/vignettes, 45-run full-year QA sweep, seasonal journal pools & Summer Day 55 beat smoothing (max <=3d gap), distinct seasonal character portraits & on-map sprites with condition cues | **Complete** |
| **M13 — Real-Mouse UI Matrix, Scrollable Epilogue, Contextual Tips & Save Compatibility** | Real-mouse matrix across 1280/1920/2560 + Large text (fixed Camp drawer hover-leak/click-through/portrait-peek & bottom-bar modal gating), full scrollable Day 95/demo epilogue, 6 grounded one-time contextual tips with Settings toggle/reset, v1/v2/v3 save migration fixtures, 2560x1440 5-survivor Autumn perf check (6.94 ms/frame) | **Complete** |
| **M14 — Audio Mix Review & Store Packaging** | Human audio mix/volume review, Steam / itch.io packaging | Next phase |
| **M12 — Seasonal Expeditions, Footer/Epilogue Fixes & Joiner Art Verification** | 10 new seasonal expedition sites (Spring: Flooded Logging Road, Abandoned Orchard, Washout Bridge; Summer: Fire Lookout, Downstream Homestead, Dry Timber Burn; Autumn: High-Bench Hunting Grounds, Ski Lodge Thawed Cellar, Old Mine Dry Adit, Pass Road Salt Shed), 10 discoveries, 6 later-visit payoffs, seasonal tool synergies, story-beat & epilogue callbacks, stale Day 1 footer fix, full-year epilogue subtitle fix, live Elias & Nora art verification | **Complete** |
