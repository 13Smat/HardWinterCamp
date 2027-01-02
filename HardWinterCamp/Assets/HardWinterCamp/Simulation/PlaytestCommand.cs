using System;

namespace HardWinterCamp.Simulation
{
    public enum PlaytestVerb
    {
        State,
        Screenshot,
        New,
        Assign,
        EndDay,
        Choose,
        Save,
        Menu,
        Continue,
        Restart,
        Repeat,
        Next,
        Settings,
        Endings,
        Intro,
        Skip,
        Expedition,
        Rations,
        Pause,
        TextSize,
        Quit,
        SkipToSpring,
        JumpDay,
        Build,
        Drawer,
        Craft,
        ViewMode,
        Camera,
        NightPreview,
        Record,
        WalkMetrics,
        Ui,
        Panel,
        BuildAll,
        Help
    }

    public sealed class PlaytestCommand
    {
        public PlaytestVerb Verb;
        public string Argument1;
        public string Argument2;
        public int? Seed;
        public Job? Job;
        public EventChoice? Choice;
        public ExpeditionSite? ExpeditionSite;
        public RationLevel? Rations;
        public TextSizeMode? TextSize;
    }

    /// <summary>
    /// Parses one line of the dev-only playtest protocol. Plain C# so the rules can be unit tested.
    /// </summary>
    public static class PlaytestCommandParser
    {
        public const string HelpText =
            "state | screenshot | new [seed] | assign <id|name> <wood|food|heat|scout|rest> | endday | " +
            "choose <shelter|work|scout|bedrest|keepworking|rations|share|turnaway|takein> | save | menu | continue | restart | repeat | next | settings [open|close] | quit | help";

        public static bool TryParse(string line, out PlaytestCommand command, out string error)
        {
            command = null;
            error = null;
            if (line == null || line.Trim().Length == 0)
            {
                error = "Empty command. " + HelpText;
                return false;
            }

            string[] parts = line.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            string verb = parts[0].ToLowerInvariant();
            var parsed = new PlaytestCommand();

            switch (verb)
            {
                case "state":
                    parsed.Verb = PlaytestVerb.State;
                    break;
                case "screenshot":
                case "shot":
                    parsed.Verb = PlaytestVerb.Screenshot;
                    break;
                case "new":
                    parsed.Verb = PlaytestVerb.New;
                    if (parts.Length > 2)
                    {
                        error = "Usage: new [seed]";
                        return false;
                    }
                    if (parts.Length == 2)
                    {
                        int seed;
                        if (!int.TryParse(parts[1], out seed))
                        {
                            error = "Seed must be an integer.";
                            return false;
                        }
                        parsed.Seed = seed;
                    }
                    break;
                case "assign":
                    parsed.Verb = PlaytestVerb.Assign;
                    if (parts.Length != 3)
                    {
                        error = "Usage: assign <id|name> <wood|food|heat|scout|rest>";
                        return false;
                    }
                    Job job;
                    if (!TryParseJob(parts[2], out job))
                    {
                        error = "Unknown job '" + parts[2] + "'. Use wood, food, heat, scout, or rest.";
                        return false;
                    }
                    parsed.Argument1 = parts[1];
                    parsed.Job = job;
                    break;
                case "endday":
                case "end":
                    parsed.Verb = PlaytestVerb.EndDay;
                    break;
                case "choose":
                    parsed.Verb = PlaytestVerb.Choose;
                    if (parts.Length != 2)
                    {
                        error = "Usage: choose <choice>";
                        return false;
                    }
                    parsed.Argument1 = parts[1];
                    EventChoice choice;
                    if (TryParseChoice(parts[1], out choice))
                    {
                        parsed.Choice = choice;
                    }
                    break;
                case "save":
                    parsed.Verb = PlaytestVerb.Save;
                    break;
                case "menu":
                    parsed.Verb = PlaytestVerb.Menu;
                    break;
                case "continue":
                    parsed.Verb = PlaytestVerb.Continue;
                    break;
                case "restart":
                    parsed.Verb = PlaytestVerb.Restart;
                    break;
                case "next":
                    parsed.Verb = PlaytestVerb.Next;
                    break;
                case "settings":
                    parsed.Verb = PlaytestVerb.Settings;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "open";
                    break;
                case "endings":
                    parsed.Verb = PlaytestVerb.Endings;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "open";
                    break;
                case "intro":
                    parsed.Verb = PlaytestVerb.Intro;
                    if (parts.Length >= 2) parsed.Argument1 = parts[1];
                    break;
                case "skip":
                    parsed.Verb = PlaytestVerb.Skip;
                    break;
                case "expedition":
                case "scoutsite":
                case "site":
                    parsed.Verb = PlaytestVerb.Expedition;
                    if (parts.Length != 2)
                    {
                        error = "Usage: expedition <creek|bus|ranger|lodge|mine>";
                        return false;
                    }
                    ExpeditionSite parsedSite;
                    if (!ExpeditionCatalog.TryParseSite(parts[1], out parsedSite))
                    {
                        error = "Unknown expedition site '" + parts[1] + "'. Use creek, bus, ranger, lodge, or mine.";
                        return false;
                    }
                    parsed.ExpeditionSite = parsedSite;
                    parsed.Argument1 = parts[1];
                    break;
                case "rations":
                case "ration":
                    parsed.Verb = PlaytestVerb.Rations;
                    if (parts.Length != 2)
                    {
                        error = "Usage: rations <full|short|meager>";
                        return false;
                    }
                    string rArg = parts[1].ToLowerInvariant();
                    if (rArg == "full") parsed.Rations = RationLevel.Full;
                    else if (rArg == "short") parsed.Rations = RationLevel.Short;
                    else if (rArg == "meager") parsed.Rations = RationLevel.Meager;
                    else
                    {
                        error = "Unknown ration level '" + parts[1] + "'. Use full, short, or meager.";
                        return false;
                    }
                    parsed.Argument1 = rArg;
                    break;
                case "pause":
                    parsed.Verb = PlaytestVerb.Pause;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "open";
                    break;
                case "textsize":
                case "font":
                    parsed.Verb = PlaytestVerb.TextSize;
                    if (parts.Length != 2)
                    {
                        error = "Usage: textsize <normal|large>";
                        return false;
                    }
                    string tArg = parts[1].ToLowerInvariant();
                    if (tArg == "normal") parsed.TextSize = TextSizeMode.Normal;
                    else if (tArg == "large") parsed.TextSize = TextSizeMode.Large;
                    else
                    {
                        error = "Unknown text size '" + parts[1] + "'. Use normal or large.";
                        return false;
                    }
                    parsed.Argument1 = tArg;
                    break;
                case "repeat":
                    parsed.Verb = PlaytestVerb.Repeat;
                    break;
                case "quit":
                case "exit":
                    parsed.Verb = PlaytestVerb.Quit;
                    break;
                case "skiptospring":
                    parsed.Verb = PlaytestVerb.SkipToSpring;
                    break;
                case "jumpday":
                    parsed.Verb = PlaytestVerb.JumpDay;
                    if (parts.Length != 2) { error = "Usage: jumpday <day>"; return false; }
                    int jd;
                    if (!int.TryParse(parts[1], out jd)) { error = "Day must be an integer."; return false; }
                    parsed.Seed = jd;
                    break;
                case "build":
                    parsed.Verb = PlaytestVerb.Build;
                    if (parts.Length != 2) { error = "Usage: build <cabin|smokehouse|traps|well|workshop|garden>"; return false; }
                    parsed.Argument1 = parts[1];
                    break;
                case "craft":
                    parsed.Verb = PlaytestVerb.Craft;
                    if (parts.Length != 2) { error = "Usage: craft <snares|snowshoes|axe|medicine|clothing>"; return false; }
                    parsed.Argument1 = parts[1];
                    break;
                case "drawer":
                    parsed.Verb = PlaytestVerb.Drawer;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "close";
                    break;
                case "view":
                    parsed.Verb = PlaytestVerb.ViewMode;
                    if (parts.Length != 2) { error = "Usage: view <2d|3d>"; return false; }
                    parsed.Argument1 = parts[1].ToLowerInvariant();
                    if (parsed.Argument1 != "2d" && parsed.Argument1 != "3d") { error = "Usage: view <2d|3d>"; return false; }
                    break;
                case "cam":
                case "camera":
                    parsed.Verb = PlaytestVerb.Camera;
                    parsed.Argument1 = parts.Length >= 2 ? string.Join(" ", parts, 1, parts.Length - 1) : "reset";
                    break;
                case "night":
                    parsed.Verb = PlaytestVerb.NightPreview;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1] : "0.9";
                    break;
                case "record":
                    parsed.Verb = PlaytestVerb.Record;
                    if (parts.Length < 2) { error = "Usage: record <subdir> [frames] [fps]"; return false; }
                    parsed.Argument1 = parts[1];
                    parsed.Argument2 = parts.Length >= 3 ? string.Join(" ", parts, 2, parts.Length - 2) : "120 20";
                    break;
                case "walkmetrics":
                case "wm":
                    parsed.Verb = PlaytestVerb.WalkMetrics;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "report";
                    break;
                case "ui":
                    parsed.Verb = PlaytestVerb.Ui;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "hide";
                    if (parsed.Argument1 != "hide" && parsed.Argument1 != "show")
                    {
                        error = "Usage: ui <hide|show>";
                        return false;
                    }
                    break;
                case "panel":
                    parsed.Verb = PlaytestVerb.Panel;
                    parsed.Argument1 = parts.Length >= 2 ? parts[1].ToLowerInvariant() : "toggle";
                    if (parsed.Argument1 != "collapse" && parsed.Argument1 != "expand" && parsed.Argument1 != "toggle")
                    {
                        error = "Usage: panel <collapse|expand|toggle>";
                        return false;
                    }
                    break;
                case "buildall":
                    parsed.Verb = PlaytestVerb.BuildAll;
                    break;
                case "help":
                    parsed.Verb = PlaytestVerb.Help;
                    break;
                default:
                    error = "Unknown command '" + parts[0] + "'. " + HelpText;
                    return false;
            }

            command = parsed;
            return true;
        }

        public static bool TryParseJob(string text, out Job job)
        {
            job = Job.Unassigned;
            switch ((text ?? "").ToLowerInvariant())
            {
                case "wood": job = Job.Wood; return true;
                case "food": job = Job.Food; return true;
                case "heat": job = Job.Heat; return true;
                case "scout": job = Job.Scout; return true;
                case "rest": job = Job.Rest; return true;
                case "build": job = Job.Build; return true;
                default: return false;
            }
        }

        public static bool TryParseChoice(string text, out EventChoice choice)
        {
            choice = EventChoice.StormShelter;
            switch ((text ?? "").ToLowerInvariant())
            {
                case "shelter":
                case "stormshelter":
                    choice = EventChoice.StormShelter; return true;
                case "work":
                case "workthrough":
                case "stormworkthrough":
                    choice = EventChoice.StormWorkThrough; return true;
                case "scout":
                case "stormscoutonly":
                    choice = EventChoice.StormScoutOnly; return true;
                case "bedrest":
                case "sickbedrest":
                    choice = EventChoice.SickBedRest; return true;
                case "keepworking":
                case "sickkeepworking":
                    choice = EventChoice.SickKeepWorking; return true;
                case "rations":
                case "extrarations":
                case "sickextrarations":
                    choice = EventChoice.SickExtraRations; return true;
                case "share":
                case "strangersshare":
                    choice = EventChoice.StrangersShare; return true;
                case "turnaway":
                case "strangersturnaway":
                    choice = EventChoice.StrangersTurnAway; return true;
                case "takein":
                case "strangerstakein":
                    choice = EventChoice.StrangersTakeIn; return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// A test data directory is safe only when it is not the player's own data folder
        /// and not inside it.
        /// </summary>
        public static bool IsIsolatedDataDir(string candidate, string playerDataDir)
        {
            if (string.IsNullOrEmpty(candidate) || string.IsNullOrEmpty(playerDataDir))
            {
                return false;
            }
            string a = Normalize(candidate);
            string b = Normalize(playerDataDir);
            if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (a.StartsWith(b + "/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return true;
        }

        static string Normalize(string path)
        {
            string p = path.Replace('\\', '/').Trim();
            while (p.Length > 1 && p.EndsWith("/"))
            {
                p = p.Substring(0, p.Length - 1);
            }
            return p;
        }
    }
}
