using System;
using System.Collections.Generic;
using System.IO;
using HardWinterCamp.Simulation;
using UnityEngine;

namespace HardWinterCamp.Presentation
{
    public sealed class GameController : MonoBehaviour
    {
        enum ScreenId
        {
            Menu,
            ColdOpen,
            Play
        }

        GameSim _sim;
        CampSceneView _scene;
        Camp3DController _camp3D;
        bool _use3DView = true;
        CampViewPreference _viewPreference = new CampViewPreference();
        string _viewPreferencePath;
        GameState _menuPreviewState;
        ColdOpenView _coldOpenView;
        CampAudioEngine _audio;
        int _coldOpenIndex;
        bool _settingsOpen;
        Telemetry _telemetry;
        PlayerProfile _profile;
        ScreenId _screen = ScreenId.Menu;
        string _status = "";
        int _logStart;
        int _logSeenCount = -1;
        string _logSeenLast;
        GameSim _logSeenSim;
        Texture2D _pixel;
        readonly Dictionary<string, Texture2D> _tiles = new Dictionary<string, Texture2D>();
        string _savePath;
        string _profilePath;
        string _endingsPath;
        EndingsProgress _endings = new EndingsProgress();
        bool _endingsOpen;
        bool _lastRunNewEnding;
        string _telemetryPath;

        internal string DataRoot { get; private set; }
        internal bool StorageReady { get; private set; }

        const string FullscreenPref = "hwc.display.fullscreen";
        bool _fullscreen = true;
        bool _displayApplied;

        void ApplyStartupDisplay()
        {
            if (_displayApplied || PlaytestLaunch.AutoEnabled)
            {
                _displayApplied = true;
                return;
            }
            _displayApplied = true;
            // Stale Screenmanager prefs from earlier builds can force 1280x720 windowed.
            // Until the player uses the new toggle, the default is borderless fullscreen.
            bool fullscreen = true;
            if (PlayerPrefs.HasKey(FullscreenPref))
            {
                fullscreen = PlayerPrefs.GetInt(FullscreenPref, 1) != 0;
            }
            ApplyDisplay(fullscreen);
        }

        void Update()
        {
            HandleDisplayKeys();
            HandleHudPanelKey();
            if (_camp3D != null)
            {
                bool show3D = Wants3D();
                if (_camp3D.IsActive3D != show3D)
                {
                    _camp3D.Set3DActive(show3D);
                }
                if (show3D && _screen != ScreenId.Play)
                {
                    // The menu and intro sit over the live camp; camera controls stay off.
                    _camp3D.SyncState(BackdropState(), 0f, 0.08f, true, false);
                }
                else if (show3D)
                {
                    float dw, na;
                    bool tr;
                    ComputeCampNight(_sim.State, out dw, out na, out tr);
                    _camp3D.SyncState(_sim.State, dw, na, _modalOpen, !_modalOpen && !_buildOpen && !_logOpen);
                }
            }
            if (!PlaytestLaunch.AutoEnabled)
            {
                if (_screen == ScreenId.ColdOpen)
                {
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        PlayClick();
                        SkipColdOpen();
                    }
                    else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                    {
                        PlayClick();
                        AdvanceColdOpen();
                    }
                }
                else if (_screen == ScreenId.Menu && (_settingsOpen || _endingsOpen) && Input.GetKeyDown(KeyCode.Escape))
                {
                    PlayClick();
                    _settingsOpen = false;
                    _endingsOpen = false;
                }
                else if (_screen == ScreenId.Play && Input.GetKeyDown(KeyCode.Escape))
                {
                    PlayClick();
                    if (_settingsOpen)
                    {
                        _settingsOpen = false;
                    }
                    else if (_confirmRestart)
                    {
                        _confirmRestart = false;
                    }
                    else if (_logOpen)
                    {
                        _logOpen = false;
                    }
                    else if (_sim != null && _sim.State.Phase != DayPhase.Won && _sim.State.Phase != DayPhase.Lost)
                    {
                        _pauseOpen = !_pauseOpen;
                    }
                }
            }
            if (_audio != null)
            {
                _audio.UpdateMix(_sim != null ? _sim.State : null, _screen == ScreenId.Menu, _screen == ScreenId.ColdOpen, Time.unscaledDeltaTime);
            }
        }

        void HandleDisplayKeys()
        {
            if (PlaytestLaunch.AutoEnabled)
            {
                return;
            }
            // Read keys here rather than in OnGUI: the player does not deliver F11
            // as an IMGUI KeyDown, so the old OnGUI check never toggled.
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            bool altEnter = alt && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter));
            if (Input.GetKeyDown(KeyCode.F11) || altEnter)
            {
                SetFullscreen(!_fullscreen);
            }
        }

        void SetFullscreen(bool fullscreen)
        {
            ApplyDisplay(fullscreen);
            PlayerPrefs.SetInt(FullscreenPref, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        void ApplyDisplay(bool fullscreen)
        {
            _fullscreen = fullscreen;
            if (fullscreen)
            {
                int w = Display.main.systemWidth;
                int h = Display.main.systemHeight;
                if (w < 640) w = Screen.currentResolution.width;
                if (h < 480) h = Screen.currentResolution.height;
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        void Awake()
        {
            string root;
            string storageError;
            if (!PlaytestLaunch.TryResolveDataRoot(Application.persistentDataPath, out root, out storageError))
            {
                StorageReady = false;
                Debug.LogError("Hard Winter Camp playtest storage refused: " + storageError);
                Application.Quit();
                return;
            }
            DataRoot = root;
            StorageReady = true;
            Directory.CreateDirectory(root);
            _savePath = Path.Combine(root, "hard-winter-camp-save.json");
            _profilePath = Path.Combine(root, "hard-winter-camp-profile.txt");
            _endingsPath = Path.Combine(root, "hard-winter-camp-endings.json");
            _endings = EndingsProgress.Load(_endingsPath);
            _telemetryPath = Path.Combine(root, "hard-winter-camp-telemetry.jsonl");
            _viewPreferencePath = Path.Combine(root, CampViewPreference.FileName);
            string viewWarning;
            _viewPreference = CampViewPreference.Load(_viewPreferencePath, out viewWarning);
            _use3DView = _viewPreference.Use3D;
            if (viewWarning != null) Debug.LogWarning("Could not load or save camp view setting: " + viewWarning);
            _hudPanelPath = Path.Combine(root, HudPanelState.FileName);
            LoadHudPanelState();
            _profile = PlayerProfile.LoadOrCreate(_profilePath);
            _profile.HasSave = File.Exists(_savePath);
            _telemetry = new Telemetry(
                new FileTelemetrySink(_telemetryPath),
                _profile.InstallId,
                _profile.TrackingEnabled,
                _profile.RunCount,
                () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            _telemetry.StartSession();
            _pixel = MakeColor(Color.white);
            _scene = new CampSceneView(_pixel);
            _coldOpenView = new ColdOpenView(_pixel);
            _audio = gameObject.GetComponent<CampAudioEngine>();
            if (_audio == null) _audio = gameObject.AddComponent<CampAudioEngine>();
            _audio.Initialize();
            _camp3D = gameObject.GetComponent<Camp3DController>();
            if (_camp3D == null) _camp3D = gameObject.AddComponent<Camp3DController>();
            _camp3D.EnsureBuilt();
            ApplyStartupDisplay();
            if (!PlaytestLaunch.AutoEnabled)
            {
                _textSize = PlayerPrefs.GetInt(TextSizePref, 0) == 1 ? TextSizeMode.Large : TextSizeMode.Normal;
            }
        }

        void OnApplicationQuit()
        {
            PersistProfile();
            if (_telemetry != null)
            {
                _telemetry.EndSession();
            }
        }

        void OnDestroy()
        {
            foreach (Texture2D tex in _jobIcons.Values)
            {
                Destroy(tex);
            }
            _jobIcons.Clear();
            if (_telemetry != null && _telemetry.SessionOpen)
            {
                PersistProfile();
                _telemetry.EndSession();
            }
        }

        float _uiScale = 1f;
        float _vw = 1280f;
        float _vh = 720f;

        bool _playtestUiHidden;

        internal void SetPlaytestUiHidden(bool hidden)
        {
            _playtestUiHidden = hidden;
        }

        void OnGUI()
        {
            if (_playtestUiHidden) return;
            _uiScale = CampUiLayout.UiScale(Screen.width, Screen.height);
            _vw = Screen.width / _uiScale;
            _vh = Screen.height / _uiScale;
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(_uiScale, _uiScale, 1f));
            GUI.skin.label.fontSize = Fs(16);
            GUI.skin.button.fontSize = Fs(15);
            GUI.skin.box.fontSize = Fs(16);
            if (!Active3DView())
            {
                DrawBackdrop();
            }
            else if (_screen != ScreenId.Play)
            {
                Fill(new Rect(0f, 0f, _vw, _vh), new Color(0.04f, 0.06f, 0.10f, 0.28f));
            }
            if (_screen == ScreenId.Menu)
            {
                DrawMenu();
            }
            else if (_screen == ScreenId.ColdOpen)
            {
                DrawColdOpen();
            }
            else
            {
                DrawPlay();
            }
            GUI.matrix = previousMatrix;
        }

        Vector2 GuiMouse()
        {
            Vector2 m = Event.current.mousePosition;
            float vx, vy;
            CampUiLayout.GuiEventToVirtual(m.x, m.y, out vx, out vy);
            return new Vector2(vx, vy);
        }

        internal bool SceneSettled
        {
            get
            {
                if (_use3DView && _camp3D != null && _camp3D.IsActive3D) return _camp3D.IsSettled;
                return _scene == null || _scene.IsSettled;
            }
        }

        internal bool Use3DView { get { return _use3DView; } }
        internal float Current3DFps { get { return _camp3D != null ? _camp3D.CurrentFps : (Time.smoothDeltaTime > 0f ? 1f / Time.smoothDeltaTime : 0f); } }

        bool Wants3D()
        {
            return _use3DView && (_screen != ScreenId.Play || _sim != null);
        }

        GameState BackdropState()
        {
            if (_sim != null) return _sim.State;
            if (_menuPreviewState == null)
            {
                try
                {
                    if (!string.IsNullOrEmpty(_savePath) && File.Exists(_savePath))
                        _menuPreviewState = GameSim.Load(File.ReadAllText(_savePath)).State;
                }
                catch (Exception)
                {
                    _menuPreviewState = null;
                }
                if (_menuPreviewState == null)
                    _menuPreviewState = GameSim.NewRun(1, 1, DifficultyMode.Story).State;
            }
            return _menuPreviewState;
        }

        internal void Set3DView(bool enabled)
        {
            _use3DView = enabled;
            if (_camp3D != null)
            {
                _camp3D.Set3DActive(Wants3D());
            }
        }

        void SaveViewPreference()
        {
            string warning;
            _viewPreference.Save(_viewPreferencePath, out warning);
            if (warning != null) Debug.LogWarning("Could not save camp view setting: " + warning);
        }

        internal void ChooseViewForPlaytest(bool enabled)
        {
            ChooseView(enabled);
        }

        void ChooseView(bool enabled)
        {
            _viewPreference.Choose(enabled);
            SaveViewPreference();
            Set3DView(enabled);
        }

        internal void SetCamera3D(string arg)
        {
            if (_camp3D != null) _camp3D.SetCameraPreset(arg);
        }

        internal void SetNightPreview3D(float amount)
        {
            if (_camp3D != null) _camp3D.SetNightOverride(amount);
        }

        internal void SetWalkMetrics3D(bool active, bool reset)
        {
            if (_camp3D != null) _camp3D.SetWalkMetricsRecording(active, reset);
        }

        internal string GetWalkMetricsJson3D()
        {
            return _camp3D != null ? _camp3D.BuildWalkMetricsJson() : "{\"survivors\":[],\"aggregate\":{}}";
        }
        internal string GetWalkTraceCsv3D()
        {
            return _camp3D != null ? _camp3D.BuildWalkTraceCsv() : "";
        }

        internal string ScreenName
        {
            get { return _screen.ToString(); }
        }

        const string TextSizePref = "hwc_text_size";
        bool _pauseOpen;
        TextSizeMode _textSize = TextSizeMode.Normal;

        internal bool IsPauseOpen { get { return _pauseOpen; } }
        internal TextSizeMode TextSize { get { return _textSize; } }

        internal int Fs(int baseSize)
        {
            return CampUiLayout.ScaleFont(baseSize, _textSize);
        }

        internal void SetSettingsOpen(bool open)
        {
            _settingsOpen = open;
            if (open) _endingsOpen = false;
        }

        internal void SetEndingsOpen(bool open)
        {
            _endingsOpen = open;
            if (open) _settingsOpen = false;
        }

        internal List<EndingId> UnlockedEndings()
        {
            return _endings != null ? _endings.UnlockedList() : new List<EndingId>();
        }

        internal void SetPauseOpen(bool open)
        {
            _pauseOpen = open;
            if (!open) _settingsOpen = false;
        }

        internal void SetTextSize(TextSizeMode mode)
        {
            _textSize = mode;
            if (!PlaytestLaunch.AutoEnabled)
            {
                PlayerPrefs.SetInt(TextSizePref, mode == TextSizeMode.Large ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal void SetColdOpenCard(int index)
        {
            _coldOpenIndex = Mathf.Clamp(index, 0, ColdOpenCatalog.Count - 1);
        }

        internal void AdvanceColdOpen()
        {
            if (ColdOpenCatalog.IsLast(_coldOpenIndex))
            {
                SkipColdOpen();
            }
            else
            {
                _coldOpenIndex++;
                if (_audio != null) _audio.PlayStoryChime();
            }
        }

        internal void SkipColdOpen()
        {
            _screen = ScreenId.Play;
            _lastModalKey = "";
        }

        void DrawColdOpen()
        {
            ColdOpenCard card = ColdOpenCatalog.Get(_coldOpenIndex);
            float alpha = ModalAlpha("coldopen:" + _coldOpenIndex);
            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            float w = Mathf.Min(780f, _vw - 64f);
            float h = Mathf.Min(590f, _vh - 48f);
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;
            DrawOpaquePanel(new Rect(x, y, w, h), "");

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            // Pixel illustration frame
            float sceneW = w - 48f;
            float sceneH = Mathf.Min(300f, h - 255f);
            Rect sceneRect = new Rect(x + 24f, y + 22f, sceneW, sceneH);
            Fill(new Rect(sceneRect.x - 2, sceneRect.y - 2, sceneRect.width + 4, sceneRect.height + 4), new Color(0.95f, 0.72f, 0.32f, 0.45f));
            _coldOpenView.DrawScene(sceneRect, card.SceneKey, Time.unscaledTime);

            float ty = sceneRect.yMax + 18f;
            GUI.skin.label.alignment = TextAnchor.MiddleLeft;
            GUI.skin.label.fontSize = 12;
            DrawTinted(new Rect(x + 32f, ty, w - 160f, 20f), card.Kicker, new Color(0.95f, 0.72f, 0.32f));

            GUI.skin.label.alignment = TextAnchor.MiddleRight;
            DrawTinted(new Rect(x + w - 120f, ty, 88f, 20f), (_coldOpenIndex + 1) + " / " + ColdOpenCatalog.Count, new Color(0.68f, 0.74f, 0.82f));

            GUI.skin.label.alignment = TextAnchor.MiddleLeft;
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 23;
            DrawTinted(new Rect(x + 32f, ty + 22f, w - 64f, 32f), card.Title, new Color(0.97f, 0.95f, 0.90f));

            GUI.skin.label.fontStyle = FontStyle.Normal;
            GUI.skin.label.fontSize = 15;
            DrawTinted(new Rect(x + 32f, ty + 58f, w - 64f, 108f), card.Body, new Color(0.86f, 0.90f, 0.95f));

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontStyle = prevStyle;

            // Progress dots
            float dotY = y + h - 40f;
            float dotStartX = x + w * 0.5f - (ColdOpenCatalog.Count * 16f) * 0.5f;
            for (int i = 0; i < ColdOpenCatalog.Count; i++)
            {
                Color dc = i == _coldOpenIndex ? new Color(0.95f, 0.72f, 0.32f) : new Color(0.32f, 0.38f, 0.48f);
                Fill(new Rect(dotStartX + i * 16f, dotY, 8f, 8f), dc);
            }

            EnsureSelectedStyle();
            if (GUI.Button(new Rect(x + 32f, y + h - 56f, 130f, 36f), "Skip intro"))
            {
                PlayClick();
                SkipColdOpen();
            }
            string nextLabel = ColdOpenCatalog.IsLast(_coldOpenIndex) ? "Begin Day 1" : "Next";
            if (GUI.Button(new Rect(x + w - 182f, y + h - 56f, 150f, 38f), nextLabel, _selectedJob))
            {
                PlayClick();
                AdvanceColdOpen();
            }

            GUI.color = prevColor;
        }

        internal GameSim Sim
        {
            get { return _sim; }
        }

        internal string StatusText
        {
            get { return _status; }
        }

        internal bool SaveExists
        {
            get { return StorageReady && File.Exists(_savePath); }
        }

        internal string SaveFilePath
        {
            get { return _savePath; }
        }

        internal void SetStatus(string status)
        {
            _status = status ?? "";
        }

        void DrawBackdrop()
        {
            GUI.color = new Color(0.08f, 0.11f, 0.16f);
            GUI.DrawTexture(new Rect(0, 0, _vw, _vh), _pixel);
            GUI.color = Color.white;
        }

        void RefreshSaveRecap()
        {
            if (string.IsNullOrEmpty(_savePath) || !File.Exists(_savePath))
            {
                _saveRecapHeader = "";
                _saveRecapLine = "";
                _saveRecapTicks = -1;
                return;
            }
            long ticks = File.GetLastWriteTimeUtc(_savePath).Ticks;
            if (_saveRecapPath == _savePath && _saveRecapTicks == ticks) return;
            _saveRecapPath = _savePath;
            _saveRecapTicks = ticks;
            _saveRecapHeader = "";
            _saveRecapLine = "";
            try
            {
                GameState st = GameSim.Load(File.ReadAllText(_savePath)).State;
                if (st != null)
                {
                    int act = StoryCatalog.ActForDay(st.Day);
                    _saveRecapHeader = "STORY SO FAR  •  ACT " + act + "  •  DAY " + st.Day + "/" + Rules.WinterDays + "  •  " + st.LivingCount() + " ALIVE";
                    if (st.Journal != null && st.Journal.Count > 0)
                    {
                        JournalEntry last = st.Journal[st.Journal.Count - 1];
                        string snippet = last.Body ?? "";
                        if (snippet.Length > 125) snippet = snippet.Substring(0, 122).TrimEnd() + "...";
                        _saveRecapLine = last.Author + ": \"" + snippet + "\"";
                    }
                    else
                    {
                        _saveRecapLine = "The Mercers have just kindled their first fire at Ironwood Pass.";
                    }
                }
            }
            catch
            {
                _saveRecapHeader = "";
                _saveRecapLine = "";
            }
        }

        void DrawMenu()
        {
            RefreshSaveRecap();
            bool hasRecap = !string.IsNullOrEmpty(_saveRecapHeader);
            float w = 580f;
            float h = hasRecap ? 684f : 604f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;
            if (y < 20f) y = 20f;
            DrawOpaquePanel(new Rect(x, y, w, h), "");

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 12;
            DrawTinted(new Rect(x + 24, y + 18, w - 48, 20), "IRONWOOD PASS  •  WINTER SURVIVAL STORY", new Color(0.95f, 0.72f, 0.32f));

            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 30;
            DrawTinted(new Rect(x + 24, y + 40, w - 48, 40), "HARD WINTER CAMP", new Color(0.97f, 0.95f, 0.90f));

            Fill(new Rect(x + 130, y + 86, w - 260, 2), new Color(0.95f, 0.72f, 0.32f, 0.85f));

            GUI.skin.label.fontStyle = FontStyle.Normal;
            GUI.skin.label.fontSize = 15;
            DrawTinted(new Rect(x + 40, y + 98, w - 80, 68),
                "When an early blizzard buries Ironwood Pass, David, Clara, and eleven-year-old Milo must hold an abandoned timber camp for twenty days until the county plow breaks through.",
                new Color(0.84f, 0.87f, 0.92f));

            GUI.skin.label.fontSize = 13;
            DrawTinted(new Rect(x + 40, y + 170, w - 80, 22),
                "SEASONS  •  CAMP BUILDING & CRAFTING  •  5 WINTER ENDINGS",
                new Color(0.76f, 0.82f, 0.88f));

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontStyle = prevStyle;

            float cy = y + 206f;
            if (hasRecap)
            {
                Fill(new Rect(x + 44, cy, w - 88, 76), new Color(0.10f, 0.13f, 0.18f, 0.95f));
                Fill(new Rect(x + 44, cy, 3, 76), new Color(0.95f, 0.72f, 0.32f));
                GUI.skin.label.fontSize = 12;
                DrawTinted(new Rect(x + 58, cy + 8, w - 112, 18), _saveRecapHeader, new Color(0.95f, 0.72f, 0.32f));
                GUI.skin.label.fontSize = 13;
                DrawTinted(new Rect(x + 58, cy + 28, w - 112, 42), _saveRecapLine, new Color(0.84f, 0.88f, 0.93f));
                GUI.skin.label.fontSize = prevSize;
                cy += 88f;
            }

            bool menuModal = _settingsOpen || _endingsOpen;
            bool menuWasEnabled = GUI.enabled;
            GUI.enabled = menuWasEnabled && !menuModal;
            EnsureSelectedStyle();
            float modeHalf = (w - 128f - 10f) * 0.5f;
            if (GUI.Button(new Rect(x + 64, cy, modeHalf, 34), "Ironwood (Permanent)", _selectedDifficulty == DifficultyMode.Ironwood ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                _selectedDifficulty = DifficultyMode.Ironwood;
            }
            if (GUI.Button(new Rect(x + 64 + modeHalf + 10f, cy, modeHalf, 34), "Story (Reload Day)", _selectedDifficulty == DifficultyMode.Story ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                _selectedDifficulty = DifficultyMode.Story;
            }
            GUI.skin.label.fontSize = 12;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            string modeNote = _selectedDifficulty == DifficultyMode.Ironwood
                ? "Ironwood: single autosave, permanent consequences."
                : "Story: gentler mode — reload the start of any day if things go wrong.";
            DrawTinted(new Rect(x + 48, cy + 36, w - 96, 20), modeNote, new Color(0.76f, 0.82f, 0.88f));
            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            cy += 62f;

            if (GUI.Button(new Rect(x + 64, cy, w - 128, 44), "New campaign", _selectedJob))
            {
                PlayClick();
                StartNewRun();
            }
            GUI.enabled = menuWasEnabled && !menuModal && File.Exists(_savePath);
            if (GUI.Button(new Rect(x + 64, cy + 54, w - 128, 40), "Continue"))
            {
                PlayClick();
                ContinueRun();
            }
            GUI.enabled = menuWasEnabled && !menuModal;
            float halfW = (w - 128f - 10f) * 0.5f;
            if (GUI.Button(new Rect(x + 64, cy + 104, halfW, 38), "Settings"))
            {
                PlayClick();
                _settingsOpen = true;
            }
            string endLabel = "Endings (" + (_endings != null ? _endings.UnlockedCount : 0) + "/" + EndingsGallery.All.Length + ")";
            if (GUI.Button(new Rect(x + 64 + halfW + 10f, cy + 104, halfW, 38), endLabel))
            {
                PlayClick();
                _endingsOpen = true;
            }
            if (GUI.Button(new Rect(x + 64, cy + 150, w - 128, 36), "Restart and clear save"))
            {
                PlayClick();
                ClearSave();
                StartNewRun();
            }
            bool tracking = GUI.Toggle(new Rect(x + 64, cy + 198, w - 128, 24), _profile.TrackingEnabled, " Share anonymous play data on this computer");
            if (tracking != _profile.TrackingEnabled)
            {
                PlayClick();
                _profile.TrackingEnabled = tracking;
                _telemetry.SetEnabled(tracking);
                PersistProfile();
            }
            GUI.skin.label.fontSize = 12;
            DrawTinted(new Rect(x + 64, cy + 224, w - 128, 20), "Tracking stays on this machine. Nothing is uploaded.", new Color(0.62f, 0.66f, 0.72f));
            GUI.skin.label.fontSize = prevSize;
            if (!string.IsNullOrEmpty(_status))
            {
                GUI.Label(new Rect(x + 64, cy + 252, w - 128, 28), _status);
            }
            GUI.enabled = menuWasEnabled;
            GUI.skin.label.fontSize = prevSize;

            if (!menuModal)
            {
                TipDef menuTip = ContextualTips.ActiveMenuTip(_profile);
                if (menuTip != null)
                {
                    float tipW = Mathf.Min(300f, _vw - (x + w) - 24f);
                    if (tipW >= 220f)
                    {
                        DrawContextualTipCard(menuTip, x + w + 14f, y + (hasRecap ? 286f : 200f), tipW, 118f);
                    }
                }
            }

            if (_settingsOpen)
            {
                DrawSettingsModal();
            }
            else if (_endingsOpen)
            {
                DrawEndingsModal();
            }
        }

        void PlayClick()
        {
            if (_audio != null) _audio.PlayClick();
        }

        
        void DrawEndingsModal()
        {
            DrawModalBackdrop();
            float w = Mathf.Min(_vw - 64f, 650f);
            float h = Mathf.Min(_vh - 48f, 540f);
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;
            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Fill(new Rect(x + 2, y + 2, w - 4, 4), new Color(0.95f, 0.72f, 0.32f));

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            int unlocked = _endings != null ? _endings.UnlockedCount : 0;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = Fs(12);
            DrawTinted(new Rect(x + 24, y + 16, w - 48, 20), "IRONWOOD PASS  •  ENDINGS GALLERY", new Color(0.95f, 0.72f, 0.32f));
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = Fs(23);
            DrawTinted(new Rect(x + 24, y + 36, w - 48, 30), unlocked + " of " + EndingsGallery.All.Length + " Endings Discovered", new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = prevStyle;
            Fill(new Rect(x + 36, y + 74, w - 72, 1), new Color(1f, 1f, 1f, 0.12f));

            float cardX = x + 32f;
            float cardW = w - 64f;
            float cardH = 72f;
            float gap = 8f;
            float cy = y + 86f;

            for (int i = 0; i < EndingsGallery.All.Length; i++)
            {
                EndingGalleryEntry entry = EndingsGallery.All[i];
                bool isFound = _endings != null && _endings.IsUnlocked(entry.Id);
                int count = _endings != null ? _endings.CountFor(entry.Id) : 0;
                Color accent = isFound ? EndingAccent(entry.Id) : new Color(0.32f, 0.36f, 0.42f);
                Color bg = isFound ? new Color(0.11f, 0.14f, 0.20f, 0.96f) : new Color(0.08f, 0.10f, 0.14f, 0.88f);

                Fill(new Rect(cardX, cy, cardW, cardH), bg);
                Fill(new Rect(cardX, cy, 4f, cardH), accent);

                Rect crest = new Rect(cardX + 14f, cy + 14f, 44f, 44f);
                Fill(crest, isFound ? new Color(accent.r * 0.25f, accent.g * 0.25f, accent.b * 0.25f, 1f) : new Color(0.14f, 0.17f, 0.22f, 1f));
                GUI.skin.label.alignment = TextAnchor.MiddleCenter;
                GUI.skin.label.fontStyle = FontStyle.Bold;
                GUI.skin.label.fontSize = Fs(17);
                DrawTinted(crest, isFound ? (i + 1).ToString() : "?", isFound ? accent : new Color(0.45f, 0.50f, 0.58f));

                GUI.skin.label.alignment = TextAnchor.UpperLeft;
                if (isFound)
                {
                    GUI.skin.label.fontStyle = FontStyle.Bold;
                    GUI.skin.label.fontSize = Fs(15);
                    DrawTinted(new Rect(cardX + 68f, cy + 8f, cardW - 210f, 22f), entry.Title, new Color(0.96f, 0.94f, 0.88f));

                    GUI.skin.label.fontStyle = FontStyle.Normal;
                    GUI.skin.label.fontSize = Fs(11);
                    GUI.skin.label.alignment = TextAnchor.UpperRight;
                    DrawTinted(new Rect(cardX + cardW - 148f, cy + 10f, 136f, 18f), entry.Badge, accent);
                    DrawTinted(new Rect(cardX + cardW - 148f, cy + 28f, 136f, 18f), count == 1 ? "Reached once" : "Reached " + count + "x", new Color(0.64f, 0.69f, 0.76f));

                    GUI.skin.label.alignment = TextAnchor.UpperLeft;
                    GUI.skin.label.fontSize = Fs(13);
                    DrawTinted(new Rect(cardX + 68f, cy + 32f, cardW - 214f, 36f), entry.Tagline, new Color(0.84f, 0.87f, 0.92f));
                }
                else
                {
                    GUI.skin.label.fontStyle = FontStyle.Bold;
                    GUI.skin.label.fontSize = Fs(15);
                    DrawTinted(new Rect(cardX + 68f, cy + 8f, cardW - 160f, 22f), "Undiscovered Ending", new Color(0.56f, 0.60f, 0.68f));

                    GUI.skin.label.fontStyle = FontStyle.Normal;
                    GUI.skin.label.fontSize = Fs(11);
                    GUI.skin.label.alignment = TextAnchor.UpperRight;
                    DrawTinted(new Rect(cardX + cardW - 96f, cy + 10f, 84f, 18f), "LOCKED", new Color(0.45f, 0.50f, 0.58f));

                    GUI.skin.label.alignment = TextAnchor.UpperLeft;
                    GUI.skin.label.fontSize = Fs(13);
                    DrawTinted(new Rect(cardX + 68f, cy + 32f, cardW - 84f, 36f), "Hint: " + entry.LockedHint, new Color(0.62f, 0.66f, 0.74f));
                }

                cy += cardH + gap;
            }

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontStyle = prevStyle;

            EnsureSelectedStyle();
            if (GUI.Button(new Rect(x + (w - 180f) * 0.5f, y + h - 50f, 180f, 36f), "Done", _selectedJob))
            {
                PlayClick();
                _endingsOpen = false;
            }
        }

        void DrawSettingsModal()
        {
            DrawModalBackdrop();
            float w = 500f;
            float h = 588f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;
            DrawOpaquePanel(new Rect(x, y, w, h), "");

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 12;
            DrawTinted(new Rect(x + 24, y + 18, w - 48, 20), "AUDIO & DISPLAY", new Color(0.95f, 0.72f, 0.32f));
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 24;
            DrawTinted(new Rect(x + 24, y + 38, w - 48, 32), "Settings", new Color(0.97f, 0.95f, 0.90f));
            Fill(new Rect(x + 40, y + 78, w - 80, 1), new Color(1f, 1f, 1f, 0.12f));

            GUI.skin.label.alignment = TextAnchor.MiddleLeft;
            GUI.skin.label.fontStyle = FontStyle.Normal;
            GUI.skin.label.fontSize = 15;

            AudioSettingsState s = _audio != null ? _audio.Settings : new AudioSettingsState();
            bool changed = false;

            float ry = y + 96f;
            changed |= DrawVolumeSlider(x + 40f, ry, w - 80f, "Master volume", ref s.MasterVolume);
            ry += 48f;
            changed |= DrawVolumeSlider(x + 40f, ry, w - 80f, "Music", ref s.MusicVolume);
            ry += 48f;
            changed |= DrawVolumeSlider(x + 40f, ry, w - 80f, "Ambience & SFX", ref s.SfxVolume);
            ry += 52f;

            bool muted = GUI.Toggle(new Rect(x + 40f, ry, w - 80f, 26f), s.Muted, " Mute all sound");
            if (muted != s.Muted)
            {
                s.Muted = muted;
                changed = true;
            }
            if (changed && _audio != null)
            {
                _audio.SaveSettings();
            }

            ry += 38f;
            Fill(new Rect(x + 40, ry, w - 80, 1), new Color(1f, 1f, 1f, 0.10f));
            ry += 14f;

            if (GUI.Button(new Rect(x + 40f, ry, w - 80f, 36f), _fullscreen ? "Display: Fullscreen" : "Display: Windowed (1280x720)"))
            {
                PlayClick();
                SetFullscreen(!_fullscreen);
            }
            GUI.skin.label.fontSize = Fs(12);
            DrawTinted(new Rect(x + 40f, ry + 40f, w - 80f, 18f), "Alt+Enter or F11 also switches fullscreen.", new Color(0.62f, 0.66f, 0.72f));

            ry += 66f;
            GUI.skin.label.fontSize = Fs(15);
            DrawTinted(new Rect(x + 40f, ry + 4f, 140f, 26f), "Text size", new Color(0.90f, 0.92f, 0.95f));
            EnsureSelectedStyle();
            float tBtnW = (w - 80f - 148f - 8f) * 0.5f;
            if (GUI.Button(new Rect(x + 188f, ry, tBtnW, 32f), "Normal", _textSize == TextSizeMode.Normal ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                SetTextSize(TextSizeMode.Normal);
            }
            if (GUI.Button(new Rect(x + 188f + tBtnW + 8f, ry, tBtnW, 32f), "Large", _textSize == TextSizeMode.Large ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                SetTextSize(TextSizeMode.Large);
            }

            ry += 44f;
            if (_profile != null)
            {
                DrawTinted(new Rect(x + 40f, ry + 4f, 140f, 26f), "Guidance tips", new Color(0.90f, 0.92f, 0.95f));
                if (GUI.Button(new Rect(x + 188f, ry, tBtnW, 32f), _profile.TipsEnabled ? "On" : "Off", _profile.TipsEnabled ? _selectedJob : GUI.skin.button))
                {
                    PlayClick();
                    _profile.TipsEnabled = !_profile.TipsEnabled;
                    PersistProfile();
                }
                if (GUI.Button(new Rect(x + 188f + tBtnW + 8f, ry, tBtnW, 32f), "Reset tips"))
                {
                    PlayClick();
                    _profile.ResetTips();
                    PersistProfile();
                }
            }

            ry += 44f;
            GUI.skin.label.fontSize = Fs(15);
            DrawTinted(new Rect(x + 40f, ry + 4f, 140f, 26f), "Camp view", new Color(0.90f, 0.92f, 0.95f));
            if (GUI.Button(new Rect(x + 188f, ry, tBtnW, 32f), "3D", _use3DView ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                ChooseView(true);
            }
            if (GUI.Button(new Rect(x + 188f + tBtnW + 8f, ry, tBtnW, 32f), "2D", !_use3DView ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                ChooseView(false);
            }

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontStyle = prevStyle;

            if (GUI.Button(new Rect(x + 40f, y + h - 54f, 150f, 36f), "Reset defaults"))
            {
                if (_audio != null) _audio.ResetDefaults();
                SetTextSize(TextSizeMode.Normal);
                _viewPreference.ResetToDefault();
                SaveViewPreference();
                Set3DView(true);
                PlayClick();
            }
            if (GUI.Button(new Rect(x + w - 190f, y + h - 54f, 150f, 36f), "Done", _selectedJob))
            {
                PlayClick();
                _settingsOpen = false;
            }
        }

        bool DrawVolumeSlider(float x, float y, float w, string label, ref float value)
        {
            DrawTinted(new Rect(x, y, 160f, 24f), label, new Color(0.90f, 0.92f, 0.95f));
            int pct = Mathf.RoundToInt(value * 100f);
            TextAnchor prev = GUI.skin.label.alignment;
            GUI.skin.label.alignment = TextAnchor.MiddleRight;
            DrawTinted(new Rect(x + w - 56f, y, 56f, 24f), pct + "%", new Color(0.95f, 0.78f, 0.46f));
            GUI.skin.label.alignment = prev;

            float next = GUI.HorizontalSlider(new Rect(x, y + 26f, w, 16f), value, 0f, 1f);
            if (Mathf.Abs(next - value) > 0.005f)
            {
                value = next;
                return true;
            }
            return false;
        }

        // Layout, recomputed every frame from the window size (1280x720 and up).
        float _sceneScale = 2f;
        float _sceneX = 16f;
        float _sceneY = 60f;
        float _panelX = 844f;
        float _panelW = 420f;
        bool _logOpen;
        bool _buildOpen;
        bool _craftTab;
        Vector2 _buildScroll;
        Vector2 _craftScroll;
        Vector2 _epilogueScroll;
        string _epilogueScrollKey = "";
        DifficultyMode _selectedDifficulty = DifficultyMode.Ironwood;
        bool _showChoiceEffects;
        bool _confirmRestart;
        int _dismissedExpeditionDay = -1;
        int _expeditionToastDay = -1;
        float _expeditionToastStart = -100f;
        const float ExpeditionToastSeconds = 14f;
        string _lastModalKey = "";
        float _modalFadeStart = -100f;
        string _saveRecapPath = "";
        long _saveRecapTicks = -1;
        string _saveRecapHeader = "";
        string _saveRecapLine = "";
        int _hoverSurvivor = -1;
        int _seenDay = -1;
        DayPhase _seenPhase;
        GameSim _seenSim;
        float _duskStart = -100f;
        const float DuskSeconds = 1.4f;

        PlayLayout _layout;

        void ComputeLayout()
        {
            _layout = CampUiLayout.Compute(Screen.width, Screen.height);
            _panelW = _layout.PanelW;
            _panelX = _layout.PanelX;
            _sceneScale = _layout.SceneScale;
            _sceneX = _layout.SceneX;
            _sceneY = _layout.SceneY;
        }


        string _hudPanelPath;
        bool _hudCollapsed3D = true;

        bool Active3DView()
        {
            return _use3DView && _camp3D != null && _camp3D.IsActive3D;
        }

        bool ShowFullAssignmentsPanel()
        {
            return HudPanelState.ShowFullAssignments(Active3DView(), _hudCollapsed3D, _buildOpen);
        }

        bool ShowCollapsedAssignmentsRail()
        {
            return HudPanelState.ShowCollapsedRail(Active3DView(), _hudCollapsed3D, _buildOpen);
        }

        void LoadHudPanelState()
        {
            _hudCollapsed3D = HudPanelState.DefaultCollapsed3D;
            if (string.IsNullOrEmpty(_hudPanelPath) || !File.Exists(_hudPanelPath)) return;
            try
            {
                _hudCollapsed3D = HudPanelState.ParseCollapsed(File.ReadAllText(_hudPanelPath));
            }
            catch (Exception)
            {
                _hudCollapsed3D = HudPanelState.DefaultCollapsed3D;
            }
        }

        void SaveHudPanelState()
        {
            if (string.IsNullOrEmpty(_hudPanelPath)) return;
            try
            {
                File.WriteAllText(_hudPanelPath, HudPanelState.Serialize(_hudCollapsed3D));
            }
            catch (Exception)
            {
            }
        }

        internal void SetHudPanelCollapsed(bool collapsed)
        {
            _hudCollapsed3D = collapsed;
            SaveHudPanelState();
        }

        internal void ToggleHudPanel()
        {
            SetHudPanelCollapsed(!_hudCollapsed3D);
        }

        internal bool HudPanelCollapsed3D { get { return _hudCollapsed3D; } }

        void HandleHudPanelKey()
        {
            if (!Input.GetKeyDown(KeyCode.Tab)) return;
            bool modal = _modalOpen || _pauseOpen || _settingsOpen || _confirmRestart || _logOpen || _buildOpen;
            if (!HudPanelState.ToggleApplies(Active3DView(), _screen == ScreenId.Play && _sim != null, modal)) return;
            PlayClick();
            ToggleHudPanel();
        }

        void DrawHudPanelToggle(bool collapsed)
        {
            float size = HudPanelState.ToggleSize;
            float x;
            float y = 62f;
            if (collapsed)
            {
                x = HudPanelState.RailLeft(_vw) + (HudPanelState.CollapsedRailWidth - size) * 0.5f;
            }
            else
            {
                x = _panelX - size - 10f;
            }
            Rect button = new Rect(x, y, size, size);
            Color prev = GUI.color;
            GUI.color = new Color(0.10f, 0.12f, 0.16f, 0.92f);
            GUI.DrawTexture(button, _pixel);
            GUI.color = new Color(0.92f, 0.74f, 0.40f, 0.95f);
            GUI.DrawTexture(new Rect(button.x, button.y, button.width, 2f), _pixel);
            GUI.DrawTexture(new Rect(button.x, button.yMax - 2f, button.width, 2f), _pixel);
            GUI.DrawTexture(new Rect(button.x, button.y, 2f, button.height), _pixel);
            GUI.DrawTexture(new Rect(button.xMax - 2f, button.y, 2f, button.height), _pixel);
            DrawChevron(button, collapsed);
            GUI.color = prev;
            if (GUI.Button(button, GUIContent.none, GUIStyle.none))
            {
                PlayClick();
                ToggleHudPanel();
            }
        }

        void DrawChevron(Rect button, bool pointLeft)
        {
            Color ink = new Color(0.96f, 0.86f, 0.58f, 1f);
            float cx = button.x + button.width * 0.5f;
            float cy = button.y + button.height * 0.5f;
            // pointLeft: tip on the left, arms open to the right (expand).
            // otherwise tip on the right (collapse).
            float tip = pointLeft ? -7f : 7f;
            float back = -tip;
            for (int i = 0; i <= 8; i++)
            {
                float u = i / 8f;
                float x = cx + Mathf.Lerp(back, tip, u);
                float dy = Mathf.Lerp(11f, 0f, u);
                Fill(new Rect(x - 2.4f, cy - dy - 2.4f, 4.8f, 4.8f), ink);
                Fill(new Rect(x - 2.4f, cy + dy - 2.4f, 4.8f, 4.8f), ink);
            }
        }

        void DrawCollapsedAssignmentsRail(GameState state)
        {
            DrawHudPanelToggle(true);
            float rail = HudPanelState.RailLeft(_vw);
            float y = 62f + HudPanelState.ToggleSize + 12f;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!HudPanelState.IsCriticalSurvivor(s.Alive, s.Sick, s.IsInjured(), s.ForcedRestToday, s.Health)) continue;
                Rect chip = new Rect(rail + 8f, y, HudPanelState.CollapsedRailWidth - 16f, 36f);
                Color tone = s.Sick ? new Color(0.72f, 0.28f, 0.28f, 0.95f) : new Color(0.78f, 0.48f, 0.22f, 0.95f);
                Fill(chip, tone);
                DrawPortrait(new Rect(chip.x + 4f, chip.y + 3f, 28f, 30f), s.Name);
                y += 42f;
            }
        }

        void DrawPlay()
        {
            if (_sim == null)
            {
                _screen = ScreenId.Menu;
                return;
            }

            GameState state = _sim.State;
            ComputeLayout();
            TrackDusk(state);
            if (_use3DView && _camp3D != null && _camp3D.IsActive3D)
            {
                Color hudScrim = new Color(0.05f, 0.07f, 0.11f, 0.80f);
                Fill(new Rect(0f, 0f, _vw, 48f), hudScrim);
                Fill(new Rect(0f, _vh - 58f, _vw, 58f), hudScrim);
                if (ShowFullAssignmentsPanel())
                {
                    Fill(new Rect(_panelX - 12f, 54f, _panelW + 20f, _vh - 118f), new Color(0.05f, 0.07f, 0.11f, 0.78f));
                }
                else if (ShowCollapsedAssignmentsRail())
                {
                    float rail = HudPanelState.RailLeft(_vw);
                    Fill(new Rect(rail - 8f, 54f, HudPanelState.CollapsedRailWidth + 16f, _vh - 118f), new Color(0.05f, 0.07f, 0.11f, 0.55f));
                }
            }
            DrawTopBar(state);

            bool modal = _pauseOpen || _settingsOpen || _confirmRestart || ((state.PendingJournal || state.PendingChapter > 0 || _sim.FarewellPending()) && state.Phase == DayPhase.Planning) || state.Phase == DayPhase.AwaitingEvent || state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost;
            _modalOpen = modal;
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !modal;
            _hoverSurvivor = -1;
            if (Event.current.type == EventType.Repaint)
            {
                _jobTooltip = null;
            }
            if (ShowFullAssignmentsPanel())
            {
                DrawAssignments(state);
                if (Active3DView())
                {
                    DrawHudPanelToggle(false);
                }
            }
            else if (ShowCollapsedAssignmentsRail())
            {
                DrawCollapsedAssignmentsRail(state);
            }
            float duskWarmth, nightAmount;
            bool transitioning;
            ComputeCampNight(state, out duskWarmth, out nightAmount, out transitioning);
            if (_use3DView && _camp3D != null && _camp3D.IsActive3D)
            {
                int hover3D = _camp3D.DrawNameTagsAndPickHover(_pixel, _hoverSurvivor, _uiScale, ShowFullAssignmentsPanel() ? (_panelX - 24f) : (ShowCollapsedAssignmentsRail() ? (HudPanelState.RailLeft(_vw) - 16f) : (_vw - 16f)));
                if (hover3D >= 0) _hoverSurvivor = hover3D;
            }
            else
            {
                _scene.Draw(state, _sceneX, _sceneY, _sceneScale, Time.unscaledTime, _hoverSurvivor, duskWarmth, nightAmount, transitioning);
            }

            if (ShowCollapsedAssignmentsRail() && !_logOpen && !_buildOpen)
            {
                DrawCollapsed3DGuidance(state, modal);
            }
            DrawBottomBar(state, modal, wasEnabled);
            GUI.enabled = wasEnabled;

            if (state.PendingJournal && state.Phase == DayPhase.Planning && state.Journal.Count > 0)
            {
                DrawNightJournal(state);
            }
            else if (state.PendingChapter > 0 && state.Phase == DayPhase.Planning)
            {
                DrawChapterCard(state);
            }
            else if (state.Phase == DayPhase.Planning && _sim.FarewellPending())
            {
                DrawFarewell(state);
            }
            else if (state.Phase == DayPhase.AwaitingEvent)
            {
                if (state.PendingEvent == EventKind.Story)
                {
                    DrawStoryScene(state);
                }
                else
                {
                    DrawEvent(state);
                }
            }
            else if (state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost)
            {
                DrawOutcome(state);
                if (_pendingUnlockCue && _audio != null)
                {
                    _pendingUnlockCue = false;
                    _audio.PlayEndingUnlock();
                }
            }
            if (_confirmRestart)
            {
                DrawRestartConfirmModal(state);
            }
            if (_pauseOpen && !_settingsOpen)
            {
                DrawPauseModal(state);
            }
            if (_settingsOpen)
            {
                DrawSettingsModal();
            }
            DrawTooltip();
        }

        void DrawPauseModal(GameState state)
        {
            DrawModalBackdrop();
            float w = 420f;
            bool canReloadDay = _sim != null && _sim.CanReloadDayStart();
            float h = canReloadDay ? 396f : 344f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;
            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Fill(new Rect(x + 2, y + 2, w - 4, 4), new Color(0.95f, 0.72f, 0.32f));

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = Fs(12);
            DrawTinted(new Rect(x + 24, y + 18, w - 48, 20), "PAUSED  •  " + SeasonCalendar.ShortDayLabel(state.Day).ToUpperInvariant() + "  •  " + state.Difficulty.ToString().ToUpperInvariant(), new Color(0.95f, 0.72f, 0.32f));
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = Fs(24);
            DrawTinted(new Rect(x + 24, y + 40, w - 48, 34), "Ironwood Pass", new Color(0.97f, 0.95f, 0.90f));
            Fill(new Rect(x + 40, y + 84, w - 80, 1), new Color(1f, 1f, 1f, 0.12f));

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontStyle = prevStyle;

            EnsureSelectedStyle();
            float bx = x + 50f;
            float bw = w - 100f;
            float by = y + 104f;
            if (GUI.Button(new Rect(bx, by, bw, 42f), "Resume", _selectedJob))
            {
                PlayClick();
                _pauseOpen = false;
            }
            if (canReloadDay)
            {
                by += 50f;
                if (GUI.Button(new Rect(bx, by, bw, 40f), "Reload start of Day " + state.Day))
                {
                    PlayClick();
                    if (_sim.ReloadDayStart())
                    {
                        _pauseOpen = false;
                        _status = "Reloaded start of Day " + _sim.State.Day + ".";
                        SaveNow();
                    }
                }
            }
            if (GUI.Button(new Rect(bx, by + 54f, bw, 40f), "Settings"))
            {
                PlayClick();
                _settingsOpen = true;
            }
            if (GUI.Button(new Rect(bx, by + 106f, bw, 40f), "Journal"))
            {
                PlayClick();
                _pauseOpen = false;
                _logOpen = true;
            }
            if (GUI.Button(new Rect(bx, by + 158f, bw, 40f), "Save and quit to menu"))
            {
                PlayClick();
                SaveNow();
                _pauseOpen = false;
                ReturnToMenu();
            }
        }

        void TrackDusk(GameState state)
        {
            if (_seenSim != _sim)
            {
                _seenSim = _sim;
                _seenDay = state.Day;
                _seenPhase = state.Phase;
                _duskStart = -100f;
                return;
            }
            bool dayAdvanced = state.Day != _seenDay;
            bool ended = state.Phase != _seenPhase && (state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost || state.Phase == DayPhase.AwaitingEvent);
            if (dayAdvanced || ended || (state.PendingJournal && _seenDay == state.Day && _duskStart < 0f))
            {
                _duskStart = Time.unscaledTime;
            }
            _seenDay = state.Day;
            _seenPhase = state.Phase;
        }

        void ComputeCampNight(GameState state, out float duskWarmth, out float nightAmount, out bool transitioning)
        {
            bool holdingNight = state != null && state.PendingJournal && state.Phase == DayPhase.Planning;
            float elapsed = Time.unscaledTime - _duskStart;
            CampSceneLayout.ComputeNightCycle(elapsed, DuskSeconds, holdingNight, out duskWarmth, out nightAmount);
            if (holdingNight)
            {
                transitioning = elapsed >= 0f && elapsed < DuskSeconds * 0.45f;
            }
            else
            {
                transitioning = elapsed >= 0f && elapsed < DuskSeconds;
            }
        }

        void Fill(Rect r, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, _pixel);
            GUI.color = prev;
        }

        void DrawTopBar(GameState state)
        {
            float x = 20f;
            float y = 12f;
            int size = GUI.skin.label.fontSize;
            TextAnchor align = GUI.skin.label.alignment;
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 20;
            GUI.Label(new Rect(x, y, 212, 30), SeasonCalendar.ShortDayLabel(state.Day));
            GUI.skin.label.fontStyle = FontStyle.Normal;
            GUI.skin.label.fontSize = 18;
            x += 206f;
            x = DrawResource(x, y, 0, state.Food.ToString(), state.Food == 0);
            x = DrawResource(x, y, 1, state.Wood.ToString(), state.Wood == 0);
            x = DrawResource(x, y, 2, state.Warmth.ToString(), state.Warmth < Rules.ColdThreshold);
            x = DrawResource(x, y, 3, state.LivingCount().ToString(), false);
            Color prevBondColor = GUI.color;
            GUI.color = state.FamilyBond < 50 ? new Color(1f, 0.56f, 0.42f) : new Color(0.95f, 0.78f, 0.46f);
            string bondTip = "Family Bond (" + state.FamilyBond + "/100)\nHow close David, Clara, and Milo stay under pressure.\nShapes morale, story scenes, and your ending.";
            GUI.Label(new Rect(x, y + 3, 92, 26), new GUIContent("Bond " + state.FamilyBond, bondTip));
            GUI.color = prevBondColor;
            x += 92f;

            if (state.StormWarned || (state.TodayStorm && !state.StormWarned))
            {
                DrawTinted(new Rect(x, y + 2, 140, 26), state.StormWarned ? "Storm warning" : "Wind rising", new Color(0.70f, 0.82f, 1f));
                x += 140f;
            }

            DrawForecast(state, x + 16f, y + 2f);
            GUI.skin.label.fontSize = size;
            GUI.skin.label.alignment = align;
            Fill(new Rect(16, 50, _vw - 32, 1), new Color(1f, 1f, 1f, 0.08f));
        }

        /// <summary>kind: 0 food, 1 wood, 2 warmth, 3 people. Small code-drawn icons.</summary>
        float DrawResource(float x, float y, int kind, string value, bool danger)
        {
            float iy = y + 6f;
            if (kind == 0)
            {
                Fill(new Rect(x + 2, iy + 4, 16, 14), new Color(0.78f, 0.26f, 0.22f));
                Fill(new Rect(x + 8, iy, 3, 5), new Color(0.40f, 0.28f, 0.16f));
                Fill(new Rect(x + 11, iy + 1, 6, 3), new Color(0.40f, 0.66f, 0.34f));
            }
            else if (kind == 1)
            {
                Fill(new Rect(x, iy + 9, 20, 7), new Color(0.50f, 0.33f, 0.18f));
                Fill(new Rect(x + 4, iy + 1, 16, 7), new Color(0.58f, 0.39f, 0.22f));
                Fill(new Rect(x + 17, iy + 2, 3, 5), new Color(0.82f, 0.68f, 0.46f));
                Fill(new Rect(x + 17, iy + 10, 3, 5), new Color(0.82f, 0.68f, 0.46f));
            }
            else if (kind == 2)
            {
                Color outer = danger ? new Color(0.55f, 0.68f, 0.90f) : new Color(0.96f, 0.50f, 0.16f);
                Fill(new Rect(x + 5, iy + 4, 10, 15), outer);
                Fill(new Rect(x + 8, iy, 4, 6), outer);
                Fill(new Rect(x + 8, iy + 10, 4, 8), danger ? new Color(0.82f, 0.90f, 1f) : new Color(1f, 0.86f, 0.40f));
            }
            else
            {
                Fill(new Rect(x + 6, iy, 8, 8), new Color(0.93f, 0.76f, 0.60f));
                Fill(new Rect(x + 3, iy + 9, 14, 10), new Color(0.80f, 0.66f, 0.46f));
            }
            string[] names = { "Food", "Wood", "Warmth", "People" };
            Color prev = GUI.color;
            GUI.color = danger ? new Color(1f, 0.48f, 0.40f) : Color.white;
            GUI.Label(new Rect(x + 26, y, 60, 30), new GUIContent(value, names[kind]));
            GUI.color = prev;
            float digits = Mathf.Max(1, value.Length);
            return x + 26f + digits * 12f + 26f;
        }

        void DrawBottomBar(GameState state, bool modal, bool wasEnabled)
        {
            float by = _vh - 46f;
            Fill(new Rect(16, by - 8, _vw - 32, 1), new Color(1f, 1f, 1f, 0.08f));
            bool barInteractive = wasEnabled && CampUiLayout.BottomBarInteractive(modal);
            GUI.enabled = barInteractive;
            if (GUI.Button(new Rect(16, by, 96, 34), "Save"))
            {
                PlayClick();
                SaveNow();
                _status = "Saved.";
            }
            if (GUI.Button(new Rect(120, by, 96, 34), "Menu"))
            {
                PlayClick();
                ReturnToMenu();
            }
            if (GUI.Button(new Rect(224, by, 96, 34), "Restart"))
            {
                PlayClick();
                _confirmRestart = true;
            }

            // Collapsed log: the latest line, plus a toggle that opens the full log.
            float logX = 336f;
            float logRight = _vw - 16f - (state.Phase == DayPhase.Planning ? 330f : 0f);
            string latest = CampUiLayout.FooterLabel(state, _status, modal);
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.fontSize = 14;
            DrawTinted(new Rect(logX, by + 5, Mathf.Max(60f, logRight - logX - 180f), 24), latest, new Color(0.78f, 0.81f, 0.86f));
            GUI.skin.label.fontSize = size;
            string campBtnLabel = _buildOpen ? "Close" : (state.ActiveBuildId >= 0 ? "Camp*" : "Camp");
            if (GUI.Button(new Rect(logRight - 178f, by, 86, 34), campBtnLabel))
            {
                PlayClick();
                _buildOpen = !_buildOpen;
                if (_buildOpen) _logOpen = false;
            }
            if (GUI.Button(new Rect(logRight - 86f, by, 86, 34), _logOpen ? "Close" : "Journal"))
            {
                PlayClick();
                _logOpen = !_logOpen;
                if (_logOpen) _buildOpen = false;
            }
            if (_logOpen)
            {
                DrawLogDrawer(state, by);
            }
            if (_buildOpen)
            {
                DrawBuildDrawer(state, by);
            }

            if (state.Phase == DayPhase.Planning)
            {
                bool canRepeat = _sim.CanRepeatYesterday();
                GUI.enabled = wasEnabled && !modal && canRepeat;
                if (GUI.Button(new Rect(_vw - 16f - 314f, by, 170, 34), "Repeat yesterday"))
                {
                    try
                    {
                        _sim.RepeatYesterday();
                        _status = "Yesterday's jobs are set. Sick survivors and anyone who must rest are resting.";
                        SaveNow();
                    }
                    catch (Exception ex)
                    {
                        _status = ex.Message;
                    }
                }
                GUI.enabled = wasEnabled && !modal && _sim.AllLivingAssigned();
                EnsureSelectedStyle();
                bool ready = _sim.AllLivingAssigned();
                if (GUI.Button(new Rect(_vw - 16f - 132f, by, 132, 34), "End day", ready ? _selectedJob : GUI.skin.button))
                {
                    SafeEndDay();
                }
                GUI.enabled = true;
            }
        }

        void DrawMap(GameState state)
        {
            float originX = 20;
            float originY = 88;
            int cols = 8;
            int rows = 6;
            float size = 52;
            string[] map =
            {
                "ridge", "ridge", "snow", "snow", "snow", "snow", "ridge", "ridge",
                "wood", "wood", "snow", "snow", "path", "snow", "food", "food",
                "wood", "snow", "snow", "camp", "camp", "snow", "snow", "food",
                "snow", "snow", "camp", "fire", "camp", "snow", "food", "snow",
                "snow", "path", "snow", "camp", "snow", "snow", "snow", "snow",
                "snow", "snow", "snow", "gate", "snow", "snow", "snow", "snow"
            };

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    string key = map[r * cols + c];
                    GUI.DrawTexture(new Rect(originX + c * size, originY + r * size, size - 2, size - 2), _tiles[key]);
                }
            }

            DrawZoneLabels(originX, originY);
            DrawSurvivorMarkers(state, originX, originY);
        }

        void DrawZoneLabels(float originX, float originY)
        {
            // Tags sit in corners the survivor stacks do not use.
            DrawZoneTag(new Rect(originX + 4, originY + 2 * 52 + 32, 48, 16), "WOOD");
            DrawZoneTag(new Rect(originX + 7 * 52 + 4, originY + 2 * 52 + 32, 46, 16), "FOOD");
            DrawZoneTag(new Rect(originX + 4, originY + 4, 54, 16), "SCOUT");
            DrawZoneTag(new Rect(originX + 4 * 52 + 6, originY + 3 * 52 + 32, 42, 16), "FIRE");
        }

        void DrawZoneTag(Rect rect, string text)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.72f);
            GUI.DrawTexture(rect, _pixel);
            GUI.color = new Color(0.95f, 0.90f, 0.75f, 1f);
            TextAnchor align = GUI.skin.label.alignment;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 11;
            GUI.Label(rect, text);
            GUI.skin.label.fontSize = size;
            GUI.skin.label.alignment = align;
            GUI.color = previous;
        }

        void DrawSurvivorMarkers(GameState state, float originX, float originY)
        {
            // Group survivors by the area they are in, then stack each group in rows
            // tall enough for a name so markers and labels never overlap.
            var groups = new Dictionary<string, List<Survivor>>();
            var order = new List<string>();
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!s.Alive)
                {
                    continue;
                }
                string zone = ZoneFor(s.Job);
                if (!groups.ContainsKey(zone))
                {
                    groups[zone] = new List<Survivor>();
                    order.Add(zone);
                }
                groups[zone].Add(s);
            }

            for (int g = 0; g < order.Count; g++)
            {
                string zone = order[g];
                List<Survivor> members = groups[zone];
                Vector2 anchor = ZoneAnchor(zone);
                bool labelLeft = zone == "food";
                for (int i = 0; i < members.Count; i++)
                {
                    Survivor s = members[i];
                    float mx = originX + anchor.x;
                    float my = originY + anchor.y + i * 20;
                    Color token = s.Sick ? new Color(0.75f, 0.35f, 0.35f) : new Color(0.95f, 0.86f, 0.55f);
                    GUI.color = token;
                    GUI.DrawTexture(new Rect(mx, my, 16, 16), _pixel);
                    string name = s.Name.Split(' ')[0];
                    Rect label = labelLeft
                        ? new Rect(mx - 62, my - 2, 58, 20)
                        : new Rect(mx + 20, my - 2, 64, 20);
                    Color previousPlate = GUI.color;
                    GUI.color = new Color(0.04f, 0.05f, 0.07f, 0.82f);
                    GUI.DrawTexture(new Rect(label.x - 2, label.y, label.width + 4, label.height), _pixel);
                    GUI.color = previousPlate;
                    DrawOutlinedLabel(label, name, labelLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                    GUI.color = Color.white;
                }
            }
        }

        void DrawOutlinedLabel(Rect rect, string text, TextAnchor anchor)
        {
            TextAnchor previous = GUI.skin.label.alignment;
            GUI.skin.label.alignment = anchor;
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(rect.x + 1, rect.y + 1, rect.width, rect.height), text);
            GUI.Label(new Rect(rect.x - 1, rect.y - 1, rect.width, rect.height), text);
            GUI.color = Color.white;
            GUI.Label(rect, text);
            GUI.skin.label.alignment = previous;
        }

        static string ZoneFor(Job job)
        {
            switch (job)
            {
                case Job.Wood: return "wood";
                case Job.Food: return "food";
                case Job.Scout: return "scout";
                case Job.Heat: return "fire";
                default: return "camp";
            }
        }

        static Vector2 ZoneAnchor(string zone)
        {
            switch (zone)
            {
                case "wood": return new Vector2(6, 64);
                case "food": return new Vector2(392, 64);
                case "scout": return new Vector2(112, 6);
                case "fire": return new Vector2(168, 148);
                // Camp sits on the left of the lower clearing so a crowd at the fire,
                // which stacks downward on the right, cannot cover these names.
                default: return new Vector2(8, 188);
            }
        }

        int FirstScoutIndex(GameState state)
        {
            if (state.Phase != DayPhase.Planning) return -1;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (state.Survivors[i].Alive && state.Survivors[i].Job == Job.Scout) return i;
            }
            return -1;
        }

        bool AnyAssignedToday(GameState state)
        {
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && s.Job != Job.Unassigned) return true;
            }
            return false;
        }

        void DrawAssignments(GameState state)
        {
            float x = _panelX;
            float y = _layout.ContentTop;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.fontSize = Fs(14);
            DrawTinted(new Rect(x, y, _panelW, 22), "ASSIGNMENTS", new Color(0.92f, 0.72f, 0.38f));
            GUI.skin.label.fontSize = size;

            int firstScoutIndex = FirstScoutIndex(state);
            Vector2 mouse = GuiMouse();
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                AssignmentRow r = CampUiLayout.Row(_layout, i, firstScoutIndex);
                Rect rowRect = ToRect(r.Row);
                if (GUI.enabled && rowRect.Contains(mouse))
                {
                    Fill(rowRect, new Color(1f, 1f, 1f, 0.05f));
                    if (s.Alive)
                    {
                        _hoverSurvivor = s.Id;
                    }
                }

                Color coat = CampSceneView.CoatColor(i);
                if (!s.Alive)
                {
                    coat = new Color(0.35f, 0.36f, 0.40f);
                }
                if (s.Alive)
                {
                    Rect miniBox = new Rect(r.Swatch.X - 3f, r.Swatch.Y - 4f, r.Swatch.W + 8f, r.Swatch.H + 8f);
                    DrawPortrait(miniBox, s.Name);
                }
                else
                {
                    Fill(ToRect(r.Swatch), coat);
                }

                string tip = TraitLabel(s.Trait) + " - " + TraitHint(s.Trait) + (string.IsNullOrEmpty(s.Backstory) ? "" : "\n" + s.Backstory)
                    + "\nHP " + s.Health + "  ·  Morale " + s.Morale
                    + "\nHunger " + s.Hunger + "/100  ·  Cold " + s.Cold + "/100  ·  Injury " + s.Injury + "/100"
                    + (s.IsInjured() ? "\nInjured: half work output; Rest heals faster with Clara's nursing." : "");
                Color prev = GUI.color;
                GUI.color = s.Alive ? Color.white : new Color(0.55f, 0.56f, 0.60f);
                GUI.skin.label.fontSize = Fs(14);
                GUI.Label(ToRect(r.Name), new GUIContent(s.Name, (GUI.enabled && !LogCovers(mouse)) ? tip : ""));
                GUI.skin.label.fontSize = size;
                GUI.color = prev;

                if (s.Alive && state.Phase == DayPhase.Planning)
                {
                    for (int j = 0; j < JobIcons.Jobs.Length; j++)
                    {
                        DrawJobButton(s, JobIcons.Jobs[j], r.Jobs[j]);
                    }
                }
                DrawSurvivorBadges(s, r.Status.X, r.Status.Y, r.Status.W);
                if (s.Alive)
                {
                    DrawSurvivorNeeds(s, r.NeedBars, state.Season);
                }
                Fill(new Rect(r.Row.X + 4f, r.Row.Bottom - 1f, r.Row.W - 8f, 1f), new Color(1f, 1f, 1f, 0.06f));

                if (i == firstScoutIndex)
                {
                    DrawInlineScoutPicker(state, i);
                }
            }

            int lastIdx = Math.Max(0, state.Survivors.Count - 1);
            float belowRowsY = CampUiLayout.Row(_layout, lastIdx, firstScoutIndex).Row.Bottom + 10f;
            if (firstScoutIndex == lastIdx)
            {
                belowRowsY += CampUiLayout.ScoutSubRowHeight;
            }
            belowRowsY = DrawRationControl(state, belowRowsY);
            belowRowsY = DrawMorningExpeditionToast(state, belowRowsY);

            TipDef playTip = ContextualTips.ActivePlayTip(state, firstScoutIndex >= 0, _profile);
            if (playTip != null)
            {
                DrawPlayContextualTip(playTip, belowRowsY + 6f);
            }
        }

        void DrawInlineScoutPicker(GameState state, int scoutIndex)
        {
            UiRect sub = CampUiLayout.ScoutSubRow(_layout, scoutIndex);
            UiRect labelRect;
            ExpeditionSiteDef[] seasonSites = ExpeditionCatalog.SitesForSeason(state.Season);
            UiRect[] btnRects = CampUiLayout.ScoutSiteButtons(_layout, scoutIndex, seasonSites.Length, out labelRect);

            Fill(new Rect(sub.X, sub.Y + 2f, 2f, sub.H - 4f), new Color(0.95f, 0.72f, 0.32f, 0.85f));

            int prevSize = GUI.skin.label.fontSize;
            int prevBtnSize = GUI.skin.button.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;
            ExpeditionSite selected = ExpeditionCatalog.EffectiveSite(state);

            GUI.skin.label.fontSize = Fs(11);
            GUI.skin.label.fontStyle = FontStyle.Bold;
            DrawTinted(ToRect(labelRect), "Site:", new Color(0.86f, 0.76f, 0.56f));
            GUI.skin.label.fontStyle = prevStyle;

            EnsureSelectedStyle();
            GUI.skin.button.fontSize = Fs(12);
            int prevSelSize = _selectedJob.fontSize;
            _selectedJob.fontSize = Fs(12);
            Vector2 mouse = GuiMouse();

            for (int i = 0; i < seasonSites.Length; i++)
            {
                ExpeditionSiteDef def = seasonSites[i];
                bool unlocked = ExpeditionCatalog.IsUnlocked(def.Id, state);
                bool isSel = def.Id == selected;
                Rect r = ToRect(btnRects[i]);

                bool prevEnabled = GUI.enabled;
                GUI.enabled = prevEnabled && unlocked;
                GUIStyle style = isSel ? _selectedJob : GUI.skin.button;
                if (GUI.Button(r, def.ShortName, style) && prevEnabled && unlocked)
                {
                    PlayClick();
                    _sim.SetExpedition(def.Id);
                    SaveNow();
                }
                GUI.enabled = prevEnabled;

                if (prevEnabled && r.Contains(mouse))
                {
                    if (!unlocked)
                    {
                        _jobTooltip = def.Name + " (Unlocks Day " + ExpeditionCatalog.EffectiveUnlockDay(def.Id, state) + ")";
                    }
                    else
                    {
                        string disc = ExpeditionCatalog.HasRemainingDiscovery(def.Id, state) ? "Unexplored lead" : "Searched";
                        _jobTooltip = def.Name + " · " + def.RiskLabel + "\n" + def.RewardSummary + " (" + disc + ")";
                    }
                }
            }

            _selectedJob.fontSize = prevSelSize;
            GUI.skin.button.fontSize = prevBtnSize;
            GUI.skin.label.fontSize = prevSize;
        }

        float DrawRationControl(GameState state, float startY)
        {
            if (state.Phase != DayPhase.Planning)
            {
                return startY;
            }
            float x = _panelX;
            float w = _panelW;
            int eaters = state.LivingCount();
            float labelW = 72f;
            float gap = 5f;
            float btnW = (w - labelW - gap * 2f) / 3f;
            float h = CampUiLayout.RationsRowHeight;

            int prevSize = GUI.skin.label.fontSize;
            int prevBtnSize = GUI.skin.button.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;
            GUI.skin.label.fontSize = Fs(12);
            GUI.skin.label.fontStyle = FontStyle.Bold;
            DrawTinted(new Rect(x, startY + 4f, labelW, 20f), "RATIONS", new Color(0.92f, 0.72f, 0.38f));
            GUI.skin.label.fontStyle = prevStyle;

            EnsureSelectedStyle();
            GUI.skin.button.fontSize = Fs(13);
            int prevSelSize = _selectedJob.fontSize;
            _selectedJob.fontSize = Fs(13);
            Vector2 mouse = GuiMouse();
            RationLevel[] levels = { RationLevel.Full, RationLevel.Short, RationLevel.Meager };
            string[] names = { "Full", "Short", "Meager" };

            for (int i = 0; i < levels.Length; i++)
            {
                RationLevel lvl = levels[i];
                int cost = Rules.RationFoodCost(eaters, lvl);
                Rect r = new Rect(x + labelW + i * (btnW + gap), startY, btnW, h);
                bool active = state.Rations == lvl;
                if (GUI.Button(r, names[i] + " (" + cost + ")", active ? _selectedJob : GUI.skin.button))
                {
                    PlayClick();
                    _sim.SetRations(lvl);
                    SaveNow();
                }
                if (GUI.enabled && r.Contains(mouse))
                {
                    if (lvl == RationLevel.Full)
                        _jobTooltip = "Full rations (" + cost + " food tonight): Keeps morale steady and heals well.";
                    else if (lvl == RationLevel.Short)
                        _jobTooltip = "Short rations (" + cost + " food tonight): Saves food. -3 morale/-1 hp adults; Milo -5 morale/-3 hp.";
                    else
                        _jobTooltip = "Meager rations (" + cost + " food tonight): Deep savings. -5 morale/-4 hp adults; Milo suffers -9 morale/-8 hp and -2 Bond.";
                }
            }

            _selectedJob.fontSize = prevSelSize;
            GUI.skin.button.fontSize = prevBtnSize;
            GUI.skin.label.fontSize = prevSize;
            return startY + h + 10f;
        }

        /// <summary>Transient morning expedition card: shows on arrival before jobs are assigned, dismissible or auto-cleared on first assignment.</summary>
        float DrawMorningExpeditionToast(GameState state, float startY)
        {
            if (string.IsNullOrEmpty(state.LastExpeditionReport) || state.Phase != DayPhase.Planning)
            {
                return startY;
            }
            if (state.PendingJournal || state.PendingChapter > 0)
            {
                return startY;
            }
            if (_dismissedExpeditionDay == state.Day || AnyAssignedToday(state))
            {
                return startY;
            }

            if (_expeditionToastDay != state.Day)
            {
                _expeditionToastDay = state.Day;
                _expeditionToastStart = Time.unscaledTime;
            }
            if (!PlaytestLaunch.AutoEnabled && Time.unscaledTime - _expeditionToastStart > ExpeditionToastSeconds)
            {
                _dismissedExpeditionDay = state.Day;
                return startY;
            }

            float avail = _layout.ContentBottom - startY - 8f;
            if (avail < 84f) return startY;

            float x = _panelX;
            float w = _panelW;
            float h = Mathf.Min(_textSize == TextSizeMode.Large ? 124f : 104f, avail);
            Fill(new Rect(x, startY + 4f, w, h), new Color(0.09f, 0.13f, 0.18f, 0.94f));
            Fill(new Rect(x, startY + 4f, 3f, h), new Color(0.45f, 0.72f, 0.88f));

            int prevSize = GUI.skin.label.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;
            GUI.skin.label.fontSize = Fs(11);
            GUI.skin.label.fontStyle = FontStyle.Bold;
            string hdr = string.IsNullOrEmpty(state.LastExpeditionSiteName)
                ? "MORNING REPORT"
                : "MORNING REPORT · " + state.LastExpeditionSiteName.ToUpperInvariant();
            DrawTinted(new Rect(x + 12f, startY + 10f, w - 46f, 18f), hdr, new Color(0.58f, 0.82f, 0.95f));
            GUI.skin.label.fontStyle = prevStyle;

            if (GUI.Button(new Rect(x + w - 28f, startY + 8f, 22f, 20f), "×"))
            {
                PlayClick();
                _dismissedExpeditionDay = state.Day;
            }

            GUI.skin.label.fontSize = Fs(12);
            DrawTinted(new Rect(x + 12f, startY + 30f, w - 22f, h - 34f), state.LastExpeditionReport, new Color(0.86f, 0.90f, 0.94f));
            GUI.skin.label.fontSize = prevSize;
            return startY + h + 12f;
        }

        void DrawCollapsed3DGuidance(GameState state, bool modal)
        {
            if (modal) return;
            TipDef tip = ContextualTips.ActivePlayTip(state, FirstScoutIndex(state) >= 0, _profile);
            float w = Mathf.Min(460f, HudPanelState.RailLeft(_vw) - 48f);
            if (w < 240f) return;
            float bottom = Mathf.Min(_layout.BottomBarY, _vh - 58f) - 14f;

            bool report = !string.IsNullOrEmpty(state.LastExpeditionReport) && state.Phase == DayPhase.Planning
                && !state.PendingJournal && state.PendingChapter <= 0
                && _dismissedExpeditionDay != state.Day && !AnyAssignedToday(state);

            if (tip != null)
            {
                float cardH = _textSize == TextSizeMode.Large ? 132f : 112f;
                bottom -= cardH;
                TipDef shown = ContextualTips.ForView(tip, true, true);
                DrawContextualTipCard(shown, 24f, bottom, w, cardH);
                bottom -= 10f;
            }
            if (report)
            {
                float h = _textSize == TextSizeMode.Large ? 132f : 112f;
                // Reuse the panel's morning report card, drawn in the lower-left of the 3D camp.
                float oldX = _panelX, oldW = _panelW;
                _panelX = 24f;
                _panelW = w;
                try
                {
                    DrawMorningExpeditionToast(state, bottom - h - 4f);
                }
                finally
                {
                    _panelX = oldX;
                    _panelW = oldW;
                }
            }
        }

        void DrawPlayContextualTip(TipDef tip, float hy)
        {
            if (Active3DView())
            {
                tip = ContextualTips.ForView(tip, true, false);
            }
            float cardH = _textSize == TextSizeMode.Large ? 116f : 98f;
            float avail = _layout.ContentBottom - hy - 6f;
            if (avail >= cardH)
            {
                DrawContextualTipCard(tip, _panelX, hy, _panelW, cardH);
            }
            else
            {
                // When 5 survivors + scout picker fill the right panel, tuck the tip cleanly at bottom-left of the scene.
                float fw = Mathf.Min(420f, _panelX - 40f);
                if (fw >= 240f)
                {
                    DrawContextualTipCard(tip, 24f, _layout.BottomBarY - cardH - 14f, fw, cardH);
                }
            }
        }

        void DrawContextualTipCard(TipDef tip, float x, float y, float w, float h)
        {
            if (tip == null) return;
            Fill(new Rect(x, y, w, h), new Color(0.08f, 0.11f, 0.16f, 0.96f));
            Fill(new Rect(x, y, 3f, h), new Color(0.95f, 0.72f, 0.32f));

            int prevSize = GUI.skin.label.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;
            bool prevWrap = GUI.skin.label.wordWrap;
            GUI.skin.label.wordWrap = true;

            GUI.skin.label.fontSize = Fs(11);
            GUI.skin.label.fontStyle = FontStyle.Bold;
            DrawTinted(new Rect(x + 12f, y + 7f, w - 88f, 18f), tip.Title, new Color(0.95f, 0.72f, 0.32f));
            GUI.skin.label.fontStyle = FontStyle.Normal;

            int prevBtn = GUI.skin.button.fontSize;
            GUI.skin.button.fontSize = Fs(12);
            if (GUI.Button(new Rect(x + w - 70f, y + 5f, 62f, 22f), "Got it"))
            {
                PlayClick();
                if (_profile != null)
                {
                    _profile.MarkTipSeen(tip.Id);
                    PersistProfile();
                }
            }
            GUI.skin.button.fontSize = prevBtn;

            GUI.skin.label.fontSize = Fs(12);
            DrawTinted(new Rect(x + 12f, y + 29f, w - 22f, h - 34f), tip.Body, new Color(0.86f, 0.90f, 0.94f));

            GUI.skin.label.wordWrap = prevWrap;
            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.fontStyle = prevStyle;
        }

        void DrawRestartConfirmModal(GameState state)
        {
            DrawModalBackdrop();
            float w = 440f;
            float h = 210f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;
            DrawOpaquePanel(new Rect(x, y, w, h), "");

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 12;
            DrawTinted(new Rect(x + 24f, y + 18f, w - 48f, 20f), "CONFIRM RESTART", new Color(0.95f, 0.72f, 0.32f));
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 21;
            DrawTinted(new Rect(x + 24f, y + 40f, w - 48f, 30f), "Restart this winter?", new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = FontStyle.Normal;
            GUI.skin.label.fontSize = 15;
            DrawTinted(new Rect(x + 32f, y + 78f, w - 64f, 52f),
                "Your current progress on Day " + state.Day + " will be lost and a new winter will begin.",
                new Color(0.84f, 0.88f, 0.93f));

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontStyle = prevStyle;

            EnsureSelectedStyle();
            if (GUI.Button(new Rect(x + 36f, y + h - 54f, 165f, 36f), "Cancel"))
            {
                PlayClick();
                _confirmRestart = false;
            }
            if (GUI.Button(new Rect(x + w - 201f, y + h - 54f, 165f, 36f), "Restart winter", _selectedJob))
            {
                PlayClick();
                _confirmRestart = false;
                StartNewRun(null, false);
            }
        }

        static Rect ToRect(UiRect r)
        {
            return new Rect(r.X, r.Y, r.W, r.H);
        }

        readonly Dictionary<Job, Texture2D> _jobIcons = new Dictionary<Job, Texture2D>();
        GUIStyle _jobClickStyle;
        string _jobTooltip;
        bool _modalOpen;

        static Color ToColor(UiColor c)
        {
            return new Color(c.R / 255f, c.G / 255f, c.B / 255f, 1f);
        }

        Texture2D JobIconTexture(Job job)
        {
            Texture2D tex;
            if (_jobIcons.TryGetValue(job, out tex))
            {
                return tex;
            }
            string[] pattern = JobIcons.Pattern(job);
            tex = new Texture2D(JobIcons.Size, JobIcons.Size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color clear = new Color(1f, 1f, 1f, 0f);
            for (int row = 0; row < JobIcons.Size; row++)
            {
                for (int col = 0; col < JobIcons.Size; col++)
                {
                    tex.SetPixel(col, JobIcons.Size - 1 - row, pattern[row][col] == '#' ? Color.white : clear);
                }
            }
            tex.Apply();
            _jobIcons[job] = tex;
            return tex;
        }

        void DrawJobButton(Survivor s, Job job, UiRect slot)
        {
            bool previousEnabled = GUI.enabled;
            Rect button = ToRect(slot);
            Vector2 mouse = GuiMouse();
            bool hovered = previousEnabled && JobIcons.Contains(slot, mouse.x, mouse.y);
            if (hovered && LogCovers(mouse))
            {
                hovered = false;
            }
            JobButtonState visual = JobIcons.State(s, job, hovered);
            bool enabled = previousEnabled && JobIcons.Enabled(s, job);

            if (_jobClickStyle == null)
            {
                // Invisible but still handles clicks; the flat background is drawn below.
                _jobClickStyle = new GUIStyle();
            }

            Fill(button, ToColor(JobIcons.Background(visual)));
            GUI.enabled = enabled;
            bool clicked = GUI.Button(button, "", _jobClickStyle);
            GUI.enabled = previousEnabled;
            if (clicked && enabled)
            {
                PlayClick();
                _sim.Assign(s.Id, job);
                _status = "";
                SaveNow();
            }

            visual = JobIcons.State(s, job, hovered);
            if (clicked && enabled)
            {
                Fill(button, ToColor(JobIcons.Background(visual)));
            }
            Color previous = GUI.color;
            GUI.color = ToColor(JobIcons.Foreground(visual));
            GUI.DrawTexture(ToRect(JobIcons.IconRect(slot)), JobIconTexture(job));
            GUI.color = previous;

            if (visual == JobButtonState.Selected)
            {
                Color edge = new Color(1f, 0.92f, 0.55f);
                Fill(new Rect(button.x, button.y, button.width, 2), edge);
                Fill(new Rect(button.x, button.yMax - 2, button.width, 2), edge);
                Fill(new Rect(button.x, button.y, 2, button.height), edge);
                Fill(new Rect(button.xMax - 2, button.y, 2, button.height), edge);
            }
            if (hovered)
            {
                string baseTip = JobIcons.Tooltip(s, job);
                if (job == Job.Scout && !s.IsChild && _sim != null)
                {
                    ExpeditionSiteDef dest = ExpeditionCatalog.Get(ExpeditionCatalog.EffectiveSite(_sim.State));
                    baseTip = baseTip + "\nDestination: " + dest.Name + " (" + dest.RiskLabel + ")";
                }
                _jobTooltip = baseTip;
            }
        }

        bool LogCovers(Vector2 mouse)
        {
            if (!_logOpen)
            {
                return false;
            }
            float w = Mathf.Min(760f, _vw - 32f);
            float h = 230f;
            return new Rect(16f, _vh - 46f - 12f - h, w, h).Contains(mouse);
        }

        GUIStyle _selectedJob;
        Texture2D _selectedJobTex;

        void EnsureSelectedStyle()
        {
            if (_selectedJob != null)
            {
                return;
            }
            _selectedJobTex = MakeColor(new Color(0.96f, 0.68f, 0.18f));
            _selectedJob = new GUIStyle(GUI.skin.button);
            _selectedJob.normal.background = _selectedJobTex;
            _selectedJob.hover.background = _selectedJobTex;
            _selectedJob.active.background = _selectedJobTex;
            _selectedJob.focused.background = _selectedJobTex;
            _selectedJob.normal.textColor = new Color(0.10f, 0.07f, 0.02f);
            _selectedJob.hover.textColor = new Color(0.10f, 0.07f, 0.02f);
            _selectedJob.active.textColor = new Color(0.10f, 0.07f, 0.02f);
            _selectedJob.focused.textColor = new Color(0.10f, 0.07f, 0.02f);
            _selectedJob.fontStyle = FontStyle.Bold;
        }

        public void SetBuildDrawerOpen(bool open, bool craftTab = false)
        {
            _buildOpen = open;
            _craftTab = craftTab;
            if (open) _logOpen = false;
        }

        void DrawBuildDrawer(GameState state, float bottomBarTop)
        {
            UiRect dr = CampUiLayout.BuildDrawerRect(_layout);
            float dx = dr.X;
            float dy = dr.Y;
            float dw = dr.W;
            float dh = dr.H;
            DrawOpaquePanel(new Rect(dx, dy, dw, dh), _craftTab ? "WORKSHOP CRAFTING" : "CAMP BUILDINGS & UPGRADES");

            int prevSize = GUI.skin.label.fontSize;
            int prevBtnSize = GUI.skin.button.fontSize;
            float cy = dy + 38f;
            float innerX = dx + 14f;
            float innerW = dw - 28f;

            // Calm 2-tab switcher: Build | Craft
            EnsureSelectedStyle();
            GUI.skin.button.fontSize = Fs(14);
            int prevSelSize = _selectedJob.fontSize;
            _selectedJob.fontSize = Fs(14);
            if (GUI.Button(new Rect(innerX, cy, 110f, 28f), "Build", !_craftTab ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                _craftTab = false;
            }
            string craftTabLabel = state.MedicineStock > 0 ? ("Craft (" + state.MedicineStock + " med)") : "Craft";
            if (GUI.Button(new Rect(innerX + 116f, cy, 140f, 28f), craftTabLabel, _craftTab ? _selectedJob : GUI.skin.button))
            {
                PlayClick();
                _craftTab = true;
            }
            cy += 34f;

            float listBottom = dy + dh - 10f;
            TipDef drawerTip = ContextualTips.ActiveDrawerTip(_craftTab, _profile);
            if (drawerTip != null)
            {
                float dtH = _textSize == TextSizeMode.Large ? 96f : 82f;
                DrawContextualTipCard(drawerTip, innerX, cy, innerW, dtH);
                cy += dtH + 6f;
            }
            if (_craftTab)
            {
                DrawCraftTabContent(state, innerX, cy, innerW, listBottom - cy);
                _selectedJob.fontSize = prevSelSize;
                GUI.skin.button.fontSize = prevBtnSize;
                GUI.skin.label.fontSize = prevSize;
                return;
            }

            BuildingDef active = BuildingCatalog.ActiveProject(state);
            GUI.skin.label.fontSize = Fs(12);
            string headerNote = active != null
                ? ("Active project: " + active.Name + " (" + (BuildingCatalog.GetProgress(state, active.Id)?.DaysDone ?? 0) + "/" + active.LaborDays + " work days)")
                : "Select a structure to build, then assign someone to Build.";
            float hdrH = _textSize == TextSizeMode.Large ? 34f : 24f;
            DrawTinted(new Rect(innerX, cy, innerW, hdrH), headerNote, new Color(0.95f, 0.80f, 0.45f));
            cy += hdrH + 4f;

            IReadOnlyList<BuildingDef> all = BuildingCatalog.All;
            float rowH = _textSize == TextSizeMode.Large ? 50f : 44f;
            float builderBarH = (active != null && state.Phase == DayPhase.Planning) ? 58f : 0f;
            float viewH = Mathf.Max(80f, listBottom - cy - builderBarH);
            float contentH = all.Count * rowH + 4f;
            bool needsScroll = contentH > viewH + 1f;
            float rowW = needsScroll ? (innerW - 18f) : innerW;

            Rect viewRect = new Rect(innerX, cy, innerW, viewH);
            Rect contentRect = new Rect(0f, 0f, rowW, contentH);
            Vector2 localMouse = GuiMouse();
            bool inView = viewRect.Contains(localMouse);

            _buildScroll = GUI.BeginScrollView(viewRect, _buildScroll, contentRect);
            float ry = 0f;
            for (int i = 0; i < all.Count; i++)
            {
                BuildingDef def = all[i];
                BuildingProgress prog = BuildingCatalog.GetProgress(state, def.Id);
                bool built = prog != null && prog.Built;
                bool inProg = state.ActiveBuildId == (int)def.Id && !built;

                Color rowBg = built
                    ? new Color(0.16f, 0.22f, 0.17f, 0.90f)
                    : (inProg ? new Color(0.24f, 0.20f, 0.12f, 0.92f) : new Color(0.14f, 0.16f, 0.21f, 0.88f));
                Fill(new Rect(0f, ry, rowW, rowH - 4f), rowBg);

                GUI.skin.label.fontSize = Fs(13);
                string costText = def.FoodCost > 0 ? (def.WoodCost + "w, " + def.FoodCost + "f · " + def.LaborDays + "d") : (def.WoodCost + "w · " + def.LaborDays + "d");
                DrawTinted(new Rect(8f, ry + 2f, rowW - 106f, 22f), def.Name + "  (" + costText + ")", built ? new Color(0.58f, 0.88f, 0.56f) : Color.white);
                GUI.skin.label.fontSize = Fs(11);
                DrawTinted(new Rect(8f, ry + (_textSize == TextSizeMode.Large ? 24f : 21f), rowW - 106f, 20f), def.EffectSummary, new Color(0.74f, 0.78f, 0.84f));

                Rect btnR = new Rect(rowW - 92f, ry + (rowH - 32f) * 0.5f, 84f, 28f);
                if (built)
                {
                    GUI.skin.label.fontSize = Fs(12);
                    DrawTinted(btnR, "Built", new Color(0.56f, 0.88f, 0.54f));
                }
                else if (inProg)
                {
                    GUI.skin.label.fontSize = Fs(12);
                    DrawTinted(btnR, (prog != null ? prog.DaysDone : 0) + "/" + def.LaborDays + " days", new Color(0.96f, 0.78f, 0.36f));
                }
                else
                {
                    string reason;
                    bool ok = BuildingCatalog.CanStart(state, def.Id, out reason);
                    bool prevEn = GUI.enabled;
                    GUI.enabled = prevEn && ok;
                    string label = def.SpringOnly && state.Season == Season.Winter ? "Spring" : "Start";
                    if (GUI.Button(btnR, label))
                    {
                        PlayClick();
                        try
                        {
                            _sim.StartBuilding(def.Id);
                            _status = "Started " + def.Name + ".";
                            SaveNow();
                        }
                        catch (Exception ex) { _status = ex.Message; }
                    }
                    GUI.enabled = prevEn;
                    if (prevEn && inView && btnR.Contains(Event.current.mousePosition))
                    {
                        _jobTooltip = ok ? ("Start " + def.Name + " (" + costText + ")") : reason;
                    }
                }
                ry += rowH;
            }
            GUI.EndScrollView();

            if (active != null && state.Phase == DayPhase.Planning)
            {
                float bTop = cy + viewH + 6f;
                GUI.skin.label.fontSize = Fs(12);
                DrawTinted(new Rect(innerX, bTop, innerW, 20f), "Assign builder today:", new Color(0.90f, 0.85f, 0.72f));
                bTop += 22f;
                float bx = innerX;
                int living = 0;
                for (int i = 0; i < state.Survivors.Count; i++)
                {
                    if (state.Survivors[i].Alive && !state.Survivors[i].ForcedRestToday) living++;
                }
                float btnW = living > 4 ? Mathf.Floor((innerW - (living - 1) * 6f) / living) : 78f;
                if (btnW < 62f) btnW = 62f;
                for (int i = 0; i < state.Survivors.Count; i++)
                {
                    Survivor s = state.Survivors[i];
                    if (!s.Alive || s.ForcedRestToday) continue;
                    string shortName = s.Name.IndexOf(' ') > 0 ? s.Name.Substring(0, s.Name.IndexOf(' ')) : s.Name;
                    bool assigned = s.Job == Job.Build;
                    if (GUI.Button(new Rect(bx, bTop, btnW, 28f), assigned ? (shortName + "*") : shortName, assigned ? _selectedJob : GUI.skin.button))
                    {
                        PlayClick();
                        _sim.Assign(s.Id, Job.Build);
                        _status = s.Name + " assigned to build " + active.Name + ".";
                        SaveNow();
                    }
                    bx += btnW + 6f;
                    if (bx + btnW > innerX + innerW + 2f) break;
                }
            }

            _selectedJob.fontSize = prevSelSize;
            GUI.skin.button.fontSize = prevBtnSize;
            GUI.skin.label.fontSize = prevSize;
        }

        void DrawCraftTabContent(GameState state, float innerX, float cy, float innerW, float availH)
        {
            bool hasWorkshop = state.HasBuilding(BuildingId.Workshop);
            GUI.skin.label.fontSize = Fs(12);
            string note = hasWorkshop
                ? ("Workshop ready  ·  Medicine poultices: " + state.MedicineStock)
                : "Build the Workshop on the Build tab to unlock tool and medicine crafting.";
            float noteH = _textSize == TextSizeMode.Large ? 36f : 26f;
            DrawTinted(new Rect(innerX, cy, innerW, noteH), note, hasWorkshop ? new Color(0.62f, 0.90f, 0.60f) : new Color(0.95f, 0.78f, 0.42f));
            cy += noteH + 4f;

            IReadOnlyList<CraftRecipeDef> all = CraftCatalog.All;
            float rowH = _textSize == TextSizeMode.Large ? 52f : 46f;
            float viewH = Mathf.Max(80f, availH - noteH - 4f);
            float contentH = all.Count * rowH + 4f;
            bool needsScroll = contentH > viewH + 1f;
            float rowW = needsScroll ? (innerW - 18f) : innerW;

            Rect viewRect = new Rect(innerX, cy, innerW, viewH);
            Rect contentRect = new Rect(0f, 0f, rowW, contentH);
            bool inView = viewRect.Contains(GuiMouse());

            _craftScroll = GUI.BeginScrollView(viewRect, _craftScroll, contentRect);
            float ry = 0f;
            for (int i = 0; i < all.Count; i++)
            {
                CraftRecipeDef def = all[i];
                bool owned = !def.IsConsumable && state.HasTool(def.Id);
                Fill(new Rect(0f, ry, rowW, rowH - 4f), owned ? new Color(0.16f, 0.22f, 0.17f, 0.90f) : new Color(0.14f, 0.16f, 0.21f, 0.88f));

                GUI.skin.label.fontSize = Fs(13);
                string costText = def.FoodCost > 0 ? (def.WoodCost + "w, " + def.FoodCost + "f") : (def.WoodCost + "w");
                DrawTinted(new Rect(8f, ry + 3f, rowW - 104f, 22f), def.Name + "  (" + costText + ")", owned ? new Color(0.60f, 0.90f, 0.58f) : Color.white);
                GUI.skin.label.fontSize = Fs(11);
                DrawTinted(new Rect(8f, ry + (_textSize == TextSizeMode.Large ? 25f : 23f), rowW - 104f, 20f), def.EffectSummary, new Color(0.74f, 0.78f, 0.84f));

                Rect btnR = new Rect(rowW - 90f, ry + (rowH - 32f) * 0.5f, 82f, 28f);
                if (owned)
                {
                    GUI.skin.label.fontSize = Fs(12);
                    DrawTinted(btnR, "Owned", new Color(0.56f, 0.88f, 0.54f));
                }
                else
                {
                    string reason;
                    bool ok = CraftCatalog.CanCraft(state, def.Id, out reason);
                    bool prevEn = GUI.enabled;
                    GUI.enabled = prevEn && ok;
                    if (GUI.Button(btnR, "Craft"))
                    {
                        PlayClick();
                        try
                        {
                            _sim.Craft(def.Id);
                            _status = "Crafted " + def.Name + ".";
                            SaveNow();
                        }
                        catch (Exception ex) { _status = ex.Message; }
                    }
                    GUI.enabled = prevEn;
                    if (prevEn && inView && btnR.Contains(Event.current.mousePosition))
                    {
                        _jobTooltip = ok ? ("Craft " + def.Name + " (" + costText + ")") : reason;
                    }
                }
                ry += rowH;
            }
            GUI.EndScrollView();
        }

        void DrawLogDrawer(GameState state, float bottomBarTop)
        {
            float w = Mathf.Min(780f, _vw - 32f);
            float h = 280f;
            float x = 16f;
            float y = bottomBarTop - 12f - h;
            Fill(new Rect(x, y, w, h), new Color(0.06f, 0.08f, 0.11f, 0.97f));
            Fill(new Rect(x, y, w, 1), new Color(0.92f, 0.72f, 0.38f, 0.65f));
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.fontSize = 14;
            DrawTinted(new Rect(x + 14, y + 8, 240, 22), "CAMP JOURNAL (" + state.Journal.Count + ")", new Color(0.92f, 0.72f, 0.38f));

            Rect view = new Rect(x + 14, y + 34, w - 28, h - 44);
            if (state.Journal.Count == 0)
            {
                GUI.skin.label.fontSize = 14;
                DrawTinted(new Rect(view.x, view.y + 8, view.width, 40),
                    "No entries yet. The Mercers write in the camp notebook at the end of each day.",
                    new Color(0.74f, 0.78f, 0.84f));
                GUI.skin.label.fontSize = size;
                return;
            }

            const float entryH = 112f;
            int visible = Mathf.Max(1, Mathf.FloorToInt(view.height / entryH));
            int maxStart = Mathf.Max(0, state.Journal.Count - visible);
            string lastTitle = state.Journal[state.Journal.Count - 1].Title;
            bool changed = _logSeenSim != _sim || state.Journal.Count != _logSeenCount || lastTitle != _logSeenLast;
            if (changed)
            {
                _logStart = maxStart;
                _logSeenSim = _sim;
                _logSeenCount = state.Journal.Count;
                _logSeenLast = lastTitle;
            }
            _logStart = Mathf.Clamp(_logStart, 0, maxStart);

            Event e = Event.current;
            if (e.type == EventType.ScrollWheel && view.Contains(GuiMouse()))
            {
                _logStart += e.delta.y > 0f ? 1 : -1;
                _logStart = Mathf.Clamp(_logStart, 0, maxStart);
                e.Use();
            }

            int end = Mathf.Min(state.Journal.Count, _logStart + visible);
            for (int i = _logStart; i < end; i++)
            {
                JournalEntry entry = state.Journal[i];
                float ey = view.y + (i - _logStart) * entryH;
                GUI.skin.label.fontSize = 14;
                DrawTinted(new Rect(view.x, ey, view.width, 20), entry.Title + "  —  " + entry.Author, new Color(0.95f, 0.74f, 0.36f));
                GUI.skin.label.fontSize = 14;
                DrawTinted(new Rect(view.x, ey + 22, view.width, entryH - 28), entry.Body, new Color(0.86f, 0.89f, 0.93f));
                if (i + 1 < end)
                {
                    Fill(new Rect(view.x, ey + entryH - 4, view.width, 1), new Color(1f, 1f, 1f, 0.08f));
                }
            }
            if (maxStart > 0)
            {
                GUI.skin.label.fontSize = 13;
                DrawTinted(new Rect(x + w - 160, y + 8, 146, 20), "Scroll for older", new Color(0.55f, 0.58f, 0.64f));
            }
            GUI.skin.label.fontSize = size;
        }

        void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            string tip = !string.IsNullOrEmpty(_jobTooltip) ? _jobTooltip : (_modalOpen ? null : GUI.tooltip);
            if (string.IsNullOrEmpty(tip))
            {
                return;
            }
            Vector2 m = GuiMouse();
            Rect box = ToRect(JobIcons.TooltipRect(tip, m.x, m.y, _vw, _vh));
            Fill(box, new Color(0.04f, 0.05f, 0.07f, 0.97f));
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.fontSize = 14;
            string[] lines = tip.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                GUI.Label(new Rect(box.x + 10, box.y + 4 + i * 22, box.width - 16, 22), lines[i]);
            }
            GUI.skin.label.fontSize = size;
        }

        void DrawSceneTags()
        {
            DrawSceneTag(new Rect(18 + 6 * 2, 86 + 128 * 2, 48, 16), "WOOD");
            DrawSceneTag(new Rect(18 + 282 * 2, 86 + 128 * 2, 50, 16), "FOOD");
            DrawSceneTag(new Rect(18 + 176 * 2, 86 + 8 * 2, 62, 16), "SCOUT");
            DrawSceneTag(new Rect(18 + 146 * 2, 86 + 72 * 2, 42, 16), "FIRE");
            DrawSceneTag(new Rect(18 + 184 * 2, 86 + 160 * 2, 40, 16), "SICK");
        }

        void DrawSceneTag(Rect rect, string text)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.05f, 0.06f, 0.08f, 0.72f);
            GUI.DrawTexture(rect, _pixel);
            GUI.color = new Color(0.95f, 0.90f, 0.75f, 1f);
            TextAnchor align = GUI.skin.label.alignment;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 11;
            GUI.Label(rect, text);
            GUI.skin.label.fontSize = size;
            GUI.skin.label.alignment = align;
            GUI.color = previous;
        }

        void DrawModalBackdrop(float alpha = 0.72f)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, _vw, _vh), _pixel);
            GUI.color = previous;
        }

        void DrawOpaquePanel(Rect rect, string title)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.07f, 0.09f, 0.13f, 1f);
            GUI.DrawTexture(rect, _pixel);
            GUI.color = new Color(0.85f, 0.62f, 0.28f, 1f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2), _pixel);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - 2, rect.width, 2), _pixel);
            GUI.DrawTexture(new Rect(rect.x, rect.y, 2, rect.height), _pixel);
            GUI.DrawTexture(new Rect(rect.xMax - 2, rect.y, 2, rect.height), _pixel);
            GUI.color = previous;
            GUI.Label(new Rect(rect.x, rect.y + 6, rect.width, 24), title, CenteredTitle());
        }

        GUIStyle _centeredTitle;

        GUIStyle CenteredTitle()
        {
            if (_centeredTitle == null)
            {
                _centeredTitle = new GUIStyle(GUI.skin.label);
                _centeredTitle.alignment = TextAnchor.MiddleCenter;
                _centeredTitle.fontStyle = FontStyle.Bold;
            }
            return _centeredTitle;
        }

        float ModalAlpha(string key)
        {
            if (_lastModalKey != key)
            {
                _lastModalKey = key;
                _modalFadeStart = Time.unscaledTime;
                if (_audio != null && (key.StartsWith("chapter_") || key.StartsWith("story_") || key.StartsWith("event_") || key.StartsWith("journal_") || key.StartsWith("ending_") || key == "coldopen:0"))
                {
                    _audio.PlayStoryChime();
                }
            }
            return Mathf.Clamp01((Time.unscaledTime - _modalFadeStart) / 0.28f);
        }

        Color SpeakerAccent(string speaker)
        {
            if (string.IsNullOrEmpty(speaker)) return new Color(0.95f, 0.72f, 0.32f);
            string s = speaker.ToLowerInvariant();
            if (s.Contains("david")) return new Color(0.92f, 0.60f, 0.26f);
            if (s.Contains("clara")) return new Color(0.46f, 0.68f, 0.96f);
            if (s.Contains("milo")) return new Color(0.48f, 0.80f, 0.50f);
            if (s.Contains("elias")) return new Color(0.86f, 0.44f, 0.38f);
            if (s.Contains("nora")) return new Color(0.76f, 0.56f, 0.88f);
            return new Color(0.95f, 0.72f, 0.32f);
        }

        Survivor FindSpeakerSurvivor(string speaker)
        {
            if (_sim == null || _sim.State == null || string.IsNullOrEmpty(speaker)) return null;
            string low = speaker.ToLowerInvariant();
            for (int i = 0; i < _sim.State.Survivors.Count; i++)
            {
                Survivor sv = _sim.State.Survivors[i];
                if (sv.Name != null && low.Contains(sv.Name.Split(' ')[0].ToLowerInvariant()))
                {
                    return sv;
                }
            }
            return null;
        }

        void DrawPortrait(Rect box, string speaker)
        {
            Color accent = SpeakerAccent(speaker);
            CharacterKind ch = CharacterArt.ResolveCharacter(speaker);
            bool isChild = ch == CharacterKind.Milo;
            bool isClara = ch == CharacterKind.Clara;
            bool isElias = ch == CharacterKind.Elias;
            bool isNora = ch == CharacterKind.Nora;
            bool isDavid = ch == CharacterKind.David;
            bool isMini = box.width < 34f;

            int day = _sim != null ? _sim.State.Day : 1;
            Season season = SeasonCalendar.SeasonForDay(day);
            ClothingTier clothing = CharacterArt.ClothingForDay(day);

            Survivor live = FindSpeakerSurvivor(speaker);
            bool sick = live != null && live.Sick;
            bool injured = live != null && live.IsInjured();
            bool coldCue = CharacterArt.IsColdCue(live, day);
            bool tiredCue = CharacterArt.IsTiredCue(live);
            bool distressed = sick || injured || coldCue || (live != null && (live.Hunger >= 55 || live.Health < 45));
            bool upbeat = live != null && !distressed && !tiredCue && live.Morale >= 72;

            // Season-tinted layered backdrop
            Color bgTop = season == Season.Winter ? new Color(0.10f, 0.14f, 0.22f, 1f)
                : (season == Season.Spring ? new Color(0.13f, 0.19f, 0.19f, 1f)
                : (season == Season.Summer ? new Color(0.16f, 0.23f, 0.30f, 1f)
                : new Color(0.20f, 0.16f, 0.14f, 1f)));
            Color bgBot = season == Season.Winter ? new Color(0.15f, 0.17f, 0.25f, 0.85f)
                : (season == Season.Spring ? new Color(0.17f, 0.24f, 0.19f, 0.85f)
                : (season == Season.Summer ? new Color(0.26f, 0.24f, 0.17f, 0.85f)
                : new Color(0.28f, 0.18f, 0.12f, 0.85f)));
            Fill(box, bgTop);
            Fill(new Rect(box.x + 2, box.y + box.height * 0.56f, box.width - 4, box.height * 0.44f - 2), bgBot);
            float border = isMini ? 1f : 2f;
            Color frameCol = coldCue ? Color.Lerp(accent, new Color(0.55f, 0.80f, 0.98f), 0.45f) : accent;
            Fill(new Rect(box.x, box.y, box.width, border), frameCol);
            Fill(new Rect(box.x, box.yMax - border, box.width, border), frameCol);
            Fill(new Rect(box.x, box.y, border, box.height), frameCol);
            Fill(new Rect(box.xMax - border, box.y, border, box.height), frameCol);

            float cx = box.x + box.width * 0.5f;
            float unit = box.width / 16f;
            Color skin = sick ? new Color(0.80f, 0.81f, 0.68f)
                : (coldCue ? new Color(0.86f, 0.78f, 0.74f)
                : (season == Season.Summer ? new Color(0.91f, 0.72f, 0.55f) : new Color(0.93f, 0.76f, 0.60f)));
            Color skinShade = Color.Lerp(skin, new Color(0.52f, 0.36f, 0.28f), 0.28f);
            Color hair = isElias ? new Color(0.78f, 0.81f, 0.86f)
                : (isClara ? new Color(0.48f, 0.27f, 0.16f)
                : (isNora ? new Color(0.16f, 0.13f, 0.15f)
                : (isChild ? new Color(0.42f, 0.26f, 0.15f) : new Color(0.26f, 0.17f, 0.11f))));
            Color eye = new Color(0.11f, 0.09f, 0.09f);

            // Distinct silhouette shoulders & seasonal outfit
            float shW = (isDavid ? 12.8f : (isElias ? 11.6f : (isNora ? 11.0f : (isClara ? 10.6f : (isChild ? 9.4f : 11.6f))))) * unit;
            float shH = (isChild ? 4.6f : 5.6f) * unit;
            float shY = box.yMax - shH - border;

            Color outfitMain = accent;
            Color outfitInner = Color.Lerp(accent, Color.white, 0.22f);
            if (clothing == ClothingTier.SummerLight)
            {
                outfitMain = isDavid ? new Color(0.68f, 0.34f, 0.24f)
                    : (isClara ? new Color(0.86f, 0.82f, 0.74f)
                    : (isChild ? new Color(0.52f, 0.64f, 0.42f)
                    : (isElias ? new Color(0.74f, 0.68f, 0.54f)
                    : (isNora ? new Color(0.54f, 0.50f, 0.66f) : Color.Lerp(accent, Color.white, 0.25f)))));
                outfitInner = Color.Lerp(outfitMain, Color.black, 0.22f);
            }
            else if (clothing == ClothingTier.Layered)
            {
                outfitMain = isDavid ? new Color(0.26f, 0.30f, 0.36f)
                    : (isClara ? new Color(0.68f, 0.36f, 0.28f)
                    : (isChild ? new Color(0.30f, 0.52f, 0.34f)
                    : (isElias ? new Color(0.52f, 0.50f, 0.38f)
                    : (isNora ? new Color(0.38f, 0.26f, 0.42f) : accent))));
                outfitInner = isDavid ? new Color(0.68f, 0.24f, 0.20f)
                    : (isClara ? new Color(0.90f, 0.86f, 0.78f) : new Color(0.78f, 0.74f, 0.66f));
            }

            Fill(new Rect(cx - shW * 0.5f, shY, shW, shH), outfitMain);
            Fill(new Rect(cx - shW * 0.5f, shY, shW * 0.25f, shH), Color.Lerp(outfitMain, Color.black, 0.22f));

            // Outfit details per season & character
            if (clothing == ClothingTier.WinterHeavy)
            {
                Fill(new Rect(cx - 0.5f * unit, shY + 1.1f * unit, 1.0f * unit, shH - 1.1f * unit), Color.Lerp(outfitMain, Color.black, 0.36f));
                Color scarf = isClara ? new Color(0.90f, 0.85f, 0.74f)
                    : (isDavid ? new Color(0.68f, 0.22f, 0.18f)
                    : (isElias ? new Color(0.82f, 0.80f, 0.74f)
                    : (isNora ? new Color(0.46f, 0.32f, 0.52f) : new Color(0.84f, 0.66f, 0.30f))));
                Fill(new Rect(cx - 3.8f * unit, shY - 0.3f * unit, 7.6f * unit, 1.9f * unit), scarf);
                if (!isMini && isDavid)
                {
                    // Plaid stripe accent on David's winter scarf
                    Fill(new Rect(cx - 2.6f * unit, shY + 0.3f * unit, 5.2f * unit, 0.45f * unit), new Color(0.24f, 0.14f, 0.14f));
                }
            }
            else if (clothing == ClothingTier.Layered)
            {
                // Open jacket/vest showing inner flannel or blouse
                Fill(new Rect(cx - 2.0f * unit, shY, 4.0f * unit, shH), outfitInner);
                if (!isMini && isElias)
                {
                    // Surveyor satchel strap
                    Fill(new Rect(cx + 1.6f * unit, shY, 1.0f * unit, shH), new Color(0.38f, 0.25f, 0.15f));
                }
            }
            else
            {
                // Summer light shirt: open V-collar + character trim
                Fill(new Rect(cx - 1.5f * unit, shY, 3.0f * unit, 1.6f * unit), skinShade);
                if (!isMini && isDavid)
                {
                    // Leather suspenders
                    Fill(new Rect(cx - 3.2f * unit, shY, 0.9f * unit, shH), new Color(0.32f, 0.20f, 0.12f));
                    Fill(new Rect(cx + 2.3f * unit, shY, 0.9f * unit, shH), new Color(0.32f, 0.20f, 0.12f));
                }
                else if (!isMini && isClara)
                {
                    // Nurse satchel strap
                    Fill(new Rect(cx - 2.8f * unit, shY, 0.85f * unit, shH), new Color(0.56f, 0.34f, 0.22f));
                }
            }

            // Injured arm sling / shoulder bandage cue
            if (injured && !isMini)
            {
                Fill(new Rect(cx - shW * 0.36f, shY + 1.2f * unit, shW * 0.72f, 1.3f * unit), new Color(0.94f, 0.92f, 0.88f, 0.92f));
            }

            // Neck
            Fill(new Rect(cx - 1.3f * unit, shY - 1.3f * unit, 2.6f * unit, 1.4f * unit), skinShade);

            // Head silhouette
            float headW = (isChild ? 5.5f : (isDavid ? 6.5f : 6.0f)) * unit;
            float headH = (isChild ? 5.3f : 6.2f) * unit;
            float headY = box.y + (isChild ? 4.3f : 3.1f) * unit;

            // Back hair layer for Clara (low bun) & Nora (dark side braid)
            if (isClara)
            {
                Fill(new Rect(cx - headW * 0.64f, headY + 0.6f * unit, headW * 1.28f, 4.8f * unit), hair);
                if (!isMini)
                {
                    // Low bun silhouette at right-back
                    Fill(new Rect(cx + headW * 0.42f, headY + 3.8f * unit, 1.9f * unit, 2.1f * unit), Color.Lerp(hair, Color.black, 0.15f));
                }
            }
            else if (isNora)
            {
                Fill(new Rect(cx - headW * 0.62f, headY + 0.4f * unit, headW * 1.24f, 4.4f * unit), hair);
                // Signature side braid over left shoulder
                Fill(new Rect(cx - headW * 0.58f, headY + 4.4f * unit, 1.6f * unit, 4.4f * unit), hair);
                if (!isMini)
                {
                    Fill(new Rect(cx - headW * 0.54f, headY + 7.8f * unit, 1.4f * unit, 0.65f * unit), new Color(0.66f, 0.46f, 0.72f));
                }
            }

            // Face block + jaw shade
            Fill(new Rect(cx - headW * 0.5f, headY, headW, headH), skin);
            Fill(new Rect(cx - headW * 0.5f, headY + headH - 1.1f * unit, headW, 1.1f * unit), skinShade);
            if (!isMini && (coldCue || (!distressed && season == Season.Winter)))
            {
                Color cheek = coldCue ? new Color(0.86f, 0.48f, 0.52f, 0.52f) : new Color(0.92f, 0.56f, 0.50f, 0.32f);
                Fill(new Rect(cx - 2.3f * unit, headY + 3.2f * unit, 1.1f * unit, 0.75f * unit), cheek);
                Fill(new Rect(cx + 1.2f * unit, headY + 3.2f * unit, 1.1f * unit, 0.75f * unit), cheek);
            }

            // Headwear & hair by character + season
            if (isChild)
            {
                if (clothing == ClothingTier.WinterHeavy)
                {
                    // Milo's knit pom-pom beanie in Winter / late frost
                    Fill(new Rect(cx - headW * 0.58f, headY - 1.4f * unit, headW * 1.16f, 2.5f * unit), new Color(0.24f, 0.50f, 0.30f));
                    Fill(new Rect(cx - headW * 0.58f, headY + 0.5f * unit, headW * 1.16f, 0.8f * unit), new Color(0.88f, 0.78f, 0.48f));
                    Fill(new Rect(cx - 1.3f * unit, headY - 2.3f * unit, 2.6f * unit, 1.1f * unit), new Color(0.92f, 0.88f, 0.78f));
                }
                else
                {
                    // Tousled chestnut hair in Spring/Summer/Early Autumn
                    Fill(new Rect(cx - headW * 0.56f, headY - 1.1f * unit, headW * 1.12f, 2.3f * unit), hair);
                    Fill(new Rect(cx - 1.6f * unit, headY - 1.5f * unit, 2.2f * unit, 0.9f * unit), hair);
                }
            }
            else if (isElias)
            {
                // Elias's signature wide-brimmed surveyor hat (felt in winter, tan sun hat in summer)
                Color hatCol = clothing == ClothingTier.SummerLight ? new Color(0.70f, 0.62f, 0.46f) : new Color(0.36f, 0.34f, 0.30f);
                Color hatBand = new Color(0.22f, 0.16f, 0.12f);
                Fill(new Rect(cx - headW * 0.88f, headY + 0.2f * unit, headW * 1.76f, 1.0f * unit), hatCol);
                Fill(new Rect(cx - headW * 0.56f, headY - 1.7f * unit, headW * 1.12f, 2.1f * unit), hatCol);
                Fill(new Rect(cx - headW * 0.56f, headY - 0.1f * unit, headW * 1.12f, 0.5f * unit), hatBand);
                // Full silver-grey beard
                Fill(new Rect(cx - headW * 0.50f, headY + headH - 2.1f * unit, headW * 1.00f, 2.2f * unit), hair);
            }
            else if (isDavid)
            {
                if (clothing == ClothingTier.WinterHeavy)
                {
                    // David's logger earflap cap
                    Fill(new Rect(cx - headW * 0.60f, headY - 1.3f * unit, headW * 1.20f, 2.3f * unit), new Color(0.22f, 0.28f, 0.38f));
                    Fill(new Rect(cx - headW * 0.54f, headY + 0.4f * unit, headW * 1.08f, 0.7f * unit), new Color(0.78f, 0.74f, 0.66f));
                    Fill(new Rect(cx - headW * 0.62f, headY + 0.8f * unit, 1.0f * unit, 2.2f * unit), new Color(0.22f, 0.28f, 0.38f));
                    Fill(new Rect(cx + headW * 0.62f - 1.0f * unit, headY + 0.8f * unit, 1.0f * unit, 2.2f * unit), new Color(0.22f, 0.28f, 0.38f));
                }
                else
                {
                    Fill(new Rect(cx - headW * 0.56f, headY - 0.9f * unit, headW * 1.12f, 2.2f * unit), hair);
                }
                // Full trimmed dark brown beard
                Fill(new Rect(cx - headW * 0.50f, headY + headH - 2.0f * unit, headW * 1.00f, 2.0f * unit), new Color(hair.r, hair.g, hair.b, 0.92f));
            }
            else
            {
                // Clara, Nora, or visitors
                Fill(new Rect(cx - headW * 0.56f, headY - 0.9f * unit, headW * 1.12f, 2.2f * unit), hair);
                if (isNora && clothing == ClothingTier.WinterHeavy)
                {
                    // Fur-trimmed trapper hood rim
                    Fill(new Rect(cx - headW * 0.68f, headY - 1.2f * unit, headW * 1.36f, 1.1f * unit), new Color(0.56f, 0.50f, 0.48f));
                }
            }

            // Injured temple bandage / Sick fever cloth
            if (!isMini && injured)
            {
                Fill(new Rect(cx - headW * 0.48f, headY + 1.1f * unit, headW * 0.96f, 0.9f * unit), new Color(0.95f, 0.93f, 0.89f));
                Fill(new Rect(cx + 0.8f * unit, headY + 1.3f * unit, 0.8f * unit, 0.5f * unit), new Color(0.76f, 0.24f, 0.22f, 0.85f));
            }
            else if (!isMini && sick)
            {
                Fill(new Rect(cx - 2.0f * unit, headY + 1.1f * unit, 4.0f * unit, 0.85f * unit), new Color(0.86f, 0.91f, 0.94f, 0.90f));
            }

            // Eyes & expressive brows (with tired heavy-lid cue)
            float eyeY = headY + 2.5f * unit;
            float eyeH = tiredCue && !isMini ? 0.65f * unit : 0.95f * unit;
            Fill(new Rect(cx - 1.8f * unit, eyeY + (tiredCue ? 0.2f * unit : 0f), 0.95f * unit, eyeH), eye);
            Fill(new Rect(cx + 0.85f * unit, eyeY + (tiredCue ? 0.2f * unit : 0f), 0.95f * unit, eyeH), eye);
            if (!isMini)
            {
                if (tiredCue)
                {
                    // Subtle under-eye tiredness shadow
                    Fill(new Rect(cx - 1.9f * unit, eyeY + 1.0f * unit, 1.1f * unit, 0.35f * unit), new Color(0.36f, 0.28f, 0.32f, 0.45f));
                    Fill(new Rect(cx + 0.8f * unit, eyeY + 1.0f * unit, 1.1f * unit, 0.35f * unit), new Color(0.36f, 0.28f, 0.32f, 0.45f));
                }
                else
                {
                    Fill(new Rect(cx - 1.6f * unit, eyeY, 0.35f * unit, 0.35f * unit), new Color(1f, 1f, 1f, 0.78f));
                    Fill(new Rect(cx + 1.05f * unit, eyeY, 0.35f * unit, 0.35f * unit), new Color(1f, 1f, 1f, 0.78f));
                }
                float browOffset = (distressed || tiredCue) ? 0.35f * unit : 0f;
                Fill(new Rect(cx - 2.0f * unit, eyeY - 0.8f * unit + browOffset, 1.3f * unit, 0.45f * unit), hair);
                Fill(new Rect(cx + 0.7f * unit, eyeY - 0.8f * unit + browOffset, 1.3f * unit, 0.45f * unit), hair);

                float mouthY = headY + headH - 1.5f * unit;
                if (distressed)
                {
                    Fill(new Rect(cx - 1.0f * unit, mouthY + 0.2f * unit, 2.0f * unit, 0.45f * unit), new Color(0.42f, 0.24f, 0.20f));
                }
                else if (upbeat)
                {
                    Fill(new Rect(cx - 1.1f * unit, mouthY, 2.2f * unit, 0.45f * unit), new Color(0.48f, 0.26f, 0.22f));
                    Fill(new Rect(cx - 1.3f * unit, mouthY - 0.25f * unit, 0.4f * unit, 0.35f * unit), new Color(0.48f, 0.26f, 0.22f));
                    Fill(new Rect(cx + 0.9f * unit, mouthY - 0.25f * unit, 0.4f * unit, 0.35f * unit), new Color(0.48f, 0.26f, 0.22f));
                }
                else
                {
                    Fill(new Rect(cx - 0.9f * unit, mouthY, 1.8f * unit, 0.42f * unit), new Color(0.45f, 0.25f, 0.20f));
                }

                // Small corner condition badge if sick or cold
                if (sick)
                {
                    Fill(new Rect(box.xMax - 4.0f * unit, box.y + 1.4f * unit, 0.9f * unit, 2.5f * unit), new Color(0.95f, 0.34f, 0.28f));
                    Fill(new Rect(box.xMax - 4.8f * unit, box.y + 2.2f * unit, 2.5f * unit, 0.9f * unit), new Color(0.95f, 0.34f, 0.28f));
                }
                else if (coldCue)
                {
                    Fill(new Rect(box.xMax - 3.6f * unit, box.y + 1.6f * unit, 1.8f * unit, 1.8f * unit), new Color(0.62f, 0.86f, 1f, 0.85f));
                }
            }
        }

        void DrawNightJournal(GameState state)
        {
            JournalEntry entry = state.Journal[state.Journal.Count - 1];
            float alpha = ModalAlpha("journal_" + entry.Day);
            bool hasExp = !string.IsNullOrEmpty(state.LastExpeditionReport);
            bool large = _textSize == TextSizeMode.Large;
            float bodyH = large ? 174f : 154f;
            float expH = hasExp ? (large ? 92f : 78f) : 0f;
            float w = Mathf.Min(_vw - 80f, 700f);
            float h = Mathf.Min(_vh - 48f, 206f + bodyH + expH);
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;

            DrawModalBackdrop(0.28f);
            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.35f + 0.65f * alpha);

            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Color accent = SpeakerAccent(entry.Author);
            Fill(new Rect(x + 2, y + 2, w - 4, 4), accent);

            DrawPortrait(new Rect(x + 28, y + 24, 52, 52), entry.Author);

            int prevSize = GUI.skin.label.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.fontSize = Fs(13);
            DrawTinted(new Rect(x + 94, y + 26, w - 124, 20), entry.Author.ToUpperInvariant() + "'S JOURNAL  •  ACT " + entry.Act, accent);

            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = Fs(21);
            DrawTinted(new Rect(x + 94, y + 48, w - 124, 30), entry.Title, new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = prevStyle;

            Fill(new Rect(x + 28, y + 88, w - 56, 1), new Color(1f, 1f, 1f, 0.12f));

            GUI.skin.label.fontSize = Fs(17);
            DrawTinted(new Rect(x + 32, y + 100, w - 64, bodyH), entry.Body, new Color(0.92f, 0.93f, 0.95f));

            float curY = y + 102f + bodyH;
            if (hasExp)
            {
                Fill(new Rect(x + 28, curY, w - 56, expH - 8f), new Color(0.08f, 0.12f, 0.17f, 0.95f));
                Fill(new Rect(x + 28, curY, 3f, expH - 8f), new Color(0.45f, 0.72f, 0.88f));
                GUI.skin.label.fontSize = Fs(11);
                GUI.skin.label.fontStyle = FontStyle.Bold;
                string hdr = string.IsNullOrEmpty(state.LastExpeditionSiteName)
                    ? "EXPEDITION REPORT"
                    : "EXPEDITION — " + state.LastExpeditionSiteName.ToUpperInvariant();
                DrawTinted(new Rect(x + 40, curY + 5f, w - 80, 18f), hdr, new Color(0.58f, 0.82f, 0.95f));
                GUI.skin.label.fontStyle = prevStyle;
                GUI.skin.label.fontSize = Fs(13);
                DrawTinted(new Rect(x + 40, curY + 23f, w - 80, expH - 34f), state.LastExpeditionReport, new Color(0.84f, 0.89f, 0.94f));
                curY += expH;
            }

            Fill(new Rect(x + 28, curY, w - 56, 1), new Color(1f, 1f, 1f, 0.10f));
            GUI.skin.label.fontSize = Fs(13);
            string summary = "Morning " + state.Day + "   •   Food " + state.Food + "   Wood " + state.Wood + "   Warmth " + state.Warmth + "   Bond " + state.FamilyBond;
            DrawTinted(new Rect(x + 32, curY + 8f, w - 64, 24f), summary, new Color(0.70f, 0.77f, 0.85f));
            GUI.skin.label.fontSize = prevSize;

            EnsureSelectedStyle();
            if (GUI.Button(new Rect(x + (w - 220f) * 0.5f, y + h - 56f, 220f, 42f), "Next morning", _selectedJob))
            {
                _sim.DismissJournal();
                SaveNow();
            }
            GUI.color = prevColor;
        }

        void DrawChapterCard(GameState state)
        {
            ChapterDef ch = StoryCatalog.ChapterForAct(state.PendingChapter);
            float alpha = ModalAlpha("chapter_" + ch.Act);
            float w = Mathf.Min(_vw - 80f, 680f);
            float h = 360f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;

            DrawModalBackdrop();
            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.30f + 0.70f * alpha);

            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Fill(new Rect(x + 2, y + 2, w - 4, 4), new Color(0.95f, 0.72f, 0.32f));

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            string roman = ch.Act == 1 ? "ACT I"
                : (ch.Act == 2 ? "ACT II"
                : (ch.Act == 3 ? "ACT III"
                : (ch.Act == 4 ? "SEASON II"
                : (ch.Act == 5 ? "SEASON III" : "CHAPTER " + ch.Act))));
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 13;
            DrawTinted(new Rect(x + 32, y + 26, w - 64, 22), roman + "   •   " + ch.Subtitle.ToUpperInvariant(), new Color(0.95f, 0.72f, 0.32f));

            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 27;
            DrawTinted(new Rect(x + 32, y + 52, w - 64, 38), ch.Title, new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = prevStyle;

            Fill(new Rect(x + w * 0.28f, y + 98, w * 0.44f, 2), new Color(0.95f, 0.72f, 0.32f, 0.75f));

            GUI.skin.label.alignment = TextAnchor.UpperLeft;
            GUI.skin.label.fontSize = 17;
            DrawTinted(new Rect(x + 48, y + 118, w - 96, 150), ch.Body, new Color(0.90f, 0.92f, 0.95f));

            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;

            EnsureSelectedStyle();
            if (GUI.Button(new Rect(x + (w - 240f) * 0.5f, y + h - 66, 240f, 44f), "Begin " + ch.Title.Split(':')[0], _selectedJob))
            {
                _sim.DismissChapter();
                SaveNow();
            }
            GUI.color = prevColor;
        }

        bool _pendingUnlockCue;

        void DrawFarewell(GameState state)
        {
            FarewellScene scene = _sim.CurrentFarewell();
            if (scene == null)
            {
                return;
            }
            string key = "farewell_" + state.Day;
            foreach (int id in scene.DeadIds) key += "_" + id;
            if (_lastModalKey != key && _audio != null)
            {
                _audio.PlayLossTone();
            }
            float alpha = ModalAlpha(key);
            float w = Mathf.Min(_vw - 80f, 720f);
            float h = Mathf.Min(_vh - 40f, 372f);
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;

            DrawModalBackdrop(0.46f);
            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.35f + 0.65f * alpha);

            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Color accent = new Color(0.62f, 0.68f, 0.78f);
            Fill(new Rect(x + 2, y + 2, w - 4, 4), accent);
            DrawPortrait(new Rect(x + 28, y + 24, 52, 52), scene.Speaker);

            int prevSize = GUI.skin.label.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.fontSize = Fs(13);
            DrawTinted(new Rect(x + 94, y + 26, w - 124, 20), scene.Speaker.ToUpperInvariant() + "   •   MORNING OF DAY " + state.Day, accent);
            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = Fs(22);
            DrawTinted(new Rect(x + 94, y + 48, w - 124, 30), scene.Title, new Color(0.93f, 0.94f, 0.96f));
            GUI.skin.label.fontStyle = prevStyle;

            Fill(new Rect(x + 28, y + 88, w - 56, 1), new Color(1f, 1f, 1f, 0.12f));
            GUI.skin.label.fontSize = Fs(16);
            DrawTinted(new Rect(x + 32, y + 100, w - 64, h - 176f), scene.Body, new Color(0.88f, 0.90f, 0.93f));
            GUI.skin.label.fontSize = prevSize;

            EnsureSelectedStyle();
            if (GUI.Button(new Rect(x + (w - 220f) * 0.5f, y + h - 58f, 220f, 42f), "Go back inside", _selectedJob))
            {
                _sim.DismissFarewell();
                SaveNow();
            }
            GUI.color = prevColor;
        }

        void DrawStoryScene(GameState state)
        {
            StoryBeatDef beat = StoryCatalog.FindBeat(state.PendingStoryId);
            if (beat == null)
            {
                return;
            }
            IReadOnlyList<StoryOptionDef> options = _sim.AvailableStoryOptions();
            float alpha = ModalAlpha("story_" + beat.Id + "_" + state.Day);
            float optRowH = _showChoiceEffects ? 72f : 52f;
            float w = Mathf.Min(_vw - 80f, 760f);
            float h = 248f + options.Count * optRowH;
            if (h > _vh - 36f) h = _vh - 36f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;

            Color previousDim = GUI.color;
            bool smokyBackdrop = SeasonCalendar.IsWildfireSmokeDay(state);
            GUI.color = smokyBackdrop ? new Color(0.28f, 0.16f, 0.06f, 0.56f) : new Color(0f, 0f, 0f, 0.52f);
            GUI.DrawTexture(new Rect(0, 0, _vw, _vh), _pixel);
            if (smokyBackdrop)
            {
                float tSmoke = Time.realtimeSinceStartup;
                for (int i = 0; i < 36; i++)
                {
                    float ax = ((i * 73f + tSmoke * 38f) % _vw + _vw) % _vw;
                    float ay = ((i * 41f + tSmoke * (18f + (i % 4) * 6f)) % _vh + _vh) % _vh;
                    GUI.color = (i % 7 == 0) ? new Color(0.98f, 0.58f, 0.22f, 0.48f) : new Color(0.88f, 0.78f, 0.66f, 0.36f);
                    GUI.DrawTexture(new Rect(ax, ay, 3f, 3f), _pixel);
                }
            }
            GUI.color = new Color(1f, 1f, 1f, 0.40f + 0.60f * alpha);

            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Color accent = SpeakerAccent(beat.ResolveSpeaker(state));
            Fill(new Rect(x + 2, y + 2, w - 4, 4), accent);

            DrawPortrait(new Rect(x + 28, y + 22, 54, 54), beat.ResolveSpeaker(state));

            int prevSize = GUI.skin.label.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.fontSize = 13;
            string eyebrow = (string.IsNullOrEmpty(beat.ResolveSpeaker(state)) ? "CAMP" : beat.ResolveSpeaker(state).ToUpperInvariant()) + "   •   ACT " + beat.Act + " · DAY " + state.Day;
            DrawTinted(new Rect(x + 96, y + 24, w - 250, 20), eyebrow, accent);

            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 22;
            DrawTinted(new Rect(x + 96, y + 46, w - 250, 30), beat.Title, new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = prevStyle;

            // Quiet "Show effects" toggle so choices feel narrative by default
            GUI.skin.toggle.fontSize = 13;
            _showChoiceEffects = GUI.Toggle(new Rect(x + w - 144, y + 26, 122, 24), _showChoiceEffects, " Show effects");

            Fill(new Rect(x + 28, y + 88, w - 56, 1), new Color(1f, 1f, 1f, 0.12f));

            GUI.skin.label.fontSize = Fs(16);
            DrawTinted(new Rect(x + 32, y + 98, w - 64, 134), beat.ResolveDisplayBody(state), new Color(0.92f, 0.93f, 0.95f));
            GUI.skin.label.fontSize = prevSize;

            float optStart = y + 236f;
            for (int i = 0; i < options.Count; i++)
            {
                StoryOptionDef opt = options[i];
                float by = optStart + i * optRowH;
                Rect btnRect = new Rect(x + 32, by, w - 64, 40f);
                Fill(new Rect(btnRect.x - 4, btnRect.y + 4, 3, btnRect.height - 8), accent);
                if (GUI.Button(btnRect, opt.Label))
                {
                    _sim.ChooseStory(opt.Id);
                    AfterResolveForPlaytest();
                }
                if (_showChoiceEffects)
                {
                    GUI.skin.label.fontSize = 13;
                    DrawTinted(new Rect(x + 40, by + 42, w - 80, 26), opt.Hint, new Color(0.70f, 0.76f, 0.84f));
                    GUI.skin.label.fontSize = prevSize;
                }
                else if (btnRect.Contains(Event.current.mousePosition))
                {
                    _jobTooltip = opt.Hint;
                }
            }
            GUI.color = previousDim;
        }

        void DrawEvent(GameState state)
        {
            RandomEventNarrative nar = StoryCatalog.DescribeRandomEvent(state, state.PendingEvent);
            IReadOnlyList<EventChoice> choices = _sim.AvailableChoices();
            float alpha = ModalAlpha("event_" + state.PendingEvent + "_" + state.Day);
            float optRowH = _showChoiceEffects ? 74f : 52f;
            float w = Mathf.Min(_vw - 80f, 740f);
            float h = 236f + choices.Count * optRowH;
            if (h > _vh - 36f) h = _vh - 36f;
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;

            Color previousDim = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.48f);
            GUI.DrawTexture(new Rect(0, 0, _vw, _vh), _pixel);
            GUI.color = new Color(1f, 1f, 1f, 0.40f + 0.60f * alpha);

            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Color accent = SpeakerAccent(nar.Speaker);
            Fill(new Rect(x + 2, y + 2, w - 4, 4), accent);

            DrawPortrait(new Rect(x + 28, y + 22, 54, 54), nar.Speaker);

            int prevSize = GUI.skin.label.fontSize;
            FontStyle prevStyle = GUI.skin.label.fontStyle;

            GUI.skin.label.fontSize = 13;
            DrawTinted(new Rect(x + 96, y + 24, w - 250, 20), nar.Speaker.ToUpperInvariant() + "   •   DAY " + state.Day, accent);

            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 22;
            DrawTinted(new Rect(x + 96, y + 46, w - 250, 30), nar.Title, new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = prevStyle;

            GUI.skin.toggle.fontSize = 13;
            _showChoiceEffects = GUI.Toggle(new Rect(x + w - 144, y + 26, 122, 24), _showChoiceEffects, " Show effects");

            Fill(new Rect(x + 28, y + 88, w - 56, 1), new Color(1f, 1f, 1f, 0.12f));

            GUI.skin.label.fontSize = Fs(16);
            DrawTinted(new Rect(x + 32, y + 98, w - 64, 122), nar.Body, new Color(0.92f, 0.93f, 0.95f));
            GUI.skin.label.fontSize = prevSize;

            float optStart = y + 224f;
            for (int i = 0; i < choices.Count; i++)
            {
                EventChoice choice = choices[i];
                float by = optStart + i * optRowH;
                Rect btnRect = new Rect(x + 32, by, w - 64, 40f);
                Fill(new Rect(btnRect.x - 4, btnRect.y + 4, 3, btnRect.height - 8), accent);
                if (GUI.Button(btnRect, ChoiceLabel(choice)))
                {
                    _sim.ChooseEvent(choice);
                    AfterResolveForPlaytest();
                }
                string hint = ChoiceHint(state, choice);
                if (_showChoiceEffects)
                {
                    GUI.skin.label.fontSize = 13;
                    DrawTinted(new Rect(x + 40, by + 42, w - 80, 28), hint, new Color(0.70f, 0.76f, 0.84f));
                    GUI.skin.label.fontSize = prevSize;
                }
                else if (btnRect.Contains(Event.current.mousePosition))
                {
                    _jobTooltip = hint;
                }
            }
            GUI.color = previousDim;
        }

        Color EndingAccent(EndingId eid)
        {
            switch (eid)
            {
                case EndingId.TheOpenDoor: return new Color(0.96f, 0.74f, 0.30f);
                case EndingId.HomeTogether: return new Color(0.50f, 0.82f, 0.54f);
                case EndingId.HardBargain: return new Color(0.72f, 0.78f, 0.88f);
                case EndingId.EmptyChair: return new Color(0.58f, 0.68f, 0.84f);
                default: return new Color(0.86f, 0.42f, 0.36f);
            }
        }

        void DrawOutcome(GameState state)
        {
            EndingId eid = state.Ending != EndingId.None ? state.Ending : StoryCatalog.EvaluateEnding(state);
            EndingDef ending = StoryCatalog.FindEnding(eid);
            List<string> arcs = StoryCatalog.CharacterArcEpilogues(state);
            List<string> choices = StoryCatalog.ChoicesThatMattered(state);
            string epKey = "ending_" + eid + "_" + state.Day + "_" + state.Phase;
            if (_epilogueScrollKey != epKey)
            {
                _epilogueScrollKey = epKey;
                _epilogueScroll = Vector2.zero;
            }
            float alpha = ModalAlpha("ending_" + eid);
            Color accent = EndingAccent(eid);

            float w = Mathf.Min(_vw - 60f, 780f);
            float h = Mathf.Min(_vh - 32f, 640f);
            float x = (_vw - w) * 0.5f;
            float y = (_vh - h) * 0.5f;

            DrawModalBackdrop();
            Color prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.30f + 0.70f * alpha);

            DrawOpaquePanel(new Rect(x, y, w, h), "");
            Fill(new Rect(x + 2, y + 2, w - 4, 4), accent);

            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            FontStyle prevStyle = GUI.skin.label.fontStyle;
            bool prevWrap = GUI.skin.label.wordWrap;
            GUI.skin.label.wordWrap = true;

            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 13;
            bool fullYearWin = state.Phase == DayPhase.Won && state.Day >= SeasonCalendar.AutumnEndDay;
            SpringEpilogueInfo springEp = fullYearWin
                ? AutumnStoryCatalog.BuildCampaignEpilogue(state)
                : (state.ReachedSpringDemoEnd ? SpringStoryCatalog.BuildDemoEpilogue(state) : null);
            string epEyebrow = (fullYearWin
                ? "EPILOGUE  •  A FULL YEAR ON IRONWOOD PASS"
                : (springEp != null
                    ? "EPILOGUE  •  END OF EARLY-SPRING DEMO"
                    : (state.Phase == DayPhase.Won
                        ? "EPILOGUE  •  IRONWOOD PASS"
                        : (state.Day > Rules.WinterDays ? "EPILOGUE  •  LOST TO THE PASS" : "EPILOGUE  •  WINTER'S END")))) + (_lastRunNewEnding ? "  •  NEW ENDING UNLOCKED" : "");
            DrawTinted(new Rect(x + 32, y + 20, w - 64, 20), epEyebrow, accent);

            GUI.skin.label.fontStyle = FontStyle.Bold;
            GUI.skin.label.fontSize = 28;
            DrawTinted(new Rect(x + 32, y + 42, w - 64, 38), springEp != null ? springEp.Title : ending.Title, new Color(0.97f, 0.95f, 0.90f));
            GUI.skin.label.fontStyle = prevStyle;

            GUI.skin.label.fontSize = 15;
            DrawTinted(new Rect(x + 32, y + 82, w - 64, 24), springEp != null ? (springEp.Subtitle + "  •  " + springEp.WinterMilestone) : StoryCatalog.DescribeEndingSubtitle(state, eid), accent);

            Fill(new Rect(x + w * 0.25f, y + 112, w * 0.50f, 1), new Color(1f, 1f, 1f, 0.16f));

            // Scrollable epilogue body: all paragraphs (including seasonal expedition recaps), character arcs, and key choices.
            GUI.skin.label.alignment = TextAnchor.UpperLeft;
            float scrollTop = y + 120f;
            float scrollBottom = y + h - 104f;
            float viewH = Mathf.Max(140f, scrollBottom - scrollTop);
            float viewX = x + 36f;
            float viewW = w - 72f;
            float contentW = viewW - 22f;

            string fullEpBody = springEp != null
                ? CampUiLayout.JoinEpilogueParagraphs(springEp.Paragraphs)
                : StoryCatalog.DescribeEndingEpilogue(state, eid);

            GUI.skin.label.fontSize = Fs(14);
            float bodyH = Mathf.Max(48f, GUI.skin.label.CalcHeight(new GUIContent(fullEpBody), contentW) + 6f);

            float[] arcHeights = new float[arcs.Count];
            float arcsSectionH = 0f;
            if (arcs.Count > 0)
            {
                arcsSectionH += 36f;
                for (int i = 0; i < arcs.Count; i++)
                {
                    arcHeights[i] = Mathf.Max(26f, GUI.skin.label.CalcHeight(new GUIContent(arcs[i]), contentW - 6f) + 6f);
                    arcsSectionH += arcHeights[i] + 4f;
                }
                arcsSectionH += 6f;
            }

            GUI.skin.label.fontSize = Fs(13);
            float[] choiceHeights = new float[choices.Count];
            float choicesSectionH = 0f;
            if (choices.Count > 0)
            {
                choicesSectionH += 34f;
                for (int i = 0; i < choices.Count; i++)
                {
                    choiceHeights[i] = Mathf.Max(22f, GUI.skin.label.CalcHeight(new GUIContent("•  " + choices[i]), contentW - 10f) + 4f);
                    choicesSectionH += choiceHeights[i] + 2f;
                }
                choicesSectionH += 8f;
            }

            float totalContentH = bodyH + 12f + arcsSectionH + choicesSectionH + 8f;
            bool needsScroll = totalContentH > viewH + 1f;
            float drawW = needsScroll ? contentW : viewW;

            _epilogueScroll = GUI.BeginScrollView(
                new Rect(viewX, scrollTop, viewW, viewH),
                _epilogueScroll,
                new Rect(0f, 0f, drawW, Mathf.Max(viewH, totalContentH))
            );

            float cy = 0f;
            GUI.skin.label.fontSize = Fs(14);
            DrawTinted(new Rect(0f, cy, drawW, bodyH), fullEpBody, new Color(0.92f, 0.93f, 0.95f));
            cy += bodyH + 12f;

            if (arcs.Count > 0)
            {
                Fill(new Rect(0f, cy, drawW, 1f), new Color(1f, 1f, 1f, 0.12f));
                cy += 8f;
                GUI.skin.label.fontSize = 12;
                DrawTinted(new Rect(0f, cy, drawW, 18f), "THE MERCERS AFTERWARD", accent);
                cy += 22f;
                GUI.skin.label.fontSize = Fs(14);
                for (int i = 0; i < arcs.Count; i++)
                {
                    DrawTinted(new Rect(4f, cy, drawW - 6f, arcHeights[i]), arcs[i], new Color(0.89f, 0.91f, 0.94f));
                    cy += arcHeights[i] + 4f;
                }
                cy += 6f;
            }

            if (choices.Count > 0)
            {
                Fill(new Rect(0f, cy, drawW, 1f), new Color(1f, 1f, 1f, 0.12f));
                cy += 8f;
                GUI.skin.label.fontSize = 12;
                DrawTinted(new Rect(0f, cy, drawW, 18f), "CHOICES THAT MATTERED", accent);
                cy += 22f;
                GUI.skin.label.fontSize = Fs(13);
                for (int i = 0; i < choices.Count; i++)
                {
                    DrawTinted(new Rect(6f, cy, drawW - 10f, choiceHeights[i]), "•  " + choices[i], new Color(0.82f, 0.86f, 0.90f));
                    cy += choiceHeights[i] + 2f;
                }
            }

            GUI.EndScrollView();

            if (needsScroll && _epilogueScroll.y < totalContentH - viewH - 6f)
            {
                GUI.skin.label.alignment = TextAnchor.MiddleRight;
                GUI.skin.label.fontSize = 12;
                DrawTinted(new Rect(viewX, scrollBottom + 2f, viewW, 16f), "Scroll for more ↓", new Color(0.65f, 0.72f, 0.80f));
                GUI.skin.label.alignment = TextAnchor.UpperLeft;
            }

            GUI.skin.label.fontSize = 13;
            string stats = SeasonCalendar.ShortDayLabel(state.Day) + " (Day " + state.Day + ")" +
                           "   •   Alive: " + state.LivingCount() + "/" + state.Survivors.Count +
                           "   •   Bond: " + state.FamilyBond +
                           "   •   Food " + state.Food + "  Wood " + state.Wood + "  Warmth " + state.Warmth;
            DrawTinted(new Rect(x + 40, y + h - 94, w - 80, 24), stats, new Color(0.70f, 0.77f, 0.85f));
            GUI.skin.label.wordWrap = prevWrap;
            GUI.skin.label.fontSize = prevSize;
            GUI.skin.label.alignment = prevAlign;

            EnsureSelectedStyle();
            if (state.Phase == DayPhase.Lost && _sim != null && _sim.CanReloadDayStart())
            {
                if (GUI.Button(new Rect(x + w * 0.5f - 220f, y + h - 64, 210f, 44f), "Reload Day " + state.Day, _selectedJob))
                {
                    PlayClick();
                    if (_sim.ReloadDayStart())
                    {
                        _status = "Reloaded start of Day " + _sim.State.Day + ".";
                        SaveNow();
                    }
                }
            }
            else if (GUI.Button(new Rect(x + w * 0.5f - 210f, y + h - 64, 200f, 44f), "Play again", _selectedJob))
            {
                StartNewRun();
            }
            if (GUI.Button(new Rect(x + w * 0.5f + 16f, y + h - 62, 190f, 40f), "Menu"))
            {
                ReturnToMenu();
            }
            GUI.color = prevColor;
        }

        internal void StartNewRun()
        {
            StartNewRun(null, true);
        }

        internal void StartNewRun(int? seed, bool showColdOpen = false)
        {
            if (_telemetry.RunInProgress)
            {
                _telemetry.QuitRun();
            }
            int runSeed = seed.HasValue ? seed.Value : Environment.TickCount;
            _sim = GameSim.NewRun(runSeed, _profile.RunCount + 1, _selectedDifficulty);
            _telemetry.StartRun(_sim.State.Day);
            _profile.RunCount = _telemetry.RunCount;
            _coldOpenIndex = 0;
            _confirmRestart = false;
            _lastRunNewEnding = false;
            _screen = showColdOpen ? ScreenId.ColdOpen : ScreenId.Play;
            _status = "";
            SaveNow();
            PersistProfile();
        }

        internal void ContinueRun()
        {
            try
            {
                string json = File.ReadAllText(_savePath);
                _sim = GameSim.Load(json);
                if (_sim.State.Phase == DayPhase.Planning || _sim.State.Phase == DayPhase.AwaitingEvent)
                {
                    _telemetry.ResumeRun(_sim.State.Day);
                }
                _screen = ScreenId.Play;
                _status = "";
                PersistProfile();
            }
            catch (Exception ex)
            {
                _status = "Could not load the save.";
                Debug.LogWarning(ex.Message);
            }
        }

        internal void SafeEndDay()
        {
            try
            {
                int day = _sim.State.Day;
                _sim.EndDay();
                _status = "";
                if (_sim.State.DayResolved || _sim.State.Phase != DayPhase.Planning)
                {
                    _telemetry.CompleteDay(day);
                }
                AfterResolveForPlaytest();
            }
            catch (Exception ex)
            {
                _status = ex.Message;
            }
        }

        internal void AfterResolveForPlaytest()
        {
            _telemetry.NoteDay(_sim.State.Day);
            if (_sim.State.Phase == DayPhase.Won)
            {
                _telemetry.WinRun(_sim.State.Day);
                RecordEnding(_sim.State);
                ClearSave();
            }
            else if (_sim.State.Phase == DayPhase.Lost)
            {
                _telemetry.LoseRun(_sim.State.Day);
                RecordEnding(_sim.State);
                ClearSave();
            }
            else
            {
                SaveNow();
            }
            PersistProfile();
        }

        internal void ReturnToMenu()
        {
            if (_sim != null && (_sim.State.Phase == DayPhase.Planning || _sim.State.Phase == DayPhase.AwaitingEvent))
            {
                SaveNow();
                _telemetry.QuitRun();
            }
            _screen = ScreenId.Menu;
        }

        internal void SaveNow()
        {
            if (_sim == null)
            {
                return;
            }
            if (_sim.State.Phase == DayPhase.Won || _sim.State.Phase == DayPhase.Lost)
            {
                return;
            }
            File.WriteAllText(_savePath, _sim.Save());
            _profile.HasSave = true;
        }

        internal void ClearSave()
        {
            if (File.Exists(_savePath))
            {
                File.Delete(_savePath);
            }
            _profile.HasSave = false;
        }

        void RecordEnding(GameState state)
        {
            if (state == null || _endings == null) return;
            EndingId eid = state.Ending != EndingId.None ? state.Ending : StoryCatalog.EvaluateEnding(state);
            _lastRunNewEnding = _endings.Record(eid);
            if (_lastRunNewEnding) _pendingUnlockCue = true;
            _endings.Save(_endingsPath);
        }

        void PersistProfile()
        {
            _profile.TrackingEnabled = _telemetry.Enabled;
            _profile.RunCount = _telemetry.RunCount;
            _profile.HasSave = File.Exists(_savePath);
            _profile.Save(_profilePath);
        }

        void BuildTiles()
        {
            _tiles["snow"] = PaintTile("snow", 1);
            _tiles["wood"] = PaintTile("wood", 2);
            _tiles["food"] = PaintTile("food", 3);
            _tiles["camp"] = PaintTile("camp", 4);
            _tiles["fire"] = PaintTile("fire", 5);
            _tiles["ridge"] = PaintTile("ridge", 6);
            _tiles["path"] = PaintTile("path", 7);
            _tiles["gate"] = PaintTile("gate", 8);
        }

        Texture2D PaintTile(string kind, int salt)
        {
            const int n = 50;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    tex.SetPixel(x, y, BasePixel(kind, x, y, salt));
                }
            }
            if (kind == "wood")
            {
                DrawPine(tex, 12, 8);
                DrawPine(tex, 32, 14);
                DrawPine(tex, 22, 28);
            }
            else if (kind == "food")
            {
                DrawBush(tex, 10, 12);
                DrawBush(tex, 30, 22);
                DrawBush(tex, 16, 32);
            }
            else if (kind == "ridge")
            {
                DrawRock(tex, 8, 10, 16, 12);
                DrawRock(tex, 26, 22, 18, 14);
                DrawRock(tex, 14, 30, 12, 10);
            }
            else if (kind == "fire")
            {
                DrawFire(tex);
            }
            else if (kind == "camp")
            {
                FillRect(tex, 6, 34, 16, 4, new Color(0.32f, 0.24f, 0.18f));
                FillRect(tex, 28, 8, 14, 3, new Color(0.34f, 0.26f, 0.18f));
            }
            else if (kind == "gate")
            {
                FillRect(tex, 8, 6, 5, 36, new Color(0.22f, 0.16f, 0.12f));
                FillRect(tex, 36, 6, 5, 36, new Color(0.22f, 0.16f, 0.12f));
                FillRect(tex, 8, 28, 33, 4, new Color(0.28f, 0.20f, 0.14f));
            }
            tex.Apply();
            return tex;
        }

        static Color BasePixel(string kind, int x, int y, int salt)
        {
            int h = (x * 17 + y * 31 + salt * 13) & 7;
            if (kind == "wood") return h == 0 ? new Color(0.18f, 0.32f, 0.24f) : new Color(0.22f, 0.38f, 0.28f);
            if (kind == "food") return h == 0 ? new Color(0.62f, 0.68f, 0.52f) : new Color(0.55f, 0.62f, 0.46f);
            if (kind == "camp") return h == 0 ? new Color(0.50f, 0.40f, 0.30f) : new Color(0.45f, 0.36f, 0.27f);
            if (kind == "fire") return new Color(0.36f, 0.28f, 0.22f);
            if (kind == "ridge") return h < 2 ? new Color(0.72f, 0.78f, 0.86f) : new Color(0.46f, 0.52f, 0.62f);
            if (kind == "path") return h == 0 ? new Color(0.70f, 0.73f, 0.76f) : new Color(0.62f, 0.66f, 0.70f);
            if (kind == "gate") return new Color(0.40f, 0.34f, 0.28f);
            // snow, with a few drift flecks
            if (h == 0) return new Color(0.88f, 0.92f, 0.96f);
            if (h == 1 && ((x + y) % 5 == 0)) return new Color(0.70f, 0.78f, 0.86f);
            return new Color(0.78f, 0.84f, 0.90f);
        }

        static void DrawPine(Texture2D tex, int x, int y)
        {
            Color dark = new Color(0.10f, 0.28f, 0.16f);
            Color mid = new Color(0.16f, 0.42f, 0.22f);
            Color trunk = new Color(0.32f, 0.20f, 0.12f);
            FillRect(tex, x + 4, y, 3, 4, trunk);
            for (int row = 0; row < 4; row++)
            {
                int width = 3 + row * 2;
                FillRect(tex, x + 5 - width / 2, y + 3 + row * 3, width, 3, row % 2 == 0 ? mid : dark);
            }
            FillRect(tex, x + 4, y + 14, 3, 2, new Color(0.86f, 0.90f, 0.94f));
        }

        static void DrawBush(Texture2D tex, int x, int y)
        {
            FillRect(tex, x, y + 2, 10, 6, new Color(0.28f, 0.42f, 0.22f));
            FillRect(tex, x + 2, y + 6, 6, 4, new Color(0.34f, 0.50f, 0.26f));
            tex.SetPixel(x + 3, y + 4, new Color(0.72f, 0.22f, 0.18f));
            tex.SetPixel(x + 6, y + 5, new Color(0.78f, 0.28f, 0.16f));
            tex.SetPixel(x + 5, y + 3, new Color(0.55f, 0.18f, 0.28f));
        }

        static void DrawRock(Texture2D tex, int x, int y, int w, int h)
        {
            FillRect(tex, x, y, w, h, new Color(0.34f, 0.38f, 0.46f));
            FillRect(tex, x + 1, y + h - 3, w - 2, 3, new Color(0.86f, 0.90f, 0.95f));
            FillRect(tex, x + 2, y + 2, 3, 2, new Color(0.55f, 0.60f, 0.68f));
        }

        static void DrawFire(Texture2D tex)
        {
            // Glow
            for (int y = 8; y < 42; y++)
            {
                for (int x = 8; x < 42; x++)
                {
                    int dx = x - 25;
                    int dy = y - 24;
                    int d = dx * dx + dy * dy;
                    if (d < 220)
                    {
                        Color glow = d < 90 ? new Color(0.95f, 0.62f, 0.22f) : new Color(0.72f, 0.42f, 0.18f);
                        tex.SetPixel(x, y, glow);
                    }
                }
            }
            FillRect(tex, 14, 12, 22, 4, new Color(0.32f, 0.18f, 0.10f));
            FillRect(tex, 16, 16, 18, 3, new Color(0.42f, 0.24f, 0.12f));
            FillRect(tex, 22, 18, 6, 14, new Color(0.95f, 0.45f, 0.12f));
            FillRect(tex, 23, 22, 4, 10, new Color(1f, 0.82f, 0.32f));
            FillRect(tex, 24, 26, 2, 5, new Color(1f, 0.95f, 0.70f));
        }

        static void FillRect(Texture2D tex, int x, int y, int w, int h, Color color)
        {
            for (int yy = y; yy < y + h; yy++)
            {
                for (int xx = x; xx < x + w; xx++)
                {
                    if (xx >= 0 && yy >= 0 && xx < tex.width && yy < tex.height)
                    {
                        tex.SetPixel(xx, yy, color);
                    }
                }
            }
        }

        Texture2D MakeColor(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return tex;
        }


        void DrawForecast(GameState state, float x, float y)
        {
            if (state.Phase != DayPhase.Planning)
            {
                return;
            }
            NightForecast f = _sim.ForecastTonight();
            if (f.StormToday)
            {
                DrawTinted(new Rect(x, y, 620, 26), "Tonight depends on the storm choice.", new Color(1f, 0.78f, 0.35f));
                return;
            }
            if (!f.Ready)
            {
                int left = f.UnassignedCount;
                string who = left == 1 ? "1 survivor still needs a job." : left + " survivors still need jobs.";
                DrawTinted(new Rect(x, y, 760, 26), "Tonight: " + who, new Color(0.82f, 0.86f, 0.90f));
                return;
            }

            DrawTinted(new Rect(x, y, 70, 26), "Tonight:", Color.white);
            x += 74;
            x = DrawForecastPart(x, y, "Food " + RangeText(f.FoodMin, f.FoodMax), f.HungryPossible || f.FoodMin == 0, f.HungryPossible);
            x = DrawForecastPart(x, y, "Wood " + RangeText(f.WoodMin, f.WoodMax), f.HearthShortPossible || f.WoodMin < Rules.NightWoodNeed, f.HearthShortPossible);
            x = DrawForecastPart(x, y, "Warmth " + RangeText(f.WarmthMin, f.WarmthMax), f.ColdPossible, f.FreezePossible);
            string note = "";
            if (f.HungryPossible)
            {
                note = "Some may go hungry.";
            }
            else if (f.HearthShortPossible)
            {
                note = "Hearth may run out of wood.";
            }
            else if (f.FreezePossible)
            {
                note = "Camp may freeze.";
            }
            else if (f.ColdPossible)
            {
                note = "Warmth may fall below " + Rules.ColdThreshold + ".";
            }
            else if (f.ScoutCount > 0)
            {
                note = ExpeditionCatalog.ForecastBrief(state);
            }
            if (note.Length > 0)
            {
                DrawTinted(new Rect(x + 8, y, 520, 26), note.Trim(), new Color(1f, 0.78f, 0.40f));
            }
        }

        float DrawForecastPart(float x, float y, string text, bool warn, bool danger)
        {
            Color color = danger ? new Color(1f, 0.42f, 0.36f) : warn ? new Color(1f, 0.78f, 0.32f) : new Color(0.72f, 0.90f, 0.72f);
            float w = text.Length * 9 + 18;
            DrawTinted(new Rect(x, y, w, 26), text, color);
            return x + w;
        }

        void DrawTinted(Rect rect, string text, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.Label(rect, text);
            GUI.color = previous;
        }

        static string RangeText(int min, int max)
        {
            return min == max ? min.ToString() : min + "-" + max;
        }

        void DrawSurvivorBadges(Survivor s, float x, float y, float w)
        {
            TextAnchor align = GUI.skin.label.alignment;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleRight;
            GUI.skin.label.fontSize = 14;
            if (!s.Alive)
            {
                DrawTinted(new Rect(x, y, w, 22f), "dead", new Color(0.55f, 0.56f, 0.60f));
            }
            else if (s.ForcedRestToday)
            {
                GUI.skin.label.fontSize = 13;
                DrawTinted(new Rect(x, y, w, 22f), "must rest", new Color(1f, 0.48f, 0.40f));
            }
            else if (s.Job == Job.Build)
            {
                DrawTinted(new Rect(x, y, w, 20f), "build " + s.Health, new Color(0.96f, 0.78f, 0.36f));
            }
            else if (s.Sick)
            {
                DrawTinted(new Rect(x, y, w, 20f), "sick " + s.Health, new Color(1f, 0.62f, 0.32f));
            }
            else if (s.IsInjured())
            {
                DrawTinted(new Rect(x, y, w, 20f), "hurt " + s.Health, new Color(0.98f, 0.42f, 0.38f));
            }
            else if (s.IsChild && s.ConsecutiveWorkDays >= 2)
            {
                DrawTinted(new Rect(x, y, w, 20f), "tired " + s.Health, new Color(0.98f, 0.76f, 0.34f));
            }
            else
            {
                Color hp = s.Health < 40 ? new Color(1f, 0.48f, 0.40f) : new Color(0.66f, 0.72f, 0.78f);
                DrawTinted(new Rect(x, y, w, 20f), s.Health + " hp", hp);
            }
            GUI.skin.label.alignment = align;
            GUI.skin.label.fontSize = size;
        }

        void DrawSurvivorNeeds(Survivor s, UiRect[] slots, Season season)
        {
            if (slots == null || slots.Length < 3) return;
            DrawNeedGauge(
                slots[0],
                "Hunger",
                s.Hunger,
                new Color(0.95f, 0.68f, 0.24f),
                "Hunger: " + s.Hunger + "/100\nRises on meager rations; high hunger drains health and morale.");
            string thermalLabel = season == Season.Summer ? "Heat" : "Cold";
            Color thermalColor = season == Season.Summer ? new Color(0.98f, 0.56f, 0.26f) : new Color(0.45f, 0.78f, 1f);
            string thermalTip = season == Season.Summer
                ? "Heat stress: " + s.Cold + "/100\nRises during summer heatwaves without well water or shade."
                : "Cold: " + s.Cold + "/100\nRises when camp warmth drops or in storms; insulated cabins and wool gear help.";
            DrawNeedGauge(slots[1], thermalLabel, s.Cold, thermalColor, thermalTip);
            DrawNeedGauge(
                slots[2],
                "Injury",
                s.Injury,
                new Color(0.95f, 0.36f, 0.36f),
                "Injury: " + s.Injury + "/100\nInjured survivors work at half output. Rest and Clara's nursing speed recovery.");
        }

        void DrawNeedGauge(UiRect slot, string label, int val, Color fillColor, string tip)
        {
            int prevSize = GUI.skin.label.fontSize;
            TextAnchor prevAlign = GUI.skin.label.alignment;
            Color prevColor = GUI.color;

            bool large = _textSize == TextSizeMode.Large;
            int fontSize = Fs(11);
            float labelW = large ? 52f : 44f;
            float valW = large ? 26f : 22f;
            float barX = slot.X + labelW + 2f;
            float barW = Mathf.Max(26f, slot.W - labelW - valW - 4f);
            float barH = 8f;
            float barY = slot.Y + (slot.H - barH) * 0.5f;

            bool high = val >= 60;
            bool warn = val >= 30;
            Color labelCol = high
                ? Color.Lerp(fillColor, Color.white, 0.25f)
                : (warn ? Color.Lerp(fillColor, new Color(0.86f, 0.89f, 0.94f), 0.35f) : new Color(0.68f, 0.74f, 0.82f));

            GUI.skin.label.fontSize = fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleLeft;
            GUI.color = labelCol;
            GUI.Label(new Rect(slot.X, slot.Y - 1f, labelW, slot.H + 2f), label);

            // Bordered high-contrast gauge track
            Fill(new Rect(barX, barY, barW, barH), new Color(1f, 1f, 1f, high ? 0.32f : 0.18f));
            Fill(new Rect(barX + 1f, barY + 1f, barW - 2f, barH - 2f), new Color(0.06f, 0.08f, 0.12f, 0.95f));
            if (val > 0)
            {
                float frac = Mathf.Clamp01(val / 100f);
                float innerW = barW - 2f;
                float fw = Mathf.Max(2f, innerW * frac);
                Color barCol = high ? Color.Lerp(fillColor, Color.white, 0.12f) : fillColor;
                Fill(new Rect(barX + 1f, barY + 1f, fw, barH - 2f), barCol);
            }

            GUI.skin.label.alignment = TextAnchor.MiddleRight;
            GUI.color = high ? Color.Lerp(fillColor, Color.white, 0.3f) : (warn ? fillColor : new Color(0.60f, 0.66f, 0.74f));
            GUI.Label(new Rect(barX + barW + 2f, slot.Y, valW, slot.H), val.ToString());

            GUI.color = prevColor;
            GUI.skin.label.alignment = prevAlign;
            GUI.skin.label.fontSize = prevSize;

            // Hover tooltip across the entire gauge (gated so drawers/modals never leak)
            Vector2 gMouse = GuiMouse();
            if (GUI.enabled && !LogCovers(gMouse) && ToRect(slot).Contains(gMouse))
            {
                _jobTooltip = tip;
            }
        }

        void DrawBadge(Rect rect, string text, Color fill)
        {
            Color previous = GUI.color;
            GUI.color = fill;
            GUI.DrawTexture(rect, _pixel);
            GUI.color = Color.white;
            TextAnchor align = GUI.skin.label.alignment;
            int size = GUI.skin.label.fontSize;
            GUI.skin.label.alignment = TextAnchor.MiddleCenter;
            GUI.skin.label.fontSize = 12;
            GUI.Label(rect, text);
            GUI.skin.label.fontSize = size;
            GUI.skin.label.alignment = align;
            GUI.color = previous;
        }

        static string TraitHint(Trait trait)
        {
            switch (trait)
            {
                case Trait.Woodwise: return "+1 wood when gathering wood";
                case Trait.Forager: return "+1 food when gathering food";
                case Trait.Pathfinder: return "Scout finds supplies 55%, others 35%";
                case Trait.Hearthwise: return "+4 warmth tending fire, helps sick recover";
                case Trait.Child: return "Light yields, tires faster, cannot scout alone";
                case Trait.Newcomer: return "No job bonus";
                default: return "No job bonus";
            }
        }

        static string ChoiceHint(GameState state, EventChoice choice)
        {
            switch (choice)
            {
                case EventChoice.StormShelter:
                    return "Everyone rests and heals 12 HP. Uses 3 wood, or warmth -10 if short. Warmth -4.";
                case EventChoice.StormWorkThrough:
                    return "Outdoor yields halved. 35% chance each outdoor worker loses 15 HP. Warmth -10.";
                case EventChoice.StormScoutOnly:
                    return "Scouts work, others rest. Scout: 40% find 3 wood, 25% lose 12 HP. Warmth -10.";
                case EventChoice.SickBedRest:
                    return "They must rest tomorrow. A sick survivor who rests loses 2 HP at night instead of 6, and has a 50% chance to recover instead of 15%.";
                case EventChoice.SickKeepWorking:
                    return "40% chance another healthy survivor falls ill.";
                case EventChoice.SickExtraRations:
                    return "Spend " + Rules.ExtraRationCost + " food. The sick survivor recovers and gains 10 HP.";
                case EventChoice.StrangersShare:
                    return "Spend " + Rules.ShareFoodCost + " food. Warmth +6 now, and 2 wood arrives in the morning.";
                case EventChoice.StrangersTurnAway:
                    return state.ScoutedToday
                        ? "Warmth -4. Scouts watched the camp today, so nothing is stolen."
                        : "Warmth -4. 30% chance they steal up to 3 food overnight.";
                case EventChoice.StrangersTakeIn:
                    return "Needs " + Rules.TakeInFoodNeed + " food and fewer than " + Rules.MaxSurvivors + " people. They eat 1 food tonight and can work tomorrow.";
                default:
                    return "";
            }
        }

        static string TraitLabel(Trait trait)
        {
            switch (trait)
            {
                case Trait.Woodwise: return "woodwise";
                case Trait.Forager: return "forager";
                case Trait.Pathfinder: return "pathfinder";
                case Trait.Hearthwise: return "hearthwise";
                case Trait.Newcomer: return "newcomer";
                default: return "steady";
            }
        }

        static string EventTitle(EventKind kind)
        {
            if (kind == EventKind.Storm) return "Storm";
            if (kind == EventKind.Sickness) return "Sickness";
            if (kind == EventKind.Strangers) return "Strangers at the gate";
            return "Event";
        }

        static string EventBody(GameState state)
        {
            if (state.PendingEvent == EventKind.Storm)
            {
                if (state.Season == Season.Summer)
                    return "Dry heat and wildfire smoke settle over Ironwood Pass. Outdoor labor risks heat exhaustion.";
                if (state.Season == Season.Spring)
                    return "A cold spring squall sweeps the pass with driving rain and slick mud.";
                return "Snow and wind hit the camp. Outdoor work is dangerous.";
            }
            if (state.PendingEvent == EventKind.Sickness)
            {
                Survivor sick = state.Find(state.SickSurvivorId);
                string name = sick != null ? sick.Name : "Someone";
                return name + " is feverish. Decide how the camp responds.";
            }
            return "Two travelers ask for help. Food is already thin.";
        }

        static string ChoiceLabel(EventChoice choice)
        {
            switch (choice)
            {
                case EventChoice.StormShelter: return "Shelter everyone and burn extra wood";
                case EventChoice.StormWorkThrough: return "Work through the storm";
                case EventChoice.StormScoutOnly: return "Send a scout, shelter the rest";
                case EventChoice.SickBedRest: return "Put the sick to bed rest";
                case EventChoice.SickKeepWorking: return "Keep the sick working";
                case EventChoice.SickExtraRations: return "Spend 3 food on extra rations";
                case EventChoice.StrangersShare: return "Share 4 food";
                case EventChoice.StrangersTurnAway: return "Turn them away";
                case EventChoice.StrangersTakeIn: return "Take one traveler in";
                default: return choice.ToString();
            }
        }
    }
}
