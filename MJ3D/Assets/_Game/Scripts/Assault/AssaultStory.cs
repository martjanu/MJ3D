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

        // ---------------- the road
        public const string CouncilSeen = "ch11_council_seen";         // "My Lady": the ruler's face
        public const string Camp1Done = "ch11_camp1_done";             // the night on the river bank
        public const string Day1Done = "ch11_day1_done";               // the lowlands crossed, camp at dusk
        public const string RidgeSeen = "ch11_ridge_seen";             // the Capital from the ridge; the maps book given
        public const string Camp2Done = "ch11_camp2_done";             // the cold camp in the reeds
        public const string Scouted = "ch11_scouted";                  // day 3 over, the rain starts

        // ---------------- the assault
        public const string Split = "ch11_split";                      // the four parted at the sewer pipe
        public const string MissionNyx = "ch11_m_nyx", MissionEzra = "ch11_m_ezra", MissionVaelor = "ch11_m_vaelor", MissionHero = "ch11_m_hero";
        public const string AlarmSeen = "ch11_alarm_seen";             // "The Bell": the governors send for the wardens
        public const string WardensWon = "ch11_wardens_won";

        // ---------------- items
        public const string MapsBook = "item_c11_capital_maps";
        public const string JungleHerb = "item_c11_jungle_herb";

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag) => GameSession.Mark(flag);
    }
}
