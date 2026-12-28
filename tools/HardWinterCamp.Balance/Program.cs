using System;
using HardWinterCamp.Simulation;

int seeds = 200;
if (args.Length > 0)
{
    seeds = int.Parse(args[0]);
}

Run("sensible", new SensiblePolicy(), seeds);
Run("careless", new CarelessPolicy(), seeds);

static void Run(string name, IPlayPolicy policy, int seeds)
{
    int wins = 0;
    int losses = 0;
    int other = 0;
    for (int seed = 1; seed <= seeds; seed++)
    {
        DayPhase phase = PolicyRunner.Play(seed, policy);
        if (phase == DayPhase.Won) wins++;
        else if (phase == DayPhase.Lost) losses++;
        else other++;
    }
    Console.WriteLine(name + " seeds=" + seeds + " wins=" + wins + " losses=" + losses + " unfinished=" + other);
}
