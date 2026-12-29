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
if (args.Length > 0)
{
    seeds = int.Parse(args[0]);
}

Run("sensible", new SensiblePolicy(), seeds);
Run("family", new FamilyFirstPolicy(), seeds);
Run("hardliner", new HardlinerPolicy(), seeds);
Run("careless", new CarelessPolicy(), seeds);

static void Run(string name, IPlayPolicy policy, int seeds)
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
        RunSummary r = PolicyRunner.PlayDetail(seed, policy);
        if (r.Phase == DayPhase.Won) wins++;
        else if (r.Phase == DayPhase.Lost) losses++;
        else other++;
        if (endings.ContainsKey(r.Ending)) endings[r.Ending]++;
    }

    double pct = seeds > 0 ? (100.0 * wins / seeds) : 0;
    Console.WriteLine($"{name,-10} seeds={seeds} wins={wins} ({pct:0.0}%) losses={losses} unfinished={other}");
    Console.WriteLine($"  endings: OpenDoor={endings[EndingId.TheOpenDoor]} HomeTogether={endings[EndingId.HomeTogether]} HardBargain={endings[EndingId.HardBargain]} EmptyChair={endings[EndingId.EmptyChair]} CampLost={endings[EndingId.CampLost]}");
}
