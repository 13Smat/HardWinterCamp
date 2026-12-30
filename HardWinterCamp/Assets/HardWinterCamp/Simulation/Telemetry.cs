using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HardWinterCamp.Simulation
{
    public sealed class TelemetryEvent
    {
        public string Name;
        public string InstallId;
        public string SessionId;
        public long UnixMs;
        public Dictionary<string, string> Fields = new Dictionary<string, string>();
    }

    public interface ITelemetrySink
    {
        void Write(TelemetryEvent ev);
        IList<TelemetryEvent> ReadAll();
    }

    public sealed class MemoryTelemetrySink : ITelemetrySink
    {
        readonly List<TelemetryEvent> _events = new List<TelemetryEvent>();

        public void Write(TelemetryEvent ev)
        {
            _events.Add(ev);
        }

        public IList<TelemetryEvent> ReadAll()
        {
            return _events;
        }
    }

    public sealed class FileTelemetrySink : ITelemetrySink
    {
        readonly string _path;

        public FileTelemetrySink(string path)
        {
            _path = path;
        }

        public void Write(TelemetryEvent ev)
        {
            string line = Telemetry.FormatLine(ev) + "\n";
            System.IO.File.AppendAllText(_path, line);
        }

        public IList<TelemetryEvent> ReadAll()
        {
            var list = new List<TelemetryEvent>();
            if (!System.IO.File.Exists(_path))
            {
                return list;
            }
            string[] lines = System.IO.File.ReadAllLines(_path);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Length == 0)
                {
                    continue;
                }
                list.Add(Telemetry.ParseLine(lines[i]));
            }
            return list;
        }
    }

    public sealed class Telemetry
    {
        readonly ITelemetrySink _sink;
        readonly Func<long> _clock;
        public string InstallId { get; private set; }
        public string SessionId { get; private set; }
        public bool Enabled { get; private set; }
        public int RunCount { get; private set; }
        public bool SessionOpen { get; private set; }
        public bool RunInProgress { get; private set; }
        public int CurrentDay { get; private set; }
        long _sessionStartMs;

        public Telemetry(ITelemetrySink sink, string installId, bool enabled, int runCount, Func<long> clock)
        {
            _sink = sink;
            InstallId = installId;
            Enabled = enabled;
            RunCount = runCount;
            _clock = clock ?? DefaultClock;
        }

        public void StartSession()
        {
            SessionId = Guid.NewGuid().ToString("N");
            SessionOpen = true;
            _sessionStartMs = _clock();
            Emit("session_start", null);
        }

        public void EndSession()
        {
            if (!SessionOpen)
            {
                return;
            }
            if (RunInProgress)
            {
                QuitRun();
            }
            long duration = Math.Max(0, (_clock() - _sessionStartMs) / 1000);
            var fields = new Dictionary<string, string>();
            fields["duration_seconds"] = duration.ToString(CultureInfo.InvariantCulture);
            Emit("session_end", fields);
            SessionOpen = false;
        }

        public void ResumeRun(int day)
        {
            RunInProgress = true;
            CurrentDay = day;
        }

        public void StartRun(int day)
        {
            RunCount++;
            RunInProgress = true;
            CurrentDay = day;
            var fields = new Dictionary<string, string>();
            fields["run_index"] = RunCount.ToString(CultureInfo.InvariantCulture);
            Emit("run_start", fields);
            if (RunCount >= 2)
            {
                Emit("second_run_start", fields);
            }
        }

        public void CompleteDay(int day)
        {
            CurrentDay = day;
            var fields = new Dictionary<string, string>();
            fields["day"] = day.ToString(CultureInfo.InvariantCulture);
            Emit("day_complete", fields);
        }

        public void WinRun(int day)
        {
            if (!RunInProgress)
            {
                return;
            }
            CurrentDay = day;
            RunInProgress = false;
            var fields = new Dictionary<string, string>();
            fields["day"] = day.ToString(CultureInfo.InvariantCulture);
            Emit("run_won", fields);
        }

        public void LoseRun(int day)
        {
            if (!RunInProgress)
            {
                return;
            }
            CurrentDay = day;
            RunInProgress = false;
            var fields = new Dictionary<string, string>();
            fields["day"] = day.ToString(CultureInfo.InvariantCulture);
            Emit("run_lost", fields);
        }

        public void QuitRun()
        {
            if (!RunInProgress)
            {
                return;
            }
            RunInProgress = false;
            var fields = new Dictionary<string, string>();
            fields["day"] = CurrentDay.ToString(CultureInfo.InvariantCulture);
            Emit("run_quit", fields);
        }

        public void SetEnabled(bool enabled)
        {
            if (Enabled == enabled)
            {
                return;
            }
            if (!enabled)
            {
                EmitAlways("tracking_opt_out", null);
                Enabled = false;
                return;
            }
            Enabled = true;
            Emit("tracking_opt_in", null);
        }

        public void NoteDay(int day)
        {
            CurrentDay = day;
        }

        void Emit(string name, Dictionary<string, string> fields)
        {
            if (!Enabled)
            {
                return;
            }
            EmitAlways(name, fields);
        }

        void EmitAlways(string name, Dictionary<string, string> fields)
        {
            var ev = new TelemetryEvent
            {
                Name = name,
                InstallId = InstallId,
                SessionId = SessionId ?? "",
                UnixMs = _clock(),
                Fields = fields ?? new Dictionary<string, string>()
            };
            _sink.Write(ev);
        }

        public static string FormatLine(TelemetryEvent ev)
        {
            var sb = new StringBuilder();
            sb.Append("{\"name\":\"").Append(ev.Name).Append("\"");
            sb.Append(",\"install_id\":\"").Append(ev.InstallId).Append("\"");
            sb.Append(",\"session_id\":\"").Append(ev.SessionId).Append("\"");
            sb.Append(",\"unix_ms\":").Append(ev.UnixMs.ToString(CultureInfo.InvariantCulture));
            foreach (KeyValuePair<string, string> pair in ev.Fields)
            {
                sb.Append(",\"").Append(pair.Key).Append("\":\"").Append(pair.Value).Append("\"");
            }
            sb.Append('}');
            return sb.ToString();
        }

        public static TelemetryEvent ParseLine(string line)
        {
            var ev = new TelemetryEvent();
            ev.Name = ReadJsonString(line, "name");
            ev.InstallId = ReadJsonString(line, "install_id");
            ev.SessionId = ReadJsonString(line, "session_id");
            ev.UnixMs = long.Parse(ReadJsonNumber(line, "unix_ms"), CultureInfo.InvariantCulture);
            TryField(line, ev, "duration_seconds");
            TryField(line, ev, "run_index");
            TryField(line, ev, "day");
            return ev;
        }

        static void TryField(string line, TelemetryEvent ev, string key)
        {
            string value = ReadJsonString(line, key);
            if (value != null)
            {
                ev.Fields[key] = value;
            }
        }

        static string ReadJsonString(string line, string key)
        {
            string token = "\"" + key + "\":\"";
            int i = line.IndexOf(token, StringComparison.Ordinal);
            if (i < 0)
            {
                return null;
            }
            int start = i + token.Length;
            int end = line.IndexOf('"', start);
            if (end < 0)
            {
                return null;
            }
            return line.Substring(start, end - start);
        }

        static string ReadJsonNumber(string line, string key)
        {
            string token = "\"" + key + "\":";
            int i = line.IndexOf(token, StringComparison.Ordinal);
            if (i < 0)
            {
                return "0";
            }
            int start = i + token.Length;
            int end = start;
            while (end < line.Length && (char.IsDigit(line[end]) || line[end] == '-'))
            {
                end++;
            }
            return line.Substring(start, end - start);
        }

        static long DefaultClock()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }
    }

    public sealed class PlayerProfile
    {
        public string InstallId;
        public bool TrackingEnabled = true;
        public int RunCount;
        public bool HasSave;
        public bool TipsEnabled = true;
        public readonly HashSet<string> SeenTips = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public bool ShouldShowTip(TipId id)
        {
            return TipsEnabled && !SeenTips.Contains(id.ToString());
        }

        public void MarkTipSeen(TipId id)
        {
            SeenTips.Add(id.ToString());
        }

        public void ResetTips()
        {
            SeenTips.Clear();
            TipsEnabled = true;
        }

        public static PlayerProfile LoadOrCreate(string path)
        {
            if (System.IO.File.Exists(path))
            {
                string[] lines = System.IO.File.ReadAllLines(path);
                var profile = new PlayerProfile();
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq);
                    string value = line.Substring(eq + 1);
                    if (key == "install_id") profile.InstallId = value;
                    else if (key == "tracking") profile.TrackingEnabled = value == "1";
                    else if (key == "run_count") profile.RunCount = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "has_save") profile.HasSave = value == "1";
                    else if (key == "tips_enabled") profile.TipsEnabled = value != "0";
                    else if (key == "seen_tips" && !string.IsNullOrWhiteSpace(value))
                    {
                        string[] parts = value.Split(',');
                        for (int p = 0; p < parts.Length; p++)
                        {
                            string item = parts[p].Trim();
                            if (item.Length > 0) profile.SeenTips.Add(item);
                        }
                    }
                }
                if (string.IsNullOrEmpty(profile.InstallId))
                {
                    profile.InstallId = Guid.NewGuid().ToString("N");
                }
                return profile;
            }

            var created = new PlayerProfile
            {
                InstallId = Guid.NewGuid().ToString("N"),
                TrackingEnabled = true,
                RunCount = 0,
                HasSave = false,
                TipsEnabled = true
            };
            created.Save(path);
            return created;
        }

        public void Save(string path)
        {
            var sb = new StringBuilder();
            sb.Append("install_id=").Append(InstallId).Append('\n');
            sb.Append("tracking=").Append(TrackingEnabled ? "1" : "0").Append('\n');
            sb.Append("run_count=").Append(RunCount.ToString(CultureInfo.InvariantCulture)).Append('\n');
            sb.Append("has_save=").Append(HasSave ? "1" : "0").Append('\n');
            sb.Append("tips_enabled=").Append(TipsEnabled ? "1" : "0").Append('\n');
            if (SeenTips.Count > 0)
            {
                var ordered = new List<string>(SeenTips);
                ordered.Sort(StringComparer.OrdinalIgnoreCase);
                sb.Append("seen_tips=").Append(string.Join(",", ordered.ToArray())).Append('\n');
            }
            System.IO.File.WriteAllText(path, sb.ToString());
        }
    }
}
