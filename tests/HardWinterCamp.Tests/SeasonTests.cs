using System;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class SeasonTests
    {
        [Fact]
        public void Calendar_maps_winter_and_spring_days_and_labels()
        {
            Assert.Equal(Season.Winter, SeasonCalendar.SeasonForDay(1));
            Assert.Equal(Season.Winter, SeasonCalendar.SeasonForDay(20));
            Assert.Equal(Season.Spring, SeasonCalendar.SeasonForDay(21));
            Assert.Equal(Season.Spring, SeasonCalendar.SeasonForDay(35));
            Assert.Equal(1, SeasonCalendar.DayOfSeason(21));
            Assert.Equal(15, SeasonCalendar.DayOfSeason(35));
            Assert.Equal("Winter Day 1/20", SeasonCalendar.ShortDayLabel(1));
            Assert.Equal("Spring Day 1/25", SeasonCalendar.ShortDayLabel(21));
            Assert.Equal("Spring Day 16/25", SeasonCalendar.ShortDayLabel(36));
            Assert.Equal("Spring Day 25/25", SeasonCalendar.ShortDayLabel(45));
            Assert.Equal(0, SeasonCalendar.VisualStage(20));
            Assert.Equal(1, SeasonCalendar.VisualStage(21));
            Assert.Equal(2, SeasonCalendar.VisualStage(28));
        }

        [Fact]
        public void Surviving_day_20_transitions_into_spring_instead_of_ending()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Day = Rules.WinterDays;
            sim.State.Food = 18;
            sim.State.Wood = 18;
            sim.State.Warmth = 70;
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                if (sim.State.Survivors[i].Alive) sim.Assign(sim.State.Survivors[i].Id, Job.Food);
            }
            sim.EndDay();
            if (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                if (sim.State.PendingEvent == EventKind.Story)
                {
                    var opts = sim.AvailableStoryOptions();
                    sim.ChooseStory(opts[0].Id);
                }
                else
                {
                    var ch = sim.AvailableChoices();
                    sim.ChooseEvent(ch[0]);
                }
            }
            Assert.Equal(DayPhase.Planning, sim.State.Phase);
            Assert.Equal(21, sim.State.Day);
            Assert.Equal(Season.Spring, sim.State.Season);
            Assert.Equal(4, sim.State.Act);
            Assert.Equal(4, sim.State.PendingChapter);
            Assert.NotEqual(EndingId.None, sim.State.WinterEnding);
        }

        [Fact]
        public void Spring_foraging_gives_bonus_and_uses_less_firewood()
        {
            Assert.True(Rules.NightWoodNeedFor(21, 3) < Rules.NightWoodNeedFor(14, 3));
            Assert.True(Rules.FedWarmthLossForDay(28) < Rules.FedWarmthLossForDay(14));

            GameSim winterSim = GameSim.NewRun(12, 1);
            winterSim.State.Day = 5;
            winterSim.State.Season = Season.Winter;
            winterSim.State.TodayStorm = false;
            for (int i = 0; i < winterSim.State.Survivors.Count; i++)
                winterSim.Assign(winterSim.State.Survivors[i].Id, Job.Food);
            NightForecast winterFc = winterSim.ForecastTonight();

            GameSim springSim = GameSim.NewRun(12, 1);
            springSim.State.Day = 23;
            springSim.State.Season = Season.Spring;
            springSim.State.TodayStorm = false;
            for (int i = 0; i < springSim.State.Survivors.Count; i++)
                springSim.Assign(springSim.State.Survivors[i].Id, Job.Food);
            NightForecast springFc = springSim.ForecastTonight();

            Assert.True(springFc.FoodGathered > winterFc.FoodGathered, "Spring foraging should yield bonus food.");
        }

        [Fact]
        public void Spring_story_beats_exist_and_epilogue_triggers_on_day_35()
        {
            Assert.NotNull(StoryCatalog.BeatForDay(null, 21));
            Assert.NotNull(StoryCatalog.BeatForDay(null, 24));
            Assert.NotNull(StoryCatalog.BeatForDay(null, 27));
            Assert.NotNull(StoryCatalog.BeatForDay(null, 30));
            Assert.NotNull(StoryCatalog.BeatForDay(null, 33));

            GameSim sim = GameSim.NewRun(5, 1);
            sim.JumpToSpringForPlaytest();
            sim.State.Day = SeasonCalendar.AutumnEndDay;
            sim.State.Season = Season.Autumn;
            sim.State.Food = 20;
            sim.State.Wood = 15;
            sim.State.Warmth = 75;
            for (int i = 0; i < sim.State.Survivors.Count; i++)
                sim.Assign(sim.State.Survivors[i].Id, Job.Food);
            sim.EndDay();
            if (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                if (sim.State.PendingEvent == EventKind.Story)
                    sim.ChooseStory(sim.AvailableStoryOptions()[0].Id);
                else
                    sim.ChooseEvent(sim.AvailableChoices()[0]);
            }
            Assert.Equal(DayPhase.Won, sim.State.Phase);
            Assert.Equal(SeasonCalendar.AutumnEndDay, sim.State.Day);
            Assert.False(sim.State.ReachedSpringDemoEnd);
            Assert.NotEqual(EndingId.None, sim.State.Ending);
            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(sim.State);
            Assert.False(string.IsNullOrWhiteSpace(ep.Title));
            Assert.NotEmpty(ep.Paragraphs);
        }

        [Fact]
        public void SaveCodec_migrates_v2_saves_and_rejects_corrupt_or_future_versions()
        {
            GameSim sim = GameSim.NewRun(19, 1);
            sim.State.Day = 9;
            string v3Json = sim.Save();
            string v2Json = v3Json.Replace("\"version\":3", "\"version\":2").Replace(",\"season\":0", "");
            GameState migrated = SaveCodec.Read(v2Json);
            Assert.Equal(3, migrated.Version);
            Assert.Equal(Season.Winter, migrated.Season);
            Assert.Equal(9, migrated.Day);

            string futureJson = v3Json.Replace("\"version\":3", "\"version\":99");
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Read(futureJson));
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Read(""));
            Assert.Throws<InvalidOperationException>(() => SaveCodec.Read("{bad json"));
        }

        [Fact]
        public void Full_campaign_sensible_policy_reaches_spring_demo_end()
        {
            int wins = 0;
            var policy = new SensiblePolicy();
            for (int seed = 1; seed <= 20; seed++)
            {
                RunSummary r = PolicyRunner.PlayCampaign(seed, policy);
                if (r.Phase == DayPhase.Won) wins++;
            }
            Assert.True(wins >= 10, "Sensible policy should complete Winter + Full Spring reliably (got " + wins + "/20).");
        }

        [Fact]
        public void Late_spring_days_36_to_45_have_grounded_story_beats_and_options()
        {
            GameSim sim = GameSim.NewRun(11, 1);
            int[] lateDays = { 36, 39, 42, 45 };
            foreach (int day in lateDays)
            {
                sim.JumpToDayForPlaytest(day);
                StoryBeatDef beat = StoryCatalog.BeatForDay(sim.State, day);
                Assert.NotNull(beat);
                Assert.True(beat.Options.Count >= 3, "Day " + day + " should offer 3 meaningful choices");
                Assert.False(string.IsNullOrWhiteSpace(beat.Title));
                Assert.False(string.IsNullOrWhiteSpace(beat.DefaultBody));
            }
        }

        [Fact]
        public void Spring_transitions_into_summer_with_chapter_5_and_all_summer_beats_valid()
        {
            GameSim sim = GameSim.NewRun(17, 1);
            sim.JumpToDayForPlaytest(SeasonCalendar.SpringFullEndDay);
            sim.Assign(1, Job.Food);
            sim.Assign(2, Job.Wood);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            while (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                if (sim.State.PendingEvent == EventKind.Story)
                    sim.ChooseStory(sim.AvailableStoryOptions()[0].Id);
                else
                    sim.ChooseEvent(sim.AvailableChoices()[0]);
            }
            Assert.Equal(SeasonCalendar.SummerStartDay, sim.State.Day);
            Assert.Equal(Season.Summer, sim.State.Season);
            Assert.Equal(5, sim.State.PendingChapter);
            Assert.Equal("Summer Day 1/25", SeasonCalendar.ShortDayLabel(46));
            Assert.Equal("Summer Day 25/25", SeasonCalendar.ShortDayLabel(70));
            Assert.Equal(3, SeasonCalendar.VisualStage(46));

            int[] summerBeatDays = { 46, 49, 53, 58, 61, 64, 67, 70 };
            foreach (int d in summerBeatDays)
            {
                sim.JumpToDayForPlaytest(d);
                StoryBeatDef beat = StoryCatalog.BeatForDay(sim.State, d);
                Assert.NotNull(beat);
                Assert.True(beat.Options.Count >= 3, "Summer Day " + d + " should have 3 options");
            }
            Assert.Equal(6, StoryCatalog.ChapterStartingOnDay(58).Act);
        }

        [Fact]
        public void Summer_buildings_and_recipes_provide_food_and_heat_mitigation()
        {
            GameSim sim = GameSim.NewRun(23, 1);
            sim.JumpToDayForPlaytest(48);
            sim.State.Wood = 30;
            sim.State.Food = 20;
            sim.StartBuilding(BuildingId.FishingWeir);
            Assert.Equal(0, BuildingCatalog.PassiveDailyFood(sim.State));
            BuildingCatalog.GetProgress(sim.State, BuildingId.FishingWeir).Built = true;
            sim.State.ActiveBuildId = -1;
            Assert.Equal(2, BuildingCatalog.PassiveDailyFood(sim.State));

            sim.StartBuilding(BuildingId.ShadeCanopy);
            BuildingCatalog.GetProgress(sim.State, BuildingId.ShadeCanopy).Built = true;
            sim.State.ActiveBuildId = -1;

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Workshop, DaysDone = 2, Built = true });
            sim.Craft(CraftItemId.FishingLine);
            sim.Craft(CraftItemId.SunHatAndCanteen);
            Assert.True(sim.State.HasTool(CraftItemId.FishingLine));
            Assert.True(sim.State.HasTool(CraftItemId.SunHatAndCanteen));
        }

        [Fact]
        public void Spring_moderate_warmth_does_not_trigger_winter_frost_chill()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                GameSim sim = GameSim.NewRun(seed, 1);
                sim.JumpToDayForPlaytest(30);
                sim.State.Warmth = 40;
                sim.State.Food = 20;
                sim.State.Wood = 20;
                sim.Assign(1, Job.Food);
                sim.Assign(2, Job.Food);
                sim.Assign(3, Job.Food);
                sim.EndDay();
                foreach (string line in sim.State.Log)
                {
                    Assert.DoesNotContain("deep chill in the frost", line);
                }
            }
        }

        [Fact]
        public void Mountain_snow_line_recedes_from_winter_to_summer_and_returns_in_late_autumn()
        {
            float winterNear = SeasonCalendar.MountainSnowLine(0, false);
            float thawNear = SeasonCalendar.MountainSnowLine(1, false);
            float springNear = SeasonCalendar.MountainSnowLine(2, false);
            float summerNear = SeasonCalendar.MountainSnowLine(3, false);
            float earlyAutumnNear = SeasonCalendar.MountainSnowLine(4, false);
            float lateAutumnNear = SeasonCalendar.MountainSnowLine(5, false);

            Assert.True(winterNear > thawNear);
            Assert.True(thawNear > springNear);
            Assert.True(springNear > summerNear);
            Assert.Equal(0f, summerNear);
            Assert.Equal(0f, earlyAutumnNear);
            Assert.True(lateAutumnNear > 0.1f && lateAutumnNear < winterNear);
        }

        [Fact]
        public void Wildfire_smoke_day_detection_flags_day58_through_66_and_summer_storms()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(50);
            Assert.False(SeasonCalendar.IsWildfireSmokeDay(sim.State));
            sim.State.TodayStorm = true;
            Assert.True(SeasonCalendar.IsWildfireSmokeDay(sim.State));

            sim.JumpToDayForPlaytest(58);
            sim.State.TodayStorm = false;
            Assert.True(SeasonCalendar.IsWildfireSmokeDay(sim.State));

            sim.JumpToDayForPlaytest(30);
            sim.State.TodayStorm = true;
            Assert.False(SeasonCalendar.IsWildfireSmokeDay(sim.State));
        }

        [Fact]
        public void Summer_zero_warmth_does_not_deal_winter_freeze_damage()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(50);
            sim.State.Wood = 0;
            sim.State.Warmth = 0;
            sim.State.Food = 20;
            int hpBefore = sim.State.Survivors[0].Health;
            sim.Assign(1, Job.Rest);
            sim.Assign(2, Job.Rest);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            Assert.True(sim.State.Survivors[0].Health >= hpBefore, "Summer night at Warmth 0 should not freeze survivors.");
        }

        [Fact]
        public void Spring_damp_chill_is_gentler_than_deep_winter_freeze()
        {
            GameSim winterSim = GameSim.NewRun(11, 1);
            winterSim.State.Wood = 0;
            winterSim.State.Warmth = 0;
            winterSim.State.Food = 20;
            winterSim.Assign(1, Job.Food);
            winterSim.Assign(2, Job.Food);
            winterSim.Assign(3, Job.Rest);
            winterSim.EndDay();
            int winterLoss = 100 - winterSim.State.Survivors[0].Health;

            GameSim springSim = GameSim.NewRun(11, 1);
            springSim.JumpToDayForPlaytest(32);
            springSim.State.Wood = 0;
            springSim.State.Warmth = 0;
            springSim.State.Food = 20;
            springSim.Assign(1, Job.Food);
            springSim.Assign(2, Job.Food);
            springSim.Assign(3, Job.Rest);
            springSim.EndDay();
            int springLoss = 100 - springSim.State.Survivors[0].Health;

            Assert.True(springLoss < winterLoss, "Spring damp chill (" + springLoss + ") should be gentler than deep winter freeze (" + winterLoss + ").");
        }

        [Fact]
        public void Autumn_season_days_71_to_95_have_chapters_and_eight_grounded_story_beats()
        {
            Assert.Equal(Season.Autumn, SeasonCalendar.SeasonForDay(71));
            Assert.Equal(Season.Autumn, SeasonCalendar.SeasonForDay(95));
            Assert.Equal(7, StoryCatalog.ActForDay(71));
            Assert.Equal(8, StoryCatalog.ActForDay(86));
            Assert.Equal("Chapter 7: The Turning Leaves", StoryCatalog.ChapterStartingOnDay(71).Title);
            Assert.Equal("Chapter 8: First Frost", StoryCatalog.ChapterStartingOnDay(86).Title);

            int[] expectedDays = { 73, 76, 79, 82, 86, 89, 92, 95 };
            for (int i = 0; i < expectedDays.Length; i++)
            {
                StoryBeatDef beat = StoryCatalog.BeatForDay(expectedDays[i]);
                Assert.NotNull(beat);
                Assert.True(beat.Options.Count >= 2, "Beat on day " + expectedDays[i] + " needs at least 2 options.");
                Assert.Equal(beat.Id, StoryCatalog.FindBeat(beat.Id).Id);
            }
        }

        [Fact]
        public void Autumn_garden_harvest_root_cellar_and_recipes_boost_autumn_food()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(72);
            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.GardenPlot, DaysDone = 2, Built = true });
            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.RootCellar, DaysDone = 2, Built = true });
            int earlyPassive = BuildingCatalog.PassiveDailyFood(sim.State);
            Assert.True(earlyPassive >= 5, "Garden autumn harvest (3) + Root Cellar (2) should give >= 5 passive food.");

            sim.State.Day = 88;
            int lateFrostPassive = BuildingCatalog.PassiveDailyFood(sim.State);
            Assert.Equal(3, lateFrostPassive); // Garden tapers to 1 + Root Cellar 2

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Workshop, DaysDone = 2, Built = true });
            sim.State.Wood = 20;
            sim.State.Food = 20;
            sim.Craft(CraftItemId.SaltAndSmokeCuring);
            sim.Craft(CraftItemId.HuntingBow);
            Assert.True(sim.State.HasTool(CraftItemId.SaltAndSmokeCuring));
            Assert.True(sim.State.HasTool(CraftItemId.HuntingBow));
        }

        [Fact]
        public void Autumn_final_decision_shapes_campaign_epilogue_and_choices_that_mattered()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(95);
            sim.State.AddFlag("autumn_waystation_pact");
            sim.State.Ending = EndingId.TheOpenDoor;
            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(sim.State);
            Assert.Contains("Waystation", ep.Subtitle);
            Assert.Contains(ep.Paragraphs, p => p.Contains("waystation"));
            var choices = StoryCatalog.ChoicesThatMattered(sim.State);
            Assert.Contains(choices, c => c.Contains("waystation"));
        }
    }
}
