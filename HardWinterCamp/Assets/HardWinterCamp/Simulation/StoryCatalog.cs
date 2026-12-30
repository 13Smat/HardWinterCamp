using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum EndingId
    {
        None = 0,
        HomeTogether = 1,
        TheOpenDoor = 2,
        HardBargain = 3,
        EmptyChair = 4,
        CampLost = 5
    }

    public sealed class ChapterDef
    {
        public int Act;
        public int StartDay;
        public string Title;
        public string Subtitle;
        public string Body;
    }

    public sealed class BodyVariant
    {
        public string RequiredFlag;
        public string Body;
    }

    public sealed class JoinerDef
    {
        public string Name;
        public Trait Trait;
        public int Age;
        public bool StartsSick;
        public string Backstory;
    }

    public sealed class StoryOptionDef
    {
        public string Id;
        public string Label;
        public string Hint;
        public int RequireWood;
        public int RequireFood;
        public bool RequireFreeSlot;
        public bool RequireHealthyAdult;
        public int FoodDelta;
        public int WoodDelta;
        public int WarmthDelta;
        public int MoraleDelta;
        public int BondDelta;
        public int ChildMoraleDelta;
        public int ChildHealthDelta;
        public int AdultHealthDelta;
        public int AllHealthDelta;
        public string SetFlag;
        public string OutcomeText;
        public JoinerDef Joiner;
        public string BonusIfFlag;
        public string BonusIfAltFlag;
        public int BonusFoodDelta;
        public int BonusWoodDelta;
        public string BonusOutcomeText;
    }

    public sealed class StoryBeatDef
    {
        public string Id;
        public int Day;
        public int Act;
        public string Title;
        public string Speaker;
        public string RequiresSurvivorName;
        public string[] RequiresLiving;
        public string DefaultBody;
        public List<string> SeedAlternates = new List<string>();
        public List<BodyVariant> Variants = new List<BodyVariant>();
        public List<StoryOptionDef> Options = new List<StoryOptionDef>();

        public bool Matches(GameState state)
        {
            if (state == null) return string.IsNullOrEmpty(RequiresSurvivorName);
            if (!string.IsNullOrEmpty(RequiresSurvivorName) && !HasLivingPrefix(state, RequiresSurvivorName))
            {
                return false;
            }
            if (RequiresLiving != null)
            {
                for (int r = 0; r < RequiresLiving.Length; r++)
                {
                    if (!HasLivingPrefix(state, RequiresLiving[r])) return false;
                }
            }
            return true;
        }

        public string ResolveSpeaker(GameState state)
        {
            if (state == null || string.IsNullOrEmpty(Speaker)) return Speaker;
            // Visiting strangers (Elias/Nora on arrival day) speak even before joining.
            if (Id == "act1_elias" || Id == "act2_nora") return Speaker;
            string first = Speaker.Split(' ')[0];
            if (HasLivingPrefix(state, first)) return Speaker;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (state.Survivors[i].Alive) return state.Survivors[i].Name;
            }
            return Speaker;
        }

        static bool HasLivingPrefix(GameState state, string prefix)
        {
            if (state == null || state.Survivors == null || string.IsNullOrEmpty(prefix)) return false;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && s.Name != null && s.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public string ResolveBody(GameState state)
        {
            if (state != null)
            {
                if (Id == "act3_whiteout" && !HasLivingPrefix(state, "Milo"))
                {
                    return "A final January whiteout slams into Ironwood Pass just as distant yellow strobes flicker somewhere down the lower switchback. The county plow is two miles out and fighting ten-foot drifts. Your cabin walls shudder and the stove is eating dry pine faster than you can split it. Everything comes down to how you cross the last forty-eight hours.";
                }
                for (int i = 0; i < Variants.Count; i++)
                {
                    if (state.HasFlag(Variants[i].RequiredFlag))
                    {
                        return Variants[i].Body;
                    }
                }
            }
            if (state != null && SeedAlternates != null && SeedAlternates.Count > 0)
            {
                int slot = (Math.Abs(state.Seed) + Day) % (1 + SeedAlternates.Count);
                if (slot > 0)
                {
                    return SeedAlternates[slot - 1];
                }
            }
            return DefaultBody;
        }

        /// <summary>Body for display, plus any quiet payoff lines from later expedition discoveries.</summary>
        public string ResolveDisplayBody(GameState state)
        {
            string body = ResolveBody(state);
            string payoff = state != null ? ExpeditionPayoffs.ForBeat(Id, state) : "";
            return string.IsNullOrEmpty(payoff) ? body : body + "\n\n" + payoff;
        }
    }

    /// <summary>
    /// Narrative-only payoffs for the optional later discoveries at the Lodge and the Mine.
    /// These never change resources, so balance is unaffected.
    /// </summary>
    public static class ExpeditionPayoffs
    {
        public const string LodgeLedger = "exp_lodge_ledger";
        public const string LodgeSkis = "exp_lodge_skis";
        public const string MineLetter = "exp_mine_letter";
        public const string SpringRoadLedger = "exp_spring_road_ledger";
        public const string SpringOrchardAlmanac = "exp_spring_orchard_almanac";
        public const string SummerLookoutCompass = "exp_summer_lookout_compass";
        public const string SummerHomesteadNote = "exp_summer_homestead_note";
        public const string AutumnLodgeBell = "exp_autumn_lodge_bell";
        public const string AutumnMineLantern = "exp_autumn_mine_lantern";

        public static string ForBeat(string beatId, GameState state)
        {
            var parts = new List<string>();
            if (beatId == "act3_debt" && state.HasFlag(LodgeLedger))
            {
                parts.Add("On the shelf sits the lodge register, its last page reading: 'If you find this, keep the fire lit. Someone always comes up the pass.' David reads it twice before he closes the book.");
            }
            if (beatId == "act3_whiteout" && state.HasFlag(LodgeSkis))
            {
                parts.Add("The old wooden skis from the lodge lean by the door, waxed and ready, in case someone has to go out into the white.");
            }
            if (beatId == "act3_couple_reckoning" && state.HasFlag(MineLetter))
            {
                parts.Add("The miner's letter from the lunch pail lies folded beside the lantern. 'Tell her I kept working so she could be warm.' Neither of them has to say why they kept it.");
            }
            if (beatId == "spring_garden_seed" && (state.HasFlag("exp_spring_orchard_cellar") || state.HasFlag(SpringOrchardAlmanac)))
            {
                parts.Add("Beside the seed packets sits the old orchard almanac from the south bench, its frost-pocket dates underlined in pencil.");
            }
            if (beatId == "spring_mill_parts" && (state.HasFlag("exp_spring_culvert_tools") || state.HasFlag(SpringRoadLedger)))
            {
                parts.Add("The iron wedges and road tally salvaged from the Flooded Logging Road already sit on the workbench—half the heavy work is already spoken for.");
            }
            if ((beatId == "summer_smoke_ridge" || beatId == "summer_forest_crew") && (state.HasFlag("exp_summer_lookout_log") || state.HasFlag(SummerLookoutCompass)))
            {
                parts.Add("With the Fire Lookout weather log open on the table, David can already name the wind shift off Pine Ridge before the ash reaches the clearing.");
            }
            if (beatId == "summer_harvest_table" && (state.HasFlag("exp_summer_trade_salt") || state.HasFlag(SummerHomesteadNote)))
            {
                parts.Add("Coarse curing salt from the Downstream Homestead sits in stoneware crocks by the door, and the porch note's promise hangs pinned above the stove.");
            }
            if (beatId == "autumn_elk_sign" && state.HasFlag("exp_autumn_elk_cache"))
            {
                parts.Add("The smokehouse already carries the rich cedar tang of the High-Bench elk harvest—for once, autumn feels like surplus instead of panic.");
            }
            if (beatId == "autumn_county_warden" && state.HasFlag(AutumnLodgeBell))
            {
                parts.Add("The tarnished brass desk bell from the thawed Ski Lodge sits on the porch rail; the warden taps it once and grins at how much of the ridge you have reclaimed.");
            }
            if (beatId == "autumn_second_winter_stores" && (state.HasFlag("exp_autumn_mine_seam") || state.HasFlag(AutumnMineLantern)))
            {
                parts.Add("Stacked anthracite from the Old Mine's dry adit gleams black beside the woodshed, and the salvaged carbide lantern hangs ready by the door.");
            }
            return string.Join("\n\n", parts.ToArray());
        }
    }

    public sealed class RandomEventNarrative
    {
        public string Title;
        public string Speaker;
        public string Body;
    }

    public sealed class EndingDef
    {
        public EndingId Id;
        public string Title;
        public string Subtitle;
        public string Epilogue;
    }

    /// <summary>
    /// Data-driven catalog of acts, 17 authored story beats (15 per run with joiner branches),
    /// reskinned narrative weather/sickness/gate events, flag payoffs, and 5 endings.
    /// Pure C# data with zero UnityEngine dependencies.
    /// </summary>
    public static class StoryCatalog
    {
        public static readonly IReadOnlyList<ChapterDef> Chapters = new List<ChapterDef>
        {
            new ChapterDef
            {
                Act = 1,
                StartDay = 1,
                Title = "Chapter 1: Arrival",
                Subtitle = "Ironwood Pass",
                Body = "The truck threw a rod two miles below the summit before noon, and snow has already erased the ruts behind you. Two shuttered timber cabins, a stone hearth, and a stack of green pine are all that stand between your family and twenty days of winter until the county plow breaks through."
            },
            new ChapterDef
            {
                Act = 2,
                StartDay = 7,
                Title = "Chapter 2: The Long Cold",
                Subtitle = "Snow to the Sills",
                Body = "A week in, the drifts sit level with the cabin windows and the easy deadfall is gone. The smokehouse shelves look wider every evening, tempers shorten around the lantern, and every knock at the palisade asks what kind of people you intend to be when spring comes."
            },
            new ChapterDef
            {
                Act = 3,
                StartDay = 14,
                Title = "Chapter 3: The Breaking Point",
                Subtitle = "Six Days to the Plow",
                Body = "The cold has stopped feeling like weather and started feeling like a ledger. Six nights remain before the county road crew can clear the high switchbacks. Every kindness you risked—and every door you barred—now comes due beside the stove."
            }
        };

        public static readonly IReadOnlyList<StoryBeatDef> Beats = new List<StoryBeatDef>
        {
            // ACT 1 — ARRIVAL (Days 1–6)
            new StoryBeatDef
            {
                Id = "act1_radio",
                RequiresLiving = new[] { "David", "Clara" },
                Day = 2,
                Act = 1,
                Title = "The Dead Radio",
                Speaker = "David Mercer",
                DefaultBody = "Up in the lookout loft, David finds a hand-crank forestry radio wrapped in stiff oilcloth. The aerial wire is snapped clean off and green corrosion crusts the battery posts. Clara says the county plow crew broadcasts weather clearances on the forestry band—if the box still has a voice, it is the only way you will hear them coming before the snow closes the ridge.",
                SeedAlternates = new List<string>
                {
                    "Behind a crate of rusted wedges in the lookout loft, David uncovers an old forestry transceiver in a dented cedar box. Its dial glass is cracked and the lead wire hangs loose, but the brass crank still turns smoothly. Clara reminds him the county road crew checks in on that band—if it can catch even static, you will know when the plows start climbing."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "fix_radio",
                        Label = "Burn extra wood and splice the wiring tonight",
                        Hint = "-2 wood, +6 family bond, +4 morale. May catch the road crew later.",
                        RequireWood = 2,
                        WoodDelta = -2,
                        MoraleDelta = 4,
                        BondDelta = 6,
                        SetFlag = "radio_repaired",
                        OutcomeText = "David and Clara splice the lead by hearthlight until the dial glows faint green."
                    },
                    new StoryOptionDef
                    {
                        Id = "milo_radio",
                        Label = "Let Milo clean the copper coil by the fire",
                        Hint = "Free. Milo +10 morale, +5 family bond. Keeps his hands busy.",
                        ChildMoraleDelta = 10,
                        BondDelta = 5,
                        SetFlag = "radio_milo",
                        OutcomeText = "Milo spreads the tiny brass screws on his coat and hums while he scrapes the terminals clean."
                    },
                    new StoryOptionDef
                    {
                        Id = "strip_radio",
                        Label = "Split the dry cedar casing for kindling",
                        Hint = "+2 wood, -4 morale. Practical, but the dial goes dark for good.",
                        WoodDelta = 2,
                        MoraleDelta = -4,
                        SetFlag = "radio_stripped",
                        OutcomeText = "David splits the cedar housing with the hatchet. The stove flares bright, and the mountain goes silent."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act1_milo_shadows",
                RequiresLiving = new[] { "Milo" },
                Day = 3,
                Act = 1,
                Title = "Shadows by the Palisade",
                Speaker = "Milo Mercer",
                DefaultBody = "At dusk the wind begins to moan through the notched timber posts of the palisade. Milo presses his sleeve against the frosted pane, watching the pine shadows stretch across the snow. \"Something is moving out by the gate,\" he says softly, shoulders drawn tight around his ears. It is only drifting spindrift, yet the dark beyond the fire looks vast to an eleven-year-old.",
                SeedAlternates = new List<string>
                {
                    "Just after sundown, a sudden gust rattles the gate latch and knocks a drift of snow off the lookout eaves. Milo pulls his knees up on the bunk, staring past the frost ferns on the glass. \"There's something out past the pines,\" he whispers, gripping David's coat sleeve. The yard is empty, yet the forest feels pressed right against the fence tonight."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "milo_walk_gate",
                        Label = "Walk the palisade line with him by lantern light",
                        Hint = "-2 warmth, +5 family bond, Milo +6 morale. Helps Milo face the dark.",
                        WarmthDelta = -2,
                        BondDelta = 5,
                        ChildMoraleDelta = 6,
                        SetFlag = "milo_brave_step",
                        OutcomeText = "Milo grips the lantern bail with both mittens and walks the whole timber line without looking back once."
                    },
                    new StoryOptionDef
                    {
                        Id = "milo_porch_watch",
                        Label = "Teach him to read snow tracks from the porch step",
                        Hint = "Free. +3 family bond, Milo +4 morale.",
                        BondDelta = 3,
                        ChildMoraleDelta = 4,
                        SetFlag = "milo_brave_step",
                        OutcomeText = "By dusk Milo can tell a hare's track from a drifting branch, and the dark beyond the fence looks smaller."
                    },
                    new StoryOptionDef
                    {
                        Id = "milo_stay_inside",
                        Label = "Bolt the shutter and keep him beside the stove",
                        Hint = "Free. Milo -4 morale. Keeps him sheltered and fearful.",
                        ChildMoraleDelta = -4,
                        SetFlag = "milo_sheltered",
                        OutcomeText = "The shutter latches tight, though Milo pulls his knees up every time the wind hits the boards."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act1_milo_fear",
                RequiresLiving = new[] { "Milo" },
                Day = 4,
                Act = 1,
                Title = "When the Lantern Dims",
                Speaker = "Milo Mercer",
                DefaultBody = "Long after supper, Milo sits upright in his bunk with his knees pulled to his chin. The wind is whining through the roof ridge like an iron wire. \"Dad,\" he whispers so Clara won't wake, \"what if the plow doesn't know we're up here? What if the fire goes out while we're asleep?\" His hands are cold even inside his wool sleeves, and he is watching your face for the truth.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "stay_with_milo",
                        Label = "Bank the stove high and sit beside his bunk until dawn",
                        Hint = "-1 wood, +8 family bond, Milo +10 morale. Adult loses 4 hp from lost sleep.",
                        RequireWood = 1,
                        WoodDelta = -1,
                        BondDelta = 8,
                        ChildMoraleDelta = 10,
                        AdultHealthDelta = -4,
                        SetFlag = "milo_comforted",
                        OutcomeText = "David feeds an extra split into the stove and tells stories about the summer creek until Milo's breathing steadies."
                    },
                    new StoryOptionDef
                    {
                        Id = "teach_milo_watch",
                        Label = "Give him a job: counting the wood marks at dawn",
                        Hint = "Free. +5 family bond, Milo +6 morale. Turns fear into purpose.",
                        BondDelta = 5,
                        ChildMoraleDelta = 6,
                        SetFlag = "milo_given_watch",
                        OutcomeText = "Milo clutches the stub of carpenter's pencil like a badge and nods once before lying back down."
                    },
                    new StoryOptionDef
                    {
                        Id = "tell_milo_sleep",
                        Label = "Tell him to pull the quilt up and save his strength",
                        Hint = "Free. -5 family bond, Milo -6 morale. Keeps everyone resting.",
                        BondDelta = -5,
                        ChildMoraleDelta = -6,
                        SetFlag = "milo_brushed_off",
                        OutcomeText = "Milo turns toward the timber wall without another word, and the cabin stays heavy until morning."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act1_elias",
                Day = 5,
                Act = 1,
                Title = "Footprints at the Gate",
                Speaker = "Elias Vance",
                DefaultBody = "At dusk an older man leans against the palisade, clutching a leather map case with frost-white fingers. \"Elias Vance, county survey,\" he wheezes through a frozen scarf. \"Crew turned back at the lower bridge and I took the wrong fork in the squall. One night by your fire, or I won't make the creek.\" Another mouth shrinks your pantry, yet nobody knows Ironwood Pass better.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "elias_join",
                        Label = "Open the gate and take Elias in",
                        Hint = "-2 food (needs 4). Elias joins as a Pathfinder (+scout finds). +4 morale.",
                        RequireFood = 4,
                        RequireFreeSlot = true,
                        FoodDelta = -2,
                        MoraleDelta = 4,
                        BondDelta = 4,
                        SetFlag = "elias_joined",
                        OutcomeText = "Elias thaws his hands over the stove and spreads his weathered survey maps across the table.",
                        Joiner = new JoinerDef
                        {
                            Name = "Elias Vance",
                            Trait = Trait.Pathfinder,
                            Age = 54,
                            StartsSick = false,
                            Backstory = "County surveyor separated from his crew; knows every ridge cache in Ironwood Pass."
                        }
                    },
                    new StoryOptionDef
                    {
                        Id = "elias_helped",
                        Label = "Give him hot broth and point him down-valley",
                        Hint = "-3 food, +4 family bond, +2 morale. He promises to tell the road crew.",
                        RequireFood = 3,
                        FoodDelta = -3,
                        MoraleDelta = 2,
                        BondDelta = 4,
                        SetFlag = "elias_helped",
                        OutcomeText = "Elias drinks the broth standing up, marks a forestry cache on your table, and vanishes into the pines."
                    },
                    new StoryOptionDef
                    {
                        Id = "elias_refused",
                        Label = "Keep the gate barred",
                        Hint = "No food spent. -7 morale, -6 family bond.",
                        MoraleDelta = -7,
                        BondDelta = -6,
                        SetFlag = "elias_refused",
                        OutcomeText = "Nobody looks at the window while Elias's boots crunch back toward the dark trees."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act1_disagreement",
                RequiresLiving = new[] { "David", "Clara", "Milo" },
                Day = 6,
                Act = 1,
                Title = "Two Ways to Hold a Roof",
                Speaker = "Clara Mercer",
                DefaultBody = "After Milo goes to bed, Clara sets the soup ladle down harder than she means to. \"You're running us like a logging crew, David,\" she says quietly. \"We're six days into twenty, your hands are split open, and Milo fell asleep in his coat. If we push at this pace we'll break before the drifts peak.\" David points to the shrinking woodpile outside. \"If we slow down, the cold breaks us first.\"",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "side_with_clara",
                        Label = "Back off tomorrow and share a warm supper tonight",
                        Hint = "-1 food, -1 wood. +8 family bond, +6 morale, +4 hp to all.",
                        RequireFood = 1,
                        RequireWood = 1,
                        FoodDelta = -1,
                        WoodDelta = -1,
                        BondDelta = 8,
                        MoraleDelta = 6,
                        AllHealthDelta = 4,
                        SetFlag = "family_paced",
                        OutcomeText = "David exhales and sits down beside Clara. For once, nobody argues over the morning list."
                    },
                    new StoryOptionDef
                    {
                        Id = "push_harder",
                        Label = "Keep the strict work schedule—safety comes from stores",
                        Hint = "+2 wood. Safe for the woodpile, but -8 family bond and -6 morale.",
                        WoodDelta = 2,
                        BondDelta = -8,
                        MoraleDelta = -6,
                        SetFlag = "family_pushed",
                        OutcomeText = "David stacks two more armloads by lantern light while Clara washes the bowls in cold silence."
                    },
                    new StoryOptionDef
                    {
                        Id = "split_burden",
                        Label = "Promise to let Clara call rest days without argument",
                        Hint = "Free. +4 family bond, +3 morale.",
                        BondDelta = 4,
                        MoraleDelta = 3,
                        SetFlag = "clara_leads_pace",
                        OutcomeText = "David hands Clara the chalk for the chore board. Neither of them smiles, yet the room softens."
                    }
                }
            },

            // ACT 2 — THE LONG COLD (Days 7–13)
            new StoryBeatDef
            {
                Id = "act2_birthday",
                RequiresLiving = new[] { "David", "Clara", "Milo" },
                Day = 7,
                Act = 2,
                Title = "Thirty-Seven in the Snow",
                Speaker = "David Mercer",
                DefaultBody = "When David checks the pencil tally on the doorframe, he stops cold: it is Clara's thirty-seventh birthday. At the bottom of the truck's glovebox duffel sits one dented tin of sliced peaches and half a beeswax birthday candle from last autumn. Clara has been rationing her own cup of broth since Tuesday so Milo gets the thicker ladle. Spending the tin tonight feels reckless, and ignoring the date feels worse.",
                SeedAlternates = new List<string>
                {
                    "While sharpening a stove-stick by the lantern, David glances at the calendar scratches on the wall and realizes it is Clara's thirty-seventh birthday. Tucked inside the canvas tool roll from the truck is one last dented can of sliced peaches and a stub of beeswax candle. Clara is asleep by the fire, worn thin from keeping everyone warm."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "celebrate_clara",
                        Label = "Open the peaches and light the stub of candle",
                        Hint = "-1 wood for a warm hearth. +10 family bond, +9 morale.",
                        RequireWood = 1,
                        WoodDelta = -1,
                        BondDelta = 10,
                        MoraleDelta = 9,
                        SetFlag = "clara_birthday_kept",
                        OutcomeText = "Clara laughs with tears on her lashes when Milo carries the tin lid across the room with one tiny flame."
                    },
                    new StoryOptionDef
                    {
                        Id = "save_peaches_note",
                        Label = "Save the tin for a harder week, but carve her a cedar comb",
                        Hint = "+1 food saved, +4 family bond, +3 morale.",
                        FoodDelta = 1,
                        BondDelta = 4,
                        MoraleDelta = 3,
                        SetFlag = "clara_birthday_quiet",
                        OutcomeText = "Clara slips the rough cedar comb into her apron pocket and kisses the top of Milo's head."
                    },
                    new StoryOptionDef
                    {
                        Id = "skip_birthday",
                        Label = "Keep the tin locked in the larder and say nothing",
                        Hint = "+2 food, -7 family bond, -5 morale.",
                        FoodDelta = 2,
                        BondDelta = -7,
                        MoraleDelta = -5,
                        SetFlag = "clara_birthday_skipped",
                        OutcomeText = "Nobody mentions the date, though Clara lingers by the calendar marks long after the fire burns down."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_pantry",
                RequiresLiving = new[] { "Milo" },
                Day = 8,
                Act = 2,
                Title = "The Locked Pantry",
                Speaker = "Milo Mercer",
                DefaultBody = "Behind the collapsed rafters of the second cabin, Milo spots a steel-banded foreman's pantry through a crawlspace barely wide enough for a boy's shoulders. Tin cans glint behind the rusted wire mesh—beans, lard, maybe salt pork. The beams overhead groan whenever the ridge wind shifts. You can burn dry timber to pry the floorboards from above, send Milo under the timber, or walk away.",
                SeedAlternates = new List<string>
                {
                    "While gathering fallen shingles behind the second cabin, Milo spots an iron-hinged foreman's larder beneath a collapsed beam. The gap is only wide enough for a kid to wriggle through, and dusty jars of beans and salt pork glint behind the wire screen. The rafters above creak whenever the wind shifts."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "milo_crawl",
                        Label = "Send Milo through the crawlspace",
                        Hint = "+5 food. Milo -14 hp, -10 morale, -10 family bond.",
                        FoodDelta = 5,
                        ChildHealthDelta = -14,
                        ChildMoraleDelta = -10,
                        BondDelta = -10,
                        SetFlag = "milo_sent_crawlspace",
                        OutcomeText = "Milo drags out five heavy tins with scraped palms and wide, shaken eyes. Clara barely speaks at supper."
                    },
                    new StoryOptionDef
                    {
                        Id = "pry_floor",
                        Label = "Spend firewood and wedges to pry the floor from above",
                        Hint = "-2 wood, +4 food, +4 family bond. Keeps Milo safe.",
                        RequireWood = 2,
                        WoodDelta = -2,
                        FoodDelta = 4,
                        BondDelta = 4,
                        SetFlag = "pried_pantry",
                        OutcomeText = "David wedges dry planks under the joists and lifts the crate safely while Milo holds the lantern."
                    },
                    new StoryOptionDef
                    {
                        Id = "leave_pantry",
                        Label = "Leave it sealed—it's not worth the roof coming down",
                        Hint = "Free. +3 family bond, -2 morale.",
                        BondDelta = 3,
                        MoraleDelta = -2,
                        SetFlag = "pantry_left",
                        OutcomeText = "You nail a warning plank across the gap. The cans stay buried, and nobody gets hurt."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_elias_survey",
                Day = 9,
                Act = 2,
                Title = "The Surveyor's Notebook",
                Speaker = "Elias Vance",
                RequiresSurvivorName = "Elias",
                DefaultBody = "Elias sets his brass calipers on the table beside his oilskin notebook. \"I paced the drift depth at the north switchback,\" he says, tapping a penciled contour line. \"There's a logging culvert half a mile east where the wind scours the pine deadfall bare. It's a hard march in knee-deep crust, and my knees aren't forty anymore—but it could keep your stove fed through the worst of the pass.\"",
                SeedAlternates = new List<string>
                {
                    "Elias spreads his oilskin notebook across the table and weights the corners with his brass calipers. \"The north switchback is drifted past the fence posts,\" he says, tapping a penciled line, \"but half a mile east there's a logging culvert where the wind keeps the deadfall swept bare. My knees won't thank me for the march, but that timber could keep the stove fed through the worst of it.\""
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "elias_culvert_run",
                        Label = "Go with Elias to haul timber from the culvert",
                        Hint = "+5 wood, -6 hp to a healthy adult, +5 morale.",
                        RequireHealthyAdult = true,
                        WoodDelta = 5,
                        AdultHealthDelta = -6,
                        MoraleDelta = 5,
                        BondDelta = 3,
                        SetFlag = "elias_survey_trusted",
                        OutcomeText = "You and Elias return at dusk hauling dry spruce poles, faces windburned and the woodpile doubled."
                    },
                    new StoryOptionDef
                    {
                        Id = "elias_teach_map",
                        Label = "Stay in camp and have Elias chart the safe slopes for everyone",
                        Hint = "Free. +2 food, +2 wood, +4 family bond.",
                        FoodDelta = 2,
                        WoodDelta = 2,
                        BondDelta = 4,
                        MoraleDelta = 3,
                        SetFlag = "elias_mapped_camp",
                        OutcomeText = "Elias marks every wind-sheltered draw on the cabin wall in charcoal, saving miles of wasted trudging."
                    },
                    new StoryOptionDef
                    {
                        Id = "elias_hold_back",
                        Label = "Tell Elias not to risk the ridge—keep him by the hearth",
                        Hint = "Free. +3 hp to all, -2 morale.",
                        AllHealthDelta = 3,
                        MoraleDelta = -2,
                        SetFlag = "elias_kept_close",
                        OutcomeText = "Elias closes his notebook with a polite nod and spends the afternoon sharpening the spare axe."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_empty_ridge",
                RequiresLiving = new[] { "David" },
                Day = 9,
                Act = 2,
                Title = "The Unmarked Ridge",
                Speaker = "David Mercer",
                DefaultBody = "From the lookout loft, the whiteout finally lifts enough to show three miles of buried logging roads, every landmark smoothed into identical swells of snow. Without a local surveyor's eye, every trip past the palisade is guesswork. David spots a weathered forestry blaze on a leaning spruce across the ravine—maybe a supply shed, maybe an empty lean-to—and wonders whether to gamble the daylight.",
                SeedAlternates = new List<string>
                {
                    "By midmorning the clouds thin enough for David to climb the lookout ladder and study the buried valley. Every logging road looks like every other, a long white fold between the pines. Across the ravine a faded orange forestry blaze shows on a leaning spruce, half hidden by drift. It might mark a supply shed or nothing at all, and the daylight is already short."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "cross_ravine",
                        Label = "Cross the ravine alone to check the blazed spruce",
                        Hint = "+3 food, +2 wood, -8 hp to a healthy adult.",
                        RequireHealthyAdult = true,
                        FoodDelta = 3,
                        WoodDelta = 2,
                        AdultHealthDelta = -8,
                        SetFlag = "ravine_crossed",
                        OutcomeText = "David crawls back through the gate numb to the ribs, dragging a rusted forestry tin and dry kindling."
                    },
                    new StoryOptionDef
                    {
                        Id = "blaze_own_trail",
                        Label = "Mark short, safe loops inside the tree line instead",
                        Hint = "+2 wood, +3 morale, +3 family bond.",
                        WoodDelta = 2,
                        MoraleDelta = 3,
                        BondDelta = 3,
                        SetFlag = "safe_loops_blazed",
                        OutcomeText = "David ties red cloth strips to the nearest pines so nobody can lose sight of the chimney smoke."
                    },
                    new StoryOptionDef
                    {
                        Id = "come_down_early",
                        Label = "Climb down and save your warmth for tonight",
                        Hint = "+5 warmth, -2 morale.",
                        WarmthDelta = 5,
                        MoraleDelta = -2,
                        SetFlag = "lookout_abandoned",
                        OutcomeText = "The hatch bangs shut against the wind. Whatever waits across the ravine can stay under snow."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_signal",
                Day = 10,
                Act = 2,
                Title = "Voice on the Ridge",
                Speaker = "Clara Mercer",
                DefaultBody = "Just before dusk, a deep diesel thrum rolls down Ironwood Pass—a snowcat or a county scout rig testing the lower switchback, then fading behind the ridge. The forestry radio sits dark on the table. Even without a voice on the band, a tall pine flare on the lookout platform might cut through the haze if you dare burn the wood.",
                SeedAlternates = new List<string>
                {
                    "Near dusk a low engine note carries up the valley, a plow or a snowcat working somewhere below the ridge, and then the wind swallows it. The forestry radio sits silent on the table. If anyone is down there, a tall pine flare on the lookout platform might be the only thing they could see through the haze, if you can spare the wood to burn."
                },
                Variants = new List<BodyVariant>
                {
                    new BodyVariant
                    {
                        RequiredFlag = "radio_repaired",
                        Body = "The repaired forestry radio crackles to life at dusk. \"—County Two to base, drifts twelve feet at Milepost 12. Ten more days to the summit camp. If anyone is holding Ironwood, light a signal on the ridge or check the east drop crate!\" Clara grips David's arm; for the first time in ten days, someone knows you are alive."
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "radio_milo",
                        Body = "Milo's tin-foil aerial catches a burst of static—then a clear voice: \"—County Two, ten days to Ironwood summit. Dropped an emergency crate on the east ridge!\" Milo beams so wide the whole cabin warms. The road crew is real, and they are climbing toward you."
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "exp_ranger_radio",
                        Body = "With the spare vacuum tube salvaged from the Ranger Station clicked into place, the forestry radio hums alive at dusk: \"—County Two, ten days to Ironwood summit. Emergency crate dropped on the east ridge!\" Clara exhales for the first time in days. Someone is coming up the pass."
                    }
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "signal_fire",
                        Label = "Build a bright pitch-pine signal fire on the lookout",
                        Hint = "-3 wood, +10 morale, +8 family bond. Marks the camp for the plow.",
                        RequireWood = 3,
                        WoodDelta = -3,
                        MoraleDelta = 10,
                        BondDelta = 8,
                        SetFlag = "plow_signaled",
                        OutcomeText = "Pitch-pine flames roar above the trees. Everyone watches the orange column climb into the dusk."
                    },
                    new StoryOptionDef
                    {
                        Id = "ridge_crate",
                        Label = "Send a healthy adult to hike the east ridge for supplies",
                        Hint = "+4 food, +2 wood. Adult loses 10 hp in the ridge wind.",
                        RequireHealthyAdult = true,
                        FoodDelta = 4,
                        WoodDelta = 2,
                        AdultHealthDelta = -10,
                        SetFlag = "took_crate",
                        OutcomeText = "Windburned and shaking, your runner drags an orange county crate back through the gate before dark."
                    },
                    new StoryOptionDef
                    {
                        Id = "conserve_signal",
                        Label = "Save your wood and strength—keep the hearth alive",
                        Hint = "Free. +6 warmth, -3 morale.",
                        WarmthDelta = 6,
                        MoraleDelta = -3,
                        SetFlag = "signal_skipped",
                        OutcomeText = "The diesel rumble fades down the canyon. You bank the stove and count the days left."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_chimney",
                RequiresLiving = new[] { "David" },
                Day = 11,
                Act = 2,
                Title = "The Cracked Flue",
                Speaker = "David Mercer",
                DefaultBody = "At noon, acrid blue smoke curls back into the bunkroom instead of rising through the roof. Outside, the deep freeze has split the mortar seam around the stone flue wide enough to slip a mitten through. Every hour you leave it open bleeds heat into the sky and fills the cabin with coughs—yet climbing the ice-glazed pitch to reset the stone risks a hard fall.",
                SeedAlternates = new List<string>
                {
                    "Just after noon the bunkroom begins to fill with a thin blue haze, and Milo starts coughing into his sleeve. Outside, the cold has opened the mortar around the stone flue into a gap wide enough for a mitten, and every gust pushes smoke back down into the cabin. Climbing the ice-glazed roof to pack the seam is dangerous, but leaving it open means bleeding warmth all night."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "rebuild_flue",
                        Label = "Climb the icy roof and pack the seam with clay and timber",
                        Hint = "-2 wood, -9 hp to a healthy adult. +14 warmth, +5 family bond.",
                        RequireWood = 2,
                        RequireHealthyAdult = true,
                        WoodDelta = -2,
                        AdultHealthDelta = -9,
                        WarmthDelta = 14,
                        BondDelta = 5,
                        SetFlag = "chimney_rebuilt",
                        OutcomeText = "David slides once on the frost shingles and catches the eave, then packs the flue tight. The stove roars clean again."
                    },
                    new StoryOptionDef
                    {
                        Id = "patch_with_bunks",
                        Label = "Tear slats from the spare bunk to baffle the draft inside",
                        Hint = "Free. +6 warmth, -5 morale, -4 family bond. Smoky, but nobody climbs.",
                        WarmthDelta = 6,
                        MoraleDelta = -5,
                        BondDelta = -4,
                        SetFlag = "chimney_patched",
                        OutcomeText = "The makeshift baffle stops the worst of the smoke, though the cabin smells like wet soot all night."
                    },
                    new StoryOptionDef
                    {
                        Id = "endure_draft",
                        Label = "Bank the fire low and endure the cold draft",
                        Hint = "Free. -12 warmth, -4 hp to all from smoke and chill.",
                        WarmthDelta = -12,
                        AllHealthDelta = -4,
                        SetFlag = "chimney_ignored",
                        OutcomeText = "Everyone sleeps with damp kerchiefs over their mouths while frost creeps across the floorboards."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_nora",
                Day = 12,
                Act = 2,
                Title = "The Trapper's Sled",
                Speaker = "Nora Hale",
                DefaultBody = "Before noon a woman drags a lashed ash sled up to the palisade, coughing hard into a wool cuff. \"Nora Hale,\" she says, steadying herself on a snare pole. \"Cabin roof gave way up on Alder Creek. I've got wire snares and dried venison, but this chest cold has me beat.\" Take her in and you gain a skilled forager—along with a sick bunk to nurse.",
                SeedAlternates = new List<string>
                {
                    "A dogged figure hauls a lashed ash sled through the drifts to the palisade gate and leans on it, coughing. \"Name's Nora Hale,\" she says. \"My cabin roof came down on Alder Creek two nights back. I've got snare wire and some dried venison to trade, but this cold in my chest won't quit.\" Taking her in means another mouth and a sickbed; turning her away means leaving her to the ridge."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "nora_join",
                        Label = "Bring Nora inside and nurse her through the fever",
                        Hint = "-2 food (needs 4). Nora joins (Forager, starts sick). +5 family bond, +4 morale.",
                        RequireFood = 4,
                        RequireFreeSlot = true,
                        FoodDelta = -2,
                        MoraleDelta = 4,
                        BondDelta = 5,
                        SetFlag = "nora_joined",
                        OutcomeText = "Clara tucks Nora into the sick tent with hot broth while David stows her snare wire by the door.",
                        Joiner = new JoinerDef
                        {
                            Name = "Nora Hale",
                            Trait = Trait.Forager,
                            Age = 41,
                            StartsSick = true,
                            Backstory = "Backcountry trapper whose cabin collapsed in the freeze; unmatched at finding winter food."
                        }
                    },
                    new StoryOptionDef
                    {
                        Id = "nora_trade",
                        Label = "Trade firewood for her winter snares and send her on",
                        Hint = "-3 wood, +5 food. Practical trade; Nora heads for the creek.",
                        RequireWood = 3,
                        WoodDelta = -3,
                        FoodDelta = 5,
                        SetFlag = "nora_traded",
                        OutcomeText = "Nora lashes dry splits to her sled, leaves her snare bundle on the gatepost, and limps south."
                    },
                    new StoryOptionDef
                    {
                        Id = "nora_refused",
                        Label = "Turn her away—you can't risk fever spreading to Milo",
                        Hint = "Free. -6 morale, -6 family bond.",
                        MoraleDelta = -6,
                        BondDelta = -6,
                        SetFlag = "nora_refused",
                        OutcomeText = "Nora nods without arguing, turns her sled around, and disappears behind the snow-bent pines."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act2_milo_win",
                RequiresLiving = new[] { "Milo" },
                Day = 13,
                Act = 2,
                Title = "Milo's Snare Line",
                Speaker = "Milo Mercer",
                DefaultBody = "Just before dusk, Milo bursts through the cabin door with snow plastered to his knees and a plump snowshoe hare held out in both mittens. He set a bent-alder loop beside the berry thicket yesterday morning after watching the tracks, without telling anyone. His cheeks are bright red, his boots are soaked through, and he is waiting to see whether you are proud of him or angry he slipped past the fence.",
                SeedAlternates = new List<string>
                {
                    "The door bangs open just before dark and Milo stands there grinning, snow to his knees, holding up a fat snowshoe hare by its hind legs. He had bent an alder loop by the berry thicket yesterday and checked it alone, without asking. His mittens are soaked and his lips are a little blue, and he is watching your faces to see whether this is a triumph or trouble."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "praise_milo",
                        Label = "Praise him warmly and let him help dress the stew pot",
                        Hint = "+3 food, +8 family bond, Milo +12 morale, +5 morale to all.",
                        FoodDelta = 3,
                        BondDelta = 8,
                        ChildMoraleDelta = 12,
                        MoraleDelta = 5,
                        SetFlag = "milo_praised",
                        OutcomeText = "Milo stands an inch taller beside the hearth while the best stew of the winter simmers over the coals."
                    },
                    new StoryOptionDef
                    {
                        Id = "praise_with_rules",
                        Label = "Thank him for supper, then make him promise never to go alone",
                        Hint = "+3 food, +4 family bond, Milo +5 morale.",
                        FoodDelta = 3,
                        BondDelta = 4,
                        ChildMoraleDelta = 5,
                        SetFlag = "milo_guided",
                        OutcomeText = "Milo nods solemnly while Clara dries his socks, half proud and half relieved nobody yelled."
                    },
                    new StoryOptionDef
                    {
                        Id = "scold_milo",
                        Label = "Scold him for crossing the palisade without permission",
                        Hint = "+3 food, -6 family bond, Milo -10 morale.",
                        FoodDelta = 3,
                        BondDelta = -6,
                        ChildMoraleDelta = -10,
                        SetFlag = "milo_scolded",
                        OutcomeText = "The stew fills every bowl, yet Milo eats looking down at his spoon and leaves the table early."
                    }
                }
            },

            // ACT 3 — THE BREAKING POINT (Days 14–20)
            new StoryBeatDef
            {
                Id = "act3_milo_courage",
                RequiresLiving = new[] { "Milo" },
                Day = 14,
                Act = 3,
                Title = "The Boy Who Didn't Flinch",
                Speaker = "Milo Mercer",
                DefaultBody = "A heavy roof slide jars the cabin beam after sundown and knocks the stovepipe collar loose. Grey smoke curls into the bunkroom while sparks hiss across the hearthstone. Someone has to hold the brass lantern steady and pass the iron wedges while the hot pipe is hammered back into place—and Milo is standing right beside the bricks, eyes wide.",
                SeedAlternates = new List<string>
                {
                    "Just after sundown a slab of roof snow lets go and thuds against the cabin wall, and the stovepipe collar pops loose with a clang. Smoke rolls along the bunkroom ceiling while sparks spit across the hearthstone. Someone has to hold the lantern steady and hand over the iron wedges while the hot pipe is driven back into place, and Milo is already standing by the bricks."
                },
                Variants = new List<BodyVariant>
                {
                    new BodyVariant
                    {
                        RequiredFlag = "milo_brave_step",
                        Body = "A heavy roof slide jars the cabin beam after sundown and knocks the stovepipe collar loose, showering sparks across the hearthstone. Milo doesn't freeze the way he did the first week. Before anyone calls his name, he has the snow-water bucket by his boot and the brass lantern held steady in both hands, waiting for your word."
                    }
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "milo_hold_lantern",
                        Label = "Trust Milo to hold the lantern and pass the wedges",
                        Hint = "-2 warmth from the draft, +5 family bond, Milo +8 morale.",
                        WarmthDelta = -2,
                        BondDelta = 5,
                        ChildMoraleDelta = 8,
                        SetFlag = "milo_arc_brave",
                        OutcomeText = "Milo stands steady through the smoke and sparks until the flue seats tight. Nobody calls him little after tonight."
                    },
                    new StoryOptionDef
                    {
                        Id = "milo_back_bunk",
                        Label = "Send Milo under the blankets and hammer it alone",
                        Hint = "-4 warmth, adult -6 hp. Keeps Milo out of the smoke.",
                        WarmthDelta = -4,
                        AdultHealthDelta = -6,
                        SetFlag = "milo_arc_scared",
                        OutcomeText = "You wrestle the hot stovepipe back bare-handed while Milo watches from behind the bunk curtain, clutching his collar."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act3_debt",
                RequiresLiving = new[] { "David" },
                Day = 15,
                Act = 3,
                Title = "The Debt of Winter",
                Speaker = "David Mercer",
                DefaultBody = "Two weeks of freezing nights have hollowed out the camp. Everyone's cheeks are gaunt, the woodpile looks too small for five more nights, and every chore takes twice the breath it did on Day 1. David sets the last ledger tally on the table. You can risk a brutal haul to the upper timberline, cook a real meal to lift spirits, or tighten the belts and pray the fire holds.",
                SeedAlternates = new List<string>
                {
                    "Fifteen days in, the cold has worn everyone thin. Wrists look bony, the woodpile seems smaller every morning, and each chore costs twice the breath it did at the start. David chalks the last tally on the tabletop. You can gamble on a hard haul up to the timberline, spend stores on one real supper to lift everyone's spirits, or cut back and hope the fire holds."
                },
                Variants = new List<BodyVariant>
                {
                    new BodyVariant
                    {
                        RequiredFlag = "elias_joined",
                        Body = "Elias taps a red pencil circle on his survey map. \"Two miles up the creek is the forestry supply cache my crew stocked in October,\" he says. \"Tinned beef, dry matches, split birch—enough to carry all of us to the plow if we break trail before the next squall.\" Taking him in on Day 5 may have just saved the camp."
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "elias_helped",
                        Body = "Pinned under a flat stone at the gatepost, David finds a folded survey map and a dry sack of salt pork with Elias's neat handwriting: \"Told the road crew where you are. Forestry cache is two miles up the east creek.\" The broth you shared on Day 5 just came back tenfold."
                    }
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "debt_haul",
                        Label = "Send a runner up the creek for supplies",
                        Hint = "+3 food, +3 wood (+3 more each if Elias helped or joined). Adult -8 hp.",
                        RequireHealthyAdult = true,
                        FoodDelta = 3,
                        WoodDelta = 3,
                        AdultHealthDelta = -8,
                        BonusIfFlag = "elias_joined",
                        BonusIfAltFlag = "elias_helped",
                        BonusFoodDelta = 3,
                        BonusWoodDelta = 3,
                        SetFlag = "cache_hauled",
                        OutcomeText = "Your runner fights back through waist-deep snow with heavy canvas sacks slung across their shoulders.",
                        BonusOutcomeText = "Following Elias's marks straight to the forestry cache, you haul back six days of tinned beef and dry birch."
                    },
                    new StoryOptionDef
                    {
                        Id = "debt_feast",
                        Label = "Cook a full warm supper to pull everyone back together",
                        Hint = "-2 food, +10 morale, +8 family bond, +6 hp to all.",
                        RequireFood = 2,
                        FoodDelta = -2,
                        MoraleDelta = 10,
                        BondDelta = 8,
                        AllHealthDelta = 6,
                        SetFlag = "shared_feast",
                        OutcomeText = "Steam fills the cabin for the first time in a week. Even Milo laughs before the bowls are empty."
                    },
                    new StoryOptionDef
                    {
                        Id = "debt_ration",
                        Label = "Cut rations thin and stay inside to conserve heat",
                        Hint = "Free. +8 warmth, -6 morale, -4 family bond.",
                        WarmthDelta = 8,
                        MoraleDelta = -6,
                        BondDelta = -4,
                        SetFlag = "hard_ration",
                        OutcomeText = "Nobody complains aloud, though everyone stares at the stove bricks until sleep takes them."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act3_nora_past",
                Day = 16,
                Act = 3,
                Title = "What Nora Left Behind",
                Speaker = "Nora Hale",
                RequiresSurvivorName = "Nora",
                DefaultBody = "Nora sits by the door waxing a bowstring with steady fingers. \"I didn't tell you the whole reason I was on Alder Creek,\" she says without looking up. \"My brother's cabin is a mile north of the ridge. He left a sealed crate of pemmican and lamp oil in the loft before he went south for surgery. If we make it out, I'll pay him back—if we don't, neither of us will care.\"",
                SeedAlternates = new List<string>
                {
                    "Nora sits near the door rubbing wax into a bowstring, her hands steady now that the fever has passed. \"There's something I didn't tell you about Alder Creek,\" she says, eyes on her work. \"My brother's place is a mile north over the ridge. Before he went south for surgery he left a sealed crate of pemmican and lamp oil up in the loft. If we get out, I'll settle with him. If we don't, it won't matter.\""
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "nora_fetch_together",
                        Label = "Go with Nora to bring back her brother's crate",
                        Hint = "+5 food, +6 warmth, -6 hp to a healthy adult, +5 morale.",
                        RequireHealthyAdult = true,
                        FoodDelta = 5,
                        WarmthDelta = 6,
                        AdultHealthDelta = -6,
                        MoraleDelta = 5,
                        BondDelta = 4,
                        SetFlag = "nora_trusted",
                        OutcomeText = "Nora leads you straight through the alder break and returns with pemmican and lamp oil that smell like survival."
                    },
                    new StoryOptionDef
                    {
                        Id = "nora_leave_note",
                        Label = "Take only half and leave your name and address on the table",
                        Hint = "+3 food, +6 family bond, +4 morale.",
                        FoodDelta = 3,
                        BondDelta = 6,
                        MoraleDelta = 4,
                        SetFlag = "nora_honored",
                        OutcomeText = "Nora folds the note under a tin cup with quiet gratitude; some debts are worth paying clean."
                    },
                    new StoryOptionDef
                    {
                        Id = "nora_decline",
                        Label = "Leave her brother's stores untouched—we'll finish on our own",
                        Hint = "Free. +3 family bond, -2 morale.",
                        BondDelta = 3,
                        MoraleDelta = -2,
                        SetFlag = "nora_declined",
                        OutcomeText = "Nora nods slowly and coils the snare wire. \"Stubborn people,\" she says, almost smiling."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act3_thin_nerves",
                RequiresLiving = new[] { "David", "Clara", "Milo" },
                Day = 16,
                Act = 3,
                Title = "The Cold Table",
                Speaker = "Clara Mercer",
                DefaultBody = "Four nights from the plow, the cabin feels half its size. A tin cup spills on the hearthstone and David snaps at Milo before catching himself, knuckles white on the table edge. Clara stands very still with the dishcloth in her hand. Nobody has slept a full night since the first storm, and the mountain isn't the only thing testing whether this family comes down the pass intact.",
                SeedAlternates = new List<string>
                {
                    "With four nights left, every sound in the cabin seems too loud. Milo drops a tin cup and it rings on the hearthstone, and David snaps at him before he can stop himself. Clara goes still with the dishcloth in her hands. Nobody has slept through a night since the first storm, and the cold outside is no longer the only thing that could break this family."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "apologize_openly",
                        Label = "Sit down, apologize to Milo, and burn an extra log for tea",
                        Hint = "-1 wood, +9 family bond, +7 morale.",
                        RequireWood = 1,
                        WoodDelta = -1,
                        BondDelta = 9,
                        MoraleDelta = 7,
                        SetFlag = "table_mended",
                        OutcomeText = "David kneels beside Milo's chair and says he's sorry. The kettle whistles, and the frost between them breaks."
                    },
                    new StoryOptionDef
                    {
                        Id = "step_outside_chop",
                        Label = "Step outside and work the anger off on the chopping block",
                        Hint = "+2 wood, -4 family bond, -2 morale.",
                        WoodDelta = 2,
                        BondDelta = -4,
                        MoraleDelta = -2,
                        SetFlag = "worked_off_anger",
                        OutcomeText = "David comes back in with fresh splits and raw knuckles, though nobody meets his eyes."
                    },
                    new StoryOptionDef
                    {
                        Id = "turn_in_early",
                        Label = "Bank the coals and turn in without another word",
                        Hint = "Free. +4 warmth, -5 family bond, -4 morale.",
                        WarmthDelta = 4,
                        BondDelta = -5,
                        MoraleDelta = -4,
                        SetFlag = "silent_night",
                        OutcomeText = "The lantern goes out early, leaving only the wind and three people staring at the dark ceiling."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act3_safe_choice",
                RequiresLiving = new[] { "David", "Clara", "Milo" },
                Day = 17,
                Act = 3,
                Title = "The Padlocked Larder",
                Speaker = "Clara Mercer",
                DefaultBody = "With three nights left, the smokehouse shelves are down to measured cups. David holds up the rusted brass padlock from the tool chest. \"If I lock the larder and measure every spoon myself, the math guarantees we don't starve before Day 20,\" he says. It is the safest plan on paper—yet locking food away from your own wife and child changes the air inside the cabin.",
                SeedAlternates = new List<string>
                {
                    "Three nights from the plow, the smokehouse holds little more than a few measured cups of beans and meal. David turns the rusted brass padlock from the tool chest over in his hands. \"If the larder is locked and I measure every spoon, the numbers say nobody starves before the road opens,\" he says. On paper it is the safest plan there is, but locking food away from your own wife and child would change something in this cabin."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "padlock_larder",
                        Label = "Padlock the larder and enforce strict half-portions",
                        Hint = "+4 food saved—safest math, but -10 family bond and -8 morale.",
                        FoodDelta = 4,
                        BondDelta = -10,
                        MoraleDelta = -8,
                        SetFlag = "larder_padlocked",
                        OutcomeText = "The brass hasp clicks shut. Your shelves will last to the plow, though Milo stops asking for anything at all."
                    },
                    new StoryOptionDef
                    {
                        Id = "open_table",
                        Label = "Leave the latch open and trust everyone to share fairly",
                        Hint = "-1 food, +7 family bond, +6 morale.",
                        RequireFood = 1,
                        FoodDelta = -1,
                        BondDelta = 7,
                        MoraleDelta = 6,
                        SetFlag = "larder_open",
                        OutcomeText = "David drops the padlock back into the toolbox. Nobody takes more than their share—and nobody feels like a prisoner."
                    },
                    new StoryOptionDef
                    {
                        Id = "milo_keeps_key",
                        Label = "Let Clara and Milo divide the last three days together",
                        Hint = "Free. +5 family bond, Milo +6 morale.",
                        BondDelta = 5,
                        ChildMoraleDelta = 6,
                        SetFlag = "larder_shared_count",
                        OutcomeText = "Milo lines the tins up in three neat rows on the counter, careful as a grocer."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act3_whiteout",
                Day = 18,
                Act = 3,
                Title = "The Last Two Nights",
                Speaker = "Milo Mercer",
                DefaultBody = "A final January whiteout slams into Ironwood Pass just as distant yellow strobes flicker somewhere down the lower switchback. The county plow is two miles out and fighting ten-foot drifts. Your cabin walls shudder, the stove is eating dry pine faster than you can split it, and Milo grips the windowsill whispering, \"They're almost here.\" Everything comes down to how you cross the last forty-eight hours.",
                SeedAlternates = new List<string>
                {
                    "A bitter January whiteout swallows Ironwood Pass just as faint amber strobes pulse through the fog two miles down the switchbacks. The county plow is grinding through shoulder-high drifts, forty-eight hours from your gate. Every timber in the cabin groans under the wind, and the last two nights will test whatever is left in the woodpile and in each other."
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "final_burn",
                        Label = "Break up the spare bunks and keep the stove roaring",
                        Hint = "+5 wood, +15 warmth, +4 morale.",
                        WoodDelta = 5,
                        WarmthDelta = 15,
                        MoraleDelta = 4,
                        SetFlag = "burned_camp",
                        OutcomeText = "Dry bunk-frame spruce blazes white-hot in the stove while the storm hammers the shuttered windows."
                    },
                    new StoryOptionDef
                    {
                        Id = "final_runner",
                        Label = "Send a runner to hang a lantern at Milepost 12",
                        Hint = "Healthy adult -12 hp. +12 morale, +10 family bond.",
                        RequireHealthyAdult = true,
                        AdultHealthDelta = -12,
                        MoraleDelta = 12,
                        BondDelta = 10,
                        SetFlag = "guided_plow",
                        OutcomeText = "Half-frozen, your runner lashes the storm lantern to the milepost. Far below, a diesel horn answers twice."
                    },
                    new StoryOptionDef
                    {
                        Id = "final_huddle",
                        Label = "Pull every mattress beside the hearth and hold on together",
                        Hint = "Free. +10 warmth, +6 family bond, +4 hp to all.",
                        WarmthDelta = 10,
                        BondDelta = 6,
                        AllHealthDelta = 4,
                        SetFlag = "huddled_together",
                        OutcomeText = "You drag the wool blankets around the stone hearth and wait out the dark shoulder to shoulder."
                    }
                }
            },

            new StoryBeatDef
            {
                Id = "act3_couple_reckoning",
                RequiresLiving = new[] { "David", "Clara" },
                Day = 19,
                Act = 3,
                Title = "Before the Plow",
                Speaker = "Clara Mercer",
                DefaultBody = "Once Milo is breathing evenly in his bunk, David and Clara sit across the rough plank table with the lantern turned low. Nineteen days of rationing, cold arguments, and counting sticks have worn every nerve thin. Tomorrow the pass is supposed to open—and tonight is the last quiet hour to decide what kind of silence you carry down the mountain.",
                SeedAlternates = new List<string>
                {
                    "After Milo's breathing slows in the bunk, David and Clara sit across from each other at the plank table with the lantern wick turned low. Nineteen days of counting sticks, short rations, and hard words hang between them. Tomorrow the plow is supposed to come, and tonight is the last quiet hour to decide what they will carry down the mountain together."
                },
                Variants = new List<BodyVariant>
                {
                    new BodyVariant
                    {
                        RequiredFlag = "family_pushed",
                        Body = "Clara sets two tin cups down between you, neither of them steaming. Nineteen days of hard calls and clipped answers have built a thin wall across the table since that first argument in Act 1. Tomorrow the road opens, and both of you know surviving the snow is not the same as coming home whole."
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "clara_birthday_kept",
                        Body = "Clara warms her palms around a tin cup and meets David's eyes over the low wick. Even after nineteen days of ice and short breath, the quiet between them feels worn smooth instead of sharp. Tomorrow the plow breaks through, and there is one last night to speak plainly."
                    }
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "couple_burn_tea",
                        Label = "Burn one log for hot pine tea and talk until midnight",
                        Hint = "-1 wood, +2 warmth, +10 family bond, +4 morale. Resolves the strain between David and Clara.",
                        RequireWood = 1,
                        WoodDelta = -1,
                        WarmthDelta = 2,
                        BondDelta = 10,
                        MoraleDelta = 4,
                        SetFlag = "couple_arc_resolved",
                        OutcomeText = "They stay up past midnight over steaming cups, admitting how scared they both were and swearing never to take a warm kitchen for granted again."
                    },
                    new StoryOptionDef
                    {
                        Id = "couple_make_peace",
                        Label = "Put down the ledger and speak honestly in the dark",
                        Hint = "Free. +8 family bond, +3 morale. Resolves the strain between David and Clara.",
                        BondDelta = 8,
                        MoraleDelta = 3,
                        SetFlag = "couple_arc_resolved",
                        OutcomeText = "David reaches across the pine planks and admits he was terrified of failing them. Clara laughs once, softly, and rests her forehead against his wrist."
                    },
                    new StoryOptionDef
                    {
                        Id = "couple_keep_distance",
                        Label = "Split the final stove watch in silence and save your breath",
                        Hint = "Free. -5 family bond. Leaves the distance unresolved.",
                        BondDelta = -5,
                        SetFlag = "couple_arc_strained",
                        OutcomeText = "They divide the last stove watch into two neat halves and keep their eyes on the floorboards. Tomorrow the plow comes, and neither knows what to say first."
                    }
                }
            }
        };

        public static readonly IReadOnlyList<EndingDef> Endings = new List<EndingDef>
        {
            new EndingDef
            {
                Id = EndingId.HomeTogether,
                Title = "Home Together",
                Subtitle = "All three Mercers walked out of Ironwood Pass.",
                Epilogue = "At first light on Day 21, yellow strobes cut through the pines. The county plow grinds to a halt outside the palisade, and the driver steps down shaking his head in disbelief. David shoulders the empty pack, Clara checks Milo's mittens one last time, and all three climb into the warm cab together. Ironwood Pass tried to break you—and left you closer instead."
            },
            new EndingDef
            {
                Id = EndingId.TheOpenDoor,
                Title = "The Open Door",
                Subtitle = "You survived the winter—and brought others through it.",
                Epilogue = "When the county plow clears the switchback on Day 21, more than one family steps through the gate. Strangers who arrived half-frozen walk out beside David, Clara, and Milo, trading quiet laughs as they hoist packs into the truck bed. Down in the valley, people will talk about the blizzard for years; you will remember the table you made bigger when the shelves were thin."
            },
            new EndingDef
            {
                Id = EndingId.HardBargain,
                Title = "A Hard Bargain",
                Subtitle = "The family lived, though the winter left a chill between you.",
                Epilogue = "The county plow breaks through on Day 21 and finds all three Mercers alive beside a low fire. Nobody is missing, and nobody speaks much on the long ride down the switchbacks. Milo stares out the frosted window counting mileposts while Clara folds her hands in her lap. You paid every cold price the mountain asked to keep your own breathing—and you will carry that ledger home."
            },
            new EndingDef
            {
                Id = EndingId.EmptyChair,
                Title = "An Empty Chair",
                Subtitle = "The camp held until spring, but not everyone walked out.",
                Epilogue = "The yellow plow lights finally reach the palisade on Day 21. Before climbing into the heated cab, the survivors stand a long moment beside the timber cross at the edge of the clearing, listening to the pines shift in the wind. You kept the hearth alive long enough for help to arrive, yet the road down Ironwood Pass feels twice as long with an empty seat."
            },
            new EndingDef
            {
                Id = EndingId.CampLost,
                Title = "Lost to the Pass",
                Subtitle = "The hearth went cold before the plow could break through.",
                Epilogue = "When the county crew finally clears Ironwood Pass in late winter, they find the gate drifted shut and the stone hearth full of white ash. Inside the main cabin, a camp notebook lies open beside a dead lantern—careful pages in three different handwritings that stop too soon. The pines close back over the clearing."
            }
        };

        public static RandomEventNarrative DescribeRandomEvent(GameState state, EventKind kind)
        {
            Survivor lead = PickLivingSurvivor(state, 1, null);
            Survivor helper = PickLivingSurvivor(state, 3, lead);
            Survivor nurse = PickLivingSurvivor(state, 2, null);
            Survivor sick = FirstSickSurvivor(state);

            if (kind == EventKind.Storm)
            {
                string leadFirst = FirstNameOf(lead, "Camp");
                string speaker = lead != null ? lead.Name : "Ironwood Camp";
                string action = helper != null
                    ? leadFirst + " braces the cabin door while " + FirstNameOf(helper, "the camp") + " pulls the shutters tight. "
                    : leadFirst + " braces the cabin door and pulls the shutters tight. ";
                return new RandomEventNarrative
                {
                    Title = "Whiteout on Ironwood Pass",
                    Speaker = speaker,
                    Body = "A hard north gale slams into the clearing before dusk, driving snow sideways through the palisade slats. " +
                           action +
                           "Sheltering inside burns extra firewood, yet sending anyone into that wind risks frostbite and broken footing."
                };
            }
            if (kind == EventKind.Sickness)
            {
                // Avoid having the sick survivor check their own forehead when another survivor is alive.
                if (nurse != null && sick != null && nurse.Id == sick.Id)
                {
                    Survivor alt = PickLivingSurvivor(state, 1, sick);
                    if (alt != null) nurse = alt;
                }
                string speaker = nurse != null ? nurse.Name : "Ironwood Camp";
                string who = sick != null ? sick.Name : "Someone in camp";
                string checkLine = (nurse != null && (sick == null || nurse.Id != sick.Id))
                    ? FirstNameOf(nurse, "Someone") + " presses a hand to " + who + "'s forehead and frowns—hot skin, shallow breath, and a wet chest cough. "
                    : who + " wakes with hot skin, shallow breath, and a wet chest cough. ";
                return new RandomEventNarrative
                {
                    Title = "Fever in the Bunkroom",
                    Speaker = speaker,
                    Body = checkLine +
                           "Bed rest and extra broth give the best odds of breaking the fever, though losing a pair of hands right now hurts the whole camp."
                };
            }
            {
                string leadFirst = FirstNameOf(lead, "Camp");
                string speaker = lead != null ? lead.Name : "Ironwood Camp";
                string gateLine = helper != null
                    ? FirstNameOf(helper, "Someone") + " peeks between the fence posts while " + leadFirst + " rests a hand on the gate bar. "
                    : leadFirst + " rests a hand on the gate bar and studies them through the fence slats. ";
                return new RandomEventNarrative
                {
                    Title = "Voices Beyond the Palisade",
                    Speaker = speaker,
                    Body = "Two snow-crusted travelers hail the gate at twilight, leaning on pine staffs with blue lips and empty packs. " +
                           gateLine +
                           "Sharing food or opening a bunk thins your larder, yet turning them back into the dark won't sit easy."
                };
            }
        }

        static Survivor PickLivingSurvivor(GameState state, int preferredId, Survivor exclude)
        {
            if (state == null || state.Survivors == null) return null;
            Survivor pref = state.Find(preferredId);
            if (pref != null && pref.Alive && (exclude == null || pref.Id != exclude.Id))
            {
                return pref;
            }
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && (exclude == null || s.Id != exclude.Id))
                {
                    return s;
                }
            }
            return null;
        }

        static Survivor FirstSickSurvivor(GameState state)
        {
            if (state == null || state.Survivors == null) return null;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (state.Survivors[i].Alive && state.Survivors[i].Sick) return state.Survivors[i];
            }
            return null;
        }

        static string FirstNameOf(Survivor s, string fallback)
        {
            if (s == null || string.IsNullOrWhiteSpace(s.Name)) return fallback;
            int sp = s.Name.IndexOf(' ');
            return sp > 0 ? s.Name.Substring(0, sp) : s.Name;
        }


        public static int ActForDay(int day)
        {
            if (day >= AutumnStoryCatalog.Chapter8.StartDay) return 8;
            if (day >= SeasonCalendar.AutumnStartDay) return 7;
            if (day >= SummerStoryCatalog.Chapter6.StartDay) return 6;
            if (day >= SeasonCalendar.SummerStartDay) return 5;
            if (day > Rules.WinterDays) return 4;
            if (day >= 14) return 3;
            if (day >= 7) return 2;
            return 1;
        }

        public static ChapterDef ChapterForAct(int act)
        {
            if (act == AutumnStoryCatalog.Chapter8.Act) return AutumnStoryCatalog.Chapter8;
            if (act == AutumnStoryCatalog.Chapter7.Act) return AutumnStoryCatalog.Chapter7;
            if (act == SummerStoryCatalog.Chapter6.Act) return SummerStoryCatalog.Chapter6;
            if (act == SummerStoryCatalog.Chapter5.Act) return SummerStoryCatalog.Chapter5;
            if (act == SpringStoryCatalog.Chapter4.Act) return SpringStoryCatalog.Chapter4;
            for (int i = 0; i < Chapters.Count; i++)
            {
                if (Chapters[i].Act == act) return Chapters[i];
            }
            return Chapters[0];
        }

        public static ChapterDef ChapterStartingOnDay(int day)
        {
            if (day == AutumnStoryCatalog.Chapter8.StartDay) return AutumnStoryCatalog.Chapter8;
            if (day == AutumnStoryCatalog.Chapter7.StartDay) return AutumnStoryCatalog.Chapter7;
            if (day == SummerStoryCatalog.Chapter6.StartDay) return SummerStoryCatalog.Chapter6;
            if (day == SummerStoryCatalog.Chapter5.StartDay) return SummerStoryCatalog.Chapter5;
            if (day == SpringStoryCatalog.Chapter4.StartDay) return SpringStoryCatalog.Chapter4;
            for (int i = 0; i < Chapters.Count; i++)
            {
                if (Chapters[i].StartDay == day) return Chapters[i];
            }
            return null;
        }

        public static StoryBeatDef BeatForDay(int day)
        {
            return BeatForDay(null, day);
        }

        public static StoryBeatDef BeatForDay(GameState state)
        {
            if (state == null) return null;
            return BeatForDay(state, state.Day);
        }

        public static StoryBeatDef BeatForDay(GameState state, int day)
        {
            if (day >= SeasonCalendar.AutumnStartDay)
            {
                return AutumnStoryCatalog.BeatForDay(state, day);
            }
            if (day >= SeasonCalendar.SummerStartDay)
            {
                return SummerStoryCatalog.BeatForDay(state, day);
            }
            if (day > Rules.WinterDays)
            {
                return SpringStoryCatalog.BeatForDay(state, day);
            }
            // Prefer conditional beats whose requirement matches, then fall back to unconditional beat for that day
            // provided its required living characters are alive.
            StoryBeatDef fallback = null;
            for (int i = 0; i < Beats.Count; i++)
            {
                StoryBeatDef beat = Beats[i];
                if (beat.Day != day) continue;
                if (!string.IsNullOrEmpty(beat.RequiresSurvivorName))
                {
                    if (state != null && beat.Matches(state))
                    {
                        return beat;
                    }
                }
                else if (fallback == null && (state == null || beat.Matches(state)))
                {
                    fallback = beat;
                }
            }
            return fallback;
        }

        public static StoryBeatDef FindBeat(string id)
        {
            for (int i = 0; i < Beats.Count; i++)
            {
                if (Beats[i].Id == id) return Beats[i];
            }
            StoryBeatDef springBeat = SpringStoryCatalog.FindBeat(id);
            if (springBeat != null) return springBeat;
            StoryBeatDef summerBeat = SummerStoryCatalog.FindBeat(id);
            if (summerBeat != null) return summerBeat;
            return AutumnStoryCatalog.FindBeat(id);
        }

        public static bool HasBeatOnDay(int day)
        {
            return BeatForDay(null, day) != null;
        }

        public static EndingDef FindEnding(EndingId id)
        {
            for (int i = 0; i < Endings.Count; i++)
            {
                if (Endings[i].Id == id) return Endings[i];
            }
            return Endings[0];
        }

        public static string DescribeEndingSubtitle(GameState state, EndingId id)
        {
            EndingDef def = FindEnding(id);
            if (state == null || id != EndingId.CampLost || state.Day <= Rules.WinterDays)
            {
                return def.Subtitle;
            }
            Season season = SeasonCalendar.SeasonForDay(state.Day);
            switch (season)
            {
                case Season.Spring:
                    return "The thaw came, but the camp could not hold through spring.";
                case Season.Summer:
                    return "Heat, smoke, and thin stores emptied the camp before autumn.";
                case Season.Autumn:
                    return "The hearth went cold on the edge of the second winter.";
                default:
                    return def.Subtitle;
            }
        }

        public static string DescribeEndingEpilogue(GameState state, EndingId id)
        {
            EndingDef def = FindEnding(id);
            if (state == null || id != EndingId.CampLost || state.Day <= Rules.WinterDays)
            {
                return def.Epilogue;
            }
            Season season = SeasonCalendar.SeasonForDay(state.Day);
            switch (season)
            {
                case Season.Spring:
                    return "When Harlan's pickup finally climbs the mud ruts in late spring, the palisade gate stands ajar and the stove is cold ash. Inside the main cabin, a damp camp notebook lies open beside a dead lantern—careful pages that stop too soon. Wild clover grows right up to the porch step.";
                case Season.Summer:
                    return "When a Forest Service truck pulls off the pass road in late summer, the clearing is silent beneath the pines. The bunkhouse shutters swing in the dry wind and a camp notebook lies open on the table beside an empty water tin. The ridge closes back over the timber yard.";
                case Season.Autumn:
                    return "When the first November snow settles over Ironwood Pass, no smoke rises from the timber camp chimney. Inside the shuttered bunkhouse, a worn notebook lies open beside a cold stove—nearly a full year of careful pages that ran out just short of the second winter.";
                default:
                    return def.Epilogue;
            }
        }

        public static EndingId EvaluateEnding(GameState state)
        {
            if (state.LivingCount() <= 0 || state.Phase == DayPhase.Lost)
            {
                return EndingId.CampLost;
            }

            bool anyoneDied = false;
            int livingJoiners = 0;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!s.Alive)
                {
                    anyoneDied = true;
                }
                else if (!s.IsFamily)
                {
                    livingJoiners++;
                }
            }

            if (anyoneDied || state.LivingFamilyCount() < 3)
            {
                return EndingId.EmptyChair;
            }

            if (livingJoiners > 0 && state.FamilyBond >= 55)
            {
                return EndingId.TheOpenDoor;
            }

            bool harshChoice = state.HasFlag("elias_refused") ||
                               state.HasFlag("nora_refused") ||
                               state.HasFlag("milo_sent_crawlspace") ||
                               state.HasFlag("larder_padlocked") ||
                               state.HasFlag("family_pushed");
            if (state.FamilyBond < 65 || (harshChoice && !state.HasFlag("shared_feast") && state.FamilyBond < 78))
            {
                return EndingId.HardBargain;
            }

            return EndingId.HomeTogether;
        }

        public static List<string> ChoicesThatMattered(GameState state)
        {
            var lines = new List<string>();
            if (state.HasFlag("autumn_waystation_pact")) lines.Add(AutumnStoryCatalog.HasWorkingRadio(state) ? "Stayed on Ironwood Pass as an official winter waystation with the forestry radio." : "Stayed on Ironwood Pass as an official winter waystation.");
            else if (state.HasFlag("autumn_stayed_ironwood")) lines.Add("Chose to stay and face the second winter at Ironwood Homestead.");
            else if (state.HasFlag("autumn_wintered_valley")) lines.Add("Shuttered the cabins for winter and rode down-valley with plans to return in spring.");
            if (state.HasFlag("autumn_elk_harvest")) lines.Add(state.HasBuilding(BuildingId.Smokehouse) ? "Stalked the high bench in autumn and filled the smokehouse for winter." : "Stalked the high bench in autumn and laid up venison for winter.");
            if (state.HasFlag("exp_ranger_map")) lines.Add("Recovered the Ironwood Pass topo map from the Ranger Station.");
            if (state.HasFlag("exp_lodge_signs")) lines.Add("Found signs at the Collapsed Ski Lodge that six others reached the lower road.");
            if (state.HasFlag("exp_mine_coal")) lines.Add("Hauled dry anthracite coal out of the Old Mine to keep the stove roaring.");
            if (state.MeagerRationDays >= 2) lines.Add("Stretched the pantry through " + state.MeagerRationDays + " nights of meager rations.");
            if (state.HasFlag("radio_repaired")) lines.Add("Repaired the forestry radio and caught the county plow band.");
            else if (state.HasFlag("exp_ranger_radio")) lines.Add("Used a spare Ranger Station tube to wake the forestry radio.");
            else if (state.HasFlag("radio_milo")) lines.Add("Let Milo tinker with the radio—he pulled in the road crew's signal.");
            else if (state.HasFlag("radio_stripped")) lines.Add("Stripped the forestry radio for kindling and rode out the silence.");

            if (state.HasFlag("elias_joined")) lines.Add("Opened the gate to Elias Vance, who led you to the forestry cache.");
            else if (state.HasFlag("elias_helped")) lines.Add("Fed Elias Vance at the gate; he sent word down-valley and left a cache.");
            else if (state.HasFlag("elias_refused")) lines.Add("Barred the gate against Elias Vance in the dark.");

            if (state.HasFlag("clara_birthday_kept")) lines.Add("Lit a birthday candle over a tin of peaches for Clara in the freeze.");
            else if (state.HasFlag("clara_birthday_skipped")) lines.Add("Locked away the peaches and let Clara's birthday pass in silence.");

            if (state.HasFlag("milo_sent_crawlspace")) lines.Add("Sent eleven-year-old Milo into the narrow crawlspace for canned food.");
            else if (state.HasFlag("pried_pantry")) lines.Add("Spent firewood to pry the pantry from above and keep Milo safe.");

            if (state.HasFlag("chimney_rebuilt")) lines.Add("Climbed the icy roof to pack the cracked chimney flue tight.");
            else if (state.HasFlag("plow_signaled")) lines.Add("Lit a pitch-pine signal fire on the lookout for the county crew.");

            if (state.HasFlag("nora_joined")) lines.Add("Took Nora Hale in and nursed her through the fever.");
            else if (state.HasFlag("nora_traded")) lines.Add("Traded firewood for Nora's winter snares.");
            else if (state.HasFlag("nora_refused")) lines.Add("Sent Nora Hale back down the creek to keep fever out of camp.");

            if (state.HasFlag("larder_padlocked")) lines.Add("Padlocked the larder to guarantee the food math—at a chill between you.");
            else if (state.HasFlag("milo_praised")) lines.Add("Celebrated Milo's snowshoe hare catch beside the hearth.");

            if (state.HasFlag("milo_arc_brave")) lines.Add("Trusted Milo beside the stove when the flue slipped—he left the pass unafraid.");
            else if (state.HasFlag("milo_arc_scared")) lines.Add("Kept Milo tucked behind the bunk curtain through the worst of the dark.");

            if (state.HasFlag("couple_arc_resolved")) lines.Add("David and Clara made peace across the table on the eve of rescue.");
            else if (state.HasFlag("couple_arc_strained")) lines.Add("David and Clara split the final watch in silence, leaving their winter strain unspoken.");

            if (state.HasFlag("roof_patched")) lines.Add("Patched the bunkhouse ridge with fresh cedar shakes during the spring thaw.");
            if (state.HasFlag("creek_weir")) lines.Add("Built a stone weir across thawed Frozen Creek to haul in the spring trout run.");
            if (state.HasFlag("harlan_friend")) lines.Add("Struck up a valley supply link with Harlan on the mud road.");
            if (state.HasFlag("guided_plow")) lines.Add("Marked Milepost 12 with a lantern to guide the plow in the whiteout.");
            else if (state.HasFlag("burned_camp")) lines.Add("Broke up the spare bunks to keep the hearth roaring through the whiteout.");
            else if (state.HasFlag("huddled_together")) lines.Add("Huddled together beside the coals for the last two nights.");

            if (lines.Count == 0)
            {
                lines.Add("Held the hearth against Ironwood Pass for " + state.Day + " days.");
            }
            return lines;
        }

        public static List<string> CharacterArcEpilogues(GameState state)
        {
            var arcs = new List<string>();
            if (state == null || state.Phase == DayPhase.Lost || state.LivingCount() <= 0)
            {
                return arcs;
            }

            bool davidAlive = IsNamedSurvivorAlive(state, "David");
            bool claraAlive = IsNamedSurvivorAlive(state, "Clara");
            bool miloAlive = IsNamedSurvivorAlive(state, "Milo");

            bool fullYear = state.Day >= SeasonCalendar.AutumnEndDay;
            bool stayedOnPass = fullYear && !state.HasFlag("autumn_wintered_valley");

            if (miloAlive)
            {
                if (state.HasFlag("milo_arc_brave") ||
                    (state.HasFlag("milo_brave_step") && state.HasFlag("milo_praised") && !state.HasFlag("milo_arc_scared")))
                {
                    arcs.Add(stayedOnPass
                        ? "After a full year on Ironwood Pass, Milo stands taller than the boy who climbed out of the snow—steady with a lantern, unafraid of the dark, and proud of the homestead he helped build."
                        : "Milo left Ironwood Pass taller than he arrived—steady with a lantern, unafraid of the dark, and proud of the camp he helped hold.");
                }
                else if (state.HasFlag("milo_arc_scared") || state.HasFlag("milo_sheltered") || state.HasFlag("milo_sent_crawlspace"))
                {
                    arcs.Add(stayedOnPass
                        ? "Milo enters the second winter quiet and watchful, still flinching when a shutter slams and keeping a pocket flashlight beside his bunk every night."
                        : "Milo came down the mountain quiet and watchful, still flinching when a shutter slams and keeping a pocket flashlight beside his bed.");
                }
                else
                {
                    arcs.Add("Milo grew up faster than an eleven-year-old should on that ridge, carrying both quiet pride and the long shadows of the mountain.");
                }
            }

            if (davidAlive && claraAlive)
            {
                if (state.HasFlag("couple_arc_resolved") || (state.FamilyBond >= 75 && !state.HasFlag("couple_arc_strained")))
                {
                    arcs.Add(stayedOnPass
                        ? "David and Clara face the second winter closer than they entered the first—their hard arguments worn down to honesty, reaching for each other's hand across the hearth."
                        : "David and Clara left the pass closer than they entered it—their hard arguments worn down to honesty, reaching for each other's hand before the truck cleared the summit.");
                }
                else if (state.HasFlag("couple_arc_strained") || state.FamilyBond < 55)
                {
                    arcs.Add(fullYear
                        ? "Between David and Clara, the long year left a quiet frost neither rushed to name; they kept the family breathing, even if the thaw between them still takes time."
                        : "Between David and Clara, the winter left a quiet frost neither rushed to name; they kept the family breathing, even if the thaw between them would take all spring.");
                }
                else
                {
                    arcs.Add("David and Clara carried the camp side by side, tired to the bone, learning how much weight two people can share when there is nowhere else to set it down.");
                }
            }

            return arcs;
        }

        public static bool IsNamedSurvivorAlive(GameState state, string firstName)
        {
            if (state == null || state.Survivors == null) return false;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && s.Name != null && s.Name.StartsWith(firstName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        static readonly string[] QuietDayVignettes =
        {
            "Ravens line the palisade posts at dawn, watching the chimney smoke rise straight into the frost.",
            "A shelf of snow slides off the lookout roof with a soft thump, showering the clearing in bright powder.",
            "Pitch-pine resin pops in the hearth and fills the bunkhouse with the sharp smell of summer woods.",
            "Icicles along the cabin eaves catch the low winter sun like a row of glass knives.",
            "Out beyond the fence, the spruce boughs groan under fresh rime before settling back into silence.",
            "Someone left a 1989 county forestry calendar nailed behind the larder door, still turned to November.",
            "A red squirrel scolds from the woodpile tarp until the porch door creaks open.",
            "Blue shadow stretches across the snow trails before noon, making the hearth glow brighter by contrast."
        };

        /// <summary>Short atmospheric camp vignette so Day 1, Day 20, and quiet mornings always have a human moment.</summary>
        public static string DailyVignette(GameState state)
        {
            if (state == null) return "";
            if (state.Day == 1)
            {
                bool miloAlive = false;
                for (int i = 0; i < state.Survivors.Count; i++)
                    if (state.Survivors[i].Alive && state.Survivors[i].IsChild) miloAlive = true;
                return miloAlive
                    ? "Milo spots old chalk tallies on the bunk beam."
                    : "Old chalk tallies mark the bunkhouse beam.";
            }
            if (state.Day == Rules.WinterDays)
            {
                return "At first light, everyone pauses by the woodpile to listen down-valley for the rumble of the county plow.";
            }
            if (state.Day >= SeasonCalendar.AutumnStartDay)
            {
                return AutumnStoryCatalog.QuietVignette(state);
            }
            if (state.Day >= SeasonCalendar.SummerStartDay)
            {
                return SummerStoryCatalog.QuietVignette(state);
            }
            if (state.Day > Rules.WinterDays)
            {
                return SpringStoryCatalog.QuietVignette(state);
            }
            // Quiet day fallback when no authored story beat is scheduled today
            if (BeatForDay(state) == null)
            {
                int idx = Math.Abs(state.Seed * 13 + state.Day * 7) % QuietDayVignettes.Length;
                return QuietDayVignettes[idx];
            }
            return "";
        }
    }
}
