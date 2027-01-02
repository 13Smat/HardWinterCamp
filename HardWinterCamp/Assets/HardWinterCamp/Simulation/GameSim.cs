using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public sealed class GameSim
    {
        public GameState State { get; private set; }
        DayJournalContext _todayCtx;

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
            return NewRun(seed, runIndex, DifficultyMode.Ironwood);
        }

        public static GameSim NewRun(int seed, int runIndex, DifficultyMode difficulty)
        {
            uint rng = seed == 0 ? 1u : unchecked((uint)seed);
            var state = new GameState
            {
                Version = 3,
                Difficulty = difficulty,
                Seed = seed,
                RngState = rng,
                RunIndex = runIndex,
                Day = 1,
                Act = 1,
                PendingChapter = 1,
                Phase = DayPhase.Planning,
                Food = Rules.StartFood,
                Wood = Rules.StartWood,
                Warmth = Rules.StartWarmth,
                FamilyBond = Rules.StartFamilyBond,
                SickSurvivorId = -1,
                OutcomeReason = ""
            };
            state.Survivors.Add(Make(1, "David Mercer", Trait.Woodwise, 38, false, true,
                "Former county timber cruiser. Knows deadfall and axes."));
            state.Survivors.Add(Make(2, "Clara Mercer", Trait.Hearthwise, 36, false, true,
                "Former clinic nurse. Keeps the hearth and tends the sick."));
            state.Survivors.Add(Make(3, "Milo Mercer", Trait.Child, 11, true, true,
                "Eleven years old. Quick hands for berries and kindling, but tires fast."));
            var sim = new GameSim(state);
            sim.BeginMorning();
            string v1 = StoryCatalog.DailyVignette(state);
            sim.AddLog("Day 1. Ironwood Pass is closed—hold 20 days. " + v1);
            sim.CaptureDayStartSnapshot();
            return sim;
        }

        public void DismissChapter()
        {
            State.PendingChapter = 0;
        }

        public void DismissJournal()
        {
            State.PendingJournal = false;
        }

        /// <summary>True when the morning after a death should open with the farewell scene.</summary>
        public bool FarewellPending()
        {
            if (State.PendingJournal || State.PendingChapter > 0) return false;
            return FarewellCatalog.IsPending(State);
        }

        public FarewellScene CurrentFarewell()
        {
            return FarewellPending() ? FarewellCatalog.Build(State) : null;
        }

        public void DismissFarewell()
        {
            FarewellCatalog.Dismiss(State);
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
            if (survivor.IsChild && job == Job.Scout)
            {
                throw new InvalidOperationException("A child cannot scout the ridge alone.");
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

        /// <summary>Playtest-only helper to jump cleanly to Spring Day 1 (Day 21) with a viable camp.</summary>
        /// <summary>Playtest-only helper: marks every camp structure as built so the 3D camp can be reviewed.</summary>
        public void CompleteAllBuildingsForPlaytest()
        {
            foreach (BuildingDef def in BuildingCatalog.All)
            {
                BuildingProgress p = BuildingCatalog.GetProgress(State, def.Id);
                if (p == null)
                {
                    p = new BuildingProgress { Id = def.Id };
                    State.Buildings.Add(p);
                }
                p.DaysDone = def.LaborDays;
                p.Built = true;
            }
            State.ActiveBuildId = -1;
        }

        public void JumpToSpringForPlaytest()
        {
            JumpToDayForPlaytest(SeasonCalendar.SpringStartDay);
        }

        /// <summary>Playtest-only helper to jump cleanly to any playable day with a viable camp.</summary>
        public void JumpToDayForPlaytest(int targetDay)
        {
            int day = Clamp(targetDay, 1, SeasonCalendar.PlayableCampaignEndDay);
            if (day > Rules.WinterDays && State.WinterEnding == EndingId.None)
            {
                State.WinterEnding = StoryCatalog.EvaluateEnding(State);
            }
            State.Day = day;
            State.Season = SeasonCalendar.SeasonForDay(day);
            State.Act = StoryCatalog.ActForDay(day);
            State.PendingChapter = 0;
            State.PendingJournal = false;
            State.PendingEvent = EventKind.None;
            State.PendingStoryId = "";
            State.Phase = DayPhase.Planning;
            State.DayResolved = false;
            State.TodayStorm = false;
            State.Food = Math.Max(State.Food, 12);
            State.Wood = Math.Max(State.Wood, 12);
            State.Warmth = Math.Max(State.Warmth, 72);
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                if (State.Survivors[i].Alive)
                {
                    State.Survivors[i].Job = Job.Unassigned;
                    State.Survivors[i].ForcedRestToday = false;
                }
            }
            if (day > 1)
            {
                AddLog("Day " + day + ". " + SeasonCalendar.Get(State.Season).Name + " Day " + SeasonCalendar.DayOfSeason(day) + " on Ironwood Pass.");
            }
            CaptureDayStartSnapshot();
        }

        public void ForceStormToday(bool warned)
        {
            RequirePhase(DayPhase.Planning);
            State.TodayStorm = true;
            State.StormWarned = warned;
        }

        public IReadOnlyList<StoryOptionDef> AvailableStoryOptions()
        {
            var list = new List<StoryOptionDef>();
            if (State.Phase != DayPhase.AwaitingEvent || State.PendingEvent != EventKind.Story)
            {
                return list;
            }
            StoryBeatDef beat = StoryCatalog.FindBeat(State.PendingStoryId);
            if (beat == null)
            {
                return list;
            }
            for (int i = 0; i < beat.Options.Count; i++)
            {
                if (IsStoryOptionLegal(beat.Options[i]))
                {
                    list.Add(beat.Options[i]);
                }
            }
            return list;
        }

        public void StartBuilding(BuildingId id)
        {
            string reason;
            if (!BuildingCatalog.CanStart(State, id, out reason))
            {
                throw new InvalidOperationException(reason);
            }
            BuildingDef def = BuildingCatalog.Get(id);
            State.Wood -= def.WoodCost;
            State.Food -= def.FoodCost;
            State.ActiveBuildId = (int)id;
            if (BuildingCatalog.GetProgress(State, id) == null)
            {
                State.Buildings.Add(new BuildingProgress { Id = id, DaysDone = 0, Built = false });
            }
            AddLog("Started building " + def.Name + " (" + def.LaborDays + " work " + (def.LaborDays == 1 ? "day" : "days") + ").");
        }

        public void Craft(CraftItemId id)
        {
            string reason;
            if (!CraftCatalog.CanCraft(State, id, out reason))
            {
                throw new InvalidOperationException(reason);
            }
            CraftRecipeDef def = CraftCatalog.Get(id);
            State.Wood -= def.WoodCost;
            State.Food -= def.FoodCost;
            if (def.IsConsumable)
            {
                State.MedicineStock += def.ConsumableYield;
            }
            else if (!State.CraftedTools.Contains((int)id))
            {
                State.CraftedTools.Add((int)id);
            }
            AddLog("Crafted " + def.Name + " at the Workshop.");
        }

        public void SetRations(RationLevel rations)
        {
            RequirePhase(DayPhase.Planning);
            State.Rations = rations;
        }

        public void SetExpedition(ExpeditionSite site)
        {
            RequirePhase(DayPhase.Planning);
            if (!ExpeditionCatalog.IsUnlocked(site, State))
            {
                ExpeditionSiteDef def = ExpeditionCatalog.Get(site);
                throw new InvalidOperationException(def.Name + " is not unlocked yet (Day " + ExpeditionCatalog.EffectiveUnlockDay(site, State) + ").");
            }
            State.SelectedExpedition = site;
        }

        public bool IsStoryOptionLegal(StoryOptionDef opt)
        {
            if (opt == null) return false;
            if (State.Wood < opt.RequireWood) return false;
            if (State.Food < opt.RequireFood) return false;
            if (opt.RequireFreeSlot && State.LivingCount() >= Rules.MaxSurvivors) return false;
            if (opt.RequireHealthyAdult && FirstHealthyAdult() == null) return false;
            return true;
        }

        public void ChooseStory(string optionId)
        {
            RequirePhase(DayPhase.AwaitingEvent);
            if (State.PendingEvent != EventKind.Story)
            {
                throw new InvalidOperationException("No story scene is waiting.");
            }
            StoryBeatDef beat = StoryCatalog.FindBeat(State.PendingStoryId);
            if (beat == null)
            {
                throw new InvalidOperationException("Unknown story scene.");
            }
            StoryOptionDef chosen = null;
            for (int i = 0; i < beat.Options.Count; i++)
            {
                if (string.Equals(beat.Options[i].Id, optionId, StringComparison.OrdinalIgnoreCase))
                {
                    chosen = beat.Options[i];
                    break;
                }
            }
            if (chosen == null || !IsStoryOptionLegal(chosen))
            {
                throw new InvalidOperationException("That story choice is not available.");
            }

            bool hasBonus = (!string.IsNullOrEmpty(chosen.BonusIfFlag) && State.HasFlag(chosen.BonusIfFlag)) ||
                            (!string.IsNullOrEmpty(chosen.BonusIfAltFlag) && State.HasFlag(chosen.BonusIfAltFlag));

            State.Food = Math.Max(0, State.Food + chosen.FoodDelta + (hasBonus ? chosen.BonusFoodDelta : 0));
            State.Wood = Math.Max(0, State.Wood + chosen.WoodDelta + (hasBonus ? chosen.BonusWoodDelta : 0));
            State.Warmth = Clamp(State.Warmth + chosen.WarmthDelta, 0, 100);
            State.FamilyBond = Clamp(State.FamilyBond + chosen.BondDelta, 0, 100);

            if (chosen.MoraleDelta != 0)
            {
                ShiftAllMorale(chosen.MoraleDelta);
            }
            if (chosen.AllHealthDelta != 0)
            {
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    if (State.Survivors[i].Alive)
                    {
                        State.Survivors[i].Health = Clamp(State.Survivors[i].Health + chosen.AllHealthDelta, 0, 100);
                    }
                }
            }
            if (chosen.ChildMoraleDelta != 0 || chosen.ChildHealthDelta != 0)
            {
                Survivor child = FirstLivingChild();
                if (child != null)
                {
                    child.Morale = Clamp(child.Morale + chosen.ChildMoraleDelta, 0, 100);
                    child.Health = Clamp(child.Health + chosen.ChildHealthDelta, 0, 100);
                }
            }
            if (chosen.AdultHealthDelta != 0)
            {
                Survivor adult = FirstHealthyAdult() ?? FirstLivingAdult();
                if (adult != null)
                {
                    adult.Health = Clamp(adult.Health + chosen.AdultHealthDelta, 0, 100);
                }
            }
            if (chosen.Joiner != null && State.LivingCount() < Rules.MaxSurvivors)
            {
                int id = NextSurvivorId();
                Survivor joiner = Make(id, chosen.Joiner.Name, chosen.Joiner.Trait, chosen.Joiner.Age, false, false, chosen.Joiner.Backstory);
                joiner.Sick = chosen.Joiner.StartsSick;
                joiner.Job = Job.Unassigned;
                State.Survivors.Add(joiner);
            }

            State.AddFlag(chosen.SetFlag);
            string outcome = hasBonus && !string.IsNullOrEmpty(chosen.BonusOutcomeText) ? chosen.BonusOutcomeText : chosen.OutcomeText;
            State.LastStoryOutcome = outcome ?? "";
            if (!string.IsNullOrEmpty(outcome))
            {
                AddLog(outcome);
            }

            KillTheDead();
            if (_todayCtx != null)
            {
                _todayCtx.StoryTitle = beat.Title;
                _todayCtx.StoryOutcome = outcome ?? "";
            }
            State.PendingEvent = EventKind.None;
            State.PendingStoryId = "";
            if (CheckEnd())
            {
                return;
            }
            AdvanceToNextMorningOrWin();
        }

        public void ForceStoryBeat(string beatId)
        {
            if (State.Phase != DayPhase.Planning && State.Phase != DayPhase.AwaitingEvent)
            {
                throw new InvalidOperationException("The run is already over.");
            }
            StoryBeatDef beat = StoryCatalog.FindBeat(beatId);
            if (beat == null)
            {
                throw new InvalidOperationException("Unknown story beat: " + beatId);
            }
            State.Phase = DayPhase.AwaitingEvent;
            State.PendingEvent = EventKind.Story;
            State.PendingStoryId = beat.Id;
            AddLog(beat.Title + ".");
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
                if (s.PreviousJob != Job.Unassigned && !(s.IsChild && s.PreviousJob == Job.Scout))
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
                ShiftAllMorale(2);
            }
            else if (choice == EventChoice.StormScoutOnly)
            {
                mode = StormMode.ScoutOnly;
            }
            else
            {
                ShiftAllMorale(-1);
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
                    sick.Morale = Clamp(sick.Morale + 4, 0, 100);
                    AddLog(sick.Name + " stays in bed tomorrow.");
                }
                State.FamilyBond = Clamp(State.FamilyBond + 2, 0, 100);
                State.SickForcedRestTonight = true;
            }
            else if (choice == EventChoice.SickKeepWorking)
            {
                AddLog("The sick keep working. The illness may spread.");
                if (sick != null && sick.Alive)
                {
                    sick.Morale = Clamp(sick.Morale - 6, 0, 100);
                }
                State.FamilyBond = Clamp(State.FamilyBond - 3, 0, 100);
                SeededRng rng = Rng();
                if (rng.Chance(40))
                {
                    Survivor other = FirstHealthyOther(State.SickSurvivorId);
                    if (other != null)
                    {
                        other.Sick = true;
                        other.Morale = Clamp(other.Morale - 6, 0, 100);
                        AddLog(other.Name + " falls ill too.");
                    }
                }
                State.RngState = rng.State;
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
                    sick.Morale = Clamp(sick.Morale + 8, 0, 100);
                    AddLog(sick.Name + " eats extra rations and recovers.");
                }
                State.FamilyBond = Clamp(State.FamilyBond + 3, 0, 100);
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
                ShiftAllMorale(4);
                State.FamilyBond = Clamp(State.FamilyBond + 3, 0, 100);
                AddLog("You share " + Rules.ShareFoodCost + " food. The travelers promise wood in the morning.");
            }
            else if (choice == EventChoice.StrangersTurnAway)
            {
                State.Warmth = Clamp(State.Warmth - 4, 0, 100);
                ShiftAllMorale(-4);
                State.FamilyBond = Clamp(State.FamilyBond - 2, 0, 100);
                AddLog("You turn the travelers away.");
                SeededRng rng = Rng();
                if (!State.ScoutedToday && rng.Chance(30))
                {
                    int stolen = Math.Min(3, State.Food);
                    State.Food -= stolen;
                    if (stolen > 0)
                    {
                        AddLog("Overnight they steal " + stolen + " food.");
                    }
                }
                State.RngState = rng.State;
            }
            else if (choice == EventChoice.StrangersTakeIn)
            {
                if (State.LivingCount() >= Rules.MaxSurvivors || State.Food < Rules.TakeInFoodNeed)
                {
                    throw new InvalidOperationException("The camp cannot take anyone in.");
                }
                int id = NextSurvivorId();
                var newcomer = Make(id, "Traveler", Trait.Newcomer, 32, false, false,
                    "A drifter from the high road, grateful for a roof.");
                newcomer.Job = Job.Unassigned;
                State.Survivors.Add(newcomer);
                ShiftAllMorale(3);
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
            _todayCtx = new DayJournalContext { Day = State.Day, HadStorm = storm != StormMode.None, StormSheltered = storm == StormMode.Shelter };
            int woodGain = 0;
            int foodGain = 0;
            int heatGain = 0;
            int heatWood = 0;
            int expeditionWarmthBonus = 0;
            bool scouted = false;
            State.LastExpeditionSiteName = "";
            State.LastExpeditionReport = "";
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
                if (s.Sick || s.Health < 40 || s.IsInjured())
                {
                    yieldDiv = 2;
                }
                if (storm == StormMode.WorkThrough && outdoor)
                {
                    yieldDiv *= 2;
                }
                int moralePenalty = s.Morale <= Rules.LowMoraleThreshold ? 1 : 0;

                if (job == Job.Wood)
                {
                    if (_todayCtx != null) _todayCtx.WoodWorkers.Add(s.Name);
                    int baseYield = s.IsChild ? Rules.ChildWoodYield : Rules.WoodYield;
                    int gain = baseYield + (s.Trait == Trait.Woodwise ? 1 : 0) + (State.HasTool(CraftItemId.AxeUpgrade) ? 1 : 0);
                    if (State.ScoutedToday)
                    {
                        gain += 1;
                    }
                    gain = Math.Max(1, gain - moralePenalty);
                    woodGain += gain / yieldDiv;
                }
                else if (job == Job.Food)
                {
                    if (_todayCtx != null) _todayCtx.FoodWorkers.Add(s.Name);
                    int baseYield = s.IsChild ? Rules.ChildFoodYield : Rules.FoodYield;
                    int gain = baseYield + (s.Trait == Trait.Forager ? 1 : 0);
                    if (State.Season == Season.Spring)
                    {
                        gain += Rules.SpringFoodForageBonus;
                    }
                    else if (State.Season == Season.Summer)
                    {
                        gain += Rules.SummerFoodForageBonus;
                    }
                    else if (State.Season == Season.Autumn && State.Day <= 85)
                    {
                        gain += Rules.AutumnFoodForageBonus;
                    }
                    if ((State.Season == Season.Spring || State.Season == Season.Summer) && State.HasTool(CraftItemId.FishingLine))
                    {
                        gain += 1;
                    }
                    if (State.Season == Season.Autumn && State.HasTool(CraftItemId.SaltAndSmokeCuring))
                    {
                        gain += 1;
                    }
                    if (State.Season == Season.Autumn && State.HasTool(CraftItemId.HuntingBow))
                    {
                        gain += 2;
                    }
                    if (State.HasBuilding(BuildingId.Smokehouse))
                    {
                        gain += 1;
                    }
                    if (State.ScoutedToday)
                    {
                        gain += 1;
                    }
                    gain = Math.Max(1, gain - moralePenalty);
                    foodGain += gain / yieldDiv;
                }
                else if (job == Job.Heat)
                {
                    if (_todayCtx != null) _todayCtx.HeatWorkers.Add(s.Name);
                    int baseHeat = s.IsChild ? Rules.ChildHeatGain : Rules.HeatGain;
                    int gain = s.Sick ? baseHeat / 2 : baseHeat;
                    if (s.Trait == Trait.Hearthwise)
                    {
                        gain += 4;
                    }
                    if (s.Morale <= Rules.LowMoraleThreshold || State.FamilyBond < Rules.FracturedBondThreshold)
                    {
                        gain = Math.Max(2, gain - 1);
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
                    if (_todayCtx != null) _todayCtx.ScoutWorkers.Add(s.Name);
                    ExpeditionSite targetSite = ExpeditionCatalog.EffectiveSite(State);
                    ExpeditionResult exp = ExpeditionCatalog.Resolve(targetSite, s, State, rng, storm == StormMode.ScoutOnly);
                    State.LastExpeditionSiteName = exp.SiteName;
                    State.LastExpeditionReport = exp.ReportText;
                    foodGain += exp.FoodGain + (State.Season == Season.Autumn && State.HasTool(CraftItemId.HuntingBow) ? 2 : 0);
                    woodGain += exp.WoodGain;
                    expeditionWarmthBonus += exp.WarmthDelta;
                    if (exp.MoraleDelta != 0) ShiftAllMorale(exp.MoraleDelta);
                    if (exp.BondDelta != 0) State.FamilyBond = Clamp(State.FamilyBond + exp.BondDelta, 0, 100);
                    if (!string.IsNullOrEmpty(exp.DiscoveryFlag)) State.AddFlag(exp.DiscoveryFlag);
                    string laterFlag = ExpeditionCatalog.TryLaterDiscovery(targetSite, State, exp, s.Name);
                    if (!string.IsNullOrEmpty(laterFlag))
                    {
                        State.AddFlag(laterFlag);
                        State.LastExpeditionReport = exp.ReportText;
                    }
                    if (exp.HealSick)
                    {
                        Survivor patient = null;
                        for (int k = 0; k < State.Survivors.Count; k++)
                        {
                            if (State.Survivors[k].Alive && State.Survivors[k].Sick) { patient = State.Survivors[k]; break; }
                        }
                        if (patient != null)
                        {
                            patient.Sick = false;
                            patient.Health = Clamp(patient.Health + 12, 0, 100);
                            if (_todayCtx != null && string.IsNullOrEmpty(_todayCtx.RecoveredName)) _todayCtx.RecoveredName = patient.Name;
                        }
                        else
                        {
                            Survivor lowest = null;
                            for (int k = 0; k < State.Survivors.Count; k++)
                            {
                                Survivor c = State.Survivors[k];
                                if (c.Alive && (lowest == null || c.Health < lowest.Health)) lowest = c;
                            }
                            if (lowest != null) lowest.Health = Clamp(lowest.Health + 10, 0, 100);
                        }
                    }
                    if (exp.Injured)
                    {
                        s.Health = Clamp(s.Health - exp.InjuryDamage, 0, 100);
                        s.Injury = Clamp(s.Injury + (s.IsChild ? 32 : 24), 0, 100);
                    }
                    if (_todayCtx != null)
                    {
                        if (exp.FoundSupplies) _todayCtx.ScoutFoundSupplies = true;
                        _todayCtx.ExpeditionSiteName = exp.SiteName;
                        if (exp.FoundDiscovery) _todayCtx.ExpeditionDiscovery = exp.DiscoveryTitle;
                        if (exp.Injured) _todayCtx.ExpeditionInjured = true;
                    }
                    if (!string.IsNullOrEmpty(exp.LogLine)) AddLog(exp.LogLine);
                }
                else if (job == Job.Build)
                {
                    if (State.ActiveBuildId >= 0)
                    {
                        BuildingId bId = (BuildingId)State.ActiveBuildId;
                        BuildingDef bDef = BuildingCatalog.Get(bId);
                        BuildingProgress prog = BuildingCatalog.GetProgress(State, bId);
                        if (prog == null)
                        {
                            prog = new BuildingProgress { Id = bId, DaysDone = 0, Built = false };
                            State.Buildings.Add(prog);
                        }
                        if (!prog.Built)
                        {
                            prog.DaysDone += 1;
                            if (prog.DaysDone >= bDef.LaborDays)
                            {
                                prog.Built = true;
                                State.ActiveBuildId = -1;
                                ShiftAllMorale(5);
                                AddLog("Completed " + bDef.Name + "!");
                            }
                            else
                            {
                                AddLog(s.Name + " worked on " + bDef.Name + " (" + prog.DaysDone + "/" + bDef.LaborDays + ").");
                            }
                        }
                    }
                }
                else if (job == Job.Rest)
                {
                    if (_todayCtx != null) _todayCtx.RestWorkers.Add(s.Name);
                    int heal = s.IsChild ? Rules.ChildRestHeal : Rules.RestHeal;
                    if (State.FamilyBond >= Rules.HighBondThreshold) heal += 1;
                    if (s.Morale <= Rules.LowMoraleThreshold) heal = Math.Max(4, heal - 1);
                    if (State.FamilyBond < Rules.LowBondThreshold) heal = Math.Max(3, heal - 1);
                    s.Health = Clamp(s.Health + heal, 0, 100);
                    s.Morale = Clamp(s.Morale + 4, 0, 100);
                    s.Cold = Clamp(s.Cold - 24, 0, 100);
                    int injuryHeal = 20 + (HasLivingNurse(s.Id) ? Rules.NurseInjuryHealBonus : 0);
                    if (State.MedicineStock > 0 && (s.Sick || s.Injury >= 20))
                    {
                        State.MedicineStock -= 1;
                        s.Sick = false;
                        s.Health = Clamp(s.Health + 14, 0, 100);
                        injuryHeal += 25;
                        AddLog(s.Name + " uses a medicine poultice and recovers quickly.");
                    }
                    if (s.Injury > 0)
                    {
                        s.Injury = Clamp(s.Injury - injuryHeal, 0, 100);
                    }
                    s.ConsecutiveWorkDays = 0;
                }

                if (job != Job.Rest)
                {
                    s.ConsecutiveWorkDays += 1;
                    if (s.IsChild)
                    {
                        if (job == Job.Wood)
                        {
                            s.Health = Clamp(s.Health - Rules.ChildHeavyWorkDamage, 0, 100);
                            s.Morale = Clamp(s.Morale - 5, 0, 100);
                            s.Injury = Clamp(s.Injury + 14, 0, 100);
                            AddLog(s.Name + " strains hauling heavy logs.");
                            if (_todayCtx != null) _todayCtx.MiloOverworked = true;
                        }
                        else if (s.ConsecutiveWorkDays >= 3)
                        {
                            s.Health = Clamp(s.Health - Rules.ChildOverworkDamage, 0, 100);
                            s.Morale = Clamp(s.Morale - 3, 0, 100);
                            AddLog(s.Name + " is worn down and needs a rest day.");
                            if (_todayCtx != null) _todayCtx.MiloOverworked = true;
                        }
                    }
                }

                if (outdoor)
                {
                    if (State.Season == Season.Summer)
                    {
                        // In Summer, s.Cold tracks Heat stress.
                        int heatAdd = (s.IsChild ? 7 : 5) + (storm != StormMode.None ? 7 : 0);
                        if (State.HasBuilding(BuildingId.ShadeCanopy) || State.HasTool(CraftItemId.SunHatAndCanteen))
                        {
                            heatAdd = Math.Max(1, heatAdd / 2);
                        }
                        s.Cold = Clamp(s.Cold + heatAdd, 0, 100);
                    }
                    else
                    {
                        int coldAdd = State.Season == Season.Winter
                            ? (s.IsChild ? 9 : 5) + (storm != StormMode.None ? 4 : 0)
                            : (s.IsChild ? 5 : 3) + (storm != StormMode.None ? 3 : 0);
                        if (State.HasTool(CraftItemId.WarmClothing)) coldAdd = Math.Max(1, coldAdd / 2);
                        s.Cold = Clamp(s.Cold + coldAdd, 0, 100);
                    }
                }
                else if (job == Job.Heat)
                {
                    if (State.Season != Season.Summer) s.Cold = Clamp(s.Cold - 14, 0, 100);
                }
                else if (job == Job.Rest && State.Season == Season.Summer)
                {
                    s.Cold = Clamp(s.Cold - 18, 0, 100);
                }

                if (job == Job.Wood && !s.IsChild && s.Health < 45 && rng.Chance(10))
                {
                    s.Injury = Clamp(s.Injury + 16, 0, 100);
                    AddLog(s.Name + " wrenches a shoulder hauling frozen timber.");
                }
                if (job != Job.Rest && s.Injury >= 40)
                {
                    s.Injury = Clamp(s.Injury + 6, 0, 100);
                    s.Health = Clamp(s.Health - 4, 0, 100);
                }

                int workStormRisk = State.HasTool(CraftItemId.SunHatAndCanteen) ? 18 : 35;
                if (storm == StormMode.WorkThrough && outdoor && rng.Chance(workStormRisk))
                {
                    s.Health = Clamp(s.Health - 15, 0, 100);
                    s.Morale = Clamp(s.Morale - 6, 0, 100);
                    AddLog(s.Name + " is hurt in the storm.");
                }
                if (storm == StormMode.ScoutOnly && job == Job.Scout && rng.Chance(25))
                {
                    s.Health = Clamp(s.Health - 12, 0, 100);
                    s.Morale = Clamp(s.Morale - 5, 0, 100);
                    AddLog(s.Name + " is hurt scouting the storm.");
                }
            }

            State.Wood += woodGain;
            int passiveFood = BuildingCatalog.PassiveDailyFood(State);
            foodGain += passiveFood;
            State.Food += foodGain;
            if (_todayCtx != null) { _todayCtx.WoodGathered = woodGain; _todayCtx.FoodGathered = foodGain; }
            State.Wood -= heatWood;
            if (woodGain > 0 && foodGain > 0)
            {
                AddLog("Gathered " + woodGain + " wood and " + foodGain + " food.");
            }
            else if (woodGain > 0)
            {
                AddLog("Gathered " + woodGain + " wood.");
            }
            else if (foodGain > 0)
            {
                AddLog("Gathered " + foodGain + " food.");
            }

            int warmth = State.Warmth + heatGain + expeditionWarmthBonus;
            if (storm == StormMode.Shelter)
            {
                if (State.Season == Season.Summer)
                {
                    AddLog("The camp shelters in the shaded cabins until the smoke and heat ease.");
                    for (int i = 0; i < State.Survivors.Count; i++)
                    {
                        if (State.Survivors[i].Alive) State.Survivors[i].Cold = Clamp(State.Survivors[i].Cold - 12, 0, 100);
                    }
                }
                else if (State.Wood >= Rules.StormShelterWood)
                {
                    State.Wood -= Rules.StormShelterWood;
                    AddLog("The camp shelters and burns 3 extra wood.");
                    warmth -= 4;
                }
                else
                {
                    AddLog("The camp shelters with too little spare wood.");
                    warmth -= 14;
                }
            }

            int eaters = State.LivingCount();
            RationLevel rations = State.Rations;
            if (_todayCtx != null) _todayCtx.Rations = rations;
            int foodNeed = Rules.RationFoodCost(eaters, rations);
            int fed = Math.Min(State.Food, foodNeed);
            State.Food -= fed;
            int unfed = foodNeed - fed;
            if (unfed > 0)
            {
                if (_todayCtx != null) _todayCtx.UnfedCount = unfed;
                AddLog(unfed + " survivors go hungry.");
                DamageUnfed(unfed);
            }
            else if (rations == RationLevel.Short)
            {
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    Survivor s = State.Survivors[i];
                    if (!s.Alive) continue;
                    if (s.IsChild)
                    {
                        s.Morale = Clamp(s.Morale - 5, 0, 100);
                        s.Health = Clamp(s.Health - 3, 0, 100);
                    }
                    else
                    {
                        s.Morale = Clamp(s.Morale - 3, 0, 100);
                        s.Health = Clamp(s.Health - 1, 0, 100);
                    }
                }
                AddLog("Short rations tonight—the bowls come up light.");
            }
            else if (rations == RationLevel.Meager)
            {
                State.MeagerRationDays++;
                State.AddFlag("meager_rations_used");
                State.FamilyBond = Clamp(State.FamilyBond - 2, 0, 100);
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    Survivor s = State.Survivors[i];
                    if (!s.Alive) continue;
                    if (s.IsChild)
                    {
                        s.Morale = Clamp(s.Morale - 9, 0, 100);
                        s.Health = Clamp(s.Health - 8, 0, 100);
                    }
                    else
                    {
                        s.Morale = Clamp(s.Morale - 5, 0, 100);
                        s.Health = Clamp(s.Health - 4, 0, 100);
                    }
                }
                AddLog("Meager rations tonight—everyone turns in hungry, and Milo feels it hardest.");
            }

            int nightWood = Rules.NightWoodNeedFor(State.Day, eaters);
            if (State.HasBuilding(BuildingId.InsulatedCabin)) nightWood = Math.Max(1, nightWood - 1);
            int fedLoss = Rules.FedWarmthLossForDay(State.Day);
            if (State.Season == Season.Autumn && State.HasBuilding(BuildingId.RootCellar)) fedLoss = Math.Max(1, fedLoss - 1);
            bool hearthFed = State.Wood >= nightWood;
            if (hearthFed)
            {
                State.Wood -= nightWood;
                warmth -= fedLoss;
            }
            else
            {
                State.Wood = 0;
                warmth -= State.Season == Season.Winter ? Rules.UnfedWarmthLoss : 10;
                AddLog("The hearth goes hungry for wood.");
            }

            if (storm == StormMode.WorkThrough || storm == StormMode.ScoutOnly)
            {
                warmth -= 10;
            }

            if (State.Season == Season.Winter && State.Day >= 5 && storm == StormMode.None && rng.Chance(State.Day >= 14 ? 50 : 36))
            {
                warmth -= State.Day >= 14 ? 11 : 8;
                AddLog("A bitter north wind sweeps Ironwood Pass.");
            }
            else if (State.Season == Season.Spring && storm == StormMode.None && rng.Chance(18))
            {
                warmth -= 4;
                AddLog("Cold spring rain sweeps across the clearing.");
            }
            else if (State.Season == Season.Autumn && State.Day >= 86 && storm == StormMode.None && rng.Chance(22))
            {
                warmth -= 4;
                AddLog("An early frost wind sweeps down off the high ridge.");
            }
            State.Warmth = Clamp(warmth, 0, 100);
            int chillSickChance = State.Warmth < 30 ? 45 : 25;
            if (State.HasBuilding(BuildingId.WellAndBarrel)) chillSickChance /= 2;
            int chillWarmthThreshold = State.Season == Season.Winter ? 48 : (State.Season == Season.Spring ? 24 : 0);
            if (State.Day >= 6 && chillWarmthThreshold > 0 && State.Warmth < chillWarmthThreshold && rng.Chance(chillSickChance))
            {
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    Survivor s = State.Survivors[i];
                    if (s.Alive && !s.Sick && s.Job != Job.Rest)
                    {
                        s.Sick = true;
                        AddLog(State.Season == Season.Winter
                            ? (s.Name + " catches a deep chill in the frost.")
                            : (s.Name + " catches a damp chill after a cold spring night."));
                        break;
                    }
                }
            }
            int coldThreshold;
            int coldDmg;
            int freezeDmg;
            if (State.Season == Season.Winter)
            {
                coldThreshold = Rules.ColdThreshold;
                coldDmg = Rules.ColdDamage;
                freezeDmg = Rules.FreezeDamage;
            }
            else if (State.Season == Season.Spring)
            {
                bool earlyThaw = State.Day <= 27;
                coldThreshold = earlyThaw ? 15 : 10;
                coldDmg = earlyThaw ? 3 : 2;
                freezeDmg = earlyThaw ? 6 : 4;
            }
            else if (State.Season == Season.Summer)
            {
                coldThreshold = 0;
                coldDmg = 0;
                freezeDmg = 0;
            }
            else
            {
                // Autumn: crisp early nights, turning biting after the first frost (Day 86+)
                bool lateFrost = State.Day >= 86;
                coldThreshold = lateFrost ? 28 : 20;
                coldDmg = lateFrost ? 5 : 4;
                freezeDmg = lateFrost ? 12 : 8;
            }

            if (State.Warmth <= 0)
            {
                if (freezeDmg > 0)
                {
                    if (_todayCtx != null) _todayCtx.Froze = true;
                    DamageAll(freezeDmg);
                    ShiftAllMorale(State.Season == Season.Winter ? -8 : (State.Season == Season.Autumn ? -5 : -3));
                    AddLog(State.Season == Season.Winter
                        ? "The camp freezes."
                        : (State.Season == Season.Autumn
                            ? "Hard autumn frost settles into the bunkhouse."
                            : "Damp spring chill soaks the bunkhouse."));
                }
                else
                {
                    ShiftAllMorale(-2);
                    AddLog("The evening watch fire burns down to ash.");
                }
            }
            else if (coldThreshold > 0 && State.Warmth < coldThreshold)
            {
                if (_todayCtx != null) _todayCtx.ColdNight = true;
                DamageAll(coldDmg);
                ShiftAllMorale(State.Season == Season.Winter ? -4 : -2);
                AddLog(State.Season == Season.Winter
                    ? "The cold bites through the walls."
                    : (State.Season == Season.Autumn
                        ? "A sharp autumn draft creeps under the eaves."
                        : "A chilly spring night creeps under the eaves."));
            }
            else if (unfed == 0 && rations == RationLevel.Full && State.Warmth >= 55)
            {
                ShiftAllMorale(2);
            }

            if (State.FamilyBond < Rules.FracturedBondThreshold)
            {
                ShiftAllMorale(-3);
                AddLog("Silence hangs thick around the stove—no one sleeps well tonight.");
            }
            else if (State.FamilyBond < Rules.LowBondThreshold)
            {
                ShiftAllMorale(-2);
                AddLog("Tempers fray under the rafters as trust wears thin.");
            }
            else if (State.FamilyBond >= Rules.HighBondThreshold)
            {
                ShiftAllMorale(1);
            }

            ApplySicknessNight(rng);
            if (_todayCtx != null)
            {
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    if (State.Survivors[i].Alive && State.Survivors[i].Sick)
                    {
                        _todayCtx.SickCount++;
                        if (string.IsNullOrEmpty(_todayCtx.FirstSickName))
                        {
                            _todayCtx.FirstSickName = State.Survivors[i].Name;
                        }
                    }
                }
            }
            UpdateNightlyNeeds(unfed, rations, coldThreshold);
            KillTheDead();
            State.ScoutedToday = scouted;
            State.DayResolved = true;
            State.RngState = rng.State;
            AddLog("Night " + State.Day + ". Food " + State.Food + ", wood " + State.Wood + ", warmth " + State.Warmth + ".");
        }

        void MaybeQueueEveningEvent()
        {
            StoryBeatDef beat = StoryCatalog.BeatForDay(State);
            if (beat != null)
            {
                State.Phase = DayPhase.AwaitingEvent;
                State.PendingEvent = EventKind.Story;
                State.PendingStoryId = beat.Id;
                AddLog(beat.Title + ".");
                return;
            }

            if (State.Day <= 2)
            {
                AdvanceToNextMorningOrWin();
                return;
            }

            SeededRng rng = Rng();
            int randomEventChance = State.Season == Season.Winter ? 50 : 32;
            if (!rng.Chance(randomEventChance))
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
            target.Morale = Clamp(target.Morale - 6, 0, 100);
            State.SickSurvivorId = target.Id;
            State.Phase = DayPhase.AwaitingEvent;
            State.PendingEvent = EventKind.Sickness;
            AddLog(target.Name + " falls ill.");
        }

        void RecordNightJournal()
        {
            DayJournalContext ctx = _todayCtx ?? new DayJournalContext { Day = State.Day };
            if (string.IsNullOrEmpty(ctx.StoryOutcome) && !string.IsNullOrEmpty(State.LastStoryOutcome))
            {
                // Keep outcome only if it happened today (cleared after recording).
            }
            JournalEntry entry = JournalGenerator.WriteNight(State, ctx);
            State.Journal.Add(entry);
            State.PendingJournal = true;
            _todayCtx = null;
            State.LastStoryOutcome = "";
        }

        void AdvanceToNextMorningOrWin()
        {
            RecordNightJournal();
            if (State.LivingCount() <= 0)
            {
                State.Phase = DayPhase.Lost;
                State.Ending = EndingId.CampLost;
                State.OutcomeReason = StoryCatalog.FindEnding(State.Ending).Subtitle;
                AddLog(State.OutcomeReason);
                return;
            }

            if (State.Day >= SeasonCalendar.PlayableCampaignEndDay)
            {
                State.Phase = DayPhase.Won;
                State.ReachedSpringDemoEnd = false;
                State.PendingEvent = EventKind.None;
                State.PendingStoryId = "";
                State.Ending = StoryCatalog.EvaluateEnding(State);
                EndingDef finalEnd = StoryCatalog.FindEnding(State.Ending);
                State.OutcomeReason = finalEnd.Title + " — A full year survived on Ironwood Pass (Day " + State.Day + ").";
                AddLog(State.OutcomeReason);
                return;
            }

            if (State.Day == Rules.WinterDays)
            {
                State.WinterEnding = StoryCatalog.EvaluateEnding(State);
                // The thaw breaks the deep-winter freeze as spring arrives; the county plow leaves a dawn relief sack at the gate.
                State.Warmth = Math.Max(State.Warmth, 64);
                State.Food += 3;
                State.Wood += 2;
                State.FamilyBond = Clamp(State.FamilyBond + 14, 0, 100);
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    if (State.Survivors[i].Alive)
                    {
                        State.Survivors[i].Health = Clamp(State.Survivors[i].Health + 18, 0, 100);
                        State.Survivors[i].Morale = Clamp(State.Survivors[i].Morale + 16, 0, 100);
                        State.Survivors[i].Sick = false;
                        State.Survivors[i].Cold = 0;
                        State.Survivors[i].Hunger = Clamp(State.Survivors[i].Hunger - 15, 0, 100);
                        State.Survivors[i].Injury = Clamp(State.Survivors[i].Injury - 15, 0, 100);
                    }
                }
                AddLog("The county plow breaks through Ironwood Pass. Winter survived - Spring begins.");
            }
            else if (State.Day == SeasonCalendar.SpringFullEndDay)
            {
                // Spring -> Summer transition: dry pass road, summer garden flush, heat resets cold.
                State.Warmth = Math.Max(State.Warmth, 72);
                State.Food += 3;
                State.Wood += 2;
                State.FamilyBond = Clamp(State.FamilyBond + 8, 0, 100);
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    if (State.Survivors[i].Alive)
                    {
                        State.Survivors[i].Health = Clamp(State.Survivors[i].Health + 12, 0, 100);
                        State.Survivors[i].Morale = Clamp(State.Survivors[i].Morale + 10, 0, 100);
                        State.Survivors[i].Sick = false;
                        State.Survivors[i].Cold = 0;
                        State.Survivors[i].Hunger = Clamp(State.Survivors[i].Hunger - 10, 0, 100);
                        State.Survivors[i].Injury = Clamp(State.Survivors[i].Injury - 10, 0, 100);
                    }
                }
                AddLog("Late spring gives way to high summer on Ironwood Pass. The pass road stands dry and open.");
            }
            else if (State.Day == SeasonCalendar.SummerEndDay)
            {
                // Summer -> Autumn transition: cool mornings clear heat stress, late-summer harvest haul.
                State.Warmth = Math.Max(State.Warmth, 68);
                State.Food += 4;
                State.Wood += 2;
                State.FamilyBond = Clamp(State.FamilyBond + 6, 0, 100);
                for (int i = 0; i < State.Survivors.Count; i++)
                {
                    if (State.Survivors[i].Alive)
                    {
                        State.Survivors[i].Health = Clamp(State.Survivors[i].Health + 8, 0, 100);
                        State.Survivors[i].Morale = Clamp(State.Survivors[i].Morale + 8, 0, 100);
                        State.Survivors[i].Cold = 0;
                        State.Survivors[i].Injury = Clamp(State.Survivors[i].Injury - 8, 0, 100);
                    }
                }
                AddLog("High summer turns to autumn on Ironwood Pass. Birch leaves yellow along the ridge and the mornings turn crisp.");
            }

            State.Day += 1;
            State.Season = SeasonCalendar.SeasonForDay(State.Day);
            State.Act = StoryCatalog.ActForDay(State.Day);
            ChapterDef newChapter = StoryCatalog.ChapterStartingOnDay(State.Day);
            if (newChapter != null)
            {
                State.PendingChapter = newChapter.Act;
            }
            State.Phase = DayPhase.Planning;
            State.PendingEvent = EventKind.None;
            State.DayResolved = false;
            BeginMorning();
        }

        void BeginMorning()
        {
            State.Season = SeasonCalendar.SeasonForDay(State.Day);
            if (State.Day > 1)
            {
                AddLog(State.Season == Season.Winter
                    ? ("Day " + State.Day + ".")
                    : (SeasonCalendar.ShortDayLabel(State.Day) + " (Day " + State.Day + ")."));
                string vig = StoryCatalog.DailyVignette(State);
                if (!string.IsNullOrEmpty(vig))
                {
                    AddLog(vig);
                }
            }
            if (State.PendingGiftWood)
            {
                State.Wood += 2;
                State.PendingGiftWood = false;
                AddLog("The travelers leave 2 wood at the gate.");
            }

            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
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
            int stormChance = State.Season == Season.Winter ? 22 : 14;
            bool storm = State.Day >= 3 && !StoryCatalog.HasBeatOnDay(State.Day) && rng.Chance(stormChance);
            State.RngState = rng.State;
            State.TodayStorm = storm;
            State.StormWarned = storm && State.ScoutedToday;
            if (State.StormWarned)
            {
                AddLog("Scouts warn of a storm coming today.");
            }
            CaptureDayStartSnapshot();
        }

        public bool CanReloadDayStart()
        {
            return State.Difficulty == DifficultyMode.Story && !string.IsNullOrEmpty(State.DayStartSnapshotJson);
        }

        public void CaptureDayStartSnapshot()
        {
            if (State.Difficulty != DifficultyMode.Story)
            {
                State.DayStartSnapshotJson = "";
                return;
            }
            GameState snap = State.Clone();
            snap.DayStartSnapshotJson = "";
            State.DayStartSnapshotJson = SaveCodec.Write(snap);
        }

        public bool ReloadDayStart()
        {
            if (!CanReloadDayStart()) return false;
            string snapJson = State.DayStartSnapshotJson;
            GameState restored = SaveCodec.Read(snapJson);
            restored.DayStartSnapshotJson = snapJson;
            State = restored;
            _todayCtx = null;
            return true;
        }

        bool HasLivingNurse(int excludeId)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && s.Id != excludeId && !s.Sick && s.Injury < 50 && s.Trait == Trait.Hearthwise)
                {
                    return true;
                }
            }
            return false;
        }

        void UpdateNightlyNeeds(int unfed, RationLevel rations, int coldThreshold)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (!s.Alive) continue;

                if (unfed > 0) s.Hunger = Clamp(s.Hunger + (s.IsChild ? 38 : 30), 0, 100);
                else if (rations == RationLevel.Meager) s.Hunger = Clamp(s.Hunger + (s.IsChild ? 24 : 16), 0, 100);
                else if (rations == RationLevel.Short) s.Hunger = Clamp(s.Hunger + (s.IsChild ? 10 : 6), 0, 100);
                else s.Hunger = Clamp(s.Hunger - 26, 0, 100);

                if (State.Season == Season.Summer)
                {
                    int coolDown = (State.HasBuilding(BuildingId.WellAndBarrel) || State.HasBuilding(BuildingId.ShadeCanopy)) ? 32 : 22;
                    s.Cold = Clamp(s.Cold - coolDown, 0, 100);
                    if (State.HasBuilding(BuildingId.ShadeCanopy))
                    {
                        s.Morale = Clamp(s.Morale + 1, 0, 100);
                    }
                }
                else
                {
                    int cabinColdCut = (State.HasBuilding(BuildingId.InsulatedCabin) ? 5 : 0) + (State.HasTool(CraftItemId.WarmClothing) ? 6 : 0);
                    int baseFreezeCold = State.Season == Season.Winter
                        ? (s.IsChild ? 28 : 20)
                        : (State.Season == Season.Autumn
                            ? (State.Day >= 86 ? (s.IsChild ? 24 : 18) : (s.IsChild ? 18 : 13))
                            : (s.IsChild ? 14 : 10));
                    int baseChillCold = State.Season == Season.Winter
                        ? (s.IsChild ? 16 : 11)
                        : (State.Season == Season.Autumn
                            ? (State.Day >= 86 ? (s.IsChild ? 14 : 10) : (s.IsChild ? 10 : 7))
                            : (s.IsChild ? 9 : 6));
                    if (State.Warmth <= 0) s.Cold = Clamp(s.Cold + Math.Max(3, baseFreezeCold - cabinColdCut), 0, 100);
                    else if (State.Warmth < coldThreshold) s.Cold = Clamp(s.Cold + Math.Max(2, baseChillCold - cabinColdCut), 0, 100);
                    else if (State.Warmth >= 55) s.Cold = Clamp(s.Cold - 28, 0, 100);
                    else s.Cold = Clamp(s.Cold - 20, 0, 100);
                }

                if (s.Hunger >= Rules.NeedHighThreshold)
                {
                    s.Health = Clamp(s.Health - (s.IsChild ? 4 : 2), 0, 100);
                    s.Morale = Clamp(s.Morale - 2, 0, 100);
                }
                if (s.Cold >= Rules.NeedHighThreshold)
                {
                    s.Health = Clamp(s.Health - (s.IsChild ? 3 : 2), 0, 100);
                    s.Morale = Clamp(s.Morale - 1, 0, 100);
                }

                if (s.Injury > 0 && unfed == 0 && State.Warmth >= coldThreshold)
                {
                    int nightHeal = HasLivingNurse(s.Id) ? 8 : 4;
                    s.Injury = Clamp(s.Injury - nightHeal, 0, 100);
                }
                if (State.Season != Season.Winter && unfed == 0 && rations == RationLevel.Full && !s.Sick && State.Warmth >= coldThreshold && s.Health < 100)
                {
                    s.Health = Clamp(s.Health + 2, 0, 100);
                }
            }
        }

        bool HasHealthyCaretaker()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && !s.Sick && s.Trait == Trait.Hearthwise)
                {
                    return true;
                }
            }
            return false;
        }

        void ApplySicknessNight(SeededRng rng)
        {
            bool nurseBonus = HasHealthyCaretaker();
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (!s.Alive || !s.Sick)
                {
                    continue;
                }
                bool rested = s.Job == Job.Rest || State.SickForcedRestTonight;
                s.Health = Clamp(s.Health - (rested ? Rules.SickRestDamage : Rules.SickWorkDamage), 0, 100);
                if (rested)
                {
                    int chance = 50 + (nurseBonus ? 15 : 0) + (s.Morale >= Rules.HighMoraleThreshold ? 15 : 0);
                    if (rng.Chance(chance))
                    {
                        s.Sick = false;
                        s.Morale = Clamp(s.Morale + 6, 0, 100);
                        AddLog(s.Name + " recovers overnight.");
                        if (_todayCtx != null && string.IsNullOrEmpty(_todayCtx.RecoveredName)) _todayCtx.RecoveredName = s.Name;
                    }
                }
            }
            State.SickForcedRestTonight = false;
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
                s.Morale = Clamp(s.Morale - 10, 0, 100);
                left--;
            }
        }

        void DamageAll(int amount)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive)
                {
                    s.Health = Clamp(s.Health - amount, 0, 100);
                }
            }
        }

        void ShiftAllMorale(int delta)
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive)
                {
                    s.Morale = Clamp(s.Morale + delta, 0, 100);
                }
            }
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
                    AddLog(s.Name + " dies in the night.");
                    if (_todayCtx != null && string.IsNullOrEmpty(_todayCtx.DiedName)) _todayCtx.DiedName = s.Name;
                    ShiftAllMorale(s.IsFamily ? -22 : -14);
                }
            }
        }

        bool CheckEnd()
        {
            if (State.LivingCount() <= 0)
            {
                State.Phase = DayPhase.Lost;
                State.PendingEvent = EventKind.None;
                State.PendingStoryId = "";
                State.Ending = EndingId.CampLost;
                State.OutcomeReason = StoryCatalog.FindEnding(State.Ending).Subtitle;
                AddLog(State.OutcomeReason);
                return true;
            }
            return false;
        }

        Survivor FirstLivingChild()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                if (State.Survivors[i].Alive && State.Survivors[i].IsChild) return State.Survivors[i];
            }
            return null;
        }

        Survivor FirstHealthyAdult()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && !s.IsChild && !s.Sick && s.Health >= 30) return s;
            }
            return null;
        }

        Survivor FirstLivingAdult()
        {
            for (int i = 0; i < State.Survivors.Count; i++)
            {
                Survivor s = State.Survivors[i];
                if (s.Alive && !s.IsChild) return s;
            }
            return null;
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

        static Survivor Make(int id, string name, Trait trait, int age, bool isChild, bool isFamily, string backstory)
        {
            return new Survivor
            {
                Id = id,
                Name = name,
                Trait = trait,
                Age = age,
                IsChild = isChild,
                IsFamily = isFamily,
                Backstory = backstory,
                Health = 100,
                Morale = Rules.StartMorale,
                ConsecutiveWorkDays = 0,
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
