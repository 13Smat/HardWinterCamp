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
        public void Every_beat_has_unique_id_concise_prose_and_at_least_one_unconditional_option()
        {
            var seenIds = new HashSet<string>();
            var seenDays = new HashSet<int>();
            for (int i = 0; i < StoryCatalog.Beats.Count; i++)
            {
                StoryBeatDef beat = StoryCatalog.Beats[i];
                Assert.True(seenIds.Add(beat.Id), "Duplicate beat id: " + beat.Id);
                Assert.True(seenDays.Add(beat.Day), "Duplicate beat day: " + beat.Day);
                Assert.InRange(beat.Day, 1, Rules.WinterDays);
                Assert.True(WordCount(beat.DefaultBody) <= 90, beat.Id + " default body too long: " + WordCount(beat.DefaultBody));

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

            for (int i = 0; i < StoryCatalog.Beats.Count; i++)
            {
                StoryBeatDef beat = StoryCatalog.Beats[i];
                foreach (BodyVariant v in beat.Variants)
                {
                    Assert.Contains(v.RequiredFlag, producedFlags);
                    Assert.True(WordCount(v.Body) <= 90, beat.Id + " variant body too long");
                }
                foreach (StoryOptionDef opt in beat.Options)
                {
                    if (!string.IsNullOrEmpty(opt.BonusIfFlag)) Assert.Contains(opt.BonusIfFlag, producedFlags);
                    if (!string.IsNullOrEmpty(opt.BonusIfAltFlag)) Assert.Contains(opt.BonusIfAltFlag, producedFlags);
                }
            }
        }

        [Fact]
        public void Radio_choice_on_day_2_pays_off_on_day_10()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            sim.ForceStoryBeat("act1_radio");
            sim.ChooseStory("milo_radio");
            Assert.True(sim.State.HasFlag("radio_milo"));

            StoryBeatDef signal = StoryCatalog.FindBeat("act2_signal");
            Assert.Contains("Milo", signal.ResolveBody(sim.State));
        }

        [Fact]
        public void Story_flags_and_chapter_survive_save_and_load()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            Assert.Equal(1, sim.State.PendingChapter);
            sim.DismissChapter();
            Assert.Equal(0, sim.State.PendingChapter);
            sim.ForceStoryBeat("act1_radio");
            sim.ChooseStory("fix_radio");

            GameSim loaded = GameSim.Load(sim.Save());
            Assert.True(loaded.State.HasFlag("radio_repaired"));
            Assert.Equal(sim.State.Act, loaded.State.Act);
            Assert.Equal(sim.State.Ending, loaded.State.Ending);
        }

        [Fact]
        public void All_five_endings_are_reachable_through_seeded_simulation()
        {
            // 1. TheOpenDoor: Sensible policy takes Elias/Nora in and survives with high bond.
            EndingId openDoor = RunWithStoryOverrides(2, new Dictionary<string, string>
            {
                { "act1_radio", "milo_radio" },
                { "act1_elias", "elias_join" },
                { "act2_pantry", "pry_floor" },
                { "act2_signal", "signal_fire" },
                { "act2_nora", "nora_join" },
                { "act3_debt", "debt_haul" },
                { "act3_whiteout", "final_huddle" }
            });
            Assert.Equal(EndingId.TheOpenDoor, openDoor);

            // 2. HomeTogether: Family stays just the three Mercers, helps Elias down-valley, high bond.
            EndingId homeTogether = RunWithStoryOverrides(2, new Dictionary<string, string>
            {
                { "act1_radio", "milo_radio" },
                { "act1_elias", "elias_helped" },
                { "act2_pantry", "leave_pantry" },
                { "act2_signal", "signal_fire" },
                { "act2_nora", "nora_trade" },
                { "act3_debt", "debt_feast" },
                { "act3_whiteout", "final_huddle" }
            }, declineStrangersJoin: true);
            Assert.Equal(EndingId.HomeTogether, homeTogether);

            // 3. HardBargain: Family survives alone, but makes cold/harsh choices.
            EndingId hardBargain = RunWithStoryOverrides(2, new Dictionary<string, string>
            {
                { "act1_radio", "strip_radio" },
                { "act1_elias", "elias_refused" },
                { "act2_pantry", "milo_crawl" },
                { "act2_signal", "conserve_signal" },
                { "act2_nora", "nora_refused" },
                { "act3_debt", "debt_ration" },
                { "act3_whiteout", "final_huddle" }
            }, declineStrangersJoin: true);
            Assert.Equal(EndingId.HardBargain, hardBargain);

            // 4. EmptyChair: Survive to Day 20 after losing one survivor.
            GameSim emptySim = GameSim.NewRun(2, 1);
            emptySim.State.Find(1).Alive = false;
            emptySim.State.Find(1).Health = 0;
            emptySim.State.Day = Rules.WinterDays;
            emptySim.Assign(2, Job.Heat);
            emptySim.Assign(3, Job.Rest);
            emptySim.EndDay();
            Assert.Equal(DayPhase.Won, emptySim.State.Phase);
            Assert.Equal(EndingId.EmptyChair, emptySim.State.Ending);

            // 5. CampLost: Careless play loses the camp.
            GameSim lostSim = GameSim.NewRun(1, 1);
            var careless = new CarelessPolicy();
            int guard = 0;
            while (lostSim.State.Phase != DayPhase.Won && lostSim.State.Phase != DayPhase.Lost && guard < 120)
            {
                guard++;
                if (lostSim.State.Phase == DayPhase.Planning)
                {
                    careless.Assign(lostSim);
                    lostSim.EndDay();
                }
                else if (lostSim.State.PendingEvent == EventKind.Story)
                {
                    lostSim.ChooseStory(careless.ChooseStory(lostSim));
                }
                else
                {
                    lostSim.ChooseEvent(careless.Choose(lostSim));
                }
            }
            Assert.Equal(DayPhase.Lost, lostSim.State.Phase);
            Assert.Equal(EndingId.CampLost, lostSim.State.Ending);
        }

        static EndingId RunWithStoryOverrides(int seed, Dictionary<string, string> overrides, bool declineStrangersJoin = false)
        {
            GameSim sim = GameSim.NewRun(seed, 1);
            var policy = new SensiblePolicy();
            int guard = 0;
            while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && guard < 150)
            {
                guard++;
                if (sim.State.PendingChapter > 0) sim.DismissChapter();
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else if (sim.State.PendingEvent == EventKind.Story)
                {
                    string id = sim.State.PendingStoryId;
                    string pick;
                    if (overrides.TryGetValue(id, out pick) && HasOption(sim, pick))
                    {
                        sim.ChooseStory(pick);
                    }
                    else
                    {
                        sim.ChooseStory(policy.ChooseStory(sim));
                    }
                }
                else
                {
                    EventChoice c = policy.Choose(sim);
                    if (declineStrangersJoin && c == EventChoice.StrangersTakeIn)
                    {
                        c = EventChoice.StrangersTurnAway;
                    }
                    sim.ChooseEvent(c);
                }
            }
            Assert.Equal(DayPhase.Won, sim.State.Phase);
            return sim.State.Ending;
        }

        static bool HasOption(GameSim sim, string optionId)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            for (int i = 0; i < opts.Count; i++)
            {
                if (opts[i].Id == optionId) return true;
            }
            return false;
        }

        static int WordCount(string text)
        {
            return text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
