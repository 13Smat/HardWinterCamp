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

        [Fact]
        public void SeasonalSitesPartitionCleanlyAndAutoRollEffectiveSite()
        {
            Assert.Equal(5, ExpeditionCatalog.SitesForSeason(Season.Winter).Length);
            Assert.Equal(3, ExpeditionCatalog.SitesForSeason(Season.Spring).Length);
            Assert.Equal(3, ExpeditionCatalog.SitesForSeason(Season.Summer).Length);
            Assert.Equal(4, ExpeditionCatalog.SitesForSeason(Season.Autumn).Length);

            var sim = GameSim.NewRun(17, 1);
            Assert.Equal(ExpeditionSite.FrozenCreek, ExpeditionCatalog.EffectiveSite(sim.State));

            sim.JumpToDayForPlaytest(21);
            Assert.Equal(ExpeditionSite.FloodedLoggingRoad, ExpeditionCatalog.EffectiveSite(sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.FrozenCreek, sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.AbandonedOrchard, sim.State));

            sim.JumpToDayForPlaytest(23);
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.AbandonedOrchard, sim.State));
            sim.SetExpedition(ExpeditionSite.AbandonedOrchard);
            Assert.Equal(ExpeditionSite.AbandonedOrchard, sim.State.SelectedExpedition);

            sim.JumpToDayForPlaytest(46);
            Assert.Equal(ExpeditionSite.FireLookout, ExpeditionCatalog.EffectiveSite(sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.AbandonedOrchard, sim.State));

            sim.JumpToDayForPlaytest(71);
            Assert.Equal(ExpeditionSite.AutumnHuntingGrounds, ExpeditionCatalog.EffectiveSite(sim.State));
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.FireLookout, sim.State));
        }

        [Fact]
        public void SeasonalDiscoveryUnlocksAndStoryPayoffsWorkAcrossYear()
        {
            var sim = GameSim.NewRun(23, 1);
            sim.JumpToDayForPlaytest(25);
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.WashoutBridge, sim.State));
            sim.State.AddFlag("exp_spring_culvert_tools");
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.WashoutBridge, sim.State));

            sim.JumpToDayForPlaytest(51);
            Assert.False(ExpeditionCatalog.IsUnlocked(ExpeditionSite.DryTimberBurn, sim.State));
            sim.State.AddFlag("exp_summer_lookout_log");
            Assert.True(ExpeditionCatalog.IsUnlocked(ExpeditionSite.DryTimberBurn, sim.State));

            StoryBeatDef smoke = StoryCatalog.FindBeat("summer_smoke_ridge");
            Assert.NotNull(smoke);
            Assert.Contains("Fire Lookout weather log", smoke.ResolveDisplayBody(sim.State));

            var res = new ExpeditionResult { ReportText = "Checked the lookout." };
            string f = ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.FireLookout, sim.State, res, "Elias Vance");
            Assert.Equal(ExpeditionPayoffs.SummerLookoutCompass, f);
            Assert.Contains("brass sighting compass", res.ReportText);
            sim.State.AddFlag(f);
            Assert.Equal("", ExpeditionCatalog.TryLaterDiscovery(ExpeditionSite.FireLookout, sim.State, res, "Elias Vance"));

            PlaytestCommand cmd;
            string err;
            Assert.True(PlaytestCommandParser.TryParse("expedition orchard", out cmd, out err));
            Assert.Equal(ExpeditionSite.AbandonedOrchard, cmd.ExpeditionSite);
            Assert.True(PlaytestCommandParser.TryParse("expedition lookout", out cmd, out err));
            Assert.Equal(ExpeditionSite.FireLookout, cmd.ExpeditionSite);
            Assert.True(PlaytestCommandParser.TryParse("expedition hunt", out cmd, out err));
            Assert.Equal(ExpeditionSite.AutumnHuntingGrounds, cmd.ExpeditionSite);
            Assert.True(PlaytestCommandParser.TryParse("expedition autumnmine", out cmd, out err));
            Assert.Equal(ExpeditionSite.OldMineAutumn, cmd.ExpeditionSite);
        }
    }
}
