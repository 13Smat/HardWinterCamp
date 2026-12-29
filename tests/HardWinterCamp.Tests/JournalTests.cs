using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class JournalTests
    {
        [Fact]
        public void Ending_a_day_writes_a_nightly_journal_entry_and_sets_PendingJournal()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            Assert.Empty(sim.State.Journal);
            Assert.False(sim.State.PendingJournal);

            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Heat);
            sim.EndDay();

            Assert.Single(sim.State.Journal);
            Assert.True(sim.State.PendingJournal);
            JournalEntry entry = sim.State.Journal[0];
            Assert.Equal(1, entry.Day);
            Assert.Equal("Clara", entry.Author);
            Assert.False(string.IsNullOrWhiteSpace(entry.Body));

            sim.DismissJournal();
            Assert.False(sim.State.PendingJournal);
        }

        [Fact]
        public void Milo_writes_every_third_night_when_alive()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            var policy = new SensiblePolicy();
            while (sim.State.Day <= 3 && sim.State.Phase != DayPhase.Lost)
            {
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else if (sim.State.PendingEvent == EventKind.Story)
                {
                    sim.ChooseStory(policy.ChooseStory(sim));
                }
                else
                {
                    sim.ChooseEvent(policy.Choose(sim));
                }
            }
            Assert.True(sim.State.Journal.Count >= 3);
            Assert.Equal("Milo", sim.State.Journal[2].Author);
        }

        [Fact]
        public void Journal_reflects_story_choices_and_survives_save_load()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Heat);
            sim.EndDay();
            sim.DismissJournal();

            // Day 2 triggers act1_radio
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            Assert.Equal(EventKind.Story, sim.State.PendingEvent);
            sim.ChooseStory("milo_radio");

            Assert.Equal(2, sim.State.Journal.Count);
            Assert.Contains("The Dead Radio", sim.State.Journal[1].Title);
            Assert.Contains("Milo", sim.State.Journal[1].Body);

            GameSim loaded = GameSim.Load(sim.Save());
            Assert.Equal(2, loaded.State.Journal.Count);
            Assert.True(loaded.State.PendingJournal);
            Assert.Equal(sim.State.Journal[1].Body, loaded.State.Journal[1].Body);
        }

        [Fact]
        public void Journal_never_prints_zero_wood_or_zero_food_when_gathering_only_one()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Heat);
            sim.Assign(3, Job.Rest);
            sim.EndDay();
            string body = sim.State.Journal[0].Body;
            Assert.DoesNotContain("0 food", body);
            Assert.DoesNotContain("0 wood", body);
            Assert.Contains("wood", body);
        }
    }
}
