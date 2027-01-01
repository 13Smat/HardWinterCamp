using HardWinterCamp.Simulation;

namespace HardWinterCamp.Simulation
{
    /// <summary>Maps camp build state and wood stock onto the 3D camp structures.</summary>
    public static class CampBuildingVisuals
    {
        /// <summary>The smokehouse stands in the 3D camp only after the smokehouse upgrade is built.</summary>
        public static bool ShowSmokehouse(GameState state)
        {
            return state != null && state.HasBuilding(BuildingId.Smokehouse);
        }

        /// <summary>Extra wall boards and a deeper snow cap appear on the main cabin after insulation.</summary>
        public static bool ShowCabinInsulation(GameState state)
        {
            return state != null && state.HasBuilding(BuildingId.InsulatedCabin);
        }

        /// <summary>
        /// Woodpile rows shown for the current wood stock.
        /// 0 empty, 1 low, 2 medium, 3 full. Matches the 2D woodpile buckets.
        /// </summary>
        public static int WoodpileRows(int wood)
        {
            int bucket = CampSceneLayout.WoodpileBucket(wood);
            if (bucket <= 0) return 0;
            if (bucket == 1) return 1;
            if (bucket == 2) return 2;
            return 4;
        }
    }
}
