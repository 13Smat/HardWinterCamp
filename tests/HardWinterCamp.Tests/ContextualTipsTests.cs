using System;
using System.IO;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class ContextualTipsTests
    {
        [Fact]
        public void All_six_contextual_tips_have_concise_grounded_copy()
        {
            Assert.Equal(6, ContextualTips.All.Count);
            foreach (TipId id in Enum.GetValues(typeof(TipId)))
            {
                TipDef def = ContextualTips.Get(id);
                Assert.Equal(id, def.Id);
                Assert.False(string.IsNullOrWhiteSpace(def.Title));
                Assert.False(string.IsNullOrWhiteSpace(def.Body));
                Assert.True(def.Body.Length <= 220, "Tip " + id + " should stay brief and uncluttered.");
            }
        }

        [Fact]
        public void Profile_persists_seen_tips_and_tips_enabled_and_supports_reset()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "hwc-tips-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string path = Path.Combine(tempDir, "hard-winter-camp-profile.txt");
            try
            {
                PlayerProfile p = PlayerProfile.LoadOrCreate(path);
                Assert.True(p.TipsEnabled);
                Assert.True(p.ShouldShowTip(TipId.Needs));
                Assert.True(p.ShouldShowTip(TipId.CampBuild));

                p.MarkTipSeen(TipId.Needs);
                p.MarkTipSeen(TipId.CampBuild);
                p.TipsEnabled = false;
                p.Save(path);

                PlayerProfile reloaded = PlayerProfile.LoadOrCreate(path);
                Assert.False(reloaded.TipsEnabled);
                Assert.False(reloaded.ShouldShowTip(TipId.Needs));
                Assert.False(reloaded.ShouldShowTip(TipId.Difficulty));

                reloaded.TipsEnabled = true;
                Assert.False(reloaded.ShouldShowTip(TipId.Needs));
                Assert.False(reloaded.ShouldShowTip(TipId.CampBuild));
                Assert.True(reloaded.ShouldShowTip(TipId.Difficulty));

                reloaded.ResetTips();
                reloaded.Save(path);

                PlayerProfile afterReset = PlayerProfile.LoadOrCreate(path);
                Assert.True(afterReset.TipsEnabled);
                Assert.True(afterReset.ShouldShowTip(TipId.Needs));
                Assert.True(afterReset.ShouldShowTip(TipId.CampBuild));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void Legacy_profile_without_tip_keys_defaults_to_tips_enabled_and_unseen()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "hwc-legacy-profile-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string path = Path.Combine(tempDir, "hard-winter-camp-profile.txt");
            try
            {
                File.WriteAllText(path, "install_id=abc123\ntracking=1\nrun_count=2\nhas_save=0\n");
                PlayerProfile p = PlayerProfile.LoadOrCreate(path);
                Assert.True(p.TipsEnabled);
                Assert.True(p.ShouldShowTip(TipId.Difficulty));
                Assert.True(p.ShouldShowTip(TipId.SeasonTransition));
            }
            finally
            {
                if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void Play_tip_prioritizes_season_transition_then_expeditions_then_needs()
        {
            var profile = new PlayerProfile { InstallId = "t1", TipsEnabled = true };
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.PendingChapter = 0;

            Assert.Equal(TipId.Needs, ContextualTips.ActivePlayTip(sim.State, false, profile).Id);
            Assert.Equal(TipId.Expeditions, ContextualTips.ActivePlayTip(sim.State, true, profile).Id);

            sim.JumpToDayForPlaytest(21);
            sim.State.PendingChapter = 0;
            Assert.Equal(TipId.SeasonTransition, ContextualTips.ActivePlayTip(sim.State, true, profile).Id);

            profile.MarkTipSeen(TipId.SeasonTransition);
            Assert.Equal(TipId.Expeditions, ContextualTips.ActivePlayTip(sim.State, true, profile).Id);

            profile.MarkTipSeen(TipId.Expeditions);
            Assert.Equal(TipId.Needs, ContextualTips.ActivePlayTip(sim.State, true, profile).Id);

            profile.MarkTipSeen(TipId.Needs);
            Assert.Null(ContextualTips.ActivePlayTip(sim.State, true, profile));
        }

        [Fact]
        public void Drawer_and_menu_tips_respect_seen_state_and_disable_toggle()
        {
            var profile = new PlayerProfile { InstallId = "t2", TipsEnabled = true };
            Assert.Equal(TipId.Difficulty, ContextualTips.ActiveMenuTip(profile).Id);
            Assert.Equal(TipId.CampBuild, ContextualTips.ActiveDrawerTip(false, profile).Id);
            Assert.Equal(TipId.WorkshopCraft, ContextualTips.ActiveDrawerTip(true, profile).Id);

            profile.MarkTipSeen(TipId.CampBuild);
            Assert.Null(ContextualTips.ActiveDrawerTip(false, profile));
            Assert.Equal(TipId.WorkshopCraft, ContextualTips.ActiveDrawerTip(true, profile).Id);

            profile.TipsEnabled = false;
            Assert.Null(ContextualTips.ActiveMenuTip(profile));
            Assert.Null(ContextualTips.ActiveDrawerTip(true, profile));
        }
    }
}
