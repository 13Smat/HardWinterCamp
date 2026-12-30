using System;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class FamilyAndMoraleTests
    {
        [Fact]
        public void NewRun_starts_with_family_of_three()
        {
            GameSim sim = GameSim.NewRun(42, 1);
            Assert.Equal(3, sim.State.Survivors.Count);
            Assert.Equal("David Mercer", sim.State.Survivors[0].Name);
            Assert.Equal("Clara Mercer", sim.State.Survivors[1].Name);
            Assert.Equal("Milo Mercer", sim.State.Survivors[2].Name);
            Assert.False(sim.State.Survivors[0].IsChild);
            Assert.False(sim.State.Survivors[1].IsChild);
            Assert.True(sim.State.Survivors[2].IsChild);
            Assert.Equal(11, sim.State.Survivors[2].Age);
            Assert.Equal(3, sim.State.LivingFamilyCount());
            Assert.Equal(Rules.StartFamilyBond, sim.State.FamilyBond);
            for (int i = 0; i < 3; i++)
            {
                Assert.True(sim.State.Survivors[i].IsFamily);
                Assert.Equal(Rules.StartMorale, sim.State.Survivors[i].Morale);
                Assert.False(string.IsNullOrEmpty(sim.State.Survivors[i].Backstory));
            }
        }

        [Fact]
        public void Child_cannot_scout_alone_and_icon_is_disabled()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            Survivor milo = sim.State.Find(3);
            Assert.False(JobIcons.Enabled(milo, Job.Scout));
            Assert.True(JobIcons.Enabled(milo, Job.Food));
            Assert.True(JobIcons.Enabled(milo, Job.Heat));
            Assert.True(JobIcons.Enabled(milo, Job.Rest));
            Assert.Contains("child", JobIcons.Tooltip(milo, Job.Scout).ToLowerInvariant());
            Assert.Throws<InvalidOperationException>(() => sim.Assign(3, Job.Scout));
        }

        [Fact]
        public void Child_tires_on_heavy_wood_work_and_recovers_on_rest()
        {
            GameSim sim = GameSim.NewRun(10, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Wood);
            sim.EndDay();
            Survivor milo = sim.State.Find(3);
            Assert.Equal(100 - Rules.ChildHeavyWorkDamage, milo.Health);
            Assert.Equal(1, milo.ConsecutiveWorkDays);

            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            Assert.Equal(100, milo.Health);
            Assert.Equal(0, milo.ConsecutiveWorkDays);
        }

        [Fact]
        public void Child_map_person_is_marked_IsChild()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            MapPerson david = p.People.Find(x => x.Name == "David");
            MapPerson milo = p.People.Find(x => x.Name == "Milo");
            Assert.NotNull(david);
            Assert.NotNull(milo);
            Assert.False(david.IsChild);
            Assert.True(milo.IsChild);
        }

        [Fact]
        public void Save_and_load_preserves_family_morale_and_bond()
        {
            GameSim sim = GameSim.NewRun(15, 1);
            sim.State.FamilyBond = 82;
            sim.State.Find(3).Morale = 54;
            sim.State.Find(3).ConsecutiveWorkDays = 2;
            string json = sim.Save();
            GameSim loaded = GameSim.Load(json);
            Assert.Equal(82, loaded.State.FamilyBond);
            Assert.Equal(54, loaded.State.Find(3).Morale);
            Assert.Equal(2, loaded.State.Find(3).ConsecutiveWorkDays);
            Assert.True(loaded.State.Find(3).IsChild);
            Assert.True(loaded.State.Find(1).IsFamily);
        }

        [Fact]
        public void Seeded_sensible_strategy_wins_and_careless_fails()
        {
            int sensibleWins = 0;
            int carelessWins = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                if (PolicyRunner.Play(seed, new SensiblePolicy()) == DayPhase.Won) sensibleWins++;
                if (PolicyRunner.Play(seed, new CarelessPolicy()) == DayPhase.Won) carelessWins++;
            }
            Assert.True(sensibleWins >= 25, "Expected sensible strategy to win at least 25/40 seeds, won " + sensibleWins);
            Assert.True(carelessWins <= 4, "Expected careless strategy to win at most 4/40 seeds, won " + carelessWins);
        }

        [Fact]
        public void Low_family_bond_drains_morale_and_slows_rest_recovery()
        {
            GameSim low = GameSim.NewRun(42, 1);
            low.State.FamilyBond = 15; // fractured (< 20)
            low.State.Survivors[0].Health = 70;
            low.Assign(1, Job.Rest);
            low.Assign(2, Job.Wood);
            low.Assign(3, Job.Food);
            low.EndDay();

            GameSim high = GameSim.NewRun(42, 1);
            high.State.FamilyBond = 85; // strong (>= 75)
            high.State.Survivors[0].Health = 70;
            high.Assign(1, Job.Rest);
            high.Assign(2, Job.Wood);
            high.Assign(3, Job.Food);
            high.EndDay();

            Assert.True(high.State.Survivors[0].Health > low.State.Survivors[0].Health,
                "Strong bond should heal more on Rest than fractured bond");
            Assert.True(high.State.Survivors[1].Morale > low.State.Survivors[1].Morale,
                "Strong bond should sustain higher morale than fractured bond");
        }

        [Fact]
        public void Hardliner_is_viable_but_does_not_beat_sensible_or_family()
        {
            int sensibleWins = 0, familyWins = 0, hardlinerWins = 0;
            var sensible = new SensiblePolicy();
            var family = new FamilyFirstPolicy();
            var hardliner = new HardlinerPolicy();
            int hardlinerWinterWins = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                if (RunPolicy(seed, sensible) == DayPhase.Won) sensibleWins++;
                if (RunPolicy(seed, family) == DayPhase.Won) familyWins++;
                if (RunPolicy(seed, hardliner) == DayPhase.Won) hardlinerWins++;
                if (PolicyRunner.PlayDetail(seed, hardliner, true).Phase == DayPhase.Won) hardlinerWinterWins++;
            }
            Assert.True(hardlinerWinterWins >= 25, "Hardliner should remain viable in Winter (got " + hardlinerWinterWins + "/60)");
            Assert.True(hardlinerWins >= 10, "Hardliner should remain viable over the multi-season campaign (got " + hardlinerWins + "/60)");
            Assert.True(hardlinerWins <= sensibleWins, "Hardliner (" + hardlinerWins + ") should not beat sensible (" + sensibleWins + ")");
            Assert.True(hardlinerWins <= familyWins, "Hardliner (" + hardlinerWins + ") should not beat family (" + familyWins + ")");
        }

        static DayPhase RunPolicy(int seed, IPlayPolicy policy)
        {
            GameSim sim = GameSim.NewRun(seed, 1);
            int guard = 0;
            while ((sim.State.Phase == DayPhase.Planning || sim.State.Phase == DayPhase.AwaitingEvent) && guard++ < 400)
            {
                if (sim.State.PendingChapter > 0) { sim.DismissChapter(); continue; }
                if (sim.State.PendingJournal) { sim.DismissJournal(); continue; }
                if (sim.State.Phase == DayPhase.AwaitingEvent)
                {
                    if (sim.State.PendingEvent == EventKind.Story) sim.ChooseStory(policy.ChooseStory(sim));
                    else sim.ChooseEvent(policy.Choose(sim));
                    continue;
                }
                policy.Assign(sim);
                sim.EndDay();
            }
            return sim.State.Phase;
        }
    }
}
