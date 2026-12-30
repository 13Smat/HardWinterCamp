using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class NeedsTests
    {
        [Fact]
        public void Short_and_meager_rations_raise_hunger_faster_for_child()
        {
            GameSim sim = GameSim.NewRun(11, 1);
            sim.State.TodayStorm = false;
            sim.SetRations(RationLevel.Meager);
            sim.Assign(1, Job.Food);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Rest);
            sim.EndDay();

            Survivor david = sim.State.Find(1);
            Survivor milo = sim.State.Find(3);
            Assert.True(david.Hunger > 0, "Adult hunger should rise on meager rations.");
            Assert.True(milo.Hunger > david.Hunger, "Child hunger should rise faster than adult hunger.");
        }

        [Fact]
        public void Cold_rises_on_outdoor_winter_work_and_drops_on_rest()
        {
            GameSim sim = GameSim.NewRun(15, 1);
            sim.State.TodayStorm = false;
            sim.State.Warmth = 45;
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Food);
            sim.EndDay();

            Survivor david = sim.State.Find(1);
            Survivor milo = sim.State.Find(3);
            Assert.True(milo.Cold >= david.Cold, "Child working outdoors in winter should feel cold at least as strongly.");

            int coldBefore = david.Cold = 50;
            sim.State.Warmth = 75;
            if (sim.State.Phase == DayPhase.AwaitingEvent)
            {
                if (sim.State.PendingEvent == EventKind.Story) sim.ChooseStory(sim.AvailableStoryOptions()[0].Id);
                else sim.ChooseEvent(sim.AvailableChoices()[0]);
            }
            sim.Assign(1, Job.Rest);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            Assert.True(sim.State.Find(1).Cold < coldBefore, "Resting in a warm cabin should lower Cold.");
        }

        [Fact]
        public void Injury_halves_output_and_heals_faster_with_claras_nursing()
        {
            GameSim simWithClara = GameSim.NewRun(22, 1);
            simWithClara.State.TodayStorm = false;
            simWithClara.State.Find(1).Injury = 45;
            simWithClara.Assign(1, Job.Wood);
            simWithClara.Assign(2, Job.Heat);
            simWithClara.Assign(3, Job.Food);
            NightForecast injuredFc = simWithClara.ForecastTonight();

            GameSim healthySim = GameSim.NewRun(22, 1);
            healthySim.State.TodayStorm = false;
            healthySim.Assign(1, Job.Wood);
            healthySim.Assign(2, Job.Heat);
            healthySim.Assign(3, Job.Food);
            NightForecast healthyFc = healthySim.ForecastTonight();
            Assert.True(injuredFc.WoodGathered < healthyFc.WoodGathered, "Injured survivor should produce less wood.");

            simWithClara.Assign(1, Job.Rest);
            simWithClara.EndDay();
            int afterWithClara = simWithClara.State.Find(1).Injury;

            GameSim simNoClara = GameSim.NewRun(22, 1);
            simNoClara.State.TodayStorm = false;
            simNoClara.State.Find(1).Injury = 45;
            simNoClara.State.Find(2).Alive = false;
            simNoClara.Assign(1, Job.Rest);
            simNoClara.Assign(3, Job.Food);
            simNoClara.EndDay();
            int afterNoClara = simNoClara.State.Find(1).Injury;

            Assert.True(afterWithClara < afterNoClara, "Clara's nursing should heal injury faster (" + afterWithClara + " vs " + afterNoClara + ").");
        }

        [Fact]
        public void Save_and_load_preserves_hunger_cold_and_injury()
        {
            GameSim sim = GameSim.NewRun(9, 1);
            sim.State.Find(1).Hunger = 28;
            sim.State.Find(1).Cold = 41;
            sim.State.Find(1).Injury = 35;

            GameSim loaded = GameSim.Load(sim.Save());
            Survivor d = loaded.State.Find(1);
            Assert.Equal(28, d.Hunger);
            Assert.Equal(41, d.Cold);
            Assert.Equal(35, d.Injury);
            Assert.True(d.IsInjured());
        }
    }
}
