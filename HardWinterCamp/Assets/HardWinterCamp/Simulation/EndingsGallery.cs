using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace HardWinterCamp.Simulation
{
    public sealed class EndingGalleryEntry
    {
        public EndingId Id;
        public string Title;
        public string Badge;
        public string Tagline;
        public string LockedHint;
    }

    /// <summary>
    /// Metadata for the 5 endings displayed in the title-screen Endings Gallery.
    /// Pure simulation data, no Unity dependencies.
    /// </summary>
    public static class EndingsGallery
    {
        public static readonly EndingGalleryEntry[] All =
        {
            new EndingGalleryEntry
            {
                Id = EndingId.TheOpenDoor,
                Title = "The Open Door",
                Badge = "SURVIVAL · GENEROUS",
                Tagline = "The Mercers and the travelers they sheltered walk out to the road together.",
                LockedHint = "Keep everyone alive with room at the table for those who knock."
            },
            new EndingGalleryEntry
            {
                Id = EndingId.HomeTogether,
                Title = "Home Together",
                Badge = "SURVIVAL · FAMILY",
                Tagline = "David, Clara, and Milo leave Ironwood Pass intact and close.",
                LockedHint = "Carry the family through all twenty days with their bond unbroken."
            },
            new EndingGalleryEntry
            {
                Id = EndingId.HardBargain,
                Title = "A Hard Bargain",
                Badge = "SURVIVAL · PRAGMATIC",
                Tagline = "Everyone survived the pass, though the ledger of closed doors lingers.",
                LockedHint = "Outlast the blizzard by putting the pantry ahead of every open hand."
            },
            new EndingGalleryEntry
            {
                Id = EndingId.EmptyChair,
                Title = "An Empty Chair",
                Badge = "SURVIVAL · BITTERSWEET",
                Tagline = "The county plow broke through, but not everyone made it to the road.",
                LockedHint = "Reach Day 20 after the winter claims someone around the stove."
            },
            new EndingGalleryEntry
            {
                Id = EndingId.CampLost,
                Title = "Lost to the Pass",
                Badge = "WINTER CLAIMS THE CAMP",
                Tagline = "The hearth went cold before the county plow could clear the ridge.",
                LockedHint = "Let the cold or hunger outlast the camp before Day 20."
            }
        };
    }

    /// <summary>
    /// Tracks which endings the player has reached across runs.
    /// Stored in its own small file inside the data directory (never inside the run save),
    /// so it automatically respects -hwc-data-dir isolation.
    /// </summary>
    public sealed class EndingsProgress
    {
        readonly Dictionary<EndingId, int> _counts = new Dictionary<EndingId, int>();

        public int TotalCount { get { return EndingsGallery.All.Length; } }

        public int UnlockedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < EndingsGallery.All.Length; i++)
                {
                    if (IsUnlocked(EndingsGallery.All[i].Id)) n++;
                }
                return n;
            }
        }

        public bool IsUnlocked(EndingId id)
        {
            int c;
            return id != EndingId.None && _counts.TryGetValue(id, out c) && c > 0;
        }

        public int CountFor(EndingId id)
        {
            int c;
            return id != EndingId.None && _counts.TryGetValue(id, out c) ? c : 0;
        }

        /// <summary>Records an ending reached. Returns true if this ending was newly unlocked.</summary>
        public bool Record(EndingId id)
        {
            if (id == EndingId.None) return false;
            bool wasUnlocked = IsUnlocked(id);
            _counts[id] = CountFor(id) + 1;
            return !wasUnlocked;
        }

        public List<EndingId> UnlockedList()
        {
            var list = new List<EndingId>();
            for (int i = 0; i < EndingsGallery.All.Length; i++)
            {
                EndingId id = EndingsGallery.All[i].Id;
                if (IsUnlocked(id)) list.Add(id);
            }
            return list;
        }

        public string ToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"version\":1,\"endings\":{");
            bool first = true;
            for (int i = 0; i < EndingsGallery.All.Length; i++)
            {
                EndingId id = EndingsGallery.All[i].Id;
                int c = CountFor(id);
                if (c <= 0) continue;
                if (!first) sb.Append(',');
                first = false;
                sb.Append('"').Append(id.ToString()).Append("\":").Append(c);
            }
            sb.Append("}}");
            return sb.ToString();
        }

        public static EndingsProgress FromJson(string json)
        {
            var progress = new EndingsProgress();
            if (string.IsNullOrWhiteSpace(json)) return progress;

            for (int i = 0; i < EndingsGallery.All.Length; i++)
            {
                EndingId id = EndingsGallery.All[i].Id;
                                string key = "\"" + id.ToString() + "\":";
                int idx = json.IndexOf(key, StringComparison.Ordinal);
                if (idx < 0) continue;
                int p = idx + key.Length;
                while (p < json.Length && char.IsWhiteSpace(json[p])) p++;
                int start = p;
                while (p < json.Length && char.IsDigit(json[p])) p++;
                int val;
                if (p > start && int.TryParse(json.Substring(start, p - start), out val) && val > 0)
                {
                    progress._counts[id] = val;
                }
            }
            return progress;
        }

        public static EndingsProgress Load(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return FromJson(File.ReadAllText(path));
                }
            }
            catch
            {
                // Corrupt or unreadable file falls back cleanly to empty progress.
            }
            return new EndingsProgress();
        }

        public void Save(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, ToJson());
        }
    }
}
