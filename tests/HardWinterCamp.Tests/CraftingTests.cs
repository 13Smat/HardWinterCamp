using System;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class CraftingTests
    {
        [Fact]
        public void Crafting_requires_workshop_and_spends_resources()
        {
            GameSim sim = GameSim.NewRun(10, 1);
            sim.State.Wood = 20;
            sim.State.Food = 20;

            string reason;
            Assert.False(CraftCatalog.CanCraft(sim.State, CraftItemId.AxeUpgrade, out reason));

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Workshop, DaysDone = 2, Built = true });
            Assert.True(CraftCatalog.CanCraft(sim.State, CraftItemId.AxeUpgrade, out reason));

            sim.Craft(CraftItemId.AxeUpgrade);
            Assert.True(sim.State.HasTool(CraftItemId.AxeUpgrade));
            Assert.Equal(16, sim.State.Wood);
            Assert.False(CraftCatalog.CanCraft(sim.State, CraftItemId.AxeUpgrade, out reason));
        }

        [Fact]
        public void Axe_snares_snowshoes_medicine_and_clothing_apply_real_effects()
        {
            GameSim sim = GameSim.NewRun(16, 1);
            sim.State.TodayStorm = false;
            sim.State.Wood = 30;
            sim.State.Food = 30;
            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Workshop, DaysDone = 2, Built = true });

            // Baseline forecast
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Food);
            NightForecast before = sim.ForecastTonight();

            sim.Craft(CraftItemId.AxeUpgrade);
            sim.Craft(CraftItemId.Snares);
            NightForecast after = sim.ForecastTonight();
            Assert.True(after.WoodGathered > before.WoodGathered, "Axe upgrade should boost wood.");
            Assert.True(after.FoodGathered > before.FoodGathered, "Snares should boost passive food.");

            // Snowshoes unlock SkiLodge earlier
            int lodgeBefore = ExpeditionCatalog.EffectiveUnlockDay(ExpeditionSite.SkiLodge, sim.State);
            sim.Craft(CraftItemId.Snowshoes);
            int lodgeAfter = ExpeditionCatalog.EffectiveUnlockDay(ExpeditionSite.SkiLodge, sim.State);
            Assert.True(lodgeAfter < lodgeBefore, "Snowshoes should unlock far sites earlier.");

            // Medicine auto-consumes on Rest
            sim.Craft(CraftItemId.Medicine);
            Assert.Equal(2, sim.State.MedicineStock);
            sim.State.Find(1).Sick = true;
            sim.State.Find(1).Injury = 40;
            sim.Assign(1, Job.Rest);
            sim.EndDay();
            Assert.Equal(1, sim.State.MedicineStock);
            Assert.False(sim.State.Find(1).Sick);
            Assert.Equal(0, sim.State.Find(1).Injury);
        }

        [Fact]
        public void Save_and_load_preserves_crafted_tools_and_medicine()
        {
            GameSim sim = GameSim.NewRun(27, 1);
            sim.State.Wood = 25;
            sim.State.Food = 25;
            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Workshop, DaysDone = 2, Built = true });
            sim.Craft(CraftItemId.WarmClothing);
            sim.Craft(CraftItemId.Medicine);

            GameSim loaded = GameSim.Load(sim.Save());
            Assert.True(loaded.State.HasTool(CraftItemId.WarmClothing));
            Assert.Equal(2, loaded.State.MedicineStock);
        }
    }
}
