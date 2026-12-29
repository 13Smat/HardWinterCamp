using System;

namespace HardWinterCamp.Simulation
{
    /// <summary>Screen rectangles and scale choices for the decluttered play screen. Pure math, no Unity.</summary>
    public struct UiRect
    {
        public float X;
        public float Y;
        public float W;
        public float H;

        public UiRect(float x, float y, float w, float h)
        {
            X = x;
            Y = y;
            W = w;
            H = h;
        }

        public float Right { get { return X + W; } }
        public float Bottom { get { return Y + H; } }

        public bool Overlaps(UiRect o)
        {
            return X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;
        }

        public bool Contains(float px, float py)
        {
            return px >= X && px <= Right && py >= Y && py <= Bottom;
        }
    }

    public sealed class PlayLayout
    {
        public float PanelX;
        public float PanelW;
        public int SceneScale;
        public float SceneX;
        public float SceneY;
        public float SceneW;
        public float SceneH;
        public float BottomBarY;
        public float LogStripY;
    }

    public sealed class AssignmentRow
    {
        public UiRect Row;
        public UiRect Swatch;
        public UiRect Name;
        public UiRect[] Jobs = new UiRect[5];
        public UiRect Status;
    }

    public static class CampUiLayout
    {
        public const float Margin = 16f;
        public const float TopBarBottom = 58f;
        public const float BottomBarHeight = 52f;
        public const float LogStripHeight = 34f;
        public const float RowHeight = 40f;
        public const float StatusWidth = 70f;
        public const float NameColumnMin = 118f;
        public const float MaxButtonsWidth = 290f;
        public const float JobButtonWidth = 40f;
        public const float JobButtonHeight = 32f;
        public const float JobButtonGap = 4f;

        public static PlayLayout Compute(float screenW, float screenH)
        {
            var l = new PlayLayout();
            l.PanelW = Clamp(screenW * 0.34f, 420f, 480f);
            l.PanelX = screenW - Margin - l.PanelW;
            l.BottomBarY = screenH - 46f;
            l.LogStripY = l.BottomBarY - 8f;
            float contentTop = TopBarBottom;
            float contentBottom = l.BottomBarY - LogStripHeight;
            float availW = l.PanelX - Margin - Margin;
            float availH = contentBottom - contentTop;
            int scale = (int)Math.Floor(Math.Min(availW / CampSceneLayout.SceneWidth, availH / CampSceneLayout.SceneHeight));
            if (scale < 1) scale = 1;
            if (scale > 4) scale = 4;
            l.SceneScale = scale;
            l.SceneW = CampSceneLayout.SceneWidth * scale;
            l.SceneH = CampSceneLayout.SceneHeight * scale;
            l.SceneX = Margin + Math.Max(0f, (availW - l.SceneW) * 0.5f);
            l.SceneY = contentTop + Math.Max(0f, (availH - l.SceneH) * 0.5f);
            return l;
        }

        /// <summary>One row per survivor: swatch, name, five job buttons, status text.</summary>
        public static AssignmentRow Row(PlayLayout l, int index)
        {
            float x = l.PanelX;
            float top = Math.Max(64f, l.SceneY) + 34f + index * RowHeight;
            var r = new AssignmentRow();
            r.Row = new UiRect(x - 4f, top - 5f, l.PanelW + 4f, RowHeight - 2f);
            r.Swatch = new UiRect(x, top + 6f, 10f, 16f);
            r.Status = new UiRect(x + l.PanelW - StatusWidth, top + 3f, StatusWidth, 22f);
            // Squarer buttons for the job icons; the space saved goes to the name.
            float available = Math.Min(MaxButtonsWidth, l.PanelW - NameColumnMin - StatusWidth);
            float buttonW = Math.Min(JobButtonWidth, (float)Math.Floor((available - 4f * JobButtonGap) / 5f));
            float buttonsW = buttonW * 5f + 4f * JobButtonGap;
            float buttonsX = (float)Math.Floor(x + l.PanelW - StatusWidth - JobButtonGap - buttonsW);
            r.Name = new UiRect(x + 16f, top, buttonsX - x - 20f, 28f);
            for (int j = 0; j < 5; j++)
            {
                r.Jobs[j] = new UiRect(buttonsX + (buttonW + JobButtonGap) * j, top - 2f, buttonW, JobButtonHeight);
            }
            return r;
        }

        /// <summary>True when every piece of the row fits inside the panel without overlapping its neighbour.</summary>
        public static bool RowFits(PlayLayout l, AssignmentRow r)
        {
            if (r.Name.W < 96f) return false;          // "Traveler" / "Mara Venn" at 15 px
            if (r.Jobs[0].W < 40f) return false;       // job icon and click target
            if (r.Status.W < 66f) return false;        // "must rest" at 13 px
            if (r.Name.Right > r.Jobs[0].X) return false;
            if (r.Jobs[4].Right > r.Status.X) return false;
            if (r.Status.Right > l.PanelX + l.PanelW + 0.01f) return false;
            return true;
        }

        /// <summary>Dusk tint strength 0..1 over the transition: fades in, then back out to morning.</summary>
        public static float DuskAmount(float elapsed, float duration)
        {
            if (duration <= 0f) return 0f;
            float t = elapsed / duration;
            if (t <= 0f || t >= 1f) return 0f;
            return (float)Math.Sin(t * Math.PI);
        }

        /// <summary>Eased walk progress 0..1.</summary>
        public static float WalkProgress(float elapsed, float duration)
        {
            if (duration <= 0f) return 1f;
            float t = elapsed / duration;
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            return t * t * (3f - 2f * t);
        }

        /// <summary>Hover hit box around a person, in scene pixels. Matches the drawn figure size.</summary>
        public static bool HitsPerson(float sceneX, float sceneY, float feetX, float feetY, MapPose pose, float personScale)
        {
            float halfW = (pose == MapPose.Sleep ? 13f : 8f) * personScale;
            float top = feetY - (pose == MapPose.Sleep ? 8f : 17f) * personScale;
            return sceneX >= feetX - halfW && sceneX <= feetX + halfW && sceneY >= top && sceneY <= feetY + 2f;
        }

        static float Clamp(float v, float min, float max)
        {
            return v < min ? min : v > max ? max : v;
        }
    }
}
