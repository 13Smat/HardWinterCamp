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
            Assert.Equal(5, p.People.Count);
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
            sim.Assign(4, Job.Scout);
            sim.Assign(5, Job.Rest);
            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(MapPose.Chop, p.People[0].Pose);
            Assert.Equal(MapPose.Forage, p.People[1].Pose);
            Assert.Equal(MapPose.Tend, p.People[2].Pose);
            Assert.Equal(MapPose.Scout, p.People[3].Pose);
            Assert.Equal(MapPose.Sleep, p.People[4].Pose);
            AssertNoOverlap(p);
        }

        [Fact]
        public void Crowded_fire_keeps_people_and_labels_apart()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            for (int i = 1; i <= 5; i++) sim.Assign(i, Job.Heat);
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
            sim.State.Find(5).Alive = false;
            MapPlacement p = CampSceneLayout.Place(sim.State);
            Assert.Equal(4, p.People.Count);
            Assert.Single(p.Graves);
            Assert.Equal("Nell", p.Graves[0].Name);
        }

        [Fact]
        public void Sixth_survivor_gets_a_spot()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            sim.State.Survivors.Add(new Survivor { Id = 6, Name = "Traveler", Trait = Trait.Newcomer, Health = 100, Alive = true, Job = Job.Unassigned });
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
            float bx0 = body.X - 7f, bx1 = body.X + 7f, by0 = body.Y - 17f, by1 = body.Y + 1f;
            if (body.Pose == MapPose.Sleep) { bx0 = body.X - 13f; bx1 = body.X + 9f; by0 = body.Y - 8f; }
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
            for (int i = 1; i <= 5; i++) sim.Assign(i, Job.Heat);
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
            sim.Assign(4, Job.Scout);
            sim.Assign(5, Job.Rest);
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
            MapPerson mara = p.People.Find(x => x.Name == "Mara");
            Assert.Equal(MapPose.SickTent, mara.Pose);
            // Gate opening is x 140..180, y >= 190. Tent is x 140..180, y 156..172.
            bool inGate = mara.X > 140f && mara.X < 180f && mara.Y >= 186f;
            Assert.False(inGate, "sick patient stands in the gate");
            Assert.True(mara.Y >= 156f && mara.Y <= 190f);
            Assert.True(mara.X < 140f || mara.X > 180f || mara.Y < 156f);
        }
    }
}
