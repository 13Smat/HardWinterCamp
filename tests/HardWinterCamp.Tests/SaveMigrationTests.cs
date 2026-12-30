using System.Linq;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class SaveMigrationTests
    {
        const string PreSeasonsV2Fixture =
            "{\"version\":2,\"seed\":7,\"rngState\":12345678,\"runIndex\":1,\"day\":11,\"act\":2," +
            "\"pendingChapter\":0,\"pendingJournal\":false,\"phase\":0,\"food\":14,\"wood\":12,\"warmth\":68," +
            "\"familyBond\":70,\"todayStorm\":false,\"stormWarned\":false,\"scoutedToday\":false," +
            "\"pendingGiftWood\":false,\"sickForcedRestTonight\":false,\"sickSurvivorId\":0,\"pendingEvent\":0," +
            "\"pendingStoryId\":\"\",\"lastStoryOutcome\":\"\",\"ending\":0,\"dayResolved\":false,\"outcomeReason\":\"\"," +
            "\"survivors\":[" +
              "{\"id\":1,\"name\":\"David Mercer\",\"trait\":1,\"age\":38,\"isChild\":false,\"isFamily\":true,\"backstory\":\"\",\"health\":92,\"morale\":72,\"consecutiveWorkDays\":2,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":1}," +
              "{\"id\":2,\"name\":\"Clara Mercer\",\"trait\":2,\"age\":36,\"isChild\":false,\"isFamily\":true,\"backstory\":\"\",\"health\":95,\"morale\":74,\"consecutiveWorkDays\":1,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":3}," +
              "{\"id\":3,\"name\":\"Milo Mercer\",\"trait\":0,\"age\":11,\"isChild\":true,\"isFamily\":true,\"backstory\":\"\",\"health\":96,\"morale\":70,\"consecutiveWorkDays\":0,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":5}," +
              "{\"id\":4,\"name\":\"Elias Vance\",\"trait\":3,\"age\":54,\"isChild\":false,\"isFamily\":false,\"backstory\":\"\",\"health\":90,\"morale\":68,\"consecutiveWorkDays\":1,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":4}" +
            "]," +
            "\"log\":[\"Day 11. Frost along the sill.\"]," +
            "\"storyFlags\":[\"radio_repaired\",\"elias_joined\"]," +
            "\"journal\":[]}";

        const string EarlySpringV3Fixture =
            "{\"version\":3,\"difficulty\":1,\"seed\":19,\"rngState\":98765432,\"runIndex\":2,\"day\":25,\"season\":1,\"act\":4," +
            "\"pendingChapter\":0,\"pendingJournal\":false,\"phase\":0,\"food\":18,\"wood\":16,\"warmth\":76," +
            "\"familyBond\":74,\"todayStorm\":false,\"stormWarned\":false,\"scoutedToday\":false," +
            "\"pendingGiftWood\":false,\"sickForcedRestTonight\":false,\"sickSurvivorId\":0,\"pendingEvent\":0," +
            "\"pendingStoryId\":\"\",\"lastStoryOutcome\":\"\",\"rations\":0,\"meagerRationDays\":0," +
            "\"selectedExpedition\":0,\"lastExpeditionSiteName\":\"\",\"lastExpeditionReport\":\"\"," +
            "\"ending\":0,\"winterEnding\":1,\"reachedSpringDemoEnd\":false,\"dayResolved\":false,\"outcomeReason\":\"\"," +
            "\"activeBuildId\":-1,\"medicineStock\":2," +
            "\"survivors\":[" +
              "{\"id\":1,\"name\":\"David Mercer\",\"trait\":1,\"age\":38,\"isChild\":false,\"isFamily\":true,\"backstory\":\"\",\"health\":94,\"morale\":76,\"hunger\":10,\"cold\":4,\"injury\":0,\"consecutiveWorkDays\":1,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":1}," +
              "{\"id\":2,\"name\":\"Clara Mercer\",\"trait\":2,\"age\":36,\"isChild\":false,\"isFamily\":true,\"backstory\":\"\",\"health\":96,\"morale\":78,\"hunger\":8,\"cold\":2,\"injury\":0,\"consecutiveWorkDays\":1,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":2}," +
              "{\"id\":3,\"name\":\"Milo Mercer\",\"trait\":0,\"age\":11,\"isChild\":true,\"isFamily\":true,\"backstory\":\"\",\"health\":98,\"morale\":80,\"hunger\":5,\"cold\":0,\"injury\":0,\"consecutiveWorkDays\":0,\"sick\":false,\"alive\":true,\"job\":0,\"forcedRestTomorrow\":false,\"forcedRestToday\":false,\"previousJob\":5}" +
            "]," +
            "\"log\":[\"Day 25. Mud along the creek bank.\"]," +
            "\"storyFlags\":[\"radio_repaired\"]," +
            "\"journal\":[]," +
            "\"buildings\":[{\"id\":0,\"daysDone\":2,\"built\":true},{\"id\":4,\"daysDone\":2,\"built\":true}]," +
            "\"craftedTools\":[2]}";

        const string PreExpeditionsV1Fixture =
            "{\"version\":1,\"seed\":3,\"rngState\":555555,\"runIndex\":1,\"day\":14,\"act\":3," +
            "\"pendingChapter\":0,\"pendingJournal\":false,\"phase\":0,\"food\":12,\"wood\":10,\"warmth\":62," +
            "\"familyBond\":66,\"pendingEvent\":0,\"ending\":0,\"dayResolved\":false,\"legacyUnusedField\":{\"a\":1,\"b\":[2,3]}," +
            "\"survivors\":[" +
              "{\"id\":1,\"name\":\"David Mercer\",\"trait\":1,\"age\":38,\"isChild\":false,\"isFamily\":true,\"health\":88,\"morale\":68,\"alive\":true,\"job\":0}," +
              "{\"id\":2,\"name\":\"Clara Mercer\",\"trait\":2,\"age\":36,\"isChild\":false,\"isFamily\":true,\"health\":90,\"morale\":70,\"alive\":true,\"job\":0}," +
              "{\"id\":3,\"name\":\"Milo Mercer\",\"trait\":0,\"age\":11,\"isChild\":true,\"isFamily\":true,\"health\":92,\"morale\":69,\"alive\":true,\"job\":0}" +
            "]," +
            "\"log\":[\"Day 14.\"],\"storyFlags\":[],\"journal\":[]}";

        [Fact]
        public void Pre_seasons_v2_save_migrates_defaults_and_continues_play_cleanly()
        {
            GameSim sim = GameSim.Load(PreSeasonsV2Fixture);
            GameState s = sim.State;

            Assert.Equal(3, s.Version);
            Assert.Equal(Season.Winter, s.Season);
            Assert.Equal(11, s.Day);
            Assert.Equal(DifficultyMode.Ironwood, s.Difficulty);
            Assert.Equal(-1, s.ActiveBuildId);
            Assert.Equal(RationLevel.Full, s.Rations);
            Assert.Equal(4, s.Survivors.Count);
            Assert.All(s.Survivors, p =>
            {
                Assert.Equal(0, p.Hunger);
                Assert.Equal(0, p.Cold);
                Assert.Equal(0, p.Injury);
            });
            Assert.NotNull(s.Buildings);
            Assert.NotNull(s.CraftedTools);

            // Assign everyone (including a scout) and advance a day cleanly.
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Rest);
            sim.Assign(4, Job.Scout);
            sim.EndDay();
            ResolvePendingIfNeeded(sim);

            Assert.Equal(12, sim.State.Day);
            string resaved = sim.Save();
            GameSim reloaded = GameSim.Load(resaved);
            Assert.Equal(12, reloaded.State.Day);
            Assert.Equal(3, reloaded.State.Version);
        }

        [Fact]
        public void Early_spring_v3_save_maps_legacy_winter_expedition_to_spring_and_preserves_camp_progress()
        {
            GameSim sim = GameSim.Load(EarlySpringV3Fixture);
            GameState s = sim.State;

            Assert.Equal(Season.Spring, s.Season);
            Assert.Equal(25, s.Day);
            Assert.Equal(DifficultyMode.Story, s.Difficulty);
            Assert.True(s.HasBuilding(BuildingId.InsulatedCabin));
            Assert.True(s.HasBuilding(BuildingId.Workshop));
            Assert.True(s.HasTool(CraftItemId.AxeUpgrade));
            Assert.Equal(2, s.MedicineStock);

            // Legacy selectedExpedition=0 (FrozenCreek) must map cleanly to a Spring site.
            ExpeditionSite effective = ExpeditionCatalog.EffectiveSite(s);
            Assert.Equal(Season.Spring, ExpeditionCatalog.Get(effective).Season);
            Assert.True(ExpeditionCatalog.IsUnlocked(effective, s));

            sim.Assign(1, Job.Scout);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            ResolvePendingIfNeeded(sim);

            Assert.Equal(26, sim.State.Day);
            Assert.Equal(Season.Spring, sim.State.Season);
        }

        [Fact]
        public void Pre_expeditions_v1_save_with_unknown_fields_migrates_and_scouts_cleanly()
        {
            GameSim sim = GameSim.Load(PreExpeditionsV1Fixture);
            GameState s = sim.State;

            Assert.Equal(3, s.Version);
            Assert.Equal(Season.Winter, s.Season);
            Assert.Equal(14, s.Day);

            ExpeditionSite site = ExpeditionCatalog.EffectiveSite(s);
            Assert.Equal(Season.Winter, ExpeditionCatalog.Get(site).Season);
            Assert.True(ExpeditionCatalog.IsUnlocked(site, s));

            sim.Assign(1, Job.Scout);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            ResolvePendingIfNeeded(sim);

            Assert.Equal(15, sim.State.Day);
        }

        static void ResolvePendingIfNeeded(GameSim sim)
        {
            if (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                if (sim.State.PendingEvent == EventKind.Story)
                {
                    var opts = sim.AvailableStoryOptions();
                    sim.ChooseStory(opts[0].Id);
                }
                else
                {
                    var choices = sim.AvailableChoices();
                    sim.ChooseEvent(choices[0]);
                }
            }
        }
    }
}
