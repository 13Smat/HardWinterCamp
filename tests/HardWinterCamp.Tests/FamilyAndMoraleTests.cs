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
    }
}
