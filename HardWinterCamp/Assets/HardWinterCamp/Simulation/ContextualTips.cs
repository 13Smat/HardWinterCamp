using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum TipId
    {
        Difficulty = 0,
        Needs = 1,
        CampBuild = 2,
        WorkshopCraft = 3,
        Expeditions = 4,
        SeasonTransition = 5
    }

    public sealed class TipDef
    {
        public TipId Id;
        public string Title;
        public string Body;
    }

    /// <summary>
    /// Grounded, one-time contextual notes shown the first time a player meets each core system.
    /// Persistence lives on PlayerProfile in the isolated data directory.
    /// </summary>
    public static class ContextualTips
    {
        static readonly TipDef[] _all = new[]
        {
            new TipDef
            {
                Id = TipId.Difficulty,
                Title = "CHOOSE YOUR PACE",
                Body = "Ironwood keeps one autosave—every winter mistake stands. Story lets you reload the start of any day from the pause menu."
            },
            new TipDef
            {
                Id = TipId.Needs,
                Title = "READING THE CAMP",
                Body = "Each person tracks Hunger, Cold (Heat in Summer), and Injury. High injury halves work output; Rest heals faster with Clara's care. Hover any icon or name for details."
            },
            new TipDef
            {
                Id = TipId.CampBuild,
                Title = "CAMP PROJECTS",
                Body = "Start one structure, then assign someone to Build. Finished projects cut nightly wood burn, add steady food, or unlock crafting."
            },
            new TipDef
            {
                Id = TipId.WorkshopCraft,
                Title = "WORKSHOP GEAR",
                Body = "Once the Workshop stands, forge durable gear for chopping, cold, or scouting—or brew Medicine poultices used automatically on Rest."
            },
            new TipDef
            {
                Id = TipId.Expeditions,
                Title = "SEASONAL SCOUTING",
                Body = "Pick a destination below your scout's row. Sites change with the seasons; farther ground risks injury, but each holds a one-time find."
            },
            new TipDef
            {
                Id = TipId.SeasonTransition,
                Title = "THE PASS CHANGES",
                Body = "Each season shifts the work: snowmelt opens the garden, Summer brings heat and wildfire smoke, and Autumn stocks the cellar before freeze."
            }
        };

        public static IReadOnlyList<TipDef> All { get { return _all; } }

        public static TipDef Get(TipId id)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                if (_all[i].Id == id) return _all[i];
            }
            return _all[0];
        }

        public static bool TryParse(string name, out TipId id)
        {
            return Enum.TryParse<TipId>(name, true, out id);
        }

        public static TipDef ActiveMenuTip(PlayerProfile profile)
        {
            if (profile == null || !profile.ShouldShowTip(TipId.Difficulty)) return null;
            return Get(TipId.Difficulty);
        }

        public static TipDef ActiveDrawerTip(bool craftTab, PlayerProfile profile)
        {
            if (profile == null) return null;
            TipId target = craftTab ? TipId.WorkshopCraft : TipId.CampBuild;
            return profile.ShouldShowTip(target) ? Get(target) : null;
        }

        public static TipDef ActivePlayTip(GameState state, bool hasScout, PlayerProfile profile)
        {
            if (state == null || profile == null || state.Phase != DayPhase.Planning) return null;
            if (state.PendingJournal || state.PendingChapter > 0) return null;
            if (state.Season != Season.Winter && profile.ShouldShowTip(TipId.SeasonTransition))
            {
                return Get(TipId.SeasonTransition);
            }
            if (hasScout && profile.ShouldShowTip(TipId.Expeditions))
            {
                return Get(TipId.Expeditions);
            }
            if (profile.ShouldShowTip(TipId.Needs))
            {
                return Get(TipId.Needs);
            }
            return null;
        }
    }
}
