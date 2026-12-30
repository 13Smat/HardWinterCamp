using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum Season
    {
        Winter = 0,
        Spring = 1,
        Summer = 2,
        Autumn = 3
    }

    public sealed class SeasonDef
    {
        public Season Season;
        public string Name;
        public int StartDay;
        public int EndDay;
        public int PlayableEndDay;
        public int FoodForageBonus;
        public int StormChancePct;
        public string StormLabel;
        public string Summary;
    }

    public sealed class SpringEpilogueInfo
    {
        public string Title;
        public string Subtitle;
        public string WinterMilestone;
        public List<string> Paragraphs = new List<string>();
    }

    /// <summary>Data-driven multi-season calendar. Winter (Days 1-20) flows into Early Spring (Days 21-35).</summary>
    public static class SeasonCalendar
    {
        public const int WinterEndDay = Rules.WinterDays;
        public const int SpringStartDay = 21;
        public const int SpringDemoEndDay = 35;
        public const int SpringFullEndDay = 45;
        public const int SummerEndDay = 70;
        public const int AutumnEndDay = 95;

        static readonly SeasonDef[] Defs =
        {
            new SeasonDef
            {
                Season = Season.Winter,
                Name = "Winter",
                StartDay = 1,
                EndDay = WinterEndDay,
                PlayableEndDay = WinterEndDay,
                FoodForageBonus = 0,
                StormChancePct = 28,
                StormLabel = "Blizzard",
                Summary = "Hold the abandoned timber camp until the county plow breaks through Ironwood Pass."
            },
            new SeasonDef
            {
                Season = Season.Spring,
                Name = "Spring",
                StartDay = SpringStartDay,
                EndDay = SpringFullEndDay,
                PlayableEndDay = SpringDemoEndDay,
                FoodForageBonus = Rules.SpringFoodForageBonus,
                StormChancePct = 18,
                StormLabel = "Spring Squall",
                Summary = "Snowmelt, mud, and open creeks. Repair the camp, plant the garden, and rebuild."
            },
            new SeasonDef
            {
                Season = Season.Summer,
                Name = "Summer",
                StartDay = 46,
                EndDay = SummerEndDay,
                PlayableEndDay = SummerEndDay,
                FoodForageBonus = 2,
                StormChancePct = 12,
                StormLabel = "Dry Squall",
                Summary = "Long days, trade on the pass road, and expanding the homestead."
            },
            new SeasonDef
            {
                Season = Season.Autumn,
                Name = "Autumn",
                StartDay = 71,
                EndDay = AutumnEndDay,
                PlayableEndDay = AutumnEndDay,
                FoodForageBonus = 1,
                StormChancePct = 20,
                StormLabel = "Early Frost",
                Summary = "Harvest, smoke meat, insulate the cabins, and prepare for the second winter."
            }
        };

        public static Season SeasonForDay(int day)
        {
            if (day <= WinterEndDay) return Season.Winter;
            if (day <= SpringFullEndDay) return Season.Spring;
            if (day <= SummerEndDay) return Season.Summer;
            return Season.Autumn;
        }

        public static SeasonDef Get(Season season)
        {
            int idx = (int)season;
            if (idx < 0 || idx >= Defs.Length) return Defs[0];
            return Defs[idx];
        }

        public static int DayOfSeason(int day)
        {
            Season s = SeasonForDay(day);
            SeasonDef def = Get(s);
            return Math.Max(1, day - def.StartDay + 1);
        }

        public static int PlayableLength(Season season)
        {
            SeasonDef def = Get(season);
            return Math.Max(1, def.PlayableEndDay - def.StartDay + 1);
        }

        public static string ShortDayLabel(int day)
        {
            Season s = SeasonForDay(day);
            SeasonDef def = Get(s);
            int d = DayOfSeason(day);
            int len = PlayableLength(s);
            return def.Name + " Day " + d + "/" + len;
        }

        /// <summary>0 in Winter, 1 in Early Thaw (Days 21-26), 2 in Mid-Spring Green (Days 27+).</summary>
        public static int VisualStage(int day)
        {
            if (day <= WinterEndDay) return 0;
            if (day <= 26) return 1;
            return 2;
        }

        public static float SpringProgress(int day)
        {
            if (day <= WinterEndDay) return 0f;
            float span = Math.Max(1, SpringDemoEndDay - SpringStartDay);
            float t = (day - SpringStartDay) / span;
            if (t < 0f) return 0f;
            if (t > 1f) return 1f;
            return t;
        }
    }

    /// <summary>Authored Season II (Early Spring, Days 21-35) chapter, story beats, vignettes, and demo epilogue.</summary>
    public static class SpringStoryCatalog
    {
        public static readonly ChapterDef Chapter4 = new ChapterDef
        {
            Act = 4,
            StartDay = SeasonCalendar.SpringStartDay,
            Title = "Season II: The Thaw",
            Subtitle = "Days 21-35  -  Spring at Ironwood Pass",
            Body = "The county grader punches through the snowdrifts at dawn, leaving twin mud ruts down the pass. The worst of the freeze is broken, but the truck is still dead in the drift and the timber camp is yours to hold—if you can mend the roofs, fish the thawed creek, and turn a winter shelter into a real home."
        };

        static readonly List<StoryBeatDef> Beats = BuildBeats();

        static readonly string[] Vignettes =
        {
            "Meltwater drips steadily off the cabin eaves into dark puddles along the mud path.",
            "A pair of red-winged blackbirds settles on the palisade posts, loud against the quiet pines.",
            "The snowpack behind the woodpile has shrunk back to reveal last autumn's pine needles and damp earth.",
            "Warm air drifts up the valley at noon, carrying the sharp smell of wet cedar and thawed creek mud.",
            "Green shoots of wild ramps push through the thaw along the sunny side of the smokehouse.",
            "Down by the gate, the county grader's tire ruts have filled with clear runoff water.",
            "Milo skips a flat shale stone across the open bend of Frozen Creek before breakfast.",
            "Sunlight hits the south cabin wall early, steaming frost straight off the weathered clapboards."
        };

        public static IReadOnlyList<StoryBeatDef> AllBeats { get { return Beats; } }

        public static StoryBeatDef BeatForDay(GameState state, int day)
        {
            StoryBeatDef fallback = null;
            for (int i = 0; i < Beats.Count; i++)
            {
                StoryBeatDef beat = Beats[i];
                if (beat.Day != day) continue;
                if (!string.IsNullOrEmpty(beat.RequiresSurvivorName))
                {
                    if (state != null && beat.Matches(state)) return beat;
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
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < Beats.Count; i++)
            {
                if (Beats[i].Id == id) return Beats[i];
            }
            return null;
        }

        public static string QuietVignette(GameState state)
        {
            if (state == null) return "";
            if (state.Day == SeasonCalendar.SpringStartDay)
            {
                return "Snowmelt streams off the eaves; for the first time in three weeks, the ridge road is visible below the gate.";
            }
            if (state.Day == SeasonCalendar.SpringDemoEndDay)
            {
                return "Green grass rims the camp clearing under a clear spring sky—the pass is open and the camp is standing.";
            }
            int idx = Math.Abs(state.Seed * 17 + state.Day * 11) % Vignettes.Length;
            return Vignettes[idx];
        }

        public static SpringEpilogueInfo BuildDemoEpilogue(GameState state)
        {
            var info = new SpringEpilogueInfo();
            info.Title = "Spring Takes Hold";
            info.Subtitle = "End of Early-Spring Demo  -  Day " + (state != null ? state.Day : SeasonCalendar.SpringDemoEndDay);
            EndingId winterEnd = (state != null && state.WinterEnding != EndingId.None)
                ? state.WinterEnding
                : (state != null ? StoryCatalog.EvaluateEnding(state) : EndingId.HomeTogether);
            EndingDef wDef = StoryCatalog.FindEnding(winterEnd);
            info.WinterMilestone = "Winter Milestone: " + wDef.Title;

            int living = state != null ? state.LivingCount() : 0;
            info.Paragraphs.Add(
                "By the end of the thaw, Ironwood Camp no longer looks like a place you stumbled into out of a blizzard. " +
                living + " " + (living == 1 ? "survivor stands" : "survivors stand") +
                " by the mud road with " + (state != null ? state.Food : 0) + " food and " + (state != null ? state.Wood : 0) + " wood in the yard."
            );

            if (state != null && state.HasFlag("roof_patched"))
            {
                info.Paragraphs.Add("The patched cabin ridge holds dry through the spring rains, and the hearth burns clean on a fraction of winter's timber.");
            }
            else if (state != null && state.HasFlag("harlan_friend"))
            {
                info.Paragraphs.Add("Harlan's valley pickup has already marked Ironwood Camp on his weekly supply run—word is out that the Mercers are staying.");
            }
            else
            {
                info.Paragraphs.Add("The creeks are running clear and green shoots are breaking along the clearing. The hard work of turning shelter into a homestead has begun.");
            }

            info.Paragraphs.Add("Next in the full campaign: Late Spring planting, Summer trade and expansion, and Autumn preparations for the second winter.");
            return info;
        }

        static List<StoryBeatDef> BuildBeats()
        {
            var list = new List<StoryBeatDef>();

            // Day 21: Winter -> Spring Transition
            list.Add(new StoryBeatDef
            {
                Id = "spring_thaw_plow",
                Day = 21,
                Act = 4,
                Title = "The Plow Breaks Through",
                Speaker = "County Driver",
                DefaultBody = "A yellow county grader grinds to a halt outside the palisade, blades steaming in the morning sun. The driver climbs down with a thermos and looks over the camp. 'Road's punched through to the valley, though mud'll close it again after rain. Tow truck won't touch your pickup for two weeks. County's looking for caretakers to hold this timber camp through spring—interested, or just need supplies?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "claim_caretaker",
                        Label = "Claim caretaker lease & crate",
                        Hint = "+5 food, +4 wood, +4 bond",
                        FoodDelta = 5,
                        WoodDelta = 4,
                        BondDelta = 4,
                        MoraleDelta = 6,
                        SetFlag = "stayed_spring",
                        OutcomeText = "David signs the county clipboard on the hood of the grader. The driver unloads a crate of salt pork, seed potatoes, and nails before rolling down-valley."
                    },
                    new StoryOptionDef
                    {
                        Id = "ask_medicine",
                        Label = "Ask for medical kit & news",
                        Hint = "All +16 HP, +3 food, +3 morale",
                        FoodDelta = 3,
                        AllHealthDelta = 16,
                        MoraleDelta = 5,
                        BondDelta = 3,
                        SetFlag = "stayed_spring",
                        OutcomeText = "Clara checks the driver's first-aid satchel and trades him hot tea for bandages, aspirin, and valley news. Everyone breathes easier."
                    },
                    new StoryOptionDef
                    {
                        Id = "keep_independent",
                        Label = "Stay on our own terms",
                        Hint = "+3 wood, +3 food, +5 bond",
                        FoodDelta = 3,
                        WoodDelta = 3,
                        BondDelta = 5,
                        MoraleDelta = 4,
                        SetFlag = "stayed_independent",
                        OutcomeText = "No county strings attached. You take a small sack of staples, shake the driver's hand, and turn back to the thawing yard together."
                    }
                }
            });

            // Day 24: Roof leak
            list.Add(new StoryBeatDef
            {
                Id = "spring_roof_leak",
                Day = 24,
                Act = 4,
                Title = "Thaw Through the Shingles",
                Speaker = "David Mercer",
                DefaultBody = "Heavy meltwater finds a split ridge beam over the main bunkhouse. By mid-morning a steady dark drip is soaking the blankets near the north wall.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "patch_timber",
                        Label = "Patch ridge with good timber",
                        Hint = "-3 wood, +6 morale, dry cabin",
                        RequireWood = 3,
                        WoodDelta = -3,
                        MoraleDelta = 6,
                        WarmthDelta = 6,
                        SetFlag = "roof_patched",
                        OutcomeText = "David splits fresh cedar shakes and seals the ridge tight. By dusk the cabin smells of dry pine instead of wet wool."
                    },
                    new StoryOptionDef
                    {
                        Id = "milo_helps_roof",
                        Label = "Pass shakes up with Milo",
                        Hint = "-2 wood, +5 bond, +4 morale",
                        RequireWood = 2,
                        WoodDelta = -2,
                        BondDelta = 5,
                        MoraleDelta = 4,
                        ChildMoraleDelta = 5,
                        SetFlag = "roof_patched",
                        OutcomeText = "Milo hands bundles up the ladder while David nails them home. The patch is rough around the edges, but it holds dry and Milo grins all evening."
                    },
                    new StoryOptionDef
                    {
                        Id = "tarp_roof",
                        Label = "Stretch a tarp and save wood",
                        Hint = "Free, -6 warmth, -3 morale",
                        WarmthDelta = -6,
                        MoraleDelta = -3,
                        SetFlag = "roof_tarped",
                        OutcomeText = "A spare canvas tarp keeps the worst rain off the bunks, though damp cold creeps under the eaves all night."
                    }
                }
            });

            // Day 27: Creek trout run
            list.Add(new StoryBeatDef
            {
                Id = "spring_creek_run",
                Day = 27,
                Act = 4,
                Title = "The Run at Thawed Creek",
                Speaker = "Clara Mercer",
                DefaultBody = "The ice shelf on Frozen Creek has broken overnight. Silver trout are holding in the eddies below the footbridge, and wild ramps are greening along the sunny bank—but the clay slope is slick as grease.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "build_weir",
                        Label = "Build a rock weir & fish hard",
                        Hint = "+6 food, adults -6 HP",
                        FoodDelta = 6,
                        AdultHealthDelta = -6,
                        MoraleDelta = 4,
                        SetFlag = "creek_weir",
                        OutcomeText = "Knee-deep in snowmelt, you stack river stones into a V-weir and haul out a heavy stringer of trout. Cold work, bruised shins, full pantry."
                    },
                    new StoryOptionDef
                    {
                        Id = "fish_careful",
                        Label = "Fish from the gravel bar",
                        Hint = "+4 food, safe",
                        FoodDelta = 4,
                        MoraleDelta = 3,
                        SetFlag = "creek_careful",
                        OutcomeText = "Staying dry on the gravel bar yields fewer fish, but nobody slips on the mud bank and supper sizzles in the skillet."
                    },
                    new StoryOptionDef
                    {
                        Id = "gather_greens",
                        Label = "Gather ramps & spruce tips",
                        Hint = "+3 food, all +8 HP, +4 morale",
                        FoodDelta = 3,
                        AllHealthDelta = 8,
                        MoraleDelta = 4,
                        SetFlag = "creek_greens",
                        OutcomeText = "After weeks of tinned stew, fresh wild onions and spruce-tip tea wake everyone's appetite and put color back in pale cheeks."
                    }
                }
            });

            // Day 30: Valley supply runner
            list.Add(new StoryBeatDef
            {
                Id = "spring_trader",
                Day = 30,
                Act = 4,
                Title = "A Pickup on the Mud Road",
                Speaker = "Harlan",
                DefaultBody = "Chains rattling, an old green pickup churns up the grade and stops at the gate. The driver—Harlan, a valley hardware hauler—leans out with a grin. 'Heard somebody rode out the blizzard up here. Got salt, oats, nails, and dry lumber in the bed if you're trading.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "trade_wood_for_food",
                        Label = "Trade 4 wood for 6 food",
                        Hint = "-4 wood, +6 food, +3 morale",
                        RequireWood = 4,
                        WoodDelta = -4,
                        FoodDelta = 6,
                        MoraleDelta = 3,
                        SetFlag = "harlan_friend",
                        OutcomeText = "You load seasoned birch into Harlan's bed in exchange for rolled oats, beans, and smoked bacon."
                    },
                    new StoryOptionDef
                    {
                        Id = "trade_food_for_wood",
                        Label = "Trade 4 food for 6 wood",
                        Hint = "-4 food, +6 wood, +3 morale",
                        RequireFood = 4,
                        FoodDelta = -4,
                        WoodDelta = 6,
                        MoraleDelta = 3,
                        SetFlag = "harlan_friend",
                        OutcomeText = "Harlan takes smoked creek trout and drops off milled pine boards and a box of galvanized nails."
                    },
                    new StoryOptionDef
                    {
                        Id = "share_coffee",
                        Label = "Share coffee & trade news",
                        Hint = "Free, +6 morale, +5 bond",
                        MoraleDelta = 6,
                        BondDelta = 5,
                        SetFlag = "harlan_friend",
                        OutcomeText = "No barter changes hands, but Harlan stays an hour by the fire sharing valley news and promises to check in again once the pass dries."
                    }
                }
            });

            // Day 33: Late April Squall
            list.Add(new StoryBeatDef
            {
                Id = "spring_squall",
                Day = 33,
                Act = 4,
                Title = "Late April Squall",
                Speaker = "Clara Mercer",
                DefaultBody = "Ironwood Pass never surrenders winter cleanly. Dark clouds roll over the ridge at midday, bringing sleet and freezing rain that rattle the tin chimney.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "bank_stove",
                        Label = "Bank the stove & shelter in",
                        Hint = "-2 wood, +10 warmth, +3 morale",
                        RequireWood = 2,
                        WoodDelta = -2,
                        WarmthDelta = 10,
                        MoraleDelta = 3,
                        SetFlag = "squall_sheltered",
                        OutcomeText = "You haul extra split oak inside and wait out the sleet together around the stove while rain drums on the roof."
                    },
                    new StoryOptionDef
                    {
                        Id = "protect_stores",
                        Label = "Cover stores & garden frames",
                        Hint = "+3 food saved, -6 warmth",
                        FoodDelta = 3,
                        WarmthDelta = -6,
                        MoraleDelta = 2,
                        SetFlag = "squall_protected",
                        OutcomeText = "Cold rain soaks your coats, but canvas over the cold-frames and smokehouse keeps the spring larder intact."
                    },
                    new StoryOptionDef
                    {
                        Id = "clear_drainage",
                        Label = "Dig drainage trench by gate",
                        Hint = "+4 bond, +2 wood salvaged",
                        WoodDelta = 2,
                        BondDelta = 4,
                        WarmthDelta = -4,
                        SetFlag = "squall_trenched",
                        OutcomeText = "Working shoulder to shoulder with shovels, you turn the runoff away from the cabins and drag in storm-felled branches."
                    }
                }
            });

            return list;
        }
    }
}
