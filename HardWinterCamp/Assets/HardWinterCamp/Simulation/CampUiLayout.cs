using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    /// <summary>Screen rectangles and scale choices for the decluttered play screen. Pure math, no Unity.</summary>
    public enum TextSizeMode
    {
        Normal = 0,
        Large = 1
    }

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
        public float SceneScale;
        public float UiScale;
        public float VirtualW;
        public float VirtualH;
        public float RowTop;
        public float RowHeight;
        public float ContentTop;
        public float ContentBottom;
        public float AvailW;
        public float AvailH;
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
        public UiRect NeedsStrip;
        public UiRect[] NeedBars = new UiRect[3];
    }

    public static class CampUiLayout
    {
        public const float Margin = 16f;
        public const float TopBarBottom = 58f;
        public const float BottomBarHeight = 52f;
        public const float LogStripHeight = 34f;
        public const float RowHeight = 60f;
        public const float NeedsStripHeight = 20f;
        public const float NeedBarGap = 8f;
        public const float StatusWidth = 70f;
        public const float NameColumnMin = 118f;
        public const float MaxButtonsWidth = 290f;
        public const float JobButtonWidth = 40f;
        public const float JobButtonHeight = 32f;
        public const float JobButtonGap = 4f;

        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;

        public static float TextScaleFor(TextSizeMode mode)
        {
            return mode == TextSizeMode.Large ? 1.16f : 1.0f;
        }

        public static int ScaleFont(int baseSize, TextSizeMode mode)
        {
            int scaled = (int)Math.Round(baseSize * TextScaleFor(mode));
            return scaled < 10 ? 10 : scaled;
        }

        /// <summary>Scale that keeps the UI the same relative size as the 1280x720 layout.</summary>
        public static float UiScale(float screenW, float screenH)
        {
            float scale = Math.Min(screenW / ReferenceWidth, screenH / ReferenceHeight);
            if (scale < 0.5f) scale = 0.5f;
            if (scale <= 0f) scale = 1f;
            return scale;
        }

        public static PlayLayout Compute(float screenW, float screenH)
        {
            var l = new PlayLayout();
            l.UiScale = UiScale(screenW, screenH);
            l.VirtualW = screenW / l.UiScale;
            l.VirtualH = screenH / l.UiScale;
            l.PanelW = Clamp(l.VirtualW * 0.34f, 420f, 480f);
            l.PanelX = l.VirtualW - Margin - l.PanelW;
            l.BottomBarY = l.VirtualH - 46f;
            l.LogStripY = l.BottomBarY - 8f;
            l.ContentTop = TopBarBottom;
            l.ContentBottom = l.BottomBarY - LogStripHeight;
            l.AvailW = l.PanelX - Margin - Margin;
            l.AvailH = l.ContentBottom - l.ContentTop;

            // Fill the available area. Whole-number scales are preferred only when
            // they stay within a few percent of the fitted size; otherwise use the
            // fitted scale so the camp does not sit in large empty margins.
            float fit = Math.Min(l.AvailW / CampSceneLayout.SceneWidth, l.AvailH / CampSceneLayout.SceneHeight);
            if (fit < 0.5f) fit = 0.5f;
            float chosen = fit;
            int whole = (int)Math.Floor(fit + 0.001f);
            if (whole >= 1 && whole / fit >= 0.94f)
            {
                chosen = whole;
            }
            l.SceneScale = chosen;
            l.SceneW = CampSceneLayout.SceneWidth * l.SceneScale;
            l.SceneH = CampSceneLayout.SceneHeight * l.SceneScale;
            l.SceneX = Margin + Math.Max(0f, (l.AvailW - l.SceneW) * 0.5f);
            l.SceneY = l.ContentTop + Math.Max(0f, (l.AvailH - l.SceneH) * 0.5f);

            l.RowHeight = RowHeight;
            l.RowTop = l.ContentTop + 34f;
            float rowsBottom = l.RowTop + 6f * l.RowHeight;
            if (rowsBottom > l.ContentBottom)
            {
                l.RowHeight = Math.Max(46f, (l.ContentBottom - l.RowTop) / 6f);
            }
            return l;
        }

        public const float ScoutSubRowHeight = 30f;
        public const float RationsRowHeight = 28f;

        /// <summary>One row per survivor: swatch, name, five job buttons, status text.</summary>
        public static AssignmentRow Row(PlayLayout l, int index)
        {
            return Row(l, index, -1);
        }

        /// <summary>One row per survivor, shifting rows below an inline scout picker down by one compact sub-row.</summary>
        public static AssignmentRow Row(PlayLayout l, int index, int scoutSubRowAfterIndex)
        {
            float x = l.PanelX;
            float rowH = l.RowHeight > 0f ? l.RowHeight : RowHeight;
            float extraY = (scoutSubRowAfterIndex >= 0 && index > scoutSubRowAfterIndex) ? ScoutSubRowHeight : 0f;
            float top = (l.RowTop > 0f ? l.RowTop : l.ContentTop + 34f) + index * rowH + extraY;
            var r = new AssignmentRow();
            r.Row = new UiRect(x - 4f, top - 4f, l.PanelW + 4f, rowH - 3f);
            r.Swatch = new UiRect(x, top + 6f, 10f, 16f);
            r.Status = new UiRect(x + l.PanelW - StatusWidth, top + 4f, StatusWidth, 22f);
            // Squarer buttons for the job icons; the space saved goes to the name.
            float available = Math.Min(MaxButtonsWidth, l.PanelW - NameColumnMin - StatusWidth);
            float buttonW = Math.Min(JobButtonWidth, (float)Math.Floor((available - 4f * JobButtonGap) / 5f));
            float buttonsW = buttonW * 5f + 4f * JobButtonGap;
            float buttonsX = (float)Math.Floor(x + l.PanelW - StatusWidth - JobButtonGap - buttonsW);
            r.Name = new UiRect(x + 16f, top, buttonsX - x - 20f, 28f);
            float buttonH = Math.Min(JobButtonHeight, Math.Max(30f, rowH - NeedsStripHeight - 8f));
            for (int j = 0; j < 5; j++)
            {
                r.Jobs[j] = new UiRect(buttonsX + (buttonW + JobButtonGap) * j, top - 2f, buttonW, buttonH);
            }
            float stripY = top - 2f + buttonH + 2f;
            float stripX = x + 16f;
            float stripW = Math.Max(300f, l.PanelW - 18f);
            float stripH = Math.Min(NeedsStripHeight, Math.Max(14f, r.Row.Bottom - stripY - 2f));
            r.NeedsStrip = new UiRect(stripX, stripY, stripW, stripH);
            float slotW = (float)Math.Floor((stripW - 2f * NeedBarGap) / 3f);
            for (int k = 0; k < 3; k++)
            {
                r.NeedBars[k] = new UiRect(stripX + k * (slotW + NeedBarGap), stripY, slotW, stripH);
            }
            return r;
        }

        /// <summary>Compact indented sub-row under the scouting survivor for picking an expedition site.</summary>
        public static UiRect ScoutSubRow(PlayLayout l, int scoutIndex)
        {
            AssignmentRow parent = Row(l, scoutIndex, -1);
            return new UiRect(l.PanelX + 16f, parent.Row.Bottom + 2f, l.PanelW - 16f, 24f);
        }

        /// <summary>Label and evenly spaced compact destination buttons inside the inline scout sub-row.</summary>
        public static UiRect[] ScoutSiteButtons(PlayLayout l, int scoutIndex, int siteCount, out UiRect labelRect)
        {
            UiRect sub = ScoutSubRow(l, scoutIndex);
            float labelW = 46f;
            float gap = 4f;
            labelRect = new UiRect(sub.X + 6f, sub.Y, labelW, sub.H);
            float btnsX = labelRect.Right + 4f;
            float availW = sub.Right - btnsX;
            float btnW = siteCount > 0 ? (float)Math.Floor((availW - gap * (siteCount - 1)) / siteCount) : 0f;
            var rects = new UiRect[siteCount];
            for (int i = 0; i < siteCount; i++)
            {
                rects[i] = new UiRect(btnsX + i * (btnW + gap), sub.Y, btnW, sub.H);
            }
            return rects;
        }

        /// <summary>Bottom Y of the decluttered right-hand panel (assignments + optional inline scout bar + rations row).</summary>
        public static float RightPanelBottom(PlayLayout l, int survivorCount, bool hasScout)
        {
            int lastIdx = survivorCount > 0 ? survivorCount - 1 : 0;
            int scoutAfter = hasScout ? 0 : -1;
            AssignmentRow last = Row(l, lastIdx, scoutAfter);
            float belowRows = last.Row.Bottom + (hasScout && lastIdx == 0 ? ScoutSubRowHeight + 8f : 10f);
            return belowRows + RationsRowHeight + 10f;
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
            if (r.NeedsStrip.H < 14f) return false;
            if (r.NeedBars[0].W < 100f) return false;
            if (r.NeedBars[2].Right > l.PanelX + l.PanelW + 0.01f) return false;
            if (r.NeedsStrip.Bottom > r.Row.Bottom + 0.5f) return false;
            if (r.Jobs[0].Overlaps(r.NeedsStrip)) return false;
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

        /// <summary>Fraction of the limiting available dimension covered by the scene.</summary>
        public static float SceneLimitingFill(PlayLayout l)
        {
            if (l.AvailW <= 0f || l.AvailH <= 0f) return 0f;
            float fillW = l.SceneW / l.AvailW;
            float fillH = l.SceneH / l.AvailH;
            return Math.Max(fillW, fillH);
        }

        /// <summary>Scene area divided by the area available beside the assignments.</summary>
        public static float SceneAreaUse(PlayLayout l)
        {
            float avail = l.AvailW * l.AvailH;
            if (avail <= 0f) return 0f;
            return (l.SceneW * l.SceneH) / avail;
        }


        /// <summary>
        /// Converts raw client-window pixels (e.g. OS cursor or Input.mousePosition in top-down Y)
        /// into virtual GUI coordinates under GUI.matrix = Scale(uiScale).
        /// </summary>
        public static void ScreenToVirtual(float screenX, float screenY, float uiScale, out float virtualX, out float virtualY)
        {
            float s = uiScale <= 0f ? 1f : uiScale;
            virtualX = screenX / s;
            virtualY = screenY / s;
        }

        /// <summary>Converts virtual GUI coordinates back to raw client-window pixels.</summary>
        public static void VirtualToScreen(float virtualX, float virtualY, float uiScale, out float screenX, out float screenY)
        {
            float s = uiScale <= 0f ? 1f : uiScale;
            screenX = virtualX * s;
            screenY = virtualY * s;
        }

        /// <summary>
        /// Inside OnGUI when GUI.matrix is already scaled by uiScale, Unity's Event.current.mousePosition
        /// is already transformed into virtual GUI coordinates. Do NOT divide by uiScale a second time.
        /// </summary>
        public static void GuiEventToVirtual(float eventMouseX, float eventMouseY, out float virtualX, out float virtualY)
        {
            virtualX = eventMouseX;
            virtualY = eventMouseY;
        }

        /// <summary>Converts virtual GUI coordinates to camp scene pixels.</summary>
        public static void VirtualToScene(float virtualX, float virtualY, PlayLayout l, out float sceneX, out float sceneY)
        {
            float s = l.SceneScale <= 0f ? 1f : l.SceneScale;
            sceneX = (virtualX - l.SceneX) / s;
            sceneY = (virtualY - l.SceneY) / s;
        }

        /// <summary>
        /// Grounded bottom-bar summary label. Shows today's active story/event when a modal is open,
        /// avoids stale journal entries from skipped/earlier days, and respects transient status text.
        /// </summary>
        public static string FooterLabel(GameState state, string status, bool modal)
        {
            if (state == null) return status ?? "";
            if (state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost)
            {
                return !string.IsNullOrEmpty(state.OutcomeReason)
                    ? state.OutcomeReason
                    : "Day " + state.Day + " — " + SeasonCalendar.Get(state.Season).Name;
            }
            if (state.Phase == DayPhase.AwaitingEvent)
            {
                if (state.PendingEvent == EventKind.Story && !string.IsNullOrEmpty(state.PendingStoryId))
                {
                    StoryBeatDef beat = StoryCatalog.FindBeat(state.PendingStoryId);
                    if (beat != null) return "Day " + state.Day + " — " + beat.Title;
                }
                RandomEventNarrative nar = StoryCatalog.DescribeRandomEvent(state, state.PendingEvent);
                if (nar != null && !string.IsNullOrEmpty(nar.Title))
                    return "Day " + state.Day + " — " + nar.Title;
                return "Day " + state.Day + " — Camp Event";
            }
            if (state.PendingChapter > 0)
            {
                ChapterDef ch = StoryCatalog.ChapterForAct(state.PendingChapter);
                string chTitle = ch != null ? ch.Title : ("Act " + state.PendingChapter);
                return "Day " + state.Day + " — " + chTitle;
            }
            if (!modal && !string.IsNullOrEmpty(status))
            {
                return status;
            }
            if (state.Journal != null && state.Journal.Count > 0)
            {
                JournalEntry last = state.Journal[state.Journal.Count - 1];
                if (last.Day >= state.Day - 1)
                {
                    return last.Title + " (" + last.Author + ")";
                }
            }
            if (state.Log != null && state.Log.Count > 0)
            {
                string latestLog = state.Log[state.Log.Count - 1];
                if (!IsStaleLogLine(latestLog, state.Day))
                {
                    return latestLog;
                }
            }
            return "Day " + state.Day + " — " + SeasonCalendar.Get(state.Season).Name + " Day " + SeasonCalendar.DayOfSeason(state.Day);
        }

        /// <summary>Right-panel rectangle for the Camp Build/Craft drawer, aligned to the assignment column.</summary>
        public static UiRect BuildDrawerRect(PlayLayout l)
        {
            float dy = l.ContentTop;
            float dh = Math.Max(340f, l.BottomBarY - dy - 10f);
            return new UiRect(l.PanelX, dy, l.PanelW, dh);
        }

        /// <summary>Assignments sit behind the Camp drawer and must not render or capture input while it is open.</summary>
        public static bool ShouldRenderAssignments(bool buildDrawerOpen)
        {
            return !buildDrawerOpen;
        }

        /// <summary>Bottom-bar controls must be non-interactive whenever a modal overlay is open.</summary>
        public static bool BottomBarInteractive(bool modal)
        {
            return !modal;
        }

        /// <summary>Joins every non-empty epilogue paragraph without truncating later recap lines.</summary>
        public static string JoinEpilogueParagraphs(IReadOnlyList<string> paragraphs)
        {
            if (paragraphs == null || paragraphs.Count == 0) return "";
            var parts = new List<string>(paragraphs.Count);
            for (int i = 0; i < paragraphs.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(paragraphs[i]))
                {
                    parts.Add(paragraphs[i].Trim());
                }
            }
            return string.Join("\n\n", parts.ToArray());
        }

        public static bool IsStaleLogLine(string line, int currentDay)
        {
            if (string.IsNullOrWhiteSpace(line) || currentDay <= 1) return false;
            string trimmed = line.TrimStart();
            if (currentDay > 2 && trimmed.IndexOf("Ironwood Pass is closed", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            int prefixLen = 0;
            if (trimmed.StartsWith("Day ", StringComparison.OrdinalIgnoreCase)) prefixLen = 4;
            else if (trimmed.StartsWith("Night ", StringComparison.OrdinalIgnoreCase)) prefixLen = 6;
            if (prefixLen > 0)
            {
                int idx = prefixLen;
                int num = 0;
                bool hasDigit = false;
                while (idx < trimmed.Length && trimmed[idx] >= '0' && trimmed[idx] <= '9')
                {
                    num = num * 10 + (trimmed[idx] - '0');
                    hasDigit = true;
                    idx++;
                }
                if (hasDigit && num < currentDay - 1)
                {
                    return true;
                }
            }
            return false;
        }

        static float Clamp(float v, float min, float max)
        {
            return v < min ? min : v > max ? max : v;
        }
    }
}
