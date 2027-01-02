using System;
using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class BuildingVisualTests
    {
        [Fact]
        public void Smokehouse_and_cabin_insulation_appear_only_after_they_are_built()
        {
            GameSim sim = GameSim.NewRun(41, 1);
            Assert.False(CampBuildingVisuals.ShowSmokehouse(sim.State));
            Assert.False(CampBuildingVisuals.ShowCabinInsulation(sim.State));
            Assert.False(CampBuildingVisuals.ShowSmokehouse(null));

            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.Smokehouse, DaysDone = 1, Built = false });
            Assert.False(CampBuildingVisuals.ShowSmokehouse(sim.State));

            BuildingCatalog.GetProgress(sim.State, BuildingId.Smokehouse).Built = true;
            sim.State.Buildings.Add(new BuildingProgress { Id = BuildingId.InsulatedCabin, DaysDone = 2, Built = true });

            Assert.True(CampBuildingVisuals.ShowSmokehouse(sim.State));
            Assert.True(CampBuildingVisuals.ShowCabinInsulation(sim.State));
        }

        [Fact]
        public void Each_structure_shows_only_after_its_own_construction_finishes()
        {
            foreach (BuildingDef def in BuildingCatalog.All)
            {
                GameSim sim = GameSim.NewRun(7, 1);
                Assert.False(CampBuildingVisuals.IsShown(sim.State, def.Id));

                sim.State.Buildings.Add(new BuildingProgress { Id = def.Id, DaysDone = 1, Built = false });
                Assert.False(CampBuildingVisuals.IsShown(sim.State, def.Id));

                BuildingCatalog.GetProgress(sim.State, def.Id).Built = true;
                Assert.True(CampBuildingVisuals.IsShown(sim.State, def.Id));

                foreach (BuildingDef other in BuildingCatalog.All)
                {
                    if (other.Id != def.Id)
                        Assert.False(CampBuildingVisuals.IsShown(sim.State, other.Id));
                }
            }
            Assert.False(CampBuildingVisuals.IsShown(null, BuildingId.Workshop));
        }

        [Fact]
        public void Playtest_buildall_marks_every_structure_built_and_shown()
        {
            GameSim sim = GameSim.NewRun(3, 1);
            sim.CompleteAllBuildingsForPlaytest();
            foreach (BuildingDef def in BuildingCatalog.All)
                Assert.True(CampBuildingVisuals.IsShown(sim.State, def.Id));
            Assert.Equal(-1, sim.State.ActiveBuildId);

            PlaytestCommand cmd;
            string error;
            Assert.True(PlaytestCommandParser.TryParse("buildall", out cmd, out error));
            Assert.Equal(PlaytestVerb.BuildAll, cmd.Verb);
        }

        [Fact]
        public void Garden_uses_winter_beds_in_winter_and_summer_beds_in_spring_and_summer()
        {
            Assert.Equal(GardenVariant.Winter, CampBuildingVisuals.GardenFor(Season.Winter, 1));
            Assert.Equal(GardenVariant.Winter, CampBuildingVisuals.GardenFor(Season.Winter, 20));
            Assert.Equal(GardenVariant.Summer, CampBuildingVisuals.GardenFor(Season.Spring, 21));
            Assert.Equal(GardenVariant.Summer, CampBuildingVisuals.GardenFor(Season.Summer, 60));
            // Autumn keeps the harvest beds until the first frost, then covers them for winter.
            Assert.Equal(GardenVariant.Summer, CampBuildingVisuals.GardenFor(Season.Autumn, 71));
            Assert.Equal(GardenVariant.Summer, CampBuildingVisuals.GardenFor(Season.Autumn, 85));
            Assert.Equal(GardenVariant.Winter, CampBuildingVisuals.GardenFor(Season.Autumn, 86));
            Assert.Equal(GardenVariant.Winter, CampBuildingVisuals.GardenFor(null));
        }

        [Fact]
        public void Woodpile_rows_follow_the_wood_stock_buckets()
        {
            Assert.Equal(0, CampBuildingVisuals.WoodpileRows(0));
            Assert.Equal(1, CampBuildingVisuals.WoodpileRows(1));
            Assert.Equal(1, CampBuildingVisuals.WoodpileRows(7));
            Assert.Equal(2, CampBuildingVisuals.WoodpileRows(8));
            Assert.Equal(2, CampBuildingVisuals.WoodpileRows(19));
            Assert.Equal(4, CampBuildingVisuals.WoodpileRows(20));
            Assert.Equal(4, CampBuildingVisuals.WoodpileRows(65));
        }

        [Fact]
        public void Every_buildable_structure_except_the_cabin_overlay_has_a_site()
        {
            foreach (BuildingDef def in BuildingCatalog.All)
            {
                if (def.Id == BuildingId.InsulatedCabin)
                {
                    Assert.Null(CampBuildingSites.Get(def.Id));
                    continue;
                }
                Assert.NotNull(CampBuildingSites.Get(def.Id));
            }
            Assert.Equal(8, CampBuildingSites.All.Count);
        }

        [Fact]
        public void Structure_sites_do_not_overlap_each_other_or_the_existing_camp()
        {
            IReadOnlyList<CampBuildingSite> sites = CampBuildingSites.All;
            for (int i = 0; i < sites.Count; i++)
            {
                for (int j = i + 1; j < sites.Count; j++)
                {
                    Assert.False(CampBuildingSites.Overlaps(sites[i], sites[j], 0.4f),
                        sites[i].Name + " overlaps " + sites[j].Name);
                }
            }

            // Existing camp landmarks as axis-aligned footprints (half extents, meters).
            var existing = new[]
            {
                new CampBuildingSite(BuildingId.InsulatedCabin, "MainCabin", Camp3DCoords.MainCabinX, Camp3DCoords.MainCabinZ, 14f, 3.05f, 2.45f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "SecondCabin", Camp3DCoords.SecondCabinX, Camp3DCoords.SecondCabinZ, -12f, 2.75f, 2.25f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "MedicalTent", Camp3DCoords.MedicalTentX, Camp3DCoords.MedicalTentZ, 20f, 1.55f, 2.05f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "Lookout", Camp3DCoords.LookoutX, Camp3DCoords.LookoutZ, 0f, 1.7f, 1.7f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "Woodpile", Camp3DCoords.WoodpileX, Camp3DCoords.WoodpileZ, 0f, 1.6f, 1.3f)
            };
            foreach (CampBuildingSite site in sites)
            {
                foreach (CampBuildingSite other in existing)
                {
                    Assert.False(CampBuildingSites.Overlaps(site, other, 0.3f), site.Name + " overlaps " + other.Name);
                }
                // Clear of the fire ring.
                Assert.False(CampBuildingSites.Contains(site, 0f, 0f, 2.6f), site.Name + " crowds the fire");
                // Clear of the gate path from the south fence to the fire.
                for (float z = -10.5f; z <= -1.5f; z += 0.5f)
                {
                    for (float x = -1.8f; x <= 1.8f; x += 0.6f)
                        Assert.False(CampBuildingSites.Contains(site, x, z, 0.3f), site.Name + " blocks the gate path");
                }
            }
        }

        [Fact]
        public void Structure_sites_stay_clear_of_where_survivors_stand()
        {
            float[,] slots =
            {
                { 34, 90 }, { 68, 100 }, { 30, 124 }, { 70, 134 }, { 50, 74 }, { 22, 152 },
                { 290, 82 }, { 252, 92 }, { 292, 118 }, { 268, 132 }, { 296, 154 }, { 268, 66 },
                { 126, 52 }, { 194, 52 }, { 160, 68 }, { 112, 68 }, { 208, 68 }, { 160, 46 },
                { 122, 120 }, { 198, 120 }, { 118, 88 }, { 202, 88 }, { 160, 148 }, { 160, 72 },
                { 104, 100 }, { 216, 100 }, { 88, 132 }, { 232, 132 }, { 118, 150 }, { 202, 150 },
                { 126, 176 }, { 196, 176 }, { 112, 184 }, { 210, 184 }, { 126, 162 }, { 196, 162 }
            };
            foreach (CampBuildingSite site in CampBuildingSites.All)
            {
                // The smokehouse keeps its original spot beside the idle spot east of the fire.
                if (site.Id == BuildingId.Smokehouse) continue;
                for (int i = 0; i < slots.GetLength(0); i++)
                {
                    float wx, wz;
                    Camp3DCoords.SceneToWorld(slots[i, 0], slots[i, 1], out wx, out wz);
                    Assert.False(CampBuildingSites.Contains(site, wx, wz, 0.45f),
                        site.Name + " covers a survivor spot at " + wx.ToString("0.0") + "," + wz.ToString("0.0"));
                }
            }
        }

        [Fact]
        public void Workshop_open_front_faces_the_fire()
        {
            CampBuildingSite site = CampBuildingSites.Get(BuildingId.Workshop);
            float expected = CampBuildingSites.YawFacingFire(site.X, site.Z) + 180f;
            float delta = Math.Abs(((site.YawDeg - expected) % 360f + 540f) % 360f - 180f);
            Assert.True(delta < 1f, "Workshop yaw " + site.YawDeg + " expected " + expected);
        }

        [Fact]
        public void Structure_fronts_face_the_fire()
        {
            foreach (CampBuildingSite site in CampBuildingSites.All)
            {
                // The smokehouse keeps its original yaw; the workshop model opens toward its local +Z.
                if (site.Id == BuildingId.Smokehouse || site.Id == BuildingId.Workshop) continue;
                float expected = CampBuildingSites.YawFacingFire(site.X, site.Z);
                float delta = Math.Abs(((site.YawDeg - expected) % 360f + 540f) % 360f - 180f);
                Assert.True(delta < 1f, site.Name + " yaw " + site.YawDeg + " expected " + expected);
            }
        }

        [Fact]
        public void Default_camera_sees_the_trap_line_past_the_cabins_and_lookout()
        {
            CampBuildingSite trap = CampBuildingSites.Get(BuildingId.TrapLine);
            float ex, ey, ez;
            OrbitCameraMath.ComputeEyePosition(OrbitCameraState.DefaultOverview(), out ex, out ey, out ez);
            var occluders = new[]
            {
                new CampBuildingSite(BuildingId.InsulatedCabin, "MainCabin", Camp3DCoords.MainCabinX, Camp3DCoords.MainCabinZ, 14f, 3.05f, 2.45f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "SecondCabin", Camp3DCoords.SecondCabinX, Camp3DCoords.SecondCabinZ, -12f, 2.75f, 2.25f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "MedicalTent", -10.2f, -1.8f, 20f, 1.55f, 2.05f),
                new CampBuildingSite(BuildingId.InsulatedCabin, "Lookout", 0f, 12.2f, 0f, 1.7f, 1.7f),
                CampBuildingSites.Get(BuildingId.Smokehouse)
            };
            double rad = trap.YawDeg * Math.PI / 180.0;
            for (int i = -2; i <= 2; i++)
            {
                float lx = i * 0.5f * trap.HalfX;
                float tx = trap.X + lx * (float)Math.Cos(rad);
                float tz = trap.Z - lx * (float)Math.Sin(rad);
                foreach (CampBuildingSite occluder in occluders)
                {
                    for (int k = 1; k < 200; k++)
                    {
                        float t = k / 200f;
                        float y = 0.5f + (ey - 0.5f) * t;
                        if (y >= 3f) break;
                        float x = tx + (ex - tx) * t;
                        float z = tz + (ez - tz) * t;
                        Assert.False(CampBuildingSites.Contains(occluder, x, z, 0f),
                            occluder.Name + " hides the trap line from the default camera");
                    }
                }
            }
        }

        [Fact]
        public void Trees_are_cleared_from_structures_and_the_default_view_of_the_canopy()
        {
            CampBuildingSite canopy = CampBuildingSites.Get(BuildingId.ShadeCanopy);
            Assert.True(CampTreeClearance.ShouldClear(canopy.X, canopy.Z, 1f));

            OrbitCameraState cam = OrbitCameraState.DefaultOverview();
            float ex, ey, ez;
            OrbitCameraMath.ComputeEyePosition(cam, out ex, out ey, out ez);
            // A tree six meters from the canopy toward the default camera hides it.
            float dx = ex - canopy.X, dz = ez - canopy.Z;
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            Assert.True(CampTreeClearance.ShouldClear(canopy.X + dx / len * 6f, canopy.Z + dz / len * 6f, 1f));

            CampBuildingSite trap = CampBuildingSites.Get(BuildingId.TrapLine);
            Assert.True(CampTreeClearance.ShouldClear(trap.X, trap.Z, 1f));
            Assert.True(Math.Sqrt(trap.X * trap.X + trap.Z * trap.Z) < 17.5);

            // Distant forest behind the camp remains.
            Assert.False(CampTreeClearance.ShouldClear(-35f, -35f, 1f));
            Assert.False(CampTreeClearance.ShouldClear(-3f, 38f, 1f));
        }
    }
}
