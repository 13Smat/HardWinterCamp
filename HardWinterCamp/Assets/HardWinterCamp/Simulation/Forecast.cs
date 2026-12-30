using System;

namespace HardWinterCamp.Simulation
{
    /// <summary>
    /// Expected resources at the end of tonight, computed from the current assignments.
    /// Min and max differ only when scouts can find supplies. Storm days are not forecast,
    /// because the storm choice changes the night.
    /// </summary>
    public sealed class NightForecast
    {
        public bool Ready;
        public bool StormToday;
        public int UnassignedCount;

        public int FoodGathered;
        public int WoodGathered;
        public int HeatWoodUsed;
        public int HeatGain;
        public int Eaters;
        public int MealsEaten;

        public int FoodMin;
        public int FoodMax;
        public int WoodMin;
        public int WoodMax;
        public int WarmthMin;
        public int WarmthMax;

        /// <summary>Scout finds can add 0 to 2 food or 0 to 2 wood per scout.</summary>
        public int ScoutCount;

        public bool HungryPossible;
        public bool HearthShortPossible;
        public bool ColdPossible;
        public bool FreezePossible;
    }

    public static class Forecast
    {
        public static NightForecast ForTonight(GameState state)
        {
            var forecast = new NightForecast();
            forecast.StormToday = state.TodayStorm;
            forecast.Eaters = state.LivingCount();

            int unassigned = 0;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && s.Job == Job.Unassigned)
                {
                    unassigned++;
                }
            }
            forecast.UnassignedCount = unassigned;
            forecast.Ready = unassigned == 0 && forecast.Eaters > 0 && state.Phase == DayPhase.Planning && !state.TodayStorm;
            if (!forecast.Ready)
            {
                return forecast;
            }

            int woodGain = 0;
            int foodGain = 0;
            int heatGain = 0;
            int heatWood = 0;
            int scouts = 0;

            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!s.Alive)
                {
                    continue;
                }

                int yieldDiv = 1;
                if (s.Sick || s.Health < 40 || s.IsInjured())
                {
                    yieldDiv = 2;
                }
                int moralePenalty = s.Morale <= Rules.LowMoraleThreshold ? 1 : 0;

                if (s.Job == Job.Wood)
                {
                    int baseYield = s.IsChild ? Rules.ChildWoodYield : Rules.WoodYield;
                    int gain = baseYield + (s.Trait == Trait.Woodwise ? 1 : 0) + (state.HasTool(CraftItemId.AxeUpgrade) ? 1 : 0);
                    if (state.ScoutedToday)
                    {
                        gain += 1;
                    }
                    gain = Math.Max(1, gain - moralePenalty);
                    woodGain += gain / yieldDiv;
                }
                else if (s.Job == Job.Food)
                {
                    int baseYield = s.IsChild ? Rules.ChildFoodYield : Rules.FoodYield;
                    int gain = baseYield + (s.Trait == Trait.Forager ? 1 : 0);
                    if (state.Season == Season.Spring)
                    {
                        gain += Rules.SpringFoodForageBonus;
                    }
                    if (state.HasBuilding(BuildingId.Smokehouse))
                    {
                        gain += 1;
                    }
                    if (state.ScoutedToday)
                    {
                        gain += 1;
                    }
                    gain = Math.Max(1, gain - moralePenalty);
                    foodGain += gain / yieldDiv;
                }
                else if (s.Job == Job.Heat)
                {
                    int baseHeat = s.IsChild ? Rules.ChildHeatGain : Rules.HeatGain;
                    int gain = s.Sick ? baseHeat / 2 : baseHeat;
                    if (s.Trait == Trait.Hearthwise)
                    {
                        gain += 4;
                    }
                    if (state.Wood - heatWood >= Rules.HeatWoodCost)
                    {
                        heatWood += Rules.HeatWoodCost;
                        heatGain += gain;
                    }
                }
                else if (s.Job == Job.Scout)
                {
                    scouts++;
                }
            }

            foodGain += BuildingCatalog.PassiveDailyFood(state);
            forecast.FoodGathered = foodGain;
            forecast.WoodGathered = woodGain;
            forecast.HeatWoodUsed = heatWood;
            forecast.HeatGain = heatGain;
            forecast.ScoutCount = scouts;

            ExpeditionSiteDef expDef = ExpeditionCatalog.Get(ExpeditionCatalog.EffectiveSite(state));
            int scoutFoodCap = Math.Max(2, expDef.FoodMax);
            int scoutWoodCap = Math.Max(2, expDef.WoodMax);
            int foodAfterMin = state.Food + foodGain;
            int foodAfterMax = foodAfterMin + scoutFoodCap * scouts;
            int woodAfterMin = state.Wood + woodGain - heatWood;
            int woodAfterMax = woodAfterMin + scoutWoodCap * scouts;

            int eaters = forecast.Eaters;
            int foodNeed = Rules.RationFoodCost(eaters, state.Rations);
            int fedMin = Math.Min(foodAfterMin, foodNeed);
            int fedMax = Math.Min(foodAfterMax, foodNeed);
            forecast.MealsEaten = fedMin;
            forecast.FoodMin = foodAfterMin - fedMin;
            forecast.FoodMax = foodAfterMax - fedMax;
            forecast.HungryPossible = foodAfterMin < foodNeed;

            int nightWood = Rules.NightWoodNeedFor(state.Day, eaters);
            if (state.HasBuilding(BuildingId.InsulatedCabin)) nightWood = Math.Max(1, nightWood - 1);
            int fedLoss = Rules.FedWarmthLossForDay(state.Day);
            bool hearthFedMin = woodAfterMin >= nightWood;
            bool hearthFedMax = woodAfterMax >= nightWood;
            forecast.WoodMin = hearthFedMin ? woodAfterMin - nightWood : 0;
            forecast.WoodMax = hearthFedMax ? woodAfterMax - nightWood : 0;
            forecast.HearthShortPossible = !hearthFedMin;

            int unfedLoss = state.Season == Season.Winter ? Rules.UnfedWarmthLoss : 10;
            int warmthLow = state.Warmth + heatGain - (hearthFedMin ? fedLoss : unfedLoss);
            int warmthHigh = state.Warmth + heatGain - (hearthFedMax ? fedLoss : unfedLoss);
            forecast.WarmthMin = Clamp(warmthLow);
            forecast.WarmthMax = Clamp(warmthHigh);
            forecast.ColdPossible = forecast.WarmthMin < Rules.ColdThreshold;
            forecast.FreezePossible = forecast.WarmthMin <= 0;
            return forecast;
        }

        static int Clamp(int value)
        {
            if (value < 0) return 0;
            if (value > 100) return 100;
            return value;
        }
    }
}
