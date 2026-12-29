# Hard Winter Camp — Story & Narrative Design

## Premise
When an early blizzard buries **Ironwood Pass**, the Mercer family's truck throws a rod two miles below the summit. They shelter in an abandoned timber camp—two shuttered cabins, a stone hearth, a lookout loft, and a palisade—and must hold out for **20 days** until the county plow breaks through on Day 21.

## Starting Family
- **David Mercer (38, Woodwise):** +1 wood yield. Practical, protective, carries the weight of keeping the stove fed.
- **Clara Mercer (36, Hearthwise):** Nurse; +4 warmth when tending the fire. Steady, observant, protective of Milo's limits.
- **Milo Mercer (11, Child):** Smaller sprite and lighter yields; cannot scout alone, strains on heavy wood hauling, and tires after 3 consecutive work days.

## Joiners
- **Elias Vance (54, Pathfinder, Day 5):** County surveyor separated from his crew. Boosts scout finds and unlocks an Elias-specific Act 2 scene and an Act 3 forestry cache payoff.
- **Nora Hale (41, Forager, Day 12):** Backcountry trapper whose cabin collapsed. Arrives sick; once nursed back to health, boosts foraging and unlocks a Nora-specific Act 3 scene.

## Structure — 3 Acts, 20 Authored Beats (18 per Run)
All beats, variants, options, and endings live as pure data in `HardWinterCamp/Assets/HardWinterCamp/Simulation/StoryCatalog.cs`.

### Act 1: Arrival (Days 1–6)
- **Day 2 — The Dead Radio** (David): repair with wood, let Milo tinker, or strip the cedar case for kindling (sets radio flag payoff for Day 10).
- **Day 3 — Shadows by the Palisade** (Milo): Milo's courage arc opener—walk the gate by lantern light, teach snow tracks from the porch, or bolt the shutter.
- **Day 4 — When the Lantern Dims** (Milo): quiet character moment around Milo's fear of the dark and cold.
- **Day 5 — Footprints at the Gate** (Elias Vance): take Elias in, feed him broth and send him down-valley, or bar the gate.
- **Day 6 — Two Ways to Hold a Roof** (Clara): David and Clara disagree over work pace vs. exhaustion.

### Act 2: The Long Cold (Days 7–13)
- **Day 7 — Thirty-Seven in the Snow** (David): Clara's birthday; open the last tin of peaches with a stub of candle, carve a cedar comb, or lock the tin away.
- **Day 8 — The Locked Pantry** (Milo): send Milo into the crawlspace, burn wood to pry the floor safely, or leave it sealed.
- **Day 9 — The Surveyor's Notebook** (Elias, if alive) / **The Unmarked Ridge** (David, fallback): branching Act 2 scene.
- **Day 10 — Voice on the Ridge** (Clara): radio flag payoff; light a pitch-pine signal fire, hike for the east drop crate, or conserve warmth.
- **Day 11 — The Cracked Flue** (David): mid-Act-2 crisis; climb the icy roof to pack the chimney seam, strip spare bunk slats, or endure the cold draft.
- **Day 12 — The Trapper's Sled** (Nora Hale): take sick Nora in, trade firewood for snares, or turn her away.
- **Day 13 — Milo's Snare Line** (Milo): small win for the child—Milo brings home a snowshoe hare.

### Act 3: The Breaking Point (Days 14–20)
- **Day 14 — The Boy Who Didn't Flinch** (Milo): Milo's courage arc payoff when a roof slide knocks the stovepipe loose—trust him with the lantern or send him behind the bunk curtain.
- **Day 15 — The Debt of Winter** (David): Elias cache payoff if helped or joined; haul supplies, cook a morale-lifting supper, or cut rations.
- **Day 16 — What Nora Left Behind** (Nora, if alive) / **The Cold Table** (Clara, fallback): branching Act 3 character scene.
- **Day 17 — The Padlocked Larder** (Clara): the mathematically "safe" option (padlocking the larder for +4 food) carries a sharp human cost (-10 bond, -8 morale).
- **Day 18 — The Last Two Nights** (Milo): whiteout climax; break up spare bunks for the stove, send a runner to hang a lantern at Milepost 12, or huddle beside the coals.
- **Day 19 — Before the Plow** (Clara): David and Clara's reckoning on the eve of rescue—make peace across the table, share hot pine tea, or split the last watch in silence.

## Reskinned Random Events
Storm, Sickness, and Strangers events use `StoryCatalog.DescribeRandomEvent` to name living survivors and render in the same centered portrait-and-choice story card as authored beats.

## Nightly Journal
`JournalGenerator.cs` rotates across **Clara**, **David**, and **Milo** (every 3rd night when alive), each with a distinct voice, contextual reactions to named workers, weather, hunger, sickness, joiners, and story choices, zero stat dumps, and deduplication so full 20-day runs do not repeat sentences.

## Endings (5)
1. **The Open Door** — All 3 Mercers plus at least one joiner survive with strong family bond (>= 55).
2. **Home Together** — All 3 Mercers survive intact with warm bond and no unredeemed harsh choices.
3. **A Hard Bargain** — All 3 Mercers survive, but low bond (< 65) or cold pragmatism (barring the gate, crawlspace, padlocked larder) leaves a chill.
4. **An Empty Chair** — Camp holds to Day 20, but at least one person was lost.
5. **Lost to the Pass** — Camp falls before the plow arrives.

## Scouting Expeditions & Rationing
- **Named Expeditions (`Expeditions.cs`):** Assigning an adult to Scout sends them to a chosen site unlocked across the winter: **Frozen Creek** (Day 1), **Stranded Bus** (Day 3), **Ranger Station** (Day 5), **Collapsed Ski Lodge** (Day 8), and **Old Mine** (Day 11, or Day 9 with the Ranger Station topo map). Each location has its own risk/reward profile, 2–3 line written outcomes, and one-time story discoveries (old snare cache, driver's first-aid kit, pass topo map, spare radio tube that can wake the Day 10 radio, signs of other survivors, and anthracite coal). Milo still cannot scout alone.
- **Daily Rationing:** One inline control under Assignments chooses **Full**, **Short**, or **Meager** rations, updating the Tonight forecast live. Short and Meager stretch the larder at the cost of morale and health; Milo feels meager rations hardest (heavier morale/health hit and -2 Bond), and the nightly journal reacts in all three voices.

## Character Arcs & Epilogues
- **Milo's Arc (Scared → Brave):** Tracked from Day 3 (*Shadows by the Palisade*) through Day 14 (*The Boy Who Didn't Flinch*) and nightly journal threads, paying off in the epilogue.
- **David & Clara's Arc (Tension → Resolved or Strained):** Tracked from Day 6 (*Two Ways to Hold a Roof*) through Day 19 (*Before the Plow*), paying off in "The Mercers Afterward" on the epilogue screen (and never referencing fallen characters).

## Balance & Pacing
Winter escalates across acts (hearth wood need rises from 2 to 3 in Act 2+, plus +1 wood/night when heating both cabins for 4+ survivors and +2 in Act 3 for 5+; nightly warmth loss rises from 7 to 13 in Act 2 and 19 in Act 3, alongside Act 2–3 ridge cold snaps and chill risk).
Run `tools/HardWinterCamp.Balance` (200 seeds per strategy) to verify win rates and ending distributions:
- Sensible play (smart expeditions + emergency short rations): **73.0%** wins (Open Door 83, Empty Chair 63, Camp Lost 54).
- Family-first play: **75.5%** wins (Home Together 80, Empty Chair 71, Camp Lost 49).
- Hardliner play: **82.5%** wins (Hard Bargain 90, Empty Chair 75, Camp Lost 35).
- Careless play: **0.0%** wins (Camp Lost 200).

## Cold Open
New stories open with a skippable 4-card pixel-illustrated sequence (`ColdOpenCatalog.cs` / `ColdOpenView.cs`) showing the storm closing in on Ironwood Pass, the truck throwing a rod two miles below the summit, the family's walk up the logging spur by lantern light, and their arrival at the abandoned camp. `Continue` skips straight back into the camp.

## Atmosphere: Audio & Visuals
- **Procedural Audio (`CampAudioModel.cs` / `CampAudioEngine.cs`):** Synthesizes all clips in code at startup (22,050 Hz mono PCM) with zero external audio assets: a gusting wind bed driven by storms, cold, and act escalation; a hearth crackle scaled to warmth; a sparse 16-second D-minor ambient loop; soft UI clicks; and a resonant chime for chapters, story scenes, and nightly journal entries.
- **Pause Menu & Settings Panel:** Press `Esc` during play to open the Pause Menu (Resume, Settings, Journal, Save and quit to menu). Settings (also available from the Title Menu) stores Master, Music, and Ambience & SFX volumes, Mute, Fullscreen/Windowed display, and **Text size (Normal / Large)** in `PlayerPrefs` (separate from run saves). Automated playtest mode (`-hwc-auto`) defaults to muted and never writes to `PlayerPrefs`.
- **Day-to-Night & Weather Visuals:** Ending a day eases through amber dusk into a deep midnight-indigo starry night where soft procedural radial glows illuminate the hearth, cabin windows, porch/lookout lanterns, and sick tent lamp. The camp sits beneath layered snow-capped peaks with snowdrifts, packed snow trails, and a stone hearth ring.
- **UX Polish:** Top-bar `Bond` explains itself on hover, a dismissible Day 1 Guide introduces the five job icons plus Morale and Bond, and Restart asks for confirmation before discarding the current run.
