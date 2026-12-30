using System;
using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class EpilogueConsistencyTests
    {
        static GameState MakeDay95State()
        {
            GameSim sim = GameSim.NewRun(19, 1);
            sim.State.Day = SeasonCalendar.AutumnEndDay;
            sim.State.Phase = DayPhase.Won;
            sim.State.Ending = EndingId.HomeTogether;
            sim.State.WinterEnding = EndingId.HomeTogether;
            sim.State.Food = 12;
            sim.State.Wood = 16;
            sim.State.Warmth = 68;
            return sim.State;
        }

        [Fact]
        public void Campaign_epilogue_with_zero_buildings_and_zero_tools_avoids_contradictions()
        {
            GameState state = MakeDay95State();
            state.StoryFlags.Add("autumn_waystation_pact");
            state.StoryFlags.Add("radio_stripped");

            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(state);
            string full = string.Join(" ", ep.Paragraphs);

            Assert.DoesNotContain("0 structures", full, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("0 workshop tool", full, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("rebuilt from bare timber", full, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("full smokehouse", full, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("stocked smokehouse", full, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("forestry radio", full, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Day 21", full, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("12 food and 16 wood", full);
        }

        [Fact]
        public void Campaign_epilogue_with_single_building_and_single_tool_uses_singular_grammar()
        {
            GameState state = MakeDay95State();
            state.StoryFlags.Add("autumn_stayed_ironwood");
            state.Buildings.Add(new BuildingProgress { Id = BuildingId.InsulatedCabin, DaysDone = 2, Built = true });
            state.CraftedTools.Add((int)CraftItemId.Snares);

            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(state);
            string full = string.Join(" ", ep.Paragraphs);

            Assert.Contains("1 structure raised", full);
            Assert.Contains("1 workshop tool forged", full);
            Assert.DoesNotContain("1 structures", full);
            Assert.DoesNotContain("1 workshop tools", full);
            Assert.DoesNotContain("root cellar", full, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Campaign_epilogue_fully_built_waystation_references_radio_and_smokehouse()
        {
            GameState state = MakeDay95State();
            state.StoryFlags.Add("autumn_waystation_pact");
            state.StoryFlags.Add("radio_repaired");
            state.Food = 28;
            state.Wood = 30;
            state.Buildings.Add(new BuildingProgress { Id = BuildingId.InsulatedCabin, DaysDone = 2, Built = true });
            state.Buildings.Add(new BuildingProgress { Id = BuildingId.Smokehouse, DaysDone = 2, Built = true });
            state.Buildings.Add(new BuildingProgress { Id = BuildingId.Workshop, DaysDone = 2, Built = true });
            state.Buildings.Add(new BuildingProgress { Id = BuildingId.RootCellar, DaysDone = 2, Built = true });
            state.CraftedTools.Add((int)CraftItemId.Snares);
            state.CraftedTools.Add((int)CraftItemId.HuntingBow);

            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(state);
            string full = string.Join(" ", ep.Paragraphs);

            Assert.Contains("rebuilt from bare timber", full);
            Assert.Contains("4 structures raised", full);
            Assert.Contains("2 workshop tools forged", full);
            Assert.Contains("forestry radio", full);
            Assert.Contains("stocked smokehouse", full);
            Assert.DoesNotContain("Day 21", full);
        }

        [Fact]
        public void Campaign_epilogue_valley_winter_respects_dead_family_and_missing_root_cellar()
        {
            GameState state = MakeDay95State();
            state.Ending = EndingId.EmptyChair;
            state.StoryFlags.Add("autumn_wintered_valley");
            // Milo died
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (state.Survivors[i].IsChild) state.Survivors[i].Alive = false;
            }

            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(state);
            string full = string.Join(" ", ep.Paragraphs);

            Assert.DoesNotContain("Milo", full);
            Assert.DoesNotContain("root cellar", full, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("latch the larder door", full);
            Assert.Contains("empty seat", full);
        }

        [Fact]
        public void Campaign_epilogue_zero_food_and_zero_wood_reads_naturally()
        {
            GameState state = MakeDay95State();
            state.Food = 0;
            state.Wood = 0;
            state.StoryFlags.Add("autumn_stayed_ironwood");

            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(state);
            string full = string.Join(" ", ep.Paragraphs);

            Assert.DoesNotContain("0 food", full);
            Assert.DoesNotContain("0 wood", full);
        }

        [Fact]
        public void Character_arc_epilogues_do_not_claim_family_left_pass_when_staying_on_day_95()
        {
            GameState state = MakeDay95State();
            state.FamilyBond = 85;
            state.StoryFlags.Add("autumn_stayed_ironwood");
            state.StoryFlags.Add("milo_arc_brave");
            state.StoryFlags.Add("couple_arc_resolved");

            List<string> arcs = StoryCatalog.CharacterArcEpilogues(state);
            string joined = string.Join(" ", arcs);

            Assert.DoesNotContain("walked off Ironwood Pass", joined);
            Assert.DoesNotContain("left the pass", joined);
            Assert.DoesNotContain("before the truck cleared the summit", joined);
            Assert.Contains("second winter", joined);
        }

        [Fact]
        public void Camp_lost_in_summer_or_autumn_does_not_say_late_winter_or_plow()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Phase = DayPhase.Lost;
            sim.State.Ending = EndingId.CampLost;
            sim.State.Day = 58; // High Summer

            string sub = StoryCatalog.DescribeEndingSubtitle(sim.State, EndingId.CampLost);
            string body = StoryCatalog.DescribeEndingEpilogue(sim.State, EndingId.CampLost);

            Assert.DoesNotContain("plow", sub, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("late winter", body, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("summer", body, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Quiet_vignettes_never_mention_dead_milo_or_unbuilt_structures()
        {
            GameSim sim = GameSim.NewRun(11, 1);
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                if (sim.State.Survivors[i].IsChild) sim.State.Survivors[i].Alive = false;
            }
            for (int day = 21; day <= 95; day++)
            {
                sim.State.Day = day;
                string v = StoryCatalog.DailyVignette(sim.State);
                Assert.DoesNotContain("Milo", v, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("fishing weir", v, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("rain barrel", v, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public void Full_year_epilogue_subtitle_omits_winter_milestone_label()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(SeasonCalendar.AutumnEndDay);
            sim.State.Phase = DayPhase.Won;
            sim.State.Ending = EndingId.HomeTogether;
            sim.State.WinterEnding = EndingId.HomeTogether;
            sim.State.AddFlag("autumn_stayed_ironwood");

            SpringEpilogueInfo same = AutumnStoryCatalog.BuildCampaignEpilogue(sim.State);
            Assert.DoesNotContain("Winter Milestone", same.WinterMilestone);
            Assert.DoesNotContain("Winter Milestone", same.Subtitle);
            Assert.Contains("All Four Seasons", same.WinterMilestone);

            sim.State.WinterEnding = EndingId.TheOpenDoor;
            SpringEpilogueInfo changed = AutumnStoryCatalog.BuildCampaignEpilogue(sim.State);
            Assert.DoesNotContain("Winter Milestone", changed.WinterMilestone);
            Assert.Contains("Winter: The Open Door", changed.WinterMilestone);
        }
    }
}
