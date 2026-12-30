using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum BuildingId
    {
        InsulatedCabin = 0,
        Smokehouse = 1,
        TrapLine = 2,
        WellAndBarrel = 3,
        Workshop = 4,
        GardenPlot = 5,
        FishingWeir = 6,
        ShadeCanopy = 7,
        RootCellar = 8
    }

    public sealed class BuildingDef
    {
        public BuildingId Id;
        public string Key;
        public string Name;
        public int WoodCost;
        public int FoodCost;
        public int LaborDays;
        public bool SpringOnly;
        public bool SummerOnly;
        public bool AutumnOnly;
        public string EffectSummary;
        public float MapX;
        public float MapY;
    }

    public sealed class BuildingProgress
    {
        public BuildingId Id;
        public int DaysDone;
        public bool Built;

        public BuildingProgress Clone()
        {
            return new BuildingProgress { Id = Id, DaysDone = DaysDone, Built = Built };
        }
    }

    /// <summary>Data-driven camp structures and upgrades built via resources + Build labor days.</summary>
    public static class BuildingCatalog
    {
        static readonly BuildingDef[] Defs =
        {
            new BuildingDef
            {
                Id = BuildingId.InsulatedCabin,
                Key = "cabin",
                Name = "Insulated Cabin",
                WoodCost = 6,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = false,
                EffectSummary = "-1 nightly firewood (min 1) & less cold",
                MapX = 88f,
                MapY = 148f
            },
            new BuildingDef
            {
                Id = BuildingId.Smokehouse,
                Key = "smokehouse",
                Name = "Smokehouse Upgrade",
                WoodCost = 5,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = false,
                EffectSummary = "+1 food per forager every day",
                MapX = 248f,
                MapY = 126f
            },
            new BuildingDef
            {
                Id = BuildingId.TrapLine,
                Key = "traps",
                Name = "Trap Line",
                WoodCost = 4,
                FoodCost = 0,
                LaborDays = 1,
                SpringOnly = false,
                EffectSummary = "+1 passive food daily (+2 with Snares)",
                MapX = 264f,
                MapY = 82f
            },
            new BuildingDef
            {
                Id = BuildingId.WellAndBarrel,
                Key = "well",
                Name = "Rain Barrel & Well",
                WoodCost = 5,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = false,
                EffectSummary = "Halves sickness risk & boosts Garden +1",
                MapX = 124f,
                MapY = 142f
            },
            new BuildingDef
            {
                Id = BuildingId.Workshop,
                Key = "workshop",
                Name = "Workshop",
                WoodCost = 6,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = false,
                EffectSummary = "Unlocks tool, clothing & medicine crafting",
                MapX = 56f,
                MapY = 132f
            },
            new BuildingDef
            {
                Id = BuildingId.GardenPlot,
                Key = "garden",
                Name = "Spring Garden Plot",
                WoodCost = 3,
                FoodCost = 2,
                LaborDays = 2,
                SpringOnly = true,
                EffectSummary = "+2 passive fresh food daily in Spring+",
                MapX = 208f,
                MapY = 138f
            },
            new BuildingDef
            {
                Id = BuildingId.FishingWeir,
                Key = "weir",
                Name = "Creek Fishing Weir",
                WoodCost = 5,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = true,
                SummerOnly = false,
                EffectSummary = "+2 passive food daily in Spring & Summer",
                MapX = 272f,
                MapY = 104f
            },
            new BuildingDef
            {
                Id = BuildingId.ShadeCanopy,
                Key = "canopy",
                Name = "Shade Canopy & Cistern",
                WoodCost = 6,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = false,
                SummerOnly = true,
                EffectSummary = "Halves Summer heat stress & +1 morale/night",
                MapX = 144f,
                MapY = 134f
            },
            new BuildingDef
            {
                Id = BuildingId.RootCellar,
                Key = "cellar",
                Name = "Root Cellar & Larder",
                WoodCost = 6,
                FoodCost = 0,
                LaborDays = 2,
                SpringOnly = false,
                SummerOnly = false,
                AutumnOnly = true,
                EffectSummary = "+2 preserved food/day & steadier warmth in Autumn",
                MapX = 222f,
                MapY = 114f
            }
        };

        public static IReadOnlyList<BuildingDef> All { get { return Defs; } }

        public static BuildingDef Get(BuildingId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= Defs.Length) return Defs[0];
            return Defs[idx];
        }

        public static bool TryParse(string text, out BuildingId id)
        {
            id = BuildingId.InsulatedCabin;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string t = text.Trim().ToLowerInvariant();
            for (int i = 0; i < Defs.Length; i++)
            {
                if (Defs[i].Key == t || Defs[i].Id.ToString().ToLowerInvariant() == t)
                {
                    id = Defs[i].Id;
                    return true;
                }
            }
            return false;
        }

        public static BuildingProgress GetProgress(GameState state, BuildingId id)
        {
            if (state == null || state.Buildings == null) return null;
            for (int i = 0; i < state.Buildings.Count; i++)
            {
                if (state.Buildings[i].Id == id) return state.Buildings[i];
            }
            return null;
        }

        public static bool IsBuilt(GameState state, BuildingId id)
        {
            BuildingProgress p = GetProgress(state, id);
            return p != null && p.Built;
        }

        public static BuildingDef ActiveProject(GameState state)
        {
            if (state == null || state.ActiveBuildId < 0) return null;
            BuildingId id = (BuildingId)state.ActiveBuildId;
            if (IsBuilt(state, id)) return null;
            return Get(id);
        }

        public static bool CanStart(GameState state, BuildingId id, out string reason)
        {
            reason = "";
            if (state == null) { reason = "No active run."; return false; }
            if (state.Phase != DayPhase.Planning) { reason = "Build only during morning planning."; return false; }
            BuildingDef def = Get(id);
            if (IsBuilt(state, id)) { reason = "Already built."; return false; }
            if (state.ActiveBuildId == (int)id) { reason = "Already in progress."; return false; }
            if (state.ActiveBuildId >= 0) { reason = "Finish current project first."; return false; }
            if (def.SpringOnly && state.Season == Season.Winter) { reason = "Requires Spring thaw."; return false; }
            if (def.SummerOnly && state.Season != Season.Summer && state.Season != Season.Autumn) { reason = "Available in Summer."; return false; }
            if (def.AutumnOnly && state.Season != Season.Autumn) { reason = "Available in Autumn."; return false; }
            if (state.Wood < def.WoodCost) { reason = "Needs " + def.WoodCost + " wood."; return false; }
            if (state.Food < def.FoodCost) { reason = "Needs " + def.FoodCost + " food."; return false; }
            return true;
        }

        public static int PassiveDailyFood(GameState state)
        {
            if (state == null) return 0;
            int food = 0;
            if (IsBuilt(state, BuildingId.TrapLine))
            {
                food += 1;
            }
            if (state.HasTool(CraftItemId.Snares))
            {
                food += 1;
            }
            if (IsBuilt(state, BuildingId.GardenPlot) && state.Season != Season.Winter)
            {
                if (state.Season == Season.Autumn)
                {
                    // Rich autumn harvest through Day 85; tapers to 1 after first frost (Day 86+).
                    food += state.Day <= 85 ? (3 + (IsBuilt(state, BuildingId.WellAndBarrel) ? 1 : 0)) : 1;
                }
                else
                {
                    food += 2 + (IsBuilt(state, BuildingId.WellAndBarrel) ? 1 : 0);
                }
            }
            if (IsBuilt(state, BuildingId.FishingWeir) && (state.Season == Season.Spring || state.Season == Season.Summer))
            {
                food += 2;
            }
            if (IsBuilt(state, BuildingId.RootCellar) && state.Season == Season.Autumn)
            {
                food += 2;
            }
            return food;
        }

        public static int BuiltCount(GameState state)
        {
            if (state == null || state.Buildings == null) return 0;
            int n = 0;
            for (int i = 0; i < state.Buildings.Count; i++)
            {
                if (state.Buildings[i].Built) n++;
            }
            return n;
        }
    }
}
