using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public sealed class GameSim
    {
        public GameState State { get; private set; }

        public GameSim(GameState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException("state");
            }
            State = state;
        }

        public static GameSim NewRun(int seed, int runIndex)
        {
            uint rng = seed == 0 ? 1u : unchecked((uint)seed);
            var state = new GameState
            {
                Seed = seed,
                RngState = rng,
                RunIndex = runIndex,
                Day = 1,
                Phase = DayPhase.Planning,
                Food = Rules.StartFood,
                Wood = Rules.StartWood,
                Warmth = Rules.StartWarmth,
                SickSurvivorId = -1,
                OutcomeReason = ""
            };
            state.Survivors.Add(Make(1, "Mara Venn", Trait.Steady));
            state.Survivors.Add(Make(2, "Bren Holt", Trait.Woodwise));
            state.Survivors.Add(Make(3, "Sila Ren", Trait.Forager));
            state.Survivors.Add(Make(4, "Rook Adel", Trait.Pathfinder));
            state.Survivors.Add(Make(5, "Nell Quill", Trait.Hearthwise));
            var sim = new GameSim(state);
            sim.BeginMorning();
            sim.AddLog("Day 1. The pass is already white. Keep the camp alive for 20 days.");
            return sim;
        }

        public void Assign(int survivorId, Job job)
        {
            RequirePhase(DayPhase.Planning);
            if (job == Job.Unassigned)
            {
                throw new InvalidOperationException("Choose a job.");
            }
            Survivor survivor = State.Find(survivorId);
            if (survivor == null || !survivor.Alive)
            {
                throw new InvalidOperationException("That survivor cannot take a job.");
            }
            if (survivor.ForcedRestToday)
            {
                survivor.Job = Job.Rest;
                return;
            }
            survivor.Job = job;
        }

        public bool AllLivingAssigned()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && s.Job == Job.Unassigned)
                {
                    return false;
                }
            }
            return State.LivingCount() > 0;
        }

        public void EndDay()
        {
            RequirePhase(DayPhase.Planning);
            if (!AllLivingAssigned())
            {
                throw new InvalidOperationException("Assign every living survivor before ending the day.");
            }

            if (State.TodayStorm)
            {
                State.Phase = DayPhase.AwaitingEvent;
                State.PendingEvent = EventKind.Storm;
                State.DayResolved = false;
                AddLog("A storm hits the camp. Choose how to meet it.");
                return;
            }

            ResolveWorkAndNight(StormMode.None);
            if (CheckEnd())
            {
                return;
            }
            MaybeQueueEveningEvent();
        }

        public void ChooseEvent(EventChoice choice)
        {
            RequirePhase(DayPhase.AwaitingEvent);
            switch (State.PendingEvent)
            {
                case EventKind.Storm:
                    ApplyStorm(choice);
                    break;
                case EventKind.Sickness:
                    ApplySickness(choice);
                    break;
                case EventKind.Strangers:
                    ApplyStrangers(choice);
                    break;
                default:
                    throw new InvalidOperationException("No event is waiting.");
            }
        }

        public IReadOnlyList<EventChoice> AvailableChoices()
        {
            var list = new List<EventChoice>();
            if (State.Phase != DayPhase.AwaitingEvent)
            {
                return list;
            }
            if (State.PendingEvent == EventKind.Storm)
            {
                list.Add(EventChoice.StormShelter);
                list.Add(EventChoice.StormWorkThrough);
                list.Add(EventChoice.StormScoutOnly);
            }
            else if (State.PendingEvent == EventKind.Sickness)
            {
                list.Add(EventChoice.SickBedRest);
                list.Add(EventChoice.SickKeepWorking);
                if (State.Food >= Rules.ExtraRationCost)
                {
                    list.Add(EventChoice.SickExtraRations);
                }
            }
            else if (State.PendingEvent == EventKind.Strangers)
            {
                if (State.Food >= Rules.ShareFoodCost)
                {
                    list.Add(EventChoice.StrangersShare);
                }
                list.Add(EventChoice.StrangersTurnAway);
                if (State.LivingCount() < Rules.MaxSurvivors && State.Food >= Rules.TakeInFoodNeed)
                {
                    list.Add(EventChoice.StrangersTakeIn);
                }
            }
            return list;
        }

        public void ForceStormToday(bool warned)
        {
            RequirePhase(DayPhase.Planning);
            State.TodayStorm = true;
            State.StormWarned = warned;
        }

        public void ForceEveningEvent(EventKind kind)
        {
            if (State.Phase != DayPhase.Planning && State.Phase != DayPhase.AwaitingEvent)
            {
                throw new InvalidOperationException("The run is already over.");
            }
            if (kind == EventKind.Sickness)
            {
                QueueSickness();
                return;
            }
            if (kind == EventKind.Strangers)
            {
                State.Phase = DayPhase.AwaitingEvent;
                State.PendingEvent = EventKind.Strangers;
                AddLog("Two travelers wait at the gate.");
                return;
            }
            throw new InvalidOperationException("Only sickness or strangers can be forced after work.");
        }


        /// <summary>
        /// True on day 2 or later while planning, once at least one living survivor has a remembered job.
        /// </summary>
        public bool CanRepeatYesterday()
        {
            if (State.Phase != DayPhase.Planning || State.Day < 2)
            {
                return false;
            }
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && s.PreviousJob != Job.Unassigned)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Copies yesterday's jobs onto living survivors. Anyone who is sick, must rest,
        /// or was forced to rest yesterday is set to Rest. Dead survivors are skipped.
        /// </summary>
        public void RepeatYesterday()
        {
            RequirePhase(DayPhase.Planning);
            if (!CanRepeatYesterday())
            {
                throw new InvalidOperationException("There are no assignments from yesterday to repeat.");
            }
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (!s.Alive)
                {
                    continue;
                }
                if (s.ForcedRestToday || s.Sick)
                {
                    s.Job = Job.Rest;
                    continue;
                }
                if (s.PreviousJob != Job.Unassigned)
                {
                    s.Job = s.PreviousJob;
                }
            }
        }

        public NightForecast ForecastTonight()
        {
            return Forecast.ForTonight(State);
        }

        public string Save()
        {
            return SaveCodec.Write(State);
        }

        public static GameSim Load(string json)
        {
            return new GameSim(SaveCodec.Read(json));
        }

        void ApplyStorm(EventChoice choice)
        {
            if (choice != EventChoice.StormShelter &&
                choice != EventChoice.StormWorkThrough &&
                choice != EventChoice.StormScoutOnly)
            {
                throw new InvalidOperationException("That choice does not match the storm.");
            }

            StormMode mode = StormMode.WorkThrough;
            if (choice == EventChoice.StormShelter)
            {
                mode = StormMode.Shelter;
            }
            else if (choice == EventChoice.StormScoutOnly)
            {
                mode = StormMode.ScoutOnly;
            }

            State.PendingEvent = EventKind.None;
            ResolveWorkAndNight(mode);
            if (CheckEnd())
            {
                return;
            }
            AdvanceToNextMorningOrWin();
        }

        void ApplySickness(EventChoice choice)
        {
            Survivor sick = State.Find(State.SickSurvivorId);
            if (choice == EventChoice.SickBedRest)
            {
                if (sick != null && sick.Alive)
                {
                    sick.ForcedRestTomorrow = true;
                    AddLog(sick.Name + " stays in bed tomorrow.");
                }
                State.SickForcedRestTonight = true;
            }
            else if (choice == EventChoice.SickKeepWorking)
            {
                AddLog("The sick keep working. The illness may spread.");
                if (Rng().Chance(40))
                {
                    Survivor other = FirstHealthyOther(State.SickSurvivorId);
                    if (other != null)
                    {
                        other.Sick = true;
                        AddLog(other.Name + " falls ill too.");
                    }
                }
            }
            else if (choice == EventChoice.SickExtraRations)
            {
                if (State.Food < Rules.ExtraRationCost)
                {
                    throw new InvalidOperationException("Not enough food for extra rations.");
                }
                State.Food -= Rules.ExtraRationCost;
                if (sick != null && sick.Alive)
                {
                    sick.Sick = false;
                    sick.Health = Clamp(sick.Health + 10, 0, 100);
                    AddLog(sick.Name + " eats extra rations and recovers.");
                }
            }
            else
            {
                throw new InvalidOperationException("That choice does not match the sickness.");
            }

            State.PendingEvent = EventKind.None;
            State.SickSurvivorId = -1;
            if (CheckEnd())
            {
                return;
            }
            AdvanceToNextMorningOrWin();
        }

        void ApplyStrangers(EventChoice choice)
        {
            if (choice == EventChoice.StrangersShare)
            {
                if (State.Food < Rules.ShareFoodCost)
                {
                    throw new InvalidOperationException("Not enough food to share.");
                }
                State.Food -= Rules.ShareFoodCost;
                State.Warmth = Clamp(State.Warmth + 6, 0, 100);
                State.PendingGiftWood = true;
                AddLog("You share 4 food. The travelers promise wood in the morning.");
            }
            else if (choice == EventChoice.StrangersTurnAway)
            {
                State.Warmth = Clamp(State.Warmth - 4, 0, 100);
                AddLog("You turn the travelers away.");
                if (!State.ScoutedToday && Rng().Chance(30))
                {
                    int stolen = Math.Min(3, State.Food);
                    State.Food -= stolen;
                    if (stolen > 0)
                    {
                        AddLog("Overnight they steal " + stolen + " food.");
                    }
                }
            }
            else if (choice == EventChoice.StrangersTakeIn)
            {
                if (State.LivingCount() >= Rules.MaxSurvivors || State.Food < Rules.TakeInFoodNeed)
                {
                    throw new InvalidOperationException("The camp cannot take anyone in.");
                }
                int id = NextSurvivorId();
                var newcomer = Make(id, "Traveler", Trait.Newcomer);
                newcomer.Job = Job.Unassigned;
                State.Survivors.Add(newcomer);
                AddLog("A traveler joins the camp. They will eat tonight and work tomorrow.");
                if (State.Food > 0)
                {
                    State.Food -= 1;
                }
                else
                {
                    newcomer.Health = Clamp(newcomer.Health - Rules.StarveDamage, 0, 100);
                }
            }
            else
            {
                throw new InvalidOperationException("That choice does not match the strangers.");
            }

            State.PendingEvent = EventKind.None;
            if (CheckEnd())
            {
                return;
            }
            AdvanceToNextMorningOrWin();
        }

        void ResolveWorkAndNight(StormMode storm)
        {
            int woodGain = 0;
            int foodGain = 0;
            int heatGain = 0;
            int heatWood = 0;
            bool scouted = false;
            SeededRng rng = Rng();

            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (!s.Alive)
                {
                    continue;
                }

                Job job = s.Job;
                if (storm == StormMode.Shelter)
                {
                    job = Job.Rest;
                }
                else if (storm == StormMode.ScoutOnly && job != Job.Scout)
                {
                    job = Job.Rest;
                }

                bool outdoor = job == Job.Wood || job == Job.Food || job == Job.Scout;
                int yieldDiv = 1;
                if (s.Sick || s.Health < 40)
                {
                    yieldDiv = 2;
                }
                if (storm == StormMode.WorkThrough && outdoor)
                {
                    yieldDiv *= 2;
                }

                if (job == Job.Wood)
                {
                    int gain = Rules.WoodYield + (s.Trait == Trait.Woodwise ? 1 : 0);
                    if (State.ScoutedToday)
                    {
                        gain += 1;
                    }
                    woodGain += gain / yieldDiv;
                }
                else if (job == Job.Food)
                {
                    int gain = Rules.FoodYield + (s.Trait == Trait.Forager ? 1 : 0);
                    if (State.ScoutedToday)
                    {
                        gain += 1;
                    }
                    foodGain += gain / yieldDiv;
                }
                else if (job == Job.Heat)
                {
                    int gain = s.Sick ? Rules.HeatGain / 2 : Rules.HeatGain;
                    if (s.Trait == Trait.Hearthwise)
                    {
                        gain += 4;
                    }
                    if (State.Wood - heatWood >= Rules.HeatWoodCost)
                    {
                        heatWood += Rules.HeatWoodCost;
                        heatGain += gain;
                    }
                }
                else if (job == Job.Scout)
                {
                    scouted = true;
                    int findChance = s.Trait == Trait.Pathfinder ? 55 : 35;
                    if (storm == StormMode.ScoutOnly)
                    {
                        findChance = 40;
                    }
                    if (rng.Chance(findChance))
                    {
                        if (rng.Chance(50))
                        {
                            foodGain += storm == StormMode.ScoutOnly ? 0 : 2;
                            woodGain += storm == StormMode.ScoutOnly ? 3 : 0;
                            if (storm != StormMode.ScoutOnly)
                            {
                                AddLog(s.Name + " finds 2 food on the ridge.");
                            }
                            else
                            {
                                AddLog(s.Name + " finds 3 wood in the lee of the storm.");
                            }
                        }
                        else
                        {
                            woodGain += storm == StormMode.ScoutOnly ? 3 : 2;
                            AddLog(s.Name + " finds wood on the ridge.");
                        }
                    }
                }
                else if (job == Job.Rest)
                {
                    s.Health = Clamp(s.Health + Rules.RestHeal, 0, 100);
                }

                if (storm == StormMode.WorkThrough && outdoor && rng.Chance(35))
                {
                    s.Health = Clamp(s.Health - 15, 0, 100);
                    AddLog(s.Name + " is hurt in the storm.");
                }
                if (storm == StormMode.ScoutOnly && job == Job.Scout && rng.Chance(25))
                {
                    s.Health = Clamp(s.Health - 12, 0, 100);
                    AddLog(s.Name + " is hurt scouting the storm.");
                }
            }

            State.Wood += woodGain;
            State.Food += foodGain;
            State.Wood -= heatWood;
            if (woodGain > 0 || foodGain > 0)
            {
                AddLog("Gathered " + woodGain + " wood and " + foodGain + " food.");
            }

            int warmth = State.Warmth + heatGain;
            if (storm == StormMode.Shelter)
            {
                if (State.Wood >= Rules.StormShelterWood)
                {
                    State.Wood -= Rules.StormShelterWood;
                    AddLog("The camp shelters and burns 3 extra wood.");
                }
                else
                {
                    AddLog("The camp shelters with too little spare wood.");
                    warmth -= 10;
                }
                warmth -= 4;
            }

            int eaters = State.LivingCount();
            int fed = Math.Min(State.Food, eaters);
            State.Food -= fed;
            int unfed = eaters - fed;
            if (unfed > 0)
            {
                AddLog(unfed + " survivors go hungry.");
                DamageUnfed(unfed);
            }

            bool hearthFed = State.Wood >= Rules.NightWoodNeed;
            if (hearthFed)
            {
                State.Wood -= Rules.NightWoodNeed;
                warmth -= Rules.FedWarmthLoss;
            }
            else
            {
                State.Wood = 0;
                warmth -= Rules.UnfedWarmthLoss;
                AddLog("The hearth goes hungry for wood.");
            }

            if (storm == StormMode.WorkThrough || storm == StormMode.ScoutOnly)
            {
                warmth -= 10;
            }

            State.Warmth = Clamp(warmth, 0, 100);
            if (State.Warmth <= 0)
            {
                DamageAll(Rules.FreezeDamage);
                AddLog("The camp freezes.");
            }
            else if (State.Warmth < Rules.ColdThreshold)
            {
                DamageAll(Rules.ColdDamage);
                AddLog("The cold bites through the walls.");
            }

            ApplySicknessNight(rng);
            KillTheDead();
            State.ScoutedToday = scouted;
            State.DayResolved = true;
            State.RngState = rng.State;
            AddLog("Night " + State.Day + ". Food " + State.Food + ", wood " + State.Wood + ", warmth " + State.Warmth + ".");
        }

        void MaybeQueueEveningEvent()
        {
            if (State.Day <= 2)
            {
                AdvanceToNextMorningOrWin();
                return;
            }

            SeededRng rng = Rng();
            if (!rng.Chance(50))
            {
                State.RngState = rng.State;
                AdvanceToNextMorningOrWin();
                return;
            }

            int roll = rng.Next(2);
            State.RngState = rng.State;
            if (roll == 0)
            {
                QueueSickness();
            }
            else
            {
                State.Phase = DayPhase.AwaitingEvent;
                State.PendingEvent = EventKind.Strangers;
                AddLog("Two travelers wait at the gate.");
            }
        }

        void QueueSickness()
        {
            Survivor target = FirstHealthy();
            if (target == null)
            {
                State.Warmth = Clamp(State.Warmth - 10, 0, 100);
                AddLog("Fever runs through the camp. Warmth falls.");
                if (State.Warmth <= 0)
                {
                    DamageAll(Rules.FreezeDamage);
                    KillTheDead();
                }
                if (CheckEnd())
                {
                    return;
                }
                AdvanceToNextMorningOrWin();
                return;
            }

            target.Sick = true;
            State.SickSurvivorId = target.Id;
            State.Phase = DayPhase.AwaitingEvent;
            State.PendingEvent = EventKind.Sickness;
            AddLog(target.Name + " falls ill.");
        }

        void AdvanceToNextMorningOrWin()
        {
            if (State.LivingCount() <= 0)
            {
                State.Phase = DayPhase.Lost;
                State.OutcomeReason = "The last survivor died on day " + State.Day + ".";
                AddLog(State.OutcomeReason);
                return;
            }

            if (State.Day >= Rules.WinterDays)
            {
                State.Phase = DayPhase.Won;
                State.PendingEvent = EventKind.None;
                State.OutcomeReason = "The camp survived all 20 days.";
                AddLog(State.OutcomeReason);
                return;
            }

            State.Day += 1;
            State.Phase = DayPhase.Planning;
            State.PendingEvent = EventKind.None;
            State.DayResolved = false;
            BeginMorning();
        }

        void BeginMorning()
        {
            if (State.PendingGiftWood)
            {
                State.Wood += 2;
                State.PendingGiftWood = false;
                AddLog("The travelers leave 2 wood at the gate.");
            }

            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                // Remember yesterday's assignment before the morning clears it.
                if (s.Alive && s.Job != Job.Unassigned)
                {
                    s.PreviousJob = s.Job;
                }
                if (!s.Alive)
                {
                    s.Job = Job.Unassigned;
                    continue;
                }
                if (s.ForcedRestTomorrow)
                {
                    s.Job = Job.Rest;
                    s.ForcedRestToday = true;
                    s.ForcedRestTomorrow = false;
                }
                else
                {
                    s.Job = Job.Unassigned;
                    s.ForcedRestToday = false;
                }
            }

            SeededRng rng = Rng();
            bool storm = false;
            if (State.Day >= 3)
            {
                storm = rng.Chance(22);
            }
            State.TodayStorm = storm;
            State.StormWarned = storm && State.ScoutedToday;
            State.RngState = rng.State;
            State.SickForcedRestTonight = false;

            if (State.StormWarned)
            {
                AddLog("Day " + State.Day + ". Scouts say a storm is coming.");
            }
            else if (State.Day != 1)
            {
                // Day 1 gets the opening line from NewRun instead of a bare "Day 1.".
                AddLog("Day " + State.Day + ".");
            }
        }

        void ApplySicknessNight(SeededRng rng)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (!s.Alive || !s.Sick)
                {
                    continue;
                }
                bool rested = s.Job == Job.Rest || State.SickForcedRestTonight;
                s.Health = Clamp(s.Health - (rested ? Rules.SickRestDamage : Rules.SickWorkDamage), 0, 100);
                int recover = rested ? 50 : 15;
                if (State.SickForcedRestTonight && s.Id == State.SickSurvivorId)
                {
                    recover = 80;
                }
                if (rng.Chance(recover))
                {
                    s.Sick = false;
                    AddLog(s.Name + " recovers.");
                }
            }
        }

        bool CheckEnd()
        {
            KillTheDead();
            if (State.LivingCount() <= 0)
            {
                State.Phase = DayPhase.Lost;
                State.PendingEvent = EventKind.None;
                State.OutcomeReason = "The last survivor died on day " + State.Day + ".";
                AddLog(State.OutcomeReason);
                return true;
            }
            return false;
        }

        void KillTheDead()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && s.Health <= 0)
                {
                    s.Alive = false;
                    s.Health = 0;
                    s.Job = Job.Unassigned;
                    AddLog(s.Name + " dies.");
                }
            }
        }

        void DamageAll(int amount)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                if (State.Survivors[i].Alive)
                {
                    State.Survivors[i].Health = Clamp(State.Survivors[i].Health - amount, 0, 100);
                }
            }
        }

        void DamageUnfed(int unfed)
        {
            int left = unfed;
            for (int i = State.Survivors.Count - 1; i >= 0 && left > 0; i--)
            {
                Survivor s = State.Survivors[i];
                if (!s.Alive)
                {
                    continue;
                }
                s.Health = Clamp(s.Health - Rules.StarveDamage, 0, 100);
                left--;
            }
        }

        Survivor FirstHealthy()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && !s.Sick)
                {
                    return s;
                }
            }
            return null;
        }

        Survivor FirstHealthyOther(int exceptId)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && !s.Sick && s.Id != exceptId)
                {
                    return s;
                }
            }
            return null;
        }

        int NextSurvivorId()
        {
            int max = 0;
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                if (State.Survivors[i].Id > max)
                {
                    max = State.Survivors[i].Id;
                }
            }
            return max + 1;
        }

        SeededRng Rng()
        {
            return new SeededRng(State.RngState);
        }

        void RequirePhase(DayPhase phase)
        {
            if (State.Phase != phase)
            {
                throw new InvalidOperationException("That action is not legal now.");
            }
        }

        void AddLog(string line)
        {
            State.Log.Add(line);
            if (State.Log.Count > 80)
            {
                State.Log.RemoveAt(0);
            }
        }

        static Survivor Make(int id, string name, Trait trait)
        {
            return new Survivor
            {
                Id = id,
                Name = name,
                Trait = trait,
                Health = 100,
                Sick = false,
                Alive = true,
                Job = Job.Unassigned
            };
        }

        static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        enum StormMode
        {
            None = 0,
            Shelter = 1,
            WorkThrough = 2,
            ScoutOnly = 3
        }
    }
}
