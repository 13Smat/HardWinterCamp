using HardWinterCamp.Simulation;
using UnityEngine;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Draws pixel-art illustrations for the four Cold Open cards in the same
    /// crisp painted-in-code style as the camp map.
    /// </summary>
    public sealed class ColdOpenView
    {
        const float W = 320f;
        const float H = 140f;
        readonly Texture2D _pixel;

        public ColdOpenView(Texture2D pixel)
        {
            _pixel = pixel;
        }

        public void DrawScene(Rect rect, string sceneKey, float time)
        {
            float sx = rect.width / W;
            float sy = rect.height / H;

            // Night-dusk winter sky gradient
            Fill(rect, sx, sy, 0, 0, W, 62, new Color(0.08f, 0.11f, 0.19f));
            Fill(rect, sx, sy, 0, 40, W, 28, new Color(0.14f, 0.17f, 0.26f));
            Fill(rect, sx, sy, 0, 62, W, H - 62, new Color(0.76f, 0.82f, 0.89f));

            // Distant mountain silhouette
            DrawMountain(rect, sx, sy, 10, 62, 110, 32, new Color(0.16f, 0.20f, 0.30f));
            DrawMountain(rect, sx, sy, 95, 62, 140, 42, new Color(0.13f, 0.17f, 0.26f));
            DrawMountain(rect, sx, sy, 200, 62, 130, 36, new Color(0.15f, 0.19f, 0.28f));

            // Pine treeline along the horizon
            for (int px = 6; px < 312; px += 18)
            {
                if (sceneKey == "arrival" && px > 95 && px < 225) continue;
                DrawPine(rect, sx, sy, px, 46 + (px % 7), new Color(0.08f, 0.18f, 0.13f));
            }

            if (sceneKey == "road")
            {
                DrawRoadScene(rect, sx, sy, time);
            }
            else if (sceneKey == "breakdown")
            {
                DrawBreakdownScene(rect, sx, sy, time);
            }
            else if (sceneKey == "walk")
            {
                DrawWalkScene(rect, sx, sy, time);
            }
            else
            {
                DrawArrivalScene(rect, sx, sy, time);
            }

            // Falling snow across all four cold open scenes
            int flakes = sceneKey == "breakdown" ? 75 : 55;
            Color prev = GUI.color;
            for (int i = 0; i < flakes; i++)
            {
                float speed = 28f + (i % 5) * 9f;
                float fx = ((i * 47 + time * 26f) % W + W) % W;
                float fy = (i * 23 + time * speed) % H;
                GUI.color = new Color(0.96f, 0.98f, 1f, 0.78f);
                GUI.DrawTexture(new Rect(rect.x + fx * sx, rect.y + fy * sy, Mathf.Max(2f, 1.5f * sx), Mathf.Max(2f, 2.2f * sy)), _pixel);
            }
            GUI.color = prev;
        }

        void DrawRoadScene(Rect r, float sx, float sy, float time)
        {
            // Snowy highway cutting left-to-right
            Fill(r, sx, sy, 0, 86, W, 30, new Color(0.46f, 0.51f, 0.59f));
            Fill(r, sx, sy, 0, 84, W, 3, new Color(0.86f, 0.90f, 0.95f));
            Fill(r, sx, sy, 0, 114, W, 4, new Color(0.88f, 0.92f, 0.96f));
            for (int dx = 12; dx < 310; dx += 32)
            {
                Fill(r, sx, sy, dx, 100, 14, 2, new Color(0.82f, 0.76f, 0.44f, 0.55f));
            }

            // Milepost 12 sign
            Fill(r, sx, sy, 266, 68, 3, 18, new Color(0.32f, 0.24f, 0.16f));
            Fill(r, sx, sy, 261, 66, 13, 8, new Color(0.88f, 0.90f, 0.92f));
            Fill(r, sx, sy, 264, 69, 7, 2, new Color(0.18f, 0.22f, 0.28f));

            // Headlight beam
            float tx = 96f + Mathf.Sin(time * 2.2f) * 1.5f;
            Fill(r, sx, sy, tx + 46, 92, 95, 16, new Color(1f, 0.88f, 0.48f, 0.18f));
            Fill(r, sx, sy, tx + 46, 95, 58, 10, new Color(1f, 0.92f, 0.58f, 0.26f));

            // Pickup truck
            DrawTruck(r, sx, sy, tx, 82, false, false, time);
        }

        void DrawBreakdownScene(Rect r, float sx, float sy, float time)
        {
            // Highway with a deep snowdrift on the right
            Fill(r, sx, sy, 0, 92, W, 24, new Color(0.48f, 0.53f, 0.61f));
            Fill(r, sx, sy, 170, 86, 150, 32, new Color(0.84f, 0.89f, 0.95f));
            Fill(r, sx, sy, 180, 82, 140, 10, new Color(0.90f, 0.94f, 0.98f));

            // Stalled pickup with hood raised and steam rising
            DrawTruck(r, sx, sy, 132, 82, true, true, time);

            // Steam curling from open engine bay
            for (int i = 0; i < 4; i++)
            {
                float p = (time * 0.6f + i * 0.25f) % 1f;
                float ex = 172 + p * 12f + Mathf.Sin(time * 2.4f + i) * 2f;
                float ey = 80 - p * 26f;
                float sz = 4f + p * 5f;
                Fill(r, sx, sy, ex, ey, sz, sz * 0.7f, new Color(0.92f, 0.95f, 0.99f, (1f - p) * 0.55f));
            }
        }

        void DrawWalkScene(Rect r, float sx, float sy, float time)
        {
            // Darker twilight wash
            Fill(r, sx, sy, 0, 0, W, H, new Color(0.05f, 0.08f, 0.16f, 0.34f));

            // Footprints behind them
            for (int fp = 18; fp < 118; fp += 12)
            {
                Fill(r, sx, sy, fp, 108 + (fp % 3), 4, 2, new Color(0.56f, 0.62f, 0.72f, 0.75f));
            }

            // Lantern glow pool ahead of David
            float pulse = 0.85f + 0.15f * Mathf.Sin(time * 4f);
            Fill(r, sx, sy, 182, 86, 56, 32, new Color(1f, 0.76f, 0.30f, 0.18f * pulse));
            Fill(r, sx, sy, 192, 94, 28, 18, new Color(1f, 0.86f, 0.46f, 0.28f * pulse));

            // Three single-file silhouettes in the Mercers' coat colors
            // Clara (back), Milo (middle, smaller), David (front with lantern)
            DrawTraveler(r, sx, sy, 128, 104, CampSceneView.CoatColor(1), 1.0f, time, 0.0f);
            DrawTraveler(r, sx, sy, 154, 105, CampSceneView.CoatColor(2), 0.74f, time, 0.8f);
            DrawTraveler(r, sx, sy, 182, 104, CampSceneView.CoatColor(0), 1.05f, time, 1.6f);
            // Lantern in David's hand
            Fill(r, sx, sy, 192, 98, 3, 4, new Color(1f, 0.90f, 0.48f));
        }

        void DrawArrivalScene(Rect r, float sx, float sy, float time)
        {
            // Stars emerging over Ironwood Pass
            int[,] stars = { { 24, 10 }, { 64, 16 }, { 112, 8 }, { 166, 14 }, { 218, 9 }, { 268, 15 }, { 296, 7 } };
            for (int i = 0; i < stars.GetLength(0); i++)
            {
                float tw = 0.55f + 0.45f * Mathf.Sin(time * 2.2f + i * 1.4f);
                Fill(r, sx, sy, stars[i, 0], stars[i, 1], 2, 2, new Color(0.92f, 0.95f, 1f, tw));
            }

            // Two dark abandoned cabins in the clearing
            DrawCabinSilhouette(r, sx, sy, 92, 68);
            DrawCabinSilhouette(r, sx, sy, 188, 68);

            // Cold stone fire ring in center
            Fill(r, sx, sy, 150, 98, 20, 6, new Color(0.32f, 0.35f, 0.42f));
            Fill(r, sx, sy, 153, 99, 14, 4, new Color(0.20f, 0.22f, 0.28f));

            // Small Mercers arriving from the bottom path with lantern
            Fill(r, sx, sy, 144, 110, 32, 18, new Color(1f, 0.78f, 0.32f, 0.20f));
            DrawTraveler(r, sx, sy, 148, 124, CampSceneView.CoatColor(1), 0.9f, time, 0.2f);
            DrawTraveler(r, sx, sy, 160, 125, CampSceneView.CoatColor(2), 0.68f, time, 1.0f);
            DrawTraveler(r, sx, sy, 172, 123, CampSceneView.CoatColor(0), 0.95f, time, 1.8f);
        }

        void DrawTruck(Rect r, float sx, float sy, float x, float y, bool hoodUp, bool hazards, float time)
        {
            // Truck body (weathered forest-blue pickup)
            Color body = new Color(0.24f, 0.36f, 0.48f);
            Color cab = new Color(0.20f, 0.30f, 0.42f);
            Fill(r, sx, sy, x, y + 8, 46, 10, body);
            Fill(r, sx, sy, x + 12, y, 18, 9, cab);
            Fill(r, sx, sy, x + 15, y + 2, 12, 5, new Color(0.68f, 0.78f, 0.88f));
            // Snow on roof
            Fill(r, sx, sy, x + 11, y - 1, 20, 2, new Color(0.92f, 0.95f, 0.98f));
            // Raised hood
            if (hoodUp)
            {
                Fill(r, sx, sy, x + 30, y + 2, 12, 3, body);
                Fill(r, sx, sy, x + 32, y + 5, 10, 4, new Color(0.14f, 0.16f, 0.20f));
            }
            // Wheels
            Fill(r, sx, sy, x + 7, y + 15, 8, 6, new Color(0.12f, 0.13f, 0.16f));
            Fill(r, sx, sy, x + 32, y + 15, 8, 6, new Color(0.12f, 0.13f, 0.16f));
            // Headlights / hazards
            if (hazards)
            {
                bool blink = Mathf.Sin(time * 6.5f) > 0f;
                if (blink)
                {
                    Fill(r, sx, sy, x - 1, y + 10, 3, 3, new Color(1f, 0.62f, 0.14f));
                    Fill(r, sx, sy, x + 44, y + 10, 3, 3, new Color(1f, 0.62f, 0.14f));
                    Fill(r, sx, sy, x + 42, y + 7, 10, 9, new Color(1f, 0.62f, 0.14f, 0.26f));
                }
            }
            else
            {
                Fill(r, sx, sy, x + 44, y + 10, 3, 3, new Color(1f, 0.92f, 0.56f));
                Fill(r, sx, sy, x - 1, y + 10, 2, 3, new Color(0.88f, 0.22f, 0.18f));
            }
        }

        void DrawTraveler(Rect r, float sx, float sy, float x, float feetY, Color coat, float scale, float time, float phase)
        {
            float bob = Mathf.Sin(time * 5f + phase) > 0f ? -1f : 0f;
            float h = 14f * scale;
            float w = 7f * scale;
            float top = feetY - h + bob;
            Fill(r, sx, sy, x - w * 0.5f, feetY - 1, w, 2, new Color(0.42f, 0.48f, 0.56f, 0.6f));
            Fill(r, sx, sy, x - w * 0.4f, top + h * 0.65f, w * 0.8f, h * 0.35f, new Color(0.18f, 0.20f, 0.26f));
            Fill(r, sx, sy, x - w * 0.5f, top + h * 0.28f, w, h * 0.42f, coat);
            Fill(r, sx, sy, x - w * 0.35f, top, w * 0.7f, h * 0.30f, new Color(0.92f, 0.76f, 0.60f));
            Fill(r, sx, sy, x - w * 0.38f, top, w * 0.76f, h * 0.14f, new Color(coat.r * 0.8f, coat.g * 0.8f, coat.b * 0.8f));
        }

        void DrawCabinSilhouette(Rect r, float sx, float sy, float x, float y)
        {
            Fill(r, sx, sy, x, y + 10, 40, 18, new Color(0.34f, 0.24f, 0.17f));
            for (int row = 0; row < 10; row++)
            {
                float inset = 9 - row;
                Fill(r, sx, sy, x - 2 + inset, y + row, 44 - inset * 2, 1.2f, row < 3 ? new Color(0.88f, 0.92f, 0.96f) : new Color(0.22f, 0.17f, 0.15f));
            }
            // Dark unlit windows & door
            Fill(r, sx, sy, x + 17, y + 17, 6, 11, new Color(0.16f, 0.11f, 0.08f));
            Fill(r, sx, sy, x + 6, y + 16, 6, 5, new Color(0.14f, 0.18f, 0.24f));
            Fill(r, sx, sy, x + 28, y + 16, 6, 5, new Color(0.14f, 0.18f, 0.24f));
        }

        void DrawMountain(Rect r, float sx, float sy, float x, float baseY, float width, float height, Color c)
        {
            int steps = 10;
            for (int i = 0; i < steps; i++)
            {
                float frac = (float)(i + 1) / steps;
                float w = width * frac;
                float yy = baseY - height * (1f - frac);
                Fill(r, sx, sy, x + (width - w) * 0.5f, yy, w, height / steps + 1f, c);
            }
        }

        void DrawPine(Rect r, float sx, float sy, float x, float y, Color c)
        {
            Fill(r, sx, sy, x + 4, y + 14, 2, 5, new Color(0.22f, 0.16f, 0.12f));
            Fill(r, sx, sy, x + 2, y + 2, 6, 5, c);
            Fill(r, sx, sy, x + 1, y + 6, 8, 5, c);
            Fill(r, sx, sy, x, y + 10, 10, 5, c);
            Fill(r, sx, sy, x + 2, y + 1, 6, 1.5f, new Color(0.84f, 0.89f, 0.95f));
        }

        void Fill(Rect r, float sx, float sy, float x, float y, float w, float h, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x + x * sx, r.y + y * sy, w * sx, h * sy), _pixel);
            GUI.color = prev;
        }
    }
}
