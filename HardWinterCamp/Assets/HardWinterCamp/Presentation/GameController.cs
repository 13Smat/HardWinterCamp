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
            Play
        }

        GameSim _sim;
        Telemetry _telemetry;
        PlayerProfile _profile;
        ScreenId _screen = ScreenId.Menu;
        string _status = "";
        Vector2 _logScroll;
        int _logSeenCount = -1;
        string _logSeenLast;
        GameSim _logSeenSim;
        Texture2D _pixel;
        readonly Dictionary<string, Texture2D> _tiles = new Dictionary<string, Texture2D>();
        string _savePath;
        string _profilePath;
        string _telemetryPath;

        internal string DataRoot { get; private set; }
        internal bool StorageReady { get; private set; }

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
            _telemetryPath = Path.Combine(root, "hard-winter-camp-telemetry.jsonl");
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
            BuildTiles();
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
            if (_telemetry != null && _telemetry.SessionOpen)
            {
                PersistProfile();
                _telemetry.EndSession();
            }
        }

        void OnGUI()
        {
            GUI.skin.label.fontSize = 16;
            GUI.skin.button.fontSize = 15;
            GUI.skin.box.fontSize = 16;
            DrawBackdrop();
            if (_screen == ScreenId.Menu)
            {
                DrawMenu();
            }
            else
            {
                DrawPlay();
            }
        }

        internal string ScreenName
        {
            get { return _screen.ToString(); }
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
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pixel);
            GUI.color = Color.white;
        }

        void DrawMenu()
        {
            float w = 460f;
            float x = (Screen.width - w) * 0.5f;
            GUI.Box(new Rect(x, 80, w, 460), "Hard Winter Camp");
            GUI.Label(new Rect(x + 24, 130, w - 48, 70), "Keep a mountain camp alive for 20 winter days. Assign work, face storms, sickness, and strangers.");
            if (GUI.Button(new Rect(x + 40, 220, w - 80, 40), "New winter"))
            {
                StartNewRun();
            }
            GUI.enabled = File.Exists(_savePath);
            if (GUI.Button(new Rect(x + 40, 270, w - 80, 40), "Continue"))
            {
                ContinueRun();
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(x + 40, 320, w - 80, 40), "Restart and clear save"))
            {
                ClearSave();
                StartNewRun();
            }
            bool tracking = GUI.Toggle(new Rect(x + 40, 380, w - 80, 28), _profile.TrackingEnabled, " Share anonymous play data on this computer");
            if (tracking != _profile.TrackingEnabled)
            {
                _profile.TrackingEnabled = tracking;
                _telemetry.SetEnabled(tracking);
                PersistProfile();
            }
            GUI.Label(new Rect(x + 40, 416, w - 80, 50), "Tracking stays on this machine. Nothing is uploaded.");
            if (!string.IsNullOrEmpty(_status))
            {
                GUI.Label(new Rect(x + 40, 470, w - 80, 40), _status);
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
            GUI.Box(new Rect(16, 12, Screen.width - 32, 54), "");
            GUI.Label(new Rect(28, 24, Screen.width - 56, 30),
                "Day " + state.Day + " / 20    Food " + state.Food + "    Wood " + state.Wood +
                "    Warmth " + state.Warmth + "    People " + state.LivingCount() +
                (state.StormWarned ? "    Storm warning" : "") +
                (state.TodayStorm && !state.StormWarned ? "    Wind rising" : ""));

            bool modal = state.Phase == DayPhase.AwaitingEvent || state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost;
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !modal;
            DrawMap(state);
            DrawAssignments(state);
            DrawLog(state);

            if (state.Phase == DayPhase.Planning)
            {
                GUI.enabled = _sim.AllLivingAssigned();
                if (GUI.Button(new Rect(Screen.width - 220, Screen.height - 58, 190, 40), "End day"))
                {
                    SafeEndDay();
                }
                GUI.enabled = true;
            }

            if (GUI.Button(new Rect(20, Screen.height - 58, 140, 40), "Save"))
            {
                SaveNow();
                _status = "Saved.";
            }
            if (GUI.Button(new Rect(170, Screen.height - 58, 140, 40), "Menu"))
            {
                ReturnToMenu();
            }
            if (GUI.Button(new Rect(320, Screen.height - 58, 140, 40), "Restart"))
            {
                StartNewRun();
            }
            GUI.enabled = wasEnabled;

            if (!modal && !string.IsNullOrEmpty(_status))
            {
                GUI.Label(new Rect(476, Screen.height - 52, Screen.width - 476 - 230, 28), _status);
            }

            if (state.Phase == DayPhase.AwaitingEvent)
            {
                DrawEvent(state);
            }
            else if (state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost)
            {
                DrawOutcome(state);
            }
        }

        void DrawMap(GameState state)
        {
            float originX = 20;
            float originY = 80;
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

            DrawSurvivorMarkers(state, originX, originY);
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
                case "fire": return new Vector2(160, 150);
                default: return new Vector2(112, 196);
            }
        }

        void DrawAssignments(GameState state)
        {
            float x = 460;
            float y = 80;
            GUI.Box(new Rect(x, y, Screen.width - x - 20, 330), "Assignments");
            float row = y + 32;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                string label = s.Name + "  " + TraitLabel(s.Trait) + "  HP " + s.Health + (s.Sick ? "  sick" : "") + (s.Alive ? "" : "  dead");
                GUI.Label(new Rect(x + 12, row, 420, 22), label);
                if (s.Alive && state.Phase == DayPhase.Planning)
                {
                    DrawJobButton(s, Job.Wood, "Wood", x + 12, row + 22);
                    DrawJobButton(s, Job.Food, "Food", x + 92, row + 22);
                    DrawJobButton(s, Job.Heat, "Heat", x + 172, row + 22);
                    DrawJobButton(s, Job.Scout, "Scout", x + 252, row + 22);
                    DrawJobButton(s, Job.Rest, "Rest", x + 332, row + 22);
                }
                row += 48;
            }
        }

        void DrawJobButton(Survivor s, Job job, string label, float x, float y)
        {
            bool on = s.Job == job;
            GUI.color = on ? new Color(0.7f, 0.85f, 1f) : Color.white;
            GUI.enabled = !s.ForcedRestToday || job == Job.Rest;
            if (GUI.Button(new Rect(x, y, 74, 22), label))
            {
                _sim.Assign(s.Id, job);
                _status = "";
                SaveNow();
            }
            GUI.enabled = true;
            GUI.color = Color.white;
        }

        void DrawLog(GameState state)
        {
            float y = 420;
            GUI.Box(new Rect(20, y, Screen.width - 40, Screen.height - y - 70), "Camp log");
            Rect view = new Rect(32, y + 28, Screen.width - 64, Screen.height - y - 110);
            float height = Math.Max(view.height, state.Log.Count * 20);
            string lastLine = state.Log.Count > 0 ? state.Log[state.Log.Count - 1] : null;
            bool logChanged = _logSeenSim != _sim || state.Log.Count != _logSeenCount || lastLine != _logSeenLast;
            if (logChanged)
            {
                _logScroll.y = Mathf.Max(0f, height - view.height);
                _logSeenSim = _sim;
                _logSeenCount = state.Log.Count;
                _logSeenLast = lastLine;
            }
            _logScroll = GUI.BeginScrollView(view, _logScroll, new Rect(0, 0, view.width - 20, height));
            for (int i = 0; i < state.Log.Count; i++)
            {
                GUI.Label(new Rect(0, i * 20, view.width - 24, 20), state.Log[i]);
            }
            GUI.EndScrollView();
        }

        void DrawModalBackdrop()
        {
            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.72f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _pixel);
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

        void DrawEvent(GameState state)
        {
            float w = 520;
            float h = 280;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;
            DrawModalBackdrop();
            DrawOpaquePanel(new Rect(x, y, w, h), EventTitle(state.PendingEvent));
            GUI.Label(new Rect(x + 20, y + 36, w - 40, 60), EventBody(state));
            IReadOnlyList<EventChoice> choices = _sim.AvailableChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                EventChoice choice = choices[i];
                if (GUI.Button(new Rect(x + 30, y + 110 + i * 42, w - 60, 36), ChoiceLabel(choice)))
                {
                    _sim.ChooseEvent(choice);
                    AfterResolveForPlaytest();
                }
            }
        }

        void DrawOutcome(GameState state)
        {
            float w = 460;
            float h = 200;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;
            DrawModalBackdrop();
            DrawOpaquePanel(new Rect(x, y, w, h), state.Phase == DayPhase.Won ? "Winter survived" : "The camp is lost");
            GUI.Label(new Rect(x + 24, y + 50, w - 48, 50), state.OutcomeReason);
            if (GUI.Button(new Rect(x + 40, y + 120, 170, 40), "Another winter"))
            {
                StartNewRun();
            }
            if (GUI.Button(new Rect(x + 240, y + 120, 170, 40), "Menu"))
            {
                ReturnToMenu();
            }
        }

        internal void StartNewRun()
        {
            StartNewRun(null);
        }

        internal void StartNewRun(int? seed)
        {
            if (_telemetry.RunInProgress)
            {
                _telemetry.QuitRun();
            }
            int runSeed = seed.HasValue ? seed.Value : Environment.TickCount;
            _sim = GameSim.NewRun(runSeed, _profile.RunCount + 1);
            _telemetry.StartRun(_sim.State.Day);
            _profile.RunCount = _telemetry.RunCount;
            _screen = ScreenId.Play;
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
                ClearSave();
            }
            else if (_sim.State.Phase == DayPhase.Lost)
            {
                _telemetry.LoseRun(_sim.State.Day);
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

        void PersistProfile()
        {
            _profile.TrackingEnabled = _telemetry.Enabled;
            _profile.RunCount = _telemetry.RunCount;
            _profile.HasSave = File.Exists(_savePath);
            _profile.Save(_profilePath);
        }

        void BuildTiles()
        {
            _tiles["snow"] = MakeColor(new Color(0.78f, 0.84f, 0.90f));
            _tiles["wood"] = MakeColor(new Color(0.22f, 0.38f, 0.28f));
            _tiles["food"] = MakeColor(new Color(0.55f, 0.62f, 0.48f));
            _tiles["camp"] = MakeColor(new Color(0.45f, 0.36f, 0.28f));
            _tiles["fire"] = MakeColor(new Color(0.85f, 0.45f, 0.18f));
            _tiles["ridge"] = MakeColor(new Color(0.40f, 0.46f, 0.55f));
            _tiles["path"] = MakeColor(new Color(0.62f, 0.66f, 0.70f));
            _tiles["gate"] = MakeColor(new Color(0.35f, 0.30f, 0.26f));
        }

        Texture2D MakeColor(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.filterMode = FilterMode.Point;
            return tex;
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
