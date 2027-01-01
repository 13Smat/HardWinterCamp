using System;

namespace HardWinterCamp.Simulation
{
    /// <summary>
    /// Collapse state for the right-hand assignments panel in the 3D view.
    /// The 2D view always shows the full panel. Pure logic, no Unity.
    /// </summary>
    public static class HudPanelState
    {
        public const string FileName = "hard-winter-camp-hud.txt";
        public const float CollapsedRailWidth = 64f;
        public const float ToggleSize = 48f;

        /// <summary>3D starts collapsed so the camp is visible until the player opens the panel.</summary>
        public static bool DefaultCollapsed3D { get { return true; } }

        public static bool ParseCollapsed(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return DefaultCollapsed3D;
            string t = text.Trim();
            if (t.Equals("expanded", StringComparison.OrdinalIgnoreCase) || t == "0") return false;
            if (t.Equals("collapsed", StringComparison.OrdinalIgnoreCase) || t == "1") return true;
            return DefaultCollapsed3D;
        }

        public static string Serialize(bool collapsed)
        {
            return collapsed ? "collapsed" : "expanded";
        }

        /// <summary>True when the full assignments panel should be drawn.</summary>
        public static bool ShowFullAssignments(bool view3D, bool collapsed3D, bool buildDrawerOpen)
        {
            if (buildDrawerOpen) return false;
            if (!view3D) return true;
            return !collapsed3D;
        }

        /// <summary>True when the 3D view should draw the narrow rail and its toggle.</summary>
        public static bool ShowCollapsedRail(bool view3D, bool collapsed3D, bool buildDrawerOpen)
        {
            return view3D && collapsed3D && !buildDrawerOpen;
        }

        public static bool ToggleApplies(bool view3D, bool playScreen, bool modalOpen)
        {
            return view3D && playScreen && !modalOpen;
        }

        public static float RailLeft(float virtualWidth)
        {
            return virtualWidth - CampUiLayout.Margin - CollapsedRailWidth;
        }

        /// <summary>Critical survivor state that stays visible on the collapsed rail.</summary>
        public static bool IsCriticalSurvivor(bool alive, bool sick, bool injured, bool forcedRest, int health)
        {
            if (!alive) return false;
            return sick || injured || forcedRest || health < 40;
        }
    }
}
