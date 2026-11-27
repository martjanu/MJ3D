using System.Collections.Generic;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Each chapter's own quest items and maps belong to that chapter: once the next one starts they are gone from the
    /// bag, the worn slots and the guild storage. Runs once per chapter (flag "items_purged_ch&lt;n&gt;"), so a save made
    /// before this rule is cleaned the first time it loads.
    /// </summary>
    public static class ChapterItems
    {
        static readonly Dictionary<string, int> Owner = new Dictionary<string, int>
        {
            // Chapter I — Ashvale and the Mossfang Hollow
            { "item_dungeon_key", 1 }, { "item_hollow_map", 1 }, { "item_blue_flame_rune", 1 }, { "item_flour_sack", 1 },
            { "item_letter_reference", 1 }, { "item_garrick_token", 1 },
            // Chapter II — the Sunscar
            { "item_sunscar_map", 2 }, { "item_star_chart", 2 }, { "item_sunpriest_rope", 2 },
            // Chapter III — Saltreach and the Kittiwake
            { "item_lamp_prism", 3 }, { "item_lamp_burner", 3 }, { "item_lamp_chimney", 3 }, { "item_lamp_reflector", 3 }, { "item_lamp_clockwork", 3 },
            { "item_saltreach_sketch", 3 }, { "item_voy_onions", 3 }, { "item_voy_charm", 3 }, { "item_voy_spyglass", 3 }, { "item_voy_chartcase", 3 },
            { "item_world_chart", 3 },
            // Chapter IV — the galleon
            { "item_ships_key", 4 }, { "item_glass_red", 4 }, { "item_glass_blue", 4 }, { "item_glass_gold", 4 },
            { "item_bosun_whistle", 4 }, { "item_captain_compass", 4 }, { "item_chaplain_rosary", 4 }, { "item_gunner_flint", 4 },
            { "item_hold_chart", 4 }, { "item_chart_leaf_f2", 4 }, { "item_chart_leaf_f3", 4 }, { "item_chart_leaf_f4", 4 }, { "item_chart_leaf_f5", 4 },
            { "item_chart_leaf_f6", 4 }, { "item_chart_leaf_f7", 4 }, { "item_chart_leaf_f8", 4 }, { "item_chart_leaf_f9", 4 }, { "item_chart_leaf_f10", 4 },
            { "item_chart_leaf_f11", 4 }, { "item_chart_leaf_f12", 4 },
            // ...and what only the galleon needed (the user, 2026-11-01): the sanity tea, the holy bombs for its dead, the
            // pitch and planks for the boat
            { "item_salt_tea", 4 }, { "item_holy_bomb", 4 }, { "item_ship_pitch", 4 }, { "item_ship_plank", 4 },
            // the later chapters' maps (the user, 2026-11-26: "the old maps must go"): Vellmark's, Nyx's of the Wildwood, and
            // the Greyspine's (the hamlet's, Bram's, the mine's chart, Vaelor's way down)
            { "item_vellmark_map", 5 }, { "item_nyx_map", 7 },
            { "item_greyspine_map", 8 }, { "item_bram_mountain_map", 8 }, { "item_mine_chart", 8 }, { "item_vaelor_map", 8 },
        };
        /// <summary>Items of an earlier chapter that a later one uses again: Chapter IX goes back down the Mossfang Hollow,
        /// with its floor keys and its map (the user, 2026-11-26: the key he picked up there was taken from his pack).</summary>
        static readonly Dictionary<string, int> AlsoIn = new Dictionary<string, int>
        {
            { "item_dungeon_key", 9 }, { "item_hollow_map", 9 },
        };

        /// <summary>Raised when the list grows, so saves past a chapter's purge are cleaned again (v2: Chapter IV's consumables;
        /// v3: the later chapters' maps, and the chapters past V counted).</summary>
        const int Version = 3;

        /// <summary>The chapter the save is in (by the chapter-start flags).</summary>
        public static int Current(Dialogue.StoryFlags f)
        {
            for (int ch = 12; ch >= 2; ch--) if (f.Has("chapter" + ch + "_started")) return ch;
            return 1;
        }

        /// <summary>Does this item belong to a chapter that's over?</summary>
        public static bool Stale(ItemDefinition d, int chapter)
        {
            if (d == null || string.IsNullOrEmpty(d.id)) return false;
            if (AlsoIn.TryGetValue(d.id, out int again) && again == chapter) return false;
            return Owner.TryGetValue(d.id, out int ch) && ch < chapter;
        }

        /// <summary>Called by the session every frame: does the work once per chapter when the hero is there.</summary>
        public static void Tick(GameSession s)
        {
            if (s == null || TitleScene.Active) return;
            var hero = Hero.Current;
            if (hero == null || !hero.TryGetComponent(out HeroInventory inv)) return;
            // out of the Pit (Chapter VII on): the things hidden when he was taken come back
            if (WorldStash.PitCache.Count > 0 && s.Flags.Has(Wildwood.WildwoodStory.Started) && !Cinematics.Cutscene.Active)
            {
                int back = WorldStash.ReturnPitCache(hero);
                if (back > 0) Core.UIMessageEvent.Show("The things you hid when they took you are back in your hands (" + back + ").", new Color(0.95f, 0.85f, 0.55f));
            }
            // Chapter IX: Wren's medallion goes back to Vaelor once it has fallen at his feet (the user, 2026-11-27)
            if (s.Flags.Has(Homecoming.HomecomingStory.MedallionFell) && !s.Flags.Has(Homecoming.HomecomingStory.MedallionGiven) && !Cinematics.Cutscene.Active)
            {
                s.Flags.Set(Homecoming.HomecomingStory.MedallionGiven, true);
                int gone = inv.RemoveWhere(d => d != null && d.id == Mountain.GreyspineStory.MedallionItem);
                for (int i = WorldStash.Storage.Count - 1; i >= 0; i--)
                    if (WorldStash.Storage[i].Definition != null && WorldStash.Storage[i].Definition.id == Mountain.GreyspineStory.MedallionItem) { WorldStash.Storage.RemoveAt(i); gone++; }
                if (gone > 0) Core.UIMessageEvent.Show("You give Vaelor back his mother's medallion.", new Color(0.95f, 0.85f, 0.55f));
            }
            int ch = Current(s.Flags);
            string flag = "items_purged_ch" + ch + (Version > 1 ? "_v" + Version : "");
            if (ch <= 1 || s.Flags.Has(flag)) return;
            int n = inv.RemoveWhere(d => Stale(d, ch));
            for (int i = WorldStash.Storage.Count - 1; i >= 0; i--)
                if (Stale(WorldStash.Storage[i].Definition, ch)) { WorldStash.Storage.RemoveAt(i); n++; }
            s.Flags.Set(flag, true);
            if (n > 0) Core.UIMessageEvent.Show("What belonged to the last chapter's journey is gone from your pack.", new Color(0.8f, 0.8f, 0.75f));
            if (n > 0) Debug.Log("[Chapter items] chapter " + ch + ": " + n + " item(s) from earlier chapters removed");
        }
    }
}
