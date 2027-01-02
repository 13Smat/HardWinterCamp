using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    /// <summary>Where one built structure stands in the 3D camp, in world meters.</summary>
    public sealed class CampBuildingSite
    {
        public BuildingId Id;
        public string Name;
        public float X;
        public float Z;
        /// <summary>Yaw in degrees. The model front is local -Z; yaw 0 faces south toward the gate.</summary>
        public float YawDeg;
        /// <summary>Half extents of the footprint in model-local X and Z (meters), before yaw.</summary>
        public float HalfX;
        public float HalfZ;

        public CampBuildingSite(BuildingId id, string name, float x, float z, float yawDeg, float halfX, float halfZ)
        {
            Id = id;
            Name = name;
            X = x;
            Z = z;
            YawDeg = yawDeg;
            HalfX = halfX;
            HalfZ = halfZ;
        }
    }

    /// <summary>
    /// Fixed spots for the structures the player builds, chosen around the edge of the clearing so
    /// they stay off the fire, the gate path, and the places survivors stand for their jobs.
    /// </summary>
    public static class CampBuildingSites
    {
        static readonly CampBuildingSite[] Sites =
        {
            // Smokehouse keeps the spot of the old primitive stand-in, beside the second cabin.
            new CampBuildingSite(BuildingId.Smokehouse, "Smokehouse", Camp3DCoords.SmokehouseX, Camp3DCoords.SmokehouseZ, -22f, 1.60f, 1.65f),
            new CampBuildingSite(BuildingId.Workshop, "Workshop", -17.6f, 10.6f, 121.1f, 2.40f, 2.00f),
            new CampBuildingSite(BuildingId.RootCellar, "RootCellar", -14.6f, -6.6f, -114.3f, 2.60f, 1.90f),
            new CampBuildingSite(BuildingId.WellAndBarrel, "WellAndBarrel", 13.8f, -6.2f, 114.2f, 1.56f, 1.25f),
            // East edge of the clearing, where neither cabin hides the traps from the default camera.
            new CampBuildingSite(BuildingId.TrapLine, "TrapLine", 16.0f, 4.0f, 75.96f, 2.91f, 1.00f),
            new CampBuildingSite(BuildingId.GardenPlot, "GardenPlot", -7.0f, -12.4f, -150.6f, 2.10f, 1.71f),
            new CampBuildingSite(BuildingId.FishingWeir, "FishingWeir", 7.6f, -13.2f, 150.1f, 4.30f, 2.50f),
            new CampBuildingSite(BuildingId.ShadeCanopy, "ShadeCanopy", 12.5f, 13.6f, 42.6f, 2.93f, 2.43f)
        };

        public static IReadOnlyList<CampBuildingSite> All { get { return Sites; } }

        public static CampBuildingSite Get(BuildingId id)
        {
            for (int i = 0; i < Sites.Length; i++)
            {
                if (Sites[i].Id == id) return Sites[i];
            }
            return null;
        }

        /// <summary>Yaw that turns the model front (local -Z) from (x, z) toward the fire at the origin.</summary>
        public static float YawFacingFire(float x, float z)
        {
            return (float)(Math.Atan2(x, z) * 180.0 / Math.PI);
        }

        /// <summary>True when a world point lies inside the site footprint, expanded by margin meters.</summary>
        public static bool Contains(CampBuildingSite site, float x, float z, float margin)
        {
            double rad = site.YawDeg * Math.PI / 180.0;
            double dx = x - site.X;
            double dz = z - site.Z;
            // Undo the yaw (Unity yaw rotates +X toward -Z for positive angles).
            double lx = dx * Math.Cos(rad) - dz * Math.Sin(rad);
            double lz = dx * Math.Sin(rad) + dz * Math.Cos(rad);
            return Math.Abs(lx) <= site.HalfX + margin && Math.Abs(lz) <= site.HalfZ + margin;
        }

        /// <summary>True when two yawed footprints, each expanded by margin, overlap (separating axis test).</summary>
        public static bool Overlaps(CampBuildingSite a, CampBuildingSite b, float margin)
        {
            double[][] ca = Corners(a, margin);
            double[][] cb = Corners(b, margin);
            return !HasSeparatingAxis(ca, cb) && !HasSeparatingAxis(cb, ca);
        }

        static double[][] Corners(CampBuildingSite s, float margin)
        {
            double rad = s.YawDeg * Math.PI / 180.0;
            double c = Math.Cos(rad);
            double sn = Math.Sin(rad);
            double hx = s.HalfX + margin;
            double hz = s.HalfZ + margin;
            double[][] local = { new[] { -hx, -hz }, new[] { hx, -hz }, new[] { hx, hz }, new[] { -hx, hz } };
            var result = new double[4][];
            for (int i = 0; i < 4; i++)
            {
                double lx = local[i][0];
                double lz = local[i][1];
                // Unity yaw: x' = x cos + z sin, z' = -x sin + z cos
                result[i] = new[] { s.X + lx * c + lz * sn, s.Z - lx * sn + lz * c };
            }
            return result;
        }

        static bool HasSeparatingAxis(double[][] a, double[][] b)
        {
            for (int i = 0; i < 4; i++)
            {
                double[] p0 = a[i];
                double[] p1 = a[(i + 1) % 4];
                double nx = -(p1[1] - p0[1]);
                double nz = p1[0] - p0[0];
                double minA = double.MaxValue, maxA = double.MinValue, minB = double.MaxValue, maxB = double.MinValue;
                for (int k = 0; k < 4; k++)
                {
                    double pa = a[k][0] * nx + a[k][1] * nz;
                    double pb = b[k][0] * nx + b[k][1] * nz;
                    minA = Math.Min(minA, pa); maxA = Math.Max(maxA, pa);
                    minB = Math.Min(minB, pb); maxB = Math.Max(maxB, pb);
                }
                if (maxA < minB || maxB < minA) return true;
            }
            return false;
        }
    }
}
