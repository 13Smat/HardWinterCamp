using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class FarewellAndDiscoveryTests
    {
        static Survivor Kill(GameState state, string first)
        {
            foreach (var s in state.Survivors)
            {
                if (FarewellCatalog.FirstName(s.Name) == first)
                {
                    s.Alive = false;
                    s.Health = 0;
                    return s;
                }
            }
            return null;
        }

        static Survivor AddJoiner(GameState state, int id, string name, Trait trait)
        {
            var s = new Survivor { Id = id, Name = name, Trait = trait, Age = 40, Alive = true, Health = 80, Morale = 60 };
            state.Survivors.Add(s);
            return s;
        }

        [Fact]
        public void No_farewell_when_everyone_is_alive()
        {
            var sim = GameSim.NewRun(3, 1); sim.DismissChapter();
            Assert.False(FarewellCatalog.IsPending(sim.State));
            Assert.False(sim.FarewellPending());
            Assert.Null(sim.CurrentFarewell());
        }

        [Theory]
        [InlineData("David", "Clara")]
        [InlineData("Clara", "David")]
        [InlineData("Milo", "Clara")]
        [InlineData("Elias", "David")]
        [InlineData("Nora", "Clara")]
        public void Farewell_names_the_lost_and_picks_who_speaks(string lost, string expectedSpeaker)
        {
            var sim = GameSim.NewRun(3, 1); sim.DismissChapter();
            AddJoiner(sim.State, 4, "Elias Vance", Trait.Pathfinder);
            AddJoiner(sim.State, 5, "Nora Hale", Trait.Forager);
            Survivor dead = Kill(sim.State, lost);
            Assert.True(sim.FarewellPending());
            FarewellScene scene = sim.CurrentFarewell();
            Assert.NotNull(scene);
            Assert.StartsWith(expectedSpeaker, scene.Speaker);
            Assert.Contains(dead.Name, scene.Body);
            Assert.Contains("fence", scene.Body);
            Assert.Contains(dead.Id, scene.DeadIds);
        }

        [Theory]
        [InlineData("Milo")]
        [InlineData("Clara")]
        [InlineData("David")]
        [InlineData("Elias")]
        [InlineData("Nora")]
        public void Farewell_still_has_a_living_speaker_when_others_are_gone(string lost)
        {
            foreach (var survivor in new[] { "David", "Clara", "Milo", "Elias", "Nora" })
            {
                var sim = GameSim.NewRun(5, 1); sim.DismissChapter();
                AddJoiner(sim.State, 4, "Elias Vance", Trait.Pathfinder);
                AddJoiner(sim.State, 5, "Nora Hale", Trait.Forager);
                Kill(sim.State, lost);
                // Leave only one other person alive.
                foreach (var s in sim.State.Survivors)
                {
                    string f = FarewellCatalog.FirstName(s.Name);
                    if (f != lost && f != survivor) { s.Alive = false; }
                }
                if (lost == survivor) continue;
                FarewellScene scene = FarewellCatalog.Build(sim.State);
                Assert.NotNull(scene);
                Assert.StartsWith(survivor, scene.Speaker);
                Assert.False(string.IsNullOrWhiteSpace(scene.Body));
                Assert.DoesNotContain(lost + " Mercer says", scene.Body);
            }
        }

        [Fact]
        public void Dismissing_farewell_marks_it_done_and_survives_save_round_trip()
        {
            var sim = GameSim.NewRun(3, 1); sim.DismissChapter();
            Survivor milo = Kill(sim.State, "Milo");
            Assert.True(sim.FarewellPending());
            sim.DismissFarewell();
            Assert.False(sim.FarewellPending());
            Assert.True(sim.State.HasFlag(FarewellCatalog.DoneFlag(milo.Id)));

            string saved = sim.Save();
            GameState loaded = SaveCodec.Read(saved);
            Assert.True(loaded.HasFlag(FarewellCatalog.DoneFlag(milo.Id)));
            Assert.False(FarewellCatalog.IsPending(loaded));
        }

        [Fact]
        public void Two_deaths_share_one_farewell_and_a_later_death_gets_its_own()
        {
            var sim = GameSim.NewRun(3, 1); sim.DismissChapter();
            AddJoiner(sim.State, 4, "Elias Vance", Trait.Pathfinder);
            Kill(sim.State, "David");
            Kill(sim.State, "Elias");
            FarewellScene scene = FarewellCatalog.Build(sim.State);
            Assert.Equal(2, scene.DeadIds.Count);
            Assert.Contains("David Mercer and Elias Vance", scene.Body);
            sim.DismissFarewell();
            Assert.False(sim.FarewellPending());

            Kill(sim.State, "Nora" );
            Assert.False(sim.FarewellPending());
            AddJoiner(sim.State, 5, "Nora Hale", Trait.Forager);
            Kill(sim.State, "Nora");
            Assert.True(sim.FarewellPending());
            FarewellScene second = FarewellCatalog.Build(sim.State);
            Assert.Single(second.DeadIds);
            Assert.Contains("Nora Hale", second.Body);
            Assert.DoesNotContain("David Mercer and", second.Body);
        }

        [Fact]
        public void Farewell_does_not_change_any_resources_or_stats()
        {
            var sim = GameSim.NewRun(3, 1); sim.DismissChapter();
            Kill(sim.State, "Clara");
            int food = sim.State.Food, wood = sim.State.Wood, warmth = sim.State.Warmth, bond = sim.State.FamilyBond;
            sim.CurrentFarewell();
            sim.DismissFarewell();
            Assert.Equal(food, sim.State.Food);
            Assert.Equal(wood, sim.State.Wood);
            Assert.Equal(warmth, sim.State.Warmth);
            Assert.Equal(bond, sim.State.FamilyBond);
        }

        [Fact]
        public void Farewell_waits_until_the_night_journal_and_chapter_card_are_dismissed()
        {
            var sim = GameSim.NewRun(3, 1); sim.DismissChapter();
            Kill(sim.State, "David");
            sim.State.PendingJournal = true;
            Assert.False(sim.FarewellPending());
            sim.State.PendingJournal = false;
            sim.State.PendingChapter = 2;
            Assert.False(sim.FarewellPending());
            sim.State.PendingChapter = 0;
            Assert.True(sim.FarewellPending());
        }

        [Fact]
        public void Later_journal_lines_remember_each_buried_character()
        {
            foreach (var lost in new[] { "David", "Clara", "Milo", "Elias", "Nora" })
            {
                var sim = GameSim.NewRun(4, 1); sim.DismissChapter();
                AddJoiner(sim.State, 4, "Elias Vance", Trait.Pathfinder);
                AddJoiner(sim.State, 5, "Nora Hale", Trait.Forager);
                Survivor dead = Kill(sim.State, lost);
                Assert.Equal("", FarewellCatalog.RemembranceLine(sim.State, 9, "Clara"));
                sim.State.AddFlag(FarewellCatalog.DoneFlag(dead.Id));
                bool found = false;
                for (int day = 3; day <= 19; day++)
                {
                    string line = FarewellCatalog.RemembranceLine(sim.State, day, "Camp");
                    if (line.Length > 0) found = true;
                }
                Assert.True(found, "Expected a remembrance line for " + lost);
            }
        }

        [Fact]
        public void Act2_and_act3_beats_have_seed_alternates_that_differ_by_seed()
        {
            string[] ids = { "act2_elias_survey", "act2_empty_ridge", "act2_signal", "act2_chimney", "act2_nora", "act2_milo_win",
                "act3_milo_courage", "act3_debt", "act3_nora_past", "act3_thin_nerves", "act3_safe_choice", "act3_couple_reckoning" };
            foreach (var id in ids)
            {
                StoryBeatDef beat = StoryCatalog.FindBeat(id);
                Assert.NotNull(beat);
                Assert.True(beat.SeedAlternates.Count > 0, id + " has no seed alternate");
                var bodies = new HashSet<string>();
                for (int seed = 0; seed < 6; seed++)
                {
                    var st = GameSim.NewRun(seed, 1).State;
                    bodies.Add(beat.ResolveBody(st));
                }
                Assert.True(bodies.Count >= 2, id + " reads the same across seeds");
            }
        }

        [Fact]
        public void Later_lodge_and_mine_discoveries_are_one_time_and_narrative_only()
        {
            var st = GameSim.NewRun(2, 1).State;
            var res = new ExpeditionResult { ReportText = "Report." };

            Assert.Equal("", ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.SkiLodge, st, res, "David Mercer"));

            st.AddFlag("exp_lodge_signs");
            int food = st.Food, wood = st.Wood, warmth = st.Warmth, bond = st.FamilyBond;
            string f1 = ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.SkiLodge, st, res, "David Mercer");
            Assert.Equal(ExpeditionPayoffs.LodgeLedger, f1);
            Assert.Contains("guest register", res.ReportText);
            st.AddFlag(f1);
            string f2 = ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.SkiLodge, st, res, "Clara Mercer");
            Assert.Equal(ExpeditionPayoffs.LodgeSkis, f2);
            st.AddFlag(f2);
            Assert.Equal("", ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.SkiLodge, st, res, "David Mercer"));

            Assert.Equal("", ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.OldMine, st, res, "David Mercer"));
            st.AddFlag("exp_mine_coal");
            string f3 = ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.OldMine, st, res, "David Mercer");
            Assert.Equal(ExpeditionPayoffs.MineLetter, f3);
            Assert.Contains("lunch pail", res.ReportText);
            st.AddFlag(f3);
            Assert.Equal("", ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.OldMine, st, res, "David Mercer"));

            var fresh = new ExpeditionResult { FoundDiscovery = true, ReportText = "First discovery." };
            var st2 = GameSim.NewRun(2, 1).State;
            st2.AddFlag("exp_lodge_signs");
            Assert.Equal("", ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.SkiLodge, st2, fresh, "David Mercer"));

            Assert.Equal(food, st.Food);
            Assert.Equal(wood, st.Wood);
            Assert.Equal(warmth, st.Warmth);
            Assert.Equal(bond, st.FamilyBond);
        }

        [Fact]
        public void Discoveries_pay_off_in_later_story_scenes()
        {
            var st = GameSim.NewRun(2, 1).State;
            StoryBeatDef debt = StoryCatalog.FindBeat("act3_debt");
            StoryBeatDef whiteout = StoryCatalog.FindBeat("act3_whiteout");
            StoryBeatDef reckoning = StoryCatalog.FindBeat("act3_couple_reckoning");
            Assert.Equal(debt.ResolveBody(st), debt.ResolveDisplayBody(st));

            st.AddFlag(ExpeditionPayoffs.LodgeLedger);
            Assert.Contains("lodge register", debt.ResolveDisplayBody(st));
            st.AddFlag(ExpeditionPayoffs.LodgeSkis);
            Assert.Contains("skis", whiteout.ResolveDisplayBody(st));
            st.AddFlag(ExpeditionPayoffs.MineLetter);
            Assert.Contains("miner's letter", reckoning.ResolveDisplayBody(st));
        }

        [Fact]
        public void New_audio_cues_are_generated_and_quiet()
        {
            float[] unlock = AudioSynth.GenerateEndingUnlock();
            float[] loss = AudioSynth.GenerateLossTone();
            Assert.True(unlock.Length > AudioSynth.SampleRate);
            Assert.True(loss.Length > AudioSynth.SampleRate * 2);
            float pu = 0f, pl = 0f;
            foreach (var v in unlock) pu = System.Math.Max(pu, System.Math.Abs(v));
            foreach (var v in loss) pl = System.Math.Max(pl, System.Math.Abs(v));
            Assert.InRange(pu, 0.1f, 0.36f);
            Assert.InRange(pl, 0.1f, 0.38f);
        }
    }
}
