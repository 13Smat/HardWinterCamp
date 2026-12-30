using System;
using System.IO;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class EndingsAndReplayTests
    {
        [Fact]
        public void Endings_gallery_lists_all_five_endings_with_hints()
        {
            Assert.Equal(5, EndingsGallery.All.Length);
            foreach (var entry in EndingsGallery.All)
            {
                Assert.NotEqual(EndingId.None, entry.Id);
                Assert.False(string.IsNullOrWhiteSpace(entry.Title));
                Assert.False(string.IsNullOrWhiteSpace(entry.Tagline));
                Assert.False(string.IsNullOrWhiteSpace(entry.LockedHint));
            }
        }

        [Fact]
        public void Endings_progress_records_counts_and_round_trips_isolated_file()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hwc-endings-test-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, "hard-winter-camp-endings.json");
            try
            {
                var p = new EndingsProgress();
                Assert.Equal(0, p.UnlockedCount);
                Assert.False(p.Record(EndingId.None));

                Assert.True(p.Record(EndingId.HomeTogether));
                Assert.False(p.Record(EndingId.HomeTogether));
                Assert.True(p.Record(EndingId.TheOpenDoor));
                Assert.Equal(2, p.UnlockedCount);
                Assert.Equal(2, p.CountFor(EndingId.HomeTogether));
                Assert.Equal(1, p.CountFor(EndingId.TheOpenDoor));
                Assert.False(p.IsUnlocked(EndingId.HardBargain));

                p.Save(path);
                Assert.True(File.Exists(path));

                EndingsProgress loaded = EndingsProgress.Load(path);
                Assert.Equal(2, loaded.UnlockedCount);
                Assert.Equal(2, loaded.CountFor(EndingId.HomeTogether));
                Assert.Equal(1, loaded.CountFor(EndingId.TheOpenDoor));
                Assert.False(loaded.IsUnlocked(EndingId.CampLost));
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Endings_progress_handles_missing_and_corrupt_files_gracefully()
        {
            EndingsProgress missing = EndingsProgress.Load(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid() + ".json"));
            Assert.Equal(0, missing.UnlockedCount);

            EndingsProgress corrupt = EndingsProgress.FromJson("not valid json {{{");
            Assert.Equal(0, corrupt.UnlockedCount);
        }

        [Fact]
        public void Story_beats_offer_seed_selected_alternates_while_preserving_flag_variants()
        {
            StoryBeatDef radio = StoryCatalog.FindBeat("act1_radio");
            Assert.NotNull(radio);
            Assert.True(radio.SeedAlternates.Count > 0);

            GameState s0 = GameSim.NewRun(100, 1).State;
            GameState s1 = GameSim.NewRun(101, 1).State;
            string body0 = radio.ResolveBody(s0);
            string body1 = radio.ResolveBody(s1);
            Assert.NotEqual(body0, body1);
            Assert.Equal(radio.DefaultBody, body0);
            Assert.Equal(radio.SeedAlternates[0], body1);

            var customBeat = new StoryBeatDef
            {
                Id = "test_beat",
                Day = 2,
                DefaultBody = "default",
                SeedAlternates = new System.Collections.Generic.List<string> { "seed-alt" },
                Variants = new System.Collections.Generic.List<BodyVariant> { new BodyVariant { RequiredFlag = "special_flag", Body = "flag-body" } }
            };
            GameState sFlag = GameSim.NewRun(101, 1).State;
            Assert.Equal("seed-alt", customBeat.ResolveBody(sFlag));
            sFlag.AddFlag("special_flag");
            Assert.Equal("flag-body", customBeat.ResolveBody(sFlag));
        }

        [Fact]
        public void Expedition_reports_vary_across_seeds()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var sim = GameSim.NewRun(seed, 1);
                sim.State.AddFlag("exp_creek_traps");
                var rng = new SeededRng((uint)(seed * 7919));
                var res = ExpeditionCatalog.Resolve(ExpeditionSite.FrozenCreek, sim.State.Survivors[0], sim.State, rng, false);
                seen.Add(res.ReportText);
            }
            Assert.True(seen.Count >= 2, "Expected distinct expedition field reports across seeds");
        }

        [Fact]
        public void Playtest_command_parses_endings()
        {
            PlaytestCommand cmd;
            string err;
            Assert.True(PlaytestCommandParser.TryParse("endings", out cmd, out err));
            Assert.Equal(PlaytestVerb.Endings, cmd.Verb);
        }
    }
}
