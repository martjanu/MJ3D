using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Platform
{
    /// <summary>
    /// Steam achievements, earned from the story's own flags (and hero levels), so no gameplay code has to know about
    /// Steam. A flag turning on unlocks its achievement; loading a save grants everything that save has already earned
    /// (players from before achievements existed get theirs). The API names must match the achievements created on the
    /// Steamworks site. Nothing is awarded in the cutscene gallery or test scenes.
    /// </summary>
    public static class Achievements
    {
        public struct Entry
        {
            public string id, name, description, flag;
            public int level;   // > 0: reached this hero level (instead of a flag)
            public bool hidden; // story spoilers: hidden on Steam until earned
        }

        public static readonly Entry[] All =
        {
            new Entry { id = "ACH_QUIET_LIFE", name = "The Quiet Life", description = "Leave the homestead for Ashvale.", flag = "chapter0_done" },
            new Entry { id = "ACH_REGISTERED", name = "Adventurer, Registered", description = "Join the Adventurers' Guild.", flag = "guild_registered" },
            new Entry { id = "ACH_QUEEN", name = "Mossfang No More", description = "Defeat the Giant Spider Queen.", flag = "queen_dead" },
            new Entry { id = "ACH_CHAPTER_1", name = "Swallowed by Light", description = "Finish Chapter I.", flag = "chapter1_done", hidden = true },
            new Entry { id = "ACH_SANDWORM", name = "Wormbane", description = "Kill the great sandworm.", flag = "sandworm_dead" },
            new Entry { id = "ACH_TEMPLE_WARDEN", name = "Warden of Nothing", description = "Defeat the temple's warden.", flag = "temple_warden_dead" },
            new Entry { id = "ACH_CHAPTER_2", name = "Out of the Sunscar", description = "Finish Chapter II.", flag = "chapter2_done", hidden = true },
            new Entry { id = "ACH_SALTREACH", name = "Salt in the Blood", description = "Reach Saltreach.", flag = "ch3_arrived" },
            new Entry { id = "ACH_COOK", name = "Shore Supper", description = "Cook a meal over a fire in Saltreach.", flag = "ch3_cooked" },
            new Entry { id = "ACH_LIGHTHOUSE", name = "Keeper of the Light", description = "Light the Saltreach lamp again.", flag = "ch3_lamp_lit" },
            new Entry { id = "ACH_MOONBOUND", name = "Lure Snuffed", description = "Defeat the Moonbound.", flag = "ch3_boss_down", hidden = true },
            new Entry { id = "ACH_CHAPTER_3", name = "Lost at Sea", description = "Finish Chapter III.", flag = "ch3_chapter_done", hidden = true },
            new Entry { id = "ACH_ADRIFT", name = "Adrift", description = "Survive the Kittiwake going down.", flag = "ch4_arrived", hidden = true },
            new Entry { id = "ACH_GHOST_CAPTAIN", name = "Relieved of Command", description = "Put the galleon's captain to rest.", flag = "c4_captain_dead", hidden = true },
            new Entry { id = "ACH_GREAT_GHOST", name = "Lights Out", description = "Defeat the great ghost.", flag = "c4_great_ghost_dead", hidden = true },
            new Entry { id = "ACH_ESCAPED", name = "By Moonlight", description = "Escape the ghost galleon.", flag = "c4_escaped", hidden = true },
            new Entry { id = "ACH_VELLMARK", name = "City of Adventurers", description = "Reach Vellmark.", flag = "ch5_arrived", hidden = true },
            new Entry { id = "ACH_TRIAL", name = "Not Bad for a Newcomer", description = "Win your guild trial in Vellmark.", flag = "ch5_trial_won", hidden = true },
            new Entry { id = "ACH_RANK_B", name = "Rank B", description = "Make rank B in the Vellmark guild.", flag = "ch5_rank_b", hidden = true },
            new Entry { id = "ACH_UNBEATEN", name = "The Unbeaten, Beaten", description = "Defeat Kael Draven.", flag = "ch5_kael_beaten", hidden = true },
            new Entry { id = "ACH_RANK_A", name = "Rank A", description = "Make rank A in the Vellmark guild.", flag = "ch5_rank_a", hidden = true },
            new Entry { id = "ACH_FINALIST", name = "Finalist", description = "Reach the Ruler's Day final.", flag = "ch5_final_reached", hidden = true },
            new Entry { id = "ACH_CHAPTER_5", name = "Taken", description = "Finish Chapter V.", flag = "ch5_caught", hidden = true },
            new Entry { id = "ACH_THROWN_IN", name = "Thrown In", description = "Wake up in the Pit.", flag = "chapter6_started", hidden = true },
            new Entry { id = "ACH_ROCK_BOTTOM", name = "Rock Bottom", description = "Reach the Bottom of the Pit.", flag = "ch6_bottom_reached", hidden = true },
            new Entry { id = "ACH_BLIND_CATCH", name = "Blind Catch", description = "Catch a blind fish with your bare hands.", flag = "ch6_fish_caught", hidden = true },
            new Entry { id = "ACH_WHATEVER_IT_TAKES", name = "Whatever It Takes", description = "Eat meat from the dead.", flag = "ch6_ate_dead", hidden = true },
            new Entry { id = "ACH_WALLS", name = "Written on the Walls", description = "Learn all four of the Pit's own spells.", flag = "ch6_all_pit_spells", hidden = true },
            new Entry { id = "ACH_NYX_STANDS", name = "Fed and Standing", description = "Get Nyx back on her feet.", flag = "ch6_nyx_up", hidden = true },
            new Entry { id = "ACH_SHADOWSTEP", name = "Behind Them", description = "Learn Shadowstep from Nyx.", flag = "ch6_shadowstep_taught", hidden = true },
            new Entry { id = "ACH_CHAPTER_6", name = "Out the Door", description = "Finish Chapter VI.", flag = "chapter6_done", hidden = true },
            new Entry { id = "ACH_NOBODY_SAW", name = "Nobody Saw", description = "Get through a region of the Wildwood without being seen once.", flag = "ch7_nobody_saw", hidden = true },
            new Entry { id = "ACH_FIVE_STARS", name = "Shook Them Off", description = "Be hunted at five stars, and lose them all.", flag = "ch7_shook_five", hidden = true },
            new Entry { id = "ACH_BOUNTY_HUNTER", name = "Not Today, Varek", description = "Drive off the bounty hunter.", flag = "ch7_varek_fled", hidden = true },
            new Entry { id = "ACH_THROUGH_FIRE", name = "Through the Fire", description = "Live through the fen fire.", flag = "ch7_fen_burned", hidden = true },
            new Entry { id = "ACH_CHAPTER_7", name = "The Wildwood", description = "Finish Chapter VII.", flag = "chapter7_done", hidden = true },
            new Entry { id = "ACH_PACKED", name = "Packed for the Peak", description = "Gather everything on Bram's manifest.", flag = "ch8_manifest_done", hidden = true },
            new Entry { id = "ACH_EMBERFALL", name = "Emberfall", description = "Reach Emberfall.", flag = "ch8_reached_emberfall", hidden = true },
            new Entry { id = "ACH_SILENT_MINE", name = "The Silent Mine", description = "Clear the silent mine.", flag = "ch8_mine_cleared", hidden = true },
            new Entry { id = "ACH_GOLEM_KEPT", name = "What the Golem Kept", description = "Bring Wren the medallion from the mine.", flag = "ch8_medallion_brought", hidden = true },
            new Entry { id = "ACH_CHAPTER_8", name = "The Greyspine", description = "Finish Chapter VIII.", flag = "chapter8_done", hidden = true },
            new Entry { id = "ACH_RECOGNISED", name = "Recognised", description = "Wound the Traveller until the medallion falls.", flag = "ch9_medallion_fell", hidden = true },
            new Entry { id = "ACH_BROKE_THROUGH", name = "Broke Through", description = "Break the army at Ashvale.", flag = "ch9_broke_out", hidden = true },
            new Entry { id = "ACH_LOST_AT_RIVER", name = "Lost Them at the River", description = "Lose the dogs at the river by night.", flag = "ch9_lost_them", hidden = true },
            new Entry { id = "ACH_VAELORS_PUPIL", name = "Vaelor's Pupil", description = "Pass all three of Vaelor's lessons.", flag = "ch9_trained_all", hidden = true },
            new Entry { id = "ACH_CHAPTER_9", name = "Ashvale Again", description = "Finish Chapter IX.", flag = "chapter9_done", hidden = true },
            new Entry { id = "ACH_ONE_OF_US", name = "One of Us", description = "Earn the trust of every rebel in the camp.", flag = "ch10_phase2", hidden = true },
            new Entry { id = "ACH_BESTED_VILLAIN", name = "Bested a Villain", description = "Win a spar against one of the Three.", flag = "ch10_spar_won_any", hidden = true },
            new Entry { id = "ACH_LIGHT_IN_DARK", name = "Light in the Dark", description = "Learn or upgrade Ember from Vaelor.", flag = "ch10_ember_learned", hidden = true },
            new Entry { id = "ACH_LONG_WAY_DOWN", name = "Long Way Down", description = "Survive the fall.", flag = "ch10_fall_done", hidden = true },
            new Entry { id = "ACH_CHAPTER_10", name = "The Camp in the Canopy", description = "Finish Chapter X.", flag = "chapter10_done", hidden = true },
            new Entry { id = "ACH_JUNGLE_UNHARMED", name = "Not a Scratch", description = "Cross the jungle to the Crown Mere without dying.", flag = "ch11_jungle_unharmed", hidden = true },
            new Entry { id = "ACH_THREE_CLEAN", name = "Like Clockwork", description = "Finish Nyx's, Ezra's and Vaelor's missions without starting a stage again.", flag = "ch11_three_clean", hidden = true },
            new Entry { id = "ACH_SEWER_SWIFT", name = "Ahead of the Flood", description = "Finish every stage under the streets with 30 seconds to spare.", flag = "ch11_sewer_swift", hidden = true },
            new Entry { id = "ACH_UNSEEN_NYX", name = "Never There", description = "Finish Nyx's mission without being seen.", flag = "ch11_nyx_unseen", hidden = true },
            new Entry { id = "ACH_WARDENS", name = "The Gate Falls", description = "Beat the three wardens of the Golden Gate.", flag = "ch11_wardens_won", hidden = true },
            new Entry { id = "ACH_CHAPTER_11", name = "The Assault", description = "Finish Chapter XI.", flag = "chapter11_done", hidden = true },
            // Chapter XII (2026-10-31): the throne, and the end of the story
            new Entry { id = "ACH_GREAT_DOORS", name = "Uninvited", description = "Bring down the Royal Guard's captain and break the Great Doors.", flag = "ch12_doors_open", hidden = true },
            new Entry { id = "ACH_THREE_SEATS", name = "Three Empty Seats", description = "Defeat the three governors in the Keep.", flag = "ch12_mire", hidden = true },
            new Entry { id = "ACH_CROWNS_PURSE", name = "The Crown's Purse", description = "Open the Vault behind the wall of ledgers.", flag = "ch12_vault_opened", hidden = true },
            new Entry { id = "ACH_TEN_SHADOWS", name = "Ten Shadows", description = "Bring down all ten pillars without falling.", flag = "ch12_ten_shadows", hidden = true },
            new Entry { id = "ACH_GRAVESONG", name = "Gravesong", description = "Drive the blade home.", flag = "ch12_last_move", hidden = true },
            new Entry { id = "ACH_CHAPTER_12", name = "The Throne", description = "Win the throne.", flag = "ch12_crown", hidden = true },
            new Entry { id = "ACH_THE_END", name = "The Long Road", description = "See the story to its end.", flag = "ch12_credits_seen", hidden = true },
            new Entry { id = "ACH_LEVEL_10", name = "Seasoned", description = "Reach level 10.", level = 10 },
            new Entry { id = "ACH_LEVEL_25", name = "Veteran", description = "Reach level 25.", level = 25 },
            new Entry { id = "ACH_LEVEL_40", name = "Legend of the Guild", description = "Reach level 40.", level = 40 },
        };

        static readonly Dictionary<string, string> byFlag = new Dictionary<string, string>();

        static bool Counting => !Cinematics.CutsceneGallery.Testing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Hook()
        {
            byFlag.Clear();
            foreach (var e in All) if (!string.IsNullOrEmpty(e.flag)) byFlag[e.flag] = e.id;
            Dialogue.StoryFlags.Raised -= OnFlag;
            Dialogue.StoryFlags.Raised += OnFlag;
            EventBus.Subscribe<LevelUpEvent>(OnLevel);
        }

        static void OnFlag(string flag)
        {
            if (Counting && byFlag.TryGetValue(flag, out var id)) SteamService.Unlock(id);
        }

        static void OnLevel(LevelUpEvent e)
        {
            if (!Counting) return;
            foreach (var a in All) if (a.level > 0 && e.level >= a.level) SteamService.Unlock(a.id);
        }

        /// <summary>A save was loaded: grant what it has already earned (Unlock skips the ones Steam already has).</summary>
        public static void Sync(Dialogue.StoryFlags flags, int level)
        {
            if (!Counting || !SteamService.Ready) return;
            foreach (var a in All)
                if ((a.level > 0 && level >= a.level) || (!string.IsNullOrEmpty(a.flag) && flags != null && flags.Has(a.flag)))
                    SteamService.Unlock(a.id);
        }
    }
}
