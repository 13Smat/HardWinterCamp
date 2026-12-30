using System.Collections.Generic;
using HardWinterCamp.Simulation;
using UnityEngine;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Draws the camp scene: snow ground, cabins, stores, lookout, palisade, fire,
    /// and small animated people. Everything is painted in code.
    /// Scene coordinates are top-down pixels, 320 x 210, drawn at 2x.
    /// </summary>
    public sealed class CampSceneView
    {
        const int W = CampSceneLayout.SceneWidth;
        const int H = CampSceneLayout.SceneHeight;
        float Scale = 2f;
        const float PersonScale = CampSceneLayout.PersonScale;

        readonly Texture2D _pixel;
        Texture2D _ground;
        int _groundStage = -1;
        Texture2D _radialGlow;
        readonly Dictionary<string, Texture2D> _sprites = new Dictionary<string, Texture2D>();

        static readonly Color[] Coats =
        {
            new Color(0.86f, 0.52f, 0.20f),
            new Color(0.30f, 0.50f, 0.82f),
            new Color(0.36f, 0.66f, 0.36f),
            new Color(0.74f, 0.30f, 0.26f),
            new Color(0.62f, 0.42f, 0.76f),
            new Color(0.30f, 0.68f, 0.70f)
        };

        /// <summary>True while anyone is still walking or the dusk fade is running.</summary>
        public bool IsSettled { get; private set; } = true;

        public CampSceneView(Texture2D pixel)
        {
            _pixel = pixel;
        }

        public static Color CoatColor(int index)
        {
            return Coats[((index % Coats.Length) + Coats.Length) % Coats.Length];
        }

        sealed class Walker
        {
            public float X;
            public float Y;
            public float FromX;
            public float FromY;
            public float ToX;
            public float ToY;
            public float Start;
        }

        bool _anyWalking;
        readonly Dictionary<int, Walker> _walkers = new Dictionary<int, Walker>();
        GameState _walkerState;
        const float WalkSeconds = 0.9f;
        const float FireX = 160f;
        const float FireY = 124f;

        /// <summary>Moves a person from where they are toward their job spot. Starts at the fire on a new run.</summary>
        float Walk(GameState state, MapPerson p, float time, out float x, out float y, out bool walking)
        {
            if (_walkerState != state)
            {
                _walkers.Clear();
                _walkerState = state;
            }
            Walker w;
            if (!_walkers.TryGetValue(p.Id, out w))
            {
                w = new Walker { X = FireX, Y = FireY, FromX = FireX, FromY = FireY, ToX = p.X, ToY = p.Y, Start = time };
                _walkers[p.Id] = w;
            }
            else if (Mathf.Abs(w.ToX - p.X) > 0.5f || Mathf.Abs(w.ToY - p.Y) > 0.5f)
            {
                w.FromX = w.X;
                w.FromY = w.Y;
                w.ToX = p.X;
                w.ToY = p.Y;
                w.Start = time;
            }
            float t = Mathf.Clamp01((time - w.Start) / WalkSeconds);
            float eased = CampUiLayout.WalkProgress(time - w.Start, WalkSeconds);
            w.X = Mathf.Lerp(w.FromX, w.ToX, eased);
            w.Y = Mathf.Lerp(w.FromY, w.ToY, eased);
            x = w.X;
            y = w.Y;
            walking = t < 1f && (Mathf.Abs(w.ToX - w.FromX) > 0.5f || Mathf.Abs(w.ToY - w.FromY) > 0.5f);
            return t;
        }

        public void Draw(GameState state, float originX, float originY, float scale, float time, int hoverId, float duskWarmth, float nightAmount, bool transitioning)
        {
            Scale = scale;
            _anyWalking = false;
            EnsureGround(SeasonCalendar.VisualStage(state.Day));
            GUI.DrawTexture(new Rect(originX, originY, W * Scale, H * Scale), _ground);

            DrawStores(state, originX, originY);
            DrawCampUpgrades(state, originX, originY, time);
            DrawFire(state, originX, originY, time, nightAmount);
            DrawFamilyCabinSmoke(state, originX, originY, time);

            MapPlacement placement = CampSceneLayout.Place(state);
            for (int i = 0; i < placement.Graves.Count; i++)
            {
                MapGrave g = placement.Graves[i];
                DrawSprite("grave", originX, originY, g.X - 4, g.Y - 9);
            }

            bool strangers = state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Strangers;
            bool storyVisitor = state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Story && (state.PendingStoryId == "act1_elias" || state.PendingStoryId == "act2_nora");
            if (strangers)
            {
                DrawPerson(originX, originY, 152, 191, new Color(0.72f, 0.62f, 0.42f), MapPose.Idle, false, time, 0.2f);
                DrawPerson(originX, originY, 168, 191, new Color(0.58f, 0.50f, 0.66f), MapPose.Idle, false, time, 0.7f);
            }
            else if (storyVisitor)
            {
                Color visitorCoat = state.PendingStoryId == "act1_elias" ? new Color(0.32f, 0.48f, 0.62f) : new Color(0.56f, 0.42f, 0.34f);
                DrawPerson(originX, originY, 160, 191, visitorCoat, MapPose.Idle, state.PendingStoryId == "act2_nora", time, 0.4f);
            }

            // Draw people from back to front so nearer people overlap correctly.
            var drawn = new List<MapPerson>(placement.People);
            var posX = new Dictionary<int, float>();
            var posY = new Dictionary<int, float>();
            var moving = new Dictionary<int, bool>();
            for (int i = 0; i < drawn.Count; i++)
            {
                MapPerson p = drawn[i];
                float wx, wy;
                bool walking;
                Walk(state, p, time, out wx, out wy, out walking);
                if (p.Pose == MapPose.Scout && !walking)
                {
                    wx += Mathf.Sin(time * 1.6f + p.Id) * 3f;
                }
                posX[p.Id] = wx;
                posY[p.Id] = wy;
                moving[p.Id] = walking;
                if (walking) _anyWalking = true;
            }
            drawn.Sort((a, b) => posY[a.Id].CompareTo(posY[b.Id]));
            bool stormNow = state.TodayStorm || (state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Storm);
            ClothingTier clothingTier = CharacterArt.ClothingForDay(state.Day);
            for (int i = 0; i < drawn.Count; i++)
            {
                MapPerson p = drawn[i];
                Color coat = Coats[p.ColorIndex % Coats.Length];
                MapPose pose = moving[p.Id] ? MapPose.Idle : p.Pose;
                bool showBreath = CampSceneLayout.ShowColdBreath(state.Warmth, stormNow, nightAmount, pose) && clothingTier == ClothingTier.WinterHeavy;
                DrawPerson(originX, originY, posX[p.Id], posY[p.Id], coat, pose, p.Sick, time, p.Id * 0.37f, moving[p.Id], p.IsChild, showBreath, p.Character, clothingTier, p.Injured, p.Cold, p.Tired);
            }

            // Small names stay visible above each person so nobody has to discover hover.
            // Layout positions are for the job spot; shift them with anyone still walking.
            for (int i = 0; i < drawn.Count; i++)
            {
                MapPerson p = drawn[i];
                DrawNameTag(originX, originY, p, posX[p.Id] - p.X, posY[p.Id] - p.Y, p.Id == hoverId);
            }
            if (strangers)
            {
                DrawTag(new Rect(originX + 132 * Scale, originY + 159 * Scale, 56 * Scale, CampSceneLayout.LabelHeight * Scale), "TRAVELERS");
            }
            else if (storyVisitor)
            {
                string vname = state.PendingStoryId == "act1_elias" ? "ELIAS" : "NORA";
                DrawTag(new Rect(originX + 140 * Scale, originY + 159 * Scale, 40 * Scale, CampSceneLayout.LabelHeight * Scale), vname);
            }

            DrawSnowfall(state, originX, originY, time, stormNow);

            IsSettled = !_anyWalking && !transitioning;

            if (duskWarmth > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.68f, 0.30f, 0.14f, 0.24f * duskWarmth);
                GUI.DrawTexture(new Rect(originX, originY, W * Scale, H * Scale), _pixel);
                GUI.color = prev;
            }

            if (nightAmount > 0.01f)
            {
                DrawNightOverlay(state, originX, originY, time, nightAmount);
            }
        }

        void DrawNameTag(float ox, float oy, MapPerson p, float dx, float dy, bool highlight)
        {
            Rect r = new Rect(ox + (p.LabelX + dx) * Scale, oy + (p.LabelY + dy) * Scale, p.LabelW * Scale, CampSceneLayout.LabelHeight * Scale);
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.80f);
            GUI.DrawTexture(r, _pixel);
            if (highlight)
            {
                GUI.color = new Color(0.96f, 0.72f, 0.30f, 0.95f);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 2, r.width, 2), _pixel);
            }
            if (p.Sick)
            {
                GUI.color = new Color(0.90f, 0.35f, 0.28f);
                GUI.DrawTexture(new Rect(r.x, r.y, 3, r.height), _pixel);
            }
            GUI.color = Color.white;
            TextAnchor align = GUI.skin.label.alignment;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = Mathf.Max(10, Mathf.RoundToInt(6f * Scale));
            GUI.Label(r, p.Name);
            GUI.skin.label.fontSize = size;
            GUI.skin.label.alignment = align;
            GUI.color = prev;
        }

        void DrawTag(Rect r, string text)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.78f);
            GUI.DrawTexture(r, _pixel);
            GUI.color = new Color(0.95f, 0.90f, 0.75f);
            TextAnchor align = GUI.skin.label.alignment;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = Mathf.Max(9, Mathf.RoundToInt(5.5f * Scale));
            GUI.Label(r, text);
            GUI.skin.label.fontSize = size;
            GUI.skin.label.alignment = align;
            GUI.color = prev;
        }

        void DrawSprite(string key, float ox, float oy, float sx, float sy)
        {
            Texture2D tex = _sprites[key];
            GUI.DrawTexture(new Rect(ox + sx * Scale, oy + sy * Scale, tex.width * Scale, tex.height * Scale), tex);
        }

        void DrawCampUpgrades(GameState state, float ox, float oy, float time)
        {
            if (state.HasBuilding(BuildingId.InsulatedCabin))
            {
                RectAt(ox, oy, 70, 149, 44, 3, new Color(0.74f, 0.56f, 0.34f));
                RectAt(ox, oy, 206, 149, 44, 3, new Color(0.74f, 0.56f, 0.34f));
            }
            if (state.HasBuilding(BuildingId.Smokehouse))
            {
                RectAt(ox, oy, 236, 134, 24, 3, new Color(0.54f, 0.56f, 0.60f));
                float drift = Mathf.Sin(time * 1.8f) * 2f;
                RectAt(ox, oy, 247 + drift, 111 - ((time * 5f) % 8f), 3, 3, new Color(0.84f, 0.86f, 0.90f, 0.48f));
            }
            if (state.HasBuilding(BuildingId.TrapLine))
            {
                Color stake = new Color(0.56f, 0.39f, 0.22f);
                RectAt(ox, oy, 256, 82, 2, 7, stake);
                RectAt(ox, oy, 266, 86, 2, 7, stake);
                RectAt(ox, oy, 276, 83, 2, 7, stake);
                RectAt(ox, oy, 257, 84, 20, 1, new Color(0.76f, 0.72f, 0.62f, 0.8f));
            }
            if (state.HasBuilding(BuildingId.WellAndBarrel))
            {
                RectAt(ox, oy, 118, 140, 12, 8, new Color(0.52f, 0.55f, 0.60f));
                RectAt(ox, oy, 120, 141, 8, 4, new Color(0.24f, 0.42f, 0.58f));
                RectAt(ox, oy, 118, 134, 1, 7, new Color(0.48f, 0.32f, 0.18f));
                RectAt(ox, oy, 129, 134, 1, 7, new Color(0.48f, 0.32f, 0.18f));
                RectAt(ox, oy, 117, 132, 14, 3, new Color(0.54f, 0.36f, 0.20f));
                RectAt(ox, oy, 133, 142, 6, 7, new Color(0.46f, 0.30f, 0.16f));
                RectAt(ox, oy, 133, 144, 6, 1, new Color(0.32f, 0.34f, 0.38f));
            }
            if (state.HasBuilding(BuildingId.Workshop))
            {
                RectAt(ox, oy, 42, 128, 22, 14, new Color(0.48f, 0.33f, 0.20f));
                RectAt(ox, oy, 40, 125, 26, 4, new Color(0.36f, 0.26f, 0.18f));
                RectAt(ox, oy, 45, 134, 16, 4, new Color(0.68f, 0.52f, 0.32f));
                RectAt(ox, oy, 58, 131, 4, 3, new Color(0.75f, 0.78f, 0.82f));
            }
            if (state.HasBuilding(BuildingId.GardenPlot))
            {
                RectAt(ox, oy, 194, 130, 28, 16, new Color(0.32f, 0.23f, 0.15f));
                RectAt(ox, oy, 193, 129, 30, 1, new Color(0.56f, 0.40f, 0.24f));
                RectAt(ox, oy, 193, 146, 30, 1, new Color(0.56f, 0.40f, 0.24f));
                Color sprout = state.Season == Season.Winter
                    ? new Color(0.52f, 0.56f, 0.50f)
                    : (state.Season == Season.Autumn
                        ? (state.Day <= 85 ? new Color(0.88f, 0.56f, 0.18f) : new Color(0.64f, 0.68f, 0.72f))
                        : new Color(0.36f, 0.74f, 0.30f));
                for (int r = 0; r < 3; r++)
                {
                    for (int c = 0; c < 5; c++)
                    {
                        RectAt(ox, oy, 197 + c * 5, 132 + r * 5, 2, 2, sprout);
                    }
                }
            }
            if (state.HasBuilding(BuildingId.FishingWeir))
            {
                // Stepped creek channel with rocky bank & V-shaped cedar weir stakes beside east clearing
                Color bank = new Color(0.46f, 0.44f, 0.40f, 0.92f);
                RectAt(ox, oy, 260, 91, 30, 13, bank);
                Color creekDeep = new Color(0.16f, 0.40f, 0.58f, 0.96f);
                Color creekMid = new Color(0.24f, 0.54f, 0.74f, 0.94f);
                RectAt(ox, oy, 261, 93, 28, 9, creekDeep);
                RectAt(ox, oy, 263, 94, 24, 6, creekMid);
                float glint = Mathf.Sin(time * 3.5f) * 0.28f + 0.72f;
                float rippleX = 264 + ((time * 5f) % 16f);
                RectAt(ox, oy, rippleX, 96, 6, 1, new Color(0.80f, 0.94f, 1f, 0.72f * glint));
                RectAt(ox, oy, 272, 99, 7, 1, new Color(0.76f, 0.90f, 0.98f, 0.52f * glint));
                Color weirWood = new Color(0.48f, 0.32f, 0.18f);
                Color weirHi = new Color(0.66f, 0.49f, 0.30f);
                // V-shaped funnel of stakes guiding fish toward the trap basket
                RectAt(ox, oy, 265, 92, 2, 10, weirWood);
                RectAt(ox, oy, 271, 95, 2, 8, weirWood);
                RectAt(ox, oy, 277, 95, 2, 8, weirWood);
                RectAt(ox, oy, 283, 92, 2, 10, weirWood);
                RectAt(ox, oy, 266, 94, 6, 1, weirHi);
                RectAt(ox, oy, 278, 94, 6, 1, weirHi);
                RectAt(ox, oy, 271, 98, 8, 3, new Color(0.60f, 0.46f, 0.26f)); // woven trap basket
            }
            if (state.HasBuilding(BuildingId.ShadeCanopy))
            {
                // Pitched canvas sun-canopy, cedar posts, guy-lines & hooped water cistern
                RectAt(ox, oy, 132, 126, 26, 10, new Color(0.08f, 0.10f, 0.12f, 0.34f)); // cool shade shadow
                Color post = new Color(0.46f, 0.31f, 0.17f);
                RectAt(ox, oy, 135, 117, 2, 15, post);
                RectAt(ox, oy, 153, 117, 2, 15, post);
                // Guy ropes
                RectAt(ox, oy, 132, 122, 3, 1, new Color(0.68f, 0.62f, 0.50f, 0.75f));
                RectAt(ox, oy, 155, 122, 3, 1, new Color(0.68f, 0.62f, 0.50f, 0.75f));
                // Pitched canvas tarp with highlight ridge and shaded eaves
                RectAt(ox, oy, 132, 115, 26, 6, new Color(0.84f, 0.78f, 0.64f));
                RectAt(ox, oy, 134, 114, 22, 2, new Color(0.95f, 0.90f, 0.78f));
                RectAt(ox, oy, 132, 120, 26, 1, new Color(0.66f, 0.59f, 0.46f));
                // Hooped cedar water cistern with blue water sheen
                RectAt(ox, oy, 141, 125, 8, 7, new Color(0.48f, 0.33f, 0.20f));
                RectAt(ox, oy, 141, 127, 8, 1, new Color(0.30f, 0.32f, 0.36f));
                RectAt(ox, oy, 141, 130, 8, 1, new Color(0.30f, 0.32f, 0.36f));
                RectAt(ox, oy, 142, 125, 6, 2, new Color(0.28f, 0.58f, 0.78f));
            }
            if (state.HasBuilding(BuildingId.RootCellar))
            {
                // Timber-cribbed hillside root cellar & larder mound beside the smokehouse
                Color mound = state.Day >= 86 ? new Color(0.46f, 0.44f, 0.38f) : new Color(0.44f, 0.36f, 0.24f);
                RectAt(ox, oy, 211, 109, 22, 11, mound);
                RectAt(ox, oy, 213, 107, 18, 3, state.Day >= 86 ? new Color(0.76f, 0.80f, 0.86f) : new Color(0.56f, 0.46f, 0.26f));
                // Cedar frame & slanted bulkhead door
                RectAt(ox, oy, 215, 112, 14, 9, new Color(0.34f, 0.23f, 0.14f));
                RectAt(ox, oy, 217, 113, 10, 7, new Color(0.52f, 0.37f, 0.22f));
                RectAt(ox, oy, 221, 113, 1, 7, new Color(0.30f, 0.20f, 0.12f)); // plank seam
                RectAt(ox, oy, 224, 116, 2, 1, new Color(0.76f, 0.78f, 0.82f)); // iron latch
                RectAt(ox, oy, 215, 120, 14, 2, new Color(0.52f, 0.54f, 0.56f)); // stone threshold
            }
            BuildingDef active = BuildingCatalog.ActiveProject(state);
            if (active != null)
            {
                float sx = active.MapX - 10f;
                float sy = active.MapY - 8f;
                Color pole = new Color(0.84f, 0.68f, 0.36f, 0.92f);
                RectAt(ox, oy, sx, sy, 2, 14, pole);
                RectAt(ox, oy, sx + 18, sy, 2, 14, pole);
                RectAt(ox, oy, sx, sy + 4, 20, 2, pole);
                RectAt(ox, oy, sx, sy + 10, 20, 2, pole);
            }
        }

        void DrawStores(GameState state, float ox, float oy)
        {
            int wood = CampSceneLayout.WoodpileBucket(state.Wood);
            int food = CampSceneLayout.FoodStoreBucket(state.Food);
            // Woodpile sits left of the pines' clearing.
            float wx = 14;
            float wy = 140;
            if (wood == 0)
            {
                RectAt(ox, oy, wx, wy + 6, 26, 1, new Color(0.55f, 0.60f, 0.66f));
            }
            for (int row = 0; row < wood; row++)
            {
                int logs = 5 - row;
                for (int i = 0; i < logs; i++)
                {
                    float lx = wx + row * 2 + i * 5;
                    float ly = wy + 6 - row * 3;
                    RectAt(ox, oy, lx, ly, 4, 3, new Color(0.46f, 0.30f, 0.16f));
                    RectAt(ox, oy, lx + 3, ly, 1, 3, new Color(0.78f, 0.62f, 0.40f));
                }
            }

            // Food store: crates beside the smokehouse, stacked by stock.
            float fx = 262;
            float fy = 142;
            for (int i = 0; i < food; i++)
            {
                float cx = fx + (i % 2) * 9;
                float cy = fy + 4 - (i / 2) * 6 - (i % 2 == 0 ? 0 : 0);
                if (i >= 2) cy = fy - 2;
                RectAt(ox, oy, cx, cy, 8, 6, new Color(0.62f, 0.46f, 0.26f));
                RectAt(ox, oy, cx, cy + 2, 8, 1, new Color(0.40f, 0.28f, 0.14f));
                RectAt(ox, oy, cx + 3, cy + 1, 2, 2, new Color(0.72f, 0.24f, 0.18f));
            }
            if (food == 0)
            {
                RectAt(ox, oy, fx, fy + 9, 17, 1, new Color(0.55f, 0.60f, 0.66f));
            }
        }

        void DrawFamilyCabinSmoke(GameState state, float ox, float oy, float time)
        {
            // Warm porch lantern by the Mercers' cabin door (left cabin at 70, 150)
            if (state.Warmth > 0 && state.LivingFamilyCount() > 0)
            {
                float pulse = 0.78f + 0.18f * Mathf.Sin(time * 3.2f);
                DrawRadialGlow(ox, oy, 86f, 172f, 7f, 6f, new Color(1f, 0.74f, 0.28f, 0.26f * pulse));
                RectAt(ox, oy, 85, 171, 2, 2, new Color(1f, 0.86f, 0.42f, pulse));
                // Gentle chimney smoke puffs rising from (102, 148)
                for (int i = 0; i < 3; i++)
                {
                    float phase = (time * 0.45f + i * 0.33f) % 1f;
                    float sx = 101 + phase * 6f + Mathf.Sin(time * 2f + i) * 1.2f;
                    float sy = 146 - phase * 14f;
                    float alpha = (1f - phase) * 0.55f;
                    float sz = 2f + phase * 2.5f;
                    RectAt(ox, oy, sx, sy, sz, sz * 0.8f, new Color(0.86f, 0.89f, 0.94f, alpha));
                }
            }
        }

        void DrawFire(GameState state, float ox, float oy, float time, float nightAmount)
        {
            int bucket = CampSceneLayout.FireBucket(state.Warmth);
            float cx = 160;
            float cy = 106;
            float flicker = Mathf.Sin(time * 9f) * 0.5f + Mathf.Sin(time * 5.3f) * 0.5f;
            float baseRadius = CampSceneLayout.FireGlowRadius(state.Warmth);
            float radius = baseRadius > 0f ? baseRadius + flicker * 1.4f : 0f;
            float glowAlpha = CampSceneLayout.FireGlowAlpha(state.Warmth, nightAmount);
            Color glow = bucket == 0
                ? new Color(0.45f, 0.62f, 0.88f, glowAlpha)
                : new Color(1f, 0.60f, 0.20f, glowAlpha);
            if (radius > 0.5f)
            {
                float outerR = radius * 1.35f;
                DrawRadialGlow(ox, oy, cx, cy, outerR, outerR * 0.76f, new Color(glow.r, glow.g, glow.b, Mathf.Min(0.85f, glow.a * 1.5f)));
                Color core = bucket == 0
                    ? new Color(0.65f, 0.80f, 1f, Mathf.Min(0.70f, glow.a * 1.2f))
                    : new Color(1f, 0.84f, 0.42f, Mathf.Min(0.75f, glow.a * 1.3f));
                DrawRadialGlow(ox, oy, cx, cy, radius * 0.58f, radius * 0.46f, core);
            }

            // Logs
            RectAt(ox, oy, cx - 7, cy + 3, 14, 2, new Color(0.30f, 0.18f, 0.10f));
            RectAt(ox, oy, cx - 5, cy + 5, 10, 2, new Color(0.38f, 0.22f, 0.12f));
            int flameH = 3 + bucket * 2 + (flicker > 0 ? 1 : 0);
            Color outer = bucket == 0 ? new Color(0.55f, 0.68f, 0.88f) : new Color(0.95f, 0.42f, 0.12f);
            Color inner = bucket == 0 ? new Color(0.80f, 0.88f, 0.98f) : new Color(1f, 0.84f, 0.36f);
            RectAt(ox, oy, cx - 3, cy + 3 - flameH, 6, flameH, outer);
            RectAt(ox, oy, cx - 1, cy + 3 - flameH + 2, 3, Mathf.Max(1, flameH - 2), inner);
            if (bucket >= 2)
            {
                RectAt(ox, oy, cx - 1 + flicker, cy - flameH - 2, 1, 2, new Color(1f, 0.70f, 0.30f, 0.8f));
            }
        }

        void DrawSnowfall(GameState state, float ox, float oy, float time, bool storm)
        {
            if (state.Season == Season.Summer)
            {
                bool smoky = SeasonCalendar.IsWildfireSmokeDay(state);
                Color prevS = GUI.color;
                if (smoky)
                {
                    // Distinct amber-ochre wildfire haze: thicker along the upper ridge & sky, softer over the clearing
                    float baseAlpha = storm ? 0.30f : 0.22f;
                    GUI.color = new Color(0.74f, 0.44f, 0.18f, baseAlpha);
                    GUI.DrawTexture(new Rect(ox, oy, W * Scale, H * Scale), _pixel);
                    GUI.color = new Color(0.84f, 0.50f, 0.20f, storm ? 0.28f : 0.20f);
                    GUI.DrawTexture(new Rect(ox, oy, W * Scale, 52f * Scale), _pixel);
                    // Slow drifting horizontal smoke bands
                    for (int b = 0; b < 4; b++)
                    {
                        float bx = ((b * 96 + time * (8f + b * 2f)) % (W + 120) + (W + 120)) % (W + 120) - 90f;
                        float by = 18f + b * 36f + Mathf.Sin(time * 0.4f + b) * 3f;
                        GUI.color = new Color(0.56f, 0.40f, 0.26f, storm ? 0.22f : 0.15f);
                        GUI.DrawTexture(new Rect(ox + bx * Scale, oy + by * Scale, 110f * Scale, (14f + b * 3f) * Scale), _pixel);
                    }
                }
                int moteCount = smoky ? 56 : 16;
                for (int i = 0; i < moteCount; i++)
                {
                    float speed = smoky ? (12f + (i % 4) * 4f) : 6f;
                    float x = ((i * 59 + time * (smoky ? 22f : 7f) + Mathf.Sin(time * 0.9f + i) * 5f) % W + W) % W;
                    float y = ((i * 37 + time * speed) % H + H) % H;
                    if (smoky)
                    {
                        bool ember = (i % 9 == 0);
                        GUI.color = ember
                            ? new Color(0.98f, 0.58f, 0.22f, 0.58f)
                            : ((i % 2 == 0) ? new Color(0.88f, 0.82f, 0.74f, 0.52f) : new Color(0.32f, 0.28f, 0.26f, 0.48f));
                        float sz = (ember ? 2.0f : 1.8f) * Scale * 0.55f;
                        GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, sz, sz), _pixel);
                    }
                    else
                    {
                        GUI.color = new Color(1f, 0.94f, 0.68f, 0.26f);
                        GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, 1.5f * Scale * 0.5f, 1.5f * Scale * 0.5f), _pixel);
                    }
                }
                GUI.color = prevS;
                return;
            }
            if (state.Season == Season.Autumn)
            {
                Color prevA = GUI.color;
                bool lateFrost = state.Day >= 86;
                if (storm)
                {
                    GUI.color = lateFrost
                        ? new Color(0.66f, 0.74f, 0.86f, 0.22f)
                        : new Color(0.46f, 0.44f, 0.48f, 0.18f);
                    GUI.DrawTexture(new Rect(ox, oy, W * Scale, H * Scale), _pixel);
                }
                int countA = storm ? 46 : 24;
                for (int i = 0; i < countA; i++)
                {
                    float speed = (storm ? 28f : 14f) + (i % 4) * 5f;
                    float x = ((i * 53 + time * (storm ? 24f : 11f) + Mathf.Sin(time * 1.6f + i) * 7f) % W + W) % W;
                    float y = ((i * 31 + time * speed) % H + H) % H;
                    if (lateFrost && (i % 2 == 0))
                    {
                        GUI.color = new Color(0.92f, 0.95f, 1f, storm ? 0.72f : 0.48f);
                        GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, 1.6f * Scale * 0.55f, 1.6f * Scale * 0.55f), _pixel);
                    }
                    else
                    {
                        Color leaf = (i % 3 == 0)
                            ? new Color(0.86f, 0.54f, 0.18f, 0.75f)
                            : ((i % 3 == 1) ? new Color(0.76f, 0.30f, 0.16f, 0.72f) : new Color(0.90f, 0.74f, 0.24f, 0.70f));
                        GUI.color = leaf;
                        GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, 2.2f * Scale * 0.55f, 1.4f * Scale * 0.55f), _pixel);
                    }
                }
                GUI.color = prevA;
                return;
            }
            if (state.Season == Season.Spring)
            {
                int dropCount = storm ? 70 : 12;
                Color prevR = GUI.color;
                if (storm)
                {
                    GUI.color = new Color(0.38f, 0.46f, 0.56f, 0.20f);
                    GUI.DrawTexture(new Rect(ox, oy, W * Scale, H * Scale), _pixel);
                }
                for (int i = 0; i < dropCount; i++)
                {
                    float speed = (storm ? 110f : 55f) + (i % 4) * 18f;
                    float x = ((i * 47 + time * (storm ? 26f : 8f)) % W + W) % W;
                    float y = (i * 31 + time * speed) % H;
                    float alpha = storm ? 0.55f : 0.22f;
                    GUI.color = new Color(0.70f, 0.80f, 0.90f, alpha);
                    GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, 1.2f * Scale * 0.5f, (storm ? 7f : 4f) * Scale * 0.5f), _pixel);
                }
                GUI.color = prevR;
                return;
            }
            int count = CampSceneLayout.SnowFlakeCount(state);
            float drift = CampSceneLayout.SnowWindDrift(state);
            Color prev = GUI.color;
            if (storm)
            {
                GUI.color = new Color(0.70f, 0.78f, 0.92f, 0.22f);
                GUI.DrawTexture(new Rect(ox, oy, W * Scale, H * Scale), _pixel);
            }
            for (int i = 0; i < count; i++)
            {
                float speed = (storm ? 42f : 14f) + (i % 5) * (storm ? 12f : 4f);
                float sway = storm ? 0f : Mathf.Sin(time * 1.4f + i * 0.7f) * 3f;
                float x = ((i * 53 + time * drift + sway) % W + W) % W;
                float y = (i * 29 + time * speed) % H;
                float alpha = storm ? 0.86f : (0.50f + (i % 3) * 0.14f);
                GUI.color = new Color(0.96f, 0.98f, 1f, alpha);
                float fw = storm ? 2f : (i % 3 == 0 ? 2f : 1.5f);
                float fh = storm ? 4f : fw;
                GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, fw * (Scale * 0.55f), fh * (Scale * 0.55f)), _pixel);
                if (storm)
                {
                    GUI.color = new Color(0.90f, 0.94f, 1f, 0.35f);
                    GUI.DrawTexture(new Rect(ox + (x + 2) * Scale, oy + (y - 2) * Scale, 6, 1), _pixel);
                }
            }
            GUI.color = prev;
        }

        static readonly int[,] StarCoords =
        {
            { 10, 4 }, { 28, 12 }, { 46, 5 }, { 64, 9 }, { 86, 3 }, { 104, 14 },
            { 120, 6 }, { 134, 17 }, { 178, 5 }, { 194, 13 }, { 212, 4 }, { 228, 10 },
            { 246, 6 }, { 268, 3 }, { 286, 11 }, { 306, 5 }, { 18, 22 }, { 56, 20 },
            { 96, 23 }, { 138, 24 }, { 186, 22 }, { 236, 23 }, { 294, 21 }, { 312, 16 }
        };

        void EnsureRadialGlow()
        {
            if (_radialGlow != null) return;
            const int sz = 64;
            var t = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d >= 1f ? 0f : Mathf.Pow(1f - d, 2.2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            t.Apply();
            _radialGlow = t;
        }

        void DrawRadialGlow(float ox, float oy, float cx, float cy, float rx, float ry, Color c)
        {
            if (c.a <= 0.004f || rx <= 0.1f || ry <= 0.1f) return;
            EnsureRadialGlow();
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(
                new Rect(ox + (cx - rx) * Scale, oy + (cy - ry) * Scale, rx * 2f * Scale, ry * 2f * Scale),
                _radialGlow);
            GUI.color = prev;
        }

        void DrawNightOverlay(GameState state, float ox, float oy, float time, float nightAmount)
        {
            Color prev = GUI.color;
            // Deep, moody midnight-indigo wash so firelight and lanterns stand out
            GUI.color = new Color(0.02f, 0.04f, 0.12f, 0.80f * nightAmount);
            GUI.DrawTexture(new Rect(ox, oy, W * Scale, H * Scale), _pixel);
            // Deeper sky band above the ridge for stars
            GUI.color = new Color(0.01f, 0.02f, 0.08f, 0.35f * nightAmount);
            GUI.DrawTexture(new Rect(ox, oy, W * Scale, 30f * Scale), _pixel);

            // Twinkling stars along the ridge sky band
            for (int i = 0; i < StarCoords.GetLength(0); i++)
            {
                float twinkle = 0.55f + 0.45f * Mathf.Sin(time * (1.8f + (i % 4) * 0.6f) + i * 1.7f);
                float a = nightAmount * twinkle * 0.95f;
                GUI.color = (i % 5 == 0) ? new Color(1f, 0.94f, 0.78f, a) : new Color(0.86f, 0.92f, 1f, a);
                float sz = (i % 6 == 0) ? 1.5f : 1.0f;
                GUI.DrawTexture(new Rect(ox + StarCoords[i, 0] * Scale, oy + StarCoords[i, 1] * Scale, sz * Scale, sz * Scale), _pixel);
            }

            // Glowing cabin windows & lanterns punching softly through the winter night
            if (state.Warmth > 0 && state.LivingCount() > 0)
            {
                float pulse = 0.88f + 0.12f * Mathf.Sin(time * 2.8f);
                // Left cabin (Mercers)
                if (state.LivingFamilyCount() > 0)
                {
                    DrawWindowGlow(ox, oy, 75, 168, nightAmount * pulse);
                    DrawWindowGlow(ox, oy, 98, 168, nightAmount * pulse);
                    // Porch lantern soft radial halo
                    DrawRadialGlow(ox, oy, 86f, 172f, 14f, 11f, new Color(1f, 0.72f, 0.24f, 0.46f * nightAmount * pulse));
                    RectAt(ox, oy, 85, 171, 2, 2, new Color(1f, 0.95f, 0.66f, nightAmount));
                }
                // Right cabin (warm if joiners live there or hearth is steady)
                if (state.LivingCount() > 3 || state.Warmth >= 30)
                {
                    float rightStrength = state.LivingCount() > 3 ? 1f : 0.60f;
                    DrawWindowGlow(ox, oy, 211, 168, nightAmount * pulse * rightStrength);
                    DrawWindowGlow(ox, oy, 234, 168, nightAmount * pulse * rightStrength);
                }
                // Lookout lantern soft radial halo
                DrawRadialGlow(ox, oy, 160f, 14f, 16f, 12f, new Color(1f, 0.76f, 0.28f, 0.44f * nightAmount * pulse));
                RectAt(ox, oy, 159, 13, 2, 2, new Color(1f, 0.96f, 0.68f, nightAmount));

                // Subtle warm lamp inside sick tent if anyone is sick
                bool anySick = false;
                for (int i = 0; i < state.Survivors.Count; i++)
                {
                    if (state.Survivors[i].Alive && state.Survivors[i].Sick) { anySick = true; break; }
                }
                if (anySick)
                {
                    DrawRadialGlow(ox, oy, 160f, 168f, 14f, 10f, new Color(1f, 0.78f, 0.44f, 0.34f * nightAmount * pulse));
                }
            }

            // Warm radial hearth glow punching through night darkness
            float r = CampSceneLayout.FireGlowRadius(state.Warmth);
            if (r > 1f)
            {
                float flicker = Mathf.Sin(time * 8f) * 1.4f + Mathf.Sin(time * 4.7f) * 0.8f;
                float rr = (r + flicker) * 1.55f;
                Color outer = state.Warmth < Rules.ColdThreshold
                    ? new Color(0.50f, 0.68f, 0.95f, 0.42f * nightAmount)
                    : new Color(1f, 0.56f, 0.16f, 0.62f * nightAmount);
                Color mid = state.Warmth < Rules.ColdThreshold
                    ? new Color(0.70f, 0.84f, 1f, 0.35f * nightAmount)
                    : new Color(1f, 0.78f, 0.32f, 0.52f * nightAmount);
                Color core = new Color(1f, 0.94f, 0.68f, 0.44f * nightAmount);
                DrawRadialGlow(ox, oy, 160f, 106f, rr, rr * 0.78f, outer);
                DrawRadialGlow(ox, oy, 160f, 106f, rr * 0.52f, rr * 0.42f, mid);
                DrawRadialGlow(ox, oy, 160f, 105f, rr * 0.22f, rr * 0.18f, core);
            }

            GUI.color = prev;
        }

        void DrawWindowGlow(float ox, float oy, float wx, float wy, float strength)
        {
            // Soft amber radial spill around window and onto the snow below
            DrawRadialGlow(ox, oy, wx + 3.5f, wy + 4.5f, 16f, 13f, new Color(1f, 0.64f, 0.18f, 0.48f * strength));
            DrawRadialGlow(ox, oy, wx + 3.5f, wy + 9.5f, 10f, 6f, new Color(1f, 0.78f, 0.34f, 0.34f * strength));
            // Lit window panes
            RectAt(ox, oy, wx, wy, 7, 6, new Color(1f, 0.90f, 0.52f, 0.95f * strength));
            RectAt(ox, oy, wx + 3, wy, 1, 6, new Color(0.42f, 0.26f, 0.14f, 0.85f * strength));
        }

        void DrawPerson(
            float ox, float oy, float x, float feetY, Color coat, MapPose pose, bool sick,
            float time, float phase, bool walking = false, bool isChild = false, bool showBreath = false,
            CharacterKind character = CharacterKind.Other, ClothingTier clothing = ClothingTier.WinterHeavy,
            bool injured = false, bool cold = false, bool tired = false)
        {
            float ps = isChild ? PersonScale * 0.72f : PersonScale;
            float t = time * 4f + phase * 6f;
            float bob = 0f;
            if (pose == MapPose.Idle) bob = Mathf.Sin(time * (tired ? 1.1f : 2f) + phase) > 0.3f ? -1 : 0;
            if (walking) bob = Mathf.Sin(t * 1.5f) > 0f ? -1 : 0;
            float shiverX = cold && pose != MapPose.Sleep ? Mathf.Sin(time * 28f + phase * 7f) * 0.35f * ps : 0f;
            float slouch = tired && pose != MapPose.Sleep ? 0.6f : 0f;
            float px = x + shiverX;
            float top = feetY - 15 + bob + slouch;

            Color skin = sick ? new Color(0.78f, 0.80f, 0.66f)
                : (cold ? new Color(0.86f, 0.78f, 0.74f) : new Color(0.93f, 0.76f, 0.60f));
            Color dark = new Color(0.16f, 0.12f, 0.10f);
            Color pants = clothing == ClothingTier.SummerLight
                ? new Color(0.32f, 0.36f, 0.44f)
                : new Color(0.20f, 0.21f, 0.27f);
            Color hair = character == CharacterKind.Elias ? new Color(0.78f, 0.81f, 0.86f)
                : (character == CharacterKind.Clara ? new Color(0.48f, 0.27f, 0.16f)
                : (character == CharacterKind.Nora ? new Color(0.16f, 0.13f, 0.15f)
                : (character == CharacterKind.Milo ? new Color(0.42f, 0.26f, 0.15f) : new Color(0.26f, 0.17f, 0.11f))));

            // Season-aware torso clothing color
            Color torso = coat;
            if (clothing == ClothingTier.SummerLight)
            {
                torso = character == CharacterKind.David ? new Color(0.68f, 0.34f, 0.24f)
                    : (character == CharacterKind.Clara ? new Color(0.86f, 0.82f, 0.74f)
                    : (character == CharacterKind.Milo ? new Color(0.52f, 0.64f, 0.42f)
                    : (character == CharacterKind.Elias ? new Color(0.74f, 0.68f, 0.54f)
                    : (character == CharacterKind.Nora ? new Color(0.54f, 0.50f, 0.66f) : Color.Lerp(coat, Color.white, 0.22f)))));
            }
            else if (clothing == ClothingTier.Layered)
            {
                torso = Color.Lerp(coat, new Color(0.45f, 0.42f, 0.38f), 0.18f);
            }

            if (pose == MapPose.Sleep)
            {
                // Lying beside the cabin door, wrapped in a blanket.
                RectAt(ox, oy, x + ((x - 8) - x) * ps, feetY + ((feetY - 5) - feetY) * ps, 16 * ps, 5 * ps, coat);
                RectAt(ox, oy, x + ((x - 12) - x) * ps, feetY + ((feetY - 6) - feetY) * ps, 5 * ps, 5 * ps, skin);
                RectAt(ox, oy, x + ((x - 12) - x) * ps, feetY + ((feetY - 7) - feetY) * ps, 5 * ps, 2 * ps, hair);
                RectAt(ox, oy, x + ((x - 6) - x) * ps, feetY + ((feetY - 6) - feetY) * ps, 13 * ps, 2 * ps, new Color(Mathf.Min(1f, coat.r + 0.15f), Mathf.Min(1f, coat.g + 0.15f), Mathf.Min(1f, coat.b + 0.15f)));
                return;
            }

            // Ground shadow
            RectAt(ox, oy, px - 4 * ps, feetY - 1 * ps, 8 * ps, 1.2f * ps, new Color(0.18f, 0.22f, 0.28f, 0.45f));

            // Legs & boots
            float step = (pose == MapPose.Scout || walking) ? (Mathf.Sin(t * 1.5f) > 0 ? 1 : 0) : 0;
            RectAt(ox, oy, px - 3 * ps, feetY + ((top + 11) - feetY) * ps, 2 * ps, (4 - step) * ps, pants);
            RectAt(ox, oy, px + 1 * ps, feetY + ((top + 11) - feetY) * ps, 2 * ps, (4 - (1 - step)) * ps, pants);

            // Distinct silhouette torso width (David broader, Clara/Nora sleeker)
            float torsoW = character == CharacterKind.David ? 9f : (character == CharacterKind.Clara ? 7.5f : 8f);
            float halfW = torsoW * 0.5f;
            RectAt(ox, oy, px - halfW * ps, feetY + ((top + 5) - feetY) * ps, torsoW * ps, 6 * ps, torso);
            RectAt(ox, oy, px - halfW * ps, feetY + ((top + 9.5f) - feetY) * ps, torsoW * ps, 1.2f * ps, Color.Lerp(torso, Color.black, 0.28f));

            // Seasonal outfit cues on torso
            if (clothing == ClothingTier.WinterHeavy)
            {
                Color scarf = character == CharacterKind.Clara ? new Color(0.90f, 0.85f, 0.74f)
                    : (character == CharacterKind.David ? new Color(0.68f, 0.22f, 0.18f)
                    : (character == CharacterKind.Elias ? new Color(0.82f, 0.80f, 0.74f)
                    : (character == CharacterKind.Nora ? new Color(0.46f, 0.32f, 0.52f) : new Color(0.84f, 0.66f, 0.30f))));
                RectAt(ox, oy, px - 3.5f * ps, feetY + ((top + 4.8f) - feetY) * ps, 7 * ps, 1.3f * ps, scarf);
            }
            else if (clothing == ClothingTier.SummerLight)
            {
                // Rolled-sleeve bare forearms
                RectAt(ox, oy, px - (halfW + 0.8f) * ps, feetY + ((top + 7.5f) - feetY) * ps, 1.1f * ps, 2.2f * ps, skin);
                RectAt(ox, oy, px + (halfW - 0.3f) * ps, feetY + ((top + 7.5f) - feetY) * ps, 1.1f * ps, 2.2f * ps, skin);
                if (character == CharacterKind.David)
                {
                    // Suspenders
                    RectAt(ox, oy, px - 2.2f * ps, feetY + ((top + 5) - feetY) * ps, 0.8f * ps, 5 * ps, new Color(0.30f, 0.18f, 0.10f));
                    RectAt(ox, oy, px + 1.4f * ps, feetY + ((top + 5) - feetY) * ps, 0.8f * ps, 5 * ps, new Color(0.30f, 0.18f, 0.10f));
                }
            }
            else if (clothing == ClothingTier.Layered)
            {
                // Open vest center stripe
                Color inner = character == CharacterKind.David ? new Color(0.68f, 0.24f, 0.20f) : new Color(0.86f, 0.82f, 0.74f);
                RectAt(ox, oy, px - 1.2f * ps, feetY + ((top + 5) - feetY) * ps, 2.4f * ps, 5 * ps, inner);
            }

            // Injured arm sling across torso
            if (injured)
            {
                RectAt(ox, oy, px - 3.2f * ps, feetY + ((top + 6.5f) - feetY) * ps, 6.4f * ps, 1.4f * ps, new Color(0.95f, 0.93f, 0.89f));
            }

            // Head + distinct hair / headwear / beard silhouettes
            RectAt(ox, oy, px - 3 * ps, feetY + ((top + 1) - feetY) * ps, 6 * ps, 4 * ps, skin);
            if (character == CharacterKind.Elias)
            {
                // Signature wide-brimmed surveyor hat + silver beard
                Color hat = clothing == ClothingTier.SummerLight ? new Color(0.70f, 0.62f, 0.46f) : new Color(0.36f, 0.34f, 0.30f);
                RectAt(ox, oy, px - 5 * ps, feetY + ((top + 0.6f) - feetY) * ps, 10 * ps, 1.0f * ps, hat);
                RectAt(ox, oy, px - 3 * ps, feetY + ((top - 1.0f) - feetY) * ps, 6 * ps, 1.8f * ps, hat);
                RectAt(ox, oy, px - 2.6f * ps, feetY + ((top + 3.8f) - feetY) * ps, 5.2f * ps, 1.4f * ps, hair);
            }
            else if (character == CharacterKind.David)
            {
                if (clothing == ClothingTier.WinterHeavy)
                {
                    RectAt(ox, oy, px - 3.4f * ps, feetY + ((top - 0.5f) - feetY) * ps, 6.8f * ps, 2.0f * ps, new Color(0.22f, 0.28f, 0.38f));
                    RectAt(ox, oy, px - 3.2f * ps, feetY + ((top + 0.8f) - feetY) * ps, 6.4f * ps, 0.7f * ps, new Color(0.80f, 0.76f, 0.68f));
                }
                else
                {
                    RectAt(ox, oy, px - 3 * ps, feetY + ((top) - feetY) * ps, 6 * ps, 1.6f * ps, hair);
                }
                // Dark brown beard
                RectAt(ox, oy, px - 2.6f * ps, feetY + ((top + 3.8f) - feetY) * ps, 5.2f * ps, 1.3f * ps, hair);
            }
            else if (character == CharacterKind.Milo)
            {
                if (clothing == ClothingTier.WinterHeavy)
                {
                    // Green knit pom-pom beanie
                    RectAt(ox, oy, px - 3.2f * ps, feetY + ((top - 0.6f) - feetY) * ps, 6.4f * ps, 2.1f * ps, new Color(0.24f, 0.50f, 0.30f));
                    RectAt(ox, oy, px - 1.2f * ps, feetY + ((top - 1.6f) - feetY) * ps, 2.4f * ps, 1.1f * ps, new Color(0.92f, 0.88f, 0.78f));
                }
                else
                {
                    RectAt(ox, oy, px - 3.1f * ps, feetY + ((top - 0.3f) - feetY) * ps, 6.2f * ps, 1.8f * ps, hair);
                }
            }
            else if (character == CharacterKind.Clara)
            {
                // Chestnut hair + low bun silhouette
                RectAt(ox, oy, px - 3.3f * ps, feetY + ((top - 0.2f) - feetY) * ps, 6.6f * ps, 1.8f * ps, hair);
                RectAt(ox, oy, px - 3.4f * ps, feetY + ((top + 1.2f) - feetY) * ps, 1.1f * ps, 3.0f * ps, hair);
                RectAt(ox, oy, px + 2.5f * ps, feetY + ((top + 1.5f) - feetY) * ps, 1.6f * ps, 2.0f * ps, hair);
            }
            else if (character == CharacterKind.Nora)
            {
                // Dark hair + signature side braid over left shoulder
                RectAt(ox, oy, px - 3.3f * ps, feetY + ((top - 0.2f) - feetY) * ps, 6.6f * ps, 1.8f * ps, hair);
                RectAt(ox, oy, px - 3.5f * ps, feetY + ((top + 1.4f) - feetY) * ps, 1.3f * ps, 5.4f * ps, hair);
                if (clothing == ClothingTier.WinterHeavy)
                {
                    RectAt(ox, oy, px - 3.6f * ps, feetY + ((top - 0.7f) - feetY) * ps, 7.2f * ps, 0.9f * ps, new Color(0.56f, 0.50f, 0.48f));
                }
            }
            else
            {
                RectAt(ox, oy, px - 3 * ps, feetY + ((top) - feetY) * ps, 6 * ps, 2 * ps, new Color(coat.r * 0.8f, coat.g * 0.8f, coat.b * 0.8f));
            }

            // Eyes
            RectAt(ox, oy, px - 2 * ps, feetY + ((top + 2.8f) - feetY) * ps, 1 * ps, (tired ? 0.6f : 1f) * ps, dark);
            RectAt(ox, oy, px + 1 * ps, feetY + ((top + 2.8f) - feetY) * ps, 1 * ps, (tired ? 0.6f : 1f) * ps, dark);

            if (showBreath)
            {
                float bp = (time * 0.42f + phase * 1.9f) % 1f;
                if (bp < 0.55f)
                {
                    float u = bp / 0.55f;
                    float bx = px + (3.2f + u * 3.5f) * ps;
                    float by = feetY + ((top + 2.5f - u * 4.0f) - feetY) * ps;
                    float ba = (1f - u) * 0.58f;
                    float bs = (1.3f + u * 1.2f) * ps;
                    RectAt(ox, oy, bx, by, bs, bs * 0.8f, new Color(0.92f, 0.96f, 1f, ba));
                }
            }

            Color haft = new Color(0.50f, 0.34f, 0.18f);
            Color steel = new Color(0.80f, 0.82f, 0.86f);
            switch (pose)
            {
                case MapPose.Chop:
                {
                    bool down = Mathf.Sin(t) > 0f;
                    if (down)
                    {
                        RectAt(ox, oy, px + 4 * ps, feetY + ((top + 6) - feetY) * ps, 6 * ps, 1 * ps, haft);
                        RectAt(ox, oy, px + 9 * ps, feetY + ((top + 5) - feetY) * ps, 2 * ps, 3 * ps, steel);
                    }
                    else
                    {
                        RectAt(ox, oy, px + 4 * ps, feetY + ((top + 1) - feetY) * ps, 1 * ps, 6 * ps, haft);
                        RectAt(ox, oy, px + 3 * ps, feetY + ((top - 1) - feetY) * ps, 3 * ps, 2 * ps, steel);
                    }
                    break;
                }
                case MapPose.Forage:
                {
                    bool bend = Mathf.Sin(t * 0.8f) > 0f;
                    RectAt(ox, oy, px + 4 * ps, feetY + ((top + (bend ? 9 : 6)) - feetY) * ps, 3 * ps, 1 * ps, skin);
                    RectAt(ox, oy, px + 6 * ps, feetY + ((top + (bend ? 9 : 6)) - feetY) * ps, 2 * ps, 2 * ps, new Color(0.62f, 0.46f, 0.26f));
                    break;
                }
                case MapPose.Tend:
                {
                    float poke = Mathf.Sin(t) > 0f ? 1 : 0;
                    RectAt(ox, oy, px + 4 * ps, feetY + ((top + 6 + poke) - feetY) * ps, 7 * ps, 1 * ps, haft);
                    break;
                }
                case MapPose.Scout:
                {
                    RectAt(ox, oy, px + 4 * ps, feetY + ((top + 3) - feetY) * ps, 1 * ps, 9 * ps, haft);
                    break;
                }
                case MapPose.SickTent:
                {
                    RectAt(ox, oy, px - 4 * ps, feetY + ((top + 5) - feetY) * ps, 8 * ps, 2 * ps, new Color(0.90f, 0.88f, 0.82f));
                    break;
                }
            }

            // Condition overhead cues (sick red cross, injured bandage badge, cold frost dot)
            if (sick)
            {
                RectAt(ox, oy, px + 4 * ps, feetY + ((top - 3) - feetY) * ps, 1 * ps, 3 * ps, new Color(0.95f, 0.35f, 0.30f));
                RectAt(ox, oy, px + 3 * ps, feetY + ((top - 2) - feetY) * ps, 3 * ps, 1 * ps, new Color(0.95f, 0.35f, 0.30f));
            }
            else if (injured)
            {
                RectAt(ox, oy, px + 3.2f * ps, feetY + ((top - 2.6f) - feetY) * ps, 2.6f * ps, 1.8f * ps, new Color(0.95f, 0.93f, 0.89f));
                RectAt(ox, oy, px + 4.1f * ps, feetY + ((top - 2.2f) - feetY) * ps, 0.9f * ps, 0.9f * ps, new Color(0.84f, 0.28f, 0.24f));
            }
            else if (cold)
            {
                RectAt(ox, oy, px + 3.8f * ps, feetY + ((top - 2.4f) - feetY) * ps, 1.8f * ps, 1.8f * ps, new Color(0.62f, 0.88f, 1f, 0.90f));
            }
        }

        void RectAt(float ox, float oy, float x, float y, float w, float h, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, w * Scale, h * Scale), _pixel);
            GUI.color = prev;
        }

        // ---------- static ground ----------

        void EnsureGround(int stage)
        {
            if (_ground != null && _groundStage == stage) return;
            if (_ground != null) UnityEngine.Object.Destroy(_ground);
            _groundStage = stage;
            _ground = NewTex(W, H);
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int h = ((x * 73856093) ^ (y * 19349663)) & 63;
                    Color c;
                    if (stage == 0)
                    {
                        c = new Color(0.80f, 0.85f, 0.91f);
                        if (h == 0) c = new Color(0.89f, 0.93f, 0.97f);
                        else if (h == 7) c = new Color(0.75f, 0.81f, 0.88f);
                        else if (h == 21 && (x % 3 == 0)) c = new Color(0.86f, 0.90f, 0.95f);
                        if (y < 30)
                        {
                            c = h < 12 ? new Color(0.60f, 0.66f, 0.76f) : new Color(0.50f, 0.56f, 0.66f);
                            if (h == 40) c = new Color(0.84f, 0.88f, 0.94f);
                            if (y > 26) c = Color.Lerp(c, new Color(0.80f, 0.85f, 0.91f), (y - 26) / 4f);
                        }
                    }
                    else if (stage == 1)
                    {
                        int patch = ((x / 9) * 31 + (y / 7) * 17) & 15;
                        c = patch < 5
                            ? new Color(0.72f, 0.77f, 0.82f)
                            : (patch < 11 ? new Color(0.42f, 0.36f, 0.30f) : new Color(0.38f, 0.46f, 0.33f));
                        if (h == 3) c = Color.Lerp(c, new Color(0.30f, 0.25f, 0.20f), 0.35f);
                        else if (h == 17) c = Color.Lerp(c, new Color(0.50f, 0.58f, 0.42f), 0.30f);
                    }
                    else if (stage == 2)
                    {
                        c = new Color(0.36f, 0.50f, 0.31f);
                        if (h < 6) c = new Color(0.42f, 0.57f, 0.35f);
                        else if (h == 12 || h == 29) c = new Color(0.31f, 0.44f, 0.27f);
                        else if (h == 44) c = new Color(0.44f, 0.37f, 0.28f);
                    }
                    else if (stage == 3)
                    {
                        // Stage 3: High Summer sunlit golden-green meadow & wildflowers
                        c = new Color(0.46f, 0.56f, 0.30f);
                        if (h < 7) c = new Color(0.54f, 0.62f, 0.33f);
                        else if (h == 12 || h == 29) c = new Color(0.38f, 0.49f, 0.26f);
                        else if (h == 44) c = new Color(0.58f, 0.50f, 0.34f);
                        else if (h == 57 && y > 42 && y < 192 && (x % 7 == 0)) c = new Color(0.88f, 0.78f, 0.34f);
                    }
                    else if (stage == 4)
                    {
                        // Stage 4: Early Autumn ochre-olive meadow & scattered russet/gold fallen leaves
                        c = new Color(0.48f, 0.45f, 0.26f);
                        if (h < 7) c = new Color(0.56f, 0.50f, 0.28f);
                        else if (h == 12 || h == 29) c = new Color(0.40f, 0.38f, 0.22f);
                        else if (h == 44 && y > 38) c = new Color(0.76f, 0.38f, 0.18f); // russet leaf litter
                        else if (h == 57 && y > 38 && (x % 5 == 0)) c = new Color(0.88f, 0.68f, 0.22f); // gold leaf litter
                    }
                    else
                    {
                        // Stage 5: Late Autumn / First Frost — dry ochre grass with organic pale rime frost
                        int fh = ((x * 374761393 + y * 668265263) ^ ((x + 17) * (y + 31))) & 63;
                        c = new Color(0.44f, 0.41f, 0.30f);
                        if (fh < 5) c = new Color(0.72f, 0.77f, 0.84f); // scattered morning rime frost
                        else if (fh == 12 || fh == 29) c = new Color(0.36f, 0.34f, 0.25f);
                        else if (fh == 44 && y > 38) c = new Color(0.64f, 0.34f, 0.20f);
                    }
                    Set(x, y, c);
                }
            }

            PaintMountainRange(stage);

            if (stage == 0)
            {
                PaintSnowdrifts();
                Path(160, 194, 160, 114);
                Path(154, 110, 52, 110);
                Path(166, 110, 270, 110);
                Path(160, 98, 160, 58);
            }
            else
            {
                Color mud = stage == 1
                    ? new Color(0.34f, 0.27f, 0.21f)
                    : (stage == 2 ? new Color(0.46f, 0.38f, 0.28f)
                        : (stage == 3 ? new Color(0.60f, 0.51f, 0.37f)
                            : (stage == 4 ? new Color(0.48f, 0.39f, 0.28f) : new Color(0.46f, 0.42f, 0.38f))));
                FillG(156, 114, 9, 80, mud);
                FillG(52, 107, 102, 7, mud);
                FillG(166, 107, 104, 7, mud);
                FillG(156, 58, 9, 40, mud);
            }
            PaintHearthRing(160, 108);

            // Pines on the left, berry/autumn bushes on the right.
            Pine(8, 40, stage);
            Pine(30, 36, stage);
            Pine(52, 44, stage);
            Pine(6, 66, stage);
            Pine(60, 64, stage);
            Pine(4, 92, stage);
            Bush(276, 44, stage);
            Bush(296, 52, stage);
            Bush(262, 60, stage);
            Bush(300, 72, stage);
            Bush(280, 76, stage);

            Cabin(70, 150, new Color(0.50f, 0.33f, 0.20f), stage);
            Cabin(206, 150, new Color(0.46f, 0.30f, 0.19f), stage);
            Smokehouse(236, 118);
            SickTent(140, 156);
            Lookout(150, 8, stage);
            Palisade();

            _ground.Apply();

            BuildGrave();
        }

        void BuildGrave()
        {
            var t = NewTex(8, 10);
            Fill(t, 1, 0, 6, 8, new Color(0.50f, 0.53f, 0.58f));
            Fill(t, 2, 8, 4, 2, new Color(0.50f, 0.53f, 0.58f));
            Fill(t, 3, 3, 2, 4, new Color(0.36f, 0.38f, 0.42f));
            Fill(t, 2, 5, 4, 1, new Color(0.36f, 0.38f, 0.42f));
            t.Apply();
            _sprites["grave"] = t;
        }

        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            return t;
        }

        void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            _ground.SetPixel(x, H - 1 - y, c);
        }

        static void Fill(Texture2D t, int x, int y, int w, int h, Color c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    if (xx >= 0 && yy >= 0 && xx < t.width && yy < t.height)
                        t.SetPixel(xx, t.height - 1 - yy, c);
        }

        void FillG(int x, int y, int w, int h, Color c)
        {
            for (int yy = y; yy < y + h; yy++)
                for (int xx = x; xx < x + w; xx++)
                    Set(xx, yy, c);
        }

        void PaintMountainRange(int stage)
        {
            // Seasonal sky band at top
            Color skyTop, skyHorizon;
            Color farLit, farShadow, nearLit, nearShadow, snowColor;
            Color ridgeTop, ridgeBottom;
            if (stage == 0)
            {
                skyTop = new Color(0.42f, 0.50f, 0.64f); skyHorizon = new Color(0.68f, 0.75f, 0.84f);
                farLit = new Color(0.56f, 0.63f, 0.74f); farShadow = new Color(0.48f, 0.55f, 0.66f);
                nearLit = new Color(0.44f, 0.50f, 0.60f); nearShadow = new Color(0.34f, 0.39f, 0.49f);
                snowColor = new Color(0.88f, 0.92f, 0.96f);
                ridgeTop = new Color(0.72f, 0.78f, 0.86f); ridgeBottom = new Color(0.80f, 0.85f, 0.91f);
            }
            else if (stage == 1 || stage == 2)
            {
                skyTop = new Color(0.38f, 0.56f, 0.76f); skyHorizon = new Color(0.68f, 0.80f, 0.88f);
                farLit = new Color(0.50f, 0.58f, 0.66f); farShadow = new Color(0.40f, 0.48f, 0.56f);
                nearLit = new Color(0.42f, 0.47f, 0.46f); nearShadow = new Color(0.30f, 0.36f, 0.37f);
                snowColor = new Color(0.86f, 0.90f, 0.94f);
                ridgeTop = stage == 1 ? new Color(0.52f, 0.54f, 0.50f) : new Color(0.30f, 0.42f, 0.28f);
                ridgeBottom = stage == 1 ? new Color(0.44f, 0.46f, 0.38f) : new Color(0.36f, 0.50f, 0.31f);
            }
            else if (stage == 3)
            {
                // High Summer: bright warm sky, bare granite/slate rocky peaks, dry pine foothills
                skyTop = new Color(0.34f, 0.58f, 0.82f); skyHorizon = new Color(0.76f, 0.85f, 0.90f);
                farLit = new Color(0.54f, 0.58f, 0.62f); farShadow = new Color(0.42f, 0.47f, 0.52f);
                nearLit = new Color(0.48f, 0.46f, 0.42f); nearShadow = new Color(0.34f, 0.34f, 0.33f);
                snowColor = new Color(0.82f, 0.84f, 0.86f);
                ridgeTop = new Color(0.34f, 0.44f, 0.26f); ridgeBottom = new Color(0.46f, 0.56f, 0.30f);
            }
            else if (stage == 4)
            {
                // Early Autumn: crisp cobalt-gold sky, slate-ochre rock, russet foothill treeline
                skyTop = new Color(0.36f, 0.52f, 0.74f); skyHorizon = new Color(0.82f, 0.78f, 0.68f);
                farLit = new Color(0.54f, 0.54f, 0.56f); farShadow = new Color(0.42f, 0.42f, 0.46f);
                nearLit = new Color(0.50f, 0.44f, 0.38f); nearShadow = new Color(0.36f, 0.32f, 0.30f);
                snowColor = new Color(0.84f, 0.86f, 0.90f);
                ridgeTop = new Color(0.56f, 0.36f, 0.20f); ridgeBottom = new Color(0.48f, 0.45f, 0.26f);
            }
            else
            {
                // Late Autumn / First Frost: pale steel sky, early snow dusting on peaks
                skyTop = new Color(0.42f, 0.50f, 0.62f); skyHorizon = new Color(0.72f, 0.75f, 0.79f);
                farLit = new Color(0.52f, 0.56f, 0.64f); farShadow = new Color(0.42f, 0.46f, 0.54f);
                nearLit = new Color(0.46f, 0.45f, 0.46f); nearShadow = new Color(0.34f, 0.35f, 0.38f);
                snowColor = new Color(0.86f, 0.90f, 0.95f);
                ridgeTop = new Color(0.54f, 0.56f, 0.58f); ridgeBottom = new Color(0.44f, 0.41f, 0.30f);
            }

            for (int y = 0; y < 32; y++)
            {
                float t = y / 31f;
                Color sky = Color.Lerp(skyTop, skyHorizon, t);
                for (int x = 0; x < W; x++) Set(x, y, sky);
            }

            float farSnow = SeasonCalendar.MountainSnowLine(stage, true);
            float nearSnow = SeasonCalendar.MountainSnowLine(stage, false);

            // Distant peaks
            int[,] farPeaks = { { 18, 8, 42 }, { 82, 10, 50 }, { 142, 12, 44 }, { 206, 9, 48 }, { 278, 7, 52 } };
            for (int p = 0; p < farPeaks.GetLength(0); p++)
            {
                PaintPeak(farPeaks[p, 0], farPeaks[p, 1], farPeaks[p, 2], 32, farLit, farShadow, snowColor, farSnow);
            }

            // Foreground craggy peaks
            int[,] nearPeaks = { { 36, 10, 38 }, { 108, 14, 34 }, { 228, 13, 36 }, { 294, 11, 40 } };
            for (int p = 0; p < nearPeaks.GetLength(0); p++)
            {
                PaintPeak(nearPeaks[p, 0], nearPeaks[p, 1], nearPeaks[p, 2], 33, nearLit, nearShadow, snowColor, nearSnow);
            }

            // Seasonal ridge-base transition
            for (int x = 0; x < W; x++)
            {
                int ridgeY = 30 + (int)(Mathf.Sin(x * 0.055f) * 2.2f);
                for (int y = ridgeY; y < 36; y++)
                {
                    float u = (y - ridgeY) / (float)Mathf.Max(1, 36 - ridgeY);
                    Color baseCol = Color.Lerp(ridgeTop, ridgeBottom, u);
                    Set(x, y, baseCol);
                }
            }
        }

        void PaintPeak(int apexX, int apexY, int halfBase, int baseY, Color litFace, Color shadowFace, Color snowCap, float snowLine)
        {
            int height = Mathf.Max(1, baseY - apexY);
            for (int y = apexY; y <= baseY; y++)
            {
                float frac = (y - apexY) / (float)height;
                int span = (int)(halfBase * frac);
                int ridgeShift = (int)(Mathf.Sin(y * 0.35f + apexX) * 1.3f);
                for (int x = apexX - span; x <= apexX + span; x++)
                {
                    bool lit = x <= apexX + ridgeShift;
                    bool cap = snowLine > 0.001f && frac < snowLine + (lit ? 0.05f : -0.04f);
                    Color c = cap ? (lit ? snowCap : Color.Lerp(snowCap, shadowFace, 0.32f)) : (lit ? litFace : shadowFace);
                    Set(x, y, c);
                }
            }
        }

        void PaintSnowdrifts()
        {
            Color driftHi = new Color(0.86f, 0.90f, 0.95f);
            Color driftLo = new Color(0.74f, 0.80f, 0.87f);
            int[,] drifts = { { 46, 86, 26 }, { 210, 74, 30 }, { 112, 134, 24 }, { 196, 138, 22 }, { 42, 178, 20 }, { 276, 172, 22 } };
            for (int i = 0; i < drifts.GetLength(0); i++)
            {
                int cx = drifts[i, 0], cy = drifts[i, 1], rx = drifts[i, 2];
                for (int dx = -rx; dx <= rx; dx++)
                {
                    float u = dx / (float)rx;
                    int h = (int)((1f - u * u) * 3.2f);
                    for (int dy = 0; dy < h; dy++)
                    {
                        Set(cx + dx, cy - dy, dy == h - 1 ? driftHi : driftLo);
                    }
                }
            }
        }

        void PaintHearthRing(int cx, int cy)
        {
            Color ash = new Color(0.36f, 0.38f, 0.42f);
            Color stone = new Color(0.48f, 0.50f, 0.54f);
            Color stoneHi = new Color(0.60f, 0.62f, 0.66f);
            for (int dy = -6; dy <= 6; dy++)
            {
                for (int dx = -10; dx <= 10; dx++)
                {
                    float dist = Mathf.Sqrt((dx / 10f) * (dx / 10f) + (dy / 6f) * (dy / 6f));
                    if (dist < 0.72f)
                    {
                        Set(cx + dx, cy + dy, ash);
                    }
                    else if (dist <= 1.05f)
                    {
                        bool hi = ((dx + dy) & 3) == 0;
                        Set(cx + dx, cy + dy, hi ? stoneHi : stone);
                    }
                }
            }
        }

        void Path(int x0, int y0, int x1, int y1)
        {
            Color center = new Color(0.71f, 0.76f, 0.82f);
            Color edge = new Color(0.76f, 0.81f, 0.88f);
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                int x = x0 + (x1 - x0) * i / Mathf.Max(1, steps);
                int y = y0 + (y1 - y0) * i / Mathf.Max(1, steps);
                int wobble = ((i * 7) % 3) - 1;
                FillG(x - 2 + (x0 == x1 ? wobble : 0), y - 1 + (y0 == y1 ? wobble : 0), 5, 3, edge);
                if (i % 2 == 0)
                {
                    FillG(x - 1, y - 1, 3, 2, center);
                }
            }
        }

        void Rock(int x, int y, int w, int h)
        {
            FillG(x, y + 2, w, h - 2, new Color(0.36f, 0.40f, 0.48f));
            FillG(x + 2, y, w - 4, 3, new Color(0.40f, 0.44f, 0.52f));
            FillG(x + 1, y, w - 2, 2, new Color(0.88f, 0.92f, 0.96f));
        }

        void Pine(int x, int y, int stage)
        {
            bool autumnDeciduous = (stage >= 4) && (((x + y) & 1) == 0);
            Color dark = autumnDeciduous ? new Color(0.58f, 0.26f, 0.14f) : new Color(0.09f, 0.26f, 0.15f);
            Color mid = autumnDeciduous ? new Color(0.80f, 0.48f, 0.16f) : new Color(0.15f, 0.40f, 0.22f);
            FillG(x + 6, y + 18, 3, 5, new Color(0.32f, 0.20f, 0.12f));
            for (int row = 0; row < 3; row++)
            {
                int width = 7 + row * 4;
                int top = y + row * 5;
                for (int r = 0; r < 6; r++)
                {
                    int ww = Mathf.Min(width, 3 + r * 3);
                    FillG(x + 7 - ww / 2, top + r, ww, 1, row % 2 == 0 ? mid : dark);
                }
            }
            if (stage == 0 || stage == 5)
            {
                FillG(x + 4, y + 1, 6, 1, new Color(0.90f, 0.94f, 0.98f));
            }
        }

        void Bush(int x, int y, int stage)
        {
            Color leafDark = stage >= 4 ? new Color(0.62f, 0.28f, 0.14f) : new Color(0.26f, 0.40f, 0.22f);
            Color leafHi = stage >= 4 ? new Color(0.84f, 0.56f, 0.18f) : new Color(0.32f, 0.48f, 0.26f);
            FillG(x, y + 2, 10, 6, leafDark);
            FillG(x + 2, y, 6, 3, leafHi);
            if (stage == 0 || stage == 5)
            {
                FillG(x + 1, y + 1, 8, 1, new Color(0.88f, 0.92f, 0.96f));
            }
            Set(x + 3, y + 4, new Color(0.74f, 0.20f, 0.18f));
            Set(x + 6, y + 5, new Color(0.80f, 0.26f, 0.16f));
            Set(x + 5, y + 3, new Color(0.58f, 0.18f, 0.30f));
        }

        void Cabin(int x, int y, Color wall, int stage)
        {
            Color wallDark = new Color(wall.r * 0.75f, wall.g * 0.75f, wall.b * 0.75f);
            Color roof = new Color(0.30f, 0.22f, 0.18f);
            Color roofSnow = new Color(0.90f, 0.93f, 0.97f);
            // shadow
            Color shadow = stage == 0 ? new Color(0.62f, 0.68f, 0.76f) : new Color(0.22f, 0.24f, 0.18f);
            FillG(x + 2, y + 30, 40, 2, shadow);
            // walls with log lines
            FillG(x, y + 12, 40, 18, wall);
            for (int r = 0; r < 4; r++) FillG(x, y + 14 + r * 4, 40, 1, wallDark);
            // roof (snow-capped in winter, light frost rim in early thaw/late autumn, bare cedar in spring/summer/early autumn)
            int snowRows = stage == 0 ? 3 : ((stage == 1 || stage == 5) ? 1 : 0);
            for (int r = 0; r < 12; r++)
            {
                int inset = 11 - r;
                FillG(x - 2 + inset, y + r, 44 - inset * 2, 1, r < snowRows ? roofSnow : roof);
            }
            FillG(x - 2, y + 11, 44, 2, new Color(0.22f, 0.15f, 0.12f));
            // door and window
            FillG(x + 17, y + 19, 7, 11, new Color(0.24f, 0.15f, 0.09f));
            FillG(x + 5, y + 18, 7, 6, new Color(0.98f, 0.78f, 0.36f));
            FillG(x + 28, y + 18, 7, 6, new Color(0.98f, 0.78f, 0.36f));
            FillG(x + 8, y + 18, 1, 6, wallDark);
            FillG(x + 31, y + 18, 1, 6, wallDark);
            // chimney
            FillG(x + 31, y - 2, 4, 6, new Color(0.40f, 0.38f, 0.38f));
        }

        void Smokehouse(int x, int y)
        {
            FillG(x, y + 8, 22, 16, new Color(0.40f, 0.34f, 0.30f));
            for (int r = 0; r < 8; r++) FillG(x - 1 + (7 - r), y + r, 24 - (7 - r) * 2, 1, new Color(0.28f, 0.24f, 0.22f));
            FillG(x + 8, y + 14, 6, 10, new Color(0.22f, 0.16f, 0.12f));
            FillG(x + 15, y - 4, 3, 6, new Color(0.36f, 0.34f, 0.34f));
            FillG(x + 14, y - 7, 5, 2, new Color(0.80f, 0.82f, 0.86f, 0.8f));
        }

        void SickTent(int x, int y)
        {
            Color canvas = new Color(0.86f, 0.84f, 0.76f);
            for (int r = 0; r < 16; r++)
            {
                int half = r + 2;
                FillG(x + 20 - half, y + r, half * 2, 1, r % 5 == 0 ? new Color(0.76f, 0.74f, 0.66f) : canvas);
            }
            FillG(x + 17, y + 8, 6, 8, new Color(0.30f, 0.26f, 0.24f));
            // red cross
            FillG(x + 19, y + 3, 2, 5, new Color(0.78f, 0.20f, 0.18f));
            FillG(x + 17, y + 4, 6, 2, new Color(0.78f, 0.20f, 0.18f));
        }

        void Lookout(int x, int y, int stage)
        {
            Color wood = new Color(0.40f, 0.27f, 0.16f);
            FillG(x + 2, y + 10, 2, 22, wood);
            FillG(x + 16, y + 10, 2, 22, wood);
            FillG(x + 4, y + 20, 12, 1, wood);
            FillG(x + 4, y + 26, 12, 1, wood);
            FillG(x, y + 8, 20, 3, new Color(0.50f, 0.34f, 0.20f));
            FillG(x + 1, y + 4, 2, 4, wood);
            FillG(x + 17, y + 4, 2, 4, wood);
            for (int r = 0; r < 4; r++) FillG(x - 2 + r * 2, y + r, 24 - r * 4, 1, new Color(0.32f, 0.22f, 0.16f));
            if (stage == 0 || stage == 5)
            {
                FillG(x - 2, y, 24, 1, new Color(0.90f, 0.93f, 0.97f));
            }
        }

        void Palisade()
        {
            Color stake = new Color(0.38f, 0.26f, 0.16f);
            Color tip = new Color(0.52f, 0.38f, 0.24f);
            for (int x = 2; x < W - 2; x += 5)
            {
                if (x > 142 && x < 178) continue;
                FillG(x, 196, 4, 13, stake);
                FillG(x, 194, 4, 2, tip);
                FillG(x + 1, 193, 2, 1, tip);
            }
            FillG(0, 201, W, 2, new Color(0.30f, 0.20f, 0.12f));
            // gate posts and open gate
            FillG(140, 190, 4, 19, new Color(0.28f, 0.18f, 0.10f));
            FillG(176, 190, 4, 19, new Color(0.28f, 0.18f, 0.10f));
            FillG(140, 190, 40, 3, new Color(0.28f, 0.18f, 0.10f));
        }

    }
}
