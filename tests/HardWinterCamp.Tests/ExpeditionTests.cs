using System;
using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class ExpeditionTests
    {
        [Fact]
        public void SitesUnlockProgressivelyAndTopoMapUnlocksMineEarly()
        {
            var sim = GameSim.NewRun(42, 1);
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.FrozenCreek, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.StrandedBus, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.RangerStation, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.SkiLodge, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.OldMine, sim.State));

            sim.State.Day = 3;
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.StrandedBus, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.RangerStation, sim.State));

            sim.State.Day = 5;
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.RangerStation, sim.State));

            sim.State.Day = 8;
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.SkiLodge, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.OldMine, sim.State));

            sim.State.Day = 9;
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.OldMine, sim.State));
            sim.State.AddFlag("exp_ranger_map");
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.OldMine, sim.State));
        }

        [Fact]
        public void SetExpeditionRejectsLockedSiteAndAcceptsUnlocked()
        {
            var sim = GameSim.NewRun(7, 1);
            Assert.Throws<InvalidOperationException>(() => sim.SetExpedition(ExpeditionSite.OldMine));

            sim.State.Day = 5;
            sim.SetExpedition(ExpeditionSite.RangerStation);
            Assert.Equal(ExpeditionSite.RangerStation, sim.State.SelectedExpedition);
        }

        [Fact]
        public void MiloStillCannotScoutAnyExpedition()
        {
            var sim = GameSim.NewRun(11, 1);
            Survivor milo = sim.State.Survivors.Find(s => s.IsChild);
            Assert.NotNull(milo);
            Assert.Throws<InvalidOperationException>(() => sim.Assign(milo.Id, Job.Scout));
        }

        [Fact]
        public void AllExpeditionSitesProduceWrittenOutcomesAndOneTimeDiscoveries()
        {
            foreach (ExpeditionSiteDef def in ExpeditionCatalog.Sites)
            {
                var foundDiscovery = false;
                var foundSupplies = false;
                var foundEmpty = false;

                for (int seed = 1; seed <= 80; seed++)
                {
                    var sim = GameSim.NewRun(seed, 1);
                    sim.State.Day = 12;
                    Survivor david = sim.State.Survivors[0];
                    var rng = new SeededRng((uint)(seed * 97 + (int)def.Id * 13));
                    ExpeditionResult res = ExpeditionCatalog.Resolve(def.Id, david, sim.State, rng, false);

                    Assert.False(string.IsNullOrWhiteSpace(res.ReportText));
                    Assert.Contains("David", res.ReportText);
                    Assert.False(string.IsNullOrWhiteSpace(res.LogLine));

                    if (res.FoundDiscovery)
                    {
                        foundDiscovery = true;
                        Assert.False(string.IsNullOrWhiteSpace(res.DiscoveryFlag));
                        sim.State.AddFlag(res.DiscoveryFlag);
                        // Second roll should never repeat the same primary discovery flag
                        var rng2 = new SeededRng((uint)(seed * 97 + (int)def.Id * 13));
                        ExpeditionResult res2 = ExpeditionCatalog.Resolve(def.Id, david, sim.State, rng2, false);
                        Assert.NotEqual(res.DiscoveryFlag, res2.DiscoveryFlag);
                    }
                    else if (res.FoundSupplies)
                    {
                        foundSupplies = true;
                    }
                    else
                    {
                        foundEmpty = true;
                    }
                }

                Assert.True(foundDiscovery, "Expected discovery for " + def.Name);
                Assert.True(foundSupplies, "Expected supplies for " + def.Name);
                Assert.True(foundEmpty, "Expected empty return for " + def.Name);
            }
        }

        [Fact]
        public void ScoutingWritesLastExpeditionReportAndPersistsInSaveCodec()
        {
            var sim = GameSim.NewRun(19, 1);
            sim.State.Day = 3;
            sim.SetExpedition(ExpeditionSite.StrandedBus);
            sim.Assign(1, Job.Scout);
            sim.Assign(2, Job.Wood);
            sim.Assign(3, Job.Heat);
            sim.EndDay();

            Assert.Equal("Stranded Bus", sim.State.LastExpeditionSiteName);
            Assert.False(string.IsNullOrWhiteSpace(sim.State.LastExpeditionReport));

            string json = sim.Save();
            GameSim loaded = GameSim.Load(json);
            Assert.Equal(ExpeditionSite.StrandedBus, loaded.State.SelectedExpedition);
            Assert.Equal("Stranded Bus", loaded.State.LastExpeditionSiteName);
            Assert.Equal(sim.State.LastExpeditionReport, loaded.State.LastExpeditionReport);
        }

        [Fact]
        public void PlaytestCommandParsesExpeditionSites()
        {
            PlaytestCommand cmd;
            string err;
            Assert.True(PlaytestCommandParser.TryParse("expedition ranger", out cmd, out err));
            Assert.Equal(PlaytestVerb.Expedition, cmd.Verb);
            Assert.Equal(ExpeditionSite.RangerStation, cmd.ExpeditionSite);

            Assert.True(PlaytestCommandParser.TryParse("expedition mine", out cmd, out err));
            Assert.Equal(ExpeditionSite.OldMine, cmd.ExpeditionSite);

            Assert.False(PlaytestCommandParser.TryParse("expedition mars", out cmd, out err));
        }

        [Fact]
        public void RangerRadioTubeUnlocksDay10RadioVariant()
        {
            var sim = GameSim.NewRun(5, 1);
            sim.State.Day = 10;
            sim.State.AddFlag("exp_ranger_radio");
            StoryBeatDef beat = StoryCatalog.FindBeat("act2_signal");
            Assert.NotNull(beat);
            string body = beat.ResolveBody(sim.State);
            Assert.Contains("Ranger Station", body);
        }
    }
}
