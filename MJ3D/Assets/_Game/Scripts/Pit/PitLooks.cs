using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Which character model a prisoner wears: the 20 prisoner types (Blender/tools/ch6_prisoners.py) as
    /// Resources/Visuals/V5_&lt;look&gt;; a look without its model falls back to its KayKit base (the Vellmark person it
    /// was made from). Old Corvin Ash wears his own (V5_corvin).
    /// </summary>
    public static class PitLooks
    {
        static readonly Dictionary<string, string> Bases = new Dictionary<string, string>
        {
            { "pr_worn_1", "commoner_m" }, { "pr_worn_2", "commoner_f" }, { "pr_worn_3", "mage_m" }, { "pr_worn_4", "priest" }, { "pr_worn_5", "noble_m" },
            { "pr_beaten_1", "warrior_m" }, { "pr_beaten_2", "rogue_f" }, { "pr_beaten_3", "sailor" }, { "pr_beaten_4", "lamplighter" }, { "pr_beaten_5", "warrior_f" },
            { "pr_mad_1", "beggar" }, { "pr_mad_2", "mage_f" }, { "pr_mad_3", "fisherman" }, { "pr_mad_4", "bard" }, { "pr_mad_5", "merchant" },
            { "pr_killer_1", "warrior_b" }, { "pr_killer_2", "rogue_m" }, { "pr_killer_3", "smith" }, { "pr_killer_4", "guard" }, { "pr_killer_5", "dealer" },
            { PitWorld.CorvinId, "corvin" },
        };

        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();

        /// <summary>The model for a look: its own once exported, else its base.</summary>
        public static GameObject Visual(string look, out bool stand_in)
        {
            stand_in = false;
            if (string.IsNullOrEmpty(look)) look = "pr_worn_1";
            if (cache.TryGetValue(look, out var v) && v != null) { stand_in = !v.name.EndsWith(look); return v; }
            v = Resources.Load<GameObject>("Visuals/V5_" + look);
            if (v == null && Bases.TryGetValue(look, out var b)) { v = Resources.Load<GameObject>("Visuals/V5_" + b); stand_in = true; }
            if (v == null) { v = Resources.Load<GameObject>("Visuals/VillagerVisual"); stand_in = true; }
            cache[look] = v;
            return v;
        }
    }
}
