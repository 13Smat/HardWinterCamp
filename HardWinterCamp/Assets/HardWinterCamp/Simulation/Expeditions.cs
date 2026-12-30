using System;
using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public enum ExpeditionSite
    {
        FrozenCreek = 0,
        StrandedBus = 1,
        RangerStation = 2,
        SkiLodge = 3,
        OldMine = 4
    }

    public sealed class ExpeditionSiteDef
    {
        public ExpeditionSite Id;
        public string Name;
        public string ShortName;
        public int UnlockDay;
        public string RiskLabel;
        public string RewardSummary;
        public int FindChance;
        public int InjuryChance;
        public int InjuryDamage;
        public int FoodMin;
        public int FoodMax;
        public int WoodMin;
        public int WoodMax;
        public string DiscoveryFlag;
        public string DiscoveryTitle;
        public string AltDiscoveryFlag;
        public string AltDiscoveryTitle;
    }

    public sealed class ExpeditionResult
    {
        public ExpeditionSite Site;
        public string SiteName;
        public bool FoundSupplies;
        public bool FoundDiscovery;
        public string DiscoveryFlag;
        public string DiscoveryTitle;
        public bool Injured;
        public int InjuryDamage;
        public int FoodGain;
        public int WoodGain;
        public int WarmthDelta;
        public int MoraleDelta;
        public int BondDelta;
        public bool HealSick;
        public string ReportText;
        public string LogLine;
    }

    /// <summary>
    /// Data-driven scouting expeditions around Ironwood Pass. Pure simulation, no Unity.
    /// </summary>
    public static class ExpeditionCatalog
    {
        public static readonly ExpeditionSiteDef[] Sites =
        {
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.FrozenCreek,
                Name = "Frozen Creek",
                ShortName = "Creek",
                UnlockDay = 1,
                RiskLabel = "Low risk",
                RewardSummary = "Driftwood, winter berries, old traplines",
                FindChance = 42,
                InjuryChance = 8,
                InjuryDamage = 6,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 1,
                WoodMax = 2,
                DiscoveryFlag = "exp_creek_traps",
                DiscoveryTitle = "Old snare cache"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.StrandedBus,
                Name = "Stranded Bus",
                ShortName = "Bus",
                UnlockDay = 3,
                RiskLabel = "Low-mod risk",
                RewardSummary = "Packaged rations, luggage wood, first-aid lockbox",
                FindChance = 40,
                InjuryChance = 14,
                InjuryDamage = 9,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 1,
                WoodMax = 2,
                DiscoveryFlag = "exp_bus_medicine",
                DiscoveryTitle = "Driver's first-aid kit"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.RangerStation,
                Name = "Ranger Station",
                ShortName = "Ranger",
                UnlockDay = 5,
                RiskLabel = "Moderate risk",
                RewardSummary = "Dry firewood, canned stores, topo map & radio parts",
                FindChance = 40,
                InjuryChance = 18,
                InjuryDamage = 11,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 2,
                WoodMax = 3,
                DiscoveryFlag = "exp_ranger_map",
                DiscoveryTitle = "Pass topo map",
                AltDiscoveryFlag = "exp_ranger_radio",
                AltDiscoveryTitle = "Spare radio tube"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.SkiLodge,
                Name = "Collapsed Ski Lodge",
                ShortName = "Lodge",
                UnlockDay = 8,
                RiskLabel = "Mod-high risk",
                RewardSummary = "Pantry salvage, dry beams, signs of other survivors",
                FindChance = 44,
                InjuryChance = 24,
                InjuryDamage = 14,
                FoodMin = 2,
                FoodMax = 3,
                WoodMin = 2,
                WoodMax = 3,
                DiscoveryFlag = "exp_lodge_signs",
                DiscoveryTitle = "Signs of survivors"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.OldMine,
                Name = "Old Mine",
                ShortName = "Mine",
                UnlockDay = 11,
                RiskLabel = "High risk",
                RewardSummary = "Heavy timber, coal scuttle, dry emergency tins",
                FindChance = 46,
                InjuryChance = 28,
                InjuryDamage = 16,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 2,
                WoodMax = 4,
                DiscoveryFlag = "exp_mine_coal",
                DiscoveryTitle = "Coal scuttle"
            }
        };

        public static ExpeditionSiteDef Get(ExpeditionSite site)
        {
            for (int i = 0; i < Sites.Length; i++)
            {
                if (Sites[i].Id == site) return Sites[i];
            }
            return Sites[0];
        }

        public static int EffectiveUnlockDay(ExpeditionSite site, GameState state)
        {
            ExpeditionSiteDef def = Get(site);
            int day = def.UnlockDay;
            if (site == ExpeditionSite.OldMine && state != null && state.HasFlag("exp_ranger_map"))
            {
                day = 9;
            }
            if (state != null && state.HasTool(CraftItemId.Snowshoes) && (site == ExpeditionSite.SkiLodge || site == ExpeditionSite.OldMine || site == ExpeditionSite.RangerStation))
            {
                day = Math.Max(1, day - 3);
            }
            return day;
        }

        public static bool IsUnlocked(ExpeditionSite site, GameState state)
        {
            int day = state != null ? state.Day : 1;
            return day >= EffectiveUnlockDay(site, state);
        }

        public static List<ExpeditionSiteDef> UnlockedSites(GameState state)
        {
            var list = new List<ExpeditionSiteDef>();
            for (int i = 0; i < Sites.Length; i++)
            {
                if (IsUnlocked(Sites[i].Id, state))
                {
                    list.Add(Sites[i]);
                }
            }
            return list;
        }

        /// <summary>Concise top-bar scout note showing the chosen destination and risk.</summary>
        public static string ForecastBrief(GameState state)
        {
            ExpeditionSiteDef def = Get(EffectiveSite(state));
            return def.ShortName + " · " + def.RiskLabel;
        }

        public static ExpeditionSite EffectiveSite(GameState state)
        {
            if (state == null) return ExpeditionSite.FrozenCreek;
            if (IsUnlocked(state.SelectedExpedition, state))
            {
                return state.SelectedExpedition;
            }
            return ExpeditionSite.FrozenCreek;
        }

        public static bool HasRemainingDiscovery(ExpeditionSite site, GameState state)
        {
            if (state == null) return false;
            ExpeditionSiteDef def = Get(site);
            if (!string.IsNullOrEmpty(def.DiscoveryFlag) && !state.HasFlag(def.DiscoveryFlag)) return true;
            if (!string.IsNullOrEmpty(def.AltDiscoveryFlag) && !state.HasFlag(def.AltDiscoveryFlag)) return true;
            return false;
        }

        public static bool TryParseSite(string text, out ExpeditionSite site)
        {
            site = ExpeditionSite.FrozenCreek;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string s = text.Trim().ToLowerInvariant().Replace("_", "").Replace("-", "").Replace(" ", "");
            switch (s)
            {
                case "1":
                case "creek":
                case "frozencreek":
                    site = ExpeditionSite.FrozenCreek;
                    return true;
                case "2":
                case "bus":
                case "strandedbus":
                    site = ExpeditionSite.StrandedBus;
                    return true;
                case "3":
                case "ranger":
                case "station":
                case "rangerstation":
                    site = ExpeditionSite.RangerStation;
                    return true;
                case "4":
                case "lodge":
                case "skilodge":
                case "collapsedskilodge":
                    site = ExpeditionSite.SkiLodge;
                    return true;
                case "5":
                case "mine":
                case "oldmine":
                    site = ExpeditionSite.OldMine;
                    return true;
                default:
                    return false;
            }
        }

        public static ExpeditionResult Resolve(
            ExpeditionSite site,
            Survivor scout,
            GameState state,
            SeededRng rng,
            bool stormScoutOnly)
        {
            ExpeditionSiteDef def = Get(site);
            string who = FirstName(scout != null ? scout.Name : "The scout");
            var res = new ExpeditionResult
            {
                Site = def.Id,
                SiteName = def.Name
            };

            bool pathfinder = scout != null && scout.Trait == Trait.Pathfinder;
            bool hasMap = state != null && state.HasFlag("exp_ranger_map");
            bool hasShoes = state != null && state.HasTool(CraftItemId.Snowshoes);

            int findChance = def.FindChance + (pathfinder ? 15 : 0) + (hasMap ? 8 : 0) + (hasShoes ? 15 : 0);
            if (stormScoutOnly) findChance -= 10;
            if (findChance < 22) findChance = 22;
            if (findChance > 92) findChance = 92;

            int injuryChance = def.InjuryChance - (pathfinder ? 5 : 0) + (stormScoutOnly ? 10 : 0);
            if (hasMap && def.Id != ExpeditionSite.FrozenCreek) injuryChance -= 3;
            if (hasShoes) injuryChance /= 2;
            if (injuryChance < 4) injuryChance = 4;
            if (injuryChance > 45) injuryChance = 45;

            // Check for one-time story discovery first.
            string nextDiscoveryFlag = NextDiscoveryFlag(def, state);
            int discoveryChance = stormScoutOnly ? 18 : (pathfinder ? 40 : 28);
            if (!string.IsNullOrEmpty(nextDiscoveryFlag) && rng.Chance(discoveryChance))
            {
                ApplyDiscovery(res, def, nextDiscoveryFlag, who);
            }
            else if (rng.Chance(findChance))
            {
                res.FoundSupplies = true;
                int alt = state != null ? Math.Abs(state.Seed + state.Day * 17 + (int)def.Id * 31) % 2 : 0;
                ApplySupplyFind(res, def, who, rng, stormScoutOnly, alt);
            }
            else
            {
                int alt = state != null ? Math.Abs(state.Seed + state.Day * 17 + (int)def.Id * 31) % 2 : 0;
                res.ReportText = BuildEmptyReport(def.Id, who, stormScoutOnly, alt);
                res.LogLine = who + " scouts " + def.Name + " and returns empty-handed.";
            }

            if (rng.Chance(injuryChance))
            {
                res.Injured = true;
                res.InjuryDamage = def.InjuryDamage;
                res.MoraleDelta -= 3;
                res.ReportText = res.ReportText + " " + BuildInjuryTail(def.Id, who);
                if (!res.FoundSupplies && !res.FoundDiscovery)
                {
                    res.LogLine = who + " is bruised on the trail to " + def.Name + ".";
                }
            }

            return res;
        }

        /// <summary>
        /// Optional one-time discoveries on later visits, after a site's first discovery is already found.
        /// Narrative only: no resource, morale, or bond change, and no RNG consumed, so balance is unchanged.
        /// Lodge: the guest register, then a pair of old wooden skis. Mine: a miner's letter in a lunch pail.
        /// Returns the flag granted, or "".
        /// </summary>
        public static string TryLaterDiscovery(ExpeditionSite site, GameState state, ExpeditionResult res, string scoutName)
        {
            if (state == null || res == null) return "";
            if (res.FoundDiscovery) return "";
            string who = FirstName(scoutName ?? "The scout");
            string flag = "";
            string text = "";
            if (site == ExpeditionSite.SkiLodge && state.HasFlag("exp_lodge_signs"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.LodgeLedger))
                {
                    flag = ExpeditionPayoffs.LodgeLedger;
                    text = "Under the collapsed front desk " + who + " finds the lodge guest register, swollen with meltwater. The last page, dated the day the pass closed, lists six names and a final line in pencil: 'If you find this, keep the fire lit. Someone always comes up the pass.'";
                }
                else if (!state.HasFlag(ExpeditionPayoffs.LodgeSkis))
                {
                    flag = ExpeditionPayoffs.LodgeSkis;
                    text = "In the lodge's buried ski room " + who + " digs out a pair of old wooden skis with cracked leather bindings and a tin of wax. The edges are dull, but the wood is sound. They might matter if anyone has to travel in deep snow.";
                }
            }
            else if (site == ExpeditionSite.OldMine && state.HasFlag("exp_mine_coal"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.MineLetter))
                {
                    flag = ExpeditionPayoffs.MineLetter;
                    text = "On a timber shelf inside the adit " + who + " finds a dented lunch pail. Inside, wrapped in oilcloth, is a letter a miner never sent: 'Tell her I kept working so she could be warm.' " + who + " folds it carefully and carries it home.";
                }
            }
            if (flag.Length == 0) return "";
            res.ReportText = (res.ReportText ?? "") + " " + text;
            return flag;
        }

        static string NextDiscoveryFlag(ExpeditionSiteDef def, GameState state)
        {
            if (state == null) return "";
            if (!string.IsNullOrEmpty(def.DiscoveryFlag) && !state.HasFlag(def.DiscoveryFlag))
            {
                return def.DiscoveryFlag;
            }
            if (!string.IsNullOrEmpty(def.AltDiscoveryFlag) && !state.HasFlag(def.AltDiscoveryFlag))
            {
                return def.AltDiscoveryFlag;
            }
            return "";
        }

        static void ApplyDiscovery(ExpeditionResult res, ExpeditionSiteDef def, string flag, string who)
        {
            res.FoundDiscovery = true;
            res.FoundSupplies = true;
            res.DiscoveryFlag = flag;

            switch (flag)
            {
                case "exp_creek_traps":
                    res.DiscoveryTitle = "Old snare cache";
                    res.FoodGain = 2;
                    res.MoraleDelta = 2;
                    res.ReportText = who + " follows the willow bank along Frozen Creek and spots brass wire glinting under the roots. A forgotten trapper's box yields three frozen hares and a coil of snare line. The camp eats well from the find.";
                    res.LogLine = who + " discovers an old snare cache at Frozen Creek (+2 food).";
                    break;

                case "exp_bus_medicine":
                    res.DiscoveryTitle = "Driver's first-aid kit";
                    res.FoodGain = 1;
                    res.MoraleDelta = 3;
                    res.HealSick = true;
                    res.ReportText = who + " pries open the metal lockbox behind the Stranded Bus driver's seat. Inside are sealed fever tablets, clean gauze, and two foil ration bars left from the autumn run. It is the best luck the camp has seen since the pass closed.";
                    res.LogLine = who + " recovers a first-aid kit from the Stranded Bus (+1 food, medicine).";
                    break;

                case "exp_ranger_map":
                    res.DiscoveryTitle = "Pass topo map";
                    res.WoodGain = 1;
                    res.MoraleDelta = 3;
                    res.ReportText = who + " forces the warped door of the Ranger Station and pulls a waterproof topographic map from the corkboard. Pencil marks trace every logging spur, shelter, and the old adit above the ridge. Finding supplies out here just got easier.";
                    res.LogLine = who + " finds the Ironwood Pass topo map at the Ranger Station (+1 wood).";
                    break;

                case "exp_ranger_radio":
                    res.DiscoveryTitle = "Spare radio tube";
                    res.FoodGain = 1;
                    res.MoraleDelta = 4;
                    res.ReportText = who + " searches the Ranger Station cabinet and finds a boxed vacuum tube and dry-cell pack wrapped in oilcloth. Alongside two cans of beans, it is enough to bring a dead forestry radio back to life. Hope feels closer on the table tonight.";
                    res.LogLine = who + " salvages a spare radio tube at the Ranger Station (+1 food).";
                    break;

                case "exp_lodge_signs":
                    res.DiscoveryTitle = "Signs of survivors";
                    res.FoodGain = 2;
                    res.MoraleDelta = 6;
                    res.BondDelta = 4;
                    res.ReportText = who + " picks through the Collapsed Ski Lodge and finds fresh bootprints leading south, plus a chalk note on the ski-rack: 'Six of us made the lower road — left soup tins by the hearth.' Nobody else died under that roof. The news lifts every shoulder at camp.";
                    res.LogLine = who + " finds signs of other survivors and supplies at the Ski Lodge (+2 food, +morale).";
                    break;

                case "exp_mine_coal":
                    res.DiscoveryTitle = "Coal scuttle";
                    res.WoodGain = 3;
                    res.WarmthDelta = 8;
                    res.MoraleDelta = 3;
                    res.ReportText = who + " edges twenty feet into the Old Mine adit with a shielded lantern and hauls out a riveted coal scuttle and dry cribbing beams. The black anthracite burns twice as hot as green pine. Tonight the stove hums like an iron kettle.";
                    res.LogLine = who + " hauls coal and dry timber from the Old Mine (+3 wood, +8 warmth).";
                    break;

                default:
                    res.DiscoveryTitle = def.DiscoveryTitle;
                    res.FoodGain = 2;
                    res.ReportText = who + " finds a dry cache at " + def.Name + " and packs it home before dusk.";
                    res.LogLine = who + " finds supplies at " + def.Name + ".";
                    break;
            }
        }

        static void ApplySupplyFind(ExpeditionResult res, ExpeditionSiteDef def, string who, SeededRng rng, bool stormScoutOnly, int alt = 0)
        {
            bool preferWood = stormScoutOnly || def.Id == ExpeditionSite.OldMine || rng.Chance(48);
            int foodSpan = Math.Max(0, def.FoodMax - def.FoodMin);
            int woodSpan = Math.Max(0, def.WoodMax - def.WoodMin);

            if (preferWood)
            {
                res.WoodGain = def.WoodMin + (woodSpan > 0 ? rng.Next(woodSpan + 1) : 0);
                if (!stormScoutOnly && (def.Id == ExpeditionSite.SkiLodge || def.Id == ExpeditionSite.RangerStation) && rng.Chance(40))
                {
                    res.FoodGain = 1;
                }
            }
            else
            {
                res.FoodGain = def.FoodMin + (foodSpan > 0 ? rng.Next(foodSpan + 1) : 0);
                if (def.Id == ExpeditionSite.OldMine)
                {
                    res.WoodGain = 2;
                }
            }

            switch (def.Id)
            {
                case ExpeditionSite.FrozenCreek:
                    if (alt == 1)
                    {
                        res.ReportText = res.FoodGain > 0
                            ? who + " traces animal tracks along the south bank of Frozen Creek and uncovers a hollow stump packed with winter-sweet rosehips and dried nuts. Small weight in the canvas bag, big relief at supper."
                            : who + " pries sun-bleached cedar limbs free from a beaver dam on Frozen Creek. The bark flakes off dry in the cold, promising bright coals tonight.";
                    }
                    else
                    {
                        res.ReportText = res.FoodGain > 0
                            ? who + " follows the iced-over bend at Frozen Creek and breaks out rosehips and frozen trout trapped in a shallow eddy. The trail back stays firm underfoot, and the pack feels honest against the cold."
                            : who + " drags seasoned alder driftwood off the gravel bar at Frozen Creek before the wind shifts. The branches are dry as bone and split cleanly for tonight's hearth.";
                    }
                    break;
                case ExpeditionSite.StrandedBus:
                    res.ReportText = res.FoodGain > 0
                        ? who + " climbs through the snow-banked doors of the Stranded Bus and checks the overhead racks. A canvas weekender holds tinned crackers and dried apples that never froze through. The seats sit silent under rime frost."
                        : who + " strips splintered luggage slats and dry seat-back plywood from the Stranded Bus. Every trip out to the highway bend is colder than the last, but the stove needs fuel.";
                    break;
                case ExpeditionSite.RangerStation:
                    res.ReportText = res.FoodGain > 0
                        ? who + " works the snow drift clear of the Ranger Station porch and checks the high pantry shelves. A few dented tins of stew survived the mice and the frost. The ledger on the desk still reads November."
                        : who + " hauls stacked cordwood from the Ranger Station woodshed under a grey ridge sky. Whoever ran the post last autumn cut straight oak, and it burns slow.";
                    break;
                case ExpeditionSite.SkiLodge:
                    res.ReportText = res.FoodGain > 0
                        ? who + " squeezes beneath a tilted roof truss at the Collapsed Ski Lodge and reaches the kitchen shelves. Canned peaches, oatmeal, and salt pork fill the rucksack before the rafters creak overhead."
                        : who + " pries dry tongue-and-groove pine from the Collapsed Ski Lodge vestibule. The snow load groans above the lobby, so " + who + " packs fast and heads back before dusk.";
                    break;
                case ExpeditionSite.OldMine:
                    res.ReportText = who + " carries a hooded lantern past the frosted timbers of the Old Mine portal. Stacked cribbing wood and a crate of dusty miner's tins sit untouched beside the ore rail, cold as iron but dry.";
                    break;
            }

            if (res.FoodGain > 0 && res.WoodGain > 0)
            {
                res.LogLine = who + " returns from " + def.Name + " with " + res.FoodGain + " food and " + res.WoodGain + " wood.";
            }
            else if (res.FoodGain > 0)
            {
                res.LogLine = who + " returns from " + def.Name + " with " + res.FoodGain + " food.";
            }
            else
            {
                res.LogLine = who + " returns from " + def.Name + " with " + res.WoodGain + " wood.";
            }
        }

        static string BuildEmptyReport(ExpeditionSite site, string who, bool stormScoutOnly, int alt = 0)
        {
            string weather = stormScoutOnly ? " in blowing whiteout" : " under a flat winter sky";
            switch (site)
            {
                case ExpeditionSite.FrozenCreek:
                    return who + " combs the banks of Frozen Creek" + weather + ", but fresh snow has buried every snag and thicket. At least the trail stays marked for tomorrow.";
                case ExpeditionSite.StrandedBus:
                    return who + " checks the Stranded Bus" + weather + " and finds the luggage bay drifted shut to the wheel wells. Nothing worth prying loose before dark.";
                case ExpeditionSite.RangerStation:
                    return who + " reaches the Ranger Station" + weather + ", only to find the outer shed iced solid and the pantry bare. " + who + " notes the wind direction and heads back to camp.";
                case ExpeditionSite.SkiLodge:
                    return who + " circles the Collapsed Ski Lodge" + weather + ", where a fresh roof slide blocks the kitchen doorway. Too risky to dig through alone, so " + who + " turns back empty-handed.";
                default:
                    return who + " peers into the Old Mine" + weather + ", where black ice coats the entrance rail and loose shale rattles above the collar. " + who + " plays it safe and comes home.";
            }
        }

        static string BuildInjuryTail(ExpeditionSite site, string who)
        {
            switch (site)
            {
                case ExpeditionSite.FrozenCreek:
                    return who + " slips on shelf ice near the bank and bruises a knee on the climb back.";
                case ExpeditionSite.StrandedBus:
                    return "A rusted step-plate gives way on the exit, leaving " + who + " scraped and stiff from the cold.";
                case ExpeditionSite.RangerStation:
                    return "A gust slams the frozen porch shutter against " + who + "'s shoulder on the way out.";
                case ExpeditionSite.SkiLodge:
                    return "A loose ceiling shingle shears off the eaves and clips " + who + " on the retreat.";
                default:
                    return "Shale shifts under " + who + "'s boot inside the adit, bruising ribs on the scramble out.";
            }
        }

        static string FirstName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "The scout";
            int sp = fullName.IndexOf(' ');
            return sp > 0 ? fullName.Substring(0, sp) : fullName;
        }
    }
}
