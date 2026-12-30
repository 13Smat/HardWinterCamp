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
        OldMine = 4,
        // Spring (Days 21-45)
        FloodedLoggingRoad = 5,
        AbandonedOrchard = 6,
        WashoutBridge = 7,
        // Summer (Days 46-70)
        FireLookout = 8,
        DownstreamHomestead = 9,
        DryTimberBurn = 10,
        // Autumn (Days 71-95)
        AutumnHuntingGrounds = 11,
        SkiLodgeAutumn = 12,
        OldMineAutumn = 13,
        ValleyRoadCache = 14
    }

    public sealed class ExpeditionSiteDef
    {
        public ExpeditionSite Id;
        public Season Season = Season.Winter;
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
        public string SiteName = "";
        public bool FoundSupplies;
        public bool FoundDiscovery;
        public string DiscoveryFlag = "";
        public string DiscoveryTitle = "";
        public int FoodGain;
        public int WoodGain;
        public int WarmthDelta;
        public int MoraleDelta;
        public int BondDelta;
        public bool HealSick;
        public bool Injured;
        public int InjuryDamage;
        public string ReportText = "";
        public string LogLine = "";
    }

    /// <summary>
    /// Grounded seasonal expedition destinations across all four seasons:
    /// Winter (5 sites), Spring (3 sites), Summer (3 sites), Autumn (4 sites including thawed Lodge and dry Mine revisits).
    /// Pure C# simulation data and resolution, zero UnityEngine dependencies.
    /// </summary>
    public static class ExpeditionCatalog
    {
        public static readonly ExpeditionSiteDef[] Sites =
        {
            // --- WINTER (Days 1-20) ---
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.FrozenCreek,
                Season = Season.Winter,
                Name = "Frozen Creek",
                ShortName = "Creek",
                UnlockDay = 1,
                RiskLabel = "Low risk",
                RewardSummary = "Driftwood, rosehips, old trap cache",
                FindChance = 56,
                InjuryChance = 7,
                InjuryDamage = 8,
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
                Season = Season.Winter,
                Name = "Stranded Bus",
                ShortName = "Bus",
                UnlockDay = 3,
                RiskLabel = "Low-mod risk",
                RewardSummary = "Tinned food, seat-wood, driver's first-aid kit",
                FindChance = 50,
                InjuryChance = 13,
                InjuryDamage = 10,
                FoodMin = 1,
                FoodMax = 3,
                WoodMin = 1,
                WoodMax = 2,
                DiscoveryFlag = "exp_bus_medicine",
                DiscoveryTitle = "Driver's first-aid kit"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.RangerStation,
                Season = Season.Winter,
                Name = "Ranger Station",
                ShortName = "Ranger",
                UnlockDay = 5,
                RiskLabel = "Moderate risk",
                RewardSummary = "Rations, firewood, pass topo map, radio tube",
                FindChance = 48,
                InjuryChance = 18,
                InjuryDamage = 12,
                FoodMin = 1,
                FoodMax = 3,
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
                Season = Season.Winter,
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
                Season = Season.Winter,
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
            },

            // --- SPRING (Days 21-45) ---
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.FloodedLoggingRoad,
                Season = Season.Spring,
                Name = "Flooded Logging Road",
                ShortName = "Log Rd",
                UnlockDay = 21,
                RiskLabel = "Low-mod risk",
                RewardSummary = "Milled deck planks, culvert tools, mudslide risk",
                FindChance = 54,
                InjuryChance = 12,
                InjuryDamage = 10,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 2,
                WoodMax = 4,
                DiscoveryFlag = "exp_spring_culvert_tools",
                DiscoveryTitle = "Foreman's tool chest"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.AbandonedOrchard,
                Season = Season.Spring,
                Name = "Abandoned Orchard",
                ShortName = "Orchard",
                UnlockDay = 23,
                RiskLabel = "Low risk",
                RewardSummary = "Wild greens, orchard root cellar, pruned applewood",
                FindChance = 58,
                InjuryChance = 8,
                InjuryDamage = 8,
                FoodMin = 2,
                FoodMax = 3,
                WoodMin = 1,
                WoodMax = 2,
                DiscoveryFlag = "exp_spring_orchard_cellar",
                DiscoveryTitle = "Orchard root cellar"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.WashoutBridge,
                Season = Season.Spring,
                Name = "Washout Bridge",
                ShortName = "Bridge",
                UnlockDay = 28,
                RiskLabel = "Mod-high risk",
                RewardSummary = "Stranded county van, bridge timbers, first-aid crate",
                FindChance = 48,
                InjuryChance = 21,
                InjuryDamage = 13,
                FoodMin = 2,
                FoodMax = 3,
                WoodMin = 2,
                WoodMax = 3,
                DiscoveryFlag = "exp_spring_bridge_meds",
                DiscoveryTitle = "County first-aid crate"
            },

            // --- SUMMER (Days 46-70) ---
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.FireLookout,
                Season = Season.Summer,
                Name = "Fire Lookout",
                ShortName = "Lookout",
                UnlockDay = 46,
                RiskLabel = "Moderate risk",
                RewardSummary = "Ridge rations, weather log, heat & smoke exposure",
                FindChance = 50,
                InjuryChance = 16,
                InjuryDamage = 11,
                FoodMin = 1,
                FoodMax = 3,
                WoodMin = 1,
                WoodMax = 3,
                DiscoveryFlag = "exp_summer_lookout_log",
                DiscoveryTitle = "Lookout weather log"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.DownstreamHomestead,
                Season = Season.Summer,
                Name = "Downstream Homestead",
                ShortName = "Homestead",
                UnlockDay = 48,
                RiskLabel = "Low-mod risk",
                RewardSummary = "River-post produce, curing salt, valley trade",
                FindChance = 56,
                InjuryChance = 11,
                InjuryDamage = 9,
                FoodMin = 2,
                FoodMax = 4,
                WoodMin = 1,
                WoodMax = 2,
                DiscoveryFlag = "exp_summer_trade_salt",
                DiscoveryTitle = "Curing salt & seed sacks"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.DryTimberBurn,
                Season = Season.Summer,
                Name = "Dry Timber Burn",
                ShortName = "Burn Scar",
                UnlockDay = 54,
                RiskLabel = "High risk",
                RewardSummary = "Seasoned standing pine, crosscut blade, widowmaker hazard",
                FindChance = 46,
                InjuryChance = 24,
                InjuryDamage = 14,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 3,
                WoodMax = 4,
                DiscoveryFlag = "exp_summer_burn_saw",
                DiscoveryTitle = "Crosscut saw blade"
            },

            // --- AUTUMN (Days 71-95) ---
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.AutumnHuntingGrounds,
                Season = Season.Autumn,
                Name = "High-Bench Hunting Grounds",
                ShortName = "Hunt Grd",
                UnlockDay = 71,
                RiskLabel = "Moderate risk",
                RewardSummary = "Elk & grouse meat for curing, steep scree risk",
                FindChance = 52,
                InjuryChance = 16,
                InjuryDamage = 12,
                FoodMin = 2,
                FoodMax = 4,
                WoodMin = 1,
                WoodMax = 2,
                DiscoveryFlag = "exp_autumn_elk_cache",
                DiscoveryTitle = "High-bench elk harvest"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.SkiLodgeAutumn,
                Season = Season.Autumn,
                Name = "Ski Lodge (Thawed Cellar)",
                ShortName = "Lodge",
                UnlockDay = 73,
                RiskLabel = "Mod-high risk",
                RewardSummary = "Lower cellar stores, wool blankets, rotted-joist hazard",
                FindChance = 48,
                InjuryChance = 22,
                InjuryDamage = 13,
                FoodMin = 2,
                FoodMax = 4,
                WoodMin = 2,
                WoodMax = 3,
                DiscoveryFlag = "exp_autumn_lodge_pantry",
                DiscoveryTitle = "Lower cellar pantry"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.OldMineAutumn,
                Season = Season.Autumn,
                Name = "Old Mine (Dry Adit)",
                ShortName = "Mine",
                UnlockDay = 77,
                RiskLabel = "High risk",
                RewardSummary = "Deep coal seam & dry cribbing, blackdamp hazard",
                FindChance = 46,
                InjuryChance = 26,
                InjuryDamage = 15,
                FoodMin = 1,
                FoodMax = 2,
                WoodMin = 3,
                WoodMax = 5,
                DiscoveryFlag = "exp_autumn_mine_seam",
                DiscoveryTitle = "Deep coal seam"
            },
            new ExpeditionSiteDef
            {
                Id = ExpeditionSite.ValleyRoadCache,
                Season = Season.Autumn,
                Name = "Pass Road Salt Shed",
                ShortName = "Pass Rd",
                UnlockDay = 82,
                RiskLabel = "Low-mod risk",
                RewardSummary = "County winter supplies, dry slats, first-aid kit",
                FindChance = 54,
                InjuryChance = 13,
                InjuryDamage = 10,
                FoodMin = 2,
                FoodMax = 3,
                WoodMin = 2,
                WoodMax = 3,
                DiscoveryFlag = "exp_autumn_road_kit",
                DiscoveryTitle = "Winter road crew kit"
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

        /// <summary>Returns the 3-5 expedition sites belonging to the given season.</summary>
        public static ExpeditionSiteDef[] SitesForSeason(Season season)
        {
            var list = new List<ExpeditionSiteDef>();
            for (int i = 0; i < Sites.Length; i++)
            {
                if (Sites[i].Season == season)
                {
                    list.Add(Sites[i]);
                }
            }
            if (list.Count == 0)
            {
                list.Add(Sites[0]);
            }
            return list.ToArray();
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
            if (site == ExpeditionSite.WashoutBridge && state != null && state.HasFlag("exp_spring_culvert_tools"))
            {
                day = 25;
            }
            if (site == ExpeditionSite.DryTimberBurn && state != null && state.HasFlag("exp_summer_lookout_log"))
            {
                day = 51;
            }
            if (site == ExpeditionSite.OldMineAutumn && state != null && (state.HasFlag("exp_autumn_lodge_pantry") || state.HasFlag("exp_ranger_map")))
            {
                day = 75;
            }
            return day;
        }

        public static bool IsUnlocked(ExpeditionSite site, GameState state)
        {
            int day = state != null ? state.Day : 1;
            ExpeditionSiteDef def = Get(site);
            Season currentSeason = SeasonCalendar.SeasonForDay(day);
            if (def.Season != currentSeason)
            {
                return false;
            }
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
            ExpeditionSiteDef[] seasonSites = SitesForSeason(SeasonCalendar.SeasonForDay(state.Day));
            for (int i = 0; i < seasonSites.Length; i++)
            {
                if (IsUnlocked(seasonSites[i].Id, state))
                {
                    return seasonSites[i].Id;
                }
            }
            return seasonSites[0].Id;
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
                case "6":
                case "logrd":
                case "logroad":
                case "loggingroad":
                case "floodedloggingroad":
                    site = ExpeditionSite.FloodedLoggingRoad;
                    return true;
                case "7":
                case "orchard":
                case "abandonedorchard":
                    site = ExpeditionSite.AbandonedOrchard;
                    return true;
                case "8":
                case "bridge":
                case "washout":
                case "washoutbridge":
                    site = ExpeditionSite.WashoutBridge;
                    return true;
                case "9":
                case "lookout":
                case "firelookout":
                    site = ExpeditionSite.FireLookout;
                    return true;
                case "10":
                case "homestead":
                case "tradingpost":
                case "downstreamhomestead":
                    site = ExpeditionSite.DownstreamHomestead;
                    return true;
                case "11":
                case "burn":
                case "burnscar":
                case "drytimberburn":
                    site = ExpeditionSite.DryTimberBurn;
                    return true;
                case "12":
                case "hunt":
                case "huntgrd":
                case "hunting":
                case "huntinggrounds":
                case "autumnhuntinggrounds":
                    site = ExpeditionSite.AutumnHuntingGrounds;
                    return true;
                case "13":
                case "autumnlodge":
                case "skilodgeautumn":
                case "thawedlodge":
                case "lodge2":
                    site = ExpeditionSite.SkiLodgeAutumn;
                    return true;
                case "14":
                case "autumnmine":
                case "oldmineautumn":
                case "drymine":
                case "mine2":
                    site = ExpeditionSite.OldMineAutumn;
                    return true;
                case "15":
                case "passrd":
                case "passroad":
                case "saltshed":
                case "valleyroadcache":
                    site = ExpeditionSite.ValleyRoadCache;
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
            bool hasSunGear = state != null && state.HasTool(CraftItemId.SunHatAndCanteen);
            bool hasBow = state != null && state.HasTool(CraftItemId.HuntingBow);
            bool hasWarmGear = state != null && state.HasTool(CraftItemId.WarmClothing);
            bool hasAxe = state != null && state.HasTool(CraftItemId.AxeUpgrade);

            int findChance = def.FindChance + (pathfinder ? 15 : 0) + (hasMap ? 8 : 0);
            if (def.Season == Season.Winter && hasShoes) findChance += 15;
            if (def.Season == Season.Summer && hasSunGear) findChance += 10;
            if (def.Id == ExpeditionSite.AutumnHuntingGrounds && hasBow) findChance += 15;
            if (stormScoutOnly) findChance -= 10;
            if (findChance < 22) findChance = 22;
            if (findChance > 92) findChance = 92;

            int injuryChance = def.InjuryChance - (pathfinder ? 5 : 0) + (stormScoutOnly ? 10 : 0);
            if (hasMap && def.Id != ExpeditionSite.FrozenCreek) injuryChance -= 3;
            if (def.Season == Season.Winter && hasShoes) injuryChance /= 2;
            if (def.Season == Season.Summer && hasSunGear) injuryChance /= 2;
            if (def.Season == Season.Autumn && hasWarmGear) injuryChance -= 4;
            if (stormScoutOnly && (def.Id == ExpeditionSite.FireLookout || def.Id == ExpeditionSite.DryTimberBurn))
            {
                injuryChance += 6;
            }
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
                ApplySupplyFind(res, def, who, rng, stormScoutOnly, alt, hasAxe, hasBow);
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
            else if (site == ExpeditionSite.FloodedLoggingRoad && state.HasFlag("exp_spring_culvert_tools"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.SpringRoadLedger))
                {
                    flag = ExpeditionPayoffs.SpringRoadLedger;
                    text = "Tucked inside a tin culvert tube " + who + " finds a laminated county road tally from 1998 listing every bridge weight limit and timber landing down to the valley floor.";
                }
            }
            else if (site == ExpeditionSite.AbandonedOrchard && state.HasFlag("exp_spring_orchard_cellar"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.SpringOrchardAlmanac))
                {
                    flag = ExpeditionPayoffs.SpringOrchardAlmanac;
                    text = "On a dry cellar rafter " + who + " finds a grease-stained orchard almanac with marginal notes in careful cursive: pruning dates, frost pockets, and a recipe for autumn cider.";
                }
            }
            else if (site == ExpeditionSite.FireLookout && state.HasFlag("exp_summer_lookout_log"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.SummerLookoutCompass))
                {
                    flag = ExpeditionPayoffs.SummerLookoutCompass;
                    text = "Under the map table in the lookout cab " + who + " salvages a brass sighting compass still swinging true north through the summer haze.";
                }
            }
            else if (site == ExpeditionSite.DownstreamHomestead && state.HasFlag("exp_summer_trade_salt"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.SummerHomesteadNote))
                {
                    flag = ExpeditionPayoffs.SummerHomesteadNote;
                    text = "Pinned to the homestead porch post " + who + " finds a chalked note from a valley neighbor: 'Good water at the bend. Leave a lantern on if you winter up top.'";
                }
            }
            else if (site == ExpeditionSite.SkiLodgeAutumn && state.HasFlag("exp_autumn_lodge_pantry"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.AutumnLodgeBell))
                {
                    flag = ExpeditionPayoffs.AutumnLodgeBell;
                    text = "Beside the thawed cellar stairs " + who + " pulls a tarnished brass desk bell out of the silt. One tap sends a clear ring across the quiet clearing.";
                }
            }
            else if (site == ExpeditionSite.OldMineAutumn && state.HasFlag("exp_autumn_mine_seam"))
            {
                if (!state.HasFlag(ExpeditionPayoffs.AutumnMineLantern))
                {
                    flag = ExpeditionPayoffs.AutumnMineLantern;
                    text = "Hanging from a dry roof bolt " + who + " recovers an intact brass carbide lantern with a spare flint wheel—built to outlast any winter on the ridge.";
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
                    res.ReportText = who + " pulls a waxed USGS topo map from the Ranger Station desk, every logging spur and mine adit penciled in red. The Old Mine trail is now clear on paper, and every march out from camp is safer for it.";
                    res.LogLine = who + " recovers the pass topo map at the Ranger Station (Old Mine route charted).";
                    break;

                case "exp_ranger_radio":
                    res.DiscoveryTitle = "Spare radio tube";
                    res.FoodGain = 1;
                    res.MoraleDelta = 2;
                    res.ReportText = who + " finds a cardboard box marked 'VHF SPARES' in the Ranger Station supply closet—two intact glass tubes wrapped in corrugated paper, plus a tin of coffee beans. Clara's radio will pull a cleaner signal now.";
                    res.LogLine = who + " brings back a spare radio tube from the Ranger Station (+1 food, better reception).";
                    break;

                case "exp_lodge_signs":
                    res.DiscoveryTitle = "Signs of survivors";
                    res.FoodGain = 2;
                    res.MoraleDelta = 5;
                    res.BondDelta = 3;
                    res.ReportText = who + " finds cold ash in the Collapsed Ski Lodge fireplace and a chalk line on the mantel: 'Headed south toward the highway—left two crates in the pantry.' Someone else held out here, and left you the rest of their tins.";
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

                // --- SPRING DISCOVERIES ---
                case "exp_spring_culvert_tools":
                    res.DiscoveryTitle = "Foreman's tool chest";
                    res.WoodGain = 3;
                    res.MoraleDelta = 2;
                    res.ReportText = who + " drags a mud-caked steel tool chest out of the culvert along the Flooded Logging Road. Inside are iron dogs, wedges, and stacked deck planks—enough sound timber and hardware to open the Washout Bridge approach early.";
                    res.LogLine = who + " salvages a foreman's tool chest on the Flooded Logging Road (+3 wood, Washout Bridge charted).";
                    break;

                case "exp_spring_orchard_cellar":
                    res.DiscoveryTitle = "Orchard root cellar";
                    res.FoodGain = 3;
                    res.MoraleDelta = 3;
                    res.BondDelta = 2;
                    res.ReportText = who + " lifts the rotted bulkhead doors at the Abandoned Orchard and climbs down into a dry stone root cellar. Shelves of waxed-lid apple butter and pickled beans survived the freeze untouched.";
                    res.LogLine = who + " uncovers sealed preserves in the Abandoned Orchard root cellar (+3 food, +morale).";
                    break;

                case "exp_spring_bridge_meds":
                    res.DiscoveryTitle = "County first-aid crate";
                    res.FoodGain = 2;
                    res.MoraleDelta = 3;
                    res.HealSick = true;
                    res.ReportText = who + " inches onto the tilted abutment at Washout Bridge and hauls an orange county first-aid crate out of a stranded road van. Clean bandages, antiseptic, and vacuum-packed trail lunches fill the pack.";
                    res.LogLine = who + " recovers a county first-aid crate at Washout Bridge (+2 food, medicine).";
                    break;

                // --- SUMMER DISCOVERIES ---
                case "exp_summer_lookout_log":
                    res.DiscoveryTitle = "Lookout weather log";
                    res.FoodGain = 2;
                    res.WoodGain = 1;
                    res.MoraleDelta = 3;
                    res.ReportText = who + " climbs the creaking stairs of the Fire Lookout and unlocks the steel cab. Alongside two sealed MRE cases sits the ranger's wind-and-burn map, marking safe standing timber along the Dry Timber Burn.";
                    res.LogLine = who + " brings back the Fire Lookout weather log (+2 food, +1 wood, Burn Scar charted).";
                    break;

                case "exp_summer_trade_salt":
                    res.DiscoveryTitle = "Curing salt & seed sacks";
                    res.FoodGain = 3;
                    res.MoraleDelta = 3;
                    res.BondDelta = 2;
                    res.ReportText = who + " meets an old river hand at the Downstream Homestead porch and trades sharpened pegs for two burlap sacks of coarse curing salt, dried corn, and garden squash. The camp kitchen smells like summer tonight.";
                    res.LogLine = who + " trades for curing salt and produce at Downstream Homestead (+3 food, +bond).";
                    break;

                case "exp_summer_burn_saw":
                    res.DiscoveryTitle = "Crosscut saw blade";
                    res.WoodGain = 4;
                    res.MoraleDelta = 2;
                    res.ReportText = who + " works carefully along the edge of the Dry Timber Burn and spots a six-foot timberman's crosscut saw leaning against a charred stump, its teeth still oiled. Four clean lengths of seasoned pine come back strapped to the pack frame.";
                    res.LogLine = who + " salvages a crosscut saw and seasoned pine from Dry Timber Burn (+4 wood).";
                    break;

                // --- AUTUMN DISCOVERIES ---
                case "exp_autumn_elk_cache":
                    res.DiscoveryTitle = "High-bench elk harvest";
                    res.FoodGain = 4;
                    res.MoraleDelta = 3;
                    res.BondDelta = 2;
                    res.ReportText = who + " tracks a lone bull along the willow bench of the High-Bench Hunting Grounds and makes a clean shot before the frost wind rises. Hauling the quartered meat back takes until dusk, and the smokehouse racks sag with winter security.";
                    res.LogLine = who + " brings in a high-bench elk harvest (+4 food, +morale).";
                    break;

                case "exp_autumn_lodge_pantry":
                    res.DiscoveryTitle = "Lower cellar pantry";
                    res.FoodGain = 3;
                    res.WoodGain = 2;
                    res.MoraleDelta = 3;
                    res.BondDelta = 2;
                    res.ReportText = who + " descends into the Ski Lodge's lower cellar—buried under six feet of ice all winter, now dry after the summer thaw. Unopened crates of tinned ham, rolled oats, and dry cellar shelving fill two pack-loads.";
                    res.LogLine = who + " clears the thawed Ski Lodge cellar pantry (+3 food, +2 wood).";
                    break;

                case "exp_autumn_mine_seam":
                    res.DiscoveryTitle = "Deep coal seam";
                    res.WoodGain = 5;
                    res.WarmthDelta = 6;
                    res.MoraleDelta = 3;
                    res.ReportText = who + " follows the dry rail sixty feet into the Old Mine before the autumn freeze seals it again, levering out heavy sacks of lump coal and sound hemlock cribbing. The stove will not starve when November hits.";
                    res.LogLine = who + " hauls a deep coal seam load from the Old Mine (+5 wood, +6 warmth).";
                    break;

                case "exp_autumn_road_kit":
                    res.DiscoveryTitle = "Winter road crew kit";
                    res.FoodGain = 2;
                    res.WoodGain = 2;
                    res.MoraleDelta = 2;
                    res.HealSick = true;
                    res.ReportText = who + " checks the Pass Road Salt Shed before the county plows return and finds an unlocked emergency bin: dry kindling slats, sealed coffee and stew tins, and a fresh road-crew medical roll.";
                    res.LogLine = who + " salvages a winter road crew kit from the Pass Road Salt Shed (+2 food, +2 wood, medicine).";
                    break;

                default:
                    res.DiscoveryTitle = def.DiscoveryTitle;
                    res.FoodGain = 2;
                    res.ReportText = who + " finds a dry cache at " + def.Name + " and packs it home before dusk.";
                    res.LogLine = who + " finds supplies at " + def.Name + ".";
                    break;
            }
        }

        static void ApplySupplyFind(ExpeditionResult res, ExpeditionSiteDef def, string who, SeededRng rng, bool stormScoutOnly, int alt = 0, bool hasAxe = false, bool hasBow = false)
        {
            bool woodHeavy = def.Id == ExpeditionSite.OldMine || def.Id == ExpeditionSite.FloodedLoggingRoad || def.Id == ExpeditionSite.DryTimberBurn || def.Id == ExpeditionSite.OldMineAutumn;
            bool foodHeavy = def.Id == ExpeditionSite.AbandonedOrchard || def.Id == ExpeditionSite.DownstreamHomestead || def.Id == ExpeditionSite.AutumnHuntingGrounds;
            bool preferWood = stormScoutOnly || woodHeavy || (!foodHeavy && rng.Chance(48));
            int foodSpan = Math.Max(0, def.FoodMax - def.FoodMin);
            int woodSpan = Math.Max(0, def.WoodMax - def.WoodMin);

            if (preferWood)
            {
                res.WoodGain = def.WoodMin + (woodSpan > 0 ? rng.Next(woodSpan + 1) : 0);
                if (hasAxe && (def.Id == ExpeditionSite.FloodedLoggingRoad || def.Id == ExpeditionSite.DryTimberBurn || def.Id == ExpeditionSite.OldMineAutumn))
                {
                    res.WoodGain += 1;
                }
                if (!stormScoutOnly && (def.Id == ExpeditionSite.SkiLodge || def.Id == ExpeditionSite.RangerStation || def.Id == ExpeditionSite.WashoutBridge || def.Id == ExpeditionSite.SkiLodgeAutumn || def.Id == ExpeditionSite.ValleyRoadCache) && rng.Chance(40))
                {
                    res.FoodGain = 1;
                }
            }
            else
            {
                res.FoodGain = def.FoodMin + (foodSpan > 0 ? rng.Next(foodSpan + 1) : 0);
                if (hasBow && def.Id == ExpeditionSite.AutumnHuntingGrounds)
                {
                    res.FoodGain += 1;
                }
                if (def.Id == ExpeditionSite.OldMine || def.Id == ExpeditionSite.OldMineAutumn)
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
                        ? who + " works the jammed latch on the Ranger Station pantry and clears the back shelf: rolled oats, peanut butter, and wax-sealed candles. The building smells of cold cedar and old paper."
                        : who + " loads dry stacked birch from beneath the Ranger Station porch eaves. The rangers stacked it for a season they never got to finish.";
                    break;
                case ExpeditionSite.SkiLodge:
                    res.ReportText = res.FoodGain > 0
                        ? who + " squeezes beneath a tilted roof truss at the Collapsed Ski Lodge and reaches the kitchen shelves. Canned peaches, oatmeal, and salt pork fill the rucksack before the rafters creak overhead."
                        : who + " pries dry tongue-and-groove pine from the Collapsed Ski Lodge vestibule. The snow load groans above the lobby, so " + who + " packs fast and heads back before dusk.";
                    break;
                case ExpeditionSite.OldMine:
                    res.ReportText = who + " carries a hooded lantern past the frosted timbers of the Old Mine portal. Stacked cribbing wood and a crate of dusty miner's tins sit untouched beside the ore rail, cold as iron but dry.";
                    break;

                // --- SPRING ---
                case ExpeditionSite.FloodedLoggingRoad:
                    res.ReportText = res.WoodGain > 0
                        ? who + " hauls sound bridge planks and stacked fir poles off the Flooded Logging Road shoulder before the runoff undercuts the bank. Mud cakes the boots, but the lumber is straight and dry inside."
                        : who + " checks a logger's dry box along the Flooded Logging Road and packs home sealed coffee tins and hardtack left above the high-water mark.";
                    break;
                case ExpeditionSite.AbandonedOrchard:
                    res.ReportText = res.FoodGain > 0
                        ? who + " fills a canvas sack at the Abandoned Orchard with wild ramps, wintered-over apples from the mulch, and dandelion greens pushing through the thaw."
                        : who + " trims deadfall applewood limbs from the Abandoned Orchard rows—dense, sweet-burning wood that holds coals twice as long as spruce.";
                    break;
                case ExpeditionSite.WashoutBridge:
                    res.ReportText = res.FoodGain > 0
                        ? who + " reaches the tilted supply van above Washout Bridge and salvages waterproof cases of tinned soup and oats along with sound guardrail timbers."
                        : who + " pulls heavy creosote-free deck beams and dry bracing off the Washout Bridge approach while the snowmelt roars below.";
                    break;

                // --- SUMMER ---
                case ExpeditionSite.FireLookout:
                    res.ReportText = res.FoodGain > 0
                        ? who + " checks the Fire Lookout's lower supply locker and packs down sealed trail rations and dried fruit left by last summer's spotters."
                        : who + " gathers sun-baked lodgepole deadfall stacked along the Fire Lookout switchbacks, dry as tinder under the August sky.";
                    break;
                case ExpeditionSite.DownstreamHomestead:
                    res.ReportText = res.FoodGain > 0
                        ? who + " walks down to the Downstream Homestead river bend and returns with fresh garden beans, smoked trout, and cornmeal traded from the valley landing."
                        : who + " bundles seasoned river-bar cottonwood and split fence rails offered at the Downstream Homestead yard.";
                    break;
                case ExpeditionSite.DryTimberBurn:
                    res.ReportText = res.WoodGain > 0
                        ? who + " fells and bucks standing cured pine along the Dry Timber Burn edge. The bark is charred away, leaving solid, bone-dry heartwood for the camp stack."
                        : who + " gathers late-summer huckleberries and wild mushrooms sprouting along the shaded fringe of the Dry Timber Burn.";
                    break;

                // --- AUTUMN ---
                case ExpeditionSite.AutumnHuntingGrounds:
                    res.ReportText = res.FoodGain > 0
                        ? who + " works the upwind timber edge of the High-Bench Hunting Grounds and brings home a brace of spruce grouse and venison cuts ready for the smokehouse."
                        : who + " packs down dry aspen deadfall from the High-Bench Hunting Grounds ridge after the morning game slips into the draws.";
                    break;
                case ExpeditionSite.SkiLodgeAutumn:
                    res.ReportText = res.FoodGain > 0
                        ? who + " works through the thawed lower hallway of the Ski Lodge, pulling untouched jars of preserves and bulk grain sacks out of the dry storage room."
                        : who + " salvages dry wall studs and unbroken cedar siding from the Ski Lodge's thawed west wing before the first heavy snow returns.";
                    break;
                case ExpeditionSite.OldMineAutumn:
                    res.ReportText = who + " follows the dry adit timbers of the Old Mine before autumn frost seals the mouth, hauling out heavy cribbing beams and buckets of clean coal.";
                    break;
                case ExpeditionSite.ValleyRoadCache:
                    res.ReportText = res.FoodGain > 0
                        ? who + " checks the Pass Road Salt Shed and packs back surplus road-crew canned stew, oats, and dry pallet slats left stacked under the eaves."
                        : who + " strips seasoned snow-fence slats and bundled kindling from the Pass Road Salt Shed yard before the county gates close.";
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
            switch (site)
            {
                case ExpeditionSite.FrozenCreek:
                {
                    string weather = stormScoutOnly ? " in blowing whiteout" : " under a flat winter sky";
                    return who + " combs the banks of Frozen Creek" + weather + ", but fresh snow has buried every snag and thicket. At least the trail stays marked for tomorrow.";
                }
                case ExpeditionSite.StrandedBus:
                {
                    string weather = stormScoutOnly ? " in blowing whiteout" : " under a flat winter sky";
                    return who + " checks the Stranded Bus" + weather + " and finds the luggage bay drifted shut to the wheel wells. Nothing worth prying loose before dark.";
                }
                case ExpeditionSite.RangerStation:
                {
                    string weather = stormScoutOnly ? " in blowing whiteout" : " under a flat winter sky";
                    return who + " reaches the Ranger Station" + weather + ", only to find the outer shed iced solid and the pantry bare. " + who + " notes the wind direction and heads back to camp.";
                }
                case ExpeditionSite.SkiLodge:
                {
                    string weather = stormScoutOnly ? " in blowing whiteout" : " under a flat winter sky";
                    return who + " circles the Collapsed Ski Lodge" + weather + ", where a fresh roof slide blocks the kitchen doorway. Too risky to dig through alone, so " + who + " turns back empty-handed.";
                }
                case ExpeditionSite.OldMine:
                {
                    string weather = stormScoutOnly ? " in blowing whiteout" : " under a flat winter sky";
                    return who + " peers into the Old Mine" + weather + ", where black ice coats the entrance rail and loose shale rattles above the collar. " + who + " plays it safe and comes home.";
                }
                case ExpeditionSite.FloodedLoggingRoad:
                    return who + " scouts the Flooded Logging Road" + (stormScoutOnly ? " in driving spring rain" : " through ankle-deep runoff") + ", but a fresh clay slump blocks the upper landing. Better to wait for the ditch to drain.";
                case ExpeditionSite.AbandonedOrchard:
                    return who + " walks the wet rows of the Abandoned Orchard" + (stormScoutOnly ? " under cold squalls" : " under low spring clouds") + ", finding only deer-browsed shoots and waterlogged windfall. Nothing worth hauling back today.";
                case ExpeditionSite.WashoutBridge:
                    return who + " reaches Washout Bridge" + (stormScoutOnly ? " as the rain swells the gorge" : " above the roaring snowmelt") + ", where high water covers the gravel bar and cuts off the van. " + who + " turns back empty-handed.";
                case ExpeditionSite.FireLookout:
                    return who + " climbs to the Fire Lookout" + (stormScoutOnly ? " through stinging ridge smoke" : " under a glaring August sun") + ", finding the lower shed picked clean. At least the ridge line stays clear to the west.";
                case ExpeditionSite.DownstreamHomestead:
                    return who + " hikes to the Downstream Homestead" + (stormScoutOnly ? " under heavy heat and haze" : " along the low summer creek") + ", but the river landing is quiet and the trade shed locked for the day.";
                case ExpeditionSite.DryTimberBurn:
                    return who + " skirts the Dry Timber Burn" + (stormScoutOnly ? " in gusting smoke" : " in still summer heat") + ", where cracked snags groan overhead. Too unstable to drop safely alone, so " + who + " heads home.";
                case ExpeditionSite.AutumnHuntingGrounds:
                    return who + " stalks the High-Bench Hunting Grounds" + (stormScoutOnly ? " in sleet and shifting wind" : " through crisp yellowing birch") + ", spotting fresh tracks but never a clean shot before the light fades.";
                case ExpeditionSite.SkiLodgeAutumn:
                    return who + " checks the thawed Ski Lodge cellar" + (stormScoutOnly ? " in an early frost squall" : " under gray autumn clouds") + ", where damp joists sag above the back room. Too risky to push deeper today.";
                case ExpeditionSite.OldMineAutumn:
                    return who + " tests the air at the Old Mine collar" + (stormScoutOnly ? " as sleet drives across the portal" : " in the chill autumn dusk") + " and smells stale damp deeper in the drift. " + who + " backs out empty-handed.";
                default:
                    return who + " reaches the Pass Road Salt Shed" + (stormScoutOnly ? " in biting sleet" : " along the frosted grade") + ", only to find the county padlocks shut tight on the inner bins.";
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
                case ExpeditionSite.OldMine:
                    return "Shale shifts under " + who + "'s boot inside the adit, bruising ribs on the scramble out.";
                case ExpeditionSite.FloodedLoggingRoad:
                    return "Wet clay slides out from under " + who + "'s heel at the culvert, twisting an ankle in the runoff.";
                case ExpeditionSite.AbandonedOrchard:
                    return "A rotted cellar tread snaps under " + who + ", scraping a shin on the stone sill.";
                case ExpeditionSite.WashoutBridge:
                    return "Slick mossy riprap gives way above the ford, leaving " + who + " battered and chilled from the spray.";
                case ExpeditionSite.FireLookout:
                    return "Blistering sun and ridge smoke catch up on the steep switchbacks, leaving " + who + " dizzy and wrung out.";
                case ExpeditionSite.DownstreamHomestead:
                    return "Loose river cobbles roll under " + who + "'s boot at the crossing, wrenching a knee on the haul back.";
                case ExpeditionSite.DryTimberBurn:
                    return "A charred widowmaker limb drops from a snag and grazes " + who + "'s shoulder before " + who + " can clear the fall line.";
                case ExpeditionSite.AutumnHuntingGrounds:
                    return "Frost-slick scree slides on the high bench, leaving " + who + " with a bruised hip on the climb down.";
                case ExpeditionSite.SkiLodgeAutumn:
                    return "A water-rotted floor joist gives way in the thawed hallway, slamming " + who + " against the stair rail.";
                case ExpeditionSite.OldMineAutumn:
                    return "Stale air and loose roof slate force a hurried scramble out of the adit, leaving " + who + " coughing and bruised.";
                default:
                    return "Black ice on the shaded pass grade drops " + who + " hard against the shoulder guardrail.";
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
