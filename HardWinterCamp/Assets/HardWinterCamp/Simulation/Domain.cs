using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum Job
    {
        Unassigned = 0,
        Wood = 1,
        Food = 2,
        Heat = 3,
        Scout = 4,
        Rest = 5
    }

    public enum DayPhase
    {
        Planning = 0,
        AwaitingEvent = 1,
        Won = 2,
        Lost = 3
    }

    public enum EventKind
    {
        None = 0,
        Storm = 1,
        Sickness = 2,
        Strangers = 3
    }

    public enum EventChoice
    {
        StormShelter = 1,
        StormWorkThrough = 2,
        StormScoutOnly = 3,
        SickBedRest = 4,
        SickKeepWorking = 5,
        SickExtraRations = 6,
        StrangersShare = 7,
        StrangersTurnAway = 8,
        StrangersTakeIn = 9
    }

    public enum Trait
    {
        Steady = 0,
        Woodwise = 1,
        Forager = 2,
        Pathfinder = 3,
        Hearthwise = 4,
        Newcomer = 5
    }

    public static class Rules
    {
        public const int WinterDays = 20;
        public const int StartFood = 14;
        public const int StartWood = 10;
        public const int StartWarmth = 62;
        public const int MaxSurvivors = 6;
        public const int WoodYield = 3;
        public const int FoodYield = 2;
        public const int HeatGain = 10;
        public const int HeatWoodCost = 1;
        public const int NightWoodNeed = 2;
        public const int FedWarmthLoss = 8;
        public const int UnfedWarmthLoss = 22;
        public const int ColdThreshold = 35;
        public const int ColdDamage = 8;
        public const int FreezeDamage = 18;
        public const int StarveDamage = 18;
        public const int RestHeal = 12;
        public const int SickWorkDamage = 6;
        public const int SickRestDamage = 2;
        public const int ShareFoodCost = 4;
        public const int ExtraRationCost = 3;
        public const int TakeInFoodNeed = 6;
        public const int StormShelterWood = 3;
    }

    public sealed class Survivor
    {
        public int Id;
        public string Name;
        public Trait Trait;
        public int Health;
        public bool Sick;
        public bool Alive;
        public Job Job;
        public bool ForcedRestTomorrow;
        public bool ForcedRestToday;
        public Job PreviousJob;

        public Survivor Clone()
        {
            return new Survivor
            {
                Id = Id,
                Name = Name,
                Trait = Trait,
                Health = Health,
                Sick = Sick,
                Alive = Alive,
                Job = Job,
                ForcedRestTomorrow = ForcedRestTomorrow,
                ForcedRestToday = ForcedRestToday,
                PreviousJob = PreviousJob
            };
        }
    }

    public sealed class GameState
    {
        public int Version = 1;
        public int Seed;
        public uint RngState;
        public int RunIndex;
        public int Day;
        public DayPhase Phase;
        public int Food;
        public int Wood;
        public int Warmth;
        public bool TodayStorm;
        public bool StormWarned;
        public bool ScoutedToday;
        public bool PendingGiftWood;
        public bool SickForcedRestTonight;
        public int SickSurvivorId;
        public EventKind PendingEvent;
        public bool DayResolved;
        public string OutcomeReason;
        public List<Survivor> Survivors = new List<Survivor>();
        public List<string> Log = new List<string>();

        public GameState Clone()
        {
            var copy = new GameState
            {
                Version = Version,
                Seed = Seed,
                RngState = RngState,
                RunIndex = RunIndex,
                Day = Day,
                Phase = Phase,
                Food = Food,
                Wood = Wood,
                Warmth = Warmth,
                TodayStorm = TodayStorm,
                StormWarned = StormWarned,
                ScoutedToday = ScoutedToday,
                PendingGiftWood = PendingGiftWood,
                SickForcedRestTonight = SickForcedRestTonight,
                SickSurvivorId = SickSurvivorId,
                PendingEvent = PendingEvent,
                DayResolved = DayResolved,
                OutcomeReason = OutcomeReason
            };
            for (int i = 0; i < Survivors.Count; i++)
            {
                copy.Survivors.Add(Survivors[i].Clone());
            }
            copy.Log.AddRange(Log);
            return copy;
        }

        public int LivingCount()
        {
            int n = 0;
            for (int i = 0; i < Survivors.Count; i++)
            {
                if (Survivors[i].Alive)
                {
                    n++;
                }
            }
            return n;
        }

        public Survivor Find(int id)
        {
            for (int i = 0; i < Survivors.Count; i++)
            {
                if (Survivors[i].Id == id)
                {
                    return Survivors[i];
                }
            }
            return null;
        }
    }

    public sealed class SeededRng
    {
        public uint State;

        public SeededRng(uint state)
        {
            State = state == 0 ? 1u : state;
        }

        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                throw new ArgumentOutOfRangeException("maxExclusive");
            }
            State = State * 1664525u + 1013904223u;
            return (int)(State % (uint)maxExclusive);
        }

        public bool Chance(int percent)
        {
            if (percent <= 0)
            {
                return false;
            }
            if (percent >= 100)
            {
                return true;
            }
            return Next(100) < percent;
        }
    }
}
