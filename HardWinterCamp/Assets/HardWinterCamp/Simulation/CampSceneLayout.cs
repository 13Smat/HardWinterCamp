using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum MapPose
    {
        Idle = 0,
        Chop = 1,
        Forage = 2,
        Tend = 3,
        Scout = 4,
        Sleep = 5,
        SickTent = 6
    }

    public sealed class MapPerson
    {
        public int Id;
        public string Name;
        public int ColorIndex;
        /// <summary>Feet position in scene pixels.</summary>
        public float X;
        public float Y;
        public MapPose Pose;
        public bool Sick;
        public bool IsChild;
        public float LabelX;
        public float LabelY;
        public float LabelW;
    }

    public sealed class MapGrave
    {
        public string Name;
        public float X;
        public float Y;
    }

    public sealed class MapPlacement
    {
        public List<MapPerson> People = new List<MapPerson>();
        public List<MapGrave> Graves = new List<MapGrave>();
    }

    /// <summary>
    /// Places survivors on the camp scene without overlapping bodies or name tags.
    /// Scene coordinates are in scene pixels (320 x 210), drawn at 2x.
    /// </summary>
    public static class CampSceneLayout
    {
        public const int SceneWidth = 320;
        public const int SceneHeight = 210;
        public const float LabelHeight = 9f;
        /// <summary>People are drawn this much larger than the original sprites.</summary>
        public const float PersonScale = 1.4f;

        static readonly float[,] WoodSlots = { { 30, 92 }, { 58, 104 }, { 34, 122 }, { 64, 132 }, { 20, 110 }, { 50, 84 } };
        static readonly float[,] FoodSlots = { { 290, 92 }, { 262, 104 }, { 288, 122 }, { 256, 132 }, { 300, 110 }, { 270, 84 } };
        static readonly float[,] ScoutSlots = { { 132, 50 }, { 190, 50 }, { 160, 62 }, { 118, 62 }, { 204, 62 }, { 160, 40 } };
        // Spaced for the larger figures (PersonScale) so neighbours do not overlap.
        static readonly float[,] FireSlots = { { 124, 120 }, { 196, 120 }, { 120, 90 }, { 200, 90 }, { 160, 148 }, { 160, 70 } };
        static readonly float[,] IdleSlots = { { 104, 100 }, { 216, 100 }, { 88, 132 }, { 232, 132 }, { 118, 150 }, { 202, 150 } };
        static readonly float[,] RestSlots = { { 90, 190 }, { 230, 190 }, { 64, 190 }, { 256, 190 }, { 112, 191 }, { 208, 191 } };
        // Beside the sick tent (scene 140..180, 156..172), clear of the gate at 140..180, 190+.
        static readonly float[,] SickSlots = { { 126, 176 }, { 196, 176 }, { 112, 184 }, { 210, 184 }, { 126, 162 }, { 196, 162 } };
        static readonly float[,] GraveSlots = { { 20, 190 }, { 32, 190 }, { 44, 190 }, { 288, 190 }, { 300, 190 }, { 276, 190 } };

        public static MapPlacement Place(GameState state)
        {
            var result = new MapPlacement();
            var used = new Dictionary<MapPose, int>();
            int graveIndex = 0;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                string first = FirstName(s.Name);
                if (!s.Alive)
                {
                    float[,] g = GraveSlots;
                    int gi = graveIndex < g.GetLength(0) ? graveIndex : g.GetLength(0) - 1;
                    graveIndex++;
                    result.Graves.Add(new MapGrave { Name = first, X = g[gi, 0], Y = g[gi, 1] });
                    continue;
                }

                MapPose pose = PoseFor(s);
                int slot = 0;
                used.TryGetValue(pose, out slot);
                used[pose] = slot + 1;
                float[,] slots = SlotsFor(pose);
                if (slot >= slots.GetLength(0))
                {
                    slot = slots.GetLength(0) - 1;
                }
                var person = new MapPerson
                {
                    Id = s.Id,
                    Name = first,
                    ColorIndex = i,
                    X = slots[slot, 0],
                    Y = slots[slot, 1],
                    Pose = pose,
                    Sick = s.Sick,
                    IsChild = s.IsChild
                };
                person.LabelW = first.Length * 5f + 6f;
                person.LabelX = person.X - person.LabelW * 0.5f;
                person.LabelY = person.Y + 2f;
                result.People.Add(person);
            }
            ResolveLabels(result.People);
            return result;
        }

        public static MapPose PoseFor(Survivor s)
        {
            if (s.ForcedRestToday)
            {
                return MapPose.SickTent;
            }
            if (s.Sick && (s.Job == Job.Rest || s.Job == Job.Unassigned))
            {
                return MapPose.SickTent;
            }
            switch (s.Job)
            {
                case Job.Wood: return MapPose.Chop;
                case Job.Food: return MapPose.Forage;
                case Job.Heat: return MapPose.Tend;
                case Job.Scout: return MapPose.Scout;
                case Job.Rest: return MapPose.Sleep;
                default: return MapPose.Idle;
            }
        }

        /// <summary>0 empty, 1 low, 2 medium, 3 full.</summary>
        public static int WoodpileBucket(int wood)
        {
            if (wood <= 0) return 0;
            if (wood < 8) return 1;
            if (wood < 20) return 2;
            return 3;
        }

        /// <summary>0 empty, 1 low, 2 medium, 3 full.</summary>
        public static int FoodStoreBucket(int food)
        {
            if (food <= 0) return 0;
            if (food < 6) return 1;
            if (food < 14) return 2;
            return 3;
        }

        /// <summary>0 cold, 1 low, 2 steady, 3 bright.</summary>
        public static int FireBucket(int warmth)
        {
            if (warmth < Rules.ColdThreshold) return 0;
            if (warmth < 55) return 1;
            if (warmth < 80) return 2;
            return 3;
        }


        // Cabins, smokehouse, sick tent, lookout, woodpile, and food crates.
        // The palisade is left out: sleepers' names are meant to sit on the fence.
        static readonly float[,] Buildings =
        {
            { 68, 148, 46, 34 },
            { 204, 148, 46, 34 },
            { 234, 111, 26, 31 },
            { 138, 156, 42, 17 },
            { 146, 6, 28, 34 },
            { 12, 128, 32, 22 },
            { 260, 130, 22, 22 }
        };

        /// <summary>Last resort when the usual spots are taken: nearest clear spot on a small grid.</summary>
        static void SearchNearby(MapPerson p, List<MapPerson> people, List<MapPerson> placed, ref float bestX, ref float bestY)
        {
            float best = float.MaxValue;
            for (float y = 1f; y <= SceneHeight - LabelHeight - 1f; y += 2f)
            {
                for (float x = 1f; x <= SceneWidth - p.LabelW - 1f; x += 2f)
                {
                    if (HitsAnything(p, x, y, people, placed)) continue;
                    float dx = (x + p.LabelW * 0.5f) - p.X;
                    float dy = (y + LabelHeight * 0.5f) - (p.Y - 8f);
                    float dist = dx * dx + dy * dy;
                    if (dist < best)
                    {
                        best = dist;
                        bestX = x;
                        bestY = y;
                    }
                }
            }
        }

        static float[,] SlotsFor(MapPose pose)
        {
            switch (pose)
            {
                case MapPose.Chop: return WoodSlots;
                case MapPose.Forage: return FoodSlots;
                case MapPose.Scout: return ScoutSlots;
                case MapPose.Tend: return FireSlots;
                case MapPose.Sleep: return RestSlots;
                case MapPose.SickTent: return SickSlots;
                default: return IdleSlots;
            }
        }

        // Fixed scene tags drawn by the controller, in scene pixels: x, y, w, h.
        static readonly float[,] ZoneTags =
        {
            { 6, 128, 24, 8 },
            { 282, 128, 25, 8 },
            { 176, 8, 31, 8 },
            { 146, 72, 21, 8 },
            { 184, 160, 20, 8 }
        };

        /// <summary>
        /// Places every name tag so it covers neither another tag, a person's body,
        /// nor a zone tag. Candidates are tried nearest-first around the person:
        /// below, above, then to either side.
        /// </summary>
        static void ResolveLabels(List<MapPerson> people)
        {
            var placed = new List<MapPerson>();
            var order = new List<MapPerson>(people);
            order.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            foreach (MapPerson p in order)
            {
                float bestScore = float.MaxValue;
                float bestX = p.X - p.LabelW * 0.5f;
                float bestY = p.Y + 2f;
                foreach (float[] c in Candidates(p))
                {
                    float x = c[0];
                    float y = c[1];
                    if (x < 1f || y < 1f || x + p.LabelW > SceneWidth - 1f || y + LabelHeight > SceneHeight - 1f)
                    {
                        continue;
                    }
                    if (HitsAnything(p, x, y, people, placed))
                    {
                        continue;
                    }
                    float score = c[2];
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestX = x;
                        bestY = y;
                    }
                    break;
                }
                if (bestScore == float.MaxValue)
                {
                    SearchNearby(p, people, placed, ref bestX, ref bestY);
                }
                p.LabelX = bestX;
                p.LabelY = bestY;
                placed.Add(p);
            }
        }

        static List<float[]> Candidates(MapPerson p)
        {
            var list = new List<float[]>();
            float cx = p.X - p.LabelW * 0.5f;
            float bodyTop = p.Pose == MapPose.Sleep ? p.Y - 8f * PersonScale : p.Y - 16f * PersonScale;
            float half = (p.Pose == MapPose.Sleep ? 13f : 8f) * PersonScale;
            // Above the head first: names sit clear of cabins and the fence below.
            for (int i = 0; i < 3; i++)
            {
                float y = bodyTop - LabelHeight - 1f - i * (LabelHeight + 1f);
                list.Add(new[] { cx, y, i * 2f });
                list.Add(new[] { cx - 12f, y, i * 2f + 1f });
                list.Add(new[] { cx + 12f, y, i * 2f + 1f });
            }
            // then below, stepping down
            for (int i = 0; i < 4; i++)
            {
                list.Add(new[] { cx, p.Y + 2f + i * (LabelHeight + 1f), 7f + i * 2f });
                list.Add(new[] { cx - 10f, p.Y + 2f + i * (LabelHeight + 1f), 8f + i * 2f });
                list.Add(new[] { cx + 10f, p.Y + 2f + i * (LabelHeight + 1f), 8f + i * 2f });
            }
            // sides, vertically centered on the body
            float sideY = (bodyTop + p.Y) * 0.5f - LabelHeight * 0.5f;
            list.Add(new[] { p.X - half - 1f - p.LabelW, sideY, 5f });
            list.Add(new[] { p.X + half + 1f, sideY, 5f });
            list.Add(new[] { p.X - half - 1f - p.LabelW, sideY - LabelHeight - 1f, 6f });
            list.Add(new[] { p.X + half + 1f, sideY - LabelHeight - 1f, 6f });
            list.Add(new[] { p.X - half - 1f - p.LabelW, sideY + LabelHeight + 1f, 6f });
            list.Add(new[] { p.X + half + 1f, sideY + LabelHeight + 1f, 6f });
            if (p.Pose == MapPose.Sleep)
            {
                // Sleepers lie in front of the cabins, so a tag above them lands on the roof.
                // Prefer the open snow below, toward the fence.
                for (int i = 0; i < list.Count; i++)
                {
                    bool below = list[i][1] >= p.Y + 1f;
                    list[i][2] = below ? list[i][2] - 20f : list[i][2];
                }
            }
            list.Sort((a, b) => a[2].CompareTo(b[2]));
            return list;
        }

        static bool HitsAnything(MapPerson self, float x, float y, List<MapPerson> people, List<MapPerson> placed)
        {
            float x1 = x + self.LabelW;
            float y1 = y + LabelHeight;
            for (int i = 0; i < people.Count; i++)
            {
                MapPerson b = people[i];
                float bx0, bx1, by0, by1;
                BodyBox(b, out bx0, out by0, out bx1, out by1);
                if (x < bx1 && bx0 < x1 && y < by1 && by0 < y1)
                {
                    return true;
                }
            }
            for (int i = 0; i < placed.Count; i++)
            {
                MapPerson o = placed[i];
                if (x < o.LabelX + o.LabelW + 1f && o.LabelX - 1f < x1 && y < o.LabelY + LabelHeight + 1f && o.LabelY - 1f < y1)
                {
                    return true;
                }
            }
            for (int i = 0; i < ZoneTags.GetLength(0); i++)
            {
                float tx = ZoneTags[i, 0];
                float ty = ZoneTags[i, 1];
                if (x < tx + ZoneTags[i, 2] && tx < x1 && y < ty + ZoneTags[i, 3] && ty < y1)
                {
                    return true;
                }
            }
            for (int i = 0; i < Buildings.GetLength(0); i++)
            {
                float bx = Buildings[i, 0];
                float by = Buildings[i, 1];
                if (x < bx + Buildings[i, 2] && bx < x1 && y < by + Buildings[i, 3] && by < y1)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Scene-pixel box covered by a drawn person, including the larger figure scale.</summary>
        public static void BodyBox(MapPerson b, out float x0, out float y0, out float x1, out float y1)
        {
            if (b.Pose == MapPose.Sleep)
            {
                x0 = b.X - 13f * PersonScale;
                x1 = b.X + 9f * PersonScale;
                y0 = b.Y - 8f * PersonScale;
            }
            else
            {
                x0 = b.X - 7f * PersonScale;
                x1 = b.X + 7f * PersonScale;
                y0 = b.Y - 17f * PersonScale;
            }
            y1 = b.Y + 1f;
        }

        static string FirstName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }
    }
}
