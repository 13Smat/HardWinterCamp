using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class NarrativeQaRegressionTests
    {
        [Fact]
        public void RandomEventsNeverReferenceDeadFamilyMembersOrSelfCheckFever()
        {
            GameSim sim = GameSim.NewRun(42, 1);
            sim.State.Find(1).Alive = false;
            sim.State.Find(3).Alive = false;
            sim.State.Find(2).Sick = true;

            RandomEventNarrative storm = StoryCatalog.DescribeRandomEvent(sim.State, EventKind.Storm);
            Assert.DoesNotContain("David", storm.Speaker);
            Assert.DoesNotContain("David", storm.Body);
            Assert.DoesNotContain("Milo", storm.Body);

            RandomEventNarrative sick = StoryCatalog.DescribeRandomEvent(sim.State, EventKind.Sickness);
            Assert.DoesNotContain("Clara presses a hand to Clara", sick.Body);
            Assert.DoesNotContain("David", sick.Body);

            RandomEventNarrative strangers = StoryCatalog.DescribeRandomEvent(sim.State, EventKind.Strangers);
            Assert.DoesNotContain("David", strangers.Speaker);
            Assert.DoesNotContain("David", strangers.Body);
            Assert.DoesNotContain("Milo", strangers.Body);
        }

        [Fact]
        public void BeatsRequiringDeadCharactersAreSkippedAndWhiteoutAdaptsWithoutMilo()
        {
            GameSim sim = GameSim.NewRun(42, 1);
            sim.State.Find(3).Alive = false;

            Assert.Null(StoryCatalog.BeatForDay(sim.State, 4));
            Assert.Null(StoryCatalog.BeatForDay(sim.State, 8));
            Assert.Null(StoryCatalog.BeatForDay(sim.State, 13));

            StoryBeatDef climax = StoryCatalog.BeatForDay(sim.State, 18);
            Assert.NotNull(climax);
            Assert.DoesNotContain("Milo", climax.ResolveSpeaker(sim.State));
            Assert.DoesNotContain("Milo", climax.ResolveBody(sim.State));
        }

        [Fact]
        public void JournalNeverReferencesDeadFamilyMembersAndFallsBackToLivingAuthor()
        {
            GameSim sim = GameSim.NewRun(99, 1);
            sim.State.Find(1).Alive = false;
            sim.State.Find(2).Alive = false;

            for (int day = 1; day <= 12; day++)
            {
                var ctx = new DayJournalContext
                {
                    Day = day,
                    HadStorm = (day % 3 == 0),
                    Froze = (day % 4 == 0),
                    UnfedCount = (day % 5 == 0) ? 1 : 0,
                    ColdNight = (day % 2 == 0)
                };
                JournalEntry e = JournalGenerator.WriteNight(sim.State, ctx);
                sim.State.Journal.Add(e);
                Assert.Equal("Milo", e.Author);
                Assert.DoesNotContain("Mom", e.Body);
                Assert.DoesNotContain("Clara", e.Body);
                Assert.DoesNotContain("Dad", e.Body);
                Assert.DoesNotContain("David", e.Body);
            }

            sim.State.Find(3).Alive = false;
            sim.State.Survivors.Add(new Survivor { Id = 4, Name = "Elias Vance", Alive = true, Health = 90, Morale = 60 });
            JournalEntry eliasEntry = JournalGenerator.WriteNight(sim.State, new DayJournalContext { Day = 13 });
            Assert.Equal("Elias", eliasEntry.Author);
            Assert.DoesNotContain("David", eliasEntry.Body);
            Assert.DoesNotContain("Clara", eliasEntry.Body);
            Assert.DoesNotContain("Milo", eliasEntry.Body);
        }

        [Fact]
        public void JournalAuthorUsesFirstPersonInsteadOfOwnName()
        {
            GameSim sim = GameSim.NewRun(42, 1);
            var ctx = new DayJournalContext
            {
                Day = 1, // Clara writes Day 1
                WoodGathered = 2,
                FoodGathered = 2
            };
            ctx.WoodWorkers.Add("David Mercer");
            ctx.FoodWorkers.Add("Clara Mercer");

            JournalEntry entry = JournalGenerator.WriteNight(sim.State, ctx);
            Assert.Equal("Clara", entry.Author);
            Assert.DoesNotContain("Clara", entry.Body);
        }
    }
}
