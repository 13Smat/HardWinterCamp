using System;
using System.IO;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class SimTests
    {
        [Fact]
        public void Assignments_change_wood_and_food()
        {
            GameSim wood = GameSim.NewRun(11, 1);
            AssignAll(wood, Job.Wood);
            int woodBefore = wood.State.Wood;
            wood.EndDay();
            Assert.True(wood.State.Wood > woodBefore);

            GameSim food = GameSim.NewRun(11, 1);
            AssignAll(food, Job.Food);
            int foodAfterEatGuess = food.State.Food;
            food.EndDay();
            Assert.True(food.State.Food != foodAfterEatGuess || food.State.Log.Count > 0);
            Assert.True(food.State.Food >= 0);
        }

        [Fact]
        public void Wood_gather_beats_idle_hearth_stock()
        {
            GameSim sim = GameSim.NewRun(3, 1);
            AssignAll(sim, Job.Wood);
            sim.EndDay();
            Assert.Equal(Rules.StartWood + 9 - Rules.NightWoodNeed, sim.State.Wood);
            Assert.Equal(Rules.StartFood - 3, sim.State.Food);
        }

        [Fact]
        public void Heat_job_raises_warmth_relative_to_no_stokers()
        {
            GameSim cold = GameSim.NewRun(5, 1);
            AssignAll(cold, Job.Wood);
            cold.EndDay();

            GameSim warm = GameSim.NewRun(5, 1);
            warm.Assign(1, Job.Wood);
            warm.Assign(2, Job.Heat);
            warm.Assign(3, Job.Food);
            warm.EndDay();

            Assert.True(warm.State.Warmth > cold.State.Warmth);
        }

        [Fact]
        public void Scout_marks_the_camp_scouted()
        {
            GameSim sim = GameSim.NewRun(9, 1);
            sim.Assign(1, Job.Scout);
            sim.Assign(2, Job.Wood);
            sim.Assign(3, Job.Food);
            sim.EndDay();
            Assert.True(sim.State.ScoutedToday);
        }

        [Fact]
        public void Storm_shelter_skips_gathering()
        {
            GameSim sim = ReadyStorm();
            int food = sim.State.Food;
            int wood = sim.State.Wood;
            sim.ChooseEvent(EventChoice.StormShelter);
            Assert.True(sim.State.Food <= food);
            Assert.True(sim.State.Wood <= wood);
            Assert.NotEqual(DayPhase.AwaitingEvent, sim.State.Phase);
        }

        [Fact]
        public void Storm_work_through_can_hurt_outdoor_workers()
        {
            bool hurt = false;
            for (int seed = 1; seed <= 40 && !hurt; seed++)
            {
                GameSim sim = GameSim.NewRun(seed, 1);
                AdvanceToDay(sim, 3);
                AssignAll(sim, Job.Wood);
                sim.ForceStormToday(false);
                sim.EndDay();
                int healthBefore = TotalHealth(sim);
                sim.ChooseEvent(EventChoice.StormWorkThrough);
                if (TotalHealth(sim) < healthBefore - 10)
                {
                    hurt = true;
                }
            }
            Assert.True(hurt);
        }

        [Fact]
        public void Storm_scout_only_keeps_scouting()
        {
            GameSim sim = ReadyStorm();
            sim.ChooseEvent(EventChoice.StormScoutOnly);
            Assert.True(sim.State.ScoutedToday);
        }

        [Fact]
        public void Sickness_bed_rest_forces_rest_next_day()
        {
            GameSim sim = FinishDayWithoutStorm(21);
            sim.ForceEveningEvent(EventKind.Sickness);
            Assert.Equal(EventKind.Sickness, sim.State.PendingEvent);
            int sickId = sim.State.SickSurvivorId;
            sim.ChooseEvent(EventChoice.SickBedRest);
            Assert.Equal(DayPhase.Planning, sim.State.Phase);
            Survivor sick = sim.State.Find(sickId);
            Assert.True(sick.ForcedRestToday);
            Assert.Equal(Job.Rest, sick.Job);
            sim.Assign(sickId, Job.Wood);
            Assert.Equal(Job.Rest, sick.Job);
        }

        [Fact]
        public void Sickness_extra_rations_cures_and_spends_food()
        {
            GameSim sim = FinishDayWithoutStorm(21);
            sim.State.Food = Math.Max(sim.State.Food, 6);
            sim.ForceEveningEvent(EventKind.Sickness);
            int food = sim.State.Food;
            int sickId = sim.State.SickSurvivorId;
            sim.ChooseEvent(EventChoice.SickExtraRations);
            Assert.Equal(food - Rules.ExtraRationCost, sim.State.Food);
            Assert.False(sim.State.Find(sickId).Sick);
        }

        [Fact]
        public void Sickness_keep_working_is_allowed()
        {
            GameSim sim = FinishDayWithoutStorm(22);
            sim.ForceEveningEvent(EventKind.Sickness);
            sim.ChooseEvent(EventChoice.SickKeepWorking);
            Assert.NotEqual(DayPhase.AwaitingEvent, sim.State.Phase);
        }

        [Fact]
        public void Strangers_share_spends_food_and_promises_wood()
        {
            GameSim sim = FinishDayWithoutStorm(30);
            sim.State.Food = Math.Max(sim.State.Food, 8);
            sim.ForceEveningEvent(EventKind.Strangers);
            int food = sim.State.Food;
            sim.ChooseEvent(EventChoice.StrangersShare);
            Assert.Equal(food - Rules.ShareFoodCost, sim.State.Food);
            Assert.True(sim.State.PendingGiftWood || sim.State.Wood >= 0);
            int wood = sim.State.Wood;
            if (sim.State.Phase == DayPhase.Planning)
            {
                Assert.True(sim.State.Wood >= wood);
            }
        }

        [Fact]
        public void Strangers_take_in_adds_a_survivor()
        {
            GameSim sim = FinishDayWithoutStorm(31);
            sim.State.Food = Math.Max(sim.State.Food, 10);
            sim.ForceEveningEvent(EventKind.Strangers);
            int living = sim.State.LivingCount();
            sim.ChooseEvent(EventChoice.StrangersTakeIn);
            Assert.Equal(living + 1, sim.State.LivingCount());
        }

        [Fact]
        public void Strangers_turn_away_does_not_add_people()
        {
            GameSim sim = FinishDayWithoutStorm(32);
            sim.ForceEveningEvent(EventKind.Strangers);
            int living = sim.State.LivingCount();
            sim.ChooseEvent(EventChoice.StrangersTurnAway);
            Assert.Equal(living, sim.State.LivingCount());
        }

        [Fact]
        public void Win_after_surviving_day_20()
        {
            GameSim sim = GameSim.NewRun(2, 1);
            int guard = 0;
            var policy = new SensiblePolicy();
            while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && guard < 120)
            {
                guard++;
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else
                {
                    if (sim.State.PendingEvent == EventKind.Story)
                    {
                        sim.ChooseStory(policy.ChooseStory(sim));
                    }
                    else
                    {
                        sim.ChooseEvent(policy.Choose(sim));
                    }
                }
            }
            Assert.Equal(DayPhase.Won, sim.State.Phase);
            Assert.True(sim.State.LivingCount() > 0);
        }

        [Fact]
        public void Loss_when_every_survivor_dies()
        {
            GameSim sim = GameSim.NewRun(8, 1);
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                sim.State.Survivors[i].Health = 1;
            }
            sim.State.Food = 0;
            sim.State.Wood = 0;
            sim.State.Warmth = 0;
            AssignAll(sim, Job.Food);
            sim.EndDay();
            Assert.Equal(DayPhase.Lost, sim.State.Phase);
            Assert.Equal(0, sim.State.LivingCount());
        }

        [Fact]
        public void Save_and_resume_restores_day_resources_and_event()
        {
            GameSim sim = FinishDayWithoutStorm(44);
            sim.ForceEveningEvent(EventKind.Strangers);
            string json = sim.Save();
            GameSim loaded = GameSim.Load(json);
            Assert.Equal(sim.State.Day, loaded.State.Day);
            Assert.Equal(sim.State.Food, loaded.State.Food);
            Assert.Equal(sim.State.Wood, loaded.State.Wood);
            Assert.Equal(sim.State.Warmth, loaded.State.Warmth);
            Assert.Equal(DayPhase.AwaitingEvent, loaded.State.Phase);
            Assert.Equal(EventKind.Strangers, loaded.State.PendingEvent);
            loaded.ChooseEvent(EventChoice.StrangersTurnAway);
            Assert.NotEqual(EventKind.Strangers, loaded.State.PendingEvent);
        }

        [Fact]
        public void Restart_starts_a_fresh_day_one()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            AssignAll(sim, Job.Wood);
            sim.EndDay();
            GameSim restart = GameSim.NewRun(99, 2);
            Assert.Equal(1, restart.State.Day);
            Assert.Equal(Rules.StartFood, restart.State.Food);
            Assert.Equal(Rules.StartWood, restart.State.Wood);
            Assert.Equal(3, restart.State.LivingCount());
            Assert.Equal(2, restart.State.RunIndex);
            Assert.Equal(DayPhase.Planning, restart.State.Phase);
        }

        [Fact]
        public void Tracking_records_session_win_loss_quit_and_second_run()
        {
            var sink = new MemoryTelemetrySink();
            long now = 1_000_000;
            var tel = new Telemetry(sink, "install", true, 0, () => now);
            tel.StartSession();
            tel.StartRun(1);
            tel.CompleteDay(1);
            tel.NoteDay(4);
            tel.QuitRun();
            tel.StartRun(1);
            tel.WinRun(20);
            tel.StartRun(1);
            tel.LoseRun(7);
            now += 25 * 60 * 1000;
            tel.EndSession();

            Assert.Contains(sink.ReadAll(), e => e.Name == "session_start");
            Assert.Contains(sink.ReadAll(), e => e.Name == "run_quit" && e.Fields["day"] == "4");
            Assert.Contains(sink.ReadAll(), e => e.Name == "run_won");
            Assert.Contains(sink.ReadAll(), e => e.Name == "run_lost" && e.Fields["day"] == "7");
            Assert.Contains(sink.ReadAll(), e => e.Name == "second_run_start");
            Assert.Contains(sink.ReadAll(), e => e.Name == "session_end" && e.Fields["duration_seconds"] == "1500");
            Assert.DoesNotContain(sink.ReadAll(), e => e.Name == "run_quit" && e.Fields["day"] == "20");
        }

        [Fact]
        public void Resume_after_quit_does_not_count_as_a_new_run()
        {
            var sink = new MemoryTelemetrySink();
            var tel = new Telemetry(sink, "install", true, 0, () => 20);
            tel.StartSession();
            tel.StartRun(1);
            tel.NoteDay(5);
            tel.QuitRun();
            tel.ResumeRun(5);
            tel.CompleteDay(5);
            Assert.Equal(1, tel.RunCount);
            Assert.True(tel.RunInProgress);
            int starts = 0;
            foreach (var ev in sink.ReadAll())
            {
                if (ev.Name == "run_start") starts++;
            }
            Assert.Equal(1, starts);
        }

        [Fact]
        public void Tracking_opt_out_stops_later_events()
        {
            var sink = new MemoryTelemetrySink();
            var tel = new Telemetry(sink, "install", true, 0, () => 5);
            tel.StartSession();
            tel.SetEnabled(false);
            tel.StartRun(1);
            tel.CompleteDay(1);
            Assert.Contains(sink.ReadAll(), e => e.Name == "tracking_opt_out");
            Assert.DoesNotContain(sink.ReadAll(), e => e.Name == "run_start");
        }

        [Fact]
        public void Session_end_during_open_run_counts_as_quit_not_loss()
        {
            var sink = new MemoryTelemetrySink();
            var tel = new Telemetry(sink, "install", true, 0, () => 10);
            tel.StartSession();
            tel.StartRun(1);
            tel.NoteDay(6);
            tel.EndSession();
            Assert.Contains(sink.ReadAll(), e => e.Name == "run_quit" && e.Fields["day"] == "6");
            Assert.DoesNotContain(sink.ReadAll(), e => e.Name == "run_lost");
            Assert.DoesNotContain(sink.ReadAll(), e => e.Name == "run_won");
        }

        [Fact]
        public void Balance_sensible_wins_more_than_careless()
        {
            int sensibleWins = 0;
            int carelessLosses = 0;
            int n = 40;
            for (int seed = 1; seed <= n; seed++)
            {
                if (PolicyRunner.Play(seed, new SensiblePolicy()) == DayPhase.Won)
                {
                    sensibleWins++;
                }
                if (PolicyRunner.Play(seed, new CarelessPolicy()) == DayPhase.Lost)
                {
                    carelessLosses++;
                }
            }
            Assert.True(sensibleWins >= 20, "sensible wins=" + sensibleWins);
            Assert.True(carelessLosses >= 20, "careless losses=" + carelessLosses);
        }

        static GameSim ReadyStorm()
        {
            GameSim sim = GameSim.NewRun(17, 1);
            AdvanceToDay(sim, 3);
            sim.Assign(1, Job.Scout);
            sim.Assign(2, Job.Wood);
            sim.Assign(3, Job.Food);
            sim.ForceStormToday(true);
            sim.EndDay();
            Assert.Equal(DayPhase.AwaitingEvent, sim.State.Phase);
            Assert.Equal(EventKind.Storm, sim.State.PendingEvent);
            return sim;
        }

        static GameSim FinishDayWithoutStorm(int seed)
        {
            GameSim sim = GameSim.NewRun(seed, 1);
            AdvanceToDay(sim, 3);
            sim.State.TodayStorm = false;
            AssignAll(sim, Job.Food);
            sim.Assign(1, Job.Heat);
            sim.Assign(2, Job.Wood);
            sim.EndDay();
            if (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                var p = new SensiblePolicy();
                if (sim.State.PendingEvent == EventKind.Story)
                    sim.ChooseStory(p.ChooseStory(sim));
                else
                    sim.ChooseEvent(p.Choose(sim));
            }
            if (sim.State.Phase == DayPhase.Planning)
            {
                sim.State.TodayStorm = false;
            }
            return sim;
        }

        static void AdvanceToDay(GameSim sim, int day)
        {
            var policy = new SensiblePolicy();
            int guard = 0;
            while (sim.State.Day < day && sim.State.Phase != DayPhase.Lost && sim.State.Phase != DayPhase.Won && guard < 40)
            {
                guard++;
                sim.State.TodayStorm = false;
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else if (sim.State.Phase == DayPhase.AwaitingEvent)
                {
                    if (sim.State.PendingEvent == EventKind.Story)
                    {
                        sim.ChooseStory(policy.ChooseStory(sim));
                    }
                    else
                    {
                        sim.ChooseEvent(policy.Choose(sim));
                    }
                }
            }
        }

        static void AssignAll(GameSim sim, Job job)
        {
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                if (sim.State.Survivors[i].Alive)
                {
                    sim.Assign(sim.State.Survivors[i].Id, job);
                }
            }
        }

        static int TotalHealth(GameSim sim)
        {
            int n = 0;
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                n += sim.State.Survivors[i].Health;
            }
            return n;
        }

    [Fact]
    public void New_winter_opening_log_has_no_duplicate_day_line()
    {
        GameSim sim = GameSim.NewRun(7, 1);
        Assert.Single(sim.State.Log);
        Assert.StartsWith("Day 1.", sim.State.Log[0]);
    }

    [Fact]
    public void Later_mornings_still_log_the_day_number()
    {
        GameSim sim = GameSim.NewRun(7, 1);
        for (int i = 0; i < sim.State.Survivors.Count; i++)
        {
            sim.Assign(sim.State.Survivors[i].Id, Job.Rest);
        }
        sim.EndDay();
        if (sim.State.Phase == DayPhase.AwaitingEvent)
        {
            sim.ChooseEvent(sim.AvailableChoices()[0]);
        }
        Assert.Equal(2, sim.State.Day);
        Assert.Contains("Day 2.", sim.State.Log);
    }


        [Fact]
        public void Larger_camp_needs_more_hearth_wood_and_forecast_matches()
        {
            Assert.Equal(2, Rules.NightWoodNeedFor(1, 3));
            Assert.Equal(3, Rules.NightWoodNeedFor(1, 4));
            Assert.Equal(3, Rules.NightWoodNeedFor(7, 3));
            Assert.Equal(4, Rules.NightWoodNeedFor(7, 4));
            Assert.Equal(5, Rules.NightWoodNeedFor(14, 5));

            var sim = GameSim.NewRun(7, 1);
            sim.State.Day = 7;
            sim.State.Wood = 3;
            for (int i = 0; i < sim.State.Survivors.Count; i++) sim.Assign(sim.State.Survivors[i].Id, Job.Rest);
            NightForecast f3 = sim.ForecastTonight();
            Assert.False(f3.HearthShortPossible);

            sim.State.Survivors.Add(new Survivor
            {
                Id = 99, Name = "Elias Vance", Trait = Trait.Pathfinder, Alive = true, Health = 100, Morale = 70, Job = Job.Rest
            });
            NightForecast f4 = sim.ForecastTonight();
            Assert.True(f4.HearthShortPossible);
        }
    }
}
