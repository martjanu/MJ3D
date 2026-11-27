using Ashvale.World;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Chapter IX's story ids ("Ashvale Again"; the plan: Docs/Ashvale/ashvale-chapter9-design.md and
    /// ashvale-chapter9-build-plan.md): flags, numbers, quests and scenes. Ids are permanent (saves).
    /// The way: the opening (the council, the "fourth villain" montage) → two road regions west to Ashvale →
    /// damaged Ashvale and the Hollow below it → the betrayal and the assault → three road regions of the flight at five
    /// stars → home, the revolutionaries' base, the talk and the training → Vaelor's teleport.
    /// </summary>
    public static class HomecomingStory
    {
        public const string Started = "chapter9_started", Done = "chapter9_done";

        // ---------------- where he is
        /// <summary>The roads' region (1–2 west to Ashvale; 3–5 the flight home).</summary>
        public const string RegionKey = "ch9_region";
        public const int Meadows = 1, Farmsteads = 2, Woods = 3, River = 4, LakeShore = 5;
        /// <summary>The roads' search level ×100, its region peak ×100, "five stars since the last zero" (as Chapter VII's).</summary>
        public const string StarsKey = "ch9_stars", PeakKey = "ch9_region_peak", AtFive = "ch9_at_five";
        public const string SavedAtKey = "ch9_saved_at", DeathsAtSaveKey = "ch9_deaths_at_save", HidPrefix = "ch9_hid_";

        // ---------------- arrivals
        /// <summary>Into Ashvale from the road; out of Ashvale into the flight (the Westlands, region 3); home from the lake shore.</summary>
        public const string ArriveFromRoad = "ch9_from_road", ArriveFlight = "ch9_flight", ArriveHome = "ch9_home";

        // ---------------- the story, in order
        public const string SawOpening = "ch9_opening_seen";           // the council and the montage
        public const string ReachedAshvale = "ch9_reached_ashvale";
        public const string MetHer = "ch9_met_her";                    // Elin or Lira, whoever the save loved
        public const string DownTheHollow = "ch9_down_hollow";         // she sent him below
        public const string SawTraveller = "ch9_saw_traveller";        // the boss intro on level 5
        public const string MedallionFell = "ch9_medallion_fell";      // 30 % of his HP gone: the medallion, the recognition
        public const string MedallionGiven = "ch9_medallion_given";    // the medallion handed back to him (out of the pack)
        public const string TalkedToVaelor = "ch9_talked_vaelor";      // the main-quest talk; the teleport book given
        public const string Betrayed = "ch9_betrayed";                 // the army at the Hollow's mouth
        public const string CommanderDead = "ch9_commander_dead";
        public const string BrokeOut = "ch9_broke_out";                // the assault won (commander + 60 %)
        public const string HerDead = "ch9_her_dead";
        public const string Invited = "ch9_invited";                   // Vaelor's invitation; the flight begins
        public const string LostThem = "ch9_lost_them";                // the river by night: the dogs lose the scent
        public const string ReachedHome = "ch9_reached_home";
        public const string Talked = "ch9_table_talk";                 // the four-way talk ("I'm with you")
        public const string TrainedCourse = "ch9_train_course", TrainedDuel = "ch9_train_duel", TrainedFocus = "ch9_train_focus";
        /// <summary>All three of Vaelor's lessons passed (the achievement; set with the third).</summary>
        public const string TrainedAll = "ch9_trained_all";            // Vaelor's three (his achievement)
        // Ezra's and Nyx's three each (the user, 2026-11-27): all nine before they set off
        public const string TrainedEzraDuel = "ch9_train_ezra_duel", TrainedEzraKnives = "ch9_train_ezra_knives", TrainedEzraBoarding = "ch9_train_ezra_boarding";
        public const string TrainedNyxUnseen = "ch9_train_nyx_unseen", TrainedNyxKey = "ch9_train_nyx_key", TrainedNyxTail = "ch9_train_nyx_tail";
        /// <summary>Every lesson at the base, Vaelor's, Ezra's and Nyx's.</summary>
        public static readonly string[] AllLessons = { TrainedCourse, TrainedDuel, TrainedFocus, TrainedEzraDuel, TrainedEzraKnives, TrainedEzraBoarding, TrainedNyxUnseen, TrainedNyxKey, TrainedNyxTail };
        public static bool AllNine { get { foreach (var f in AllLessons) if (!Has(f)) return false; return true; } }
        public const string Teleported = "ch9_teleported";

        // ---------------- quests (ids permanent)
        public const string QuestHome = "q_ch9_home";                  // the main line: back to Ashvale … and on
        public const string QuestBelow = "q_ch9_below";                // "someone is digging at the bottom"
        public const string QuestEscape = "q_ch9_escape";              // out of Ashvale alive
        public const string QuestTraining = "q_ch9_training";          // Vaelor's three lessons

        // ---------------- items
        /// <summary>Vaelor's teleport spellbook (activate: a second later you stand at the cursor; only where you could walk).</summary>
        public const string TeleportBook = "item_book_skill_c9_fold", TeleportSkill = "skill_c9_fold";

        /// <summary>A fight on near him: a monster after him within this (m).</summary>
        public const float FightNear = 25f;
        static float lootSaidAt = -99f;

        /// <summary>Chapter IX (the user, 2026-11-26: "when the guards attack and die, there must be no window to take
        /// their loot"): while a fight is on near him, a click on one of the fallen opens nothing (it was a click meant
        /// for the next one); once it's over they are searched as usual. True: hold the loot back (said now and then).</summary>
        public static bool LootWaits(UnityEngine.Vector3 heroAt)
        {
            if (S == null || World.ChapterItems.Current(S.Flags) != 9) return false;
            if (!FightOn(heroAt)) return false;
            if (UnityEngine.Time.time - lootSaidAt > 4f)
            {
                lootSaidAt = UnityEngine.Time.time;
                Core.UIMessageEvent.Show("Not now — the rest are still coming. Search them when it's over.", new UnityEngine.Color(1f, 0.8f, 0.6f));
            }
            return true;
        }

        /// <summary>Is any living monster after him within <see cref="FightNear"/>?</summary>
        public static bool FightOn(UnityEngine.Vector3 heroAt)
        {
            foreach (var e in AI.EnemyAI.All)
                if (e != null && !e.IsDead && e.IsAggro && (e.transform.position - heroAt).sqrMagnitude <= FightNear * FightNear) return true;
            return false;
        }

        public static int Region => S != null ? UnityEngine.Mathf.Clamp(S.Flags.Number(RegionKey, Meadows), Meadows, LakeShore) : Meadows;
        /// <summary>The flight (regions 3–5): five stars, always.</summary>
        public static bool InFlight => Region >= Woods;

        public static string RegionName(int region)
        {
            switch (region)
            {
                case Meadows: return "The Western Meadows";
                case Farmsteads: return "The Empty Farmsteads";
                case Woods: return "The Ashwood";
                case River: return "The Long River";
                default: return "The Lake Shore";
            }
        }

        /// <summary>The girl he loved in Chapter I (Elin or Lira, as the save chose): the Mage's apprentice, the spy.</summary>
        public static string HerName => Cinematics.Romance.Name;
        public static string HerNpc => Cinematics.Romance.NpcId;

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag) => GameSession.Mark(flag);
    }
}
