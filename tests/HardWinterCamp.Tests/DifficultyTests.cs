using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class DifficultyTests
    {
        [Fact]
        public void Ironwood_mode_disallows_day_reload()
        {
            GameSim sim = GameSim.NewRun(12, 1, DifficultyMode.Ironwood);
            Assert.Equal(DifficultyMode.Ironwood, sim.State.Difficulty);
            Assert.False(sim.CanReloadDayStart());
            Assert.False(sim.ReloadDayStart());
        }

        [Fact]
        public void Story_mode_snapshots_morning_and_reloads_cleanly_even_after_loss()
        {
            GameSim sim = GameSim.NewRun(12, 1, DifficultyMode.Story);
            Assert.Equal(DifficultyMode.Story, sim.State.Difficulty);
            Assert.True(sim.CanReloadDayStart());

            int startFood = sim.State.Food;
            int startWood = sim.State.Wood;

            sim.State.Food = 0;
            sim.State.Wood = 0;
            sim.State.Warmth = 0;
            for (int i = 0; i < sim.State.Survivors.Count; i++) sim.State.Survivors[i].Health = 1;
            sim.Assign(1, Job.Food);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Food);
            sim.EndDay();
            Assert.Equal(DayPhase.Lost, sim.State.Phase);
            Assert.True(sim.CanReloadDayStart());

            Assert.True(sim.ReloadDayStart());
            Assert.Equal(DayPhase.Planning, sim.State.Phase);
            Assert.Equal(1, sim.State.Day);
            Assert.Equal(startFood, sim.State.Food);
            Assert.Equal(startWood, sim.State.Wood);
            Assert.Equal(3, sim.State.LivingCount());
        }

        [Fact]
        public void Save_and_load_preserves_difficulty_and_story_snapshot()
        {
            GameSim sim = GameSim.NewRun(33, 1, DifficultyMode.Story);
            GameSim loaded = GameSim.Load(sim.Save());
            Assert.Equal(DifficultyMode.Story, loaded.State.Difficulty);
            Assert.True(loaded.CanReloadDayStart());
        }
    }
}
