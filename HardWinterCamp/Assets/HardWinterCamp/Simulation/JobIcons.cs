using System;

namespace HardWinterCamp.Simulation
{
    public enum JobButtonState
    {
        Normal,
        Hover,
        Selected,
        Disabled
    }

    public struct UiColor
    {
        public readonly int R;
        public readonly int G;
        public readonly int B;

        public UiColor(int r, int g, int b)
        {
            R = r;
            G = g;
            B = b;
        }
    }

    /// <summary>Pixel icons, tooltip text, colors and hit areas for survivor job buttons.</summary>
    public static class JobIcons
    {
        public const int Size = 12;

        public static readonly Job[] Jobs = { Job.Wood, Job.Food, Job.Heat, Job.Scout, Job.Rest };

        static readonly string[] Wood =
        {
            "....##......",
            "...#####....",
            "...#######..",
            "....########",
            ".....#######",
            "......####..",
            ".....####...",
            "....###.....",
            "...###......",
            "..###.......",
            ".###........",
            "............",
        };
        static readonly string[] Food =
        {
            "....####....",
            "...##..##...",
            "..##....##..",
            "..##....##..",
            "############",
            "############",
            ".##.#..#.##.",
            ".##########.",
            ".##.#..#.##.",
            "..########..",
            "..########..",
            "............"
        };
        static readonly string[] Heat =
        {
            "......#.....",
            ".....##.....",
            ".....###....",
            "....####....",
            "...######.#.",
            "..#######.#.",
            "..##########",
            ".####..#####",
            ".###....####",
            ".###....####",
            "..###..####.",
            "...#######.."
        };
        static readonly string[] Scout =
        {
            "............",
            ".###....###.",
            ".###....###.",
            ".####..####.",
            ".##########.",
            "############",
            "#..##..##..#",
            "#..##..##..#",
            "#####..#####",
            ".###....###.",
            "............",
            "............"
        };
        static readonly string[] Rest =
        {
            ".......#####",
            "..........#.",
            ".........#..",
            "........#...",
            "##.....#####",
            "##..........",
            "##.##.######",
            "############",
            "############",
            "##........##",
            "##........##",
            "............",
        };

        public static string[] Pattern(Job job)
        {
            switch (job)
            {
                case Job.Wood: return (string[])Wood.Clone();
                case Job.Food: return (string[])Food.Clone();
                case Job.Heat: return (string[])Heat.Clone();
                case Job.Scout: return (string[])Scout.Clone();
                case Job.Rest: return (string[])Rest.Clone();
                default: throw new ArgumentOutOfRangeException("job");
            }
        }

        public static string Name(Job job)
        {
            switch (job)
            {
                case Job.Wood: return "Wood";
                case Job.Food: return "Food";
                case Job.Heat: return "Heat";
                case Job.Scout: return "Scout";
                case Job.Rest: return "Rest";
                default: return "Unassigned";
            }
        }

        public static bool Enabled(Survivor s, Job job)
        {
            if (!s.Alive) return false;
            if (s.ForcedRestToday && job != Job.Rest) return false;
            if (s.IsChild && job == Job.Scout) return false;
            return true;
        }

        public static JobButtonState State(Survivor s, Job job, bool hovered)
        {
            if (!Enabled(s, job)) return JobButtonState.Disabled;
            if (s.Job == job) return JobButtonState.Selected;
            return hovered ? JobButtonState.Hover : JobButtonState.Normal;
        }

        public static string Tooltip(Survivor s, Job job)
        {
            string tip = Name(job);
            string hint = null;
            if (s.Trait == Trait.Woodwise && job == Job.Wood) hint = "Woodwise: +1 wood when gathering wood";
            else if (s.Trait == Trait.Forager && job == Job.Food) hint = "Forager: +1 food when gathering food";
            else if (s.Trait == Trait.Pathfinder && job == Job.Scout) hint = "Pathfinder: scout finds supplies 55%, others 35%";
            else if (s.Trait == Trait.Hearthwise && job == Job.Heat) hint = "Hearthwise: +4 warmth tending fire, helps sick recover";
            if (hint != null) tip += " - " + hint;
            if (s.IsChild && job == Job.Scout) tip += "\nToo dangerous for a child alone";
            else if (s.ForcedRestToday && job != Job.Rest) tip += "\n" + s.Name + " must rest today";
            else if (s.IsChild && job == Job.Wood) tip += "\nHeavy labor tires " + s.Name + " (-5 health)";
            else if (s.IsChild && s.ConsecutiveWorkDays >= 2 && job != Job.Rest) tip += "\n" + s.Name + " is tired and needs rest soon";
            else if (s.Sick && job == Job.Rest) tip += "\n" + s.Name + " is sick";
            return tip;
        }

        public static bool Contains(UiRect r, float x, float y)
        {
            return x >= r.X && x < r.Right && y >= r.Y && y < r.Bottom;
        }

        public static Job Hit(AssignmentRow row, float x, float y)
        {
            for (int i = 0; i < Jobs.Length; i++)
            {
                if (Contains(row.Jobs[i], x, y)) return Jobs[i];
            }
            return Job.Unassigned;
        }

        /// <summary>Centers the icon in the button at a whole-number pixel scale.</summary>
        public static UiRect IconRect(UiRect button)
        {
            int scale = (int)Math.Floor(Math.Min(button.W - 8f, button.H - 6f) / Size);
            if (scale < 1) scale = 1;
            float size = Size * scale;
            float x = (float)Math.Floor(button.X + (button.W - size) * 0.5f + 0.5f);
            float y = (float)Math.Floor(button.Y + (button.H - size) * 0.5f + 0.5f);
            return new UiRect(x, y, size, size);
        }

        public static UiColor Background(JobButtonState state)
        {
            switch (state)
            {
                case JobButtonState.Selected: return new UiColor(245, 173, 46);
                case JobButtonState.Hover: return new UiColor(66, 77, 94);
                case JobButtonState.Disabled: return new UiColor(28, 34, 44);
                default: return new UiColor(48, 56, 68);
            }
        }

        public static UiColor Foreground(JobButtonState state)
        {
            switch (state)
            {
                case JobButtonState.Selected: return new UiColor(26, 18, 5);
                case JobButtonState.Disabled: return new UiColor(132, 139, 150);
                default: return new UiColor(247, 239, 220);
            }
        }

        /// <summary>WCAG contrast ratio between two opaque colors.</summary>
        public static double Contrast(UiColor a, UiColor b)
        {
            double la = Luminance(a);
            double lb = Luminance(b);
            double hi = Math.Max(la, lb);
            double lo = Math.Min(la, lb);
            return (hi + 0.05) / (lo + 0.05);
        }

        static double Luminance(UiColor c)
        {
            return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
        }

        static double Channel(int v)
        {
            double s = v / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        /// <summary>Tooltip box kept inside the screen, sized to the tooltip's lines.</summary>
        public static UiRect TooltipRect(string tip, float mouseX, float mouseY, float screenW, float screenH)
        {
            string[] lines = tip.Split('\n');
            int longest = 0;
            for (int i = 0; i < lines.Length; i++) longest = Math.Max(longest, lines[i].Length);
            float w = Math.Min(screenW - 16f, longest * 8.2f + 28f);
            float h = lines.Length * 22f + 8f;
            float x = Math.Max(8f, Math.Min(mouseX + 14f, screenW - w - 8f));
            float y = mouseY + 18f;
            if (y + h > screenH - 8f) y = mouseY - h - 8f;
            y = Math.Max(8f, y);
            return new UiRect(x, y, w, h);
        }
    }
}
