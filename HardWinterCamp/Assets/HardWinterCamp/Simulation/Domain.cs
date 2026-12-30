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
        Rest = 5,
        Build = 6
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
        Strangers = 3,
        Story = 4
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

    public enum DifficultyMode
    {
        Ironwood = 0,
        Story = 1
    }

    public enum RationLevel
    {
        Full = 0,
        Short = 1,
        Meager = 2
    }

    public enum Trait
    {
        Steady = 0,
        Woodwise = 1,
        Forager = 2,
        Pathfinder = 3,
        Hearthwise = 4,
        Newcomer = 5,
        Child = 6
    }

    public static class Rules
    {
        public const int WinterDays = 20;
        public const int CampaignEndDay = SeasonCalendar.PlayableCampaignEndDay;
        public const int SpringFoodForageBonus = 1;
        public const int SummerFoodForageBonus = 2;
        public const int AutumnFoodForageBonus = 1;
        public const int StartFood = 11;
        public const int StartWood = 10;
        public const int StartWarmth = 60;
        public const int StartMorale = 70;
        public const int StartFamilyBond = 65;
        public const int MaxSurvivors = 6;
        public const int WoodYield = 3;
        public const int FoodYield = 3;
        public const int HeatGain = 11;
        public const int ChildWoodYield = 2;
        public const int ChildFoodYield = 2;
        public const int ChildHeatGain = 8;

        public static int RationFoodCost(int eaters, RationLevel rations)
        {
            if (eaters <= 0) return 0;
            if (rations == RationLevel.Short) return Math.Max(1, (eaters + 1) / 2);
            if (rations == RationLevel.Meager) return Math.Max(1, eaters / 3);
            return eaters;
        }

        public static int NightWoodNeedForDay(int day)
        {
            return NightWoodNeedFor(day, 3);
        }

        /// <summary>Base hearth wood rises in Act 2; heating both cabins for 4+ survivors takes +1 wood/night.</summary>
        public static int NightWoodNeedFor(int day, int livingCount)
        {
            if (day >= 86)
            {
                // Late Autumn / First Frost: stoves draw steady wood again.
                return livingCount >= 5 ? 3 : 2;
            }
            if (day >= SeasonCalendar.AutumnStartDay)
            {
                // Early Autumn: crisp evenings, modest stove draw.
                return livingCount >= 5 ? 2 : 1;
            }
            if (day >= SeasonCalendar.SummerStartDay)
            {
                // High summer: just cooking and an evening watch fire.
                return 1;
            }
            if (day > WinterDays)
            {
                // Spring thaw: stove needs far less wood than deep winter.
                int springBase = 1;
                if (day <= 27 && livingCount >= 5) springBase += 1;
                return springBase;
            }
            int baseWood = day >= 7 ? 3 : NightWoodNeed;
            if (livingCount >= 5 && day >= 14) baseWood += 2;
            else if (livingCount >= 4) baseWood += 1;
            return baseWood;
        }

        public static int FedWarmthLossForDay(int day)
        {
            if (day >= 86) return 9;
            if (day >= SeasonCalendar.AutumnStartDay) return 5;
            if (day >= SeasonCalendar.SummerStartDay) return 2;
            if (day >= 28) return 4;
            if (day > WinterDays) return 6;
            if (day >= 14) return 19;
            if (day >= 7) return 13;
            return FedWarmthLoss;
        }
        public const int ChildRestHeal = 16;
        public const int ChildHeavyWorkDamage = 5;
        public const int ChildOverworkDamage = 3;
        public const int LowMoraleThreshold = 25;
        public const int HighMoraleThreshold = 80;
        public const int LowBondThreshold = 40;
        public const int FracturedBondThreshold = 20;
        public const int HighBondThreshold = 75;
        public const int HeatWoodCost = 1;
        public const int NightWoodNeed = 2;
        public const int FedWarmthLoss = 7;
        public const int UnfedWarmthLoss = 26;
        public const int ColdThreshold = 40;
        public const int ColdDamage = 12;
        public const int FreezeDamage = 26;
        public const int StarveDamage = 20;
        public const int RestHeal = 12;
        public const int SickWorkDamage = 10;
        public const int SickRestDamage = 4;
        public const int ShareFoodCost = 3;
        public const int ExtraRationCost = 3;
        public const int TakeInFoodNeed = 5;
        public const int StormShelterWood = 3;
        public const int InjuryModerateThreshold = 35;
        public const int NeedHighThreshold = 85;
        public const int NurseInjuryHealBonus = 14;
    }

    public sealed class Survivor
    {
        public int Id;
        public string Name;
        public Trait Trait;
        public int Age;
        public bool IsChild;
        public bool IsFamily;
        public string Backstory;
        public int Health;
        public int Morale;
        public int Hunger;
        public int Cold;
        public int Injury;
        public int ConsecutiveWorkDays;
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
                Age = Age,
                IsChild = IsChild,
                IsFamily = IsFamily,
                Backstory = Backstory,
                Health = Health,
                Morale = Morale,
                Hunger = Hunger,
                Cold = Cold,
                Injury = Injury,
                ConsecutiveWorkDays = ConsecutiveWorkDays,
                Sick = Sick,
                Alive = Alive,
                Job = Job,
                ForcedRestTomorrow = ForcedRestTomorrow,
                ForcedRestToday = ForcedRestToday,
                PreviousJob = PreviousJob
            };
        }

        public bool IsInjured()
        {
            return Injury >= Rules.InjuryModerateThreshold;
        }
    }

    public sealed class GameState
    {
        public int Version = 3;
        public DifficultyMode Difficulty = DifficultyMode.Ironwood;
        public string DayStartSnapshotJson = "";
        public int Seed;
        public uint RngState;
        public int RunIndex;
        public int Day;
        public Season Season = Season.Winter;
        public int Act = 1;
        public int PendingChapter;
        public bool PendingJournal;
        public DayPhase Phase;
        public int Food;
        public int Wood;
        public int Warmth;
        public int FamilyBond = Rules.StartFamilyBond;
        public bool TodayStorm;
        public bool StormWarned;
        public bool ScoutedToday;
        public bool PendingGiftWood;
        public bool SickForcedRestTonight;
        public int SickSurvivorId;
        public EventKind PendingEvent;
        public string PendingStoryId = "";
        public string LastStoryOutcome = "";
        public RationLevel Rations = RationLevel.Full;
        public int MeagerRationDays;
        public ExpeditionSite SelectedExpedition = ExpeditionSite.FrozenCreek;
        public string LastExpeditionSiteName = "";
        public string LastExpeditionReport = "";
        public EndingId Ending;
        public EndingId WinterEnding;
        public bool ReachedSpringDemoEnd;
        public bool DayResolved;
        public string OutcomeReason;
        public List<Survivor> Survivors = new List<Survivor>();
        public List<string> Log = new List<string>();
        public List<string> StoryFlags = new List<string>();
        public List<JournalEntry> Journal = new List<JournalEntry>();
        public int ActiveBuildId = -1;
        public List<BuildingProgress> Buildings = new List<BuildingProgress>();
        public List<int> CraftedTools = new List<int>();
        public int MedicineStock;

        public GameState Clone()
        {
            var copy = new GameState
            {
                Version = Version,
                Difficulty = Difficulty,
                DayStartSnapshotJson = DayStartSnapshotJson,
                Seed = Seed,
                RngState = RngState,
                RunIndex = RunIndex,
                Day = Day,
                Season = Season,
                Act = Act,
                PendingChapter = PendingChapter,
                PendingJournal = PendingJournal,
                Phase = Phase,
                Food = Food,
                Wood = Wood,
                Warmth = Warmth,
                FamilyBond = FamilyBond,
                TodayStorm = TodayStorm,
                StormWarned = StormWarned,
                ScoutedToday = ScoutedToday,
                PendingGiftWood = PendingGiftWood,
                SickForcedRestTonight = SickForcedRestTonight,
                SickSurvivorId = SickSurvivorId,
                PendingEvent = PendingEvent,
                PendingStoryId = PendingStoryId,
                LastStoryOutcome = LastStoryOutcome,
                Rations = Rations,
                MeagerRationDays = MeagerRationDays,
                SelectedExpedition = SelectedExpedition,
                LastExpeditionSiteName = LastExpeditionSiteName,
                LastExpeditionReport = LastExpeditionReport,
                Ending = Ending,
                WinterEnding = WinterEnding,
                ReachedSpringDemoEnd = ReachedSpringDemoEnd,
                DayResolved = DayResolved,
                OutcomeReason = OutcomeReason,
                ActiveBuildId = ActiveBuildId,
                MedicineStock = MedicineStock
            };
            for (int i = 0; i < Survivors.Count; i++)
            {
                copy.Survivors.Add(Survivors[i].Clone());
            }
            copy.Log.AddRange(Log);
            copy.StoryFlags.AddRange(StoryFlags);
            for (int i = 0; i < Journal.Count; i++) copy.Journal.Add(Journal[i].Clone());
            for (int i = 0; i < Buildings.Count; i++) copy.Buildings.Add(Buildings[i].Clone());
            copy.CraftedTools.AddRange(CraftedTools);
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

        public int LivingFamilyCount()
        {
            int n = 0;
            for (int i = 0; i < Survivors.Count; i++)
            {
                if (Survivors[i].Alive && Survivors[i].IsFamily)
                {
                    n++;
                }
            }
            return n;
        }

        public int AverageMorale()
        {
            int sum = 0;
            int count = 0;
            for (int i = 0; i < Survivors.Count; i++)
            {
                if (Survivors[i].Alive)
                {
                    sum += Survivors[i].Morale;
                    count++;
                }
            }
            return count == 0 ? 0 : sum / count;
        }

        public bool HasFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return false;
            for (int i = 0; i < StoryFlags.Count; i++)
            {
                if (string.Equals(StoryFlags[i], flag, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        public void AddFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && !HasFlag(flag))
            {
                StoryFlags.Add(flag);
            }
        }

        public bool HasTool(CraftItemId id)
        {
            return CraftCatalog.HasItem(this, id);
        }

        public bool HasBuilding(BuildingId id)
        {
            return BuildingCatalog.IsBuilt(this, id);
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
