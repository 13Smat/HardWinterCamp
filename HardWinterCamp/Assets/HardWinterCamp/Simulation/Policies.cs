using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public interface IPlayPolicy
    {
        string Name { get; }
        void Assign(GameSim sim);
        EventChoice Choose(GameSim sim);
    }

    public sealed class SensiblePolicy : IPlayPolicy
    {
        public string Name { get { return "sensible"; } }

        public void Assign(GameSim sim)
        {
            GameState state = sim.State;
            var living = Living(state);
            int foodNeed = living.Count * 3;
            int heatNeed = state.Warmth < 50 ? 2 : 1;
            if (state.TodayStorm && state.StormWarned)
            {
                heatNeed = 2;
            }

            int assignedHeat = 0;
            for (int i = 0; i < living.Count; i++)
            {
                Survivor s = living[i];
                if (s.ForcedRestToday || s.Sick || s.Health < 45)
                {
                    sim.Assign(s.Id, Job.Rest);
                    continue;
                }
                if (assignedHeat < heatNeed)
                {
                    sim.Assign(s.Id, Job.Heat);
                    assignedHeat++;
                    continue;
                }
                if (state.Food < foodNeed)
                {
                    sim.Assign(s.Id, Job.Food);
                    continue;
                }
                if (state.Wood < 10)
                {
                    sim.Assign(s.Id, Job.Wood);
                    continue;
                }
                if (!state.ScoutedToday && i == living.Count - 1)
                {
                    sim.Assign(s.Id, Job.Scout);
                    continue;
                }
                sim.Assign(s.Id, state.Food < state.Wood ? Job.Food : Job.Wood);
            }
        }

        public EventChoice Choose(GameSim sim)
        {
            IReadOnlyList<EventChoice> choices = sim.AvailableChoices();
            GameState state = sim.State;
            if (state.PendingEvent == EventKind.Storm)
            {
                if (state.Wood >= 6)
                {
                    return EventChoice.StormShelter;
                }
                return EventChoice.StormScoutOnly;
            }
            if (state.PendingEvent == EventKind.Sickness)
            {
                if (Contains(choices, EventChoice.SickExtraRations) && state.Food >= 10)
                {
                    return EventChoice.SickExtraRations;
                }
                return EventChoice.SickBedRest;
            }
            if (Contains(choices, EventChoice.StrangersShare) && state.Food >= 10)
            {
                return EventChoice.StrangersShare;
            }
            return EventChoice.StrangersTurnAway;
        }

        static List<Survivor> Living(GameState state)
        {
            var list = new List<Survivor>();
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (state.Survivors[i].Alive)
                {
                    list.Add(state.Survivors[i]);
                }
            }
            return list;
        }

        static bool Contains(IReadOnlyList<EventChoice> choices, EventChoice choice)
        {
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i] == choice)
                {
                    return true;
                }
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
    }

    public static class PolicyRunner
    {
        public static DayPhase Play(int seed, IPlayPolicy policy)
        {
            GameSim sim = GameSim.NewRun(seed, 1);
            int guard = 0;
            while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && guard < 80)
            {
                guard++;
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else if (sim.State.Phase == DayPhase.AwaitingEvent)
                {
                    sim.ChooseEvent(policy.Choose(sim));
                }
            }
            return sim.State.Phase;
        }
    }
}
