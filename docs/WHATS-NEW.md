# What's New in Hard Winter Camp

## 3D Walk Retarget & Root-Motion Fix (`3d-camp` Branch, Dec 30, 2026)

- **Corrected T-pose rest pose & Mecanim Humanoid retargeting:**
  - Fixed the MPFB2 character bind mismatch (meshes sat in a 41° A-pose while edit bones were horizontal T-pose) across all 5 character FBXs (`tools/blender/fix_all_tpose_v2.py`), and regenerated all work poses (`tools/blender/generate_work_poses.py`).
  - Exported **CMU Mocap** locomotion clips directly on the CMU skeleton (`tools/blender/export_cmu_fbx.py`: `02_01.bvh` frames 113–245 for `Anim_Walk` and `Anim_WalkInjured`, `09_01.bvh` frames 57–147 for `Anim_Run`) so Unity's Mecanim Humanoid retargeting maps motion cleanly to each character's own proportions (including Milo's child rig).
- **Root-motion relay & pivot-in-place hysteresis:**
  - Fixed root-motion application by relaying `Animator.deltaPosition` from the child `ModelRoot` Animator via `AnimatorRootMotionRelay` to `SurvivorAvatar3D`, locking `NavMeshAgent.nextPosition` to exact root-motion displacement, and gating translation during work-to-walk crossfades and idle ramp-up.
  - Added `Camp3DMovement.ShouldPivotInPlace` hysteresis (enter pivot > 65°, exit < 25°) so sharp reversals turn cleanly in place without corner chatter or sideways foot drag.
- **Playtest locomotion telemetry (`walkmetrics`):**
  - Foot slide: **7.97 cm → 1.73 cm** median (**20.0 cm → 3.90 cm** p95).
  - Arm abduction: **43.4° → 15.13°** mean (**55.6° → 25.38°** p95).
  - Facing error: **4.11°** root p95, **4.59°** body p95 (down from 6.4° body p95).

## 3D Walking Overhaul & Camp Visual Polish (`3d-camp` Branch, Dec 30, 2026)

- **Natural 3D walking & locomotion:**
  - Replaced the earlier CMU `07_01.bvh` retarget with a clean world-vector retarget of **CMU Mocap `02_01.bvh`** (`Anim_Walk.fbx`, 1.16 m/s natural snow walk) plus a slower, hunched **injured walk** (`Anim_WalkInjured.fbx`, 0.94 m/s) for high-injury or severe-cold survivors.
  - Fixed the MPFB2 A-pose vs. Mixamo T-pose arm bind offset so arms hang and swing naturally instead of splaying wide, grounded stance feet to `z = 0` with a smooth cyclic loop seam, and left finger bones at neutral rest.
  - Enabled Unity Humanoid **Foot IK** and **Height From Feet** (`Y = 0` grounding), tuned NavMesh speeds to grounded snow walking (1.26 m/s adult, 1.08 m/s Milo with quicker child cadence), eliminated `Anim_Run` bleed during normal walks, added Animator `Speed` damping, and slowed movement smoothly on sharp turns to stop sideways skating.
- **Firepit & fire tenders:**
  - Rebuilt the firepit with 12 snow-dusted granite ring stones, a charred ash bed, glowing orange ember chunks, and crisscrossed logs.
  - Survivors assigned to tend the fire now gather directly around the stone ring (1.42 m radius, spread across 5 angles facing the flames) with softened `TendFire` and `Chop` arm poses.
- **Distinct Clara outfit & framed cabin windows:**
  - Rebuilt Clara Mercer's 3D model with a burgundy coat, cream knitted shoulder shawl, and cream scarf so she reads clearly apart from David.
  - Upgraded cabin windows with dark timber frames, sills, and 4-pane cross mullions—subdued reflective slate glass by day and warm amber glow at dusk/night.

## Semi-Realistic 3D Characters, Humanoid Animations & Camp Props (`3d-camp` Branch, Dec 30, 2026)

- **5 Custom 3D Humanoid Characters (MPFB2 / MakeHuman CC0):**
  - Modeled **David Mercer**, **Clara Mercer**, **Milo Mercer** (child-proportioned), **Elias Vance**, and **Nora Hale** in Blender 4.2 + MPFB2 on a shared 52-bone Unity Humanoid skeleton (~16k–19.7k tris each) with URP Lit matte winter fabric, skin, and alpha-clipped double-sided hair materials.
  - All 5 FBXs verified in Unity as valid Humanoid Avatars with automatic primitive fallback if any model fails to load.
- **Humanoid Animator Controller & Speed-Matched Locomotion:**
  - Added 9 looping Humanoid clips: `Anim_Walk` and `Anim_Run` retargeted from CMU Graphics Lab Mocap (`07_01` / `09_01`), plus keyframed `Anim_Idle`, `Anim_Chop`, `Anim_Forage`, `Anim_TendFire`, `Anim_Scout`, `Anim_Rest`, and `Anim_SickRest`.
  - Built `HWC_SurvivorAnimator.controller` with a 1D `Locomotion` BlendTree driven by `Speed` (Idle/Walk/Run) and `WalkRate` matched to NavMesh ground speed (including Milo's shorter child stride and injured/cold slowdown) plus `Pose` work states.
  - Attached held job props (felling axe on `RightHand`, forage basket on `LeftHand`) directly to Humanoid hand bones, with head-height-measured name tags.
- **3D Camp Environment Upgrades:**
  - Replaced stacked-cone pines and flat-panel tent with layered alpha-cutout `SpruceTree_A` / `SpruceTree_B` and pitched `MedicalTent` (ridge pole, guy ropes, red cross).
  - Replaced oversized brown rock blobs with photo-scanned Poly Haven boulders using a new snow-dusted cool-grey `GraniteRock` material, grounded scale, and workstation clearance around the woodpile, forage edge, and lookout.
- **Verification:** **267/267** unit tests passing, **0** C# build warnings, steady **~60 FPS** (16.66 ms/frame VSync) at both **1920x1080** and **2560x1440** in 3D view.

---

## Real-Mouse UI Matrix, Scrollable Epilogue, Contextual Tips & Save Compatibility

- **Real-Mouse UI & Hover-Leak Fixes (1280x720, 1920x1080, 2560x1440 + Large Text):**
  - Opening the **Camp (Build/Craft)** drawer now suppresses the underlying Assignments panel—eliminating mini-portrait peek on the drawer edge, need-gauge tooltip hover leaks, and click-through to survivor job buttons.
  - Bottom-bar buttons (*Save*, *Menu*, *Restart*, *Camp*, *Journal*) are now properly disabled whenever a modal overlay is open, preventing drawers from opening behind chapter cards or story modals.
  - Added smooth scroll views and Large-text-safe header heights to both the **Build** and **Craft** tabs, plus hover reasons on disabled Build/Craft buttons.
- **Full Scrollable Epilogue:**
  - Removed the 2-paragraph truncation on the Day 95 full-year and demo epilogue screens. All generated epilogue paragraphs—including seasonal expedition recaps—plus *The Mercers Afterward* arcs and *Choices That Mattered* now render inside a clean scroll region with a quiet *"Scroll for more ↓"* cue.
- **First-Time Contextual Guidance Tips:**
  - Added 6 brief, grounded, one-time dismissible notes (*Choose Your Pace* on Menu, *Reading the Camp* for need gauges, *Camp Projects* on Build, *Workshop Gear* on Craft, *Seasonal Scouting* on expeditions, and *The Pass Changes* on season transitions).
  - Seen flags and enable state persist in the isolated per-profile file (`hard-winter-camp-profile.txt`); **Settings** now includes a **Guidance tips** On/Off toggle and **Reset tips** button.
- **Save Compatibility & Perf Verification:**
  - Added fixture-based migration tests confirming pre-seasons v2, pre-expeditions v1 (with unknown fields), and early-spring v3 saves load cleanly, map legacy expedition sites to the active season, and continue playing without errors.
  - Verified 5-survivor Autumn scene with weather/frost/leaves at native **2560x1440** holds a steady **6.94 ms/frame** (~144 FPS VSync).

---

## Seasonal Expeditions, Footer & Epilogue Polish

- **10 New Seasonal Expedition Sites (15 Total Across the Year):**
  - **Spring (Days 21–45):** *Flooded Logging Road* (lumber & culvert tools, mudslide risk), *Abandoned Orchard* (root cellar preserves & wild greens, low risk), and *Washout Bridge* (stranded county van & first-aid crate, high-water ford risk).
  - **Summer (Days 46–70):** *Fire Lookout* (ridge rations & weather log, heat/smoke exposure), *Downstream Homestead* (river-post produce & curing salt), and *Dry Timber Burn* (seasoned standing pine & crosscut blade, widowmaker hazard).
  - **Autumn (Days 71–95):** *High-Bench Hunting Grounds* (elk & grouse harvest), *Ski Lodge (Thawed Cellar)* (revisited after thaw with deeper pantry stores and rotted-joist risk), *Old Mine (Dry Adit)* (revisited before freeze-up for deep coal seam with blackdamp risk), and *Pass Road Salt Shed* (county winter crew kit & medicine).
- **Discoveries, Tool Synergies & Story Payoffs:**
  - Every seasonal site includes a one-time primary discovery, seasonally tailored tool synergies (*Honed Felling Axe*, *Sun Hat & Canteen*, *Yew Hunting Bow*, *Wool & Fur Gear*), 6 narrative-only later-visit finds, story-beat callbacks (e.g., *Fire Lookout* weather log on *Smoke Over Pine Ridge*), and full-year epilogue mentions.
  - The inline scout picker automatically shows only the 3–5 sites for the current season, keeping the UI uncluttered.
- **Footer & Full-Year Epilogue Fixes:**
  - Fixed a bug where the idle bottom footer could display stale Day 1 text on later days (e.g. mid-summer Day 55 after a save load or day jump); stale day-stamped log lines are now filtered out in favor of current-day context.
  - Updated the Day 95 full-year epilogue subtitle to show `All Four Seasons · Ironwood` (or `Winter: <ending> · <mode>` when winter differed from the full-year ending) instead of `Winter Milestone: ...`.
- **Live Joiner Art Verification:** Verified Elias Vance and Nora Hale's distinct portraits and seasonal on-map sprites live in-game with all 5 survivors active.

---

## Full-Year QA, State-Aware Endings & Seasonal Character Art Pass (Dec 30, 2026)

- **State-Aware Full-Year Epilogues, Arcs & Vignettes:** Day 95 campaign epilogues, character-arc summaries, choices recap, and Spring/Summer/Autumn loss endings now reflect what you actually built, forged, stocked, and decided—no more *"0 structures raised"*, *"0 workshop tools forged"*, phantom smokehouse/root cellar/forestry radio mentions, dead-Milo vignettes, or Day 21 plow epilogues on Day 95.
- **Full-Year Journal & Pacing QA Pass:**
  - Fixed *"for I"* grammar bug in first-person foraging journals.
  - Added dedicated Spring, Summer, and Autumn work/foraging/quiet journal pools and a 20-line Autumn closing pool—eliminating winter snow-crust lines in July and summer *"June light"* lines in November, and cutting within-run repeated sentences by 42% across 45 full-year runs.
  - Added a grounded Day 55 Summer beat (*Low Water at the Bend*) so every season across Days 1–95 has a maximum quiet gap of **<= 3 days** between story beats.
- **Upgraded Character Portraits & Seasonal On-Map Sprites:** David, Clara, Milo, Elias, and Nora now have distinct pixel-art silhouettes (David's broad shoulders/beard/logger cap/suspenders, Clara's chestnut hair bun/shawl/nurse blouse, Milo's pom-pom beanie in winter vs tousled hair in summer, Elias's signature wide-brimmed surveyor hat & silver beard, Nora's dark side braid & trapper hood), **seasonal clothing** (Winter heavy parkas & scarves, Spring/Early Autumn layered jackets & vests, Summer rolled-sleeve shirts), and **condition cues** (bandages/arm sling when injured, shiver & frost tint when cold, heavy eyelids/slouch when tired, fever cloth/cross when sick). Verified at 1280x720 and 2560x1440.
- **Verification:** **241/241** unit & regression tests passing, **0** C# build warnings, campaign balance preserved (**Sensible 74.5%, Family 75.0%, Hardliner 44.0%, Careless 0.0%**).

## Season IV: Autumn Harvest (Days 71–95), Polish Pass & Full-Year Campaign (Dec 30, 2026)

- **Full 4-Season Campaign (Days 1–95):** High Summer now rolls into **Autumn (Days 71–95)** across **Chapter 7: The Turning Leaves** (Days 71–85) and **Chapter 8: First Frost** (Days 86–95). The real campaign ending now resolves on Day 95 (*The Gate Before the Snow*), letting you choose whether to winter at Ironwood Homestead, ride down-valley for winter and return in spring, or stay on as Ironwood's official winter waystation.
- **8 Grounded Autumn Story Beats & Journal Voices:** *The Squash & Bean Harvest* (Day 73), *Elk on the High Bench* (Day 76), *The Forestry Warden's Notice* (Day 79), *Windfall Apples at the Old Orchard* (Day 82), *White Rime on the Porch* (Day 86), *Harlan's Last Run Up the Pass* (Day 89), *Taking Stock of the Cellar* (Day 92), and *The Gate Before the Snow* (Day 95), plus fresh autumn journal openers for David, Clara, and Milo.
- **Autumn Systems, Structure & Crafting:**
  - **Garden Plot Autumn Harvest** yields +3 passive food/day (+4 with Rain Barrel & Well) through Day 85 before tapering to +1 after First Frost.
  - **Root Cellar & Larder** (Autumn structure, 6 wood, 2 work days): +2 preserved food/day and steadier cabin warmth in Autumn, with a timber hillside cellar sprite beside the smokehouse.
  - **Salt & Smoke Rack** (4 wood, 2 food: +1 food per forager in Autumn) and **Yew Hunting Bow** (5 wood: +2 food when foraging or scouting in Autumn).
  - Returning cold & shorter days after Day 86 (higher stove wood draw, crisp frost winds, and biting cold if warmth drops).
- **Visual & UI Polish:**
  - **Seasonal mountain snow line & foliage:** heavy snow caps in Winter, receding snow in Spring, bare rocky granite peaks in High Summer (and bare pine/bush/cabin/lookout roofs), golden/russet foliage and leaf litter in Early Autumn, and an early snow dusting + organic morning rime frost in Late Autumn.
  - **Wildfire smoke haze:** Summer smoke days (Days 58–66 and Summer storms) now render warm amber-ochre haze bands and drifting ash/embers both on the camp scene and behind story/event modals without hurting legibility.
  - **Weir & Canopy sprites:** upgraded Creek Fishing Weir (stepped creek bank, animated ripples, V-stakes & trap basket) and Shade Canopy & Cistern (pitched canvas roof, guy-lines, hooped water barrel).
  - **Active-event footer fix:** bottom bar now displays the active story/event or chapter title when a modal is open and never displays stale journal entries from skipped days.
- **Campaign Balance (200 seeds):** Fixed an unfair Spring/Summer freeze cliff where Warmth 0 dealt deep-winter freeze damage and +20/+28 Cold in mild seasons. Full 95-day campaign win rates: **Sensible 74.5%**, **Family 75.0%**, **Hardliner 44.0%** (up from 26%), **Careless 0.0%**. Winter balance unchanged (**74.5% / 77.0% / 52.5% / 0.0%**).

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
