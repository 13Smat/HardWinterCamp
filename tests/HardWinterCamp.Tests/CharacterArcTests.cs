using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class CharacterArcTests
    {
        [Fact]
        public void CharacterArcBeatsExistOnDays3_14_19AndRespectLivingChecks()
        {
            var sim = GameSim.NewRun(21, 1);

            sim.State.Day = 3;
            Assert.Equal("act1_milo_shadows", StoryCatalog.BeatForDay(sim.State).Id);

            sim.State.Day = 14;
            Assert.Equal("act3_milo_courage", StoryCatalog.BeatForDay(sim.State).Id);

            sim.State.Day = 19;
            Assert.Equal("act3_couple_reckoning", StoryCatalog.BeatForDay(sim.State).Id);

            // If Milo dies, Day 3 and Day 14 Milo beats must not fire
            sim.State.Survivors[2].Alive = false;
            sim.State.Day = 14;
            Assert.Null(StoryCatalog.BeatForDay(sim.State));

            // If Clara dies, Day 19 couple reckoning must not fire
            sim.State.Survivors[1].Alive = false;
            sim.State.Day = 19;
            Assert.Null(StoryCatalog.BeatForDay(sim.State));
        }

        [Fact]
        public void EpilogueReflectsMiloBraveVsScaredAndCoupleResolvedVsStrained()
        {
            var braveSim = GameSim.NewRun(5, 1);
            braveSim.State.Phase = DayPhase.Won;
            braveSim.State.AddFlag("milo_brave_step");
            braveSim.State.AddFlag("milo_arc_brave");
            braveSim.State.AddFlag("couple_arc_resolved");

            List<string> braveArcs = StoryCatalog.CharacterArcEpilogues(braveSim.State);
            Assert.Equal(2, braveArcs.Count);
            Assert.Contains("unafraid of the dark", braveArcs[0]);
            Assert.Contains("closer than they entered", braveArcs[1]);

            var strainedSim = GameSim.NewRun(5, 1);
            strainedSim.State.Phase = DayPhase.Won;
            strainedSim.State.AddFlag("milo_arc_scared");
            strainedSim.State.AddFlag("couple_arc_strained");

            List<string> strainedArcs = StoryCatalog.CharacterArcEpilogues(strainedSim.State);
            Assert.Equal(2, strainedArcs.Count);
            Assert.Contains("pocket flashlight", strainedArcs[0]);
            Assert.Contains("quiet frost", strainedArcs[1]);
        }

        [Fact]
        public void CharacterArcEpiloguesNeverMentionDeadCharactersAndEmptyOnCampLost()
        {
            var sim = GameSim.NewRun(8, 1);
            sim.State.Phase = DayPhase.Won;
            sim.State.Survivors[2].Alive = false; // Milo died
            sim.State.AddFlag("milo_arc_brave");
            sim.State.AddFlag("couple_arc_resolved");

            List<string> arcs = StoryCatalog.CharacterArcEpilogues(sim.State);
            Assert.Single(arcs);
            Assert.DoesNotContain("Milo", arcs[0]);

            sim.State.Phase = DayPhase.Lost;
            Assert.Empty(StoryCatalog.CharacterArcEpilogues(sim.State));
        }
    }
}
