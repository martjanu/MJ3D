using Ashvale.World;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Chapter VIII's story ids: flags, numbers, quests and items, all in the story flags (the save carries them). Ids are
    /// permanent (saves). The plan: Docs/Ashvale/ashvale-chapter8-design.md and ashvale-chapter8-build-plan.md.
    /// </summary>
    public static class GreyspineStory
    {
        public const string Started = "chapter8_started", Done = "chapter8_done";
        /// <summary>The region he's in: 1 the foothills, 2 the high pass, 3 the snowy plateau (Emberfall), 4 the high crossing.</summary>
        public const string RegionKey = "ch8_region";
        public const int Foothills = 1, HighPass = 2, Plateau = 3, Crossing = 4;
        /// <summary>Scenes seen once: the first snow (the thermometer comes up), Emberfall reached.</summary>
        public const string FirstSnow = "ch8_first_snow", ReachedEmberfall = "ch8_reached_emberfall";
        /// <summary>Scenes seen once (the way in, the golem waking, leaving Emberfall for the high crossing).</summary>
        public const string SawEntry = "ch8_scene_entry", SawGolem = "ch8_scene_golem", LeftEmberfall = "ch8_left_emberfall";
        /// <summary>The bed in his house in Emberfall (sleep, saves).</summary>
        public const string HouseBedService = "c8_house_bed";
        /// <summary>A night in Emberfall's guest house (the user, 2026-11-17).</summary>
        public const int GuestHouseFee = 5;   // (5 g a night since 2026-11-18; was 25)
        /// <summary>Emberfall's people (ids permanent).</summary>
        public const string WrenNpc = "npc_c8_wren", BramNpc = "npc_c8_bram", HildeNpc = "npc_c8_hilde", OdranNpc = "npc_c8_odran",
                            SefaNpc = "npc_c8_sefa", IlvaneNpc = "npc_c8_ilvane", GerdNpc = "npc_c8_gerd", RefugeeANpc = "npc_c8_refugee_a", RefugeeBNpc = "npc_c8_refugee_b";
        /// <summary>Story flags in the village.</summary>
        public const string MetWren = "ch8_met_wren", AskedBrother = "ch8_asked_brother", ManifestGiven = "ch8_manifest_given",
                            MineAsked = "ch8_mine_asked", MineCleared = "ch8_mine_cleared", MedallionBrought = "ch8_medallion_brought",
                            MapGiven = "ch8_map_given", MapBought = "ch8_mountain_map_bought";
        /// <summary>Items: Vaelor's medallion (from the golem; carried into Chapter IX), his map of the way down, Bram's map.</summary>
        public const string MedallionItem = "item_vaelor_medallion", VaelorMapItem = "item_vaelor_map", MountainMapItem = "item_bram_mountain_map";
        /// <summary>Bram's manifest gathered: everything on it is in his pack or on his back.</summary>
        public const string ManifestDone = "ch8_manifest_done";
        /// <summary>The side quests: Bram's manifest (optional), the silent mine, Wren's medallion.</summary>
        public const string QuestManifest = "q_ch8_manifest", QuestMine = "q_ch8_mine", QuestMedallion = "q_ch8_medallion";
        /// <summary>The chapter's main quest: over the Greyspine.</summary>
        public const string QuestCrossing = "q_ch8_crossing";

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag) => GameSession.Mark(flag);

        public static int Region => S != null ? UnityEngine.Mathf.Clamp(S.Flags.Number(RegionKey, Foothills), Foothills, Crossing) : Foothills;

        public static string RegionName(int region)
        {
            switch (region)
            {
                case Foothills: return "The Grey Foothills";
                case HighPass: return "The High Pass";
                case Plateau: return "The Snowfields";
                default: return "The High Crossing";
            }
        }
    }
}
