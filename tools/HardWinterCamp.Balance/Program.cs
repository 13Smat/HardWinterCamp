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
