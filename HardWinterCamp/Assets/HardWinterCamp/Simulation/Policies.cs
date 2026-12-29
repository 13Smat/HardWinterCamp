using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public interface IPlayPolicy
    {
        string Name { get; }
        void Assign(GameSim sim);
        EventChoice Choose(GameSim sim);
        string ChooseStory(GameSim sim);
    }

    public sealed class SensiblePolicy : IPlayPolicy
    {
        public string Name { get { return "sensible"; } }

        public void Assign(GameSim sim)
        {
            GameState st = sim.State;
            var workers = new List<Survivor>();
            for (int i = 0; i < st.Survivors.Count; i++)
            {
                Survivor s = st.Survivors[i];
                if (!s.Alive) continue;
                if (s.ForcedRestToday || s.Sick || s.Health < 55 || (s.IsChild && s.ConsecutiveWorkDays >= 2))
                {
                    sim.Assign(s.Id, Job.Rest);
                }
                else
                {
                    workers.Add(s);
                }
            }

            int eaters = st.LivingCount();
            bool needHeat = st.Warmth < 58 && st.Wood >= 3;
            bool needWood = st.Wood < 6;
            bool needFood = st.Food < eaters * 2 + 2;

            // Assign specialists first.
            if (needHeat)
            {
                Survivor stoker = TakeBest(workers, Trait.Hearthwise, allowChild: true);
                if (stoker != null) sim.Assign(stoker.Id, Job.Heat);
            }
            if (needWood || st.Wood < 9)
            {
                Survivor chopper = TakeBest(workers, Trait.Woodwise, allowChild: false);
                if (chopper != null) sim.Assign(chopper.Id, Job.Wood);
            }
            if (needFood)
            {
                Survivor forager = TakeBest(workers, Trait.Forager, allowChild: true);
                if (forager != null) sim.Assign(forager.Id, Job.Food);
            }

            // Remaining workers balance food, wood, heat, and occasional scouting (adults only).
            for (int i = 0; i < workers.Count; i++)
            {
                Survivor s = workers[i];
                if (s.IsChild)
                {
                    if (st.Warmth < 64 && st.Wood >= 4) sim.Assign(s.Id, Job.Heat);
                    else sim.Assign(s.Id, Job.Food);
                }
                else if (st.Food < eaters * 2 + 1)
                {
                    sim.Assign(s.Id, Job.Food);
                }
                else if (st.Wood < 7)
                {
                    sim.Assign(s.Id, Job.Wood);
                }
                else if (!st.ScoutedToday && st.Day < Rules.WinterDays && st.Food >= eaters + 3 && st.Wood >= 5)
                {
                    sim.Assign(s.Id, Job.Scout);
                }
                else if (st.Warmth < 70 && st.Wood >= 4)
                {
                    sim.Assign(s.Id, Job.Heat);
                }
                else
                {
                    sim.Assign(s.Id, Job.Food);
                }
            }
        }

        static Survivor TakeBest(List<Survivor> pool, Trait preferred, bool allowChild)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i].Trait == preferred && (allowChild || !pool[i].IsChild))
                {
                    Survivor s = pool[i];
                    pool.RemoveAt(i);
                    return s;
                }
            }
            for (int i = 0; i < pool.Count; i++)
            {
                if (allowChild || !pool[i].IsChild)
                {
                    Survivor s = pool[i];
                    pool.RemoveAt(i);
                    return s;
                }
            }
            return null;
        }

        public EventChoice Choose(GameSim sim)
        {
            GameState st = sim.State;
            IReadOnlyList<EventChoice> choices = sim.AvailableChoices();
            if (st.PendingEvent == EventKind.Storm)
            {
                return st.Wood >= 5 ? EventChoice.StormShelter : EventChoice.StormScoutOnly;
            }
            if (st.PendingEvent == EventKind.Sickness)
            {
                if (Has(choices, EventChoice.SickExtraRations) && st.Food >= st.LivingCount() + 5)
                {
                    return EventChoice.SickExtraRations;
                }
                return EventChoice.SickBedRest;
            }
            if (Has(choices, EventChoice.StrangersShare) && st.Food >= st.LivingCount() + 5)
            {
                return EventChoice.StrangersShare;
            }
            return EventChoice.StrangersTurnAway;
        }

        public string ChooseStory(GameSim sim)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            string[] preferred =
            {
                "milo_radio", "fix_radio",
                "elias_join", "elias_helped",
                "pry_floor", "leave_pantry",
                "signal_fire", "ridge_crate",
                "nora_join", "nora_trade",
                "debt_haul", "debt_feast",
                "final_huddle", "final_burn"
            };
            for (int p = 0; p < preferred.Length; p++)
            {
                for (int i = 0; i < opts.Count; i++)
                {
                    if (opts[i].Id == preferred[p]) return opts[i].Id;
                }
            }
            return opts.Count > 0 ? opts[0].Id : "";
        }

        static bool Has(IReadOnlyList<EventChoice> list, EventChoice choice)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == choice) return true;
            }
            return false;
        }
    }

    public sealed class CarelessPolicy : IPlayPolicy
    {
        public string Name { get { return "careless"; } }

        public void Assign(GameSim sim)
        {
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                Survivor s = sim.State.Survivors[i];
                if (s.Alive)
                {
                    sim.Assign(s.Id, Job.Food);
                }
            }
        }

        public EventChoice Choose(GameSim sim)
        {
            if (sim.State.PendingEvent == EventKind.Storm)
            {
                return EventChoice.StormWorkThrough;
            }
            if (sim.State.PendingEvent == EventKind.Sickness)
            {
                return EventChoice.SickKeepWorking;
            }
            IReadOnlyList<EventChoice> choices = sim.AvailableChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i] == EventChoice.StrangersTakeIn)
                {
                    return EventChoice.StrangersTakeIn;
                }
            }
            return EventChoice.StrangersTurnAway;
        }

        public string ChooseStory(GameSim sim)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            return opts.Count > 0 ? opts[opts.Count - 1].Id : "";
        }
    }

    public static class PolicyRunner
    {
        public static DayPhase Play(int seed, IPlayPolicy policy)
        {
            GameSim sim = GameSim.NewRun(seed, 1);
            int guard = 0;
            while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && guard < 120)
            {
                guard++;
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else if (sim.State.Phase == DayPhase.AwaitingEvent)
                {
                    if (sim.State.PendingEvent == EventKind.Story)
                    {
                        sim.ChooseStory(policy.ChooseStory(sim));
                    }
                    else
                    {
                        sim.ChooseEvent(policy.Choose(sim));
                    }
                }
            }
            return sim.State.Phase;
        }
    }
}
