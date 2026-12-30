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
        public const int PlayableCampaignEndDay = SpringFullEndDay;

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
            int idx = Math.Abs(state.Seed * 17 + state.Day * 11) % Vignettes.Length;
            return Vignettes[idx];
        }

        public static SpringEpilogueInfo BuildDemoEpilogue(GameState state)
        {
            var info = new SpringEpilogueInfo();
            info.Title = "Spring Complete";
            info.Subtitle = "End of Spring (Days 1-" + SeasonCalendar.SpringFullEndDay + ")  -  Summer Awaits";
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
            info.Paragraphs.Add("Next in the campaign: Season III (High Summer, Days 46-70) and Season IV (Autumn Harvest, Days 71-95).");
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
}
