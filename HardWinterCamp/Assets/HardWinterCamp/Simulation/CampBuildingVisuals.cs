using HardWinterCamp.Simulation;

namespace HardWinterCamp.Simulation
{
    /// <summary>Which garden model the 3D camp shows.</summary>
    public enum GardenVariant
    {
        Winter,
        Summer
    }

    /// <summary>Maps camp build state and wood stock onto the 3D camp structures.</summary>
    public static class CampBuildingVisuals
    {
        /// <summary>The smokehouse stands in the 3D camp only after the smokehouse upgrade is built.</summary>
        public static bool ShowSmokehouse(GameState state)
        {
            return IsShown(state, BuildingId.Smokehouse);
        }

        /// <summary>Extra wall boards and a deeper snow cap appear on the main cabin after insulation.</summary>
        public static bool ShowCabinInsulation(GameState state)
        {
            return IsShown(state, BuildingId.InsulatedCabin);
        }

        /// <summary>
        /// A built structure stands in the 3D camp only once its construction is finished.
        /// A project still in progress (labor days partly done) stays hidden.
        /// </summary>
        public static bool IsShown(GameState state, BuildingId id)
        {
            return state != null && BuildingCatalog.IsBuilt(state, id);
        }

        /// <summary>
        /// Winter garden beds lie under snow and mulch. Spring and Summer show growing plants.
        /// Autumn keeps the summer beds while the harvest lasts (through Day 85) and turns to the
        /// winter beds after the first frost.
        /// </summary>
        public static GardenVariant GardenFor(Season season, int day)
        {
            if (season == Season.Winter) return GardenVariant.Winter;
            if (season == Season.Autumn && day > 85) return GardenVariant.Winter;
            return GardenVariant.Summer;
        }

        public static GardenVariant GardenFor(GameState state)
        {
            if (state == null) return GardenVariant.Winter;
            return GardenFor(state.Season, state.Day);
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
