using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class PlaytestCommandTests
    {
        [Fact]
        public void Parses_new_with_seed_and_assign_by_name()
        {
            PlaytestCommand command;
            string error;
            Assert.True(PlaytestCommandParser.TryParse("new 42", out command, out error));
            Assert.Equal(PlaytestVerb.New, command.Verb);
            Assert.Equal(42, command.Seed);

            Assert.True(PlaytestCommandParser.TryParse("assign Mara wood", out command, out error));
            Assert.Equal(PlaytestVerb.Assign, command.Verb);
            Assert.Equal("Mara", command.Argument1);
            Assert.Equal(Job.Wood, command.Job);
        }

        [Fact]
        public void Parses_event_choices_and_rejects_unknown_commands()
        {
            PlaytestCommand command;
            string error;
            Assert.True(PlaytestCommandParser.TryParse("next", out command, out error));
            Assert.Equal(PlaytestVerb.Next, command.Verb);
            Assert.True(PlaytestCommandParser.TryParse("choose milo_radio", out command, out error));
            Assert.Equal("milo_radio", command.Argument1);
            Assert.True(PlaytestCommandParser.TryParse("choose turnaway", out command, out error));
            Assert.Equal(EventChoice.StrangersTurnAway, command.Choice);

            Assert.False(PlaytestCommandParser.TryParse("dance", out command, out error));
            Assert.Contains("Unknown command", error);

            Assert.False(PlaytestCommandParser.TryParse("assign Mara", out command, out error));
            Assert.False(PlaytestCommandParser.TryParse("new abc", out command, out error));
        }

        [Fact]
        public void Test_data_dir_cannot_be_the_player_save_folder()
        {
            string player = @"C:\Users\andys\AppData\LocalLow\Hard Winter Camp\Hard Winter Camp";
            Assert.False(PlaytestCommandParser.IsIsolatedDataDir(player, player));
            Assert.False(PlaytestCommandParser.IsIsolatedDataDir(player + @"\nested", player));
            Assert.False(PlaytestCommandParser.IsIsolatedDataDir(player.Replace('\\', '/') + "/", player));
            Assert.False(PlaytestCommandParser.IsIsolatedDataDir("", player));
            Assert.True(PlaytestCommandParser.IsIsolatedDataDir(@"C:\Users\andys\projects\hard-winter-camp\playtest-runs\run1\data", player));
        }
    }
}
