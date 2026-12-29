using System;
using System.Text;

namespace HardWinterCamp.Simulation
{
    public sealed class JournalEntry
    {
        public int Day;
        public int Act;
        public string Author;
        public string Title;
        public string Body;

        public JournalEntry Clone()
        {
            return new JournalEntry
            {
                Day = Day,
                Act = Act,
                Author = Author,
                Title = Title,
                Body = Body
            };
        }
    }

    public sealed class DayJournalContext
    {
        public int Day;
        public int WoodGathered;
        public int FoodGathered;
        public bool HadStorm;
        public bool StormSheltered;
        public int UnfedCount;
        public bool Froze;
        public bool ColdNight;
        public bool MiloOverworked;
        public string RecoveredName;
        public string DiedName;
        public string StoryTitle;
        public string StoryOutcome;
    }

    /// <summary>
    /// Writes a short, grounded nightly diary entry from Clara's, Milo's, or David's perspective,
    /// reacting to what actually happened during the day and the choices made.
    /// </summary>
    public static class JournalGenerator
    {
        static readonly string[] ClaraOpeners =
        {
            "The stove is banked and the wind is working at the eaves.",
            "Frost has climbed halfway up the windowpanes again tonight.",
            "Another mark scratched into the doorframe beside the lantern hook.",
            "Quiet in the cabin except for the kettle settling on the coals.",
            "Snow squeaked underfoot all afternoon—the cold that dries your throat.",
            "Milo is asleep under two wool blankets; David is checking the latch."
        };

        static readonly string[] MiloOpeners =
        {
            "Mom let me write in the camp notebook tonight.",
            "I counted fourteen icicles along the porch roof before dark.",
            "My fingers are finally thawed enough to hold the pencil.",
            "The fire makes shadows like tall pine trees on the ceiling.",
            "Snow is up to the window ledge now. It looks like a white wall."
        };

        static readonly string[] DavidOpeners =
        {
            "Hearth banked for the night. Writing this so the days don't blur.",
            "Checked the woodpile and the gate bar before turning in.",
            "Cold enough to snap a dry branch out in the timber.",
            "Another night off the calendar. Keep the stove fed and hold on."
        };

        public static JournalEntry WriteNight(GameState state, DayJournalContext ctx)
        {
            string author = PickAuthor(state, ctx.Day);
            string title = PickTitle(ctx);
            string body = BuildBody(state, ctx, author);
            return new JournalEntry
            {
                Day = ctx.Day,
                Act = StoryCatalog.ActForDay(ctx.Day),
                Author = author,
                Title = title,
                Body = body
            };
        }

        static string PickAuthor(GameState state, int day)
        {
            Survivor clara = state.Find(2);
            Survivor milo = state.Find(3);
            bool claraAlive = clara != null && clara.Alive;
            bool miloAlive = milo != null && milo.Alive;

            if (day % 3 == 0 && miloAlive)
            {
                return "Milo";
            }
            if (claraAlive)
            {
                return "Clara";
            }
            if (miloAlive && day % 2 == 0)
            {
                return "Milo";
            }
            return "David";
        }

        static string PickTitle(DayJournalContext ctx)
        {
            if (!string.IsNullOrEmpty(ctx.DiedName)) return "Night " + ctx.Day + " — " + ctx.DiedName;
            if (!string.IsNullOrEmpty(ctx.StoryTitle)) return "Night " + ctx.Day + " — " + ctx.StoryTitle;
            if (ctx.HadStorm) return "Night " + ctx.Day + " — The Storm";
            if (ctx.Froze) return "Night " + ctx.Day + " — Hard Freeze";
            if (ctx.UnfedCount > 0) return "Night " + ctx.Day + " — Thin Supper";
            if (!string.IsNullOrEmpty(ctx.RecoveredName)) return "Night " + ctx.Day + " — Fever Broken";
            if (ctx.Day == 1) return "Night 1 — First Fire";
            if (ctx.Day == Rules.WinterDays) return "Night " + ctx.Day + " — Last Night on the Pass";
            return "Night " + ctx.Day + " — Holding the Hearth";
        }

        static string BuildBody(GameState state, DayJournalContext ctx, string author)
        {
            var sb = new StringBuilder();
            int pick = Math.Abs(state.Seed * 31 + ctx.Day * 7);

            // 1. Opening line in author's voice
            if (author == "Milo")
            {
                sb.Append(MiloOpeners[pick % MiloOpeners.Length]);
            }
            else if (author == "David")
            {
                sb.Append(DavidOpeners[pick % DavidOpeners.Length]);
            }
            else
            {
                sb.Append(ClaraOpeners[pick % ClaraOpeners.Length]);
            }

            // 2. Main event of the day (highest emotional priority first)
            sb.Append(' ');
            if (!string.IsNullOrEmpty(ctx.DiedName))
            {
                sb.Append(author == "Milo"
                    ? "We lost " + ctx.DiedName + " before morning. Nobody could finish breakfast."
                    : "We lost " + ctx.DiedName + " in the cold. The cabin feels twice as big and half as warm.");
            }
            else if (!string.IsNullOrEmpty(ctx.StoryOutcome))
            {
                sb.Append(ctx.StoryOutcome);
            }
            else if (ctx.HadStorm)
            {
                sb.Append(ctx.StormSheltered
                    ? "We stayed inside while the blizzard hammered the timber walls, burning extra pine to hold the warmth."
                    : "The blizzard tore across the clearing, and every step outside felt like wading upstream.");
            }
            else if (ctx.Froze)
            {
                sb.Append("The hearth went down to grey ash and the cold came right through the blankets.");
            }
            else if (ctx.UnfedCount > 0)
            {
                sb.Append(author == "Milo"
                    ? "There wasn't enough soup for everyone. Mom said she wasn't hungry, which is what she says when the pot is light."
                    : "Supper came up short tonight. We stretched the broth with melted snow and went to bed early.");
            }
            else if (!string.IsNullOrEmpty(ctx.RecoveredName))
            {
                sb.Append(ctx.RecoveredName + "'s fever finally broke before dawn. First real relief we've had all week.");
            }
            else if (ctx.MiloOverworked)
            {
                sb.Append(author == "Milo"
                    ? "My arms ache from hauling logs, though I didn't tell Dad."
                    : "Milo's shoulders were shaking after hauling wood today. He needs a rest day by the stove.");
            }
            else if (ctx.WoodGathered > 0 && ctx.FoodGathered > 0)
            {
                sb.Append("Brought in " + ctx.WoodGathered + " wood and " + ctx.FoodGathered + " food before dusk settled over the pines.");
            }
            else if (ctx.WoodGathered > 0)
            {
                sb.Append("Hauled in " + ctx.WoodGathered + " wood from the timber before dusk settled over the clearing.");
            }
            else if (ctx.FoodGathered > 0)
            {
                sb.Append("Foraged " + ctx.FoodGathered + " food along the snow-crusted bushes before dark.");
            }
            else
            {
                sb.Append("A quiet day spent tending the fire and catching our breath.");
            }

            // 3. Closing line reflecting morale, family bond, and countdown
            sb.Append(' ');
            int left = Math.Max(0, Rules.WinterDays - ctx.Day);
            int avgMorale = state.AverageMorale();
            if (left == 0)
            {
                sb.Append("Twenty nights done. If the county plow is on the road, we will hear it at daylight.");
            }
            else if (left <= 4)
            {
                sb.Append(left + (left == 1 ? " night left" : " nights left") + " until the plow—everyone is counting by the hour.");
            }
            else if (state.FamilyBond >= 70 && avgMorale >= 65)
            {
                sb.Append(author == "Milo"
                    ? "Dad told a story about the summer lake until I fell asleep. I think we're going to make it."
                    : "Spirits held steady around the stove tonight. As long as we stay together, the pass won't win.");
            }
            else if (state.FamilyBond < 50 || avgMorale <= 40)
            {
                sb.Append(author == "Milo"
                    ? "Everyone was quiet after supper. I hope tomorrow is better."
                    : "Nobody had much to say after the bowls were rinsed. The winter is wearing thin on all of us.");
            }
            else
            {
                sb.Append("Food " + state.Food + ", wood " + state.Wood + ", warmth " + state.Warmth + "—enough to face morning.");
            }

            return sb.ToString();
        }
    }
}
