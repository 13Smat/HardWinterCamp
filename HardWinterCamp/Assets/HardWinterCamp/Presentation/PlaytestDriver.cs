using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HardWinterCamp.Simulation;
using UnityEngine;

namespace HardWinterCamp.Presentation
{
    /// <summary>
    /// Dev-only driver. Enabled only with -hwc-auto. Reads one command file at a time
    /// from <io>/inbox, applies it through the same methods the buttons use, then writes
    /// a PNG of the game view and a JSON state file to <io>/outbox.
    /// </summary>
    public sealed class PlaytestDriver : MonoBehaviour
    {
        GameController _game;
        string _inbox;
        string _outbox;
        string _done;
        bool _busy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!PlaytestLaunch.AutoEnabled)
            {
                return;
            }
            var go = new GameObject("HardWinterCampPlaytest");
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytestDriver>();
        }

        void Start()
        {
            _game = FindAnyObjectByType<GameController>();
            string io = PlaytestLaunch.IoDir;
            if (string.IsNullOrEmpty(io))
            {
                Debug.LogError("Playtest driver needs -hwc-io-dir.");
                enabled = false;
                return;
            }
            _inbox = Path.Combine(io, "inbox");
            _outbox = Path.Combine(io, "outbox");
            _done = Path.Combine(io, "done");
            Directory.CreateDirectory(_inbox);
            Directory.CreateDirectory(_outbox);
            Directory.CreateDirectory(_done);
            File.WriteAllText(Path.Combine(io, "ready.txt"), DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
        }

        void Update()
        {
            if (_busy || _inbox == null || _game == null || !_game.StorageReady)
            {
                return;
            }
            string[] files = Directory.GetFiles(_inbox, "*.cmd");
            if (files.Length == 0)
            {
                return;
            }
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            StartCoroutine(RunCommand(files[0]));
        }

        IEnumerator RunCommand(string path)
        {
            _busy = true;
            string id = Path.GetFileNameWithoutExtension(path);
            string line = "";
            try
            {
                line = File.ReadAllText(path).Trim();
            }
            catch (Exception ex)
            {
                line = "";
                Debug.LogWarning(ex.Message);
            }

            bool ok = true;
            string error = null;
            bool quit = false;
            PlaytestCommand command;
            string parseError;
            if (!PlaytestCommandParser.TryParse(line, out command, out parseError))
            {
                ok = false;
                error = parseError;
            }
            else
            {
                try
                {
                    quit = Apply(command);
                }
                catch (Exception ex)
                {
                    ok = false;
                    error = ex.Message;
                }
            }

            // Let the UI redraw after the action before capturing.
            yield return null;
            // Wait for walk and dusk animations to finish so captures show settled poses.
            float settleDeadline = Time.realtimeSinceStartup + 3f;
            while (_game != null && !_game.SceneSettled && _recordRoutine == null && Time.realtimeSinceStartup < settleDeadline)
            {
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();

            string shot = Path.Combine(_outbox, id + ".png");
            string shotError = null;
            yield return Capture(shot, e => shotError = e);
            if (shotError != null && ok)
            {
                ok = false;
                error = shotError;
            }

            string json = BuildResult(id, line, ok, error, shotError == null ? shot : null);
            string resultPath = Path.Combine(_outbox, id + ".json");
            string tempPath = resultPath + ".tmp";
            File.WriteAllText(tempPath, json);
            if (File.Exists(resultPath))
            {
                File.Delete(resultPath);
            }
            File.Move(tempPath, resultPath);

            try
            {
                string dest = Path.Combine(_done, Path.GetFileName(path));
                if (File.Exists(dest))
                {
                    File.Delete(dest);
                }
                File.Move(path, dest);
            }
            catch (Exception ex)
            {
                Debug.LogWarning(ex.Message);
            }

            _busy = false;
            if (quit)
            {
                Application.Quit();
            }
        }

        bool Apply(PlaytestCommand command)
        {
            switch (command.Verb)
            {
                case PlaytestVerb.State:
                case PlaytestVerb.Screenshot:
                case PlaytestVerb.Help:
                    return false;
                case PlaytestVerb.New:
                    _game.StartNewRun(command.Seed, false);
                    return false;
                case PlaytestVerb.Intro:
                    {
                        int cardIdx = 0;
                        if (!string.IsNullOrEmpty(command.Argument1)) int.TryParse(command.Argument1, out cardIdx);
                        _game.StartNewRun(command.Seed, true);
                        _game.SetColdOpenCard(cardIdx);
                    }
                    return false;
                case PlaytestVerb.Skip:
                    if (_game.ScreenName == "ColdOpen")
                    {
                        _game.SkipColdOpen();
                    }
                    return false;
                case PlaytestVerb.Restart:
                    _game.StartNewRun(command.Seed, false);
                    return false;
                case PlaytestVerb.Next:
                    if (_game.ScreenName == "ColdOpen")
                    {
                        _game.AdvanceColdOpen();
                        return false;
                    }
                    RequirePlay();
                    if (_game.Sim.State.PendingJournal)
                    {
                        _game.Sim.DismissJournal();
                        _game.SaveNow();
                    }
                    else if (_game.Sim.State.PendingChapter > 0)
                    {
                        _game.Sim.DismissChapter();
                        _game.SaveNow();
                    }
                    else if (_game.Sim.FarewellPending())
                    {
                        _game.Sim.DismissFarewell();
                        _game.SaveNow();
                    }
                    return false;
                case PlaytestVerb.Repeat:
                    RequirePlay();
                    _game.Sim.RepeatYesterday();
                    _game.SetStatus("Repeated yesterday's jobs.");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Assign:
                    Assign(command.Argument1, command.Job.Value);
                    return false;
                case PlaytestVerb.Expedition:
                    RequirePlay();
                    _game.Sim.SetExpedition(command.ExpeditionSite.Value);
                    _game.SetStatus("Scout destination: " + ExpeditionCatalog.Get(command.ExpeditionSite.Value).Name + ".");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Rations:
                    RequirePlay();
                    _game.Sim.SetRations(command.Rations.Value);
                    _game.SetStatus("Rations set to " + command.Rations.Value.ToString() + ".");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Pause:
                    RequirePlay();
                    _game.SetPauseOpen(command.Argument1 != "close");
                    return false;
                case PlaytestVerb.TextSize:
                    _game.SetTextSize(command.TextSize.Value);
                    return false;
                case PlaytestVerb.SkipToSpring:
                    RequirePlay();
                    _game.Sim.JumpToSpringForPlaytest();
                    _game.SetStatus("Jumped to Spring Day 1.");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.JumpDay:
                    RequirePlay();
                    _game.Sim.JumpToDayForPlaytest(command.Seed ?? SeasonCalendar.SpringStartDay);
                    _game.SetStatus("Jumped to Day " + _game.Sim.State.Day + ".");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Build:
                    RequirePlay();
                    BuildingId bid;
                    if (!BuildingCatalog.TryParse(command.Argument1, out bid))
                        throw new InvalidOperationException("Unknown building: " + command.Argument1);
                    _game.Sim.StartBuilding(bid);
                    _game.SetStatus("Started building " + BuildingCatalog.Get(bid).Name + ".");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Craft:
                    RequirePlay();
                    CraftItemId cid;
                    if (!CraftCatalog.TryParse(command.Argument1, out cid))
                        throw new InvalidOperationException("Unknown craft item: " + command.Argument1);
                    _game.Sim.Craft(cid);
                    _game.SetStatus("Crafted " + CraftCatalog.Get(cid).Name + ".");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Drawer:
                    RequirePlay();
                    if (command.Argument1 == "craft") _game.SetBuildDrawerOpen(true, true);
                    else if (command.Argument1 == "build") _game.SetBuildDrawerOpen(true, false);
                    else _game.SetBuildDrawerOpen(false, false);
                    return false;
                case PlaytestVerb.EndDay:
                    RequirePlay();
                    int before = _game.Sim.State.Day;
                    string phaseBefore = _game.Sim.State.Phase.ToString();
                    _game.SafeEndDay();
                    if (!string.IsNullOrEmpty(_game.StatusText) && _game.Sim.State.Day == before && _game.Sim.State.Phase.ToString() == phaseBefore)
                    {
                        throw new InvalidOperationException(_game.StatusText);
                    }
                    return false;
                case PlaytestVerb.Choose:
                    RequirePlay();
                    if (_game.Sim.State.Phase != DayPhase.AwaitingEvent)
                    {
                        throw new InvalidOperationException("No event is waiting.");
                    }
                    if (_game.Sim.State.PendingEvent == EventKind.Story)
                    {
                        IReadOnlyList<StoryOptionDef> sopts = _game.Sim.AvailableStoryOptions();
                        string picked = command.Argument1;
                        int idx;
                        if (int.TryParse(picked, out idx) && idx >= 1 && idx <= sopts.Count)
                        {
                            picked = sopts[idx - 1].Id;
                        }
                        _game.Sim.ChooseStory(picked);
                        _game.AfterResolveForPlaytest();
                        return false;
                    }
                    if (!command.Choice.HasValue)
                    {
                        throw new InvalidOperationException("Unknown choice: " + command.Argument1);
                    }
                    bool available = false;
                    IReadOnlyList<EventChoice> choices = _game.Sim.AvailableChoices();
                    for (int i = 0; i < choices.Count; i++)
                    {
                        if (choices[i] == command.Choice.Value)
                        {
                            available = true;
                        }
                    }
                    if (!available)
                    {
                        throw new InvalidOperationException("That choice is not available for this event.");
                    }
                    _game.Sim.ChooseEvent(command.Choice.Value);
                    _game.AfterResolveForPlaytest();
                    return false;
                case PlaytestVerb.Save:
                    RequirePlay();
                    _game.SaveNow();
                    _game.SetStatus("Saved.");
                    return false;
                case PlaytestVerb.Menu:
                    if (_game.ScreenName == "Play")
                    {
                        _game.ReturnToMenu();
                    }
                    _game.SetSettingsOpen(false);
                    return false;
                case PlaytestVerb.Settings:
                    if (_game.ScreenName != "Menu")
                    {
                        _game.ReturnToMenu();
                    }
                    _game.SetSettingsOpen(command.Argument1 != "close");
                    return false;
                case PlaytestVerb.Endings:
                    if (_game.ScreenName != "Menu")
                    {
                        _game.ReturnToMenu();
                    }
                    _game.SetEndingsOpen(command.Argument1 != "close");
                    return false;
                case PlaytestVerb.Continue:
                    if (!_game.SaveExists)
                    {
                        throw new InvalidOperationException("There is no save to continue.");
                    }
                    _game.ContinueRun();
                    if (_game.ScreenName != "Play")
                    {
                        throw new InvalidOperationException(string.IsNullOrEmpty(_game.StatusText) ? "Continue failed." : _game.StatusText);
                    }
                    return false;
                case PlaytestVerb.ViewMode:
                    _game.ChooseViewForPlaytest(command.Argument1 == "3d");
                    return false;
                case PlaytestVerb.Camera:
                    _game.SetCamera3D(command.Argument1);
                    return false;
                case PlaytestVerb.NightPreview:
                    float nVal = -1f;
                    if (!string.IsNullOrEmpty(command.Argument1) && command.Argument1.ToLowerInvariant() != "off")
                    {
                        float.TryParse(command.Argument1, NumberStyles.Float, CultureInfo.InvariantCulture, out nVal);
                    }
                    _game.SetNightPreview3D(nVal);
                    return false;
                case PlaytestVerb.Record:
                    StartRecordBurst(command.Argument1, command.Argument2);
                    return false;
                case PlaytestVerb.Ui:
                    _game.SetPlaytestUiHidden(command.Argument1 != "show");
                    return false;
                case PlaytestVerb.Panel:
                    if (command.Argument1 == "collapse") _game.SetHudPanelCollapsed(true);
                    else if (command.Argument1 == "expand") _game.SetHudPanelCollapsed(false);
                    else _game.ToggleHudPanel();
                    return false;
                case PlaytestVerb.WalkMetrics:
                    HandleWalkMetrics(command.Argument1);
                    return false;
                case PlaytestVerb.BuildAll:
                    RequirePlay();
                    _game.Sim.CompleteAllBuildingsForPlaytest();
                    _game.SetStatus("All camp structures marked built (playtest).");
                    _game.SaveNow();
                    return false;
                case PlaytestVerb.Quit:
                    return true;
                default:
                    throw new InvalidOperationException("Unhandled command.");
            }
        }

        void Assign(string who, Job job)
        {
            RequirePlay();
            GameState state = _game.Sim.State;
            Survivor match = null;
            int id;
            if (int.TryParse(who, NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
            {
                match = state.Find(id);
            }
            else
            {
                for (int i = 0; i < state.Survivors.Count; i++)
                {
                    Survivor s = state.Survivors[i];
                    string first = s.Name.Split(' ')[0];
                    if (string.Equals(s.Name, who, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(first, who, StringComparison.OrdinalIgnoreCase))
                    {
                        match = s;
                        break;
                    }
                }
            }
            if (match == null)
            {
                throw new InvalidOperationException("No survivor matches '" + who + "'.");
            }
            if (match.ForcedRestToday && job != Job.Rest)
            {
                throw new InvalidOperationException(match.Name + " must rest today.");
            }
            _game.Sim.Assign(match.Id, job);
            _game.SetStatus("");
            _game.SaveNow();
        }

        Coroutine _recordRoutine;

        void StartRecordBurst(string subdir, string args)
        {
            int count = 120;
            float fps = 20f;
            if (!string.IsNullOrEmpty(args))
            {
                string[] parts = args.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 1) int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out count);
                if (parts.Length >= 2) float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out fps);
            }
            count = Mathf.Clamp(count, 1, 600);
            fps = Mathf.Clamp(fps, 5f, 30f);
            string dir = Path.Combine(_outbox, subdir);
            Directory.CreateDirectory(dir);
            if (_recordRoutine != null) StopCoroutine(_recordRoutine);
            _recordRoutine = StartCoroutine(RecordBurstCoroutine(dir, count, fps));
        }

        void HandleWalkMetrics(string action)
        {
            string act = (action ?? "report").ToLowerInvariant();
            if (act == "start")
            {
                _game.SetWalkMetrics3D(true, true);
            }
            else if (act == "stop")
            {
                string json = _game.GetWalkMetricsJson3D();
                _game.SetWalkMetrics3D(false, false);
                File.WriteAllText(Path.Combine(_outbox, "walkmetrics.json"), json);
                File.WriteAllText(Path.Combine(_outbox, "walk_trace.csv"), _game.GetWalkTraceCsv3D());
            }
            else
            {
                string json = _game.GetWalkMetricsJson3D();
                File.WriteAllText(Path.Combine(_outbox, "walkmetrics.json"), json);
            }
        }

        IEnumerator RecordBurstCoroutine(string dir, int count, float fps)
        {
            int targetFps = Mathf.Clamp(Mathf.RoundToInt(fps), 5, 30);
            int prevCapture = Time.captureFramerate;
            Time.captureFramerate = targetFps;
            try
            {
                for (int i = 1; i <= count; i++)
                {
                    yield return new WaitForEndOfFrame();
                    string fpath = Path.Combine(dir, "f_" + i.ToString("0000", CultureInfo.InvariantCulture) + ".png");
                    // Synchronous readback so the next captured frame is the next rendered frame.
                    // ScreenCapture.CaptureScreenshot writes asynchronously and dropped frames.
                    var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(fpath, tex.EncodeToPNG());
                    UnityEngine.Object.Destroy(tex);
                }
                File.WriteAllText(Path.Combine(dir, "done.txt"), count.ToString(CultureInfo.InvariantCulture));
            }
            finally
            {
                Time.captureFramerate = prevCapture;
                _recordRoutine = null;
            }
        }

        void RequirePlay()
        {
            if (_game.ScreenName != "Play" || _game.Sim == null)
            {
                throw new InvalidOperationException("Start or continue a winter first.");
            }
        }

        IEnumerator Capture(string path, Action<string> done)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            // ScreenCapture runs after the frame is presented, so IMGUI (the whole UI) is included.
            // ReadPixels at end of frame misses IMGUI and produced blank screens.
            try
            {
                ScreenCapture.CaptureScreenshot(path);
            }
            catch (Exception ex)
            {
                done(ex.Message);
                yield break;
            }
            float deadline = Time.realtimeSinceStartup + 10f;
            long lastSize = -1;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                if (File.Exists(path))
                {
                    long size = new FileInfo(path).Length;
                    if (size > 0 && size == lastSize)
                    {
                        done(null);
                        yield break;
                    }
                    lastSize = size;
                }
            }
            done("Screenshot was not written.");
        }

        string BuildResult(string id, string command, bool ok, string error, string screenshot)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            Field(sb, "id", id, true);
            Field(sb, "command", command, true);
            sb.Append("  \"ok\": ").Append(ok ? "true" : "false").Append(",\n");
            sb.Append("  \"frameMs\": ").Append((Time.smoothDeltaTime * 1000f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"fps\": ").Append(_game.Current3DFps.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(",\n");
            sb.Append("  \"view3d\": ").Append(_game.Use3DView ? "true" : "false").Append(",\n");
            Field(sb, "error", error, true);
            Field(sb, "screen", _game.ScreenName, true);
            Field(sb, "status", _game.StatusText, true);
            Field(sb, "dataDir", _game.DataRoot, true);
            sb.Append("  \"saveExists\": ").Append(_game.SaveExists ? "true" : "false").Append(",\n");
            sb.Append("  \"unlockedEndings\": [");
            var unlockedEnds = _game.UnlockedEndings();
            for (int ui = 0; ui < unlockedEnds.Count; ui++)
            {
                if (ui > 0) sb.Append(", ");
                sb.Append('"').Append(unlockedEnds[ui].ToString()).Append('"');
            }
            sb.Append("],\n");
            Field(sb, "screenshot", screenshot, true);

            GameSim sim = _game.Sim;
            if (sim == null || _game.ScreenName != "Play")
            {
                sb.Append("  \"run\": null\n");
                sb.Append("}\n");
                return sb.ToString();
            }

            GameState st = sim.State;
            sb.Append("  \"run\": {\n");
            sb.Append("    \"day\": ").Append(st.Day).Append(",\n");
            sb.Append("    \"act\": ").Append(st.Act).Append(",\n");
            sb.Append("    \"pendingChapter\": ").Append(st.PendingChapter).Append(",\n");
            sb.Append("    \"pendingJournal\": ").Append(st.PendingJournal ? "true" : "false").Append(",\n");
            sb.Append("    \"journalCount\": ").Append(st.Journal.Count).Append(",\n");
            sb.Append("    \"familyBond\": ").Append(st.FamilyBond).Append(",\n");
            Field(sb, "phase", st.Phase.ToString(), true, 4);
            sb.Append("    \"seed\": ").Append(st.Seed).Append(",\n");
            sb.Append("    \"food\": ").Append(st.Food).Append(",\n");
            sb.Append("    \"wood\": ").Append(st.Wood).Append(",\n");
            sb.Append("    \"warmth\": ").Append(st.Warmth).Append(",\n");
            sb.Append("    \"people\": ").Append(st.LivingCount()).Append(",\n");
            sb.Append("    \"stormWarned\": ").Append(st.StormWarned ? "true" : "false").Append(",\n");
            Field(sb, "pendingEvent", st.PendingEvent.ToString(), true, 4);
            Field(sb, "pendingStoryId", st.PendingStoryId ?? "", true, 4);
            sb.Append("    \"paused\": ").Append(_game.IsPauseOpen ? "true" : "false").Append(",\n");
            Field(sb, "textSize", _game.TextSize.ToString(), true, 4);
            Field(sb, "rations", st.Rations.ToString(), true, 4);
            sb.Append("    \"meagerRationDays\": ").Append(st.MeagerRationDays).Append(",\n");
            Field(sb, "selectedExpedition", ExpeditionCatalog.EffectiveSite(st).ToString(), true, 4);
            Field(sb, "lastExpeditionSite", st.LastExpeditionSiteName ?? "", true, 4);
            Field(sb, "lastExpeditionReport", st.LastExpeditionReport ?? "", true, 4);
            sb.Append("    \"unlockedExpeditions\": [");
            var unlockedSites = ExpeditionCatalog.UnlockedSites(st);
            for (int i = 0; i < unlockedSites.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(unlockedSites[i].Id.ToString()).Append('"');
            }
            sb.Append("],\n");
            Field(sb, "ending", st.Ending.ToString(), true, 4);
            Field(sb, "outcome", st.OutcomeReason, true, 4);
            sb.Append("    \"choices\": [");
            if (st.PendingEvent == EventKind.Story)
            {
                IReadOnlyList<StoryOptionDef> sopts = sim.AvailableStoryOptions();
                for (int i = 0; i < sopts.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append('"').Append(Escape(sopts[i].Id)).Append('"');
                }
            }
            else
            {
                IReadOnlyList<EventChoice> choices = sim.AvailableChoices();
                for (int i = 0; i < choices.Count; i++)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append('"').Append(choices[i].ToString()).Append('"');
                }
            }
            sb.Append("],\n");
            sb.Append("    \"survivors\": [\n");
            for (int i = 0; i < st.Survivors.Count; i++)
            {
                Survivor s = st.Survivors[i];
                sb.Append("      {\"id\": ").Append(s.Id)
                  .Append(", \"name\": \"").Append(Escape(s.Name)).Append("\"")
                  .Append(", \"job\": \"").Append(s.Job.ToString()).Append("\"")
                  .Append(", \"health\": ").Append(s.Health)
                  .Append(", \"morale\": ").Append(s.Morale)
                  .Append(", \"isChild\": ").Append(s.IsChild ? "true" : "false")
                  .Append(", \"sick\": ").Append(s.Sick ? "true" : "false")
                  .Append(", \"alive\": ").Append(s.Alive ? "true" : "false")
                  .Append(", \"mustRest\": ").Append(s.ForcedRestToday ? "true" : "false")
                  .Append("}");
                sb.Append(i + 1 < st.Survivors.Count ? ",\n" : "\n");
            }
            sb.Append("    ],\n");
            sb.Append("    \"storyFlags\": [");
            for (int i = 0; i < st.StoryFlags.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append('"').Append(Escape(st.StoryFlags[i])).Append('"');
            }
            sb.Append("],\n");
            sb.Append("    \"journal\": [\n");
            int jStart = Math.Max(0, st.Journal.Count - 4);
            for (int i = jStart; i < st.Journal.Count; i++)
            {
                JournalEntry je = st.Journal[i];
                sb.Append("      {\"day\": ").Append(je.Day)
                  .Append(", \"author\": \"").Append(Escape(je.Author ?? "")).Append("\"")
                  .Append(", \"title\": \"").Append(Escape(je.Title ?? "")).Append("\"")
                  .Append(", \"body\": \"").Append(Escape(je.Body ?? "")).Append("\"}");
                sb.Append(i + 1 < st.Journal.Count ? ",\n" : "\n");
            }
            sb.Append("    ],\n");
            sb.Append("    \"log\": [\n");
            int start = Math.Max(0, st.Log.Count - 8);
            for (int i = start; i < st.Log.Count; i++)
            {
                sb.Append("      \"").Append(Escape(st.Log[i])).Append("\"");
                sb.Append(i + 1 < st.Log.Count ? ",\n" : "\n");
            }
            sb.Append("    ]\n");
            sb.Append("  }\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        static void Field(StringBuilder sb, string name, string value, bool comma, int indent = 2)
        {
            sb.Append(' ', indent).Append('"').Append(name).Append("\": ");
            if (value == null)
            {
                sb.Append("null");
            }
            else
            {
                sb.Append('"').Append(Escape(value)).Append('"');
            }
            if (comma)
            {
                sb.Append(',');
            }
            sb.Append('\n');
        }

        static string Escape(string value)
        {
            if (value == null)
            {
                return "";
            }
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }
    }
}
