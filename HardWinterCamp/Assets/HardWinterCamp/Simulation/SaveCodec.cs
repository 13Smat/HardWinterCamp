using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HardWinterCamp.Simulation
{
    public static class SaveCodec
    {
        public static string Write(GameState state)
        {
            var sb = new StringBuilder();
            sb.Append('{');
            WriteInt(sb, "version", state.Version, true);
            WriteInt(sb, "difficulty", (int)state.Difficulty, false);
            WriteString(sb, "dayStartSnapshot", state.DayStartSnapshotJson ?? "", false);
            WriteInt(sb, "seed", state.Seed, false);
            WriteUInt(sb, "rngState", state.RngState, false);
            WriteInt(sb, "runIndex", state.RunIndex, false);
            WriteInt(sb, "day", state.Day, false);
            WriteInt(sb, "season", (int)state.Season, false);
            WriteInt(sb, "act", state.Act, false);
            WriteInt(sb, "pendingChapter", state.PendingChapter, false);
            WriteBool(sb, "pendingJournal", state.PendingJournal, false);
            WriteInt(sb, "phase", (int)state.Phase, false);
            WriteInt(sb, "food", state.Food, false);
            WriteInt(sb, "wood", state.Wood, false);
            WriteInt(sb, "warmth", state.Warmth, false);
            WriteInt(sb, "familyBond", state.FamilyBond, false);
            WriteBool(sb, "todayStorm", state.TodayStorm, false);
            WriteBool(sb, "stormWarned", state.StormWarned, false);
            WriteBool(sb, "scoutedToday", state.ScoutedToday, false);
            WriteBool(sb, "pendingGiftWood", state.PendingGiftWood, false);
            WriteBool(sb, "sickForcedRestTonight", state.SickForcedRestTonight, false);
            WriteInt(sb, "sickSurvivorId", state.SickSurvivorId, false);
            WriteInt(sb, "pendingEvent", (int)state.PendingEvent, false);
            WriteString(sb, "pendingStoryId", state.PendingStoryId ?? "", false);
            WriteString(sb, "lastStoryOutcome", state.LastStoryOutcome ?? "", false);
            WriteInt(sb, "rations", (int)state.Rations, false);
            WriteInt(sb, "meagerRationDays", state.MeagerRationDays, false);
            WriteInt(sb, "selectedExpedition", (int)state.SelectedExpedition, false);
            WriteString(sb, "lastExpeditionSiteName", state.LastExpeditionSiteName ?? "", false);
            WriteString(sb, "lastExpeditionReport", state.LastExpeditionReport ?? "", false);
            WriteInt(sb, "ending", (int)state.Ending, false);
            WriteInt(sb, "winterEnding", (int)state.WinterEnding, false);
            WriteBool(sb, "reachedSpringDemoEnd", state.ReachedSpringDemoEnd, false);
            WriteBool(sb, "dayResolved", state.DayResolved, false);
            WriteString(sb, "outcomeReason", state.OutcomeReason ?? "", false);
            WriteInt(sb, "activeBuildId", state.ActiveBuildId, false);
            WriteInt(sb, "medicineStock", state.MedicineStock, false);

            sb.Append(",\"survivors\":[");
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (i > 0) sb.Append(',');
                WriteSurvivor(sb, state.Survivors[i]);
            }
            sb.Append(']');

            sb.Append(",\"log\":[");
            for (int i = 0; i < state.Log.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(Escape(state.Log[i] ?? "")).Append('"');
            }
            sb.Append(']');

            sb.Append(",\"storyFlags\":[");
            for (int i = 0; i < state.StoryFlags.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('"').Append(Escape(state.StoryFlags[i] ?? "")).Append('"');
            }
            sb.Append(']');

            sb.Append(",\"journal\":[");
            for (int i = 0; i < state.Journal.Count; i++)
            {
                if (i > 0) sb.Append(',');
                WriteJournalEntry(sb, state.Journal[i]);
            }
            sb.Append(']');

            sb.Append(",\"buildings\":[");
            for (int i = 0; i < state.Buildings.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append('{');
                WriteInt(sb, "id", (int)state.Buildings[i].Id, true);
                WriteInt(sb, "daysDone", state.Buildings[i].DaysDone, false);
                WriteBool(sb, "built", state.Buildings[i].Built, false);
                sb.Append('}');
            }
            sb.Append(']');

            sb.Append(",\"craftedTools\":[");
            for (int i = 0; i < state.CraftedTools.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(state.CraftedTools[i].ToString(CultureInfo.InvariantCulture));
            }
            sb.Append(']');

            sb.Append('}');
            return sb.ToString();
        }

        public static GameState Read(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                throw new InvalidOperationException("Save data is empty.");
            }
            var reader = new Reader(json);
            var state = new GameState();
            reader.Expect('{');
            bool first = true;
            while (!reader.Peek('}'))
            {
                if (!first)
                {
                    reader.Expect(',');
                }
                first = false;
                string key = reader.ReadString();
                reader.Expect(':');
                ReadField(reader, state, key);
            }
            reader.Expect('}');
            if (state.Version < 1 || state.Version > 3)
            {
                throw new InvalidOperationException("Unsupported save version.");
            }
            if (state.Version <= 2)
            {
                state.Season = SeasonCalendar.SeasonForDay(state.Day);
                state.Version = 3;
            }
            return state;
        }

        static void ReadField(Reader reader, GameState state, string key)
        {
            switch (key)
            {
                case "version": state.Version = reader.ReadInt(); break;
                case "difficulty": state.Difficulty = (DifficultyMode)reader.ReadInt(); break;
                case "dayStartSnapshot": state.DayStartSnapshotJson = reader.ReadString(); break;
                case "seed": state.Seed = reader.ReadInt(); break;
                case "rngState": state.RngState = reader.ReadUInt(); break;
                case "runIndex": state.RunIndex = reader.ReadInt(); break;
                case "day": state.Day = reader.ReadInt(); break;
                case "season": state.Season = (Season)reader.ReadInt(); break;
                case "act": state.Act = reader.ReadInt(); break;
                case "pendingChapter": state.PendingChapter = reader.ReadInt(); break;
                case "pendingJournal": state.PendingJournal = reader.ReadBool(); break;
                case "phase": state.Phase = (DayPhase)reader.ReadInt(); break;
                case "food": state.Food = reader.ReadInt(); break;
                case "wood": state.Wood = reader.ReadInt(); break;
                case "warmth": state.Warmth = reader.ReadInt(); break;
                case "familyBond": state.FamilyBond = reader.ReadInt(); break;
                case "todayStorm": state.TodayStorm = reader.ReadBool(); break;
                case "stormWarned": state.StormWarned = reader.ReadBool(); break;
                case "scoutedToday": state.ScoutedToday = reader.ReadBool(); break;
                case "pendingGiftWood": state.PendingGiftWood = reader.ReadBool(); break;
                case "sickForcedRestTonight": state.SickForcedRestTonight = reader.ReadBool(); break;
                case "sickSurvivorId": state.SickSurvivorId = reader.ReadInt(); break;
                case "pendingEvent": state.PendingEvent = (EventKind)reader.ReadInt(); break;
                case "pendingStoryId": state.PendingStoryId = reader.ReadString(); break;
                case "lastStoryOutcome": state.LastStoryOutcome = reader.ReadString(); break;
                case "rations": state.Rations = (RationLevel)reader.ReadInt(); break;
                case "meagerRationDays": state.MeagerRationDays = reader.ReadInt(); break;
                case "selectedExpedition": state.SelectedExpedition = (ExpeditionSite)reader.ReadInt(); break;
                case "lastExpeditionSiteName": state.LastExpeditionSiteName = reader.ReadString(); break;
                case "lastExpeditionReport": state.LastExpeditionReport = reader.ReadString(); break;
                case "ending": state.Ending = (EndingId)reader.ReadInt(); break;
                case "winterEnding": state.WinterEnding = (EndingId)reader.ReadInt(); break;
                case "reachedSpringDemoEnd": state.ReachedSpringDemoEnd = reader.ReadBool(); break;
                case "dayResolved": state.DayResolved = reader.ReadBool(); break;
                case "outcomeReason": state.OutcomeReason = reader.ReadString(); break;
                case "activeBuildId": state.ActiveBuildId = reader.ReadInt(); break;
                case "medicineStock": state.MedicineStock = reader.ReadInt(); break;
                case "craftedTools": ReadIntList(reader, state.CraftedTools); break;
                case "buildings": ReadBuildings(reader, state); break;
                case "survivors": ReadSurvivors(reader, state); break;
                case "log": ReadLog(reader, state); break;
                case "storyFlags": ReadStringList(reader, state.StoryFlags); break;
                case "journal": ReadJournal(reader, state); break;
                default: reader.SkipValue(); break;
            }
        }

        static void ReadSurvivors(Reader reader, GameState state)
        {
            reader.Expect('[');
            bool first = true;
            while (!reader.Peek(']'))
            {
                if (!first)
                {
                    reader.Expect(',');
                }
                first = false;
                state.Survivors.Add(ReadSurvivor(reader));
            }
            reader.Expect(']');
        }

        static Survivor ReadSurvivor(Reader reader)
        {
            var s = new Survivor
            {
                Morale = Rules.StartMorale,
                Backstory = ""
            };
            reader.Expect('{');
            bool first = true;
            while (!reader.Peek('}'))
            {
                if (!first)
                {
                    reader.Expect(',');
                }
                first = false;
                string key = reader.ReadString();
                reader.Expect(':');
                switch (key)
                {
                    case "id": s.Id = reader.ReadInt(); break;
                    case "name": s.Name = reader.ReadString(); break;
                    case "trait": s.Trait = (Trait)reader.ReadInt(); break;
                    case "age": s.Age = reader.ReadInt(); break;
                    case "isChild": s.IsChild = reader.ReadBool(); break;
                    case "isFamily": s.IsFamily = reader.ReadBool(); break;
                    case "backstory": s.Backstory = reader.ReadString(); break;
                    case "health": s.Health = reader.ReadInt(); break;
                    case "morale": s.Morale = reader.ReadInt(); break;
                    case "hunger": s.Hunger = reader.ReadInt(); break;
                    case "cold": s.Cold = reader.ReadInt(); break;
                    case "injury": s.Injury = reader.ReadInt(); break;
                    case "consecutiveWorkDays": s.ConsecutiveWorkDays = reader.ReadInt(); break;
                    case "sick": s.Sick = reader.ReadBool(); break;
                    case "alive": s.Alive = reader.ReadBool(); break;
                    case "job": s.Job = (Job)reader.ReadInt(); break;
                    case "forcedRestTomorrow": s.ForcedRestTomorrow = reader.ReadBool(); break;
                    case "forcedRestToday": s.ForcedRestToday = reader.ReadBool(); break;
                    case "previousJob": s.PreviousJob = (Job)reader.ReadInt(); break;
                    default: reader.SkipValue(); break;
                }
            }
            reader.Expect('}');
            return s;
        }

        static void ReadStringList(Reader reader, List<string> target)
        {
            reader.Expect('[');
            bool first = true;
            while (!reader.Peek(']'))
            {
                if (!first) reader.Expect(',');
                first = false;
                target.Add(reader.ReadString());
            }
            reader.Expect(']');
        }

        static void ReadIntList(Reader reader, List<int> list)
        {
            reader.Expect('[');
            bool first = true;
            while (!reader.Peek(']'))
            {
                if (!first) reader.Expect(',');
                first = false;
                list.Add(reader.ReadInt());
            }
            reader.Expect(']');
        }

        static void ReadBuildings(Reader reader, GameState state)
        {
            reader.Expect('[');
            bool first = true;
            while (!reader.Peek(']'))
            {
                if (!first) reader.Expect(',');
                first = false;
                var b = new BuildingProgress();
                reader.Expect('{');
                bool bFirst = true;
                while (!reader.Peek('}'))
                {
                    if (!bFirst) reader.Expect(',');
                    bFirst = false;
                    string k = reader.ReadString();
                    reader.Expect(':');
                    switch (k)
                    {
                        case "id": b.Id = (BuildingId)reader.ReadInt(); break;
                        case "daysDone": b.DaysDone = reader.ReadInt(); break;
                        case "built": b.Built = reader.ReadBool(); break;
                        default: reader.SkipValue(); break;
                    }
                }
                reader.Expect('}');
                state.Buildings.Add(b);
            }
            reader.Expect(']');
        }

        static void ReadJournal(Reader reader, GameState state)
        {
            reader.Expect('[');
            bool first = true;
            while (!reader.Peek(']'))
            {
                if (!first) reader.Expect(',');
                first = false;
                var entry = new JournalEntry();
                reader.Expect('{');
                bool ef = true;
                while (!reader.Peek('}'))
                {
                    if (!ef) reader.Expect(',');
                    ef = false;
                    string k = reader.ReadString();
                    reader.Expect(':');
                    switch (k)
                    {
                        case "day": entry.Day = reader.ReadInt(); break;
                        case "act": entry.Act = reader.ReadInt(); break;
                        case "author": entry.Author = reader.ReadString(); break;
                        case "title": entry.Title = reader.ReadString(); break;
                        case "body": entry.Body = reader.ReadString(); break;
                        default: reader.SkipValue(); break;
                    }
                }
                reader.Expect('}');
                state.Journal.Add(entry);
            }
            reader.Expect(']');
        }

        static void WriteJournalEntry(StringBuilder sb, JournalEntry e)
        {
            sb.Append('{');
            WriteInt(sb, "day", e.Day, true);
            WriteInt(sb, "act", e.Act, false);
            WriteString(sb, "author", e.Author ?? "", false);
            WriteString(sb, "title", e.Title ?? "", false);
            WriteString(sb, "body", e.Body ?? "", false);
            sb.Append('}');
        }

        static void ReadLog(Reader reader, GameState state)
        {
            reader.Expect('[');
            bool first = true;
            while (!reader.Peek(']'))
            {
                if (!first)
                {
                    reader.Expect(',');
                }
                first = false;
                state.Log.Add(reader.ReadString());
            }
            reader.Expect(']');
        }

        static void WriteSurvivor(StringBuilder sb, Survivor s)
        {
            sb.Append('{');
            WriteInt(sb, "id", s.Id, true);
            WriteString(sb, "name", s.Name ?? "", false);
            WriteInt(sb, "trait", (int)s.Trait, false);
            WriteInt(sb, "age", s.Age, false);
            WriteBool(sb, "isChild", s.IsChild, false);
            WriteBool(sb, "isFamily", s.IsFamily, false);
            WriteString(sb, "backstory", s.Backstory ?? "", false);
            WriteInt(sb, "health", s.Health, false);
            WriteInt(sb, "morale", s.Morale, false);
            WriteInt(sb, "hunger", s.Hunger, false);
            WriteInt(sb, "cold", s.Cold, false);
            WriteInt(sb, "injury", s.Injury, false);
            WriteInt(sb, "consecutiveWorkDays", s.ConsecutiveWorkDays, false);
            WriteBool(sb, "sick", s.Sick, false);
            WriteBool(sb, "alive", s.Alive, false);
            WriteInt(sb, "job", (int)s.Job, false);
            WriteBool(sb, "forcedRestTomorrow", s.ForcedRestTomorrow, false);
            WriteBool(sb, "forcedRestToday", s.ForcedRestToday, false);
            WriteInt(sb, "previousJob", (int)s.PreviousJob, false);
            sb.Append('}');
        }

        static void WriteInt(StringBuilder sb, string key, int value, bool first)
        {
            if (!first) sb.Append(',');
            sb.Append('"').Append(key).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));
        }

        static void WriteUInt(StringBuilder sb, string key, uint value, bool first)
        {
            if (!first) sb.Append(',');
            sb.Append('"').Append(key).Append("\":").Append(value.ToString(CultureInfo.InvariantCulture));
        }

        static void WriteBool(StringBuilder sb, string key, bool value, bool first)
        {
            if (!first) sb.Append(',');
            sb.Append('"').Append(key).Append("\":").Append(value ? "true" : "false");
        }

        static void WriteString(StringBuilder sb, string key, string value, bool first)
        {
            if (!first) sb.Append(',');
            sb.Append('"').Append(key).Append("\":\"").Append(Escape(value)).Append('"');
        }

        static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
        }

        sealed class Reader
        {
            readonly string _json;
            int _i;

            public Reader(string json)
            {
                _json = json;
            }

            public void Expect(char c)
            {
                SkipWs();
                if (_i >= _json.Length || _json[_i] != c)
                {
                    throw new InvalidOperationException("Corrupt save data.");
                }
                _i++;
            }

            public bool Peek(char c)
            {
                SkipWs();
                return _i < _json.Length && _json[_i] == c;
            }

            public string ReadString()
            {
                Expect('"');
                var sb = new StringBuilder();
                while (_i < _json.Length)
                {
                    char c = _json[_i++];
                    if (c == '"')
                    {
                        return sb.ToString();
                    }
                    if (c == '\\')
                    {
                        if (_i >= _json.Length)
                        {
                            throw new InvalidOperationException("Corrupt save string.");
                        }
                        char esc = _json[_i++];
                        if (esc == 'n') sb.Append('\n');
                        else sb.Append(esc);
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                throw new InvalidOperationException("Unterminated save string.");
            }

            public int ReadInt()
            {
                return int.Parse(ReadNumber(), CultureInfo.InvariantCulture);
            }

            public uint ReadUInt()
            {
                return uint.Parse(ReadNumber(), CultureInfo.InvariantCulture);
            }

            public bool ReadBool()
            {
                SkipWs();
                if (Match("true")) return true;
                if (Match("false")) return false;
                throw new InvalidOperationException("Expected boolean.");
            }

            public void SkipValue()
            {
                SkipWs();
                if (_i >= _json.Length) throw new InvalidOperationException("Unexpected end.");
                char c = _json[_i];
                if (c == '"') { ReadString(); return; }
                if (c == '{')
                {
                    Expect('{');
                    bool first = true;
                    while (!Peek('}'))
                    {
                        if (!first) Expect(',');
                        first = false;
                        ReadString();
                        Expect(':');
                        SkipValue();
                    }
                    Expect('}');
                    return;
                }
                if (c == '[')
                {
                    Expect('[');
                    bool first = true;
                    while (!Peek(']'))
                    {
                        if (!first) Expect(',');
                        first = false;
                        SkipValue();
                    }
                    Expect(']');
                    return;
                }
                if (Match("true") || Match("false") || Match("null")) return;
                ReadNumber();
            }

            string ReadNumber()
            {
                SkipWs();
                int start = _i;
                while (_i < _json.Length && (char.IsDigit(_json[_i]) || _json[_i] == '-'))
                {
                    _i++;
                }
                if (_i == start) throw new InvalidOperationException("Expected number.");
                return _json.Substring(start, _i - start);
            }

            bool Match(string text)
            {
                if (_i + text.Length <= _json.Length && string.CompareOrdinal(_json, _i, text, 0, text.Length) == 0)
                {
                    _i += text.Length;
                    return true;
                }
                return false;
            }

            void SkipWs()
            {
                while (_i < _json.Length && char.IsWhiteSpace(_json[_i]))
                {
                    _i++;
                }
            }
        }
    }
}
