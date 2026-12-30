using System;
using System.Collections.Generic;
using System.IO;
using HardWinterCamp.Simulation;

if (args.Length >= 2 && args[0] == "--export-audio")
{
    string outPath = args[1];
    string dir = Path.GetDirectoryName(Path.GetFullPath(outPath));
    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
    float[] samples = AudioSynth.GenerateAmbientPreview(18f);
    byte[] wav = AudioSynth.EncodeWav16(samples);
    File.WriteAllBytes(outPath, wav);
    Console.WriteLine($"Exported {wav.Length} bytes ({samples.Length / (double)AudioSynth.SampleRate:0.0}s) to {outPath}");
    return;
}

int seeds = 200;
if (args.Length > 0 && !args[0].StartsWith("--"))
{
    seeds = int.Parse(args[0]);
}

if (args.Length >= 2 && args[0] == "--trace")
{
    int s = int.Parse(args[1]);
    var sim = GameSim.NewRun(s, 1);
    IPlayPolicy p = (args.Length >= 3 && args[2] == "hardliner") ? (IPlayPolicy)new HardlinerPolicy() : new SensiblePolicy();
    int g = 0;
    while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && g++ < 160)
    {
        if (sim.State.PendingJournal) sim.DismissJournal();
        if (sim.State.PendingChapter > 0) sim.DismissChapter();
        if (sim.State.Phase == DayPhase.Planning)
        {
            p.Assign(sim);
            sim.EndDay();
            Console.WriteLine($"Day {sim.State.Day} ({sim.State.Season}) Phase={sim.State.Phase} Food={sim.State.Food} Wood={sim.State.Wood} Warmth={sim.State.Warmth} Living={sim.State.LivingCount()}");
        }
        else if (sim.State.Phase == DayPhase.AwaitingEvent)
        {
            if (sim.State.PendingEvent == EventKind.Story) sim.ChooseStory(p.ChooseStory(sim));
            else sim.ChooseEvent(p.Choose(sim));
        }
    }
    Console.WriteLine($"FINAL: Day={sim.State.Day} Phase={sim.State.Phase} Reason={sim.State.OutcomeReason}");
    return;
}
if (args.Length >= 1 && args[0] == "--qa")
{
    int qaSeeds = args.Length >= 2 ? int.Parse(args[1]) : 10;
    RunQa(qaSeeds);
    return;
}
bool campaign = args.Length > 0 && args[0] == "--campaign";
if (campaign) seeds = args.Length > 1 ? int.Parse(args[1]) : 200;
Console.WriteLine(campaign ? "=== CAMPAIGN (Winter + Spring + Summer + Autumn, Days 1-95) ===" : "=== WINTER (Days 1-20) ===");
Run("sensible", new SensiblePolicy(), seeds, !campaign);
Run("family", new FamilyFirstPolicy(), seeds, !campaign);
Run("hardliner", new HardlinerPolicy(), seeds, !campaign);
Run("careless", new CarelessPolicy(), seeds, !campaign);

static void Run(string name, IPlayPolicy policy, int seeds, bool stopAfterWinter)
{
    int wins = 0;
    int losses = 0;
    int other = 0;
    var endings = new Dictionary<EndingId, int>();
    foreach (EndingId e in Enum.GetValues(typeof(EndingId)))
    {
        if (e != EndingId.None) endings[e] = 0;
    }

    for (int seed = 1; seed <= seeds; seed++)
    {
        RunSummary r = PolicyRunner.PlayDetail(seed, policy, stopAfterWinter);
        if (r.Phase == DayPhase.Won) wins++;
        else if (r.Phase == DayPhase.Lost) losses++;
        else other++;
        if (endings.ContainsKey(r.Ending)) endings[r.Ending]++;
    }

    double pct = seeds > 0 ? (100.0 * wins / seeds) : 0;
    Console.WriteLine($"{name,-10} seeds={seeds} wins={wins} ({pct:0.0}%) losses={losses} unfinished={other}");
    Console.WriteLine($"  endings: OpenDoor={endings[EndingId.TheOpenDoor]} HomeTogether={endings[EndingId.HomeTogether]} HardBargain={endings[EndingId.HardBargain]} EmptyChair={endings[EndingId.EmptyChair]} CampLost={endings[EndingId.CampLost]}");
}

static void RunQa(int seedsPerPolicy)
{
    var policies = new (string name, IPlayPolicy policy)[]
    {
        ("sensible", new SensiblePolicy()),
        ("family", new FamilyFirstPolicy()),
        ("hardliner", new HardlinerPolicy()),
    };

    int totalWins = 0;
    int totalExceptions = 0;
    int maxGapWinter = 0, maxGapSpring = 0, maxGapSummer = 0, maxGapAutumn = 0;
    int epilogueBugs = 0;
    int deadJournalAuthors = 0;
    int totalJournalEntries = 0;
    int duplicateBodies = 0;
    int withinRunRepeatedSentencesTotal = 0;
    var withinRunTop = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    long totalStoryWords = 0;
    long totalJournalWords = 0;
    int totalBeatsSeen = 0;
    int maxGapRunDays = 0;
    string maxGapInfo = "";

    foreach (var (name, policy) in policies)
    {
        for (int seed = 1; seed <= seedsPerPolicy; seed++)
        {
            try
            {
                var sim = GameSim.NewRun(seed, 1);
                var beatDays = new List<int>();
                var seenBodies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var runSentenceCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var deadSince = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                int runStoryWords = 0;
                int runJournalWords = 0;
                int guard = 0;

                while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && guard++ < 400)
                {
                    if (sim.State.PendingJournal)
                    {
                        if (sim.State.Journal.Count > 0)
                        {
                            JournalEntry je = sim.State.Journal[sim.State.Journal.Count - 1];
                            totalJournalEntries++;
                            if (!seenBodies.Add(je.Body ?? "")) duplicateBodies++;
                            if (!string.IsNullOrWhiteSpace(je.Body))
                            {
                                runJournalWords += je.Body.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
                                string[] sents = je.Body.Split(new[] { ". ", "! ", "? " }, StringSplitOptions.RemoveEmptyEntries);
                                foreach (string raw in sents)
                                {
                                    string norm = raw.Trim().TrimEnd('.', '!', '?');
                                    if (norm.Length < 25) continue;
                                    runSentenceCounts.TryGetValue(norm, out int c);
                                    runSentenceCounts[norm] = c + 1;
                                    if (c >= 1)
                                    {
                                        withinRunRepeatedSentencesTotal++;
                                        withinRunTop.TryGetValue(norm, out int wc);
                                        withinRunTop[norm] = wc + 1;
                                    }
                                }
                                foreach (var surv in sim.State.Survivors)
                                {
                                    if (!surv.Alive)
                                    {
                                        if (!deadSince.ContainsKey(surv.Name))
                                        {
                                            deadSince[surv.Name] = je.Day;
                                        }
                                        else if (je.Day > deadSince[surv.Name])
                                        {
                                            string first = surv.Name.Split(' ')[0];
                                            if (je.Author != null && je.Author.StartsWith(first, StringComparison.OrdinalIgnoreCase))
                                            {
                                                deadJournalAuthors++;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        sim.DismissJournal();
                        continue;
                    }
                    if (sim.State.PendingChapter > 0)
                    {
                        sim.DismissChapter();
                        continue;
                    }
                    if (sim.State.Phase == DayPhase.AwaitingEvent)
                    {
                        if (sim.State.PendingEvent == EventKind.Story)
                        {
                            beatDays.Add(sim.State.Day);
                            StoryBeatDef b = StoryCatalog.FindBeat(sim.State.PendingStoryId);
                            if (b != null)
                            {
                                string body = b.ResolveBody(sim.State) ?? "";
                                runStoryWords += body.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
                                foreach (var opt in b.Options)
                                {
                                    runStoryWords += (opt.Label ?? "").Split(' ').Length + (opt.OutcomeText ?? "").Split(' ').Length;
                                }
                            }
                            sim.ChooseStory(policy.ChooseStory(sim));
                        }
                        else
                        {
                            sim.ChooseEvent(policy.Choose(sim));
                        }
                        continue;
                    }
                    if (sim.State.Phase == DayPhase.Planning)
                    {
                        policy.Assign(sim);
                        sim.EndDay();
                    }
                }

                if (sim.State.Phase == DayPhase.Won && sim.State.Day >= SeasonCalendar.AutumnEndDay)
                {
                    totalWins++;
                    totalStoryWords += runStoryWords;
                    totalJournalWords += runJournalWords;
                    totalBeatsSeen += beatDays.Count;

                    int GapFor(int start, int end)
                    {
                        var days = new List<int> { start - 1 };
                        foreach (int d in beatDays) if (d >= start && d <= end) days.Add(d);
                        days.Add(end + 1);
                        int mg = 0;
                        for (int i = 1; i < days.Count; i++)
                        {
                            int g = days[i] - days[i - 1] - 1;
                            if (g > mg) mg = g;
                        }
                        return mg;
                    }
                    int gw = GapFor(1, 20), gsp = GapFor(21, 45), gsu = GapFor(46, 70), gau = GapFor(71, 95);
                    if (gw > maxGapWinter) maxGapWinter = gw;
                    if (gsp > maxGapSpring) maxGapSpring = gsp;
                    if (gsu > maxGapSummer) maxGapSummer = gsu;
                    if (gau > maxGapAutumn) maxGapAutumn = gau;
                    int mAll = Math.Max(Math.Max(gw, gsp), Math.Max(gsu, gau));
                    if (mAll > maxGapRunDays)
                    {
                        maxGapRunDays = mAll;
                        maxGapInfo = $"{name} seed={seed} (W={gw} Sp={gsp} Su={gsu} Au={gau}, alive={sim.State.LivingCount()}, ending={sim.State.Ending})";
                    }

                    var ep = AutumnStoryCatalog.BuildCampaignEpilogue(sim.State);
                    string fullEp = string.Join(" ", ep.Paragraphs);
                    if (fullEp.Contains("0 structures") || fullEp.Contains("0 workshop") || fullEp.Contains("Day 21"))
                    {
                        epilogueBugs++;
                    }
                }
            }
            catch (Exception ex)
            {
                totalExceptions++;
                Console.WriteLine($"EXCEPTION {name} seed={seed}: {ex.Message}");
            }
        }
    }

    Console.WriteLine($"QA runs: {seedsPerPolicy * 3} total, {totalWins} full-year wins, {totalExceptions} exceptions, {epilogueBugs} epilogue bugs, {deadJournalAuthors} dead-author journals");
    Console.WriteLine($"Max quiet beat gaps across winning runs: Winter={maxGapWinter}d Spring={maxGapSpring}d Summer={maxGapSummer}d Autumn={maxGapAutumn}d");
    Console.WriteLine($"Worst-gap run: {maxGapInfo}");
    Console.WriteLine($"Journal entries analyzed: {totalJournalEntries}, duplicate full bodies within a run: {duplicateBodies}, within-run repeated sentences: {withinRunRepeatedSentencesTotal}");
    if (totalWins > 0)
    {
        Console.WriteLine($"Avg per winning 95-day run: beats={totalBeatsSeen / (double)totalWins:0.0}, storyWords={totalStoryWords / totalWins}, journalWords={totalJournalWords / totalWins}");
    }
    var topRepeated = new List<KeyValuePair<string, int>>(withinRunTop);
    topRepeated.Sort((a, b) => b.Value.CompareTo(a.Value));
    Console.WriteLine("Top 15 within-run repeated journal sentences:");
    for (int i = 0; i < Math.Min(15, topRepeated.Count); i++)
    {
        Console.WriteLine($"  [{topRepeated[i].Value}x] {topRepeated[i].Key}");
    }
}
