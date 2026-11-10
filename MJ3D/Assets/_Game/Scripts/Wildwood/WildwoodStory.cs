using Ashvale.World;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Chapter VII's story ids: flags, numbers and quests, all in the story flags (the save carries them). Ids are
    /// permanent (saves). The plan: Docs/Ashvale/ashvale-chapter7-design.md.
    /// </summary>
    public static class WildwoodStory
    {
        public const string Started = "chapter7_started", Done = "chapter7_done";
        /// <summary>The region he's in (1 the road, 2 the pines, 3 the marsh, 4 the old forest; 5 = the village).</summary>
        public static string RegionKey => Ch9 ? Homecoming.HomecomingStory.RegionKey : "ch7_region";
        public const int Road = 1, Pines = 2, Marsh = 3, OldForest = 4, Village = 5;
        /// <summary>The search level ×100, this region's highest ×100, and "five stars reached since the last zero".</summary>
        public static string StarsKey => Ch9 ? Homecoming.HomecomingStory.StarsKey : "ch7_stars";
        public static string PeakKey => Ch9 ? Homecoming.HomecomingStory.PeakKey : "ch7_region_peak";
        public static string AtFive => Ch9 ? Homecoming.HomecomingStory.AtFive : "ch7_at_five";
        /// <summary>Where he last saved (a campfire, or a region's start: its number), and the game's death count then:
        /// the deaths since are the statistics' count minus that (it survives the reload a death makes).</summary>
        public static string SavedAtKey => Ch9 ? Homecoming.HomecomingStory.SavedAtKey : "ch7_saved_at";
        public static string DeathsAtSaveKey => Ch9 ? Homecoming.HomecomingStory.DeathsAtSaveKey : "ch7_deaths_at_save";
        /// <summary>A hiding place used (its id is added): each one takes the stars down once.</summary>
        public static string HidPrefix => Ch9 ? Homecoming.HomecomingStory.HidPrefix : "ch7_hid_";
        /// <summary>Which layout the save was made in (<see cref="WildwoodMap.Layout"/>): a save from the old flat regions
        /// starts its region again, on the new ground.</summary>
        public const string LayoutKey = "ch7_layout";
        /// <summary>For the achievements: a region left without a single star, five stars shaken off, Varek Thorne driven off.</summary>
        public const string NobodySaw = "ch7_nobody_saw", ShookFive = "ch7_shook_five", VarekFled = "ch7_varek_fled";
        /// <summary>Nyx's map of the way (Tab) and her sealed letter for her people's chief (both quest items).</summary>
        public const string MapItem = "item_nyx_map", LetterItem = "item_nyx_letter";
        /// <summary>The chapter's main quest: reach Nyx's people.</summary>
        public const string QuestVillage = "q_ch7_village";

        /// <summary>The same forest systems run Chapter IX's roads (the Westlands scene): its own keys and region names.</summary>
        public static bool Ch9 => WildwoodManager.Current != null && WildwoodManager.Current.Chapter == 9;

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag)
        {
            if (S == null || S.Flags.Has(flag)) return;
            S.Flags.Set(flag, true);
            S.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, flag);
        }

        public static int Region => S != null ? UnityEngine.Mathf.Clamp(S.Flags.Number(RegionKey, Road), Road, Village) : Road;

        public static string RegionName(int region)
        {
            if (Ch9) return Homecoming.HomecomingStory.RegionName(region);
            switch (region)
            {
                case Road: return "The River Road";
                case Pines: return "The Pinewood";
                case Marsh: return "The Fenmire";
                case OldForest: return "The Old Wood";
                default: return "The Hidden Hamlet";
            }
        }
    }
}
