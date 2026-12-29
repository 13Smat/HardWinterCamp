using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class PauseAndAccessibilityTests
    {
        [Fact]
        public void TextSizeScalingIncreasesFontsPredictably()
        {
            Assert.Equal(1.0f, CampUiLayout.TextScaleFor(TextSizeMode.Normal));
            Assert.True(CampUiLayout.TextScaleFor(TextSizeMode.Large) > 1.1f);

            Assert.Equal(16, CampUiLayout.ScaleFont(16, TextSizeMode.Normal));
            Assert.True(CampUiLayout.ScaleFont(16, TextSizeMode.Large) > 16);
            Assert.True(CampUiLayout.ScaleFont(12, TextSizeMode.Large) > 12);
            Assert.True(CampUiLayout.ScaleFont(8, TextSizeMode.Normal) >= 10);
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        public void LayoutAndModalsFitCleanlyAcrossResolutionsWithLargeText(int w, int h)
        {
            PlayLayout layout = CampUiLayout.Compute(w, h);
            Assert.True(layout.VirtualW >= 1279f);
            Assert.True(layout.VirtualH >= 719f);
            // Pause modal (420x344), Settings modal (500x486), Epilogue modal (760x616) must fit inside VirtualW x VirtualH
            Assert.True(420f < layout.VirtualW && 344f < layout.VirtualH);
            Assert.True(500f < layout.VirtualW && 486f < layout.VirtualH);
            Assert.True(760f < layout.VirtualW && 616f < layout.VirtualH);

            // Large text scale still keeps survivor names and controls inside PanelW
            Assert.True(layout.PanelW >= 420f);
            Assert.True(CampUiLayout.ScaleFont(16, TextSizeMode.Large) <= 20);
        }

        [Fact]
        public void PlaytestCommandParsesPauseAndTextSize()
        {
            PlaytestCommand cmd;
            string err;
            Assert.True(PlaytestCommandParser.TryParse("pause", out cmd, out err));
            Assert.Equal(PlaytestVerb.Pause, cmd.Verb);
            Assert.Equal("open", cmd.Argument1);

            Assert.True(PlaytestCommandParser.TryParse("pause close", out cmd, out err));
            Assert.Equal(PlaytestVerb.Pause, cmd.Verb);
            Assert.Equal("close", cmd.Argument1);

            Assert.True(PlaytestCommandParser.TryParse("textsize large", out cmd, out err));
            Assert.Equal(PlaytestVerb.TextSize, cmd.Verb);
            Assert.Equal(TextSizeMode.Large, cmd.TextSize);

            Assert.True(PlaytestCommandParser.TryParse("textsize normal", out cmd, out err));
            Assert.Equal(TextSizeMode.Normal, cmd.TextSize);

            Assert.False(PlaytestCommandParser.TryParse("textsize giant", out cmd, out err));
        }
    }
}
