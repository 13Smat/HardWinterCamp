using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class ForecastAndRepeatTests
    {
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

        static void FinishDay(GameSim sim)
        {
            sim.EndDay();
            while (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                var choices = sim.AvailableChoices();
                sim.ChooseEvent(choices[0]);
            }
        }

        [Fact]
        public void Forecast_is_not_ready_until_everyone_is_assigned()
        {
            GameSim sim = GameSim.NewRun(11, 1);
            NightForecast before = sim.ForecastTonight();
            Assert.False(before.Ready);
            Assert.Equal(5, before.UnassignedCount);
            sim.Assign(1, Job.Wood);
            Assert.Equal(4, sim.ForecastTonight().UnassignedCount);
        }

        [Fact]
        public void Forecast_matches_the_night_when_nobody_scouts()
        {
            Job[][] plans =
            {
                new[] { Job.Wood, Job.Wood, Job.Food, Job.Heat, Job.Rest },
                new[] { Job.Food, Job.Food, Job.Food, Job.Wood, Job.Heat },
                new[] { Job.Heat, Job.Heat, Job.Heat, Job.Heat, Job.Heat },
                new[] { Job.Rest, Job.Rest, Job.Rest, Job.Rest, Job.Rest },
                new[] { Job.Wood, Job.Food, Job.Heat, Job.Rest, Job.Wood }
            };

            for (int p = 0; p < plans.Length; p++)
            {
                GameSim sim = GameSim.NewRun(21 + p, 1);
                for (int i = 0; i < plans[p].Length; i++)
                {
                    sim.Assign(sim.State.Survivors[i].Id, plans[p][i]);
                }
                NightForecast f = sim.ForecastTonight();
                Assert.True(f.Ready);
                Assert.Equal(f.FoodMin, f.FoodMax);
                Assert.Equal(f.WoodMin, f.WoodMax);
                Assert.Equal(f.WarmthMin, f.WarmthMax);
                sim.EndDay();
                Assert.Equal(f.FoodMin, sim.State.Food);
                Assert.Equal(f.WoodMin, sim.State.Wood);
                Assert.Equal(f.WarmthMin, sim.State.Warmth);
            }
        }

        [Fact]
        public void Forecast_range_contains_the_night_when_scouts_go_out()
        {
            for (int seed = 1; seed <= 40; seed++)
            {
                GameSim sim = GameSim.NewRun(seed, 1);
                sim.Assign(1, Job.Scout);
                sim.Assign(2, Job.Scout);
                sim.Assign(3, Job.Food);
                sim.Assign(4, Job.Wood);
                sim.Assign(5, Job.Heat);
                NightForecast f = sim.ForecastTonight();
                Assert.True(f.Ready);
                Assert.Equal(2, f.ScoutCount);
                sim.EndDay();
                Assert.InRange(sim.State.Food, f.FoodMin, f.FoodMax);
                Assert.InRange(sim.State.Wood, f.WoodMin, f.WoodMax);
                Assert.InRange(sim.State.Warmth, f.WarmthMin, f.WarmthMax);
            }
        }

        [Fact]
        public void Forecast_accounts_for_sick_and_low_health_halving()
        {
            GameSim sim = GameSim.NewRun(8, 1);
            sim.State.Survivors[1].Sick = true;
            sim.State.Survivors[0].Health = 30;
            AssignAll(sim, Job.Wood);
            NightForecast f = sim.ForecastTonight();
            sim.EndDay();
            Assert.Equal(f.WoodMin, sim.State.Wood);
            Assert.Equal(f.FoodMin, sim.State.Food);
            Assert.Equal(f.WarmthMin, sim.State.Warmth);
        }

        [Fact]
        public void Forecast_flags_hunger_and_a_cold_hearth()
        {
            GameSim sim = GameSim.NewRun(4, 1);
            sim.State.Food = 1;
            sim.State.Wood = 0;
            AssignAll(sim, Job.Rest);
            NightForecast f = sim.ForecastTonight();
            Assert.True(f.Ready);
            Assert.True(f.HungryPossible);
            Assert.True(f.HearthShortPossible);
            Assert.Equal(sim.State.Warmth - Rules.UnfedWarmthLoss, f.WarmthMin);
            sim.EndDay();
            Assert.Equal(f.WarmthMin, sim.State.Warmth);
            Assert.Equal(0, sim.State.Wood);
        }

        [Fact]
        public void Forecast_on_a_storm_day_is_not_ready()
        {
            GameSim sim = GameSim.NewRun(4, 1);
            AssignAll(sim, Job.Wood);
            sim.ForceStormToday(true);
            NightForecast f = sim.ForecastTonight();
            Assert.False(f.Ready);
            Assert.True(f.StormToday);
        }

        [Fact]
        public void Repeat_yesterday_is_unavailable_on_day_one()
        {
            GameSim sim = GameSim.NewRun(2, 1);
            Assert.False(sim.CanRepeatYesterday());
            Assert.Throws<System.InvalidOperationException>(() => sim.RepeatYesterday());
        }

        [Fact]
        public void Repeat_yesterday_restores_jobs_and_rests_the_sick()
        {
            GameSim sim = GameSim.NewRun(2, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Heat);
            sim.Assign(4, Job.Scout);
            sim.Assign(5, Job.Rest);
            FinishDay(sim);
            Assert.Equal(2, sim.State.Day);
            Assert.True(sim.CanRepeatYesterday());
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                Assert.Equal(Job.Unassigned, sim.State.Survivors[i].Job);
            }

            sim.State.Survivors[2].Sick = true;
            sim.State.Survivors[4].Alive = false;
            sim.RepeatYesterday();
            Assert.Equal(Job.Wood, sim.State.Find(1).Job);
            Assert.Equal(Job.Food, sim.State.Find(2).Job);
            Assert.Equal(Job.Rest, sim.State.Find(3).Job);
            Assert.Equal(Job.Scout, sim.State.Find(4).Job);
            Assert.Equal(Job.Unassigned, sim.State.Find(5).Job);
        }

        [Fact]
        public void Repeat_yesterday_keeps_forced_rest()
        {
            GameSim sim = GameSim.NewRun(2, 1);
            AssignAll(sim, Job.Wood);
            FinishDay(sim);
            Survivor forced = sim.State.Find(2);
            forced.ForcedRestToday = true;
            forced.Job = Job.Rest;
            sim.RepeatYesterday();
            Assert.Equal(Job.Rest, forced.Job);
            Assert.Equal(Job.Wood, sim.State.Find(1).Job);
        }

        [Fact]
        public void Previous_jobs_survive_save_and_load()
        {
            GameSim sim = GameSim.NewRun(2, 1);
            sim.Assign(1, Job.Heat);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Food);
            sim.Assign(4, Job.Scout);
            sim.Assign(5, Job.Wood);
            FinishDay(sim);
            GameSim loaded = GameSim.Load(sim.Save());
            Assert.True(loaded.CanRepeatYesterday());
            loaded.RepeatYesterday();
            Assert.Equal(Job.Heat, loaded.State.Find(1).Job);
            Assert.Equal(Job.Scout, loaded.State.Find(4).Job);
        }

        [Fact]
        public void Old_saves_without_previous_jobs_still_load()
        {
            GameSim sim = GameSim.NewRun(2, 1);
            string json = sim.Save().Replace(",\"previousJob\":\"Unassigned\"", "");
            GameSim loaded = GameSim.Load(json);
            Assert.Equal(1, loaded.State.Day);
            Assert.False(loaded.CanRepeatYesterday());
        }
    }
}
