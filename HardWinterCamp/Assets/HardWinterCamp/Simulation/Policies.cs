using System.Collections.Generic;

namespace HardWinterCamp.Simulation
{
    public interface IPlayPolicy
    {
        string Name { get; }
        void Assign(GameSim sim);
        EventChoice Choose(GameSim sim);
        string ChooseStory(GameSim sim);
    }

    public sealed class SensiblePolicy : IPlayPolicy
    {
        public string Name { get { return "sensible"; } }

        public void Assign(GameSim sim)
        {
            GameState st = sim.State;
            var workers = new List<Survivor>();
            for (int i = 0; i < st.Survivors.Count; i++)
            {
                Survivor s = st.Survivors[i];
                if (!s.Alive) continue;
                if (s.ForcedRestToday || s.Sick || s.Health < 55 || s.IsInjured() || s.Cold >= 78 || (s.IsChild && s.ConsecutiveWorkDays >= 2))
                {
                    sim.Assign(s.Id, Job.Rest);
                }
                else
                {
                    workers.Add(s);
                }
            }

            int eaters = st.LivingCount();
            sim.SetRations(st.Food < eaters ? RationLevel.Short : RationLevel.Full);
            bool isMildSeason = st.Season == Season.Spring || st.Season == Season.Summer || (st.Season == Season.Autumn && st.Day < 86);
            bool isSpring = isMildSeason;
            bool needHeat = isMildSeason ? (st.Warmth < 36 && st.Wood >= 2) : (st.Season == Season.Autumn ? (st.Warmth < 48 && st.Wood >= 3) : (st.Warmth < 58 && st.Wood >= 3));
            bool needWood = isMildSeason ? st.Wood < 3 : (st.Season == Season.Autumn ? st.Wood < 5 : st.Wood < 6);
            bool needFood = st.Food < eaters * 2 + 2;

            // Assign specialists first.
            if (needHeat)
            {
                Survivor stoker = TakeBest(workers, Trait.Hearthwise, allowChild: true);
                if (stoker != null) sim.Assign(stoker.Id, Job.Heat);
            }
            if (needWood || (!isSpring && st.Wood < 9))
            {
                Survivor chopper = TakeBest(workers, Trait.Woodwise, allowChild: false);
                if (chopper != null) sim.Assign(chopper.Id, Job.Wood);
            }
            if (needFood)
            {
                Survivor forager = TakeBest(workers, Trait.Forager, allowChild: true);
                if (forager != null) sim.Assign(forager.Id, Job.Food);
            }

            // Remaining workers balance food, wood, heat, and occasional scouting (adults only).
            for (int i = 0; i < workers.Count; i++)
            {
                Survivor s = workers[i];
                if (s.IsChild)
                {
                    if (st.Warmth < 64 && st.Wood >= 4) sim.Assign(s.Id, Job.Heat);
                    else sim.Assign(s.Id, Job.Food);
                }
                else if (st.Food < eaters * 2 + 1)
                {
                    sim.Assign(s.Id, Job.Food);
                }
                else if (st.Wood < (isSpring ? 3 : 7))
                {
                    sim.Assign(s.Id, Job.Wood);
                }
                else if (!st.ScoutedToday && ((st.Day < Rules.WinterDays && st.Food >= eaters + 3 && st.Wood >= 5) ||
                    (st.Day >= SeasonCalendar.SpringStartDay && st.Day < SeasonCalendar.AutumnEndDay && st.Day % 4 == 0 && st.Food >= eaters * 2 + 4 && st.Wood >= 7)))
                {
                    sim.SetExpedition(PickExpedition(st));
                    sim.Assign(s.Id, Job.Scout);
                }
                else if (st.Warmth < (isSpring ? 45 : 70) && st.Wood >= (isSpring ? 2 : 4))
                {
                    sim.Assign(s.Id, Job.Heat);
                }
                else
                {
                    sim.Assign(s.Id, Job.Food);
                }
            }
        }

        static ExpeditionSite PickExpedition(GameState st)
        {
            if (st.Season == Season.Winter)
            {
                if (ExpeditionCatalog.IsUnlocked(ExpeditionSite.RangerStation, st) &&
                    ExpeditionCatalog.HasRemainingDiscovery(ExpeditionSite.RangerStation, st))
                    return ExpeditionSite.RangerStation;
                if (ExpeditionCatalog.IsUnlocked(ExpeditionSite.StrandedBus, st) &&
                    ExpeditionCatalog.HasRemainingDiscovery(ExpeditionSite.StrandedBus, st))
                    return ExpeditionSite.StrandedBus;
                if (ExpeditionCatalog.IsUnlocked(ExpeditionSite.SkiLodge, st) && st.Food < st.LivingCount() * 3)
                    return ExpeditionSite.SkiLodge;
                if (ExpeditionCatalog.IsUnlocked(ExpeditionSite.RangerStation, st))
                    return ExpeditionSite.RangerStation;
                if (ExpeditionCatalog.IsUnlocked(ExpeditionSite.StrandedBus, st))
                    return ExpeditionSite.StrandedBus;
                return ExpeditionSite.FrozenCreek;
            }

            ExpeditionSiteDef[] seasonSites = ExpeditionCatalog.SitesForSeason(st.Season);
            for (int i = 0; i < seasonSites.Length; i++)
            {
                ExpeditionSiteDef def = seasonSites[i];
                if (ExpeditionCatalog.IsUnlocked(def.Id, st) &&
                    ExpeditionCatalog.HasRemainingDiscovery(def.Id, st) &&
                    def.InjuryChance <= 18)
                {
                    return def.Id;
                }
            }
            for (int i = 0; i < seasonSites.Length; i++)
            {
                ExpeditionSiteDef def = seasonSites[i];
                if (ExpeditionCatalog.IsUnlocked(def.Id, st) &&
                    ExpeditionCatalog.HasRemainingDiscovery(def.Id, st))
                {
                    return def.Id;
                }
            }
            return ExpeditionCatalog.EffectiveSite(st);
        }

        static Survivor TakeBest(List<Survivor> pool, Trait preferred, bool allowChild)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i].Trait == preferred && (allowChild || !pool[i].IsChild))
                {
                    Survivor s = pool[i];
                    pool.RemoveAt(i);
                    return s;
                }
            }
            for (int i = 0; i < pool.Count; i++)
            {
                if (allowChild || !pool[i].IsChild)
                {
                    Survivor s = pool[i];
                    pool.RemoveAt(i);
                    return s;
                }
            }
            return null;
        }

        public EventChoice Choose(GameSim sim)
        {
            GameState st = sim.State;
            IReadOnlyList<EventChoice> choices = sim.AvailableChoices();
            if (st.PendingEvent == EventKind.Storm)
            {
                return st.Wood >= 5 ? EventChoice.StormShelter : EventChoice.StormScoutOnly;
            }
            if (st.PendingEvent == EventKind.Sickness)
            {
                if (Has(choices, EventChoice.SickExtraRations) && st.Food >= st.LivingCount() + 5)
                {
                    return EventChoice.SickExtraRations;
                }
                return EventChoice.SickBedRest;
            }
            if (Has(choices, EventChoice.StrangersShare) && st.Food >= st.LivingCount() + 5)
            {
                return EventChoice.StrangersShare;
            }
            return EventChoice.StrangersTurnAway;
        }

        public string ChooseStory(GameSim sim)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            string[] preferred =
            {
                "milo_radio", "fix_radio",
                "milo_porch_watch", "milo_walk_gate",
                "elias_join", "elias_helped",
                "milo_hold_lantern", "couple_make_peace", "couple_burn_tea",
                "pry_floor", "leave_pantry",
                "signal_fire", "ridge_crate",
                "nora_join", "nora_trade",
                "debt_haul", "debt_feast",
                "final_huddle", "final_burn",
                "claim_caretaker", "patch_timber", "build_weir", "trade_wood_for_food", "bank_stove",
                "plant_together", "clara_evening_lessons", "rig_creek_bridge", "open_waystation",
                "summer_creek_traps", "hikers_water_supper", "teach_milo_trotline", "cut_firebreak",
                "host_fire_crew", "truck_valley_run", "catch_rain_porch", "autumn_plan_stay",
                "harvest_family_cellar", "elk_patient_stalk", "warden_file_caretaker", "orchard_haul_barrels",
                "frost_bank_cabins", "harlan_winter_stores", "stock_harvest_supper", "split_waystation_pact"
            };
            for (int p = 0; p < preferred.Length; p++)
            {
                for (int i = 0; i < opts.Count; i++)
                {
                    if (opts[i].Id == preferred[p]) return opts[i].Id;
                }
            }
            return opts.Count > 0 ? opts[0].Id : "";
        }

        static bool Has(IReadOnlyList<EventChoice> list, EventChoice choice)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == choice) return true;
            }
            return false;
        }
    }

    public sealed class CarelessPolicy : IPlayPolicy
    {
        public string Name { get { return "careless"; } }

        public void Assign(GameSim sim)
        {
            for (int i = 0; i < sim.State.Survivors.Count; i++)
            {
                Survivor s = sim.State.Survivors[i];
                if (s.Alive)
                {
                    sim.Assign(s.Id, Job.Food);
                }
            }
        }

        public EventChoice Choose(GameSim sim)
        {
            if (sim.State.PendingEvent == EventKind.Storm)
            {
                return EventChoice.StormWorkThrough;
            }
            if (sim.State.PendingEvent == EventKind.Sickness)
            {
                return EventChoice.SickKeepWorking;
            }
            IReadOnlyList<EventChoice> choices = sim.AvailableChoices();
            for (int i = 0; i < choices.Count; i++)
            {
                if (choices[i] == EventChoice.StrangersTakeIn)
                {
                    return EventChoice.StrangersTakeIn;
                }
            }
            return EventChoice.StrangersTurnAway;
        }

        public string ChooseStory(GameSim sim)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            return opts.Count > 0 ? opts[opts.Count - 1].Id : "";
        }
    }

    public sealed class HardlinerPolicy : IPlayPolicy
    {
        readonly SensiblePolicy _base = new SensiblePolicy();
        public string Name { get { return "hardliner"; } }
        public void Assign(GameSim sim)
        {
            _base.Assign(sim);
            int eaters = sim.State.LivingCount();
            int shortThreshold = sim.State.Season == Season.Winter ? eaters + 1 : eaters - 1;
            sim.SetRations(sim.State.Food <= shortThreshold ? RationLevel.Short : RationLevel.Full);
        }
        public EventChoice Choose(GameSim sim)
        {
            if (sim.State.PendingEvent == EventKind.Strangers) return EventChoice.StrangersTurnAway;
            return _base.Choose(sim);
        }
        public string ChooseStory(GameSim sim)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            string[] preferred =
            {
                "strip_radio", "milo_stay_inside", "tell_milo_sleep", "elias_refused", "push_harder",
                "skip_birthday", "milo_crawl", "come_down_early", "conserve_signal",
                "patch_with_bunks", "nora_refused", "scold_milo", "milo_back_bunk", "debt_ration",
                "turn_in_early", "padlock_larder", "final_burn", "couple_keep_distance",
                "keep_independent", "patch_timber", "fish_careful", "trade_wood_for_food", "bank_stove",
                "plant_fast", "david_compass_craft", "haul_iron_and_blades", "quiet_homestead",
                "summer_season_timber", "hikers_trade_meds", "stay_on_chores", "pack_evac_crates",
                "trade_wood_mres", "truck_camp_rig", "haul_storm_pine", "autumn_plan_build",
                "harvest_smoke_preserve", "elk_small_game_snares", "warden_keep_private", "orchard_haul_barrels",
                "frost_last_timber", "harlan_winter_stores", "stock_split_cord", "stay_ironwood_homestead"
            };
            for (int p = 0; p < preferred.Length; p++)
            {
                for (int i = 0; i < opts.Count; i++)
                {
                    if (opts[i].Id == preferred[p]) return opts[i].Id;
                }
            }
            return opts.Count > 0 ? opts[opts.Count - 1].Id : "";
        }
    }

    public sealed class FamilyFirstPolicy : IPlayPolicy
    {
        readonly SensiblePolicy _base = new SensiblePolicy();
        public string Name { get { return "family"; } }
        public void Assign(GameSim sim) { _base.Assign(sim); }
        public EventChoice Choose(GameSim sim) { return _base.Choose(sim); }
        public string ChooseStory(GameSim sim)
        {
            IReadOnlyList<StoryOptionDef> opts = sim.AvailableStoryOptions();
            string[] preferred =
            {
                "milo_radio", "milo_walk_gate", "teach_milo_watch", "elias_helped", "split_burden",
                "milo_hold_lantern", "couple_burn_tea", "couple_make_peace",
                "save_peaches_note", "pry_floor", "blaze_own_trail", "ridge_crate",
                "rebuild_flue", "nora_trade", "praise_milo", "debt_haul",
                "apologize_openly", "milo_keeps_key", "final_burn",
                "ask_medicine", "milo_helps_roof", "build_weir", "share_coffee", "bank_stove",
                "plant_together", "clara_evening_lessons", "rig_creek_bridge", "open_waystation",
                "summer_check_pickup", "hikers_water_supper", "family_swim_afternoon", "radio_forest_service",
                "host_fire_crew", "truck_valley_run", "catch_rain_porch", "autumn_plan_trade",
                "harvest_family_cellar", "elk_creek_watch", "warden_valley_inquiry", "orchard_press_cider",
                "frost_chimney_sweep", "harlan_milo_gear", "stock_milo_ledger", "convoy_to_valley"
            };
            for (int p = 0; p < preferred.Length; p++)
            {
                for (int i = 0; i < opts.Count; i++)
                {
                    if (opts[i].Id == preferred[p]) return opts[i].Id;
                }
            }
            return _base.ChooseStory(sim);
        }
    }

    public sealed class RunSummary
    {
        public DayPhase Phase;
        public EndingId Ending;
        public int Day;
        public int Living;
        public int FamilyBond;
    }

    public static class PolicyRunner
    {
        public static DayPhase Play(int seed, IPlayPolicy policy)
        {
            return PlayDetail(seed, policy).Phase;
        }

        public static RunSummary PlayDetail(int seed, IPlayPolicy policy)
        {
            return PlayDetail(seed, policy, true);
        }

        public static RunSummary PlayCampaign(int seed, IPlayPolicy policy)
        {
            return PlayDetail(seed, policy, false);
        }

        public static RunSummary PlayDetail(int seed, IPlayPolicy policy, bool stopAfterWinter)
        {
            GameSim sim = GameSim.NewRun(seed, 1);
            int guard = 0;
            while (sim.State.Phase != DayPhase.Won && sim.State.Phase != DayPhase.Lost && guard < 400)
            {
                if (stopAfterWinter && sim.State.Season != Season.Winter)
                {
                    break;
                }
                guard++;
                if (sim.State.PendingJournal) sim.DismissJournal();
                if (sim.State.PendingChapter > 0) sim.DismissChapter();
                if (sim.State.Phase == DayPhase.Planning)
                {
                    policy.Assign(sim);
                    sim.EndDay();
                }
                else if (sim.State.Phase == DayPhase.AwaitingEvent)
                {
                    if (sim.State.PendingEvent == EventKind.Story)
                    {
                        sim.ChooseStory(policy.ChooseStory(sim));
                    }
                    else
                    {
                        sim.ChooseEvent(policy.Choose(sim));
                    }
                }
            }
            DayPhase finalPhase = (stopAfterWinter && sim.State.Season != Season.Winter) ? DayPhase.Won : sim.State.Phase;
            EndingId ending = sim.State.WinterEnding != EndingId.None && stopAfterWinter
                ? sim.State.WinterEnding
                : (sim.State.Ending != EndingId.None ? sim.State.Ending : StoryCatalog.EvaluateEnding(sim.State));
            return new RunSummary
            {
                Phase = finalPhase,
                Ending = ending,
                Day = sim.State.Day,
                Living = sim.State.LivingCount(),
                FamilyBond = sim.State.FamilyBond
            };
        }
    }
}
