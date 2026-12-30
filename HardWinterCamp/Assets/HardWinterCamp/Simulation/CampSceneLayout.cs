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

    public enum CharacterKind
    {
        Other = 0,
        David = 1,
        Clara = 2,
        Milo = 3,
        Elias = 4,
        Nora = 5
    }

    public enum ClothingTier
    {
        WinterHeavy = 0,
        Layered = 1,
        SummerLight = 2
    }

    public static class CharacterArt
    {
        public static CharacterKind ResolveCharacter(string name)
        {
            if (string.IsNullOrEmpty(name)) return CharacterKind.Other;
            string s = name.ToLowerInvariant();
            if (s.Contains("david")) return CharacterKind.David;
            if (s.Contains("clara")) return CharacterKind.Clara;
            if (s.Contains("milo")) return CharacterKind.Milo;
            if (s.Contains("elias")) return CharacterKind.Elias;
            if (s.Contains("nora")) return CharacterKind.Nora;
            return CharacterKind.Other;
        }

        public static ClothingTier ClothingForDay(int day)
        {
            if (day <= SeasonCalendar.WinterEndDay || day >= 86) return ClothingTier.WinterHeavy;
            if (day >= SeasonCalendar.SummerStartDay && day <= SeasonCalendar.SummerEndDay) return ClothingTier.SummerLight;
            return ClothingTier.Layered;
        }

        public static bool IsColdCue(Survivor s, int day)
        {
            if (s == null || !s.Alive) return false;
            return s.Cold >= 50 || (ClothingForDay(day) == ClothingTier.WinterHeavy && s.Health < 45);
        }

        public static bool IsTiredCue(Survivor s)
        {
            if (s == null || !s.Alive) return false;
            return s.Morale < 45 || s.Hunger >= 55 || (s.IsChild && s.ConsecutiveWorkDays >= 2);
        }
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
        public CharacterKind Character;
        public bool Injured;
        public bool Cold;
        public bool Tired;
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
    /// Scene coordinates are in scene pixels (320 x 210), drawn scaled to fit the window.
    /// </summary>
    public static class CampSceneLayout
    {
        public const int SceneWidth = 320;
        public const int SceneHeight = 210;
        public const float LabelHeight = 8f;
        /// <summary>People are drawn this much larger than the original sprites.</summary>
        public const float PersonScale = 1.4f;
        public const float ChildScaleRatio = 0.72f;

        static readonly float[,] WoodSlots = { { 34, 90 }, { 68, 100 }, { 30, 124 }, { 70, 134 }, { 50, 74 }, { 22, 152 } };
        static readonly float[,] FoodSlots = { { 290, 82 }, { 252, 92 }, { 292, 118 }, { 268, 132 }, { 296, 154 }, { 268, 66 } };
        static readonly float[,] ScoutSlots = { { 126, 52 }, { 194, 52 }, { 160, 68 }, { 112, 68 }, { 208, 68 }, { 160, 46 } };
        // Spaced for the larger figures (PersonScale) so neighbours do not overlap.
        static readonly float[,] FireSlots = { { 122, 120 }, { 198, 120 }, { 118, 88 }, { 202, 88 }, { 160, 148 }, { 160, 72 } };
        static readonly float[,] IdleSlots = { { 104, 100 }, { 216, 100 }, { 88, 132 }, { 232, 132 }, { 118, 150 }, { 202, 150 } };
        static readonly float[,] RestSlots = { { 90, 190 }, { 230, 190 }, { 64, 190 }, { 256, 190 }, { 112, 191 }, { 208, 191 } };
        // Beside the sick tent (scene 140..180, 156..172), clear of the gate at 140..180, 190+.
        static readonly float[,] SickSlots = { { 126, 176 }, { 196, 176 }, { 112, 184 }, { 210, 184 }, { 126, 162 }, { 196, 162 } };
        static readonly float[,] GraveSlots = { { 20, 190 }, { 32, 190 }, { 44, 190 }, { 288, 190 }, { 300, 190 }, { 276, 190 } };

        public static float ScaleFor(MapPerson p)
        {
            return p != null && p.IsChild ? PersonScale * ChildScaleRatio : PersonScale;
        }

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
                    IsChild = s.IsChild,
                    Character = CharacterArt.ResolveCharacter(s.Name),
                    Injured = s.IsInjured(),
                    Cold = CharacterArt.IsColdCue(s, state.Day),
                    Tired = CharacterArt.IsTiredCue(s)
                };
                person.LabelW = first.Length * 4.6f + 6f;
                person.LabelX = person.X - person.LabelW * 0.5f;
                person.LabelY = person.Y - 15f * ScaleFor(person) - LabelHeight - 1f;
                result.People.Add(person);
            }
            ResolveLabels(result.People);
            return result;
        }

        public static MapPose PoseFor(Survivor s)
        {
            if (s.ForcedRestToday) return MapPose.SickTent;
            if (s.Sick && (s.Job == Job.Rest || s.Job == Job.Unassigned)) return MapPose.SickTent;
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

        static void SearchNearby(MapPerson p, List<MapPerson> people, List<MapPerson> placed, ref float bestX, ref float bestY)
        {
            float ps = ScaleFor(p);
            float headY = p.Pose == MapPose.Sleep ? p.Y - 7f * ps : p.Y - 15f * ps;
            float best = float.MaxValue;
            for (float y = 1f; y <= SceneHeight - LabelHeight - 1f; y += 2f)
            {
                for (float x = 1f; x <= SceneWidth - p.LabelW - 1f; x += 2f)
                {
                    if (HitsAnything(p, x, y, people, placed)) continue;
                    float dx = (x + p.LabelW * 0.5f) - p.X;
                    float dy = (y + LabelHeight * 0.5f) - (headY - LabelHeight * 0.5f - 1f);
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

        /// <summary>
        /// Places every name tag tightly above its person's head (or directly below for sleepers),
        /// avoiding bodies, other tags, and buildings without drifting far away.
        /// </summary>
        static void ResolveLabels(List<MapPerson> people)
        {
            var placed = new List<MapPerson>();
            var order = new List<MapPerson>(people);
            order.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            foreach (MapPerson p in order)
            {
                float ps = ScaleFor(p);
                float headTop = p.Pose == MapPose.Sleep ? p.Y - 7f * ps : p.Y - 15f * ps;
                float bestScore = float.MaxValue;
                float bestX = p.X - p.LabelW * 0.5f;
                float bestY = headTop - LabelHeight - 1.5f;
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
                    bestScore = c[2];
                    bestX = x;
                    bestY = y;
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
            float ps = ScaleFor(p);
            float cx = p.X - p.LabelW * 0.5f;
            float headTop = p.Pose == MapPose.Sleep ? p.Y - 7f * ps : p.Y - 15f * ps;
            float half = (p.Pose == MapPose.Sleep ? 12f : 6.5f) * ps;

            // 1. Snug right above the head (preferred)
            float y0 = headTop - LabelHeight - 1.5f;
            list.Add(new[] { cx, y0, 0f });
            list.Add(new[] { cx - 5f, y0, 0.8f });
            list.Add(new[] { cx + 5f, y0, 0.8f });
            list.Add(new[] { cx - 10f, y0, 1.6f });
            list.Add(new[] { cx + 10f, y0, 1.6f });

            // 2. Slightly higher above head (only 1 step)
            float y1 = y0 - LabelHeight - 1f;
            list.Add(new[] { cx, y1, 3.0f });
            list.Add(new[] { cx - 6f, y1, 3.6f });
            list.Add(new[] { cx + 6f, y1, 3.6f });

            // 3. Immediately beside head/shoulders
            float sideY = headTop + 1f;
            list.Add(new[] { p.X - half - 1.5f - p.LabelW, sideY, 2.5f });
            list.Add(new[] { p.X + half + 1.5f, sideY, 2.5f });
            float midY = (headTop + p.Y) * 0.5f - LabelHeight * 0.5f;
            list.Add(new[] { p.X - half - 1.5f - p.LabelW, midY, 3.5f });
            list.Add(new[] { p.X + half + 1.5f, midY, 3.5f });

            // 4. Directly below feet
            float b0 = p.Y + 1.5f;
            list.Add(new[] { cx, b0, 4.0f });
            list.Add(new[] { cx - 6f, b0, 4.8f });
            list.Add(new[] { cx + 6f, b0, 4.8f });

            if (p.Pose == MapPose.Sleep)
            {
                // Sleepers lie in front of the cabins, so below their feet on the snow/fence is cleanest.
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

        /// <summary>Scene-pixel box covered by a drawn person, matching adult and child scales.</summary>
        public static void BodyBox(MapPerson b, out float x0, out float y0, out float x1, out float y1)
        {
            float ps = ScaleFor(b);
            if (b.Pose == MapPose.Sleep)
            {
                x0 = b.X - 12f * ps;
                x1 = b.X + 8f * ps;
                y0 = b.Y - 7f * ps;
            }
            else
            {
                x0 = b.X - 6f * ps;
                x1 = b.X + 6f * ps;
                y0 = b.Y - 15.5f * ps;
            }
            y1 = b.Y + 0.5f;
        }


        /// <summary>Continuous fire glow radius in scene pixels, responding smoothly to warmth.</summary>
        public static float FireGlowRadius(int warmth)
        {
            if (warmth <= 0) return 0f;
            float t = warmth >= 100 ? 1f : warmth / 100f;
            return 8f + t * 28f;
        }

        /// <summary>Fire glow alpha boosted at night so the hearth illuminates the dark camp.</summary>
        public static float FireGlowAlpha(int warmth, float nightAmount)
        {
            if (warmth <= 0) return 0f;
            float t = warmth >= 100 ? 1f : warmth / 100f;
            float baseAlpha = 0.11f + 0.22f * t;
            float nightBoost = 1f + 0.65f * (nightAmount < 0f ? 0f : (nightAmount > 1f ? 1f : nightAmount));
            float res = baseAlpha * nightBoost;
            return res > 0.58f ? 0.58f : res;
        }

        /// <summary>Snowflake density tied to storm state, act escalation, and camp cold.</summary>
        public static int SnowFlakeCount(GameState state)
        {
            if (state == null) return 12;
            bool storm = state.TodayStorm ||
                         (state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Storm);
            if (storm) return 105;
            if (state.Act >= 3 || state.Warmth < 35) return 44;
            if (state.Act >= 2 || state.Warmth < 55) return 24;
            return 12;
        }

        public static float SnowWindDrift(GameState state)
        {
            if (state == null) return 5f;
            bool storm = state.TodayStorm ||
                         (state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Storm);
            if (storm) return 34f;
            if (state.Act >= 3 || state.Warmth < 35) return 14f;
            return 5f;
        }

        /// <summary>True when a survivor outdoors should puff visible cold breath.</summary>
        public static bool ShowColdBreath(int warmth, bool storm, float nightAmount, MapPose pose)
        {
            if (pose == MapPose.Sleep) return false;
            return warmth < 70 || storm || nightAmount > 0.25f;
        }

        /// <summary>
        /// End-of-day transition curve: dusk amber wash -> deep night (with glowing windows and stars)
        /// held while the Night Journal is open, then morning on dismissal.
        /// </summary>
        public static void ComputeNightCycle(float elapsed, float duration, bool holdingNight, out float duskWarmth, out float nightAmount)
        {
            if (holdingNight)
            {
                if (elapsed >= 0f && elapsed < duration * 0.45f)
                {
                    float u = elapsed / (duration * 0.45f);
                    duskWarmth = (float)System.Math.Sin(u * System.Math.PI);
                    nightAmount = u * 0.92f;
                }
                else
                {
                    duskWarmth = 0f;
                    nightAmount = 0.92f;
                }
                return;
            }

            if (elapsed < 0f || elapsed >= duration || duration <= 0f)
            {
                duskWarmth = 0f;
                nightAmount = 0f;
                return;
            }

            float p = elapsed / duration;
            if (p < 0.45f)
            {
                float u = p / 0.45f;
                duskWarmth = (float)System.Math.Sin(u * System.Math.PI);
                nightAmount = u * 0.85f;
            }
            else
            {
                float u = (p - 0.45f) / 0.55f;
                duskWarmth = 0f;
                nightAmount = (1f - u) * 0.85f;
            }
        }

        static string FirstName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }
    }
}
