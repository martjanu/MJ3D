using Ashvale.World;

namespace Ashvale.Assault
{
    /// <summary>
    /// Chapter XI's story ids ("The Assault, part one"; the plan: Docs/Ashvale/ashvale-chapter11-design.md and
    /// ashvale-chapter11-build-plan.md): flags, items and arrivals. Ids are permanent (saves).
    /// The way: the governors ("My Lady") → out of the river, camp 1 → day 1 (the lowlands) → camp → day 2 (the high
    /// forest, the ridge) → the reed camp → day 3 (scouting) → the split at the sewer pipe → four missions (Nyx, Ezra,
    /// Vaelor, the hero) → the Iron Gate → the three wardens → the Golden Gate.
    /// </summary>
    public static class AssaultStory
    {
        public const string Started = "chapter11_started", Done = "chapter11_done";

        // ---------------- arrivals
        /// <summary>Out of the river onto the sandbank (the chapter's start); the camps where a death on the march wakes: the river bank
        /// (night 0), the end of the lowlands (night 1), the reeds by the shore (night 2).</summary>
        public const string ArriveRiver = "ch11_river", ArriveCamp1 = "ch11_camp1", ArriveCamp2 = "ch11_camp2", ArriveReeds = "ch11_reeds";
        /// <summary>The split at the sewer pipe (the night's missions), and the square before the Golden Gate (the wardens).</summary>
        public const string ArriveSplit = "ch11_at_split", ArriveGoldenGate = "ch11_golden_gate";

        // ---------------- the road
        public const string CouncilSeen = "ch11_council_seen";         // "My Lady": the ruler's face
        public const string Camp1Done = "ch11_camp1_done";             // the night on the river bank
        public const string Day1Done = "ch11_day1_done";               // the lowlands crossed, camp at dusk
        public const string RidgeSeen = "ch11_ridge_seen";             // the Capital from the ridge; the maps book given
        public const string ReedNightDone = "ch11_reed_night_done";    // the cold camp in the reeds (night 2)
        public const string Scouted = "ch11_scouted";                  // day 3 over, the rain starts

        // ---------------- the assault
        public const string Split = "ch11_split";                      // the four parted at the sewer pipe
        public const string MissionNyx = "ch11_m_nyx", MissionEzra = "ch11_m_ezra", MissionVaelor = "ch11_m_vaelor", MissionHero = "ch11_m_hero";
        public const string AlarmSeen = "ch11_alarm_seen";             // "The Bell": the governors send for the wardens
        public const string WardensWon = "ch11_wardens_won";
        /// <summary>Vaelor burned out by the Mage Towers' ward, dead at the Iron Gate ("The Traveller's Last Fold"; the user's
        /// change, 2026-10-31). Saves from before it see it before the wardens, or at Chapter XII's start.</summary>
        public const string VaelorFell = "ch11_vaelor_fell";
        // the achievements' bookkeeping: what went wrong on the way (a death in the jungle, a stage started again, a guard
        // who saw Nyx, a sewer stage with under 30 s left), and the clean runs those leave
        public const string JungleFell = "ch11_jungle_fell", JungleUnharmed = "ch11_jungle_unharmed";
        public const string NyxSeen = "ch11_nyx_seen", NyxUnseen = "ch11_nyx_unseen";
        public const string SewerSlow = "ch11_sewer_slow", SewerSwift = "ch11_sewer_swift", ThreeClean = "ch11_three_clean";
        public static string RestartedKey(PartyMember m) => "ch11_restarted_" + m.ToString().ToLowerInvariant();

        // ---------------- the jungle (the Jungle scene's two regions, one a day)
        public const int Lowlands = 1, HighForest = 2;
        /// <summary>Which region the hero is in (a number flag).</summary>
        public const string RegionKey = "ch11_region";
        /// <summary>On the march (left camp at dawn, not yet at the next camp): the day's clock counts against him.</summary>
        public const string Marching = "ch11_marching";
        /// <summary>The fever (×100, a number flag): built by mosquito bites, cured by the herb.</summary>
        public const string FeverKey = "ch11_fever";
        /// <summary>The camps: the service their fire opens; a camp's talk done (+ topic flag in <see cref="CampTalk"/>).</summary>
        public const string CampService = "c11_camp";
        public const string QuestRiver = "q_ch11_river", QuestMarch = "q_ch11_march", QuestNight = "q_ch11_night";

        // ---------------- items
        public const string MapsBook = "item_c11_capital_maps";
        public const string JungleHerb = "item_c11_jungle_herb";
        /// <summary>The herb brewed at a camp: a fever cure that keeps.</summary>
        public const string FeverDraught = "item_c11_fever_draught";
        public const string CrocHide = "item_c11_croc_hide", JaguarPelt = "item_c11_jaguar_pelt", BeetleShell = "item_c11_beetle_shell";
        /// <summary>The older kingdom's carvings in the high forest's ruins (lore).</summary>
        public const string RuinNote1 = "item_c11_ruin_note_1", RuinNote2 = "item_c11_ruin_note_2";

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag) => GameSession.Mark(flag);
    }
}
