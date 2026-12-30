using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum CraftItemId
    {
        Snares = 0,
        Snowshoes = 1,
        AxeUpgrade = 2,
        Medicine = 3,
        WarmClothing = 4,
        FishingLine = 5,
        SunHatAndCanteen = 6,
        SaltAndSmokeCuring = 7,
        HuntingBow = 8
    }

    public sealed class CraftRecipeDef
    {
        public CraftItemId Id;
        public string Key;
        public string Name;
        public int WoodCost;
        public int FoodCost;
        public bool IsConsumable;
        public int ConsumableYield;
        public string EffectSummary;
    }

    /// <summary>Data-driven Workshop crafting recipes for tools, cold gear, and medicine.</summary>
    public static class CraftCatalog
    {
        static readonly CraftRecipeDef[] Defs =
        {
            new CraftRecipeDef
            {
                Id = CraftItemId.Snares,
                Key = "snares",
                Name = "Wire Snares",
                WoodCost = 3,
                FoodCost = 0,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "+1 passive daily food (stacks with Trap Line)"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.Snowshoes,
                Key = "snowshoes",
                Name = "Ash Snowshoes",
                WoodCost = 4,
                FoodCost = 0,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "Far sites unlock 3d earlier, +15% finds, half injury risk"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.AxeUpgrade,
                Key = "axe",
                Name = "Honed Felling Axe",
                WoodCost = 4,
                FoodCost = 0,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "+1 wood per chopper every day"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.Medicine,
                Key = "medicine",
                Name = "Medicine Poultices (x2)",
                WoodCost = 2,
                FoodCost = 1,
                IsConsumable = true,
                ConsumableYield = 2,
                EffectSummary = "Auto-used on Rest to cure sickness or heal +25 Injury"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.WarmClothing,
                Key = "clothing",
                Name = "Wool & Fur Gear",
                WoodCost = 3,
                FoodCost = 2,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "Halves outdoor Cold gain & cuts nightly Cold by -6"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.FishingLine,
                Key = "line",
                Name = "Creek Tackle & Hooks",
                WoodCost = 2,
                FoodCost = 1,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "+1 food per forager in Spring & Summer"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.SunHatAndCanteen,
                Key = "canteen",
                Name = "Canvas Canteens & Hats",
                WoodCost = 3,
                FoodCost = 0,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "Halves Summer heat gain & lowers storm injury risk"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.SaltAndSmokeCuring,
                Key = "curing",
                Name = "Salt & Smoke Rack",
                WoodCost = 4,
                FoodCost = 2,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "+1 food per forager in Autumn & preserves stores"
            },
            new CraftRecipeDef
            {
                Id = CraftItemId.HuntingBow,
                Key = "bow",
                Name = "Yew Hunting Bow",
                WoodCost = 5,
                FoodCost = 0,
                IsConsumable = false,
                ConsumableYield = 0,
                EffectSummary = "+2 food when foraging or scouting in Autumn"
            }
        };

        public static IReadOnlyList<CraftRecipeDef> All { get { return Defs; } }

        public static CraftRecipeDef Get(CraftItemId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= Defs.Length) return Defs[0];
            return Defs[idx];
        }

        public static bool TryParse(string text, out CraftItemId id)
        {
            id = CraftItemId.Snares;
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

        public static bool HasItem(GameState state, CraftItemId id)
        {
            if (state == null || state.CraftedTools == null) return false;
            return state.CraftedTools.Contains((int)id);
        }

        public static bool CanCraft(GameState state, CraftItemId id, out string reason)
        {
            reason = "";
            if (state == null) { reason = "No active run."; return false; }
            if (state.Phase != DayPhase.Planning) { reason = "Craft only during morning planning."; return false; }
            if (!state.HasBuilding(BuildingId.Workshop)) { reason = "Requires Workshop first."; return false; }
            CraftRecipeDef def = Get(id);
            if (!def.IsConsumable && HasItem(state, id)) { reason = "Already crafted."; return false; }
            if (state.Wood < def.WoodCost) { reason = "Needs " + def.WoodCost + " wood."; return false; }
            if (state.Food < def.FoodCost) { reason = "Needs " + def.FoodCost + " food."; return false; }
            return true;
        }
    }
}
