using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public sealed class ColdOpenCard
    {
        public string SceneKey;
        public string Kicker;
        public string Title;
        public string Body;
    }

    /// <summary>
    /// Four-card cold open shown before Day 1 on a new story (never on Continue).
    /// Pure simulation data so card count, text bounds, and progression are testable.
    /// </summary>
    public static class ColdOpenCatalog
    {
        static readonly ColdOpenCard[] AllCards =
        {
            new ColdOpenCard
            {
                SceneKey = "road",
                Kicker = "IRONWOOD PASS  •  MILEPOST 12",
                Title = "The Last Light on the Ridge",
                Body = "An early blizzard dropped off the peaks an hour ahead of the forecast. David kept the wipers slapping against wet sleet, trying to clear the pass before the switchbacks iced over. In the back seat, eleven-year-old Milo pressed his mittens to the glass and watched the pines vanish."
            },
            new ColdOpenCard
            {
                SceneKey = "breakdown",
                Kicker = "TWO MILES BELOW THE SUMMIT",
                Title = "Dead on the Switchback",
                Body = "A hard metallic knock under the hood, then silence as the engine threw a rod two miles below the summit. The pickup slid nose-first into a drift while snow already erased the ruts behind them. Steam curled from the grille as Clara pulled both wool blankets from the cab and wrapped them around Milo's shoulders."
            },
            new ColdOpenCard
            {
                SceneKey = "walk",
                Kicker = "THE OLD LOGGING SPUR",
                Title = "Before the Wind Takes the Tracks",
                Body = "No cell bars, no headlights behind them, and snow already filling the ruts. David clicked on the camp lantern and pointed toward a weathered timber-road marker half-buried in the ditch. Three figures stepped off the highway in single file, leaning into the wind."
            },
            new ColdOpenCard
            {
                SceneKey = "arrival",
                Kicker = "IRONWOOD TIMBER CAMP",
                Title = "Twenty Days Until the Plow",
                Body = "Half a mile up the spur, two dark log cabins and a cold stone fire ring broke through the whiteout. The county plow will not reach Ironwood Pass for twenty days. Tonight the Mercers have a roof, a rusted stove, and whatever they can carry from the trees."
            }
        };

        public static IReadOnlyList<ColdOpenCard> Cards
        {
            get { return AllCards; }
        }

        public static int Count
        {
            get { return AllCards.Length; }
        }

        public static ColdOpenCard Get(int index)
        {
            if (index < 0) index = 0;
            if (index >= AllCards.Length) index = AllCards.Length - 1;
            return AllCards[index];
        }

        public static bool IsLast(int index)
        {
            return index >= AllCards.Length - 1;
        }
    }
}
