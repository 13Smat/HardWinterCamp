# What's New in Hard Winter Camp

## Overnight Update — Legible Need Gauges, Full Spring (Days 36–45) & Season III: High Summer (Days 46–70)

The playable campaign now runs **70 in-game days** across three full seasons (**Winter Days 1–20**, **Spring Days 21–45**, and **Summer Days 46–70**), ending in an honest *End of Summer — Autumn Awaits* epilogue.

### 1. Clearly Legible Per-Person Need Gauges
- Replaced the tiny unlabeled micro-bars under HP with a dedicated, labeled **Hunger / Cold (Heat in Summer) / Injury** gauge strip inside each survivor row, complete with framed tracks, numeric readouts, and hover tooltips.
- Verified clean and non-overlapping at **1280×720**, **1920×1080**, **2560×1440**, and **1280×720 Large Text** (with layout regression tests).

### 2. Full Spring Completed (Days 36–45)
- Added 4 grounded late-spring story scenes (*First Furrows*, *The Schoolbook in the Glovebox*, *The Sawyers' Shed*, *Word from the Valley*) covering garden planting, Milo's evening lessons, timber/bridge rebuild, and valley contact.
- Expanded Spring journal openers and closers so 25 Spring days never repeat sentences, and fixed a spring frost-chill bug where moderate spring warmth could trigger winter frost sickness.

### 3. Season III: High Summer (Days 46–70)
- **Spring → Summer Transition:** Surviving Day 45 transitions cleanly into **Season III: High Summer** (Chapter 5 *The Open Pass* on Day 46; Chapter 6 *Dry Lightning* on Day 58) with 8 grounded Summer story scenes covering trail hikers, Milo's swimming hole, wildfire smoke on Pine Ridge, a Forest Service hotshot crew, getting the Mercer pickup running, an August cloudburst, and *The Long Table* finale on Day 70.
- **Summer Systems:** Warm nights cut firewood demand to cooking/watch level; outdoor labor in heatwaves and wildfire smoke builds **Heat** stress (mitigated by Well, Shade Canopy, and Canteens); sheltering in Summer storms takes cover in shaded cabins without burning firewood; foraging and fishing gain a Summer abundance bonus.
- **2 New Structures (8 total):** **Creek Fishing Weir** (+2 passive food in Spring & Summer) and **Shade Canopy & Cistern** (halves Summer heat stress & +1 nightly morale in Summer), both drawn on the camp map.
- **2 New Workshop Recipes (7 total):** **Creek Tackle & Hooks** (+1 food per forager in Spring/Summer) and **Canvas Canteens & Hats** (halves Summer heat gain & lowers storm injury risk).
- **High Summer Visuals:** Sunlit golden-green meadow with wildflowers, sun-baked dirt paths, floating pollen/sun motes on clear days, and copper wildfire haze + drifting ash during smoke days.

---

## Multi-Hour Campaign Foundation (Seasons, Needs, Building, Crafting & Difficulty)

Hard Winter Camp has expanded from a 20-day winter survival story into the foundation for a multi-hour, four-season campaign (see `docs/ROADMAP.md` for the full 4-season plan).

### 1. Seasons & Playable Early Spring (Days 21–35)
- **Surviving Winter continues into Spring:** Making it past Day 20 now triggers a season-transition chapter (*Season II: The Thaw*) and records your Winter milestone in the Endings Gallery while continuing the campaign into **Spring (Days 21–35)**.
- **Thaw visuals & weather:** The camp scene transitions from Winter snow to early-thaw snowmelt and mud (Days 21–26), then mid-spring meadow green (Days 27–35), with slanted spring rain replacing blizzards.
- **Spring survival & story:** Firewood needs ease, wild greens and creek trout add a Spring foraging bonus, and 5 grounded Spring story beats lead into the **End of Early-Spring Demo** epilogue on Day 35.
- **Save Version 3 migration:** Existing v2 saves load automatically with safe defaults; corrupt or unknown versions fail cleanly without crashing.

### 2. Per-Person Survival Needs (Hunger, Cold, Injury)
- Every survivor now tracks **Hunger**, **Cold**, and **Injury** (0–100) alongside Health and Morale.
- **Compact UI:** Three slim micro-bars sit neatly beneath each survivor's status (amber = Hunger, ice-blue = Cold, crimson = Injury) with full numbers and tips on hover.
- **Clara's nursing & child vulnerability:** Injuries halve work output until healed; **Clara's nursing** speeds up injury recovery on Rest and overnight, while 11-year-old **Milo** feels hunger, cold, and heavy labor harder than adults.

### 3. Camp Building & Upgrades
- Click **Camp** on the bottom bar to open the calm **Build / Craft** drawer without cluttering the main screen.
- **6 structures** with resource costs, multi-day Build labor, and visible camp map upgrades (plus scaffolding while under construction):
  - **Insulated Cabin** — Cuts nightly firewood by 1 (min 1) and reduces overnight Cold.
  - **Smokehouse Upgrade** — +1 food per forager every day.
  - **Trap Line** — +1 passive daily food (+2 with Snares).
  - **Rain Barrel & Well** — Halves chill sickness risk and boosts the Spring Garden.
  - **Workshop** — Unlocks tool, gear, and medicine crafting.
  - **Spring Garden Plot** *(Spring+)* — +2 passive fresh food daily (+3 with Well).

### 4. Workshop Crafting & Tools
- Once the **Workshop** is built, switch to the **Craft** tab to make:
  - **Wire Snares** (+1 passive daily food)
  - **Ash Snowshoes** (far expedition sites unlock 3 days earlier, +15% finds, half injury risk)
  - **Honed Felling Axe** (+1 wood per chopper)
  - **Medicine Poultices (x2)** (auto-used on Rest to cure sickness or heal +25 Injury)
  - **Wool & Fur Gear** (halves outdoor Cold gain & cuts nightly Cold by -6)

### 5. Difficulty Modes (Ironwood vs Story)
- Choose your mode on the title screen before starting a new campaign:
  - **Ironwood (Permanent):** One autosave, permanent consequences, no day reload.
  - **Story (Reload Day):** Automatically snapshots the start of each morning so you can **Reload start of Day X** from the Pause menu or Loss screen.

### 6. Upgraded Character Portraits
- Portraits for David, Clara, Milo, Elias, and Nora now feature layered coats, scarves, collars, catchlights, rosy cheeks, and live expressions reacting to morale, cold, sickness, and injury—plus mini-portraits next to each survivor's name on the assignment list.
