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
        public const int SummerStartDay = 46;
        public const int SummerEndDay = 70;
        public const int AutumnStartDay = 71;
        public const int AutumnEndDay = 95;
        public const int PlayableCampaignEndDay = AutumnEndDay;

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
                PlayableEndDay = SpringFullEndDay,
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

        /// <summary>0 Winter (1-20), 1 Early Thaw (21-26), 2 Spring Green (27-45), 3 High Summer (46-70), 4 Early Autumn (71-85), 5 Late Autumn Frost (86+).</summary>
        public static int VisualStage(int day)
        {
            if (day <= WinterEndDay) return 0;
            if (day <= 26) return 1;
            if (day <= SpringFullEndDay) return 2;
            if (day <= SummerEndDay) return 3;
            if (day <= 85) return 4;
            return 5;
        }

        /// <summary>Seasonal snow-cap fraction for background mountain peaks (0 = bare rock, ~0.42 = deep winter).</summary>
        public static float MountainSnowLine(int visualStage, bool farPeak)
        {
            switch (visualStage)
            {
                case 0: return farPeak ? 0.44f : 0.40f; // Winter: heavy snow-capped peaks
                case 1: return farPeak ? 0.28f : 0.22f; // Early Thaw: receding snow line
                case 2: return farPeak ? 0.16f : 0.10f; // Spring Green: high-ridge snow only
                case 3: return farPeak ? 0.06f : 0.00f; // High Summer: bare rocky peaks, faint far glints
                case 4: return farPeak ? 0.05f : 0.00f; // Early Autumn: crisp bare rock
                default: return farPeak ? 0.24f : 0.18f; // Late Autumn: early frost dusting on peaks
            }
        }

        /// <summary>True on Summer days when regional wildfire smoke hangs over Ironwood Pass.</summary>
        public static bool IsWildfireSmokeDay(GameState state)
        {
            if (state == null || state.Season != Season.Summer) return false;
            return state.TodayStorm || (state.Day >= 58 && state.Day <= 66);
        }

        public static float SpringProgress(int day)
        {
            if (day <= WinterEndDay) return 0f;
            float span = Math.Max(1, SpringFullEndDay - SpringStartDay);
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
            Subtitle = "Days 21-45  -  Spring at Ironwood Pass",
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
            "Sunlight hits the south cabin wall early, steaming frost straight off the weathered clapboards.",
            "Wild clover and dandelion heads brighten the dry verge along the south palisade.",
            "Honeybees work the blooming chokecherry bushes behind the smokehouse in the warm afternoon sun.",
            "The mud ruts by the gate have baked firm enough for a wheelbarrow without sinking to the axle.",
            "Evenings stretch past eight now; Milo catches fireflies by the creek bend before the lantern is lit."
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
            if (state.Day == SeasonCalendar.SpringFullEndDay)
            {
                return "Warm late-May wind rolls over the green clearing—the mud has dried, the garden is sprouted, and high summer waits just over the ridge.";
            }
            bool miloAlive = StoryCatalog.IsNamedSurvivorAlive(state, "Milo");
            int start = Math.Abs(state.Seed * 17 + state.Day * 11) % Vignettes.Length;
            for (int step = 0; step < Vignettes.Length; step++)
            {
                string cand = Vignettes[(start + step) % Vignettes.Length];
                if (!miloAlive && cand.IndexOf("Milo", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                return cand;
            }
            return Vignettes[0];
        }

        public static SpringEpilogueInfo BuildDemoEpilogue(GameState state)
        {
            var info = new SpringEpilogueInfo();
            bool reachedSummerEnd = state != null && state.Day >= SeasonCalendar.SummerStartDay;
            info.Title = reachedSummerEnd ? "Summer Held the Pass" : "Spring Complete";
            info.Subtitle = reachedSummerEnd
                ? ("End of Summer (Days 1-" + state.Day + ")  -  Autumn Awaits")
                : ("End of Spring (Days 1-" + SeasonCalendar.SpringFullEndDay + ")  -  Summer Awaits");
            EndingId winterEnd = (state != null && state.WinterEnding != EndingId.None)
                ? state.WinterEnding
                : (state != null ? StoryCatalog.EvaluateEnding(state) : EndingId.HomeTogether);
            EndingDef wDef = StoryCatalog.FindEnding(winterEnd);
            info.WinterMilestone = "Winter Milestone: " + wDef.Title;

            int living = state != null ? state.LivingCount() : 0;
            int food = state != null ? state.Food : 0;
            int wood = state != null ? state.Wood : 0;
            string storesPhrase = AutumnStoryCatalog.FormatStoresPhrase(food, wood);
            info.Paragraphs.Add(
                "By the end of the thaw, Ironwood Camp no longer looks like a place you stumbled into out of a blizzard. " +
                living + " " + (living == 1 ? "survivor stands" : "survivors stand") +
                " by the mud road with " + storesPhrase + " in the yard."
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

            if (state != null && state.HasFlag("spring_planted_garden"))
            {
                info.Paragraphs.Add("Green bean and turnip rows stand ankle-high along the south fence, watered from the thawed creek.");
            }
            if (state != null && state.HasFlag("milo_lessons"))
            {
                info.Paragraphs.Add("By lantern light, Clara keeps Milo's fifth-grade reader open on the table—the camp is beginning to feel like a real home.");
            }
            else if (state != null && state.HasFlag("valley_trade_open"))
            {
                info.Paragraphs.Add("Word has traveled down-valley: Ironwood Camp is open, stocked, and ready for the summer road.");
            }
            if (state != null && state.HasFlag("truck_running"))
            {
                info.Paragraphs.Add("The Mercer pickup sits fueled and running by the gate—staying at Ironwood Pass is no longer a matter of being stranded, but of choosing home.");
            }
            if (state != null && state.HasFlag("helped_fire_crew"))
            {
                info.Paragraphs.Add("The Forest Service crew marked Ironwood Camp as a friendly ridge water point, and word of your hospitality has spread through the county.");
            }
            else if (state != null && state.HasFlag("firebreak_cut"))
            {
                info.Paragraphs.Add("A wide hand-cleared firebreak rings the palisade, and the August rains have left the ridge timber green again.");
            }
            info.Paragraphs.Add(reachedSummerEnd
                ? "To be continued in Season IV: Autumn Harvest (Days 71-95) — smoking meat, insulating the cabins, and preparing for the second winter."
                : "Next in the campaign: Season III (High Summer, Days 46-70) and Season IV (Autumn Harvest, Days 71-95).");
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


            // Day 36: Late Spring Garden Planting
            list.Add(new StoryBeatDef
            {
                Id = "spring_garden_seed",
                Day = 36,
                Act = 4,
                Title = "First Furrows",
                Speaker = "Clara Mercer",
                DefaultBody = "The last frost is finally out of the south slope. Clara sets a rusted biscuit tin of heirloom bean, turnip, and squash seed on the stump beside the fence. Milo has already staked out a corner for pumpkins. 'If we turn the beds right this week,' Clara says, 'we won't be living off salt pork by July.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "plant_together",
                        Label = "Build raised beds as a family",
                        Hint = "-2 wood, +4 food, +5 bond, +6 morale",
                        RequireWood = 2,
                        WoodDelta = -2,
                        FoodDelta = 4,
                        BondDelta = 5,
                        MoraleDelta = 6,
                        ChildMoraleDelta = 5,
                        SetFlag = "spring_planted_garden",
                        OutcomeText = "David frames cedar borders while Clara and Milo press seed into dark, thawed loam. Wild onions along the sod edge fill tonight's stew pot."
                    },
                    new StoryOptionDef
                    {
                        Id = "plant_fast",
                        Label = "Sow quick-turnip rows & save timber",
                        Hint = "Free, +4 food, +3 morale",
                        FoodDelta = 4,
                        MoraleDelta = 3,
                        SetFlag = "spring_planted_garden",
                        OutcomeText = "No fancy framing, just straight hand-dug furrows along the sunny palisade. The work finishes before dusk and leaves the woodpile untouched."
                    },
                    new StoryOptionDef
                    {
                        Id = "share_seed_harlan",
                        Label = "Hold half back for valley barter",
                        Hint = "+3 food, +3 wood, +3 morale",
                        FoodDelta = 3,
                        WoodDelta = 3,
                        MoraleDelta = 3,
                        SetFlag = "spring_seed_reserve",
                        OutcomeText = "You plant a modest patch and seal a dry Mason jar of heirloom beans in the pantry—valley growers pay well for mountain-hardy seed."
                    }
                }
            });

            // Day 39: Mercer Family Beat - Milo's Schoolbook
            list.Add(new StoryBeatDef
            {
                Id = "spring_milo_lessons",
                Day = 39,
                Act = 4,
                Title = "The Schoolbook in the Glovebox",
                Speaker = "Milo Mercer",
                DefaultBody = "With the ridge road dry enough to hike, David salvages the last crate from the dead pickup—including Milo's water-stained fifth-grade reader and a brass pocket compass. At supper Milo traces the swollen pages and looks up. 'Are we going back to town when the truck's fixed, or is this home now?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "clara_evening_lessons",
                        Label = "Start evening lessons by the lantern",
                        Hint = "+6 bond, +5 morale, Milo +6 morale",
                        BondDelta = 6,
                        MoraleDelta = 5,
                        ChildMoraleDelta = 6,
                        SetFlag = "milo_lessons",
                        OutcomeText = "Clara clears the end of the trestle table for thirty minutes of reading and fractions each evening. The cabin sounds less like a shelter and more like a household."
                    },
                    new StoryOptionDef
                    {
                        Id = "david_compass_craft",
                        Label = "Teach him compass & timber craft",
                        Hint = "+3 wood, +4 bond, Milo +5 morale",
                        WoodDelta = 3,
                        BondDelta = 4,
                        MoraleDelta = 3,
                        ChildMoraleDelta = 5,
                        SetFlag = "milo_woodsman",
                        OutcomeText = "David walks Milo along the ridge line, showing him how to shoot a bearing and spot dry standing deadfall. Milo carries the brass compass everywhere."
                    },
                    new StoryOptionDef
                    {
                        Id = "promise_valley_trip",
                        Label = "Promise a valley trip once summer opens",
                        Hint = "+2 food, +4 morale, +3 bond",
                        FoodDelta = 2,
                        MoraleDelta = 4,
                        BondDelta = 3,
                        SetFlag = "promised_town_visit",
                        OutcomeText = "You tell him the truth—when the summer pass is clear, you'll drive down together and decide as a family. Two forgotten tins of peaches from the cab sweeten supper."
                    }
                }
            });

            // Day 42: Rebuilding - Old Sawyers' Shed
            list.Add(new StoryBeatDef
            {
                Id = "spring_mill_parts",
                Day = 42,
                Act = 4,
                Title = "The Sawyers' Shed",
                Speaker = "David Mercer",
                DefaultBody = "Retreating snow beyond the timber yard uncovers a half-collapsed sawyers' shed. Beneath the rotted rafters lie straight sheets of corrugated roof iron, two good crosscut blades, and planks long enough to mend the creek footbridge.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "haul_iron_and_blades",
                        Label = "Haul the roof iron and saw blades",
                        Hint = "+6 wood, +4 morale, +3 bond",
                        WoodDelta = 6,
                        MoraleDelta = 4,
                        BondDelta = 3,
                        SetFlag = "salvaged_mill_iron",
                        OutcomeText = "A muddy afternoon of hauling stacks straight iron and seasoned lumber beside the workshop. Your axes and saws will hold an edge through summer."
                    },
                    new StoryOptionDef
                    {
                        Id = "rig_creek_bridge",
                        Label = "Shore up the creek footbridge",
                        Hint = "-2 wood, +6 food, +4 morale",
                        RequireWood = 2,
                        WoodDelta = -2,
                        FoodDelta = 6,
                        MoraleDelta = 4,
                        SetFlag = "creek_bridge_mended",
                        OutcomeText = "With solid stringers pinned across the high-water stones, the far bank opens up—wild greens, dry morels, and deeper trout pools are ten minutes from the gate."
                    },
                    new StoryOptionDef
                    {
                        Id = "rest_and_mend_tools",
                        Label = "Oil boots and mend everyone's gear",
                        Hint = "All +10 HP, +2 wood, +4 morale",
                        AllHealthDelta = 10,
                        WoodDelta = 2,
                        MoraleDelta = 4,
                        OutcomeText = "You skip the heavy haul, dry out the bedding in the sun, and put a clean bevel on every blade in camp. Blisters and aching backs finally ease."
                    }
                }
            });

            // Day 45: Late Spring Finale & Outside Contact
            list.Add(new StoryBeatDef
            {
                Id = "spring_valley_post",
                Day = 45,
                Act = 4,
                Title = "Word from the Valley",
                Speaker = "Harlan",
                DefaultBody = "Harlan's battered pickup rattles up to the palisade in warm late-May sun. He hands over a bundle of valley newspapers and taps his weather radio. 'Forest Service says it's shaping up for a hot, dry summer on the ridge. Road crews and hikers'll be up the pass by June. What do you want me telling folks down in town about Ironwood Camp?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "open_waystation",
                        Label = "Tell them Ironwood is open to trade",
                        Hint = "+5 food, +4 wood, +5 bond, +5 morale",
                        FoodDelta = 5,
                        WoodDelta = 4,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        SetFlag = "valley_trade_open",
                        OutcomeText = "Harlan grins and chalks 'Mercer Camp — Open' on his dashboard clipboard. He leaves a crate of summer staples on credit; the pass won't be lonely this season."
                    },
                    new StoryOptionDef
                    {
                        Id = "quiet_homestead",
                        Label = "Keep it quiet—send salt and gauze",
                        Hint = "All +12 HP, +4 food, +4 bond",
                        AllHealthDelta = 12,
                        FoodDelta = 4,
                        BondDelta = 4,
                        MoraleDelta = 3,
                        SetFlag = "quiet_homestead",
                        OutcomeText = "You'd rather earn the valley's trust on your own terms. Harlan nods, trades you salt and fresh bandages, and promises to keep your quiet."
                    },
                    new StoryOptionDef
                    {
                        Id = "ask_about_truck",
                        Label = "Trade cedar for pickup gasket & belts",
                        Hint = "-3 wood, +6 food, +6 morale, +4 bond",
                        RequireWood = 3,
                        WoodDelta = -3,
                        FoodDelta = 6,
                        MoraleDelta = 6,
                        BondDelta = 4,
                        SetFlag = "truck_parts_ordered",
                        OutcomeText = "Harlan stacks seasoned cedar in his pickup bed and promises salvage belts, hoses, and a head gasket on his June run. Getting the truck rolling feels real now."
                    }
                }
            });

            return list;
        }
    }

    /// <summary>Authored Season III (High Summer, Days 46-70) chapters, story beats, and vignettes.</summary>
    public static class SummerStoryCatalog
    {
        public static readonly ChapterDef Chapter5 = new ChapterDef
        {
            Act = 5,
            StartDay = SeasonCalendar.SummerStartDay,
            Title = "Season III: High Summer",
            Subtitle = "Days 46-57  -  The Open Pass",
            Body = "June bakes the mud ruts into pale dust and opens Ironwood Pass all the way to the valley floor. Wild strawberries rim the palisade, creek trout rise in the pools, and hikers begin passing the gate—yet high mountain summers run dry fast, and every afternoon glare reminds you how much work lies ahead before autumn."
        };

        public static readonly ChapterDef Chapter6 = new ChapterDef
        {
            Act = 6,
            StartDay = 58,
            Title = "Chapter 6: Dry Lightning",
            Subtitle = "Days 58-70  -  Smoke on Ironwood Ridge",
            Body = "Weeks without rain turn the upper pines brittle as kindling. When dry lightning walks the west ridge after dusk, an orange haze settles into the clearing. Between ash, heat, and the road back to town, this stretch will decide what Ironwood Camp becomes."
        };

        static readonly List<StoryBeatDef> Beats = BuildBeats();

        static readonly string[] Vignettes =
        {
            "Cicadas hum steadily in the sun-warmed pines while heat shimmers off the split-cedar roofs.",
            "Wild blackberries along the lower creek bend are already darkening under the July sun.",
            "Dust hangs golden over the pass road long after a distant valley pickup grinds past the ridge.",
            "Dragonflies dart over the clear gravel pools below the fishing weir all afternoon.",
            "The bunkhouse shutters stay hooked wide open until twilight to catch the cool down-valley breeze.",
            "Resin smells sharp and sweet in the timber yard; stacked birch seasons twice as fast in this heat.",
            "Milo rinses his sunburned wrists in the rain barrel before carrying a bucket out to the bean rows.",
            "A thin veil of woodsmoke from somewhere west of the pass turns the sunset deep copper.",
            "Crickets take over the clearing the moment the sun drops behind the lookout tower.",
            "The garden squash vines have spilled right over the cedar framing into the clover.",
            "Dry pine needles crunch underfoot along the palisade—not a patch of spring mud left anywhere.",
            "Even at ten o'clock, the mountain air holds the warmth of the afternoon sun."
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
            if (state.Day == SeasonCalendar.SummerStartDay)
            {
                return "June sun bakes the mud ruts dry; the pass road stands open and the timber yard smells of warm cedar.";
            }
            if (state.Day == SeasonCalendar.SummerEndDay)
            {
                return "The first yellow birch leaves drift across the clearing—summer is spent and autumn stands at the gate.";
            }
            bool miloAlive = StoryCatalog.IsNamedSurvivorAlive(state, "Milo");
            bool hasWeir = state.HasBuilding(BuildingId.FishingWeir);
            bool hasWell = state.HasBuilding(BuildingId.WellAndBarrel);
            int start = Math.Abs(state.Seed * 23 + state.Day * 13) % Vignettes.Length;
            for (int step = 0; step < Vignettes.Length; step++)
            {
                string cand = Vignettes[(start + step) % Vignettes.Length];
                if (!miloAlive && cand.IndexOf("Milo", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!hasWeir && cand.IndexOf("fishing weir", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!hasWell && cand.IndexOf("rain barrel", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                return cand;
            }
            return Vignettes[0];
        }

        static List<StoryBeatDef> BuildBeats()
        {
            var list = new List<StoryBeatDef>();

            // Day 46: Summer opening
            list.Add(new StoryBeatDef
            {
                Id = "summer_road_opens",
                Day = 46,
                Act = 5,
                Title = "June on Ironwood Pass",
                Speaker = "David Mercer",
                DefaultBody = "By nine in the morning the sun is already hot on the palisade posts. The winter snowbanks are gone even from the north eaves, the creek runs low and clear, and the pass road is dry all the way down to the highway. David leans on the gatepost and looks over the yard. 'We've got twenty-five days of long light. Where do we put our backs first?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "summer_creek_traps",
                        Label = "Work the creek pools & berry thickets",
                        Hint = "+6 food, +4 morale, +3 bond",
                        FoodDelta = 6,
                        MoraleDelta = 4,
                        BondDelta = 3,
                        SetFlag = "summer_fished_early",
                        OutcomeText = "Cold mountain water and bright sun make good work—by dusk the drying racks hold split trout and two pails of wild strawberries."
                    },
                    new StoryOptionDef
                    {
                        Id = "summer_season_timber",
                        Label = "Fell and stack dry summer timber",
                        Hint = "+6 wood, +4 morale, +2 bond",
                        WoodDelta = 6,
                        MoraleDelta = 4,
                        BondDelta = 2,
                        SetFlag = "summer_timber_stacked",
                        OutcomeText = "David drops two beetle-killed pines clear of the fence and stacks crisp, seasoned rounds that will build fast or burn clean next winter."
                    },
                    new StoryOptionDef
                    {
                        Id = "summer_check_pickup",
                        Label = "Haul tools down to inspect the pickup",
                        Hint = "+3 wood, +3 food, +5 bond",
                        WoodDelta = 3,
                        FoodDelta = 3,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        SetFlag = "truck_inspected",
                        OutcomeText = "David and Clara pull the cracked radiator hose and make a clean parts list. The engine block isn't cracked—with salvage belts and a gasket, she'll turn over."
                    }
                }
            });

            // Day 49: Thru-hikers at the gate
            list.Add(new StoryBeatDef
            {
                Id = "summer_hikers",
                Day = 49,
                Act = 5,
                Title = "Three Packs at the Gate",
                Speaker = "Trail Hiker",
                DefaultBody = "Three dusty ridge hikers pause outside the palisade around noon, canteens rattling empty. Their leader wipes sweat off his brow. 'Upper spring's already down to a trickle. We've got trail maps, spare medical tape, and dehydrated rations if you've got shade and cold water to spare.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "hikers_water_supper",
                        Label = "Fill their bottles & share porch shade",
                        Hint = "+5 food, +5 bond, +5 morale",
                        FoodDelta = 5,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        SetFlag = "hikers_welcomed",
                        OutcomeText = "Clara cools their blisters and refills every canteen from the well. They leave a stack of sealed trail pouches and mark two hidden berry benches on David's map."
                    },
                    new StoryOptionDef
                    {
                        Id = "hikers_trade_meds",
                        Label = "Trade water for medical tape & gauze",
                        Hint = "All +12 HP, +3 food, +3 morale",
                        AllHealthDelta = 12,
                        FoodDelta = 3,
                        MoraleDelta = 3,
                        BondDelta = 2,
                        OutcomeText = "A brisk, fair trade at the gate. Clara restocks the infirmary tin with sterile pads and moleskin before the hikers shoulder their packs."
                    },
                    new StoryOptionDef
                    {
                        Id = "hikers_point_valley",
                        Label = "Point them to the lower county spring",
                        Hint = "+2 wood, keep camp private",
                        WoodDelta = 2,
                        BondDelta = -1,
                        OutcomeText = "You keep the gate shut and give them clear directions down to the creek ford. They nod, leave a spare length of paracord on the post, and move on."
                    }
                }
            });

            // Day 53: Mercer family beat - Milo's swimming hole
            list.Add(new StoryBeatDef
            {
                Id = "summer_milo_creek",
                Day = 53,
                Act = 5,
                Title = "The Swimming Hole",
                Speaker = "Milo Mercer",
                DefaultBody = "July heat presses heavy on the timber yard by two o'clock. Milo wipes sawdust off his forehead and tugs Clara's sleeve. 'The gravel pool below the bend is waist-deep and freezing cold. Can we take two hours off—just once—like a real summer?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "family_swim_afternoon",
                        Label = "Take the afternoon by the creek together",
                        Hint = "All +10 HP, +6 bond, +7 morale",
                        AllHealthDelta = 10,
                        BondDelta = 6,
                        MoraleDelta = 7,
                        ChildMoraleDelta = 8,
                        SetFlag = "summer_creek_day",
                        OutcomeText = "No axes, no lists—just cold creek water, flat skipping stones, and Milo laughing loud enough to scatter the jays. Everyone sleeps deeply that night."
                    },
                    new StoryOptionDef
                    {
                        Id = "teach_milo_trotline",
                        Label = "Cool off while David teaches trotlines",
                        Hint = "+5 food, +5 bond, Milo +5 morale",
                        FoodDelta = 5,
                        BondDelta = 5,
                        MoraleDelta = 4,
                        ChildMoraleDelta = 5,
                        OutcomeText = "Milo splashes in the shallows while David shows him how to anchor a cedar trotline in the eddy. They haul back three fat brook trout for supper."
                    },
                    new StoryOptionDef
                    {
                        Id = "stay_on_chores",
                        Label = "Keep on chores while the light holds",
                        Hint = "+4 wood, +3 food, Milo -5 morale",
                        WoodDelta = 4,
                        FoodDelta = 3,
                        ChildMoraleDelta = -5,
                        BondDelta = -2,
                        OutcomeText = "The woodpile grows and the beans get weeded, though Milo drags his bucket in quiet disappointment all evening."
                    }
                }
            });

            // Day 58: Chapter 6 - Wildfire smoke over Pine Ridge
            list.Add(new StoryBeatDef
            {
                Id = "summer_dry_creek",
                Day = 55,
                Act = 5,
                Title = "Low Water at the Bend",
                Speaker = "Clara Mercer",
                DefaultBody = "Two weeks without a real rain have dropped Ironwood Creek to a thin silver thread over warm gravel. Along the shaded north cut, wild blackberries hang heavy and dark, while downstream a dry beaver dam has left clean cedar poles stranded on the bank. Clara sets two tin buckets on the porch rail. 'We can use the dry spell while it lasts, or keep everyone resting in the shade.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "pick_blackberries",
                        Label = "Pick the north-cut blackberries",
                        Hint = "+5 food, +3 morale",
                        FoodDelta = 5,
                        MoraleDelta = 3,
                        SetFlag = "summer_berry_harvest",
                        OutcomeText = "Everyone comes back at dusk with purple-stained fingers and two brimming buckets of wild blackberries for jam and supper."
                    },
                    new StoryOptionDef
                    {
                        Id = "haul_stranded_cedar",
                        Label = "Haul the stranded cedar poles",
                        Hint = "+5 wood, +2 morale",
                        WoodDelta = 5,
                        MoraleDelta = 2,
                        OutcomeText = "You drag half a dozen sun-dried cedar poles off the gravel bar before the afternoon glare peaks—ready for framing or autumn firewood."
                    },
                    new StoryOptionDef
                    {
                        Id = "shade_rest_afternoon",
                        Label = "Keep the camp in the shade and save water",
                        Hint = "+4 bond, +5 morale, eases heat",
                        BondDelta = 4,
                        MoraleDelta = 5,
                        OutcomeText = "You soak bandanas in cold spring water, prop the bunkhouse shutters wide, and let the worst of the July heat pass without burning anyone out."
                    }
                }
            });

            list.Add(new StoryBeatDef
            {
                Id = "summer_smoke_ridge",
                Day = 58,
                Act = 6,
                Title = "Smoke Over Pine Ridge",
                Speaker = "Clara Mercer",
                DefaultBody = "Dry lightning cracked along the west crest before dawn. By mid-morning a copper plume rises two ridges over and fine gray ash drifts onto the porch rail. The wind is blowing parallel to Ironwood Pass—not straight at camp yet, but close enough to smell pitch burning.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "cut_firebreak",
                        Label = "Clear brush & soak the cabin roofs",
                        Hint = "-2 wood, +5 bond, +5 morale, firebreak cut",
                        RequireWood = 2,
                        WoodDelta = -2,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        SetFlag = "firebreak_cut",
                        OutcomeText = "Sweating through the haze, you rake dry needles back twenty feet from the palisade and haul bucket after bucket up to wet the cedar shakes."
                    },
                    new StoryOptionDef
                    {
                        Id = "radio_forest_service",
                        Label = "Climb the lookout to radio Forestry",
                        Hint = "+5 bond, +4 morale, +3 food",
                        BondDelta = 5,
                        MoraleDelta = 4,
                        FoodDelta = 3,
                        SetFlag = "called_ranger_fire",
                        OutcomeText = "From the tower, David gives the dispatcher a clean compass bearing on the smoke column. They promise a ridge crew by week's end and confirm the pass road stays open."
                    },
                    new StoryOptionDef
                    {
                        Id = "pack_evac_crates",
                        Label = "Pack go-bags & secure the larder",
                        Hint = "+4 food, +2 wood, +2 morale",
                        FoodDelta = 4,
                        WoodDelta = 2,
                        MoraleDelta = 2,
                        OutcomeText = "Clara sorts dry rations, blankets, and the camp ledger into tight crates by the gate so if the wind shifts, nobody hesitates."
                    }
                }
            });

            // Day 61: Forest Service Hotshot Crew
            list.Add(new StoryBeatDef
            {
                Id = "summer_forest_crew",
                Day = 61,
                Act = 6,
                Title = "The Hotshot Crew",
                Speaker = "Crew Boss",
                DefaultBody = "Four soot-streaked Forest Service firefighters tramp down to the gate at dusk, Pulaskis slung over their shoulders. Their crew boss squints through the haze. 'Line's holding on the west saddle, but our water truck threw a belt down-valley. Got bunks and a hot pot for four tired backs? We've got chainsaws and spare fuel.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "host_fire_crew",
                        Label = "Feed them & open the spare bunkhouse",
                        Hint = "-3 food, +9 wood, +6 bond, +6 morale",
                        RequireFood = 3,
                        FoodDelta = -3,
                        WoodDelta = 9,
                        BondDelta = 6,
                        MoraleDelta = 6,
                        SetFlag = "helped_fire_crew",
                        OutcomeText = "Clara ladles out stew while they collapse on the bunks. Before hiking back up at dawn, they buck and stack a mountain of deadfall pine outside your fence in twenty minutes flat."
                    },
                    new StoryOptionDef
                    {
                        Id = "share_water_coffee",
                        Label = "Fill canteens & share coffee at the gate",
                        Hint = "+4 wood, +4 morale, +3 bond",
                        WoodDelta = 4,
                        MoraleDelta = 4,
                        BondDelta = 3,
                        OutcomeText = "They don't stay the night, but hot coffee and cold well water earn a grateful salute—and two crewmen fell a leaning snag near your timber yard on their way out."
                    },
                    new StoryOptionDef
                    {
                        Id = "trade_wood_mres",
                        Label = "Trade stacked cordwood for MRE cases",
                        Hint = "-3 wood, +6 food, +3 morale",
                        RequireWood = 3,
                        WoodDelta = -3,
                        FoodDelta = 6,
                        MoraleDelta = 3,
                        OutcomeText = "They need dry kindling for their spike camp and have more ration packs than water. Both sides walk away lighter where it counts."
                    }
                }
            });

            // Day 64: Turning the Key (Pickup Truck payoff)
            list.Add(new StoryBeatDef
            {
                Id = "summer_truck_turn",
                Day = 64,
                Act = 6,
                Title = "Turning the Key",
                Speaker = "David Mercer",
                DefaultBody = "After weeks of evening wrenching with Harlan's salvage gasket and belts, David wipes oil from his hands and drops the pickup's hood. Milo stands on the running board holding his breath. When David turns the ignition, the old six-cylinder coughs twice, catches, and settles into a steady, rattling idle.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "truck_valley_run",
                        Label = "Drive down-valley for bulk supplies",
                        Hint = "+7 food, +5 morale, +5 bond",
                        FoodDelta = 7,
                        MoraleDelta = 5,
                        BondDelta = 5,
                        SetFlag = "truck_running",
                        OutcomeText = "The first trip down Ironwood Pass feels unreal—clean gravel, a real hardware counter, and a pickup bed loaded with flour, salt, and canned tomatoes before dusk."
                    },
                    new StoryOptionDef
                    {
                        Id = "truck_camp_rig",
                        Label = "Keep it fueled at camp & haul ridge timber",
                        Hint = "+7 wood, +4 morale, +5 bond",
                        WoodDelta = 7,
                        MoraleDelta = 4,
                        BondDelta = 5,
                        SetFlag = "truck_running",
                        OutcomeText = "David uses the truck bed to haul seasoned windfall straight off the upper ridge, filling the woodyard in one afternoon with a working rig parked by the gate."
                    },
                    new StoryOptionDef
                    {
                        Id = "truck_wire_cabin",
                        Label = "Rig the spare alternator for cabin lamps",
                        Hint = "+4 food, +6 morale, +5 warmth",
                        FoodDelta = 4,
                        MoraleDelta = 6,
                        WarmthDelta = 5,
                        BondDelta = 4,
                        SetFlag = "truck_running",
                        OutcomeText = "Along with a quick supply run, David rigs a clean 12-volt work lamp over Clara's table. Milo reads his schoolbook without squinting at smoke."
                    }
                }
            });

            // Day 67: August Cloudburst
            list.Add(new StoryBeatDef
            {
                Id = "summer_thunderstorm",
                Day = 67,
                Act = 6,
                Title = "August Cloudburst",
                Speaker = "Clara Mercer",
                DefaultBody = "Late afternoon turns bruised purple over the lookout tower. Thunder rolls across the pass and the sky breaks open in a cold, driving cloudburst that washes the wildfire ash straight out of the pines and turns the dry creek roaring white.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "catch_rain_porch",
                        Label = "Fill every barrel & breathe clean air",
                        Hint = "All +12 HP, +6 morale, +5 bond",
                        AllHealthDelta = 12,
                        MoraleDelta = 6,
                        BondDelta = 5,
                        SetFlag = "rain_washed_smoke",
                        OutcomeText = "Every tub and cistern brims with cold rain. You stand under the porch eave listening to the ridge fire die under the downpour, lungs clean for the first time in two weeks."
                    },
                    new StoryOptionDef
                    {
                        Id = "save_garden_rows",
                        Label = "Trench the garden against washout",
                        Hint = "+6 food, +4 morale, +3 bond",
                        FoodDelta = 6,
                        MoraleDelta = 4,
                        BondDelta = 3,
                        OutcomeText = "Soaked to the knees, you divert the runoff around the squash and bean rows and harvest a bumper basket of rain-plumped turnips."
                    },
                    new StoryOptionDef
                    {
                        Id = "haul_storm_pine",
                        Label = "Drag in wind-felled pine once it clears",
                        Hint = "+7 wood, +3 morale",
                        WoodDelta = 7,
                        MoraleDelta = 3,
                        OutcomeText = "When the thunder rolls east, fresh-dropped cedar limbs line the fence road. You buck and stack them dry under the smokehouse overhang."
                    }
                }
            });

            // Day 70: Summer Finale - The Long Table
            list.Add(new StoryBeatDef
            {
                Id = "summer_harvest_table",
                Day = 70,
                Act = 6,
                Title = "The Long Table",
                Speaker = "Clara Mercer",
                DefaultBody = "Late August twilight settles cool and clear across Ironwood Camp. Yellow birch leaves drift onto the outdoor trestle table beside bowls of garden squash, smoked trout, and warm skillet bread. The road down-valley is open, the ridge is green again, and autumn frost is only weeks away. David looks around the table. 'How do we meet the fall?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "autumn_plan_stay",
                        Label = "Pack the smokehouse for a second winter",
                        Hint = "+6 food, +5 bond, +5 morale",
                        FoodDelta = 6,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        SetFlag = "autumn_plan_stay",
                        OutcomeText = "No more scrambling like last November. You'll cure meat, cellar the squash, and meet the second winter as people who belong on this ridge."
                    },
                    new StoryOptionDef
                    {
                        Id = "autumn_plan_build",
                        Label = "Fortify the cabins & stock the workshop",
                        Hint = "+6 wood, +5 bond, +5 morale",
                        WoodDelta = 6,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        SetFlag = "autumn_plan_build",
                        OutcomeText = "Timber, chinking, and dry rafters first. By the time the first snow falls, Ironwood Camp will stand like it was built for fifty years."
                    },
                    new StoryOptionDef
                    {
                        Id = "autumn_plan_trade",
                        Label = "Build an autumn trade pact with the valley",
                        Hint = "+4 food, +4 wood, +6 bond, +5 morale",
                        FoodDelta = 4,
                        WoodDelta = 4,
                        BondDelta = 6,
                        MoraleDelta = 5,
                        SetFlag = "autumn_plan_trade",
                        OutcomeText = "Between Harlan's truck, the road crews, and your own running pickup, Ironwood Pass won't face the next snow alone."
                    }
                }
            });

            return list;
        }
    }

    /// <summary>Authored Season IV (Autumn Harvest & First Frost, Days 71-95) chapters, story beats, vignettes, and real campaign epilogue.</summary>
    public static class AutumnStoryCatalog
    {
        public static readonly ChapterDef Chapter7 = new ChapterDef
        {
            Act = 7,
            StartDay = 71,
            Title = "Chapter 7: The Turning Leaves",
            Subtitle = "Harvest & Smoke",
            Body = "September arrives crisp and clear on Ironwood Pass. Birch leaves turn gold along the creek, late squash and root crops sit ready to harvest along the clearing, and every jar put up now is a winter night you won't have to fear."
        };

        public static readonly ChapterDef Chapter8 = new ChapterDef
        {
            Act = 8,
            StartDay = 86,
            Title = "Chapter 8: First Frost",
            Subtitle = "Before the Pass Closes",
            Body = "White rime coats the porch rail at dawn and early snow dusts the high granite. Ten days remain before the county locks the upper gate for winter—and you must decide whether Ironwood Camp is home for good, or a shelter you finally leave behind."
        };

        static readonly string[] Vignettes =
        {
            "Yellow larch needles drift down across the clearing like quiet sparks whenever the morning breeze shifts.",
            "Apple-wood smoke curls from the smokehouse chimney, sweet and dry over the cooling yard.",
            "A bull elk bugles once on the north bench at dawn, clear as a brass horn through the frost.",
            "By five o'clock the ridge shadow reaches the porch step; the days are visibly drawing in.",
            "Rows of cured trout and braided garlic hang under the cabin rafters, smelling of salt and pine.",
            "Thin ice rims the rain barrel before sunrise, cracking clean when David dips the tin bucket.",
            "Milo presses three crimson maple leaves inside the back cover of the camp ledger.",
            "Canada geese beat south in a ragged wedge high above the lookout tower.",
            "The woodpile now stands shoulder-high along the west palisade, split tight and bark-up against rain.",
            "Breath hangs white in the doorway again at dusk—not cruel like January, just a steady reminder of what is coming."
        };

        public static readonly IReadOnlyList<StoryBeatDef> Beats = BuildBeats();

        public static StoryBeatDef BeatForDay(GameState state, int day)
        {
            for (int i = 0; i < Beats.Count; i++)
            {
                if (Beats[i].Day == day && (state == null || Beats[i].Matches(state)))
                    return Beats[i];
            }
            return null;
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
            if (state == null) return Vignettes[0];
            if (state.Day == SeasonCalendar.AutumnStartDay)
            {
                return "Crisp September air rolls down from the summit—the birches along Ironwood Creek have begun to turn gold.";
            }
            if (state.Day == 86)
            {
                return "The first hard frost whitens the porch planks at sunrise, and the high peaks wear a fresh dusting of snow.";
            }
            if (state.Day == SeasonCalendar.AutumnEndDay)
            {
                return "Grey snow-clouds bank over Ironwood Peak as the county prepares to close the upper pass for winter.";
            }
            bool miloAlive = StoryCatalog.IsNamedSurvivorAlive(state, "Milo");
            bool hasWell = state.HasBuilding(BuildingId.WellAndBarrel);
            int start = Math.Abs(state.Seed * 23 + state.Day * 13) % Vignettes.Length;
            for (int step = 0; step < Vignettes.Length; step++)
            {
                string cand = Vignettes[(start + step) % Vignettes.Length];
                if (!miloAlive && cand.IndexOf("Milo", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!hasWell && cand.IndexOf("rain barrel", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                return cand;
            }
            return Vignettes[0];
        }

        public static string FormatStoresPhrase(int food, int wood)
        {
            if (food > 0 && wood > 0) return food + " food and " + wood + " wood";
            if (food > 0) return food + " food and a bare woodpile";
            if (wood > 0) return wood + " wood and a bare larder";
            return "almost nothing left in the larder or woodpile";
        }

        public static bool HasWorkingRadio(GameState state)
        {
            if (state == null) return false;
            if (state.HasFlag("exp_ranger_radio")) return true;
            if (state.HasFlag("radio_stripped")) return false;
            return state.HasFlag("radio_repaired") || state.HasFlag("radio_milo");
        }

        public static SpringEpilogueInfo BuildCampaignEpilogue(GameState state)
        {
            var info = new SpringEpilogueInfo();
            EndingId endId = (state != null && state.Ending != EndingId.None)
                ? state.Ending
                : (state != null ? StoryCatalog.EvaluateEnding(state) : EndingId.HomeTogether);
            EndingDef eDef = StoryCatalog.FindEnding(endId);
            info.Title = eDef.Title;

            int day = state != null ? state.Day : SeasonCalendar.AutumnEndDay;
            string fateTag = "A Full Year on Ironwood Pass (Days 1-" + day + ")";
            if (state != null && state.HasFlag("autumn_waystation_pact"))
            {
                fateTag = "Ironwood Winter Waystation  •  Days 1-" + day;
            }
            else if (state != null && state.HasFlag("autumn_stayed_ironwood"))
            {
                fateTag = "Ironwood Homestead  •  Days 1-" + day;
            }
            else if (state != null && state.HasFlag("autumn_wintered_valley"))
            {
                fateTag = "Down-Valley for Winter, Back in Spring  •  Days 1-" + day;
            }
            info.Subtitle = fateTag;

            string diffLabel = (state != null && state.Difficulty == DifficultyMode.Story) ? "Story" : "Ironwood";
            if (state != null && state.WinterEnding != EndingId.None && state.WinterEnding != endId)
            {
                info.WinterMilestone = "Winter: " + StoryCatalog.FindEnding(state.WinterEnding).Title + "  •  " + diffLabel;
            }
            else
            {
                info.WinterMilestone = "All Four Seasons  •  " + diffLabel;
            }

            int living = state != null ? state.LivingCount() : 0;
            int built = BuildingCatalog.BuiltCount(state);
            int tools = (state != null && state.CraftedTools != null) ? state.CraftedTools.Count : 0;
            int food = state != null ? state.Food : 0;
            int wood = state != null ? state.Wood : 0;

            string campDesc;
            if (built >= 4)
            {
                campDesc = "in a camp rebuilt from bare timber.";
            }
            else if (built >= 1)
            {
                campDesc = "in a camp mended and expanded over the year.";
            }
            else
            {
                campDesc = "in the old timber camp they held through every season.";
            }

            var clauses = new List<string>();
            if (built > 0)
            {
                clauses.Add(built + (built == 1 ? " structure raised" : " structures raised"));
            }
            if (tools > 0)
            {
                clauses.Add(tools + " workshop " + (tools == 1 ? "tool forged" : "tools forged"));
            }
            string storesPhrase = FormatStoresPhrase(food, wood);
            if (food > 0 || wood > 0)
            {
                clauses.Add(storesPhrase + " laid up");
            }
            else
            {
                clauses.Add(storesPhrase);
            }

            string joinedClauses;
            if (clauses.Count == 3)
            {
                joinedClauses = clauses[0] + ", " + clauses[1] + ", and " + clauses[2];
            }
            else if (clauses.Count == 2)
            {
                joinedClauses = clauses[0] + " and " + clauses[1];
            }
            else
            {
                joinedClauses = clauses[0];
            }

            string closingTone;
            if (endId == EndingId.EmptyChair)
            {
                closingTone = "the second winter arrives quieter than the first, with an empty seat beside the stove.";
            }
            else if (endId == EndingId.HardBargain)
            {
                closingTone = "the camp is braced for the snow, though the year's hard bargains still sit heavy at the table.";
            }
            else if (endId == EndingId.TheOpenDoor)
            {
                closingTone = "the second winter holds none of the blind terror of the first, and the table is wider for the neighbors you brought through.";
            }
            else if ((built == 0 && tools == 0) || (food < 10 && wood < 10))
            {
                closingTone = "the camp still faces the second winter on grit and stubbornness more than timber.";
            }
            else
            {
                closingTone = "the second winter holds none of the blind terror of the first.";
            }

            info.Paragraphs.Add(
                "Four seasons after the truck threw a rod below Ironwood Pass, " +
                living + " " + (living == 1 ? "survivor stands" : "survivors stand") + " " + campDesc +
                " With " + joinedClauses + ", " + closingTone
            );

            bool hasRadio = HasWorkingRadio(state);
            bool hasSmokehouse = state != null && state.HasBuilding(BuildingId.Smokehouse);
            bool hasRootCellar = state != null && state.HasBuilding(BuildingId.RootCellar);
            bool wellStocked = food >= 15;
            bool davidAlive = StoryCatalog.IsNamedSurvivorAlive(state, "David");
            bool claraAlive = StoryCatalog.IsNamedSurvivorAlive(state, "Clara");
            bool miloAlive = StoryCatalog.IsNamedSurvivorAlive(state, "Milo");

            if (state != null && state.HasFlag("autumn_waystation_pact"))
            {
                string prepClause;
                if (hasRadio && hasSmokehouse && wellStocked)
                {
                    prepClause = "Between the forestry radio and a stocked smokehouse, ";
                }
                else if (hasRadio && hasRootCellar && wellStocked)
                {
                    prepClause = "Between the forestry radio and a stocked root cellar, ";
                }
                else if (hasRadio)
                {
                    prepClause = "With the forestry radio tuned to the county band and a warm hearth inside, ";
                }
                else if (hasSmokehouse && wellStocked)
                {
                    prepClause = "With a stocked smokehouse and a warm hearth inside, ";
                }
                else if (hasRootCellar && wellStocked)
                {
                    prepClause = "With a stocked root cellar and a warm hearth inside, ";
                }
                else
                {
                    prepClause = "With the lookout lantern burning and a warm hearth inside, ";
                }
                info.Paragraphs.Add(
                    "When the first November snow closes the switchbacks, the lantern on the lookout tower stays lit. " +
                    prepClause + "Ironwood Camp stands open as the pass's winter waystation—so no other stranded family has to face the cold alone."
                );
            }
            else if (state != null && state.HasFlag("autumn_wintered_valley"))
            {
                string lockClause = hasRootCellar ? "bolt the root cellar" : "latch the larder door";
                string familyLine;
                if (davidAlive && claraAlive && miloAlive)
                {
                    familyLine = "Milo gets a warm schoolroom for the winter, Clara gets dry floors, and the deeds in David's coat pocket guarantee you'll be back when the snow melts.";
                }
                else if (miloAlive)
                {
                    familyLine = "Milo gets a warm schoolroom for the winter, and the camp deeds stay tucked safe in a coat pocket until the spring thaw opens the road.";
                }
                else if (davidAlive && claraAlive)
                {
                    familyLine = "David and Clara trade the ridge for dry valley floors, keeping the camp deeds tucked safe until the spring thaw opens the road.";
                }
                else
                {
                    familyLine = "You trade the ridge for dry valley floors, keeping the camp deeds tucked safe until the spring thaw opens the road.";
                }
                info.Paragraphs.Add(
                    "You shutter the cabins tight, " + lockClause + ", and roll down-valley behind Harlan's flatbed as the first flakes fall. " +
                    familyLine
                );
            }
            else
            {
                string storageClause;
                if (hasRootCellar && wellStocked)
                {
                    storageClause = "the root cellar is stacked to the joists";
                }
                else if (hasRootCellar)
                {
                    storageClause = "the root cellar door is bolted tight";
                }
                else if (wellStocked)
                {
                    storageClause = "the larder shelves are stocked for the freeze";
                }
                else
                {
                    storageClause = "the cabin shutters are drawn tight";
                }
                info.Paragraphs.Add(
                    "You wave Harlan's convoy down the switchback and bar the palisade gate against the rising wind. " +
                    "The stove draws clean, " + storageClause + ", and this time Ironwood Pass isn't a wreck you survived—it's home."
                );
            }

                        if (state != null)
            {
                var expNotes = new List<string>();
                if (state.HasFlag("exp_spring_orchard_cellar")) expNotes.Add("the old orchard root cellar");
                if (state.HasFlag("exp_summer_lookout_log")) expNotes.Add("the fire lookout's weather log");
                if (state.HasFlag("exp_summer_trade_salt")) expNotes.Add("curing salt from the downstream homestead");
                if (state.HasFlag("exp_autumn_elk_cache")) expNotes.Add("the high-bench elk harvest");
                if (state.HasFlag("exp_autumn_lodge_pantry")) expNotes.Add("the thawed lodge cellar");
                if (state.HasFlag("exp_autumn_mine_seam")) expNotes.Add("deep coal from the dry mine adit");
                if (expNotes.Count > 0)
                {
                    string joined = expNotes.Count == 1
                        ? expNotes[0]
                        : string.Join(", ", expNotes.GetRange(0, expNotes.Count - 1).ToArray()) + " and " + expNotes[expNotes.Count - 1];
                    info.Paragraphs.Add("The year's scouting paid off on the shelves—from " + joined + "—turning a desperate winter refuge into a camp that knows its own ridge.");
                }
            }
            return info;
        }

        static List<StoryBeatDef> BuildBeats()
        {
            var list = new List<StoryBeatDef>();

            // Day 73: The Squash & Bean Harvest
            list.Add(new StoryBeatDef
            {
                Id = "autumn_garden_harvest",
                Day = 73,
                Act = 7,
                Title = "The Squash & Bean Harvest",
                Speaker = "Clara Mercer",
                DefaultBody = "Crisp morning air settles over the clearing and the garden vines are heavy with winter squash, dry beans, and late turnips. Elderberries hang dark along the creek fence. Clara sets out burlap sacks and mason jars. 'If we pull everything in before the first hard snap, we'll eat well into February.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "harvest_family_cellar",
                        Label = "Pull the whole harvest & braid beans together",
                        Hint = "+6 food, +5 bond, +4 morale",
                        FoodDelta = 6,
                        BondDelta = 5,
                        MoraleDelta = 4,
                        ChildMoraleDelta = 5,
                        SetFlag = "autumn_harvest_in",
                        OutcomeText = "By dusk the porch is lined with amber squash and bundled dry beans. Milo stacks the smallest pumpkins beside the stove like trophies."
                    },
                    new StoryOptionDef
                    {
                        Id = "harvest_smoke_preserve",
                        Label = "Smoke and dry the surplus over alder coals",
                        Hint = "-2 wood, +9 food, +3 morale",
                        RequireWood = 2,
                        WoodDelta = -2,
                        FoodDelta = 9,
                        MoraleDelta = 3,
                        SetFlag = "autumn_harvest_in",
                        OutcomeText = "Slow alder smoke dries sliced squash and creek berries on cedar racks until they pack down light, sweet, and iron-proof for winter."
                    },
                    new StoryOptionDef
                    {
                        Id = "harvest_trade_bridge",
                        Label = "Trade half a wagonload for split seasoned oak",
                        Hint = "+3 food, +5 wood, +3 morale",
                        FoodDelta = 3,
                        WoodDelta = 5,
                        MoraleDelta = 3,
                        OutcomeText = "A county road crew at the lower bridge gladly trades seasoned white oak off their flatbed for fresh mountain squash and elderberry jam."
                    }
                }
            });

            // Day 76: Elk on the High Bench
            list.Add(new StoryBeatDef
            {
                Id = "autumn_elk_sign",
                Day = 76,
                Act = 7,
                Title = "Elk on the High Bench",
                Speaker = "David Mercer",
                DefaultBody = "At dawn David finds fresh hoof prints and peeled aspen bark along the upper timber bench—a small elk herd moving down before early snow. Hunting season is open, and one clean harvest would fill the smokehouse racks for months. The ridge climb is steep and the wind shifts quickly up there.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "elk_patient_stalk",
                        Label = "Stalk the upper bench upwind at first light",
                        Hint = "+9 food, +4 morale, slight cold/strain",
                        FoodDelta = 9,
                        MoraleDelta = 4,
                        WarmthDelta = -4,
                        SetFlag = "autumn_elk_harvest",
                        OutcomeText = "Hours of cold patience along the timberline pay off with a clean harvest. Hauling quarters back before dusk leaves everyone sore, grateful, and stocked for winter."
                    },
                    new StoryOptionDef
                    {
                        Id = "elk_creek_watch",
                        Label = "Teach Milo to read tracks at the creek ford",
                        Hint = "+5 food, +6 bond, +5 morale",
                        FoodDelta = 5,
                        BondDelta = 6,
                        MoraleDelta = 5,
                        ChildMoraleDelta = 6,
                        OutcomeText = "Down by the alders, Milo learns how to read browse height and wind drift. You bring home two fat grouse and a quiet pride that lasts all week."
                    },
                    new StoryOptionDef
                    {
                        Id = "elk_small_game_snares",
                        Label = "Skip the ridge climb and run the snare lines",
                        Hint = "+4 food, +3 wood, safe",
                        FoodDelta = 4,
                        WoodDelta = 3,
                        OutcomeText = "No sense risking a twisted ankle on wet shale. The snare lines yield three rabbits and you drag back dry windfall along the trail."
                    }
                }
            });

            // Day 79: The Forestry Warden's Notice
            list.Add(new StoryBeatDef
            {
                Id = "autumn_county_warden",
                Day = 79,
                Act = 7,
                Title = "The Forestry Warden's Notice",
                Speaker = "David Mercer",
                DefaultBody = "A Forest Service pickup rumbles up to the palisade. Warden Briggs steps out with a clipboard and a yellow gate-closure notice: the county locks Ironwood Pass on Day 95. He eyes your mended roofs, stacked cordwood, and garden beds with quiet respect. 'If you're staying through winter, file as official caretakers so we keep your radio frequency on the dispatch board.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "warden_file_caretaker",
                        Label = "Sign the winter caretaker & radio dispatch papers",
                        Hint = "+4 food, +6 bond, +6 morale",
                        FoodDelta = 4,
                        BondDelta = 6,
                        MoraleDelta = 6,
                        SetFlag = "autumn_caretaker_filed",
                        OutcomeText = "Briggs stamps the form on the truck hood and leaves a spare box of radio batteries and dried staples. Ironwood Camp is officially on the winter map."
                    },
                    new StoryOptionDef
                    {
                        Id = "warden_valley_inquiry",
                        Label = "Ask Briggs about valley rentals & Milo's school",
                        Hint = "+5 bond, +5 morale, +2 wood",
                        BondDelta = 5,
                        MoraleDelta = 5,
                        ChildMoraleDelta = 4,
                        WoodDelta = 2,
                        SetFlag = "autumn_valley_option",
                        OutcomeText = "Briggs writes down two names in town—a dry duplex near the elementary school and a winter mill-wright shift. Keeping the door open feels honest."
                    },
                    new StoryOptionDef
                    {
                        Id = "warden_keep_private",
                        Label = "Thank him politely and keep our own counsel",
                        Hint = "+4 wood, +3 food, independent",
                        WoodDelta = 4,
                        FoodDelta = 3,
                        OutcomeText = "Briggs nods without pressing, leaves a weather almanac on the gatepost, and backs down the switchback. You've managed this pass without paperwork before."
                    }
                }
            });

            // Day 82: Windfall Apples at the Old Orchard
            list.Add(new StoryBeatDef
            {
                Id = "autumn_apple_cider",
                Day = 82,
                Act = 7,
                Title = "Windfall Apples at the Old Orchard",
                Speaker = "Milo Mercer",
                DefaultBody = "Half a mile below the switchback, three gnarled orchard trees behind a collapsed homestead barn are dropping small, sweet russet apples into the tall grass. Yellowjackets hum around the windfalls and Milo has already filled his coat pockets.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "orchard_press_cider",
                        Label = "Spend the afternoon pressing cider & drying rings",
                        Hint = "+5 food, +6 bond, +6 morale",
                        FoodDelta = 5,
                        BondDelta = 6,
                        MoraleDelta = 6,
                        ChildMoraleDelta = 7,
                        OutcomeText = "The cabin smells like cinnamon and roasted apples until midnight. Warm tin mugs of fresh cider make the coming frost feel almost welcome."
                    },
                    new StoryOptionDef
                    {
                        Id = "orchard_haul_barrels",
                        Label = "Haul two crates of firm keepers for the cellar",
                        Hint = "+8 food, +2 morale",
                        FoodDelta = 8,
                        MoraleDelta = 2,
                        OutcomeText = "Wrapped in dry straw inside the cool larder, two crates of russet apples will stay crisp straight through December."
                    },
                    new StoryOptionDef
                    {
                        Id = "orchard_share_road",
                        Label = "Leave a crate by the pass road for valley crews",
                        Hint = "+4 food, +4 wood, +5 bond",
                        FoodDelta = 4,
                        WoodDelta = 4,
                        BondDelta = 5,
                        OutcomeText = "By evening the crate is empty and four lengths of seasoned cedar lie stacked neatly beside your gatepost in return."
                    }
                }
            });

            // Day 86: White Rime on the Porch (Chapter 8 opener)
            list.Add(new StoryBeatDef
            {
                Id = "autumn_first_frost",
                Day = 86,
                Act = 8,
                Title = "White Rime on the Porch",
                Speaker = "Clara Mercer",
                DefaultBody = "Chapter 8 opens to a still, sparkling morning: hard white frost coats the porch rail, the garden vines have blackened overnight, and the high peaks wear a fresh dusting of snow. Ten days remain before the county chains the lower pass gate. The cold is coming back—faster this week.",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "frost_bank_cabins",
                        Label = "Bank the cabin sills with pine boughs & earth",
                        Hint = "-2 wood, +12 warmth, +5 morale",
                        RequireWood = 2,
                        WoodDelta = -2,
                        WarmthDelta = 12,
                        MoraleDelta = 5,
                        SetFlag = "autumn_cabins_banked",
                        OutcomeText = "Packed pine needles and banked soil seal the floor drafts tight. By nightfall the bunkroom holds heat twice as long on half the stove wood."
                    },
                    new StoryOptionDef
                    {
                        Id = "frost_chimney_sweep",
                        Label = "Sweep both flues & mend the wool quilts",
                        Hint = "+8 warmth, +5 bond, +5 morale",
                        WarmthDelta = 8,
                        BondDelta = 5,
                        MoraleDelta = 5,
                        OutcomeText = "Soot-streaked and laughing, you clear a season's creosote from the stovepipes while Clara patches the heavy blankets by the hearth."
                    },
                    new StoryOptionDef
                    {
                        Id = "frost_last_timber",
                        Label = "Push one big deadfall haul before snow flies",
                        Hint = "+7 wood, +2 morale",
                        WoodDelta = 7,
                        MoraleDelta = 2,
                        OutcomeText = "Hard frozen ground makes skidding logs easy. Seven solid rounds of dry tamarack join the west stack before sundown."
                    }
                }
            });

            // Day 89: Harlan's Last Run Up the Pass
            list.Add(new StoryBeatDef
            {
                Id = "autumn_harlan_last_run",
                Day = 89,
                Act = 8,
                Title = "Harlan's Last Run Up the Pass",
                Speaker = "David Mercer",
                DefaultBody = "Harlan's flatbed groans up the frosted switchbacks with chains draped over the bumper. 'County's locking the iron gate on Day 95,' he says, leaning on the cab door. 'I brought salt, flour, and lamp oil if you're wintering here—or I'll hold a spot in my convoy down-valley if you're ready to come out.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "harlan_winter_stores",
                        Label = "Trade timber for winter salt, flour & lamp oil",
                        Hint = "-3 wood, +9 food, +5 morale",
                        RequireWood = 3,
                        WoodDelta = -3,
                        FoodDelta = 9,
                        MoraleDelta = 5,
                        SetFlag = "autumn_harlan_stores",
                        OutcomeText = "Fifty pounds of flour, coarse curing salt, and two tins of kerosene go straight into the dry larder. Harlan tips his cap: 'You folks look ready.'"
                    },
                    new StoryOptionDef
                    {
                        Id = "harlan_milo_gear",
                        Label = "Buy Milo winter boots, wool socks & schoolbooks",
                        Hint = "-2 wood, +6 bond, +7 morale, +4 warmth",
                        RequireWood = 2,
                        WoodDelta = -2,
                        BondDelta = 6,
                        MoraleDelta = 7,
                        ChildMoraleDelta = 8,
                        WarmthDelta = 4,
                        OutcomeText = "Milo stomps around the clearing in new oiled leather boots while Clara unpacks fifth-grade arithmetic and geography books beside the lantern."
                    },
                    new StoryOptionDef
                    {
                        Id = "harlan_hold_convoy",
                        Label = "Ask Harlan to hold a convoy slot on Day 95",
                        Hint = "+4 food, +4 bond, +4 morale",
                        FoodDelta = 4,
                        BondDelta = 4,
                        MoraleDelta = 4,
                        SetFlag = "autumn_convoy_held",
                        OutcomeText = "Harlan nods and leaves a spare burlap sack of oats on the tailgate. 'I'll idle at the lower bend at dusk on the ninety-fifth—either way, no judgment.'"
                    }
                }
            });

            // Day 92: Taking Stock of the Cellar
            list.Add(new StoryBeatDef
            {
                Id = "autumn_second_winter_stores",
                Day = 92,
                Act = 8,
                Title = "Taking Stock of the Cellar",
                Speaker = "Clara Mercer",
                DefaultBody = "Three days before the pass closes. By lantern light you tally the year: smoked trout, cured meat, jarred squash, split cordwood, and mended coats. Clara lays her palm on the camp journal. 'Remember Day 1? A wrecked truck, eleven cans of soup, and snow over the sills. Look at what we built.'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "stock_harvest_supper",
                        Label = "Cook a quiet harvest supper for everyone in camp",
                        Hint = "-2 food, +8 bond, +8 morale, +6 warmth",
                        RequireFood = 2,
                        FoodDelta = -2,
                        BondDelta = 8,
                        MoraleDelta = 8,
                        ChildMoraleDelta = 8,
                        WarmthDelta = 6,
                        OutcomeText = "Roasted squash, smoked meat, and warm cider fill the cabin with laughter. Whatever you decide in three days, you'll decide it together."
                    },
                    new StoryOptionDef
                    {
                        Id = "stock_split_cord",
                        Label = "Work late splitting one more cord under the lantern",
                        Hint = "+6 wood, +6 warmth, +3 morale",
                        WoodDelta = 6,
                        WarmthDelta = 6,
                        MoraleDelta = 3,
                        OutcomeText = "The maul rings clean in the frosty air until midnight. Six fresh armloads of dry pine make the hearth feel unbreakable."
                    },
                    new StoryOptionDef
                    {
                        Id = "stock_milo_ledger",
                        Label = "Let Milo write the year's ledger in the camp book",
                        Hint = "+5 bond, +6 morale, +3 food",
                        BondDelta = 5,
                        MoraleDelta = 6,
                        ChildMoraleDelta = 7,
                        FoodDelta = 3,
                        OutcomeText = "Milo draws every cabin, weir, and garden row in careful pencil and signs every survivor's name beneath the date. Nobody feels small tonight."
                    }
                }
            });

            // Day 95: Campaign Finale — The Gate Before the Snow
            list.Add(new StoryBeatDef
            {
                Id = "autumn_final_decision",
                Day = 95,
                Act = 8,
                Title = "The Gate Before the Snow",
                Speaker = "David Mercer",
                DefaultBody = "Heavy grey clouds bank over Ironwood Peak and the first dry snowflakes spin through the bare larches. Down by the switchback bend, Harlan's headlights flicker beside the county road truck—the last convoy out before winter seals the pass. David rests his hand on the palisade gate and looks back at the glowing cabin windows. 'This is it. Do we stay on the mountain, or ride down to the valley?'",
                Options = new List<StoryOptionDef>
                {
                    new StoryOptionDef
                    {
                        Id = "stay_ironwood_homestead",
                        Label = "Stay and winter at Ironwood Homestead",
                        Hint = "Make Ironwood Camp your permanent home (+5 bond, +6 morale)",
                        BondDelta = 5,
                        MoraleDelta = 6,
                        SetFlag = "autumn_stayed_ironwood",
                        OutcomeText = "You flash the lantern twice to wave Harlan on, bar the palisade gate, and step back toward the warm hearth. This time, the winter meets you on your own terms."
                    },
                    new StoryOptionDef
                    {
                        Id = "convoy_to_valley",
                        Label = "Drive down-valley for winter, return in spring",
                        Hint = "Shutter camp & winter in town until spring (+6 bond, +6 morale)",
                        BondDelta = 6,
                        MoraleDelta = 6,
                        ChildMoraleDelta = 8,
                        SetFlag = "autumn_wintered_valley",
                        OutcomeText = "You bar the shutters, latch the larder, and load the pickup behind Harlan's flatbed. Ironwood Pass isn't lost—it's waiting for you when the spring thaw opens the road."
                    },
                    new StoryOptionDef
                    {
                        Id = "split_waystation_pact",
                        Label = "Stay as Ironwood's official winter waystation",
                        Hint = "Keep the radio & hearth open for pass travelers (+8 bond, +7 morale)",
                        BondDelta = 8,
                        MoraleDelta = 7,
                        SetFlag = "autumn_waystation_pact",
                        OutcomeText = "You hang the brass lantern high on the lookout rail and bank the hearth for the pass road. If another storm traps a traveler on Ironwood Pass, they'll find a warm door waiting."
                    }
                }
            });

            return list;
        }
    }
}
