# What's New in Hard Winter Camp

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
