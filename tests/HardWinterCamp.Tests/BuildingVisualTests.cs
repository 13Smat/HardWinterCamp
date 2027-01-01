using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class BuildingVisualTests
    {
        [Fact]
        public void Smokehouse_and_cabin_insulation_appear_only_after_they_are_built()
        {
            GameSim sim = GameSim.NewRun(41, 1);
            Assert.False(CampBuildingVisuals.ShowSmokehouse(sim.State));
            Assert.False(CampBuildingVisuals.ShowCabinInsulation(sim.State));
            Assert.False(CampBuildingVisuals.ShowSmokehouse(null));

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Smokehouse, DaysDone = 1, Built = false });
            Assert.False(CampBuildingVisuals.ShowSmokehouse(sim.State));

            BuildingCatalog.GetProgress(sim.State, BuildingId.Smokehouse).Built = true;
            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.InsulatedCabin, DaysDone = 2, Built = true });

            Assert.True(CampBuildingVisuals.ShowSmokehouse(sim.State));
            Assert.True(CampBuildingVisuals.ShowCabinInsulation(sim.State));
        }

        [Fact]
        public void Woodpile_rows_follow_the_wood_stock_buckets()
        {
            Assert.Equal(0, CampBuildingVisuals.WoodpileRows(0));
            Assert.Equal(1, CampBuildingVisuals.WoodpileRows(1));
            Assert.Equal(1, CampBuildingVisuals.WoodpileRows(7));
            Assert.Equal(2, CampBuildingVisuals.WoodpileRows(8));
            Assert.Equal(2, CampBuildingVisuals.WoodpileRows(19));
            Assert.Equal(4, CampBuildingVisuals.WoodpileRows(20));
            Assert.Equal(4, CampBuildingVisuals.WoodpileRows(65));
        }
    }
}
