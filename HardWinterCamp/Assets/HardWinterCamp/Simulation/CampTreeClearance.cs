using System;

namespace HardWinterCamp.Simulation
{
    /// <summary>Keeps forest trees off the built structures and out of the default camera's view of them.</summary>
    public static class CampTreeClearance
    {
        public static bool ShouldClear(float x, float z, float treeScale)
        {
            float crown = 2.3f * treeScale;
            for (int i = 0; i < CampBuildingSites.All.Count; i++)
            {
                CampBuildingSite site = CampBuildingSites.All[i];
                if (site.Id != BuildingId.ShadeCanopy && site.Id != BuildingId.TrapLine && site.Id != BuildingId.FishingWeir)
                    continue;

                if (CampBuildingSites.Contains(site, x, z, crown * 0.75f))
                    return true;

                OrbitCameraState cam = OrbitCameraState.DefaultOverview();
                float ex, ey, ez;
                OrbitCameraMath.ComputeEyePosition(cam, out ex, out ey, out ez);
                double rad = site.YawDeg * Math.PI / 180.0;
                float treeHeight = 6.5f * treeScale;

                for (int a = -1; a <= 1; a++)
                {
                    for (int b = -1; b <= 1; b++)
                    {
                        double lx = a * site.HalfX * 0.8;
                        double lz = b * site.HalfZ * 0.8;
                        float tx = site.X + (float)(lx * Math.Cos(rad) + lz * Math.Sin(rad));
                        float tz = site.Z + (float)(-lx * Math.Sin(rad) + lz * Math.Cos(rad));
                        for (int h = 0; h < 2; h++)
                        {
                            float ty = h == 0 ? 0.6f : 2.0f;
                            float dx = tx - ex, dz = tz - ez;
                            float len2 = dx * dx + dz * dz;
                            float center = ((x - ex) * dx + (z - ez) * dz) / len2;
                            float span = crown / (float)Math.Sqrt(len2);
                            for (int k = -3; k <= 3; k++)
                            {
                                float t = center + span * k / 3f;
                                if (t <= 0f || t >= 1f) continue;
                                float px = ex + dx * t - x;
                                float pz = ez + dz * t - z;
                                float py = ey + (ty - ey) * t;
                                if (py < 0f || py > treeHeight) continue;
                                float radius = crown * (1f - 0.65f * (py / treeHeight));
                                if (px * px + pz * pz < radius * radius) return true;
                            }
                        }
                    }
                }
            }
            return false;
        }
    }
}
