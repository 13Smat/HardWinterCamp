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

        public void Draw(GameState state, float originX, float originY, float scale, float time, int hoverId, float dusk)
        {
            Scale = scale;
            _anyWalking = false;
            EnsureGround();
            GUI.DrawTexture(new Rect(originX, originY, W * Scale, H * Scale), _ground);

            DrawStores(state, originX, originY);
            DrawFire(state, originX, originY, time);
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
            for (int i = 0; i < drawn.Count; i++)
            {
                MapPerson p = drawn[i];
                Color coat = Coats[p.ColorIndex % Coats.Length];
                MapPose pose = moving[p.Id] ? MapPose.Idle : p.Pose;
                DrawPerson(originX, originY, posX[p.Id], posY[p.Id], coat, pose, p.Sick, time, p.Id * 0.37f, moving[p.Id], p.IsChild);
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

            if (state.TodayStorm || (state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Storm))
            {
                DrawStorm(originX, originY, time);
            }

            IsSettled = !_anyWalking && dusk <= 0.01f;

            if (dusk > 0.01f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.05f, 0.07f, 0.20f, 0.55f * dusk);
                GUI.DrawTexture(new Rect(originX, originY, W * Scale, H * Scale), _pixel);
                GUI.color = prev;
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
                RectAt(ox, oy, 85, 171, 2, 2, new Color(1f, 0.80f, 0.32f, pulse));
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

        void DrawFire(GameState state, float ox, float oy, float time)
        {
            int bucket = CampSceneLayout.FireBucket(state.Warmth);
            float cx = 160;
            float cy = 106;
            float flicker = Mathf.Sin(time * 9f) * 0.5f + Mathf.Sin(time * 5.3f) * 0.5f;
            float radius = 10 + bucket * 5 + flicker;
            Color glow = bucket == 0
                ? new Color(0.45f, 0.60f, 0.85f, 0.22f)
                : new Color(1f, 0.62f, 0.22f, 0.10f + bucket * 0.05f);
            Color prev = GUI.color;
            for (int ring = 3; ring >= 1; ring--)
            {
                float rr = radius * ring / 3f;
                GUI.color = new Color(glow.r, glow.g, glow.b, glow.a * (4 - ring) * 0.6f);
                GUI.DrawTexture(new Rect(ox + (cx - rr) * Scale, oy + (cy - rr * 0.7f) * Scale, rr * 2 * Scale, rr * 1.4f * Scale), _pixel);
            }
            GUI.color = prev;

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

        void DrawStorm(float ox, float oy, float time)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.70f, 0.78f, 0.92f, 0.22f);
            GUI.DrawTexture(new Rect(ox, oy, W * Scale, H * Scale), _pixel);
            for (int i = 0; i < 90; i++)
            {
                float speed = 40f + (i % 5) * 12f;
                float x = (i * 53 + time * 30f) % W;
                float y = (i * 29 + time * speed) % H;
                GUI.color = new Color(0.96f, 0.98f, 1f, 0.85f);
                GUI.DrawTexture(new Rect(ox + x * Scale, oy + y * Scale, 2, 4), _pixel);
                GUI.color = new Color(0.90f, 0.94f, 1f, 0.35f);
                GUI.DrawTexture(new Rect(ox + (x + 2) * Scale, oy + (y - 2) * Scale, 6, 1), _pixel);
            }
            GUI.color = prev;
        }

        void DrawPerson(float ox, float oy, float x, float feetY, Color coat, MapPose pose, bool sick, float time, float phase, bool walking = false, bool isChild = false)
        {
            float ps = isChild ? PersonScale * 0.72f : PersonScale;
            float t = time * 4f + phase * 6f;
            float bob = 0f;
            if (pose == MapPose.Idle) bob = Mathf.Sin(time * 2f + phase) > 0.3f ? -1 : 0;
            if (walking) bob = Mathf.Sin(t * 1.5f) > 0f ? -1 : 0;
            float top = feetY - 15 + bob;
            Color skin = sick ? new Color(0.78f, 0.80f, 0.66f) : new Color(0.93f, 0.76f, 0.60f);
            Color dark = new Color(0.16f, 0.12f, 0.10f);
            Color pants = new Color(0.22f, 0.22f, 0.28f);

            if (pose == MapPose.Sleep)
            {
                // Lying beside the cabin door, wrapped in a blanket.
                RectAt(ox, oy, x + ((x - 8) - x) * ps, feetY + ((feetY - 5) - feetY) * ps, (16) * ps, (5) * ps, coat);
                RectAt(ox, oy, x + ((x - 12) - x) * ps, feetY + ((feetY - 6) - feetY) * ps, (5) * ps, (5) * ps, skin);
                RectAt(ox, oy, x + ((x - 12) - x) * ps, feetY + ((feetY - 7) - feetY) * ps, (5) * ps, (2) * ps, dark);
                RectAt(ox, oy, x + ((x - 6) - x) * ps, feetY + ((feetY - 6) - feetY) * ps, (13) * ps, (2) * ps, new Color(Mathf.Min(1f, coat.r + 0.15f), Mathf.Min(1f, coat.g + 0.15f), Mathf.Min(1f, coat.b + 0.15f)));
                return;
            }

            // Shadow
            RectAt(ox, oy, x + ((x - 4) - x) * ps, feetY + ((feetY - 1) - feetY) * ps, (8) * ps, (1) * ps, new Color(0.45f, 0.50f, 0.58f, 0.7f));
            // Legs
            float step = (pose == MapPose.Scout || walking) ? (Mathf.Sin(t * 1.5f) > 0 ? 1 : 0) : 0;
            RectAt(ox, oy, x + ((x - 3) - x) * ps, feetY + ((top + 11) - feetY) * ps, (2) * ps, (4 - step) * ps, pants);
            RectAt(ox, oy, x + ((x + 1) - x) * ps, feetY + ((top + 11) - feetY) * ps, (2) * ps, (4 - (1 - step)) * ps, pants);
            // Body
            RectAt(ox, oy, x + ((x - 4) - x) * ps, feetY + ((top + 5) - feetY) * ps, (8) * ps, (6) * ps, coat);
            RectAt(ox, oy, x + ((x - 4) - x) * ps, feetY + ((top + 9) - feetY) * ps, (8) * ps, (1) * ps, new Color(coat.r * 0.7f, coat.g * 0.7f, coat.b * 0.7f));
            // Head and hood
            RectAt(ox, oy, x + ((x - 3) - x) * ps, feetY + ((top + 1) - feetY) * ps, (6) * ps, (4) * ps, skin);
            RectAt(ox, oy, x + ((x - 3) - x) * ps, feetY + ((top) - feetY) * ps, (6) * ps, (2) * ps, new Color(coat.r * 0.8f, coat.g * 0.8f, coat.b * 0.8f));
            RectAt(ox, oy, x + ((x - 2) - x) * ps, feetY + ((top + 3) - feetY) * ps, (1) * ps, (1) * ps, dark);
            RectAt(ox, oy, x + ((x + 1) - x) * ps, feetY + ((top + 3) - feetY) * ps, (1) * ps, (1) * ps, dark);

            Color haft = new Color(0.50f, 0.34f, 0.18f);
            Color steel = new Color(0.80f, 0.82f, 0.86f);
            switch (pose)
            {
                case MapPose.Chop:
                {
                    bool down = Mathf.Sin(t) > 0f;
                    if (down)
                    {
                        RectAt(ox, oy, x + ((x + 4) - x) * ps, feetY + ((top + 6) - feetY) * ps, (6) * ps, (1) * ps, haft);
                        RectAt(ox, oy, x + ((x + 9) - x) * ps, feetY + ((top + 5) - feetY) * ps, (2) * ps, (3) * ps, steel);
                    }
                    else
                    {
                        RectAt(ox, oy, x + ((x + 4) - x) * ps, feetY + ((top + 1) - feetY) * ps, (1) * ps, (6) * ps, haft);
                        RectAt(ox, oy, x + ((x + 3) - x) * ps, feetY + ((top - 1) - feetY) * ps, (3) * ps, (2) * ps, steel);
                    }
                    break;
                }
                case MapPose.Forage:
                {
                    bool bend = Mathf.Sin(t * 0.8f) > 0f;
                    RectAt(ox, oy, x + ((x + 4) - x) * ps, feetY + ((top + (bend ? 9 : 6)) - feetY) * ps, (3) * ps, (1) * ps, skin);
                    RectAt(ox, oy, x + ((x + 6) - x) * ps, feetY + ((top + (bend ? 9 : 6)) - feetY) * ps, (2) * ps, (2) * ps, new Color(0.62f, 0.46f, 0.26f));
                    break;
                }
                case MapPose.Tend:
                {
                    float poke = Mathf.Sin(t) > 0f ? 1 : 0;
                    RectAt(ox, oy, x + ((x + 4) - x) * ps, feetY + ((top + 6 + poke) - feetY) * ps, (7) * ps, (1) * ps, haft);
                    break;
                }
                case MapPose.Scout:
                {
                    RectAt(ox, oy, x + ((x + 4) - x) * ps, feetY + ((top + 3) - feetY) * ps, (1) * ps, (9) * ps, haft);
                    break;
                }
                case MapPose.SickTent:
                {
                    RectAt(ox, oy, x + ((x - 4) - x) * ps, feetY + ((top + 5) - feetY) * ps, (8) * ps, (2) * ps, new Color(0.90f, 0.88f, 0.82f));
                    break;
                }
            }
            if (sick)
            {
                RectAt(ox, oy, x + ((x + 4) - x) * ps, feetY + ((top - 3) - feetY) * ps, (1) * ps, (3) * ps, new Color(0.95f, 0.35f, 0.30f));
                RectAt(ox, oy, x + ((x + 3) - x) * ps, feetY + ((top - 2) - feetY) * ps, (3) * ps, (1) * ps, new Color(0.95f, 0.35f, 0.30f));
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

        void EnsureGround()
        {
            if (_ground != null) return;
            _ground = NewTex(W, H);
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    int h = ((x * 73856093) ^ (y * 19349663)) & 63;
                    Color c = new Color(0.80f, 0.85f, 0.91f);
                    if (h == 0) c = new Color(0.89f, 0.93f, 0.97f);
                    else if (h == 7) c = new Color(0.75f, 0.81f, 0.88f);
                    else if (h == 21 && (x % 3 == 0)) c = new Color(0.86f, 0.90f, 0.95f);
                    if (y < 30)
                    {
                        c = h < 12 ? new Color(0.60f, 0.66f, 0.76f) : new Color(0.50f, 0.56f, 0.66f);
                        if (h == 40) c = new Color(0.84f, 0.88f, 0.94f);
                        if (y > 26) c = Color.Lerp(c, new Color(0.80f, 0.85f, 0.91f), (y - 26) / 4f);
                    }
                    Set(x, y, c);
                }
            }

            // Paths from the gate to the fire and out to the work areas.
            Path(160, 196, 160, 112);
            Path(160, 112, 48, 112);
            Path(160, 112, 274, 112);
            Path(160, 100, 160, 60);

            // Ridge rocks
            Rock(20, 8, 26, 14);
            Rock(262, 6, 30, 16);
            Rock(70, 14, 18, 10);
            Rock(226, 16, 16, 9);

            // Pines on the left, berry bushes on the right.
            Pine(8, 40);
            Pine(30, 36);
            Pine(52, 44);
            Pine(6, 66);
            Pine(60, 64);
            Pine(4, 92);
            Bush(276, 44);
            Bush(296, 52);
            Bush(262, 60);
            Bush(300, 72);
            Bush(280, 76);

            Cabin(70, 150, new Color(0.50f, 0.33f, 0.20f));
            Cabin(206, 150, new Color(0.46f, 0.30f, 0.19f));
            Smokehouse(236, 118);
            SickTent(140, 156);
            Lookout(150, 8);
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

        void Path(int x0, int y0, int x1, int y1)
        {
            Color c = new Color(0.66f, 0.70f, 0.76f);
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= steps; i++)
            {
                int x = x0 + (x1 - x0) * i / Mathf.Max(1, steps);
                int y = y0 + (y1 - y0) * i / Mathf.Max(1, steps);
                FillG(x - 3, y - 2, 7, 5, c);
            }
        }

        void Rock(int x, int y, int w, int h)
        {
            FillG(x, y + 2, w, h - 2, new Color(0.36f, 0.40f, 0.48f));
            FillG(x + 2, y, w - 4, 3, new Color(0.40f, 0.44f, 0.52f));
            FillG(x + 1, y, w - 2, 2, new Color(0.88f, 0.92f, 0.96f));
        }

        void Pine(int x, int y)
        {
            Color dark = new Color(0.09f, 0.26f, 0.15f);
            Color mid = new Color(0.15f, 0.40f, 0.22f);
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
            FillG(x + 4, y + 1, 6, 1, new Color(0.90f, 0.94f, 0.98f));
        }

        void Bush(int x, int y)
        {
            FillG(x, y + 2, 10, 6, new Color(0.26f, 0.40f, 0.22f));
            FillG(x + 2, y, 6, 3, new Color(0.32f, 0.48f, 0.26f));
            FillG(x + 1, y + 1, 8, 1, new Color(0.88f, 0.92f, 0.96f));
            Set(x + 3, y + 4, new Color(0.74f, 0.20f, 0.18f));
            Set(x + 6, y + 5, new Color(0.80f, 0.26f, 0.16f));
            Set(x + 5, y + 3, new Color(0.58f, 0.18f, 0.30f));
        }

        void Cabin(int x, int y, Color wall)
        {
            Color wallDark = new Color(wall.r * 0.75f, wall.g * 0.75f, wall.b * 0.75f);
            Color roof = new Color(0.30f, 0.22f, 0.18f);
            // shadow
            FillG(x + 2, y + 30, 40, 2, new Color(0.62f, 0.68f, 0.76f));
            // walls with log lines
            FillG(x, y + 12, 40, 18, wall);
            for (int r = 0; r < 4; r++) FillG(x, y + 14 + r * 4, 40, 1, wallDark);
            // roof
            for (int r = 0; r < 12; r++)
            {
                int inset = 11 - r;
                FillG(x - 2 + inset, y + r, 44 - inset * 2, 1, r < 3 ? new Color(0.90f, 0.93f, 0.97f) : roof);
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

        void Lookout(int x, int y)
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
            FillG(x - 2, y, 24, 1, new Color(0.90f, 0.93f, 0.97f));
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
