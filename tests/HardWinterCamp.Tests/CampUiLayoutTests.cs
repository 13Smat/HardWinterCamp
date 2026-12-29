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
            sim.State.Survivors.Add(new Survivor { Id = 6, Name = "Traveler", Trait = Trait.Newcomer, Health = 100, Alive = true, Job = Job.Unassigned });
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
                Assert.True(person.LabelY + CampSceneLayout.LabelHeight <= person.Y - 16f * CampSceneLayout.PersonScale + 0.01f || person.LabelY >= person.Y + 1f,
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
            sim.Assign(3, Job.Heat);
            sim.Assign(4, Job.Scout);
            sim.Assign(5, Job.Rest);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            MapPerson nell = p.People.Find(person => person.Name == "Nell");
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

        [Fact]
        public void Ui_scale_grows_with_resolution_and_stays_near_one_at_720p()
        {
            Assert.Equal(1f, CampUiLayout.UiScale(1280, 720), 3);
            Assert.Equal(2f, CampUiLayout.UiScale(2560, 1440), 3);
            Assert.Equal(3f, CampUiLayout.UiScale(3840, 2160), 3);
            Assert.Equal(2f, CampUiLayout.UiScale(3440, 1440), 3);
            Assert.True(CampUiLayout.UiScale(1024, 640) < 1f);
        }
    }
}
