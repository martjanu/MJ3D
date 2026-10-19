using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// "Ashvale/Apply Quest Rewards and Prices" (idempotent; re-run after Build Quests / Build Story, which
    /// write their older numbers): shop prices x2.5 to buy and 30 % back when selling, and Chapter I quest gold
    /// raised to match, so every side quest pays something worth having. The alchemist also buys mage gear.
    /// </summary>
    public static class RewardsPass
    {
        static readonly (string id, int gold)[] Gold =
        {
            ("q_intro_trust", 40), ("q_main_first_descent", 100), ("q_main_bones", 200), ("q_main_deeper", 300),
            ("q_main_queen", 750), ("q_main_stranger", 120), ("q_side_rats", 75), ("q_side_silk", 200),
            ("q_side_ectoplasm", 160), ("q_side_lantern", 70), ("q_side_shiny", 60), ("q_side_fennick", 60),
            ("q_side_tobin", 70), ("q_side_ore", 160), ("q_side_herbs", 80), ("q_love_favour1", 50),
            ("q_love_favour2", 60),
        };

        [MenuItem("Ashvale/Apply Quest Rewards and Prices")]
        public static void Apply()
        {
            int n = 0;
            foreach (var (id, gold) in Gold)
            {
                var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/_Game/Data/Quests/" + id + ".asset");
                if (q == null) { Debug.LogWarning("[Rewards] missing quest " + id); continue; }
                var r = q.reward; r.gold = gold; q.reward = r;
                EditorUtility.SetDirty(q); n++;
            }
            var eco = AssetDatabase.LoadAssetAtPath<Economy.EconomyConfig>("Assets/_Game/Data/EconomyConfig.asset");
            if (eco != null) { eco.buyMarkup = 2.5f; eco.sellRate = 0.3f; EditorUtility.SetDirty(eco); }
            foreach (var shopId in new[] { "shop_alchemist", "shop_desert_healer" })
            {
                var s = AssetDatabase.LoadAssetAtPath<Economy.ShopDefinition>("Assets/_Game/Data/Shops/" + shopId + ".asset");
                if (s != null) { s.buysMageGear = true; EditorUtility.SetDirty(s); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Rewards] " + n + " quest rewards set, prices x2.5 / 30 %");
        }
    }
}
