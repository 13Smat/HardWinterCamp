using System;
using System.Collections.Generic;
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
        public RationLevel Rations;
        public bool Froze;
        public bool ColdNight;
        public bool MiloOverworked;
        public string RecoveredName;
        public string DiedName;
        public string StoryTitle;
        public string StoryOutcome;
        public bool ScoutFoundSupplies;
        public string ExpeditionSiteName;
        public string ExpeditionDiscovery;
        public bool ExpeditionInjured;
        public int SickCount;
        public string FirstSickName;
        public List<string> WoodWorkers = new List<string>();
        public List<string> FoodWorkers = new List<string>();
        public List<string> HeatWorkers = new List<string>();
        public List<string> ScoutWorkers = new List<string>();
        public List<string> RestWorkers = new List<string>();
    }

    /// <summary>
    /// Writes a grounded nightly diary entry in Clara's, David's, or Milo's voice,
    /// reacting to who worked, weather, hunger, sickness, morale, joiners, and story choices,
    /// while avoiding stat dumps and repeated sentences across a 20-day run.
    /// </summary>
    public static class JournalGenerator
    {
        static readonly string[] ClaraOpeners =
        {
            "The stove is banked and the wind is working at the eaves.",
            "Frost has climbed halfway up the windowpanes again tonight.",
            "I scratched another mark into the doorframe beside the lantern hook.",
            "The cabin is quiet except for the kettle settling on the coals.",
            "Snow squeaked underfoot all afternoon—the dry cold that catches in your chest.",
            "Milo is asleep under two wool blankets while David checks the door latch.",
            "My knuckles are chapped raw from boiling snow water, though the tin cup is still warm.",
            "The lantern wick is trimmed low so the kerosene lasts the week.",
            "Every breath in the bunkroom hangs white until the stove catches again.",
            "I rinsed the tin bowls in melted snow and set them upside down by the chimney.",
            "Night came down blue and sudden over the ridge before four o'clock.",
            "You can hear the old timber settling whenever the temperature drops."
        };

        static readonly string[] DavidOpeners =
        {
            "Hearth banked for the night. Writing this down so the days stop blurring together.",
            "Checked the woodpile and dropped the heavy bar across the gate before turning in.",
            "Cold enough out in the clearing to snap a dry branch clean in two.",
            "The lantern throws a short circle on the table, and outside that circle it is all winter.",
            "Left my boots by the bricks so the laces won't freeze stiff by morning.",
            "Wind shifted north after sundown and packed another drift against the porch step.",
            "My palms still buzz from the axe handle, but the stack under the tarp looks honest.",
            "Walked the palisade line once with the pry bar before coming inside.",
            "The chimney draw is strong tonight; sparks went straight up into the dark.",
            "Another mark on the beam. Keep the stove fed, keep them breathing, take tomorrow as it comes.",
            "The truck is buried somewhere down the switchbacks, and for the first time I didn't look for it.",
            "Ironwood Pass goes dead silent after dark when the wind dies."
        };

        static readonly string[] SpringMiloOpeners =
        {
            "Mud dried on my bootlaces by the stove while I wrote this.",
            "The snowbank by the porch dropped another inch today.",
            "I kept the lantern turned low so we could hear the creek rushing.",
            "My coat finally smells like rain instead of chimney soot.",
            "The yard looked half brown and half green from the bunk window.",
            "I found a dry spot on the porch rail to sketch the mountains.",
            "Birds were louder than the wind when we stepped outside.",
            "The stove only needed two splits to keep the cabin warm tonight.",
            "I found a garter snake sunning itself on the flat rocks by the south gate.",
            "Clover is coming up thick where the snowdrift used to block the smokehouse door.",
            "Dad let me carry the brass compass when we checked the creek bend after lunch.",
            "We propped the bunkhouse window open an inch and the whole room smelled like wet pine."
        };

        static readonly string[] SpringDavidOpeners =
        {
            "Bootprints cross the thawing yard from the woodpile to the gate.",
            "Spring runoff is carving small channels beside the cabin sill.",
            "I hung the saw under the dry eave after supper.",
            "The air felt almost mild at noon before the evening chill returned.",
            "We left the shutter unlatched an extra hour to catch the longer light.",
            "Mud clings to everything this week, yet the camp feels alive again.",
            "Fresh pine shavings cover the porch step where I dressed a plank.",
            "With the pass road visible below, every repair feels worth the sweat.",
            "The mud along the timber yard finally crusted over hard enough to roll the barrow.",
            "I spent an hour after supper re-wedging the felling axe handle by the lantern.",
            "Bees were thick in the chokecherry blossoms along the fence all afternoon.",
            "Evenings are long enough now that we finish supper before the ridge goes dark."
        };

        static readonly string[] SpringClaraOpeners =
        {
            "Damp wool steams gently from the drying line over the hearth.",
            "The thaw brings mud and leaks, yet everyone breathes easier.",
            "I rinsed muddy bowls in clear meltwater before lighting the lamp.",
            "Green shoots are pushing along the sunny foundation stones.",
            "The bunkroom feels lighter now that frost no longer seals the glass.",
            "We lingered over hot tea with the door cracked to the wet pine air.",
            "Spring light lasts noticeably longer on the ridge above the fence.",
            "For the first time in weeks, the night outside sounds like water instead of ice.",
            "I hung the winter quilts over the porch rail to air out in the May sun.",
            "The first pale sprouts broke through the garden loam along the south fence today.",
            "Milo read two chapters aloud by the lamp before his eyelids finally gave out.",
            "Warm air drifted straight up from the valley this evening, carrying the scent of spruce resin."
        };

        static readonly string[] SummerMiloOpeners =
        {
            "The porch boards were still warm under my bare feet after supper.",
            "I counted twenty fireflies blinking near the bean rows before Dad called me inside.",
            "We left both cabin windows propped open with cedar wedges to catch the breeze.",
            "My shirt smells like creek water, pine needles, and sun-dried grass tonight.",
            "Cicadas were buzzing so loud in the pines I could barely hear the kettle.",
            "I rinsed dust off my boots in the rain barrel before writing in the notebook.",
            "Wild blackberries stained my thumb purple all afternoon and Mom just laughed.",
            "The sunset turned dark orange behind the lookout tower from the ridge smoke.",
            "A dragonfly landed right on my fishing pole down by the weir today.",
            "It didn't even get dark until almost nine o'clock tonight.",
            "Crickets are chirping right under the cabin sill while I finish this page.",
            "I drew the pickup truck in the margin with real road dust behind the tires."
        };

        static readonly string[] SummerDavidOpeners =
        {
            "Heat hung heavy over the timber yard until the sun finally cleared the west ridge.",
            "Dry dust rises off the pass road every time a breeze sweeps past the gate.",
            "I oiled the crosscut teeth on the porch step while the evening air cooled down.",
            "Seasoned pine stacks fast in July when you don't have to fight two feet of drift.",
            "We barely lit the stove tonight—just enough coals for the skillet and hot water.",
            "The creek is running low over its gravel bars, clear as glass and ice-cold.",
            "You can smell dry pitch and distant woodsmoke whenever the wind shifts west.",
            "Long summer daylight lets us get twice the carpentry done before twilight.",
            "I walked the palisade perimeter before dusk to clear dry needles away from the posts.",
            "The valley road below the pass looks like a pale chalk ribbon in this light.",
            "My shirt dried salt-white across the shoulders before noon, yet the work felt good.",
            "Every board we square up in July is one less draft to fight when snow returns."
        };

        static readonly string[] AutumnMiloOpeners =
        {
            "Yellow larch needles stuck to my boots all the way back from the creek.",
            "The porch smelled like roasted squash and apple smoke before sundown.",
            "I pressed three red maple leaves inside the back of the camp book tonight.",
            "My breath showed white outside the door even though there isn't snow yet.",
            "We saw a huge wedge of geese heading south right over the lookout roof.",
            "The evenings come down fast now; Dad lit the porch lantern before five.",
            "Frost drew fern patterns on the corner of my bunk window before breakfast.",
            "Every time we stack another row of wood, the clearing feels a little safer."
        };

        static readonly string[] AutumnDavidOpeners =
        {
            "Crisp air down off the summit today—the kind that tells you to check the woodpile twice.",
            "Banked the stove early and walked the palisade line while the birch trees glowed amber.",
            "Smokehouse draw was steady all afternoon; every rack of cured meat buys us peace in January.",
            "Days are drawing in fast now, and the high granite looks sharp against the twilight.",
            "Frost crunched under my heels at dawn—nothing like winter yet, just an honest warning.",
            "Every split round under the tarp feels different this fall than it did last November.",
            "Checked the cabin chinking and oiled the axe handle before turning in.",
            "A full year on this ridge changes how you look at a storm cloud on the west crest."
        };

        static readonly string[] AutumnClaraOpeners =
        {
            "The larder shelves are heavy with squash, dried beans, and cured trout tonight.",
            "Milo fell asleep in his wool socks while the stove ticked softly in the corner.",
            "Cold air crept under the porch door at dusk, smelling of wet leaves and cedar smoke.",
            "We jarred the last of the creek berries before the frost could touch them.",
            "I mended two pairs of heavy mittens by the lantern while David checked the cellar latch.",
            "The ridge turned copper and gold this week—hard to believe it was buried to the eaves once.",
            "First rime on the rain barrel this morning; we brewed extra tea to warm everyone's hands.",
            "Whatever we decide when the pass closes, we're not the frightened strangers who stumbled in here."
        };

        static readonly string[] SummerClaraOpeners =
        {
            "We ate supper out at the trestle table while the ridge stayed bright past eight.",
            "Garden squash and wild berries have finally replaced the winter salt pork.",
            "I hung wet cloths in the bunkhouse doorway so the evening breeze would cool the bunks.",
            "Milo fell asleep on top of his quilt with the brass compass beside his pillow.",
            "The smell of sun-warmed cedar and dry clover drifts straight through the open door.",
            "Even when the ridge haze hangs copper at dusk, the camp feels steady and strong.",
            "I checked the infirmary shelf by twilight—more bandages and clean water than we had all winter.",
            "The sound of crickets and rushing creek gravel has replaced the howl of the pass wind.",
            "We filled every water jug from the well before dark while the air was still sweet.",
            "Watching Milo run barefoot across dry grass makes those frozen weeks feel a lifetime ago.",
            "A thin drift of summer ash dusted the windowsill, reminding us not to take dry weather lightly.",
            "Lantern light isn't needed until nine now; we talk on the porch until the stars come out."
        };

        static readonly string[] MiloOpeners =
        {
            "Mom let me write in the camp notebook tonight.",
            "I counted fourteen icicles hanging off the porch roof before it got dark.",
            "My fingers are finally thawed enough to hold the pencil straight.",
            "The stove makes shadows like tall pine trees bending across the ceiling.",
            "Snow is piled clear up to the window ledge now, like a white brick wall.",
            "I drew a map of the clearing in the margin so I won't forget where the cabins stood.",
            "My mittens are steaming on the brick shelf next to Dad's gloves.",
            "A gray jay sat on the palisade post this afternoon and didn't even fly when I waved.",
            "The lantern smells like warm metal and old pine smoke.",
            "I pressed a penny against the frosted glass until it melted a little peephole outside.",
            "Everything outside looks blue once the sun drops behind the ridge.",
            "I can hear the wind whistling through the nail holes in the shutter."
        };

        public static JournalEntry WriteNight(GameState state, DayJournalContext ctx)
        {
            string author = PickAuthor(state, ctx.Day);
            string title = PickTitle(ctx);
            HashSet<string> used = CollectUsedSentences(state);
            string body;
            _activeState = state;
            try
            {
                body = BuildBody(state, ctx, author, used);
            }
            finally
            {
                _activeState = null;
            }
            return new JournalEntry
            {
                Day = ctx.Day,
                Act = StoryCatalog.ActForDay(ctx.Day),
                Author = author,
                Title = title,
                Body = body
            };
        }

        static HashSet<string> CollectUsedSentences(GameState state)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (state == null || state.Journal == null) return used;
            for (int i = 0; i < state.Journal.Count; i++)
            {
                string body = state.Journal[i].Body;
                if (string.IsNullOrEmpty(body)) continue;
                string[] parts = SplitSentences(body);
                for (int p = 0; p < parts.Length; p++)
                {
                    if (parts[p].Length > 0) used.Add(parts[p]);
                }
            }
            return used;
        }

        public static string[] SplitSentences(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();
            var list = new List<string>();
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if ((c == '.' || c == '!' || c == '?') && (i == text.Length - 1 || text[i + 1] == ' '))
                {
                    string s = text.Substring(start, i - start + 1).Trim();
                    if (s.Length > 0) list.Add(s);
                    start = i + 1;
                }
            }
            if (start < text.Length)
            {
                string tail = text.Substring(start).Trim();
                if (tail.Length > 0) list.Add(tail);
            }
            return list.ToArray();
        }

        [ThreadStatic]
        static GameState _activeState;

        static bool MentionsDeadCharacter(GameState state, string line)
        {
            if (state == null || string.IsNullOrEmpty(line)) return false;
            Survivor david = state.Find(1);
            Survivor clara = state.Find(2);
            Survivor milo = state.Find(3);
            if (david != null && !david.Alive && (ContainsWord(line, "David") || ContainsWord(line, "Dad"))) return true;
            if (clara != null && !clara.Alive && (ContainsWord(line, "Clara") || ContainsWord(line, "Mom"))) return true;
            if (milo != null && !milo.Alive && ContainsWord(line, "Milo")) return true;
            if (HasDeadName(state, "Elias") && ContainsWord(line, "Elias")) return true;
            if (HasDeadName(state, "Nora") && ContainsWord(line, "Nora")) return true;
            return false;
        }

        static bool HasDeadName(GameState state, string prefix)
        {
            if (state == null || state.Survivors == null) return false;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!s.Alive && s.Name != null && s.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        static bool ContainsWord(string text, string word)
        {
            int idx = text.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            while (idx >= 0)
            {
                bool leftOk = idx == 0 || !char.IsLetter(text[idx - 1]);
                int end = idx + word.Length;
                bool rightOk = end >= text.Length || !char.IsLetter(text[end]);
                if (leftOk && rightOk) return true;
                idx = text.IndexOf(word, idx + 1, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }

        static string TryPickUnused(string[] pool, int seed, HashSet<string> used)
        {
            if (pool == null || pool.Length == 0) return null;
            int start = Math.Abs(seed) % pool.Length;
            for (int i = 0; i < pool.Length; i++)
            {
                string candidate = pool[(start + i) % pool.Length];
                if (MentionsDeadCharacter(_activeState, candidate)) continue;
                if (!ContainsAnyUsedSentence(candidate, used))
                {
                    MarkUsed(candidate, used);
                    return candidate;
                }
            }
            return null;
        }

        static string PickUnused(string[] pool, int seed, HashSet<string> used)
        {
            if (pool == null || pool.Length == 0) return "";
            string picked = TryPickUnused(pool, seed, used);
            if (picked != null) return picked;
            int start = Math.Abs(seed) % pool.Length;
            for (int i = 0; i < pool.Length; i++)
            {
                string c = pool[(start + i) % pool.Length];
                if (!MentionsDeadCharacter(_activeState, c))
                {
                    MarkUsed(c, used);
                    return c;
                }
            }
            return "The stove is banked and the pass is quiet for the night.";
        }

        static bool ContainsAnyUsedSentence(string candidate, HashSet<string> used)
        {
            string[] parts = SplitSentences(candidate);
            for (int i = 0; i < parts.Length; i++)
            {
                if (used.Contains(parts[i])) return true;
            }
            return false;
        }

        static void MarkUsed(string text, HashSet<string> used)
        {
            string[] parts = SplitSentences(text);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0) used.Add(parts[i]);
            }
        }

        static string PickAuthor(GameState state, int day)
        {
            Survivor david = state.Find(1);
            Survivor clara = state.Find(2);
            Survivor milo = state.Find(3);
            bool davidAlive = david != null && david.Alive;
            bool claraAlive = clara != null && clara.Alive;
            bool miloAlive = milo != null && milo.Alive;

            int slot = day % 3;
            if (slot == 0 && miloAlive) return "Milo";
            if (slot == 2 && davidAlive) return "David";
            if (claraAlive) return "Clara";
            if (davidAlive) return "David";
            if (miloAlive) return "Milo";
            if (state != null && state.Survivors != null)
            {
                for (int i = 0; i < state.Survivors.Count; i++)
                {
                    if (state.Survivors[i].Alive && !string.IsNullOrWhiteSpace(state.Survivors[i].Name))
                    {
                        string n = state.Survivors[i].Name;
                        int sp = n.IndexOf(' ');
                        return sp > 0 ? n.Substring(0, sp) : n;
                    }
                }
            }
            return "Camp";
        }

        static string PickTitle(DayJournalContext ctx)
        {
            if (!string.IsNullOrEmpty(ctx.DiedName)) return "Night " + ctx.Day + " — " + FirstName(ctx.DiedName);
            if (!string.IsNullOrEmpty(ctx.StoryTitle)) return "Night " + ctx.Day + " — " + ctx.StoryTitle;
            if (ctx.HadStorm) return "Night " + ctx.Day + " — The Storm";
            if (ctx.Froze) return "Night " + ctx.Day + " — Hard Freeze";
            if (ctx.UnfedCount > 0) return "Night " + ctx.Day + " — Thin Supper";
            if (!string.IsNullOrEmpty(ctx.RecoveredName)) return "Night " + ctx.Day + " — Fever Broken";
            if (ctx.SickCount > 0 && !string.IsNullOrEmpty(ctx.FirstSickName)) return "Night " + ctx.Day + " — Watch by the Cot";
            if (ctx.ColdNight) return "Night " + ctx.Day + " — Frost on the Walls";
            if (ctx.Day == 1) return "Night 1 — First Fire";
            if (ctx.Day == Rules.WinterDays) return "Night " + ctx.Day + " — Last Night on the Pass";
            return "Night " + ctx.Day + " — Holding the Hearth";
        }

        static string BuildBody(GameState state, DayJournalContext ctx, string author, HashSet<string> used)
        {
            var sb = new StringBuilder();
            int pick = Math.Abs(state.Seed * 31 + ctx.Day * 17);

            // 1. Opening line in author's distinct voice (Spring, Summer & Autumn use fresh seasonal openers)
            string[] openers = ctx.Day >= SeasonCalendar.AutumnStartDay
                ? (author == "Milo" ? AutumnMiloOpeners : (author == "David" ? AutumnDavidOpeners : AutumnClaraOpeners))
                : ctx.Day >= SeasonCalendar.SummerStartDay
                ? (author == "Milo" ? SummerMiloOpeners : (author == "David" ? SummerDavidOpeners : SummerClaraOpeners))
                : (ctx.Day > Rules.WinterDays
                    ? (author == "Milo" ? SpringMiloOpeners : (author == "David" ? SpringDavidOpeners : SpringClaraOpeners))
                    : (author == "Milo" ? MiloOpeners : (author == "David" ? DavidOpeners : ClaraOpeners)));
            sb.Append(PickUnused(openers, pick, used));

            // 2. Main beat of the day (emotional & sensory, zero stat dumps)
            sb.Append(' ');
            sb.Append(BuildMiddle(state, ctx, author, pick + 5, used));

            // 3. Closing reflection tied to countdown, joiners, scarcity, or morale/bond
            sb.Append(' ');
            sb.Append(BuildClosing(state, ctx, author, pick + 13, used));

            // 4. Later nights remember anyone who has been buried by the fence.
            if (string.IsNullOrEmpty(ctx.DiedName))
            {
                string memory = FarewellCatalog.RemembranceLine(state, ctx.Day, author);
                if (!string.IsNullOrEmpty(memory))
                {
                    sb.Append(' ');
                    sb.Append(memory);
                }
            }

            return sb.ToString();
        }

        static string BuildMiddle(GameState state, DayJournalContext ctx, string author, int pick, HashSet<string> used)
        {
            if (!string.IsNullOrEmpty(ctx.DiedName))
            {
                string who = FirstName(ctx.DiedName);
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        "We lost " + who + " before morning, and nobody could finish breakfast.",
                        who + " didn't wake up when the fire came back, and Mom wouldn't let me look past the curtain."
                    }
                    : author == "David"
                        ? new[]
                        {
                            "We lost " + who + " to the pass before daylight, and the cabin feels too wide for the rest of us.",
                            "Wrapped " + who + " in canvas beside the north pines; my hands wouldn't stop shaking on the shovel."
                        }
                        : new[]
                        {
                            "We lost " + who + " before dawn, and the silence left behind is heavier than the snow.",
                            "I sat with " + who + " until the breathing stopped, wishing a stethoscope could bargain with the cold."
                        };
                string mourn = lines[Math.Abs(pick) % lines.Length];
                MarkUsed(mourn, used);
                return mourn;
            }

            if (!string.IsNullOrEmpty(ctx.StoryOutcome))
            {
                string outcome = PersonalizeStoryOutcome(ctx.StoryOutcome.Trim(), author);
                MarkUsed(outcome, used);
                return outcome;
            }

            if (ctx.HadStorm)
            {
                if (ctx.Day > Rules.WinterDays)
                {
                    string[] rainLines = ctx.StormSheltered
                        ? new[]
                        {
                            "We waited out the spring downpour indoors while rain drummed steadily on the cedar shakes.",
                            "Sheets of cold April rain swept the clearing while we kept dry beside the stove.",
                            "The squall turned the yard into dark mud, so we stayed under cover and mended gear.",
                            "Rain rattled the shutters all afternoon while runoff raced down the drainage trench."
                        }
                        : new[]
                        {
                            "We worked right through the cold spring squall, soaked to the collar in mud and rain.",
                            "Slick clay and driving rain slowed every trip across the yard until dusk.",
                            "Heavy spring rain chilled our hands through wet gloves, though the chores got done.",
                            "Gusts of sleet and rain whipped across the pass while we hauled supplies inside.",
                            "Cold rain ran down our collars while we kept the yard chores moving through the mud.",
                            "We slogged back and forth in wet boots through the squall until the wood stack was covered.",
                            "Gray clouds sat low on the pines all afternoon, soaking everyone who stepped past the porch.",
                            "Wind-driven rain turned the paths to soup, yet nobody quit before the day's work was done."
                        };
                    return PickUnused(rainLines, pick + ctx.Day, used);
                }
                string[] lines = ctx.StormSheltered
                    ? (author == "Milo"
                        ? new[]
                        {
                            "The blizzard rattled the shutters all afternoon while we stayed inside feeding the stove.",
                            "Snow blew sideways past the window so thick you couldn't even see the palisade."
                        }
                        : new[]
                        {
                            "We bolted the shutters and burned dry pine through the worst of the whiteout.",
                            "The gale leaned against the timber walls all afternoon while we kept the stove roaring."
                        })
                    : (author == "Milo"
                        ? new[]
                        {
                            "The wind tore across the clearing and stung our faces like flying gravel.",
                            "Going outside in the blizzard felt like wading upstream through freezing snow."
                        }
                        : new[]
                        {
                            "We worked through the blizzard anyway, heads bowed against the drift until our coats froze stiff.",
                            "Every trip across the yard in that gale took twice the breath and half the heat out of us."
                        });
                return PickUnused(lines, pick, used);
            }

            if (ctx.Froze)
            {
                if (ctx.Day > Rules.WinterDays)
                {
                    string[] chillLines = new[]
                    {
                        "The stove went out in the spring rain and damp chill soaked straight through the blankets.",
                        "Without dry wood for the grate, the bunkroom stayed clammy and cold until sunrise.",
                        "A wet April chill crept under the floorboards once the coals died down.",
                        "We slept in our coats as spring dampness settled into every corner of the cabin.",
                        "The unlit stove left the cabin smelling of wet ash and cold rain all night.",
                        "Cold runoff air slipped through the chinking while we huddled under extra quilts."
                    };
                    return PickUnused(chillLines, pick + ctx.Day, used);
                }
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        "The stove went all the way down to grey ash, and we had to huddle under every coat we own.",
                        "Ice formed on the inside of the water bucket before Mom could coax a spark back."
                    }
                    : new[]
                    {
                        "The hearth died to grey ash before midnight and the cold walked straight through the blankets.",
                        "We woke shivering to a black stove and frost glistening on the cabin nailheads."
                    };
                return PickUnused(lines, pick, used);
            }

            if (ctx.UnfedCount == 0 && ctx.Rations == RationLevel.Meager)
            {
                bool miloAlive = HasLivingName(state, "Milo");
                bool dadAlive = HasLivingName(state, "David");
                string[] rLines = author == "Milo"
                    ? (dadAlive
                        ? new[]
                        {
                            "My soup bowl only covered the bottom tonight, and I tried not to stare at the pot while Dad slid me his crust.",
                            "Everyone got a half-cup of thin broth on meager rations; my stomach kept talking after the lantern went out."
                        }
                        : new[]
                        {
                            "Everyone got a half-cup of thin broth on meager rations; my stomach kept talking after the lantern went out.",
                            "My soup bowl barely covered the tin bottom tonight, so I drank hot snow water until I fell asleep."
                        })
                    : author == "David"
                        ? (miloAlive
                            ? new[]
                            {
                                "Put the camp on meager rations tonight to stretch the shelf. Watching Milo scrape a thin bowl is worse than the cold.",
                                "Watered the stew down to stretch another day out of the pantry; nobody complained aloud, which somehow felt heavier."
                            }
                            : new[]
                            {
                                "Watered the stew down to stretch another day out of the pantry; nobody complained aloud, which somehow felt heavier.",
                                "Put the camp on meager rations tonight to guard the last shelf; every spoonful tasted mostly of melted snow."
                            })
                        : (miloAlive
                            ? new[]
                            {
                                "We cut down to meager rations tonight—thin broth and a split biscuit, and Milo went to his bunk too quiet.",
                                "Stretching the larder on meager bowls buys us time on paper, though I can see the cost around Milo's eyes."
                            }
                            : new[]
                            {
                                "We cut down to meager rations tonight—thin broth and a split biscuit, buying another day at a sharp cost.",
                                "Stretching the larder on meager bowls keeps the ledger alive, though everyone turned in hollow and quiet."
                            });
                return PickUnused(rLines, pick, used);
            }

            if (ctx.UnfedCount == 0 && ctx.Rations == RationLevel.Short)
            {
                bool momAlive = HasLivingName(state, "Clara");
                string[] sLines = author == "Milo"
                    ? (momAlive
                        ? new[]
                        {
                            "Supper was on short rations tonight, so we ate slow and drank extra pine tea to fill the corners.",
                            "Mom ladled short bowls to save the tins for later, and nobody asked for seconds."
                        }
                        : new[]
                        {
                            "Supper was on short rations tonight, so we ate slow and drank extra pine tea to fill the corners.",
                            "We ladled short bowls to save the tins for later, and nobody asked for seconds."
                        })
                    : author == "David"
                        ? new[]
                        {
                            "Kept supper on short rations to guard the pantry margin—enough to quiet the stomach, not enough to forget winter.",
                            "Short bowls around the table tonight; the extra tin stays on the shelf for when the drifts get worse."
                        }
                        : new[]
                        {
                            "We held supper to short rations tonight, saving a tin back against the deeper freeze ahead.",
                            "Smaller spoons at the table tonight—everyone kept their chin up, though the quiet lasted longer after dishes."
                        };
                return PickUnused(sLines, pick, used);
            }

            if (ctx.UnfedCount > 0)
            {
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        "There wasn't enough soup to go around, and Mom said she wasn't hungry—which is what she says when the pot is light.",
                        "We split the last crackers and drank hot snow water so our stomachs would stop growling."
                    }
                    : author == "David"
                        ? new[]
                        {
                            "The pot came up short at supper, so I passed my ladle across the table and chewed pine tea instead.",
                            "Not enough in the smokehouse for a full meal tonight; we stretched the broth and turned in early."
                        }
                        : new[]
                        {
                            "Supper came up thin tonight—we thinned the broth with melted snow and sent everyone to bed warm if not full.",
                            "We measured out smaller spoons at dusk and pretended the bread wasn't already gone."
                        };
                return PickUnused(lines, pick, used);
            }

            if (!string.IsNullOrEmpty(ctx.RecoveredName))
            {
                string who = FirstName(ctx.RecoveredName);
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        who + "'s fever finally broke before morning, and everyone breathed easier at breakfast.",
                        who + " sat up and asked for warm tea today, which felt like the best news all week."
                    }
                    : new[]
                    {
                        who + "'s fever finally broke before dawn—cool forehead, steady pulse, the first real relief we've had.",
                        who + " came out from under the wet cloth this morning with color back in their cheeks."
                    };
                return PickUnused(lines, pick, used);
            }

            if (ctx.MiloOverworked)
            {
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        "My shoulders ache from hauling timber all afternoon, though I tried not to let Dad see me wince.",
                        "I worked as hard as the grown-ups today, even if my knees felt like wet string by dusk."
                    }
                    : author == "David"
                        ? new[]
                        {
                            "I pushed Milo too hard on the chores today; saw him rubbing his shoulders by the stove and hated myself for it.",
                            "Milo dragged himself in at sundown worn thin—he needs a full day off his feet tomorrow."
                        }
                        : new[]
                        {
                            "Milo's hands were trembling when he set his mittens down; he's eleven, not a lumberjack, and he needs rest.",
                            "Made Milo sit by the hearth after dark with a warm cloth on his arms—we can't spend him like cordwood."
                        };
                return PickUnused(lines, pick, used);
            }

            if (ctx.SickCount > 0 && !string.IsNullOrEmpty(ctx.FirstSickName))
            {
                string sickWho = FirstName(ctx.FirstSickName);
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        sickWho + " stayed under the quilt coughing while the rest of us tiptoed around the cabin.",
                        "Mom kept checking " + sickWho + "'s forehead with the back of her hand all afternoon."
                    }
                    : new[]
                    {
                        sickWho + " is fighting a wet cough in the sick tent; I kept the broth hot and the blankets dry.",
                        sickWho + " ran a stubborn low fever after dusk; we piled extra wool quilts over the cot.",
                        sickWho + " spent the evening hoarse and shivering beside the stove while we steeped pine tea.",
                        "Checked on " + sickWho + " every couple of hours while the rest of the camp pulled double shifts."
                    };
                return PickUnused(lines, pick, used);
            }

            // Contextual work descriptions naming actual people and jobs (use first-person "I" when the author did the job)
            string woodRaw = ctx.WoodWorkers.Count > 0 ? FirstName(ctx.WoodWorkers[0]) : "";
            string foodRaw = ctx.FoodWorkers.Count > 0 ? FirstName(ctx.FoodWorkers[0]) : "";
            string scoutRaw = ctx.ScoutWorkers.Count > 0 ? FirstName(ctx.ScoutWorkers[0]) : "";
            string heatRaw = ctx.HeatWorkers.Count > 0 ? FirstName(ctx.HeatWorkers[0]) : "";
            string woodLead = SubjectOrSelf(woodRaw, author);
            string foodLead = SubjectOrSelf(foodRaw, author);
            string scoutLead = SubjectOrSelf(scoutRaw, author);
            string heatLead = SubjectOrSelf(heatRaw, author);
            string woodObj = ObjectOrSelf(woodRaw, author, "us");
            string foodObj = ObjectOrSelf(foodRaw, author, "us");
            string woodPoss = PossessiveOrSelf(woodRaw, author);

            if (!string.IsNullOrEmpty(ctx.ExpeditionDiscovery) && !string.IsNullOrEmpty(ctx.ExpeditionSiteName) && scoutLead.Length > 0)
            {
                string place = ctx.ExpeditionSiteName;
                string[] dLines = author == "Milo"
                    ? new[]
                    {
                        scoutLead + " hiked all the way to the " + place + " and came back with a real find before dusk.",
                        "When " + scoutLead + " unlatched the pack from the " + place + ", everyone crowded around the table."
                    }
                    : new[]
                    {
                        scoutLead + " pushed out to the " + place + " and came back with something that changes our odds.",
                        "The trip to the " + place + " paid off—what " + scoutLead + " brought back lifted the whole cabin."
                    };
                return PickUnused(dLines, pick, used);
            }

            Season curSeason = SeasonCalendar.SeasonForDay(ctx.Day);

            if (ctx.ScoutFoundSupplies && scoutLead.Length > 0)
            {
                string place = string.IsNullOrEmpty(ctx.ExpeditionSiteName) ? "the ridge" : "the " + ctx.ExpeditionSiteName;
                string[] lines = curSeason == Season.Winter
                    ? (author == "Milo"
                        ? new[]
                        {
                            scoutLead + " came back from " + place + " with a full pack and snow caked up to the knees.",
                            scoutLead + " spotted a sheltered cache out past the lookout and hauled it home before dark."
                        }
                        : new[]
                        {
                            scoutLead + " worked the upper ridge and brought back extra stores before the light gave out.",
                            scoutLead + " returned from the tree line grinning through frostbite cream with salvage strapped to the pack."
                        })
                    : (author == "Milo"
                        ? new[]
                        {
                            scoutLead + " came back from " + place + " with a full pack and boots dusted from the trail.",
                            scoutLead + " spotted a sheltered cache out past the lookout and hauled it home before dark."
                        }
                        : new[]
                        {
                            scoutLead + " worked the upper ridge and brought back extra stores before the light gave out.",
                            scoutLead + " returned from the tree line sun-weathered and steady with salvage strapped to the pack."
                        });
                return PickUnused(lines, pick, used);
            }

            if (ctx.WoodGathered > 0 && ctx.FoodGathered > 0)
            {
                string wWho = woodLead.Length > 0 ? woodLead : "we";
                string fWho = foodLead.Length > 0 ? foodLead : "we";
                string[] lines;
                if (curSeason == Season.Spring)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            wWho + " hauled wet windfall from the mud trail while " + fWho + " gathered wild greens by the thawed creek.",
                            "The axe rang out in the damp pines while " + fWho + " brought back a basket from the creek bend.",
                            wWho + " stacked fresh splits to dry under the eaves and " + fWho + " kept the supper pot full."
                        }
                        : new[]
                        {
                            wWho + " cleared winter deadfall off the thawed slope while " + fWho + " worked the creek bank for ramps and roots.",
                            "Between " + woodObj + " in the wet timber and " + foodObj + " along the open creek, we earned a warm supper.",
                            wWho + " brought in fresh birch for the stove while " + fWho + " filled the canvas sack before dusk.",
                            "Good honest spring work between the timberline and the creek—dry wood under the porch, fresh greens in the pot."
                        };
                }
                else if (curSeason == Season.Summer)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            wWho + " stacked sun-seasoned cedar in the yard while " + fWho + " came back with berries and trout from the creek.",
                            "The maul rang out in the dry timber all morning while " + fWho + " filled the basket along the shady bend.",
                            wWho + " hauled dry splits into the yard and " + fWho + " brought in enough for a proper summer supper."
                        }
                        : new[]
                        {
                            wWho + " felled standing deadfall on the west ridge while " + fWho + " worked the creek pools and berry thickets.",
                            "Between " + woodObj + " in the sunlit pines and " + foodObj + " down by the water, we put away real stores before dusk.",
                            wWho + " stacked seasoned timber for autumn while " + fWho + " kept the larder growing through the heat.",
                            "Long, dusty work between the timber yard and the creek—planks drying straight and supper on the skillet."
                        };
                }
                else if (curSeason == Season.Autumn)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            wWho + " stacked winter cordwood along the cabin wall while " + fWho + " brought in roots and late berries.",
                            "Yellow birch leaves drifted over the stump while " + wWho + " split pine and " + fWho + " worked the creek bend.",
                            wWho + " hauled dry heartwood into the yard and " + fWho + " kept the autumn larder climbing."
                        }
                        : new[]
                        {
                            wWho + " built up the winter woodpile along the west fence while " + fWho + " combed the clearing and ridge for late food.",
                            "Between " + woodObj + " splitting cordwood and " + foodObj + " gathering autumn stores, every hour counted before frost.",
                            wWho + " stacked dry oak and birch under the eaves while " + fWho + " brought in enough to pack away for winter.",
                            "Crisp autumn air made the work fly—cordwood stacked shoulder-high and another pot simmering on the stove."
                        };
                }
                else
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            wWho + " stacked fresh pine by the wall while " + fWho + " worked the frozen berry slopes until dusk.",
                            "The axe rang out in the timber all morning while " + fWho + " brought back a basket from the creek bed.",
                            wWho + " hauled dry splits into the yard and " + fWho + " kept the smokehouse shelves from going bare.",
                            "We smelled fresh pitch from " + woodPoss + " woodpile and pine-needle tea simmering on the stove."
                        }
                        : author == "David"
                            ? new[]
                            {
                                wWho + " felled deadfall along the west slope while " + fWho + " combed the brush for anything edible.",
                                "Kept the axe moving on the timberline while " + fWho + " worked the snow-crusted brambles before dark.",
                                wWho + " brought in solid heartwood for the stove and " + fWho + " filled the pot for another night.",
                                "Good honest work between the pines and the creek—wood stacked high enough to breathe, supper on the coals."
                            }
                            : new[]
                            {
                                wWho + " hauled split pine back to the porch while " + fWho + " gathered frozen rosehips and roots down the slope.",
                                "Between " + woodObj + " in the timber and " + foodObj + " along the ridge brush, we earned our supper before dusk.",
                                wWho + " kept the woodpile honest today while " + fWho + " brought enough back to keep the soup pot thick.",
                                "Everyone came in red-cheeked at twilight—fresh cordwood under the eaves and a warm pot on the grate."
                            };
                }
                return PickUnused(lines, pick, used);
            }

            if (ctx.WoodGathered > 0)
            {
                string wWho = woodLead.Length > 0 ? woodLead : "We";
                string[] lines;
                if (curSeason == Season.Winter)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            wWho + " spent the whole afternoon splitting pine logs until the snow around the stump turned yellow with chips.",
                            "You could hear " + woodPoss + " axe echoing off the ridge all day long.",
                            wWho + " dragged two fallen spruce limbs back through the gate and stacked them neat by the porch.",
                            "Fresh pine resin stuck to " + woodPoss + " mittens after a full shift in the west timber."
                        }
                        : new[]
                        {
                            wWho + " worked the deadfall until dusk, stacking dry splits under the cabin eaves for the cold ahead.",
                            wWho + " hauled timber from the west pines all afternoon so the stove won't starve tonight.",
                            wWho + " cleared a downed larch along the fence line and split enough heartwood to carry us through the cold.",
                            wWho + " kept the maul ringing in the pines until sunset, building the woodpile back up to shoulder height.",
                            "A long shift in the timber for " + woodObj + ", but the stack under the tarp finally looks solid again."
                        };
                }
                else
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            wWho + " spent the afternoon splitting pine logs until the dirt around the stump was bright with woodchips.",
                            "You could hear " + woodPoss + " axe echoing across the clearing all afternoon.",
                            wWho + " dragged two fallen spruce limbs back through the gate and stacked them neat to season."
                        }
                        : new[]
                        {
                            wWho + " worked the timberline until dusk, stacking fresh splits to season under the eaves.",
                            wWho + " hauled solid deadfall from the west pines all afternoon to build up our reserves.",
                            wWho + " cleared a downed larch along the ridge road and split enough heartwood to keep the yard stocked.",
                            "A long shift in the timber for " + woodObj + ", and the stack beside the cabin finally looks solid."
                        };
                }
                return PickUnused(lines, pick, used);
            }

            if (ctx.FoodGathered > 0)
            {
                string fWho = foodLead.Length > 0 ? foodLead : "We";
                string[] lines;
                if (curSeason == Season.Spring)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            fWho + " followed the thawed creek bend and came back with a basket of wild ramps and trout.",
                            "Mud up to the ankles, yet " + fWho + " still hauled home a full canvas sack from the south bank.",
                            fWho + " checked the brush lines after the rain and brought back enough for a hot stew."
                        }
                        : new[]
                        {
                            fWho + " worked the muddy creek flats until dusk, gathering wild greens and checking the lines.",
                            fWho + " combed the thawed south slope all afternoon and kept the supper pot full.",
                            fWho + " brought back fresh creek catch and spring roots before the evening chill settled in.",
                            "Muddy boots and wet cuffs for " + foodObj + ", but the canvas pack came home heavy enough to matter."
                        };
                }
                else if (curSeason == Season.Summer)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            fWho + " worked the shady creek pools and came back with a basket of trout and wild berries.",
                            "We followed the berry thickets past the lower bend while " + fWho + " filled the canvas sack.",
                            fWho + " stayed out by the cool gravel bars until sundown and brought home a real summer supper."
                        }
                        : new[]
                        {
                            fWho + " worked the creek pools and sunlit berry slopes until dusk to keep the larder ahead.",
                            fWho + " combed the shaded hollows all afternoon and brought back enough for a proper meal.",
                            fWho + " checked the lines along the alder bend and returned with a full pack before twilight.",
                            "Dusty boots and sunburned wrists for " + foodObj + ", but the canvas pack came home heavy enough to matter."
                        };
                }
                else if (curSeason == Season.Autumn)
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            fWho + " worked the golden creek bank and came back with a heavy basket for the winter larder.",
                            "We followed deer sign along the ridge edge while " + fWho + " filled the canvas sack with late roots and nuts.",
                            fWho + " combed the orchard trail before dusk and hauled back enough to put away for November."
                        }
                        : new[]
                        {
                            fWho + " worked the crisp autumn hollows until twilight, gathering every late root and berry left on the ridge.",
                            fWho + " checked the snare line through the yellow birches and brought back supper before dark.",
                            fWho + " combed the creek bends and high brush all afternoon to pad our winter stores.",
                            "Chilled fingers and heavy boots for " + foodObj + ", yet the pack came home full enough to matter."
                        };
                }
                else
                {
                    lines = author == "Milo"
                        ? new[]
                        {
                            fWho + " dug through the snow crust along the creek and came back with a full basket.",
                            "We followed rabbit tracks past the berry bushes while " + fWho + " filled the canvas sack.",
                            fWho + " found frozen rosehips and dry pine nuts along the south ridge before the shadows got long.",
                            "The larder smells better tonight after " + fWho + " spent all afternoon working the creek bends."
                        }
                        : new[]
                        {
                            fWho + " combed the frozen brambles and creek bank until twilight to keep the pantry ahead of hunger.",
                            fWho + " worked the lee side of the slope all afternoon and brought back enough for a proper stew.",
                            fWho + " checked the snare line along the alder thicket and came back with supper before dark.",
                            fWho + " scraped through the crusted drifts below the ridge and kept the soup pot honest for another night.",
                            "Cold hands and wet cuffs for " + foodObj + ", but the canvas pack came home heavy enough to matter."
                        };
                }
                return PickUnused(lines, pick, used);
            }

            if (heatLead.Length > 0)
            {
                string[] lines = author == "Milo"
                    ? new[]
                    {
                        heatLead + " kept the fire crackling high while we dried our socks on the hearth stones.",
                        "Nobody went far from the cabins today; " + heatLead + " tended the coals and kept the cabin warm."
                    }
                    : new[]
                    {
                        heatLead + " nursed the hearth all day, drying wet wool and keeping the chill off the bunkroom.",
                        "We stayed close to the stove while " + heatLead + " fed the coals and let sore backs mend."
                    };
                return PickUnused(lines, pick, used);
            }

            string[] quietLines = curSeason == Season.Winter
                ? (author == "Milo"
                    ? new[]
                    {
                        "We stayed inside most of the day mending mittens and listening to the wind in the chimney.",
                        "A slow, quiet afternoon by the fire—nobody even had to shovel the porch step."
                    }
                    : new[]
                    {
                        "A quiet day spent tending the coals, patching torn cuffs, and catching our breath.",
                        "We took the afternoon slow inside the walls and let the camp recover its strength."
                    })
                : (author == "Milo"
                    ? new[]
                    {
                        "We took a quiet afternoon on the porch mending packs and listening to the wind in the pines.",
                        "A slow, steady day around the clearing—just sharpening tools and letting sore feet rest."
                    }
                    : new[]
                    {
                        "A quiet day spent mending gear, sorting stores, and catching our breath.",
                        "We took the afternoon slow around the yard and let the camp recover its strength."
                    });
            return PickUnused(quietLines, pick, used);
        }

        static string BuildClosing(GameState state, DayJournalContext ctx, string author, int pick, HashSet<string> used)
        {
            int left = Math.Max(0, Rules.WinterDays - ctx.Day);
            int avgMorale = state.AverageMorale();
            bool hasElias = HasLivingName(state, "Elias");
            bool hasNora = HasLivingName(state, "Nora");

            if (ctx.Day == Rules.WinterDays)
            {
                string[] finalLines = author == "Milo"
                    ? new[] { "Twenty nights done. If the county plow is really on the high road, I'm going to be the first one to hear it." }
                    : new[] { "Twenty nights behind us. If the county plow broke through the switchbacks, we'll hear diesel at first light." };
                return PickUnused(finalLines, pick, used);
            }
            if (ctx.Day >= SeasonCalendar.AutumnStartDay)
            {
                string[] autumnLines =
                {
                    "Gold birch leaves drift across the clearing all afternoon, reminding us how fast November climbs the pass.",
                    "Crisp air sits sharp in the lungs at dusk; woodsmoke smells sweeter once the frost starts coming back.",
                    "Every cord we stack and every jar we seal now is one less night we have to fear when the road closes.",
                    "Geese crossed high over Ironwood Peak before sunset, flying straight down-valley ahead of the cold.",
                    "The sun drops behind the west ridge an hour earlier every week now, and we light the lantern before supper.",
                    "Frost silvered the palisade rails at dawn, though the noon sun still warmed the south cabin wall.",
                    "We checked every window latch and roof shingle before dark—this time the mountain won't catch us flat-footed.",
                    "Dry pine needles crunch underfoot in the timber yard while the stove ticks warm behind the bunkhouse door.",
                    "Autumn up here is short and honest: work hard while the pass stays open, and winter treats you fair.",
                    "The creek runs clear and bitter cold over dark stones, shrinking back toward its winter channel.",
                    "After supper we counted stores by lantern light and felt steadier than we ever did last January.",
                    "A low bank of slate clouds rolled along the summit ridge at twilight, smelling faintly of early snow.",
                    "Red maple leaves collect along the porch steps faster than anyone bothers to sweep them clear.",
                    "Down below the switchbacks, the valley lights twinkle clear through the cold October dark.",
                    "The woodpile leans shoulder-high against the bunkhouse wall, smelling of seasoned cedar and pitch.",
                    "Everyone moves with quiet purpose now—we know what Ironwood Pass costs, and we know what it gives back.",
                    "Harlan's tire tracks in the gravel remind us the county gate closes soon, one way or another.",
                    "First frost turns the clearing brittle before sunrise, and hot coffee around the stove tastes better than ever.",
                    "We have lasted nearly a full turn of the calendar on this ridge, and the cabins finally feel like ours.",
                    "Night air bites clean through wool shirts now, yet the hearth answers back with steady orange light."
                };
                return PickUnused(autumnLines, pick + ctx.Day, used);
            }
            if (ctx.Day >= SeasonCalendar.SummerStartDay)
            {
                string[] summerLines =
                {
                    "Long June light makes the whole clearing feel twice as wide as it did under snow.",
                    "Dry heat has its own stubborn weight, yet I'll trade a blizzard for shade and creek water any day.",
                    "The clearing along the south fence is green and buzzing—worth every blister from spring.",
                    "Dust settles slow on the pass road at twilight while the pines cool down around us.",
                    "Creek trout and wild berries make supper feel like a real mountain summer instead of survival rations.",
                    "We keep the water barrels topped off before dusk—up on this ridge, dry weather turns fast.",
                    "A copper tint along the west crest reminds us to watch the wind and keep brush clear of the fence.",
                    "Everyone sleeps easier with the shutters hooked wide and crickets loud in the clover.",
                    "The timber yard smells of warm resin and fresh cedar shavings stacked straight for autumn.",
                    "Hikers and valley pickups mean Ironwood Pass isn't cut off from the world anymore.",
                    "Milo's shoulders have browned in the July sun; he knows every bend of the creek by heart now.",
                    "Even on the hottest afternoon, the gravel pools below the creek bend stay cold enough to numb your toes.",
                    "Dry lightning on a far ridge is a quieter threat than frost, yet it keeps us sharp.",
                    "Every jar we pack and every plank we season brings us closer to a real homestead.",
                    "The smell of woodsmoke in summer means cooking fire—and a watchful eye on the ridge.",
                    "We sat on the porch rail watching bats dip over the clearing until the stars filled in.",
                    "Cool mountain air drops off the peaks after nine, washing the afternoon glare right out of the cabins.",
                    "With the road open below the gate, staying here feels like a decision we made with open eyes.",
                    "Ash on the porch rail makes you grateful for a full cistern and neighbors who look out for one another.",
                    "The timber bench gets more use every week; steady hands turn hard days into good ones.",
                    "Warm wind through the lookout slats sounds nothing like January's gale, and nobody misses the ice.",
                    "Fresh turnips and skillet bread around the trestle table beat any tin we pried open in winter.",
                    "A sudden summer shower cleans the dust off the cedar shakes and leaves the whole pass smelling green.",
                    "Yellow leaves are already hinting at the edges of the birches—summer never stays long at this elevation.",
                    "We talk about autumn without dread now; we have roofs, tools, and a yard that knows our boots.",
                    "August twilight stretches quiet across the palisade while the camp settles in for the night.",
                    "Whatever the second winter brings, it won't find us stranded in the dark like the first one did.",
                    "Summer has tested our backs with heat and smoke, and Ironwood Camp is still standing strong."
                };
                return PickUnused(summerLines, pick + ctx.Day, used);
            }

            if (ctx.Day > Rules.WinterDays)
            {
                string[] springLines = author == "Milo"
                    ? new[]
                    {
                        "Water is dripping off the eaves all night now, and the creek sounds loud in the dark.",
                        "My boots are caked with mud by the stove, which is way better than snowdrifts.",
                        "I saw green tips pushing up by the fence today—spring is actually winning.",
                        "The pass road looks dark and muddy from the porch, not white anymore.",
                        "Birds woke us up before the sun did, and nobody had to wear mittens at breakfast.",
                        "Dad let me check the runoff trench with a lantern before we turned in.",
                        "Even the pines smell different after rain—like summer camp instead of a freezer.",
                        "We left the stove damper half shut tonight and the bunkroom still stayed cozy.",
                        "I found a flat skipping stone down by the bridge and put it on my bunk shelf.",
                        "The clearing looks bigger now that the snowbanks are shrinking back into the woods.",
                        "Mom hung damp wool socks over the rail and promised fresh greens with supper tomorrow.",
                        "If we fix up this place right, I think it could really feel like ours.",
                        "Stars came out bright after the rain shower, and the air smelled clean and wet.",
                        "Hard to believe we used to count every stick of birch like gold—still careful, just not scared.",
                        "Fifteen spring days in the pass and the yard is turning green around the cabins."
                    }
                    : new[]
                    {
                        "Snowmelt runs steadily under the porch boards; the pass is finally letting go of winter.",
                        "Mud is everywhere, yet every patch of bare earth feels like a small reprieve.",
                        "The stove burns easy tonight on a fraction of winter's timber, leaving room to plan ahead.",
                        "Thawed creek water and wild greens change the whole mood at the supper table.",
                        "We traded winter's panic for spring's long list of repairs, and I'll take that bargain any day.",
                        "Rain drums softly on the cedar shakes while the yard softens into dark April mud.",
                        "With the road punched through below the gate, the camp feels less like a trap and more like a choice.",
                        "The nights are still crisp enough for a banked fire, though frost no longer climbs the inside walls.",
                        "Every mended board and cleared trench makes this timber yard look a little more like a homestead.",
                        "Red-winged blackbirds settled along the palisade at dusk—the first real sound of spring up here.",
                        "Our coats smell of wet cedar and woodsmoke, and everyone sleeps deeper without the blizzard howling.",
                        "Tomorrow brings more mud and heavy lifting, but for once the season is working with us.",
                        "Green shoots along the south wall remind us why holding on through the freeze was worth it.",
                        "We sat by the doorway after supper listening to the creek rush over thawed stones.",
                        "Early spring is nearly behind us; the camp stands dry, stocked, and ready for what comes next.",
                        "Wild onions and nettles along the creek bank put real color back into the stew pot.",
                        "With the last snowdrifts gone from the yard, the palisade looks bigger than I remembered.",
                        "Every nail we drove into the cabin ridge this week is one less leak to fear in June.",
                        "The dirt along the south fence has warmed enough to hold a handful of bean seed.",
                        "A hawk circled slow over the timberline all afternoon without a single snow squall in sight.",
                        "We left our heavy mittens on the shelf today—bare hands could finally work the rope and saw.",
                        "Creek water ran clear over the gravel bars, cold on the wrists but clean enough to boil fast.",
                        "The pass road below the gate is drying into hard ruts that could carry a valley pickup.",
                        "Milo fell asleep with his compass on the windowsill, already planning tomorrow's walk.",
                        "You can feel the season turning toward summer in the way the pine needles smell at dusk.",
                        "Repairing what winter broke takes patience, yet the camp feels sturdier every evening.",
                        "Lantern light spills out across green grass now instead of crusted drifts.",
                        "We spoke quietly about summer plans over tea, no longer counting only until morning.",
                        "The garden rows are marked with cedar stakes, a quiet promise that we intend to stay.",
                        "May is nearly spent, and for the first time since the truck broke down, the future feels open."
                    };
                return PickUnused(springLines, pick + ctx.Day, used);
            }

            if (ctx.Day == 14 && state.HasFlag("milo_arc_brave") && HasLivingName(state, "Milo"))
            {
                string line = author == "Milo"
                    ? "I don't think the dark outside is bigger than us anymore."
                    : "Somewhere in these two weeks he stopped being afraid of the dark, and we can see it in how he carries himself.";
                MarkUsed(line, used);
                return line;
            }
            if (ctx.Day == 19 && state.HasFlag("couple_arc_resolved") && HasLivingName(state, "David") && HasLivingName(state, "Clara"))
            {
                string line = author == "Milo"
                    ? "I woke up for a second and heard Mom and Dad talking low by the stove—not arguing, just laughing softly."
                    : "For the first time since the truck died, the quiet between us feels warm instead of guarded.";
                MarkUsed(line, used);
                return line;
            }
            if (ctx.Day == 19 && state.HasFlag("couple_arc_strained") && HasLivingName(state, "David") && HasLivingName(state, "Clara"))
            {
                string line = author == "Milo"
                    ? "Mom and Dad barely talked while they banked the coals tonight, even though the plow comes tomorrow."
                    : "We divided the last watch without looking up from the floorboards; survival is one thing, and forgiving the strain is another.";
                MarkUsed(line, used);
                return line;
            }

            if (ctx.Day <= Rules.WinterDays && left <= 3)
            {
                string unit = left == 1 ? "One night left" : (left + " nights left");
                string[] countdown = author == "Milo"
                    ? new[]
                    {
                        unit + " until the plow—I keep listening for engines every time the wind drops.",
                        unit + " on the calendar, and even Dad looked up at the ridge road twice after supper.",
                        "Almost out of Ironwood Pass now, and I already know what I want for breakfast back home."
                    }
                    : new[]
                    {
                        unit + " until the road crew reaches the summit; nobody wants to lose their nerve on the last mile.",
                        unit + " to hold the hearth, and every log on the stack feels like a promise.",
                        "We are counting by hours now, listening through the pine wind for the low rumble of the plow."
                    };
                return PickUnused(countdown, pick, used);
            }

            if (state.Food <= 4)
            {
                string[] hungry = author == "Milo"
                    ? new[]
                    {
                        "The smokehouse shelf is looking awful empty, so I didn't ask for seconds.",
                        "Mom counted the tins twice before closing the pantry latch.",
                        "My stomach growled after the lantern went out, so I chewed on a dry pine needle."
                    }
                    : new[]
                    {
                        "The pantry shelves are showing bare boards; tomorrow has to go to foraging.",
                        "We are scraping the bottom of the crate now—one thin day away from real hunger.",
                        "Every spoonful in the pot is getting counted twice before anyone sits down."
                    };
                string picked = TryPickUnused(hungry, pick, used);
                if (picked != null) return picked;
            }

            if (state.Warmth < 42 || ctx.ColdNight)
            {
                string[] chilly = author == "Milo"
                    ? new[]
                    {
                        "I pulled my wool hat down over my ears under the quilt and blew warm air into my sleeves.",
                        "The cabin never really got warm tonight, even right beside the stove bricks.",
                        "I could still see my breath in the bunkroom after Mom banked the coals."
                    }
                    : new[]
                    {
                        "The chill never quite left the corners tonight; we'll need more dry wood before dusk tomorrow.",
                        "You can feel the ridge cold pressing through the chinking whenever the coals dip.",
                        "Frost crept an inch farther across the floorboards before midnight."
                    };
                string picked = TryPickUnused(chilly, pick, used);
                if (picked != null) return picked;
            }

            if (hasNora && (ctx.Day % 4 == 1))
            {
                string[] noraLines = author == "Milo"
                    ? new[]
                    {
                        "Nora showed me how to tie a snare knot with cold-stiff string after supper.",
                        "Nora whittled a tiny spruce fox while her boots dried by the bricks and left it on my bunk."
                    }
                    : new[]
                    {
                        "Nora doesn't talk much, but she sharpens her knife by the fire and pulls twice her weight.",
                        "Nora repaired the smokehouse latch without being asked—some people speak with their hands."
                    };
                string picked = TryPickUnused(noraLines, pick, used);
                if (picked != null) return picked;
            }

            if (hasElias && (ctx.Day % 4 == 3))
            {
                string[] eliasLines = author == "Milo"
                    ? new[]
                    {
                        "Elias spread his leather map across the table and traced the creek bends with a burnt match.",
                        "Elias taught me how to tell wind direction by watching the snow plumes off the summit."
                    }
                    : new[]
                    {
                        "Elias knows every contour of Ironwood Pass; having another steady pair of eyes changes the whole camp.",
                        "Elias sat up late penciling drift depths in his survey book, calm as a man waiting for a train."
                    };
                string picked = TryPickUnused(eliasLines, pick, used);
                if (picked != null) return picked;
            }

            if (state.FamilyBond >= 70 && avgMorale >= 65)
            {
                string[] warm = author == "Milo"
                    ? new[]
                    {
                        "Dad told a story about the summer lake until I drifted off, and I think we're really going to make it.",
                        "Mom laughed when I burnt my toast on the stove lid, which made the whole cabin feel warmer.",
                        "We played twenty questions by lantern light until the coals turned red and low.",
                        "Nobody snapped at anybody all evening, and the bunkroom smells like dry cedar."
                    }
                    : author == "David"
                        ? new[]
                        {
                            "Heard Clara and Milo laughing over a card game at the table—best sound on this mountain.",
                            "Spirits are holding steady; as long as we pull the same direction, the pass won't break us.",
                            "We've still got wood under the tarp and each other inside the walls, and that's enough.",
                            "Watched Milo fall asleep with his boots lined up neatly beside mine and felt my chest loosen."
                        }
                        : new[]
                        {
                            "Spirits held steady around the stove tonight; as long as we stay together, the pass won't win.",
                            "David fixed the loose hinge on the cupboard while Milo quizzed him on state capitals.",
                            "There is still warmth in the timber and kindness at the table—two things the frost can't touch.",
                            "Everyone went to their bunks tired in the good way, with dry socks and full bellies."
                        };
                return PickUnused(warm, pick, used);
            }

            if (state.FamilyBond < 50 || avgMorale <= 42)
            {
                string[] strained = author == "Milo"
                    ? new[]
                    {
                        "Everyone went quiet after supper, and I pretended to sleep so they wouldn't know I was listening.",
                        "Nobody told any stories tonight—just the wind scraping along the roof.",
                        "Mom and Dad spoke in low voices by the door for a long time after the lantern went out."
                    }
                    : new[]
                    {
                        "Nobody had much to say after the bowls were rinsed; the winter is wearing thin on all of us.",
                        "Tempers are brittle around the stove, and every small chore feels like an argument waiting to happen.",
                        "We're still breathing, still fed, but the strain is starting to show around everyone's eyes."
                    };
                return PickUnused(strained, pick, used);
            }

            string[] steady = author == "Milo"
                ? new[]
                {
                    "One more page filled in the notebook, and one day closer to seeing our own driveway again.",
                    "I tucked my boots near the bricks so they'll be ready when the sun hits the ridge.",
                    "The fire settled down to a soft orange glow while the pines creaked outside.",
                    "Tomorrow I want to check if the icicles on the porch grew any longer."
                }
                : author == "David"
                    ? new[]
                    {
                        "Stores are holding for now; keep the rhythm steady and don't get careless.",
                        "Not an easy day, not a disaster either—on Ironwood Pass I'll take that trade.",
                        "The cabin is tight, the hearth is lit, and morning will bring whatever work needs doing.",
                        "One more night earned out of the mountain's teeth."
                    }
                    : new[]
                    {
                        "We have enough in the larder and enough glow in the stove to face morning without dread.",
                        "Not much to celebrate, nothing to despair over—just another winter day held together by stubbornness.",
                        "I set the kettle back on the edge of the grate so we'll have warm water at first light.",
                        "The mountain takes what it can, and tonight we didn't give it an inch."
                    };
            return PickUnused(steady, pick, used);
        }

        static bool HasLivingName(GameState state, string firstName)
        {
            if (state == null || state.Survivors == null) return false;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && s.Name != null && s.Name.StartsWith(firstName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        static string SubjectOrSelf(string name, string author)
        {
            if (string.IsNullOrEmpty(name)) return "";
            return string.Equals(name, author, StringComparison.OrdinalIgnoreCase) ? "I" : name;
        }

        static string ObjectOrSelf(string name, string author, string fallback)
        {
            if (string.IsNullOrEmpty(name)) return fallback;
            return string.Equals(name, author, StringComparison.OrdinalIgnoreCase) ? "me" : name;
        }

        static string PossessiveOrSelf(string name, string author)
        {
            if (string.IsNullOrEmpty(name)) return "our";
            return string.Equals(name, author, StringComparison.OrdinalIgnoreCase) ? "my" : (name + "'s");
        }

        static string FirstName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "";
            int space = fullName.IndexOf(' ');
            return space > 0 ? fullName.Substring(0, space) : fullName;
        }

        /// <summary>Converts 3rd-person/2nd-person scene outcome text into the journal author's first-person voice.</summary>
        public static string PersonalizeStoryOutcome(string outcome, string author)
        {
            if (string.IsNullOrEmpty(outcome)) return "";
            string s = outcome;

            // Convert 2nd-person scene narrator phrasing into 1st-person camp diary voice.
            s = s.Replace("You and Elias return", "Elias and we returned");
            s = s.Replace("You nail a warning plank", "We nailed a warning plank");
            s = s.Replace("You bank the stove and count", "We banked the stove and counted");
            s = s.Replace("You wrestle the hot stovepipe back bare-handed", "We wrestled the hot stovepipe back bare-handed");
            s = s.Replace("You drag the wool blankets", "We dragged the wool blankets");
            s = s.Replace("you haul back", "we hauled back");
            s = s.Replace("Nora leads you straight", "Nora led us straight");
            s = s.Replace("Your shelves", "Our shelves");
            s = s.Replace("Your runner", "Our runner");
            s = s.Replace("your runner", "our runner");
            s = s.Replace("your table", "our table");

            if (author == "David")
            {
                s = s.Replace("David and Clara splice", "Clara and I spliced");
                s = s.Replace("David splits", "I split");
                s = s.Replace("David feeds", "I fed");
                s = s.Replace("David exhales and sits down beside Clara.", "I exhaled and sat down beside Clara.");
                s = s.Replace("David stacks", "I stacked");
                s = s.Replace("David hands Clara", "I handed Clara");
                s = s.Replace("David wedges", "I wedged");
                s = s.Replace("David crawls", "I crawled");
                s = s.Replace("David ties", "I tied");
                s = s.Replace("David slides once on the frost shingles and catches the eave, then packs", "I slid once on the frost shingles and caught the eave, then packed");
                s = s.Replace("while David stows", "while I stowed");
                s = s.Replace("David kneels beside Milo's chair and says he's sorry.", "I knelt beside Milo's chair and said I was sorry.");
                s = s.Replace("David comes back", "I came back");
                s = s.Replace("David drops", "I dropped");
                s = s.Replace("David reaches across the pine planks and admits he was terrified of failing them.", "I reached across the pine planks and admitted I was terrified of failing them.");
                s = s.Replace("David's", "my");
                s = s.Replace("David ", "I ");
            }
            else if (author == "Clara")
            {
                s = s.Replace("David and Clara splice", "David and I spliced");
                s = s.Replace("beside Clara.", "beside me.");
                s = s.Replace("while Clara washes", "while I washed");
                s = s.Replace("hands Clara", "handed me");
                s = s.Replace("Clara laughs with tears on her lashes", "I laughed with tears on my lashes");
                s = s.Replace("Clara slips the rough cedar comb into her apron pocket and kisses", "I slipped the rough cedar comb into my apron pocket and kissed");
                s = s.Replace("though Clara lingers", "though I lingered");
                s = s.Replace("Clara barely speaks", "I barely spoke");
                s = s.Replace("Clara tucks", "I tucked");
                s = s.Replace("while Clara dries", "while I dried");
                s = s.Replace("Clara laughs once, softly, and rests her forehead against his wrist.", "I laughed once, softly, and rested my forehead against his wrist.");
                s = s.Replace("Clara's", "my");
                s = s.Replace("Clara ", "I ");
            }
            else if (author == "Milo")
            {
                s = s.Replace("Milo spreads the tiny brass screws on his coat and hums while he scrapes", "I spread the tiny brass screws on my coat and hummed while I scraped");
                s = s.Replace("Milo grips the lantern bail with both mittens and walks", "I gripped the lantern bail with both mittens and walked");
                s = s.Replace("By dusk Milo can tell", "By dusk I could tell");
                s = s.Replace("though Milo pulls his knees up", "though I pulled my knees up");
                s = s.Replace("until Milo's breathing steadies.", "until my breathing steadied.");
                s = s.Replace("Milo clutches", "I clutched");
                s = s.Replace("Milo turns", "I turned");
                s = s.Replace("when Milo carries", "when I carried");
                s = s.Replace("kisses the top of Milo's head.", "kissed the top of my head.");
                s = s.Replace("Milo drags out", "I dragged out");
                s = s.Replace("while Milo holds", "while I held");
                s = s.Replace("Milo stands an inch taller", "I stood an inch taller");
                s = s.Replace("Milo nods solemnly while Clara dries his socks", "I nodded solemnly while Mom dried my socks");
                s = s.Replace("yet Milo eats looking down at his spoon and leaves", "yet I ate looking down at my spoon and left");
                s = s.Replace("Milo stands steady through the smoke and sparks until the flue seats tight. Nobody calls him little after tonight.", "I stood steady through the smoke and sparks until the flue seated tight. Nobody calls me little after tonight.");
                s = s.Replace("while Milo watches from behind the bunk curtain, clutching his collar.", "while I watched from behind the bunk curtain, clutching my collar.");
                s = s.Replace("Even Milo laughs", "Even I laughed");
                s = s.Replace("beside Milo's chair", "beside my chair");
                s = s.Replace("though Milo stops asking", "though I stopped asking");
                s = s.Replace("Milo lines", "I lined");
                s = s.Replace("Milo's", "my");
                s = s.Replace("Milo ", "I ");
            }
            return s;
        }
    }
}
