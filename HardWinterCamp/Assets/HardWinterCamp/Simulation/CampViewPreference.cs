using System;
using System.Collections.Generic;
using System.IO;

namespace HardWinterCamp.Simulation
{
    /// <summary>
    /// Saved choice of camp view. 3D is the default. Settings written before the
    /// 3D default are migrated once; choices made afterwards are kept.
    /// </summary>
    public sealed class CampViewPreference
    {
        public const string FileName = "hard-winter-camp-view.txt";
        const string Version = "1";

        public bool Use3D { get; private set; } = true;
        public bool ExplicitChoice { get; private set; }
        public bool NeedsSave { get; private set; }

        public static CampViewPreference Parse(string text)
        {
            var pref = new CampViewPreference();
            if (string.IsNullOrWhiteSpace(text))
            {
                pref.NeedsSave = true;
                return pref;
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim().TrimStart('\uFEFF');
                int eq = line.IndexOf('=');
                if (eq > 0) values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }

            string version, view, explicitChoice;
            values.TryGetValue("version", out version);
            values.TryGetValue("view", out view);
            values.TryGetValue("explicit", out explicitChoice);
            bool marked = explicitChoice == "1";
            bool? chosen = null;
            if (string.Equals(view, "3d", StringComparison.OrdinalIgnoreCase)) chosen = true;
            else if (string.Equals(view, "2d", StringComparison.OrdinalIgnoreCase)) chosen = false;

            if (marked && chosen.HasValue)
            {
                pref.Use3D = chosen.Value;
                pref.ExplicitChoice = true;
            }
            // Legacy booleans and unmarked values cannot tell an old default from a
            // player choice, so they move to the new 3D default.
            pref.NeedsSave = version != Version || !chosen.HasValue || (explicitChoice != "0" && explicitChoice != "1");
            return pref;
        }

        public string Serialize()
        {
            return "version=" + Version + "\n" +
                   "view=" + (Use3D ? "3d" : "2d") + "\n" +
                   "explicit=" + (ExplicitChoice ? "1" : "0") + "\n";
        }

        public void Choose(bool use3D)
        {
            Use3D = use3D;
            ExplicitChoice = true;
            NeedsSave = true;
        }

        public void ResetToDefault()
        {
            Use3D = true;
            ExplicitChoice = false;
            NeedsSave = true;
        }

        public static CampViewPreference Load(string path, out string warning)
        {
            warning = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                var created = Parse(null);
                if (!string.IsNullOrEmpty(path)) created.Save(path, out warning);
                return created;
            }
            CampViewPreference pref;
            try
            {
                pref = Parse(File.ReadAllText(path));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Leave an unreadable file untouched rather than overwriting a choice we could not read.
                warning = ex.Message;
                return new CampViewPreference();
            }
            if (pref.NeedsSave) pref.Save(path, out warning);
            return pref;
        }

        public void Save(string path, out string warning)
        {
            warning = null;
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                File.WriteAllText(path, Serialize());
                NeedsSave = false;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                warning = ex.Message;
            }
        }
    }
}
