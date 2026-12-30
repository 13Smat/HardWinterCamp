using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    /// <summary>A short, restrained morning scene after someone dies: a grave by the fence, and who speaks.</summary>
    public sealed class FarewellScene
    {
        public string Title;
        public string Speaker;
        public string Body;
        public List<int> DeadIds = new List<int>();
    }

    /// <summary>
    /// Pure story logic for farewells. Burial state lives in story flags ("farewell_done_&lt;id&gt;"),
    /// which the save codec already persists, so no save format change is needed.
    /// Farewells never change food, wood, warmth, health, morale, or bond, so balance is untouched.
    /// </summary>
    public static class FarewellCatalog
    {
        public const string DonePrefix = "farewell_done_";

        public static string DoneFlag(int survivorId)
        {
            return DonePrefix + survivorId;
        }

        /// <summary>Dead survivors whose farewell has not yet been held, in roster order.</summary>
        public static List<Survivor> Unmourned(GameState state)
        {
            var list = new List<Survivor>();
            if (state == null || state.Survivors == null) return list;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!s.Alive && !state.HasFlag(DoneFlag(s.Id))) list.Add(s);
            }
            return list;
        }

        /// <summary>True on a planning morning while someone who died still waits for a farewell.</summary>
        public static bool IsPending(GameState state)
        {
            if (state == null || state.Phase != DayPhase.Planning) return false;
            if (state.LivingCount() <= 0) return false;
            return Unmourned(state).Count > 0;
        }

        /// <summary>Marks every currently unmourned death as farewelled. Returns how many were marked.</summary>
        public static int Dismiss(GameState state)
        {
            List<Survivor> dead = Unmourned(state);
            for (int i = 0; i < dead.Count; i++)
            {
                state.AddFlag(DoneFlag(dead[i].Id));
            }
            return dead.Count;
        }

        public static string FirstName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "";
            int space = fullName.IndexOf(' ');
            return space > 0 ? fullName.Substring(0, space) : fullName;
        }

        static Survivor LivingByFirst(GameState state, string first)
        {
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (s.Alive && FirstName(s.Name) == first) return s;
            }
            return null;
        }

        /// <summary>Who speaks at the grave, chosen by who was lost and who is still standing.</summary>
        public static Survivor ChooseSpeaker(GameState state, Survivor lost)
        {
            if (state == null || lost == null) return null;
            string[] order;
            switch (FirstName(lost.Name))
            {
                case "Milo": order = new[] { "Clara", "David", "Elias", "Nora" }; break;
                case "Clara": order = new[] { "David", "Milo", "Nora", "Elias" }; break;
                case "David": order = new[] { "Clara", "Milo", "Elias", "Nora" }; break;
                case "Elias": order = new[] { "David", "Clara", "Nora", "Milo" }; break;
                case "Nora": order = new[] { "Clara", "David", "Elias", "Milo" }; break;
                default: order = new[] { "Clara", "David", "Milo", "Elias", "Nora" }; break;
            }
            for (int i = 0; i < order.Length; i++)
            {
                Survivor s = LivingByFirst(state, order[i]);
                if (s != null) return s;
            }
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                if (state.Survivors[i].Alive) return state.Survivors[i];
            }
            return null;
        }

        static string Words(Survivor lost, string speakerFirst)
        {
            string who = FirstName(lost.Name);
            switch (who)
            {
                case "Milo":
                    if (speakerFirst == "Clara") return "Clara kneels and presses his wool cap into the snow at the head of the grave. \"You were braver than either of us,\" she says, and then she cannot say anything else.";
                    if (speakerFirst == "David") return "David sets the small grave marker straight with both hands. \"I should have kept you by the stove,\" he says quietly. \"I'm sorry, son.\"";
                    return speakerFirst + " stands a little apart, hat in hand, and says only that the boy never once complained.";
                case "Clara":
                    if (speakerFirst == "David") return "David stands with one hand on the marker. \"You kept this fire and all of us,\" he says. \"I never told you often enough.\"";
                    if (speakerFirst == "Milo") return "Milo lays a sprig of frozen pine on the grave. \"She always saved me the warm side of the blanket,\" he says.";
                    return speakerFirst + " says Clara sat up through the worst nights so the rest of them could sleep.";
                case "David":
                    if (speakerFirst == "Clara") return "Clara rests her palm on the cold marker. \"You carried more than your share,\" she says. \"We'll carry it now.\"";
                    if (speakerFirst == "Milo") return "Milo props his father's axe against the fence beside the grave. \"He said a sharp axe is a kind axe,\" he says.";
                    return speakerFirst + " says David went out into the cold one more time than anyone should have had to.";
                case "Elias":
                    if (speakerFirst == "Milo") return "Milo sets Elias's brass calipers on the grave. \"He showed me how to read the contour lines,\" he says.";
                    return speakerFirst + " sets Elias's oilskin notebook on the grave. \"He walked up this pass to find his crew,\" " + speakerFirst + " says. \"He found us instead, and he stayed.\"";
                case "Nora":
                    if (speakerFirst == "Milo") return "Milo hangs one of Nora's wire snares on the fence post by the grave. \"She said the hares always come back at dusk,\" he says.";
                    return speakerFirst + " lays Nora's snare wire, neatly coiled, beside the marker. \"She came to our gate sick and still shared what she had,\" " + speakerFirst + " says.";
                default:
                    return speakerFirst + " says a few quiet words, and the wind takes the rest.";
            }
        }

        public static FarewellScene Build(GameState state)
        {
            List<Survivor> dead = Unmourned(state);
            if (dead.Count == 0 || state.LivingCount() <= 0) return null;

            Survivor first = dead[0];
            Survivor speaker = ChooseSpeaker(state, first);
            string speakerFirst = speaker != null ? FirstName(speaker.Name) : "Camp";

            var names = new List<string>();
            for (int i = 0; i < dead.Count; i++) names.Add(dead[i].Name);

            var scene = new FarewellScene
            {
                Speaker = speaker != null ? speaker.Name : "Camp",
            };
            for (int i = 0; i < dead.Count; i++) scene.DeadIds.Add(dead[i].Id);

            string opening;
            if (dead.Count == 1)
            {
                scene.Title = "A Grave by the Fence";
                opening = "In the grey morning the survivors carry " + first.Name + " out past the woodpile and lay " + FirstName(first.Name) + " to rest by the palisade fence, where the wind has scoured the ground down to frozen earth. They stack flat stones over the grave and set a split cedar marker at its head.";
            }
            else
            {
                scene.Title = "Graves by the Fence";
                string joined = string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()) + " and " + names[names.Count - 1];
                opening = "In the grey morning the survivors carry " + joined + " out past the woodpile and lay them to rest side by side by the palisade fence, where the wind has scoured the ground down to frozen earth. They stack flat stones over each grave and set a split cedar marker at every head.";
            }

            var body = new System.Text.StringBuilder();
            body.Append(opening).Append("\n\n").Append(Words(first, speakerFirst));
            for (int i = 1; i < dead.Count; i++)
            {
                body.Append(" Beside it, nobody finds the right words for ").Append(FirstName(dead[i].Name)).Append(".");
            }
            body.Append("\n\nNo one says much on the walk back. The cabin door closes, and the day's work is still waiting.");
            scene.Body = body.ToString();
            return scene;
        }

        /// <summary>Everyone who has died and been farewelled, in roster order.</summary>
        public static List<Survivor> Remembered(GameState state)
        {
            var list = new List<Survivor>();
            if (state == null || state.Survivors == null) return list;
            for (int i = 0; i < state.Survivors.Count; i++)
            {
                Survivor s = state.Survivors[i];
                if (!s.Alive && state.HasFlag(DoneFlag(s.Id))) list.Add(s);
            }
            return list;
        }

        /// <summary>
        /// A later journal line that remembers the buried, or "" when nobody is remembered tonight.
        /// Appears on every other night after the farewell, rotating through the remembered.
        /// </summary>
        public static string RemembranceLine(GameState state, int day, string author)
        {
            List<Survivor> lost = Remembered(state);
            if (lost.Count == 0) return "";
            if (day % 2 == 0) return "";
            Survivor s = lost[Math.Abs(day / 2) % lost.Count];
            string who = FirstName(s.Name);
            string[] lines;
            switch (who)
            {
                case "Milo":
                    lines = new[]
                    {
                        "His small boots are still by the door, and nobody has moved them.",
                        "I passed the grave by the fence at dusk and brushed the snow off his marker.",
                        "The bunkroom is too quiet without him asking one more question before sleep."
                    };
                    break;
                case "Clara":
                    lines = new[]
                    {
                        "I keep turning to tell Clara something, and then I remember the grave by the fence.",
                        "Her shawl still hangs on the peg by the stove, and nobody has taken it down.",
                        "The hearth doesn't feel the same without her humming beside it."
                    };
                    break;
                case "David":
                    lines = new[]
                    {
                        "His axe is still leaning where he left it by the chopping block.",
                        "I looked out at the grave by the fence this evening and thought about how much wood he split for us.",
                        "Nobody stacks the woodpile the way he did, ends out, bark down."
                    };
                    break;
                case "Elias":
                    lines = new[]
                    {
                        "Elias's notebook is still open on the table to the page he was working on.",
                        "I thought of Elias today, and of the grave by the fence where we left him.",
                        "Nobody reads the ridge the way he did."
                    };
                    break;
                case "Nora":
                    lines = new[]
                    {
                        "Nora's snares are still coiled on the peg by the door.",
                        "I passed Nora's grave by the fence and cleared the snow from the stones.",
                        "The trapper's corner of the cabin has been empty since we buried her."
                    };
                    break;
                default:
                    lines = new[] { "I still think of " + who + " when I pass the graves by the fence." };
                    break;
            }
            string line = lines[Math.Abs(state.Seed + day) % lines.Length];
            if (!string.IsNullOrEmpty(author) && author == who) return "";
            return line;
        }
    }
}
