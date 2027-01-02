using System.Collections.Generic;
using HardWinterCamp.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Manages the 3D winter camp scene, smooth orbit/zoom camera, day/dusk/night lighting,
    /// NavMesh-driven articulated survivors, world-to-screen name tags, and FPS tracking.
    /// </summary>
    public sealed class Camp3DController : MonoBehaviour
    {
        Camp3DAssets _assets;
        Camp3DEnvironment _env;
        Volume _postVolume;
        Camera _cam;

        OrbitCameraState _camTarget = OrbitCameraState.DefaultOverview();
        OrbitCameraState _camCurrent = OrbitCameraState.DefaultOverview();
        bool _orbitDragging;
        Vector3 _lastMousePos;

        readonly Dictionary<int, SurvivorAvatar3D> _avatars = new Dictionary<int, SurvivorAvatar3D>();
        GameState _lastSyncedState;
        bool _active3D;
        float _nightOverride = -1f;

        // Rolling FPS tracker
        float _fpsAccum;
        int _fpsFrames;
        public float CurrentFps { get; private set; } = 60f;

        public bool IsActive3D { get { return _active3D; } }

        public bool IsSettled
        {
            get
            {
                if (!_active3D) return true;
                foreach (var kv in _avatars)
                {
                    if (kv.Value != null && kv.Value.IsWalking) return false;
                }
                return true;
            }
        }

        public void EnsureBuilt()
        {
            if (_env != null) return;

            _assets = Resources.Load<Camp3DAssets>("Camp3DAssets");
            if (_assets == null)
            {
                Debug.LogError("Camp3DAssets not found in Resources. Run Hard Winter Camp > Setup URP and 3D Art Assets.");
                return;
            }

            _env = Camp3DEnvironmentBuilder.Build(_assets);

            var volGo = new GameObject("Camp3D_PostVolume");
            volGo.transform.SetParent(_env.Root.transform, false);
            _postVolume = volGo.AddComponent<Volume>();
            _postVolume.isGlobal = true;
            _postVolume.priority = 10f;
            _postVolume.sharedProfile = _assets.PostProcessProfile;

            _cam = Camera.main;
            ApplyCameraTransform();
            Set3DActive(false);
        }

        public void Set3DActive(bool active)
        {
            if (active && _env == null)
            {
                EnsureBuilt();
            }
            _active3D = active && _env != null;

            if (_env != null && _env.Root != null)
            {
                _env.Root.SetActive(_active3D);
            }

            _cam = Camera.main;
            if (_cam != null)
            {
                var uac = _cam.GetUniversalAdditionalCameraData();
                if (_active3D)
                {
                    _cam.orthographic = false;
                    _cam.fieldOfView = 40f;
                    _cam.nearClipPlane = 0.25f;
                    _cam.farClipPlane = 260f;
                    _cam.clearFlags = CameraClearFlags.Skybox;
                    if (_assets != null && _assets.SkyboxWinter != null)
                    {
                        RenderSettings.skybox = _assets.SkyboxWinter;
                    }
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.ExponentialSquared;
                    if (uac != null)
                    {
                        uac.renderPostProcessing = true;
                        uac.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                    }
                    ApplyCameraTransform();
                }
                else
                {
                    _cam.orthographic = true;
                    _cam.clearFlags = CameraClearFlags.SolidColor;
                    _cam.backgroundColor = new Color(0.08f, 0.11f, 0.16f);
                    RenderSettings.fog = false;
                    if (uac != null)
                    {
                        uac.renderPostProcessing = false;
                    }
                }
            }
        }

        public void SetCameraPreset(string arg)
        {
            if (string.IsNullOrEmpty(arg))
            {
                _camTarget = OrbitCameraState.DefaultOverview();
                _camCurrent = _camTarget;
                ApplyCameraTransform();
                return;
            }

            string lower = arg.Trim().ToLowerInvariant();
            if (lower == "reset" || lower == "default" || lower == "overview")
            {
                _camTarget = OrbitCameraState.DefaultOverview();
            }
            else if (lower == "closeup" || lower == "close" || lower == "fire")
            {
                _camTarget = OrbitCameraState.CloseUpFire();
            }
            else if (lower == "orbit" || lower == "side")
            {
                _camTarget = OrbitCameraState.OrbitAngle();
            }
            else if (lower == "high")
            {
                _camTarget = OrbitCameraState.HighOverview();
            }
            else
            {
                string[] parts = lower.Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                var s = _camTarget;
                if (parts.Length >= 1 && float.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float yaw)) s.YawDeg = yaw;
                if (parts.Length >= 2 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pitch)) s.PitchDeg = pitch;
                if (parts.Length >= 3 && float.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float dist)) s.Distance = dist;
                if (parts.Length >= 4 && float.TryParse(parts[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float tx)) s.TargetX = tx;
                if (parts.Length >= 5 && float.TryParse(parts[4], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float tz)) s.TargetZ = tz;
                _camTarget = OrbitCameraMath.ClampState(s);
            }

            _camCurrent = _camTarget;
            ApplyCameraTransform();
        }

        bool _walkMetricsRecording;

        public void SetWalkMetricsRecording(bool active, bool reset)
        {
            _walkMetricsRecording = active;
            foreach (var kv in _avatars)
            {
                if (kv.Value != null) kv.Value.SetWalkMetricsRecording(active, reset);
            }
        }

        public string BuildWalkMetricsJson()
        {
            var trackers = new List<WalkMetricsTracker>();
            var sb = new System.Text.StringBuilder();
            sb.Append("{\"survivors\":[");
            bool first = true;
            foreach (var kv in _avatars)
            {
                if (kv.Value == null || kv.Value.WalkMetrics == null) continue;
                trackers.Add(kv.Value.WalkMetrics);
                if (!first) sb.Append(",");
                first = false;
                sb.Append(kv.Value.WalkMetrics.Summarize().ToJson());
            }
            sb.Append("],\"aggregate\":");
            sb.Append(WalkMetricsTracker.Aggregate("All", trackers).ToJson());
            sb.Append("}");
            return sb.ToString();
        }

        public string BuildWalkTraceCsv()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("name,t,speed,lfx,lfy,lfz,rfx,rfy,rfz,lsag,rsag,shyaw,hipsy,rootdelta,animspeed,modeloffcm");
            foreach (var kv in _avatars)
            {
                if (kv.Value == null || kv.Value.WalkMetrics == null) continue;
                var lines = kv.Value.WalkMetrics.TraceLines;
                for (int i = 0; i < lines.Count; i++)
                {
                    sb.Append(kv.Value.DisplayName).Append(",").AppendLine(lines[i]);
                }
            }
            return sb.ToString();
        }

        public void SetNightOverride(float amount)
        {
            _nightOverride = amount;
        }


        void ApplyBuildingVisuals(GameState state)
        {
            if (_env.Smokehouse != null)
                _env.Smokehouse.SetActive(CampBuildingVisuals.ShowSmokehouse(state));
            if (_env.CabinInsulation != null)
                _env.CabinInsulation.SetActive(CampBuildingVisuals.ShowCabinInsulation(state));
            foreach (var kv in _env.Structures)
            {
                if (kv.Key == BuildingId.Smokehouse || kv.Value == null) continue;
                kv.Value.SetActive(CampBuildingVisuals.IsShown(state, kv.Key));
            }
            GameObject garden;
            if (_env.Structures.TryGetValue(BuildingId.GardenPlot, out garden) && garden != null)
            {
                bool summer = CampBuildingVisuals.GardenFor(state) == GardenVariant.Summer;
                Transform winterBeds = garden.transform.Find("GardenWinter");
                if (winterBeds != null) winterBeds.gameObject.SetActive(!summer);
                if (_env.GardenSummer != null) _env.GardenSummer.SetActive(summer);
            }
            if (_env.WoodpileRows != null)
            {
                int rows = CampBuildingVisuals.WoodpileRows(state.Wood);
                for (int i = 0; i < _env.WoodpileRows.Length; i++)
                {
                    if (_env.WoodpileRows[i] != null)
                        _env.WoodpileRows[i].SetActive(i < rows);
                }
            }
        }

        public void SyncState(GameState state, float duskWarmth, float nightAmount, bool modalOpen, bool allowInput)
        {
            if (!_active3D || state == null || _env == null) return;

            ApplyBuildingVisuals(state);

            bool newSim = _lastSyncedState != state;
            _lastSyncedState = state;

            MapPlacement placement = CampSceneLayout.Place(state);
            var aliveIds = new HashSet<int>();
            for (int i = 0; i < placement.People.Count; i++)
            {
                MapPerson p = placement.People[i];
                aliveIds.Add(p.Id);
                if (!_avatars.TryGetValue(p.Id, out SurvivorAvatar3D av) || av == null)
                {
                    Color coat = CampSceneView.CoatColor(p.ColorIndex);
                    av = SurvivorAvatar3D.Create(p, _assets, coat, _env.Root.transform);
                    _avatars[p.Id] = av;
                    if (_walkMetricsRecording) av.SetWalkMetricsRecording(true, true);
                }
                av.SyncFromLayout(p, false);
            }

            // Remove avatars of survivors no longer alive/present
            var toRemove = new List<int>();
            foreach (var kv in _avatars)
            {
                if (!aliveIds.Contains(kv.Key))
                {
                    if (kv.Value != null) Destroy(kv.Value.gameObject);
                    toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++) _avatars.Remove(toRemove[i]);

            float effectiveNight = _nightOverride >= 0f ? Mathf.Clamp01(_nightOverride) : nightAmount;
            float effectiveDusk = _nightOverride >= 0f ? Mathf.Clamp01(1f - Mathf.Abs(_nightOverride - 0.5f) * 2f) * 0.4f : duskWarmth;
            UpdateLightingAndWeather(state, effectiveDusk, effectiveNight);

            if (allowInput && !modalOpen)
            {
                HandleCameraInput();
            }
            else
            {
                _orbitDragging = false;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f)
            {
                _fpsAccum += dt;
                _fpsFrames++;
                if (_fpsAccum >= 0.5f)
                {
                    CurrentFps = _fpsFrames / _fpsAccum;
                    _fpsAccum = 0f;
                    _fpsFrames = 0;
                }
            }

            if (!_active3D || _env == null) return;

            _camCurrent = OrbitCameraMath.StepSmooth(_camCurrent, _camTarget, Mathf.Min(dt, 0.05f), 8.5f);
            ApplyCameraTransform();
        }

        void HandleCameraInput()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Mouse orbit with right or middle button drag
            if (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2))
            {
                _orbitDragging = true;
                _lastMousePos = Input.mousePosition;
            }
            else if (!Input.GetMouseButton(1) && !Input.GetMouseButton(2))
            {
                _orbitDragging = false;
            }

            if (_orbitDragging)
            {
                Vector3 delta = Input.mousePosition - _lastMousePos;
                _lastMousePos = Input.mousePosition;
                _camTarget = OrbitCameraMath.ApplyOrbit(_camTarget, delta.x * 0.28f, -delta.y * 0.22f);
            }

            // Mouse wheel zoom
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _camTarget = OrbitCameraMath.ApplyZoom(_camTarget, scroll, 2.4f);
            }

            // Keyboard orbit (Q/E), pan (WASD / Arrows), reset (R), presets (1/2/3)
            float keyYaw = 0f;
            if (Input.GetKey(KeyCode.Q)) keyYaw -= 55f * dt;
            if (Input.GetKey(KeyCode.E)) keyYaw += 55f * dt;
            if (Mathf.Abs(keyYaw) > 0.001f)
            {
                _camTarget = OrbitCameraMath.ApplyOrbit(_camTarget, keyYaw, 0f);
            }

            float panX = 0f;
            float panZ = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) panX -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) panX += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) panZ += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) panZ -= 1f;
            if (Mathf.Abs(panX) > 0.01f || Mathf.Abs(panZ) > 0.01f)
            {
                _camTarget = OrbitCameraMath.ApplyPan(_camTarget, panX, panZ, 12f, dt);
            }

            if (Input.GetKeyDown(KeyCode.R)) _camTarget = OrbitCameraState.DefaultOverview();
            if (Input.GetKeyDown(KeyCode.Alpha1)) _camTarget = OrbitCameraState.DefaultOverview();
            if (Input.GetKeyDown(KeyCode.Alpha2)) _camTarget = OrbitCameraState.CloseUpFire();
            if (Input.GetKeyDown(KeyCode.Alpha3)) _camTarget = OrbitCameraState.OrbitAngle();
        }

        void ApplyCameraTransform()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            OrbitCameraMath.ComputeEyePosition(_camCurrent, out float ex, out float ey, out float ez);
            _cam.transform.position = new Vector3(ex, ey, ez);
            _cam.transform.LookAt(new Vector3(_camCurrent.TargetX, 1.2f, _camCurrent.TargetZ), Vector3.up);
        }

        void UpdateLightingAndWeather(GameState state, float duskWarmth, float nightAmount)
        {
            bool storm = state.TodayStorm || (state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Storm);

            // Sun / moonlight
            if (_env.SunLight != null)
            {
                Color dayCol = storm ? new Color(0.76f, 0.82f, 0.90f) : new Color(0.95f, 0.96f, 1.0f);
                Color duskCol = new Color(1.0f, 0.62f, 0.34f);
                Color nightCol = new Color(0.42f, 0.56f, 0.82f);

                Color c = Color.Lerp(dayCol, duskCol, duskWarmth);
                c = Color.Lerp(c, nightCol, nightAmount);
                _env.SunLight.color = c;

                float dayInt = storm ? 1.25f : 1.95f;
                float duskInt = 1.25f;
                float nightInt = 0.36f;
                float inten = Mathf.Lerp(dayInt, duskInt, duskWarmth);
                inten = Mathf.Lerp(inten, nightInt, nightAmount);
                _env.SunLight.intensity = inten;

                float sunPitch = Mathf.Lerp(34f, 14f, Mathf.Max(duskWarmth, nightAmount * 0.6f));
                float sunYaw = Mathf.Lerp(-38f, -110f, Mathf.Clamp01(duskWarmth * 0.5f + nightAmount * 0.8f));
                _env.SunLight.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);
            }

            // Ambient & fog
            Color dayFog = storm ? new Color(0.56f, 0.62f, 0.70f) : new Color(0.70f, 0.78f, 0.88f);
            Color duskFog = new Color(0.46f, 0.34f, 0.36f);
            Color nightFog = new Color(0.06f, 0.09f, 0.16f);
            Color fogCol = Color.Lerp(Color.Lerp(dayFog, duskFog, duskWarmth), nightFog, nightAmount);
            RenderSettings.fogColor = fogCol;
            RenderSettings.fogDensity = storm ? 0.022f : Mathf.Lerp(0.011f, 0.017f, nightAmount);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(new Color(0.44f, 0.50f, 0.60f), new Color(0.08f, 0.12f, 0.22f), nightAmount);

            if (_assets != null && _assets.SkyboxWinter != null)
            {
                _assets.SkyboxWinter.SetFloat("_Exposure", Mathf.Lerp(0.95f, 0.18f, nightAmount));
            }

            // Flickering campfire light (brighter & warmer at night)
            if (_env.FireLight != null)
            {
                float warmthFactor = Mathf.Clamp01(state.Warmth / 100f);
                float flicker = 1f + Mathf.Sin(Time.time * 9.5f) * 0.07f + Mathf.Sin(Time.time * 17.3f) * 0.04f;
                float baseInt = Mathf.Lerp(2.4f, 6.2f, nightAmount) * (0.45f + 0.55f * warmthFactor);
                _env.FireLight.intensity = baseInt * flicker;
                _env.FireLight.range = Mathf.Lerp(17f, 24f, nightAmount);
            }

            // Cabin windows: subdued cool reflective glass in daylight, cozy warm amber glow at dusk/night
            if (_assets != null && _assets.WarmWindow != null)
            {
                float litT = Mathf.Clamp01(Mathf.Max(duskWarmth * 0.85f, nightAmount));
                Color dayGlass = new Color(0.22f, 0.28f, 0.34f);
                Color nightGlass = new Color(0.95f, 0.70f, 0.32f);
                _assets.WarmWindow.SetColor("_BaseColor", Color.Lerp(dayGlass, nightGlass, litT));
                float winGlow = Mathf.Lerp(0.03f, 2.4f, litT * litT);
                _assets.WarmWindow.SetColor("_EmissionColor", new Color(1.0f, 0.60f, 0.20f) * winGlow);
            }

            // Snowfall intensity
            if (_env.SnowParticles != null)
            {
                var em = _env.SnowParticles.emission;
                em.rateOverTime = storm ? 260f : 65f;
                var vel = _env.SnowParticles.velocityOverLifetime;
                vel.x = storm ? new ParticleSystem.MinMaxCurve(-5.5f, -3.2f) : new ParticleSystem.MinMaxCurve(-0.9f, -0.2f);
            }
        }

        /// <summary>
        /// Draws crisp IMGUI name tags over each 3D survivor and returns the survivor ID under the mouse cursor (-1 if none).
        /// </summary>
        public int DrawNameTagsAndPickHover(Texture2D pixel, int externalHoverId, float uiScale, float maxGuiX)
        {
            if (!_active3D || _cam == null || pixel == null) return -1;

            int picked = -1;
            Vector2 mouseGui = Event.current != null ? Event.current.mousePosition : new Vector2(-999f, -999f);
            TextAnchor prevAlign = GUI.skin.label.alignment;
            int prevSize = GUI.skin.label.fontSize;
            Color prevColor = GUI.color;

            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 12;

            foreach (var kv in _avatars)
            {
                SurvivorAvatar3D av = kv.Value;
                if (av == null) continue;

                Vector3 sp = _cam.WorldToScreenPoint(av.HeadWorldPosition);
                if (sp.z <= 0.5f) continue;

                // Convert Unity screen coords (bottom-left) to IMGUI coords (top-left)
                float invScale = uiScale > 0.01f ? (1f / uiScale) : 1f;
                float gx = sp.x * invScale;
                float gy = (Screen.height - sp.y) * invScale;
                if (gx > maxGuiX || gy < 54f || gy > (Screen.height * invScale) - 62f) continue;
                float w = Mathf.Max(56f, av.DisplayName.Length * 7.8f + 16f);
                float h = 20f;
                Rect r = new Rect(gx - w * 0.5f, gy - h, w, h);

                // Pick hover if mouse is near tag or body below it
                Rect hitRect = new Rect(r.x - 10f, r.y - 4f, r.width + 20f, r.height + 54f);
                if (hitRect.Contains(mouseGui))
                {
                    picked = av.SurvivorId;
                }

                bool highlight = (av.SurvivorId == externalHoverId || av.SurvivorId == picked);

                GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.80f);
                GUI.DrawTexture(r, pixel);
                if (highlight)
                {
                    GUI.color = new Color(0.96f, 0.72f, 0.30f, 0.96f);
                    GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), pixel);
                }
                if (av.IsSick)
                {
                    GUI.color = new Color(0.90f, 0.35f, 0.28f);
                    GUI.DrawTexture(new Rect(r.x, r.y, 3f, r.height), pixel);
                }
                GUI.color = Color.white;
                GUI.Label(r, av.DisplayName);
            }

            GUI.color = prevColor;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontSize = prevSize;
            return picked;
        }
    }
}
