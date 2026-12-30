using System;
using System.Collections.Generic;
using HardWinterCamp.Simulation;
using Xunit;

namespace HardWinterCamp.Tests
{
    public sealed class FullYearQaTests
    {
        [Fact]
        public void Journal_never_produces_for_I_grammar_bug()
        {
            GameSim sim = GameSim.NewRun(7, 1);
            var ctx = new DayJournalContext
            {
                Day = 5,
                FoodGathered = 4,
                FoodWorkers = new List<string> { "David Mercer", "Clara Mercer" }
            };
            for (int day = 1; day <= 95; day += 7)
            {
                ctx.Day = day;
                sim.State.Day = day;
                JournalEntry je = JournalGenerator.WriteNight(sim.State, ctx);
                Assert.DoesNotContain("for I,", je.Body);
                Assert.DoesNotContain("for I.", je.Body);
            }
        }

        [Fact]
        public void Summer_and_autumn_journals_do_not_mention_winter_snow_crust_or_june_in_autumn()
        {
            GameSim sim = GameSim.NewRun(13, 1);
            var ctx = new DayJournalContext
            {
                Day = 60,
                FoodGathered = 4,
                WoodGathered = 3,
                FoodWorkers = new List<string> { "David Mercer" },
                WoodWorkers = new List<string> { "Clara Mercer" }
            };
            for (int day = 46; day <= 70; day++)
            {
                ctx.Day = day;
                sim.State.Day = day;
                JournalEntry je = JournalGenerator.WriteNight(sim.State, ctx);
                Assert.DoesNotContain("snow crust", je.Body, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("frozen brambles", je.Body, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("crusted drifts", je.Body, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("below the weir", je.Body, StringComparison.OrdinalIgnoreCase);
            }

            for (int day = 71; day <= 95; day++)
            {
                ctx.Day = day;
                sim.State.Day = day;
                JournalEntry je = JournalGenerator.WriteNight(sim.State, ctx);
                Assert.DoesNotContain("Long June light", je.Body, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("July sun", je.Body, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("August twilight", je.Body, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("snow crust", je.Body, StringComparison.OrdinalIgnoreCase);
            }
        }

        [Fact]
        public void Every_season_has_story_beat_spacing_at_most_3_quiet_days()
        {
            GameSim sim = GameSim.NewRun(19, 1);
            var seasons = new (int start, int end)[] { (1, 20), (21, 45), (46, 70), (71, 95) };
            foreach (var (start, end) in seasons)
            {
                int prev = start - 1;
                int maxGap = 0;
                for (int d = start; d <= end; d++)
                {
                    if (StoryCatalog.BeatForDay(sim.State, d) != null)
                    {
                        int gap = d - prev - 1;
                        if (gap > maxGap) maxGap = gap;
                        prev = d;
                    }
                }
                int tailGap = (end + 1) - prev - 1;
                if (tailGap > maxGap) maxGap = tailGap;
                Assert.True(maxGap <= 3, $"Season Days {start}-{end} had max quiet gap of {maxGap} days");
            }
        }
    }
}
