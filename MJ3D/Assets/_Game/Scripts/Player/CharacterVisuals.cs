using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Who looks like what, in one place: the hero's model, and every named person's model wherever they appear —
    /// walking the town, standing in a cutscene, acting in the gallery. The table is written by the visuals builder
    /// (Resources/Visuals/NpcVisualTable) from the NPC definitions; names not in it fall back to the plain villager.
    /// </summary>
    public static class CharacterVisuals
    {
        static GameObject hero, villager; static NpcVisualTable table; static bool tableLoaded;

        /// <summary>The hero's body (the chunky KayKit one; the old mini-character if it's missing).</summary>
        public static GameObject Hero => hero != null ? hero : (hero = Resources.Load<GameObject>("Visuals/V5_hero") ?? Resources.Load<GameObject>("Visuals/HeroVisual"));

        /// <summary>A nobody: the untextured villager that gets tinted.</summary>
        public static GameObject Villager => villager != null ? villager : (villager = Resources.Load<GameObject>("Visuals/VillagerVisual"));

        /// <summary>The model for a named person (display name or npc id), or null when they have none of their own.</summary>
        public static GameObject ForName(string nameOrId)
        {
            if (string.IsNullOrEmpty(nameOrId)) return null;
            if (!tableLoaded) { tableLoaded = true; table = Resources.Load<NpcVisualTable>("Visuals/NpcVisualTable"); }
            return table != null ? table.Find(nameOrId) : null;
        }

        /// <summary>A named person's model, or the villager tinted when they have none. <paramref name="own"/> says which it was (the villager wants its tint).</summary>
        public static GameObject ForNameOrVillager(string nameOrId, out bool own)
        {
            var p = ForName(nameOrId); own = p != null;
            return p != null ? p : Villager;
        }

        /// <summary>Desert crowd (Sunwell): the chapter's own people, taken in turn, for the nameless villagers of its cutscenes and siege.</summary>
        public static GameObject DesertExtra(int index)
        {
            var names = new[] { "c2_talo", "c2_yara", "c2_mesa", "c2_pell" };
            return ForName(names[Mathf.Abs(index) % names.Length]);
        }
    }
}
