using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class RationTests
    {
        [Fact]
        public void RationFoodCostScalesByLevel()
        {
            Assert.Equal(3, Rules.RationFoodCost(3, RationLevel.Full));
            Assert.Equal(2, Rules.RationFoodCost(3, RationLevel.Short));
            Assert.Equal(1, Rules.RationFoodCost(3, RationLevel.Meager));

            Assert.Equal(5, Rules.RationFoodCost(5, RationLevel.Full));
            Assert.Equal(3, Rules.RationFoodCost(5, RationLevel.Short));
            Assert.Equal(1, Rules.RationFoodCost(5, RationLevel.Meager));
        }

        [Fact]
        public void MeagerRationsSaveFoodButHitChildHarderAndLowerBond()
        {
            var sim = GameSim.NewRun(17, 1);
            sim.State.Food = 10;
            sim.State.Warmth = 70;
            int bondBefore = sim.State.FamilyBond;
            Survivor david = sim.State.Survivors[0];
            Survivor milo = sim.State.Survivors[2];
            Assert.True(milo.IsChild);

            sim.SetRations(RationLevel.Meager);
            sim.Assign(1, Job.Rest);
            sim.Assign(2, Job.Rest);
            sim.Assign(3, Job.Rest);
            int davidMoraleBefore = david.Morale;
            int miloMoraleBefore = milo.Morale;

            sim.EndDay();

            Assert.Equal(9, sim.State.Food); // 3 eaters on meager = 1 food consumed
            Assert.Equal(1, sim.State.MeagerRationDays);
            Assert.True(sim.State.HasFlag("meager_rations_used"));
            Assert.True(sim.State.FamilyBond < bondBefore);
            // Child lost more morale than adult
            int adultDrop = davidMoraleBefore - david.Morale;
            int childDrop = miloMoraleBefore - milo.Morale;
            Assert.True(childDrop > adultDrop, "Expected child morale drop > adult drop");
        }

        [Fact]
        public void ForecastReflectsSelectedRationLevel()
        {
            var sim = GameSim.NewRun(9, 1);
            sim.State.Food = 6;
            sim.Assign(1, Job.Rest);
            sim.Assign(2, Job.Rest);
            sim.Assign(3, Job.Rest);

            sim.SetRations(RationLevel.Full);
            NightForecast full = Forecast.ForTonight(sim.State);
            Assert.Equal(3, full.FoodMin);

            sim.SetRations(RationLevel.Short);
            NightForecast shortF = Forecast.ForTonight(sim.State);
            Assert.Equal(4, shortF.FoodMin);

            sim.SetRations(RationLevel.Meager);
            NightForecast meager = Forecast.ForTonight(sim.State);
            Assert.Equal(5, meager.FoodMin);
        }

        [Fact]
        public void RationsPersistInSaveCodecAndJournalReacts()
        {
            var sim = GameSim.NewRun(12, 1);
            sim.State.Food = 10;
            sim.State.Warmth = 70;
            sim.SetRations(RationLevel.Short);
            sim.Assign(1, Job.Rest);
            sim.Assign(2, Job.Rest);
            sim.Assign(3, Job.Rest);
            sim.EndDay();

            Assert.NotEmpty(sim.State.Journal);
            string body = sim.State.Journal[sim.State.Journal.Count - 1].Body.ToLowerInvariant();
            Assert.True(body.Contains("short") || body.Contains("spoons") || body.Contains("bowl"),
                "Expected journal to react to short rations, got: " + body);

            GameSim loaded = GameSim.Load(sim.Save());
            Assert.Equal(RationLevel.Short, loaded.State.Rations);
        }

        [Fact]
        public void PlaytestCommandParsesRationLevels()
        {
            PlaytestCommand cmd;
            string err;
            Assert.True(PlaytestCommandParser.TryParse("rations full", out cmd, out err));
            Assert.Equal(PlaytestVerb.Rations, cmd.Verb);
            Assert.Equal(RationLevel.Full, cmd.Rations);

            Assert.True(PlaytestCommandParser.TryParse("rations short", out cmd, out err));
            Assert.Equal(RationLevel.Short, cmd.Rations);

            Assert.True(PlaytestCommandParser.TryParse("rations meager", out cmd, out err));
            Assert.Equal(RationLevel.Meager, cmd.Rations);

            Assert.False(PlaytestCommandParser.TryParse("rations feast", out cmd, out err));
        }
    }
}
