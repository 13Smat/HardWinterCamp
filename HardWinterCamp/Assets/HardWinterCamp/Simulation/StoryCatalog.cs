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
        // Optional flag-conditional bonus (used for Act 3 Elias cache payoff)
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
        public string DefaultBody;
        public List<BodyVariant> Variants = new List<BodyVariant>();
        public List<StoryOptionDef> Options = new List<StoryOptionDef>();

        public string ResolveBody(GameState state)
        {
            if (state != null)
            {
                for (int i = 0; i < Variants.Count; i++)
                {
                    if (state.HasFlag(Variants[i].RequiredFlag))
                    {
                        return Variants[i].Body;
                    }
                }
            }
            return DefaultBody;
        }
    }

    public sealed class EndingDef
    {
        public EndingId Id;
        public string Title;
        public string Subtitle;
        public string Epilogue;
    }

    /// <summary>
    /// Data-driven catalog of acts, scheduled story beats, flag payoffs, and endings.
    /// Pure C# data with zero UnityEngine dependencies so it can be validated in dotnet tests.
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
                Body = "The truck threw a rod two miles below the summit before noon. Snow has already erased the ruts. Two shuttered timber cabins and a stone hearth are all that stand between your family and twenty days of winter until the county plow breaks through."
            },
            new ChapterDef
            {
                Act = 2,
                StartDay = 7,
                Title = "Chapter 2: The Long Cold",
                Subtitle = "Snow to the Sills",
                Body = "A week in, the drifts sit level with the cabin windows. The easy deadfall is gone, the smokehouse shelves look wider every evening, and every voice at the palisade asks what you are willing to risk."
            },
            new ChapterDef
            {
                Act = 3,
                StartDay = 14,
                Title = "Chapter 3: The Breaking Point",
                Subtitle = "Six Days to the Plow",
                Body = "The cold has stopped feeling like weather and started feeling like a ledger. Six nights remain before the county crew can reach the high road. What you built—and what you refused—will carry you across or bury you."
            }
        };

        public static readonly IReadOnlyList<StoryBeatDef> Beats = new List<StoryBeatDef>
        {
            new StoryBeatDef
            {
                Id = "act1_radio",
                Day = 2,
                Act = 1,
                Title = "The Dead Radio",
                Speaker = "David Mercer",
                DefaultBody = "Up in the lookout loft, David finds a hand-crank forestry radio under a stiff tarp. The antenna wire is snapped and green crust coats the terminals. If the county road crew broadcasts on the weather band, this box is the only way you will hear them.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "fix_radio",
                        Label = "Spend firewood and an evening repairing it",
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
                        Label = "Let Milo tinker with it by the fire",
                        Hint = "Free. Milo +10 morale, +5 family bond. Keeps his hands busy.",
                        ChildMoraleDelta = 10,
                        BondDelta = 5,
                        SetFlag = "radio_milo",
                        OutcomeText = "Milo spreads the screws on his coat and hums while he cleans the copper coil."
                    },
                    new StoryOptionDef
                    {
                        Id = "strip_radio",
                        Label = "Strip the wooden case for dry kindling",
                        Hint = "+2 wood, -3 morale. Practical, but the dial goes dark for good.",
                        WoodDelta = 2,
                        MoraleDelta = -3,
                        SetFlag = "radio_stripped",
                        OutcomeText = "You split the dry cedar casing for the stove. The mountain goes quiet again."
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
                DefaultBody = "At dusk an older man leans against the palisade, clutching a leather map case with frost-white fingers. \"Elias Vance, county survey,\" he wheezes. \"Crew turned back at the bridge. I took the wrong fork. One night by your fire, or I won't make the creek.\"",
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
                        BondDelta = 3,
                        SetFlag = "elias_joined",
                        OutcomeText = "Elias thaws his hands at the hearth and spreads his survey maps across the table.",
                        Joiner = new JoinerDef
                        {
                            Name = "Elias Vance",
                            Trait = Trait.Pathfinder,
                            Age = 54,
                            StartsSick = false,
                            Backstory = "County surveyor. Knows every ridge and forestry cache on Ironwood Pass."
                        }
                    },
                    new StoryOptionDef
                    {
                        Id = "elias_helped",
                        Label = "Give him hot broth and point him down-valley",
                        Hint = "-3 food. +4 family bond, +2 morale. He promises to tell the road crew.",
                        RequireFood = 3,
                        FoodDelta = -3,
                        MoraleDelta = 2,
                        BondDelta = 4,
                        SetFlag = "elias_helped",
                        OutcomeText = "Elias drinks two mugs by the gate, nods once to Milo, and vanishes down the switchback."
                    },
                    new StoryOptionDef
                    {
                        Id = "elias_refused",
                        Label = "Bar the gate",
                        Hint = "No food spent. -7 morale, -6 family bond.",
                        MoraleDelta = -7,
                        BondDelta = -6,
                        SetFlag = "elias_refused",
                        OutcomeText = "You slide the timber bar home. Nobody speaks while the footsteps crunch back toward the trees."
                    }
                }
            },
            new StoryBeatDef
            {
                Id = "act2_pantry",
                Day = 8,
                Act = 2,
                Title = "The Locked Pantry",
                Speaker = "Milo Mercer",
                DefaultBody = "Behind the foreman's cabin, Milo brushes snow off a rusted crawlspace hatch. The padlock is gone, but the opening is barely shoulder-wide for an eleven-year-old. \"I can see tins stacked by the wall,\" Milo whispers. \"Tie a rope on me and I'll pass them out.\"",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "milo_crawl",
                        Label = "Lower Milo inside on a rope",
                        Hint = "+6 food, but Milo loses 10 health & 6 morale. -8 family bond.",
                        FoodDelta = 6,
                        ChildHealthDelta = -10,
                        ChildMoraleDelta = -6,
                        BondDelta = -8,
                        SetFlag = "milo_sent_crawlspace",
                        OutcomeText = "Milo scrapes out six dented tins before a joist groans and David hauls him back into the snow."
                    },
                    new StoryOptionDef
                    {
                        Id = "pry_floor",
                        Label = "Wedge and pry the frozen floorboards from above",
                        Hint = "-2 wood, +4 food, +4 family bond, +3 morale. Keeps Milo safe.",
                        RequireWood = 2,
                        WoodDelta = -2,
                        FoodDelta = 4,
                        MoraleDelta = 3,
                        BondDelta = 4,
                        SetFlag = "pried_pantry",
                        OutcomeText = "It costs two stout logs for levers, but David cracks the floor from above and lifts out four tins."
                    },
                    new StoryOptionDef
                    {
                        Id = "leave_pantry",
                        Label = "Leave the hatch sealed",
                        Hint = "No cost. +3 morale, +3 family bond.",
                        MoraleDelta = 3,
                        BondDelta = 3,
                        SetFlag = "pantry_left",
                        OutcomeText = "Clara pulls Milo's hood up and kicks snow back over the iron ring. \"Not worth a broken bone.\""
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
                DefaultBody = "Just past twilight, a faint orange flare arcs above the east ridge and dies in the mist. Without a radio there is no way to know if it was the county crew or another lost camp—only a brief shimmer on the snow and the silence after.",
                Variants = new List<BodyVariant>
                {
                    new BodyVariant
                    {
                        RequiredFlag = "radio_repaired",
                        Body = "The repaired forestry radio crackles to life over supper. A county dispatcher's voice cuts through the static: \"Plow's held at Mile 8. If anyone is sheltering at Ironwood, light the lookout. Also dropped a crate on the east ridge.\""
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "radio_milo",
                        Body = "Milo's tin-foil antenna actually works. Through a hiss of static, a county dispatcher calls: \"Plow's held at Mile 8. Anyone at Ironwood, burn a signal on the lookout. There's a supply crate dropped on the east ridge.\""
                    }
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "signal_fire",
                        Label = "Burn a tall signal fire on the lookout",
                        Hint = "-3 wood, +9 morale, +6 family bond. Marks your camp for the plow crew.",
                        RequireWood = 3,
                        WoodDelta = -3,
                        MoraleDelta = 9,
                        BondDelta = 6,
                        SetFlag = "plow_signaled",
                        OutcomeText = "Pitch-pine sparks climb into the black sky. For the first time in ten days, Milo grins."
                    },
                    new StoryOptionDef
                    {
                        Id = "ridge_crate",
                        Label = "Hike out for the east-ridge supply crate",
                        Hint = "+5 food, +3 wood. One parent takes -8 health from the wind.",
                        FoodDelta = 5,
                        WoodDelta = 3,
                        AdultHealthDelta = -8,
                        MoraleDelta = 2,
                        SetFlag = "took_crate",
                        OutcomeText = "David drags the canvas crate back by lantern light, cheeks wind-burned raw, arms full of rations."
                    },
                    new StoryOptionDef
                    {
                        Id = "conserve_signal",
                        Label = "Keep the hearth low and conserve",
                        Hint = "+6 warmth, -5 morale. Save every stick for the nights ahead.",
                        WarmthDelta = 6,
                        MoraleDelta = -5,
                        SetFlag = "kept_quiet",
                        OutcomeText = "You bank the coals and watch the ridge go dark. Tomorrow will be warmer, if quieter."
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
                DefaultBody = "A woman in a patched canvas parka hauls a rope sled up to the gate, coughing hard into her scarf. \"Nora Hale, lower creek,\" she rasps. \"Wet snow caved my roof in. I've got steel snares and I know where the grouse winter—just need a dry corner till this fever breaks.\"",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "nora_join",
                        Label = "Take Nora in and treat her cough",
                        Hint = "-2 food (needs 3). Nora joins as a Forager (+1 food), starts sick. +4 bond.",
                        RequireFood = 3,
                        RequireFreeSlot = true,
                        FoodDelta = -2,
                        MoraleDelta = 3,
                        BondDelta = 4,
                        SetFlag = "nora_joined",
                        OutcomeText = "Clara brews pine-needle tea and makes up a bunk in the second cabin while Nora hangs her snares.",
                        Joiner = new JoinerDef
                        {
                            Name = "Nora Hale",
                            Trait = Trait.Forager,
                            Age = 41,
                            StartsSick = true,
                            Backstory = "Lower-creek trapper. Knows winter snares and where the grouse roost."
                        }
                    },
                    new StoryOptionDef
                    {
                        Id = "nora_trade",
                        Label = "Trade firewood for her wire snares",
                        Hint = "-3 wood, +5 food, -2 morale. Fair barter; she keeps moving.",
                        RequireWood = 3,
                        WoodDelta = -3,
                        FoodDelta = 5,
                        MoraleDelta = -2,
                        SetFlag = "nora_traded",
                        OutcomeText = "You lash three split logs to her sled and take the snares. She nods once and heads for the timberline."
                    },
                    new StoryOptionDef
                    {
                        Id = "nora_refused",
                        Label = "Turn her away before the cough spreads",
                        Hint = "No cost. -8 morale, -6 family bond.",
                        MoraleDelta = -8,
                        BondDelta = -6,
                        SetFlag = "nora_refused",
                        OutcomeText = "Nora tightens her sled rope without arguing. Clara watches from the porch until the trees swallow her."
                    }
                }
            },
            new StoryBeatDef
            {
                Id = "act3_debt",
                Day = 15,
                Act = 3,
                Title = "The Debt of Winter",
                Speaker = "David Mercer",
                DefaultBody = "Five days from the plow, the deep freeze splits the smokehouse latch overnight. Frost creeps across the remaining crates while the wind hammers the eaves. Every decision from the last two weeks is waiting at the door.",
                Variants = new List<BodyVariant>
                {
                    new BodyVariant
                    {
                        RequiredFlag = "elias_joined",
                        Body = "Elias taps a red pencil mark on his survey map. \"Half a mile north, under the granite overhang—an old forestry cache. Dried beans and split cedar, if the drifts haven't buried the door.\" Five days left, and finally a break."
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "elias_helped",
                        Body = "At dawn a burlap sack hangs from the gatepost beside fresh snowshoe tracks. Inside are dried beans, cedar kindling, and a waxed note from Elias: \"Made the lower bridge. Told the road crew where you are.\""
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "elias_refused",
                        Body = "Fresh bootprints circle the outer woodpile in the dark. Two armloads of split pine are gone, and a scrap of canvas pinned with a nail reads: \"You had room.\" The cold feels sharper this morning."
                    },
                    new BodyVariant
                    {
                        RequiredFlag = "nora_refused",
                        Body = "Someone pried the outer crate by the gate before dawn. Only tracks heading south remain, and a single iron snare left in the snow—a quiet reminder of who you sent back into the dark."
                    }
                },
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "debt_haul",
                        Label = "Secure the stores and haul what you can",
                        Hint = "If Elias joined or was helped: +5 food, +3 wood. Otherwise: +2 food, +2 morale.",
                        FoodDelta = 2,
                        MoraleDelta = 2,
                        SetFlag = "claimed_stores",
                        OutcomeText = "You nail the smokehouse latch tight and salvage two tins from the frost.",
                        BonusIfFlag = "elias_joined",
                        BonusIfAltFlag = "elias_helped",
                        BonusFoodDelta = 3,
                        BonusWoodDelta = 3,
                        BonusOutcomeText = "Elias's cache comes through—dried beans and dry cedar stacked high by the hearth."
                    },
                    new StoryOptionDef
                    {
                        Id = "debt_feast",
                        Label = "Cook a double hot meal tonight",
                        Hint = "-3 food, +12 morale, +8 family bond. Steadies everyone for the final stretch.",
                        RequireFood = 3,
                        FoodDelta = -3,
                        MoraleDelta = 12,
                        BondDelta = 8,
                        SetFlag = "shared_feast",
                        OutcomeText = "Clara makes stew with the last onions. For an hour, the cabin smells like a real kitchen."
                    },
                    new StoryOptionDef
                    {
                        Id = "debt_ration",
                        Label = "Cut portions strictly until Day 20",
                        Hint = "+3 food stretched, -8 morale, -4 family bond.",
                        FoodDelta = 3,
                        MoraleDelta = -8,
                        BondDelta = -4,
                        SetFlag = "strict_rations",
                        OutcomeText = "You measure out half-bowls in silence. Nobody complains, which somehow feels worse."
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
                DefaultBody = "A fierce whiteout locks the valley two days short of the plow. Somewhere far south, a low rumble rolls through the pines—diesel engines, or just wind in the gorge. Milo pulls his blanket tight and asks, \"Are we really going home?\"",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "final_burn",
                        Label = "Break up the spare bunks and roar the hearth",
                        Hint = "+18 warmth, +3 wood, +8 morale, +6 family bond. Leave nothing unburned.",
                        WoodDelta = 3,
                        WarmthDelta = 18,
                        MoraleDelta = 8,
                        BondDelta = 6,
                        SetFlag = "burned_camp",
                        OutcomeText = "David axes the empty bunk frames into bright pine slats. The cabin glows like a lantern in the whiteout."
                    },
                    new StoryOptionDef
                    {
                        Id = "final_runner",
                        Label = "Send a parent to the milepost to guide the plow",
                        Hint = "Needs a healthy adult (-10 health). +10 family bond, +10 morale.",
                        RequireHealthyAdult = true,
                        AdultHealthDelta = -10,
                        MoraleDelta = 10,
                        BondDelta = 10,
                        SetFlag = "guided_plow",
                        OutcomeText = "David hangs a red scarf and a lantern on Milepost 12 so the county crew cannot miss the turnoff."
                    },
                    new StoryOptionDef
                    {
                        Id = "final_huddle",
                        Label = "Bar the cabin door and huddle together by the coals",
                        Hint = "+10 warmth, +8 health to all living, +6 family bond.",
                        WarmthDelta = 10,
                        AllHealthDelta = 8,
                        BondDelta = 6,
                        SetFlag = "huddled_together",
                        OutcomeText = "You push every mattress beside the stone hearth and tell stories until the wind begins to drop."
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
                Epilogue = "At first light on Day 21, yellow strobes cut through the pines. The county plow grinds to a halt outside the palisade, and the driver steps down shaking his head in disbelief. David shoulders the empty pack, Clara checks Milo's mittens one last time, and all three climb into the warm cab together. The pass tried to break you, and left you closer instead."
            },
            new EndingDef
            {
                Id = EndingId.TheOpenDoor,
                Title = "The Open Door",
                Subtitle = "You survived the winter—and brought others through it.",
                Epilogue = "When the county plow clears the switchback on Day 21, more than one family steps through the gate. Strangers who arrived half-frozen walk out beside David, Clara, and Milo, trading quiet laughs as they load the truck bed. In the valley below, people will talk about the blizzard for years; you will remember the table you made bigger when the shelves were thin."
            },
            new EndingDef
            {
                Id = EndingId.HardBargain,
                Title = "A Hard Bargain",
                Subtitle = "The family lived, though the winter left a chill between you.",
                Epilogue = "The county plow breaks through on Day 21 and finds all three Mercers alive by a low fire. Nobody is missing, and nobody speaks much on the long ride down the pass. Milo stares out the frosted window at the mileposts. You paid every price the mountain asked to keep your own breathing—and you will carry the ledger home."
            },
            new EndingDef
            {
                Id = EndingId.EmptyChair,
                Title = "An Empty Chair",
                Subtitle = "The camp held until spring, but not everyone walked out.",
                Epilogue = "The yellow plow lights finally reach the palisade on Day 21. Before climbing into the cab, the survivors stand a moment beside the timber cross at the edge of the clearing. You kept the hearth alive long enough for help to arrive, yet the road down Ironwood Pass feels twice as long with an empty seat."
            },
            new EndingDef
            {
                Id = EndingId.CampLost,
                Title = "Lost to the Pass",
                Subtitle = "The hearth went cold before the plow could break through.",
                Epilogue = "When the county crew finally clears Ironwood Pass in late winter, they find the gate drifted shut and the stone hearth full of white ash. Inside the cabin, a notebook lies open beside a dead lantern—twenty pages of careful tallies that stop too soon. The pines close back over the clearing."
            }
        };

        public static int ActForDay(int day)
        {
            if (day >= 14) return 3;
            if (day >= 7) return 2;
            return 1;
        }

        public static ChapterDef ChapterForAct(int act)
        {
            for (int i = 0; i < Chapters.Count; i++)
            {
                if (Chapters[i].Act == act) return Chapters[i];
            }
            return Chapters[0];
        }

        public static ChapterDef ChapterStartingOnDay(int day)
        {
            for (int i = 0; i < Chapters.Count; i++)
            {
                if (Chapters[i].StartDay == day) return Chapters[i];
            }
            return null;
        }

        public static StoryBeatDef BeatForDay(int day)
        {
            for (int i = 0; i < Beats.Count; i++)
            {
                if (Beats[i].Day == day) return Beats[i];
            }
            return null;
        }

        public static StoryBeatDef FindBeat(string id)
        {
            for (int i = 0; i < Beats.Count; i++)
            {
                if (Beats[i].Id == id) return Beats[i];
            }
            return null;
        }

        public static bool HasBeatOnDay(int day)
        {
            return BeatForDay(day) != null;
        }

        public static EndingDef FindEnding(EndingId id)
        {
            for (int i = 0; i < Endings.Count; i++)
            {
                if (Endings[i].Id == id) return Endings[i];
            }
            return Endings[0];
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

            bool harshChoice = state.HasFlag("elias_refused") || state.HasFlag("nora_refused") || state.HasFlag("milo_sent_crawlspace");
            if (state.FamilyBond < 65 || (harshChoice && !state.HasFlag("shared_feast") && state.FamilyBond < 75))
            {
                return EndingId.HardBargain;
            }

            return EndingId.HomeTogether;
        }

        public static List<string> ChoicesThatMattered(GameState state)
        {
            var lines = new List<string>();
            if (state.HasFlag("radio_repaired")) lines.Add("Repaired the forestry radio and caught the county plow band.");
            else if (state.HasFlag("radio_milo")) lines.Add("Let Milo tinker with the radio—he pulled in the road crew's signal.");
            else if (state.HasFlag("radio_stripped")) lines.Add("Stripped the forestry radio for kindling and rode out the silence.");

            if (state.HasFlag("elias_joined")) lines.Add("Opened the gate to Elias Vance, who led you to the forestry cache.");
            else if (state.HasFlag("elias_helped")) lines.Add("Fed Elias Vance at the gate; he sent word down-valley and left a cache.");
            else if (state.HasFlag("elias_refused")) lines.Add("Barred the gate against Elias Vance in the dark.");

            if (state.HasFlag("milo_sent_crawlspace")) lines.Add("Sent eleven-year-old Milo into the narrow crawlspace for canned food.");
            else if (state.HasFlag("pried_pantry")) lines.Add("Spent firewood to pry the pantry from above and keep Milo safe.");
            else if (state.HasFlag("pantry_left")) lines.Add("Left the foreman's crawlspace sealed rather than risk Milo.");

            if (state.HasFlag("plow_signaled")) lines.Add("Lit a pitch-pine signal fire on the lookout for the county crew.");
            else if (state.HasFlag("took_crate")) lines.Add("Hiked the east ridge in the wind for the dropped supply crate.");

            if (state.HasFlag("nora_joined")) lines.Add("Took Nora Hale in and nursed her through the fever.");
            else if (state.HasFlag("nora_traded")) lines.Add("Traded firewood for Nora's winter snares.");
            else if (state.HasFlag("nora_refused")) lines.Add("Sent Nora Hale back down the creek to keep fever out of camp.");

            if (state.HasFlag("guided_plow")) lines.Add("Marked Milepost 12 with a lantern to guide the plow in the whiteout.");
            else if (state.HasFlag("burned_camp")) lines.Add("Broke up the spare bunks to keep the hearth roaring through the whiteout.");
            else if (state.HasFlag("huddled_together")) lines.Add("Huddled together beside the coals for the last two nights.");

            if (lines.Count == 0)
            {
                lines.Add("Held the hearth against Ironwood Pass for " + state.Day + " days.");
            }
            return lines;
        }
    }
}
