using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public class CampSceneLayoutTests
    {
        static bool LabelsOverlap(MapPerson a, MapPerson b)
        {
            bool x = a.LabelX < b.LabelX + b.LabelW && b.LabelX < a.LabelX + a.LabelW;
            bool y = a.LabelY < b.LabelY + CampSceneLayout.LabelHeight && b.LabelY < a.LabelY + CampSceneLayout.LabelHeight;
            return x && y;
        }

        static void AssertNoOverlap(MapPlacement placement)
        {
            for (int i = 0; i < placement.People.Count; i++)
            {
                MapPerson a = placement.People[i];
                Assert.InRange(a.LabelX, 0f, CampSceneLayout.SceneWidth);
                Assert.InRange(a.LabelY, 0f, CampSceneLayout.SceneHeight);
                for (int j = i + 1; j < placement.People.Count; j++)
                {
                    MapPerson b = placement.People[j];
                    Assert.False(LabelsOverlap(a, b), a.Name + " overlaps " + b.Name);
                    Assert.False(a.X == b.X && a.Y == b.Y, a.Name + " stands on " + b.Name);
                }
            }
        }

        [Fact]
        public void Day_one_idle_people_do_not_overlap()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(3, p.People.Count);
            foreach (MapPerson person in p.People)
            {
                Assert.Equal(MapPose.Idle, person.Pose);
            }
            AssertNoOverlap(p);
        }

        [Fact]
        public void Jobs_send_people_to_their_work_spots()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Heat);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(MapPose.Chop, p.People[0].Pose);
            Assert.Equal(MapPose.Forage, p.People[1].Pose);
            Assert.Equal(MapPose.Tend, p.People[2].Pose);
                                    AssertNoOverlap(p);
        }

        [Fact]
        public void Crowded_fire_keeps_people_and_labels_apart()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            for (int i = 0; i < sim.State.Survivors.Count; i++) sim.Assign(sim.State.Survivors[i].Id, Job.Heat);
            AssertNoOverlap(CampSceneLayout.Place(sim.State));
        }

        [Fact]
        public void Sick_rester_and_forced_rest_go_to_the_sick_tent()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            Survivor sick = sim.State.Find(1);
            sick.Sick = true;
            sick.Job = Job.Rest;
            Survivor forced = sim.State.Find(2);
            forced.ForcedRestToday = true;
            forced.Job = Job.Rest;
            Survivor sickWorker = sim.State.Find(3);
            sickWorker.Sick = true;
            sickWorker.Job = Job.Wood;
            Assert.Equal(MapPose.SickTent, CampSceneLayout.PoseFor(sick));
            Assert.Equal(MapPose.SickTent, CampSceneLayout.PoseFor(forced));
            Assert.Equal(MapPose.Chop, CampSceneLayout.PoseFor(sickWorker));
        }

        [Fact]
        public void Dead_survivors_become_graves()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Find(3).Alive = false;
            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(2, p.People.Count);
            Assert.Single(p.Graves);
            Assert.Equal("Milo", p.Graves[0].Name);
        }

        [Fact]
        public void Sixth_survivor_gets_a_spot()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            for (int id = sim.State.Survivors.Count + 1; id <= 6; id++) sim.State.Survivors.Add(new Survivor { Id = id, Name = "Traveler" + id, Trait = Trait.Newcomer, Health = 100, Alive = true, Job = Job.Unassigned });
            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(6, p.People.Count);
            AssertNoOverlap(p);
        }

        [Fact]
        public void Resource_buckets_grow_with_stock_and_warmth()
        {
            Assert.Equal(0, CampSceneLayout.WoodpileBucket(0));
            Assert.Equal(1, CampSceneLayout.WoodpileBucket(7));
            Assert.Equal(2, CampSceneLayout.WoodpileBucket(8));
            Assert.Equal(3, CampSceneLayout.WoodpileBucket(20));
            Assert.Equal(0, CampSceneLayout.FoodStoreBucket(0));
            Assert.Equal(1, CampSceneLayout.FoodStoreBucket(5));
            Assert.Equal(3, CampSceneLayout.FoodStoreBucket(14));
            Assert.Equal(0, CampSceneLayout.FireBucket(Rules.ColdThreshold - 1));
            Assert.Equal(1, CampSceneLayout.FireBucket(Rules.ColdThreshold));
            Assert.Equal(3, CampSceneLayout.FireBucket(80));
        }
        static bool LabelHitsBody(MapPerson label, MapPerson body)
        {
            float bx0, by0, bx1, by1;
            CampSceneLayout.BodyBox(body, out bx0, out by0, out bx1, out by1);
            return label.LabelX < bx1 && bx0 < label.LabelX + label.LabelW
                && label.LabelY < by1 && by0 < label.LabelY + CampSceneLayout.LabelHeight;
        }

        static void AssertLabelsClearOfBodies(MapPlacement p)
        {
            foreach (MapPerson a in p.People)
                foreach (MapPerson b in p.People)
                    Assert.False(LabelHitsBody(a, b), a.Name + "'s name covers " + b.Name);
        }

        [Fact]
        public void Day_one_names_do_not_cover_anyone()
        {
            AssertLabelsClearOfBodies(CampSceneLayout.Place(GameSim.NewRun(7, 1).State));
        }

        [Fact]
        public void Crowded_fire_names_do_not_cover_anyone()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            for (int i = 0; i < sim.State.Survivors.Count; i++) sim.Assign(sim.State.Survivors[i].Id, Job.Heat);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            AssertLabelsClearOfBodies(p);
            AssertNoOverlap(p);
        }

        [Fact]
        public void Mixed_jobs_names_do_not_cover_anyone()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Heat);
            AssertLabelsClearOfBodies(CampSceneLayout.Place(sim.State));
        }

        [Fact]
        public void Sick_tent_patients_stand_beside_the_tent_not_in_the_gate()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Find(1).Sick = true;
            sim.State.Find(1).Job = Job.Rest;
            sim.State.Find(1).ForcedRestToday = true;
            MapPlacement p = CampSceneLayout.Place(sim.State);
            MapPerson mara = p.People.Find(x => x.Name == "David");
            Assert.Equal(MapPose.SickTent, mara.Pose);
            // Gate opening is x 140..180, y >= 190. Tent is x 140..180, y 156..172.
            bool inGate = mara.X > 140f && mara.X < 180f && mara.Y >= 186f;
            Assert.False(inGate, "sick patient stands in the gate");
            Assert.True(mara.Y >= 156f && mara.Y <= 190f);
            Assert.True(mara.X < 140f || mara.X > 180f || mara.Y < 156f);
        }
        [Fact]
        public void Five_survivors_with_joiners_and_child_keep_tags_snug_above_heads()
        {
            GameSim sim = GameSim.NewRun(12, 1);
            sim.ForceStoryBeat("act1_elias");
            sim.ChooseStory("elias_join");
            sim.ForceStoryBeat("act2_nora");
            sim.ChooseStory("nora_join");
            Assert.Equal(5, sim.State.Survivors.Count);

            // Replicate the crowded-forage case from camp-five.png (David wood, Clara/Milo/Elias food, Nora sick rest)
            sim.Assign(1, Job.Wood);
            sim.Assign(2, Job.Food);
            sim.Assign(3, Job.Food);
            sim.Assign(4, Job.Food);
            sim.Assign(5, Job.Rest);

            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(5, p.People.Count);
            AssertLabelsClearOfBodies(p);
            AssertNoOverlap(p);

            foreach (MapPerson person in p.People)
            {
                float tagCx = person.LabelX + person.LabelW * 0.5f;
                float tagCy = person.LabelY + CampSceneLayout.LabelHeight * 0.5f;
                float headY = person.Y - 15f * CampSceneLayout.ScaleFor(person);
                float dx = System.Math.Abs(tagCx - person.X);
                float dy = System.Math.Abs(tagCy - headY);
                Assert.True(dx <= 26f, person.Name + " tag drifted horizontally: dx=" + dx);
                Assert.True(dy <= 24f, person.Name + " tag drifted vertically: dy=" + dy);
            }
        }

        [Fact]
        public void Fire_glow_radius_scales_smoothly_with_warmth()
        {
            Assert.Equal(0f, CampSceneLayout.FireGlowRadius(0));
            Assert.True(CampSceneLayout.FireGlowRadius(25) < CampSceneLayout.FireGlowRadius(60));
            Assert.True(CampSceneLayout.FireGlowRadius(60) < CampSceneLayout.FireGlowRadius(100));
            Assert.True(CampSceneLayout.FireGlowAlpha(60, 0.9f) > CampSceneLayout.FireGlowAlpha(60, 0f));
        }

        [Fact]
        public void Snowfall_density_rises_with_act_cold_and_storms()
        {
            GameState s = GameSim.NewRun(12, 1).State;
            s.TodayStorm = false;
            s.Warmth = 70;
            int calm = CampSceneLayout.SnowFlakeCount(s);

            s.Warmth = 30;
            int cold = CampSceneLayout.SnowFlakeCount(s);

            s.TodayStorm = true;
            int storm = CampSceneLayout.SnowFlakeCount(s);

            Assert.True(calm > 0);
            Assert.True(cold > calm);
            Assert.True(storm > cold);
            Assert.True(CampSceneLayout.SnowWindDrift(s) > 25f);
        }

        [Fact]
        public void Night_cycle_holds_night_during_journal_and_clears_for_morning()
        {
            float dusk, night;
            CampSceneLayout.ComputeNightCycle(0.2f, 1.4f, true, out dusk, out night);
            Assert.True(dusk > 0f);
            Assert.True(night > 0f);

            CampSceneLayout.ComputeNightCycle(1.2f, 1.4f, true, out dusk, out night);
            Assert.Equal(0f, dusk);
            Assert.True(night > 0.85f);

            CampSceneLayout.ComputeNightCycle(2.0f, 1.4f, false, out dusk, out night);
            Assert.Equal(0f, dusk);
            Assert.Equal(0f, night);
        }

        [Fact]
        public void Cold_breath_skips_sleeping_survivors()
        {
            Assert.False(CampSceneLayout.ShowColdBreath(20, true, 0.9f, MapPose.Sleep));
            Assert.True(CampSceneLayout.ShowColdBreath(50, false, 0f, MapPose.Chop));
        }
    }
}
