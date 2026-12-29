using System;
using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class StoryCatalogTests
    {
        [Fact]
        public void Catalog_has_three_acts_and_valid_chapter_days()
        {
            Assert.Equal(3, StoryCatalog.Chapters.Count);
            Assert.Equal(1, StoryCatalog.Chapters[0].StartDay);
            Assert.Equal(7, StoryCatalog.Chapters[1].StartDay);
            Assert.Equal(14, StoryCatalog.Chapters[2].StartDay);
            for (int i = 0; i < StoryCatalog.Chapters.Count; i++)
            {
                ChapterDef ch = StoryCatalog.Chapters[i];
                Assert.False(string.IsNullOrWhiteSpace(ch.Title));
                Assert.False(string.IsNullOrWhiteSpace(ch.Body));
            }
        }

        [Fact]
        public void Catalog_has_at_least_14_beats_with_unique_ids_concise_prose_and_fallback_options()
        {
            Assert.True(StoryCatalog.Beats.Count >= 14, "Expected at least 14 authored beats.");
            var seenIds = new HashSet<string>();
            var unconditionalDays = new HashSet<int>();
            for (int i = 0; i < StoryCatalog.Beats.Count; i++)
            {
                StoryBeatDef beat = StoryCatalog.Beats[i];
                Assert.True(seenIds.Add(beat.Id), "Duplicate beat id: " + beat.Id);
                Assert.InRange(beat.Day, 1, Rules.WinterDays);
                if (string.IsNullOrEmpty(beat.RequiresSurvivorName))
                {
                    Assert.True(unconditionalDays.Add(beat.Day), "Duplicate unconditional beat on day: " + beat.Day);
                }
                int wc = WordCount(beat.DefaultBody);
                Assert.True(wc >= 45 && wc <= 95, beat.Id + " default body word count out of range: " + wc);

                bool hasFree = false;
                var optIds = new HashSet<string>();
                for (int j = 0; j < beat.Options.Count; j++)
                {
                    StoryOptionDef opt = beat.Options[j];
                    Assert.True(optIds.Add(opt.Id), "Duplicate option id: " + opt.Id);
                    Assert.False(string.IsNullOrWhiteSpace(opt.Label));
                    Assert.False(string.IsNullOrWhiteSpace(opt.OutcomeText));
                    if (opt.RequireWood == 0 && opt.RequireFood == 0 && !opt.RequireFreeSlot && !opt.RequireHealthyAdult)
                    {
                        hasFree = true;
                    }
                }
                Assert.True(hasFree, beat.Id + " has no unconditional fallback option");
            }
        }

        [Fact]
        public void No_dangling_story_flags_in_variants_or_bonuses()
        {
            var producedFlags = new HashSet<string>();
            for (int i = 0; i < StoryCatalog.Beats.Count; i++)
            {
                foreach (StoryOptionDef opt in StoryCatalog.Beats[i].Options)
                {
                    if (!string.IsNullOrEmpty(opt.SetFlag))
                    {
                        producedFlags.Add(opt.SetFlag);
                    }
                }
            }
            for (int i = 0; i < ExpeditionCatalog.Sites.Length; i++)
            {
                if (!string.IsNullOrEmpty(ExpeditionCatalog.Sites[i].DiscoveryFlag))
                    producedFlags.Add(ExpeditionCatalog.Sites[i].DiscoveryFlag);
                if (!string.IsNullOrEmpty(ExpeditionCatalog.Sites[i].AltDiscoveryFlag))
                    producedFlags.Add(ExpeditionCatalog.Sites[i].AltDiscoveryFlag);
            }

            for (int i = 0; i < StoryCatalog.Beats.Count; i++)
            {
                StoryBeatDef beat = StoryCatalog.Beats[i];
                foreach (BodyVariant v in beat.Variants)
                {
                    Assert.Contains(v.RequiredFlag, producedFlags);
                    Assert.True(WordCount(v.Body) <= 95, beat.Id + " variant body too long");
                }
                foreach (StoryOptionDef opt in beat.Options)
                {
                    if (!string.IsNullOrEmpty(opt.BonusIfFlag)) Assert.Contains(opt.BonusIfFlag, producedFlags);
                    if (!string.IsNullOrEmpty(opt.BonusIfAltFlag)) Assert.Contains(opt.BonusIfAltFlag, producedFlags);
                }
            }
        }

        [Fact]
        public void Conditional_beats_branch_when_Elias_or_Nora_joins()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Day = 9;
            Assert.Equal("act2_empty_ridge", StoryCatalog.BeatForDay(sim.State).Id);

            sim.ForceStoryBeat("act1_elias");
            sim.ChooseStory("elias_join");
            sim.State.Day = 9;
            Assert.Equal("act2_elias_survey", StoryCatalog.BeatForDay(sim.State).Id);

            sim.State.Day = 16;
            Assert.Equal("act3_thin_nerves", StoryCatalog.BeatForDay(sim.State).Id);

            sim.ForceStoryBeat("act2_nora");
            sim.ChooseStory("nora_join");
            sim.State.Day = 16;
            Assert.Equal("act3_nora_past", StoryCatalog.BeatForDay(sim.State).Id);
        }

        [Fact]
        public void Reskinned_random_events_name_living_survivors()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            RandomEventNarrative storm = StoryCatalog.DescribeRandomEvent(sim.State, EventKind.Storm);
            Assert.Contains("David", storm.Body);
            Assert.Contains("Milo", storm.Body);

            sim.State.Survivors[0].Sick = true;
            RandomEventNarrative sick = StoryCatalog.DescribeRandomEvent(sim.State, EventKind.Sickness);
            Assert.Contains("Clara", sick.Body);
            Assert.Contains("David", sick.Body);

            RandomEventNarrative strangers = StoryCatalog.DescribeRandomEvent(sim.State, EventKind.Strangers);
            Assert.Contains("David", strangers.Body);
            Assert.Contains("Milo", strangers.Body);
        }

        [Fact]
        public void Radio_choice_on_day_2_pays_off_on_day_10()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            sim.ForceStoryBeat("act1_radio");
            sim.ChooseStory("milo_radio");
            Assert.True(sim.State.HasFlag("radio_milo"));

            StoryBeatDef signal = StoryCatalog.FindBeat("act2_signal");
            string body = signal.ResolveBody(sim.State);
            Assert.Contains("Milo", body);
        }

        [Fact]
        public void All_five_endings_are_reachable_and_have_concise_epilogues()
        {
            Assert.Equal(5, StoryCatalog.Endings.Count);
            foreach (EndingDef e in StoryCatalog.Endings)
            {
                int wc = WordCount(e.Epilogue);
                Assert.True(wc >= 45 && wc <= 95, e.Id + " epilogue word count out of range: " + wc);
            }

            // 1. CampLost
            GameSim lost = GameSim.NewRun(1, 1);
            foreach (Survivor s in lost.State.Survivors) s.Alive = false;
            lost.State.Phase = DayPhase.Lost;
            Assert.Equal(EndingId.CampLost, StoryCatalog.EvaluateEnding(lost.State));

            // 2. EmptyChair
            GameSim empty = GameSim.NewRun(1, 1);
            empty.State.Survivors[0].Alive = false;
            Assert.Equal(EndingId.EmptyChair, StoryCatalog.EvaluateEnding(empty.State));

            // 3. TheOpenDoor
            GameSim open = GameSim.NewRun(1, 1);
            open.ForceStoryBeat("act1_elias");
            open.ChooseStory("elias_join");
            open.State.FamilyBond = 75;
            Assert.Equal(EndingId.TheOpenDoor, StoryCatalog.EvaluateEnding(open.State));

            // 4. HardBargain
            GameSim hard = GameSim.NewRun(1, 1);
            hard.State.FamilyBond = 50;
            Assert.Equal(EndingId.HardBargain, StoryCatalog.EvaluateEnding(hard.State));

            // 5. HomeTogether
            GameSim home = GameSim.NewRun(1, 1);
            home.State.FamilyBond = 80;
            Assert.Equal(EndingId.HomeTogether, StoryCatalog.EvaluateEnding(home.State));
        }

        static int WordCount(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            return text.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
