using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class HudPanelStateTests
    {
        [Fact]
        public void ThreeD_defaults_to_collapsed_and_twoD_keeps_the_full_panel()
        {
            Assert.True(HudPanelState.DefaultCollapsed3D);
            Assert.True(HudPanelState.ParseCollapsed(null));
            Assert.True(HudPanelState.ParseCollapsed(""));
            Assert.False(HudPanelState.ShowFullAssignments(true, HudPanelState.DefaultCollapsed3D, false));
            Assert.True(HudPanelState.ShowCollapsedRail(true, HudPanelState.DefaultCollapsed3D, false));
            Assert.True(HudPanelState.ShowFullAssignments(false, true, false));
            Assert.False(HudPanelState.ShowCollapsedRail(false, true, false));
        }

        [Fact]
        public void Saved_state_round_trips_and_unknown_text_falls_back_to_collapsed()
        {
            Assert.False(HudPanelState.ParseCollapsed(HudPanelState.Serialize(false)));
            Assert.True(HudPanelState.ParseCollapsed(HudPanelState.Serialize(true)));
            Assert.False(HudPanelState.ParseCollapsed(" expanded "));
            Assert.True(HudPanelState.ParseCollapsed("nope"));
        }

        [Fact]
        public void Build_drawer_hides_both_the_panel_and_the_rail()
        {
            Assert.False(HudPanelState.ShowFullAssignments(true, false, true));
            Assert.False(HudPanelState.ShowCollapsedRail(true, true, true));
            Assert.False(HudPanelState.ShowFullAssignments(false, false, true));
        }

        [Fact]
        public void Tab_toggle_only_applies_in_3D_play_without_a_modal()
        {
            Assert.True(HudPanelState.ToggleApplies(true, true, false));
            Assert.False(HudPanelState.ToggleApplies(false, true, false));
            Assert.False(HudPanelState.ToggleApplies(true, false, false));
            Assert.False(HudPanelState.ToggleApplies(true, true, true));
        }

        [Fact]
        public void Collapsed_rail_is_narrow_and_keeps_critical_survivor_states()
        {
            Assert.True(HudPanelState.CollapsedRailWidth < 120f);
            Assert.True(HudPanelState.ToggleSize >= 44f);
            Assert.True(HudPanelState.RailLeft(1280f) > 1100f);
            Assert.True(HudPanelState.IsCriticalSurvivor(true, true, false, false, 80));
            Assert.True(HudPanelState.IsCriticalSurvivor(true, false, true, false, 80));
            Assert.True(HudPanelState.IsCriticalSurvivor(true, false, false, true, 80));
            Assert.True(HudPanelState.IsCriticalSurvivor(true, false, false, false, 25));
            Assert.False(HudPanelState.IsCriticalSurvivor(true, false, false, false, 80));
            Assert.False(HudPanelState.IsCriticalSurvivor(false, true, true, true, 0));
        }
    }
}
