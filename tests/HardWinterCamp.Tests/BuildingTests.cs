using System;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class BuildingTests
    {
        [Fact]
        public void Starting_and_completing_building_spends_resources_and_applies_bonuses()
        {
            GameSim sim = GameSim.NewRun(14, 1);
            sim.State.TodayStorm = false;
            sim.State.Wood = 14;
            sim.State.Food = 14;

            sim.StartBuilding(BuildingId.TrapLine);
            Assert.Equal(10, sim.State.Wood);
            Assert.Equal((int)BuildingId.TrapLine, sim.State.ActiveBuildId);

            sim.Assign(1, Job.Build);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Food);
            sim.EndDay();

            Assert.True(sim.State.HasBuilding(BuildingId.TrapLine));
            Assert.Equal(-1, sim.State.ActiveBuildId);
            Assert.Equal(1, BuildingCatalog.PassiveDailyFood(sim.State));
        }

        [Fact]
        public void Garden_plot_requires_spring_and_produces_passive_food_with_well_bonus()
        {
            GameSim sim = GameSim.NewRun(18, 1);
            string reason;
            Assert.False(BuildingCatalog.CanStart(sim.State, BuildingId.GardenPlot, out reason));

            sim.JumpToSpringForPlaytest();
            sim.State.Wood = 12;
            sim.State.Food = 12;
            Assert.True(BuildingCatalog.CanStart(sim.State, BuildingId.GardenPlot, out reason));

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.GardenPlot, DaysDone = 2, Built = true });
            Assert.Equal(2, BuildingCatalog.PassiveDailyFood(sim.State));

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.WellAndBarrel, DaysDone = 2, Built = true });
            Assert.Equal(3, BuildingCatalog.PassiveDailyFood(sim.State));
        }

        [Fact]
        public void Insulated_cabin_reduces_nightly_wood_in_forecast_and_sim()
        {
            GameSim sim = GameSim.NewRun(21, 1);
            sim.State.Day = 8;
            sim.State.TodayStorm = false;
            sim.State.Wood = 12;
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Food);
            NightForecast before = sim.ForecastTonight();

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.InsulatedCabin, DaysDone = 2, Built = true });
            NightForecast after = sim.ForecastTonight();
            Assert.True(after.WoodMin > before.WoodMin, "Insulated Cabin should reduce nightly wood consumption.");
        }

        [Fact]
        public void Save_and_load_preserves_building_progress_and_active_project()
        {
            GameSim sim = GameSim.NewRun(30, 1);
            sim.State.Wood = 20;
            sim.StartBuilding(BuildingId.Workshop);
            BuildingCatalog.GetProgress(sim.State, BuildingId.Workshop).DaysDone = 1;

            GameSim loaded = GameSim.Load(sim.Save());
            Assert.Equal((int)BuildingId.Workshop, loaded.State.ActiveBuildId);
            BuildingProgress p = BuildingCatalog.GetProgress(loaded.State, BuildingId.Workshop);
            Assert.NotNull(p);
            Assert.Equal(1, p.DaysDone);
            Assert.False(p.Built);
        }
    }
}
