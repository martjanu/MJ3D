using Ashvale.World;

namespace Ashvale.Throne
{
    /// <summary>
    /// Chapter XII's story ids ("The Assault, part two: The Throne"; the plan: Docs/Ashvale/ashvale-chapter12-design.md and
    /// ashvale-chapter12-build-plan.md): flags, items and arrivals. Ids are permanent (saves).
    /// The way: the gardens at dawn → the Great Doors → the Great Hall → Level 1, War (Stroud; Ezra and Caddoc) → Level 2,
    /// Law (the crewmate in the archives, the Vault, Graive; Nyx and Severine) → Level 3, Magic (Kestrel, Mire) → Level 4,
    /// the Throne (Vane, the Clerk, Morwen Aldane: the ten shadows, the Ember of Night, Gravesong) → the crown, Ezra →
    /// the epilogue (the news, the cemetery, the cliff) → the credits, and the end of the game.
    /// </summary>
    public static class ThroneStory
    {
        public const string Started = "chapter12_started", Done = "chapter12_done";
        /// <summary>The credits seen: the story is over, and the slot reads "The End" (<see cref="GameEnd"/>).</summary>
        public const string GameComplete = "game_complete";

        // ---------------- arrivals (the Keep scene's places; the Epilogue scene)
        public const string ArriveGardens = "ch12_gardens", ArriveGreatHall = "ch12_great_hall", ArriveWar = "ch12_war",
                            ArriveLaw = "ch12_law", ArriveMagic = "ch12_magic", ArriveThrone = "ch12_throne", ArriveEpilogue = "ch12_epilogue";

        // ---------------- the way up
        public const string GardensDone = "ch12_gardens_done";         // the Royal Guard's captain down
        public const string DoorsOpen = "ch12_doors_open";             // "The Great Doors": Ezra smashes them in
        public const string HallCleared = "ch12_hall_cleared";         // the Great Hall's waves cleared
        public const string StroudDown = "ch12_stroud", CaddocSeen = "ch12_caddoc_seen";
        public const string CrewmateFound = "ch12_crewmate_found", GraiveDown = "ch12_graive", SeverineSeen = "ch12_severine_seen", VaultOpened = "ch12_vault_opened";
        public const string KestrelDown = "ch12_kestrel", MireDown = "ch12_mire";

        // ---------------- the throne
        public const string VaneDown = "ch12_vane";                    // "The Face": Vane begs
        public const string ClerkSeen = "ch12_clerk_seen";             // "The Clerk": the crewmate burned; the fight starts
        public const string ShadowsDown = "ch12_shadows_down";         // all ten pillars down
        public const string Amulet = "ch12_amulet";                    // "The Ember of Night": phase 2
        public const string EyeLost = "ch12_eye_lost";                 // "The Opening": Nyx loses an eye (her scarred model from here on)
        public const string LastMove = "ch12_last_move";               // Gravesong through the amulet
        public const string HistorySeen = "ch12_history_seen";         // her past, seen through her hand
        public const string Crown = "ch12_crown";
        public const string EzraFell = "ch12_ezra_fell";
        /// <summary>The auto-save before the epilogue was written (it holds Gravesong and the crown).</summary>
        public const string EpilogueSaved = "ch12_epilogue_saved";
        public const string CreditsSeen = "ch12_credits_seen";
        /// <summary>Phase 1 lost without a death? (the "Ten Shadows" achievement's bookkeeping)</summary>
        public const string ShadowsFell = "ch12_shadows_fell";
        /// <summary>Every pillar down without a fall (the achievement).</summary>
        public const string TenShadows = "ch12_ten_shadows";

        // ---------------- quests and services
        public const string QuestKeep = "q_ch12", QuestThrone = "q_ch12_throne";
        /// <summary>The Counting House's paymaster (the one trader in XII: he buys XI's creature parts).</summary>
        public const string PaymasterShop = "c12_paymaster";

        // ---------------- items
        public const string Gravesong = "item_c12_gravesong";
        public const string CrownItem = "item_c12_crown";
        public const string VaultKey = "item_c12_vault_key";
        public const string StroudHammer = "item_c12_stroud_hammer", GraiveRobe = "item_c12_graive_robe", KestrelStaff = "item_c12_kestrel_staff", MireAmulet = "item_c12_mire_amulet";
        public const string ShipmentLedger = "item_c12_shipment_ledger";

        // ---------------- the Keep's levels (a number flag: where the hero is; the scene builds each level side by side)
        public const string LevelKey = "ch12_level";
        public const int Gardens = 0, GreatHall = 1, War = 2, Law = 3, Magic = 4, Throne = 5;
        public static readonly string[] LevelNames = { "The Gardens", "The Great Hall", "Level 1 · War", "Level 2 · Treasury and Law", "Level 3 · Magic", "Level 4 · The Throne" };

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag) => GameSession.Mark(flag);
        public static int Level => S != null ? S.Flags.Number(LevelKey) : 0;
    }
}
