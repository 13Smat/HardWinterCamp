using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class CampUiLayoutTests
    {
        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        [InlineData(1600, 900)]
        public void Scene_uses_whole_scale_and_stays_left_of_the_assignments(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            Assert.InRange(l.SceneScale, 0.5f, 12f);
            Assert.True(l.SceneX >= CampUiLayout.Margin - 0.01f);
            Assert.True(l.SceneX + l.SceneW <= l.PanelX - CampUiLayout.Margin + 0.01f, "scene runs into the assignments");
            Assert.True(l.SceneY >= CampUiLayout.TopBarBottom - 0.01f);
            Assert.True(l.SceneY + l.SceneH <= l.BottomBarY - CampUiLayout.LogStripHeight + 0.01f, "scene runs into the log strip");
            Assert.True(l.PanelX + l.PanelW <= w - CampUiLayout.Margin + 0.01f);
        }

        [Fact]
        public void Scene_fills_the_limiting_side_at_720p_and_1080p()
        {
            PlayLayout small = CampUiLayout.Compute(1280, 720);
            PlayLayout large = CampUiLayout.Compute(1920, 1080);
            Assert.True(CampUiLayout.SceneLimitingFill(small) >= 0.94f);
            Assert.True(CampUiLayout.SceneLimitingFill(large) >= 0.94f);
            Assert.Equal(1f, small.UiScale, 3);
            Assert.Equal(1.5f, large.UiScale, 3);
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        public void Assignment_rows_fit_name_jobs_and_status(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            for (int i = 0; i < 6; i++)
            {
                AssignmentRow r = CampUiLayout.Row(l, i);
                Assert.True(CampUiLayout.RowFits(l, r), "row " + i + " does not fit at " + w + "x" + h);
                for (int j = 1; j < 5; j++)
                {
                    Assert.False(r.Jobs[j - 1].Overlaps(r.Jobs[j]));
                }
            }
            AssignmentRow last = CampUiLayout.Row(l, 5);
            Assert.True(last.Row.Bottom < l.BottomBarY - CampUiLayout.LogStripHeight, "sixth row reaches the log strip");
        }

        [Fact]
        public void Dusk_starts_and_ends_clear_and_peaks_in_the_middle()
        {
            Assert.Equal(0f, CampUiLayout.DuskAmount(0f, 1.4f));
            Assert.Equal(0f, CampUiLayout.DuskAmount(1.4f, 1.4f));
            Assert.Equal(0f, CampUiLayout.DuskAmount(-1f, 1.4f));
            Assert.Equal(0f, CampUiLayout.DuskAmount(5f, 1.4f));
            Assert.InRange(CampUiLayout.DuskAmount(0.7f, 1.4f), 0.99f, 1f);
        }

        [Fact]
        public void Walk_progress_is_eased_and_clamped()
        {
            Assert.Equal(0f, CampUiLayout.WalkProgress(-1f, 0.9f));
            Assert.Equal(0f, CampUiLayout.WalkProgress(0f, 0.9f));
            Assert.Equal(1f, CampUiLayout.WalkProgress(0.9f, 0.9f));
            Assert.Equal(1f, CampUiLayout.WalkProgress(3f, 0.9f));
            Assert.InRange(CampUiLayout.WalkProgress(0.45f, 0.9f), 0.49f, 0.51f);
            Assert.True(CampUiLayout.WalkProgress(0.2f, 0.9f) < 0.2f / 0.9f);
        }

        [Fact]
        public void Hover_hits_the_bigger_figure_above_its_feet_but_not_far_beside_it()
        {
            Assert.True(CampUiLayout.HitsPerson(100f, 90f, 100f, 110f, MapPose.Idle, CampSceneLayout.PersonScale));
            Assert.False(CampUiLayout.HitsPerson(120f, 100f, 100f, 110f, MapPose.Idle, CampSceneLayout.PersonScale));
            Assert.False(CampUiLayout.HitsPerson(100f, 80f, 100f, 110f, MapPose.Idle, CampSceneLayout.PersonScale));
            Assert.True(CampUiLayout.HitsPerson(86f, 104f, 100f, 110f, MapPose.Sleep, CampSceneLayout.PersonScale));
        }

        static void AssertBodiesApart(MapPlacement p)
        {
            for (int i = 0; i < p.People.Count; i++)
            {
                float ax0, ay0, ax1, ay1;
                CampSceneLayout.BodyBox(p.People[i], out ax0, out ay0, out ax1, out ay1);
                for (int j = i + 1; j < p.People.Count; j++)
                {
                    float bx0, by0, bx1, by1;
                    CampSceneLayout.BodyBox(p.People[j], out bx0, out by0, out bx1, out by1);
                    bool overlap = ax0 < bx1 && bx0 < ax1 && ay0 < by1 && by0 < ay1;
                    Assert.False(overlap, p.People[i].Name + " overlaps " + p.People[j].Name);
                }
            }
        }

        static void AssertLabelsClear(MapPlacement p)
        {
            foreach (MapPerson a in p.People)
            {
                foreach (MapPerson b in p.People)
                {
                    float bx0, by0, bx1, by1;
                    CampSceneLayout.BodyBox(b, out bx0, out by0, out bx1, out by1);
                    bool hit = a.LabelX < bx1 && bx0 < a.LabelX + a.LabelW && a.LabelY < by1 && by0 < a.LabelY + CampSceneLayout.LabelHeight;
                    Assert.False(hit, a.Name + "'s name covers " + b.Name);
                }
            }
        }

        static GameSim Six()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            for (int id = sim.State.Survivors.Count + 1; id <= 6; id++) sim.State.Survivors.Add(new Survivor { Id = id, Name = "Traveler" + id, Trait = Trait.Newcomer, Health = 100, Alive = true, Job = Job.Unassigned });
            return sim;
        }

        [Fact]
        public void Bigger_idle_people_and_their_names_stay_apart_even_with_six()
        {
            MapPlacement p = CampSceneLayout.Place(Six().State);
            AssertBodiesApart(p);
            AssertLabelsClear(p);
        }

        [Fact]
        public void Bigger_people_crowded_at_the_fire_stay_apart()
        {
            GameSim sim = Six();
            for (int i = 1; i <= 6; i++) sim.Assign(i, Job.Heat);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            AssertBodiesApart(p);
            AssertLabelsClear(p);
        }

        [Fact]
        public void Day_one_names_sit_above_people_not_on_the_cabin_roof()
        {
            MapPlacement p = CampSceneLayout.Place(GameSim.NewRun(7, 1).State);
            foreach (MapPerson person in p.People)
            {
                Assert.True(person.LabelY + CampSceneLayout.LabelHeight <= person.Y - 15f * CampSceneLayout.ScaleFor(person) + 0.01f || person.LabelY >= person.Y + 1f,
                    person.Name + " label is not clear of the body");
            }
            AssertLabelsClear(p);
        }
        [Fact]
        public void Six_foragers_keep_names_off_people_and_the_smokehouse()
        {
            GameSim sim = Six();
            for (int i = 1; i <= 6; i++) sim.Assign(i, Job.Food);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            AssertLabelsClear(p);
            foreach (MapPerson person in p.People)
            {
                bool hitsSmokehouse = person.LabelX < 260f && 234f < person.LabelX + person.LabelW
                    && person.LabelY < 142f && 111f < person.LabelY + CampSceneLayout.LabelHeight;
                Assert.False(hitsSmokehouse, person.Name + "'s name covers the smokehouse");
            }
        }

        [Fact]
        public void Sleeping_Nell_keeps_her_name_below_her_toward_the_fence()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Rest);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            MapPerson nell = p.People.Find(person => person.Name == "Milo");
            Assert.Equal(MapPose.Sleep, nell.Pose);
            Assert.True(nell.LabelY >= nell.Y + 1f, "sleeping Nell's name is not below her");
        }
        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1366, 768)]
        [InlineData(1600, 900)]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        [InlineData(3840, 2160)]
        [InlineData(3440, 1440)]
        [InlineData(1920, 1200)]
        [InlineData(1024, 640)]
        public void Responsive_layout_stays_on_screen_and_fills_the_camp(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            Assert.True(l.UiScale > 0f);
            Assert.InRange(l.VirtualW, 1200f, 4000f);
            Assert.True(l.SceneX >= CampUiLayout.Margin - 0.5f);
            Assert.True(l.SceneY >= l.ContentTop - 0.5f);
            Assert.True(l.SceneX + l.SceneW <= l.PanelX - CampUiLayout.Margin + 0.5f, "scene overlaps assignments");
            Assert.True(l.SceneY + l.SceneH <= l.ContentBottom + 0.5f, "scene overlaps the bottom bar");
            Assert.True(l.PanelX + l.PanelW <= l.VirtualW - CampUiLayout.Margin + 0.5f);
            Assert.True(l.PanelW >= 400f && l.PanelW <= 480f);
            Assert.True(CampUiLayout.SceneLimitingFill(l) >= 0.94f, "scene leaves a large margin on its limiting side");
            Assert.True(CampUiLayout.SceneAreaUse(l) >= 0.55f, "scene uses too little of the available area");

            AssignmentRow previous = null;
            for (int i = 0; i < 6; i++)
            {
                AssignmentRow r = CampUiLayout.Row(l, i);
                Assert.True(CampUiLayout.RowFits(l, r), "row " + i + " does not fit at " + w + "x" + h);
                Assert.True(r.Row.Y >= l.ContentTop - 8f);
                Assert.True(r.Row.Bottom <= l.ContentBottom + 0.5f, "row " + i + " reaches the bottom bar");
                Assert.True(r.Jobs[0].H >= 24f);
                if (previous != null) Assert.False(previous.Row.Overlaps(r.Row));
                previous = r;
            }
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        public void Survivor_need_gauges_are_legible_and_non_overlapping(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            for (int i = 0; i < 6; i++)
            {
                AssignmentRow r = CampUiLayout.Row(l, i, i == 0 ? 0 : -1);
                Assert.True(r.NeedsStrip.H >= 14f, "needs strip too short");
                Assert.False(r.Name.Overlaps(r.NeedsStrip));
                Assert.False(r.Jobs[0].Overlaps(r.NeedsStrip));
                for (int k = 0; k < 3; k++)
                {
                    Assert.True(r.NeedBars[k].W >= 100f, "need gauge slot too narrow for label + bar + value");
                    Assert.True(r.NeedBars[k].Right <= l.PanelX + l.PanelW + 0.01f);
                    if (k > 0) Assert.False(r.NeedBars[k - 1].Overlaps(r.NeedBars[k]));
                }
            }
        }

        [Fact]
        public void Ui_scale_grows_with_resolution_and_stays_near_one_at_720p()
        {
            Assert.Equal(1f, CampUiLayout.UiScale(1280, 720), 3);
            Assert.Equal(2f, CampUiLayout.UiScale(2560, 1440), 3);
            Assert.Equal(3f, CampUiLayout.UiScale(3840, 2160), 3);
            Assert.Equal(2f, CampUiLayout.UiScale(3440, 1440), 3);
            Assert.True(CampUiLayout.UiScale(1024, 640) < 1f);
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        public void Inline_scout_picker_and_rations_fit_cleanly_even_with_six_survivors(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            UiRect sub = CampUiLayout.ScoutSubRow(l, 0);
            UiRect label;
            UiRect[] btns = CampUiLayout.ScoutSiteButtons(l, 0, ExpeditionCatalog.SitesForSeason(Season.Winter).Length, out label);
            Assert.Equal(5, btns.Length);
            Assert.True(label.Right < btns[0].X);
            for (int i = 1; i < btns.Length; i++)
            {
                Assert.False(btns[i - 1].Overlaps(btns[i]));
            }
            Assert.True(btns[btns.Length - 1].Right <= l.PanelX + l.PanelW + 0.01f);

            AssignmentRow row0 = CampUiLayout.Row(l, 0, 0);
            AssignmentRow row1 = CampUiLayout.Row(l, 1, 0);
            Assert.True(sub.Y >= row0.Row.Bottom, "scout sub-row overlaps row 0");
            Assert.True(sub.Bottom <= row1.Row.Y + 0.01f, "scout sub-row overlaps row 1");

            float bottom = CampUiLayout.RightPanelBottom(l, 6, hasScout: true);
            Assert.True(bottom < l.ContentBottom - 40f, "right panel should leave calm breathing room above bottom bar");
        }

        [Fact]
        public void Scout_forecast_brief_names_selected_destination_and_risk()
        {
            var sim = GameSim.NewRun(42, 1);
            sim.State.Day = 5;
            sim.SetExpedition(ExpeditionSite.RangerStation);
            string brief = ExpeditionCatalog.ForecastBrief(sim.State);
            Assert.Contains("Ranger", brief);
            Assert.Contains("risk", brief.ToLowerInvariant());
            Assert.DoesNotContain("0-2", brief);
        }

        [Theory]
        [InlineData(1280, 720, 1f)]
        [InlineData(1920, 1080, 1.5f)]
        [InlineData(2560, 1440, 2f)]
        public void Mouse_coordinate_transforms_round_trip_across_resolutions(int w, int h, float expectedScale)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            Assert.Equal(expectedScale, l.UiScale, 3);

            // Virtual center of David's first job icon
            AssignmentRow row0 = CampUiLayout.Row(l, 0);
            float vx = row0.Jobs[0].X + row0.Jobs[0].W * 0.5f;
            float vy = row0.Jobs[0].Y + row0.Jobs[0].H * 0.5f;

            // Round-trip virtual -> screen pixels -> virtual
            float sx, sy, backX, backY;
            CampUiLayout.VirtualToScreen(vx, vy, l.UiScale, out sx, out sy);
            Assert.Equal(vx * expectedScale, sx, 3);
            Assert.Equal(vy * expectedScale, sy, 3);

            CampUiLayout.ScreenToVirtual(sx, sy, l.UiScale, out backX, out backY);
            Assert.Equal(vx, backX, 3);
            Assert.Equal(vy, backY, 3);
            Assert.True(row0.Jobs[0].Contains(backX, backY));

            // Inside OnGUI with GUI.matrix = Scale(uiScale), Event.current.mousePosition is already virtual;
            // GuiEventToVirtual must NOT double-divide by uiScale (regression for 2560x1440 tooltip/hover offset bug).
            float evX, evY;
            CampUiLayout.GuiEventToVirtual(vx, vy, out evX, out evY);
            Assert.Equal(vx, evX, 3);
            Assert.Equal(vy, evY, 3);
            Assert.True(row0.Jobs[0].Contains(evX, evY));
        }

        [Fact]
        public void Virtual_to_scene_maps_scene_origin_and_center()
        {
            PlayLayout l = CampUiLayout.Compute(2560, 1440);
            float scx, scy;
            CampUiLayout.VirtualToScene(l.SceneX, l.SceneY, l, out scx, out scy);
            Assert.Equal(0f, scx, 3);
            Assert.Equal(0f, scy, 3);

            CampUiLayout.VirtualToScene(l.SceneX + l.SceneW * 0.5f, l.SceneY + l.SceneH * 0.5f, l, out scx, out scy);
            Assert.Equal(CampSceneLayout.SceneWidth * 0.5f, scx, 2);
            Assert.Equal(CampSceneLayout.SceneHeight * 0.5f, scy, 2);
        }

        [Fact]
        public void Footer_label_shows_active_story_instead_of_stale_journal_on_day58()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Journal.Add(new JournalEntry { Day = 45, Act = 4, Author = "Milo", Title = "Night 45 — Word from the Valley", Body = "Spring ended." });
            sim.JumpToDayForPlaytest(58);
            sim.State.Phase = DayPhase.AwaitingEvent;
            sim.State.PendingEvent = EventKind.Story;
            sim.State.PendingStoryId = "summer_smoke_ridge";

            string label = CampUiLayout.FooterLabel(sim.State, "", true);
            Assert.Contains("Day 58", label);
            Assert.Contains("Smoke Over Pine Ridge", label);
            Assert.DoesNotContain("Night 45", label);
        }

        [Fact]
        public void Footer_label_hides_stale_journal_after_day_jump_in_planning()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Journal.Add(new JournalEntry { Day = 45, Act = 4, Author = "Milo", Title = "Night 45 — Word from the Valley", Body = "Spring ended." });
            sim.JumpToDayForPlaytest(58);

            string label = CampUiLayout.FooterLabel(sim.State, "", false);
            Assert.DoesNotContain("Night 45", label);
        }

        [Fact]
        public void Footer_label_never_shows_stale_day1_log_on_mid_summer_day55()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(55);

            string jumpedLabel = CampUiLayout.FooterLabel(sim.State, "", false);
            Assert.DoesNotContain("Day 1.", jumpedLabel);
            Assert.DoesNotContain("hold 20 days", jumpedLabel);
            Assert.Contains("Day 55", jumpedLabel);
            Assert.Contains("Summer", jumpedLabel);

            // Simulate loading a save whose Log only contains the stale Day 1 opening banner.
            sim.State.Journal.Clear();
            sim.State.Log.Clear();
            sim.State.Log.Add("Day 1. Ironwood Pass is closed—hold 20 days. Milo spots old timber.");

            string staleLogLabel = CampUiLayout.FooterLabel(sim.State, "", false);
            Assert.DoesNotContain("Day 1.", staleLogLabel);
            Assert.DoesNotContain("hold 20 days", staleLogLabel);
            Assert.Contains("Day 55", staleLogLabel);
            Assert.Contains("Summer", staleLogLabel);

            // A fresh Night 54 log line or Day 54 journal entry should still surface cleanly.
            sim.State.Log.Add("Night 54. Food 16, wood 14, warmth 74.");
            Assert.Equal("Night 54. Food 16, wood 14, warmth 74.", CampUiLayout.FooterLabel(sim.State, "", false));

            sim.State.Journal.Add(new JournalEntry { Day = 54, Act = 5, Author = "Clara", Title = "Night 54 — Pine Smoke", Body = "Haze along the ridge." });
            Assert.Equal("Night 54 — Pine Smoke (Clara)", CampUiLayout.FooterLabel(sim.State, "", false));
        }

        [Theory]
        [InlineData(1280, 720)]
        [InlineData(1920, 1080)]
        [InlineData(2560, 1440)]
        public void Build_drawer_fits_right_panel_without_overlapping_scene_or_bottom_bar(int w, int h)
        {
            PlayLayout l = CampUiLayout.Compute(w, h);
            UiRect drawer = CampUiLayout.BuildDrawerRect(l);
            UiRect scene = new UiRect(l.SceneX, l.SceneY, l.SceneW, l.SceneH);
            Assert.False(drawer.Overlaps(scene));
            Assert.True(drawer.X >= l.PanelX - 0.01f);
            Assert.True(drawer.Right <= l.VirtualW - CampUiLayout.Margin + 0.01f);
            Assert.True(drawer.Bottom <= l.BottomBarY - 8f);
        }

        [Fact]
        public void Camp_drawer_suppresses_underlying_assignments_and_modals_disable_bottom_bar()
        {
            Assert.False(CampUiLayout.ShouldRenderAssignments(true));
            Assert.True(CampUiLayout.ShouldRenderAssignments(false));
            Assert.False(CampUiLayout.BottomBarInteractive(true));
            Assert.True(CampUiLayout.BottomBarInteractive(false));
        }

        [Fact]
        public void Epilogue_paragraph_joiner_preserves_all_campaign_paragraphs_including_expedition_recap()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.JumpToDayForPlaytest(95);
            sim.State.StoryFlags.Add("autumn_stayed_ironwood");
            sim.State.StoryFlags.Add("exp_spring_orchard_cellar");
            sim.State.StoryFlags.Add("exp_summer_lookout_log");
            sim.State.StoryFlags.Add("exp_autumn_elk_cache");

            SpringEpilogueInfo ep = AutumnStoryCatalog.BuildCampaignEpilogue(sim.State);
            Assert.True(ep.Paragraphs.Count >= 3, "Expected campaign epilogue with expeditions to have 3+ paragraphs.");

            string joined = CampUiLayout.JoinEpilogueParagraphs(ep.Paragraphs);
            for (int i = 0; i < ep.Paragraphs.Count; i++)
            {
                Assert.Contains(ep.Paragraphs[i].Trim(), joined);
            }
        }
    }
}
