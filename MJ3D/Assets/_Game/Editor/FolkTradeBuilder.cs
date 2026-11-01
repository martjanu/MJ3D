using System.Collections.Generic;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Some of the towns' people trade a little from what their work gives them (the user, 2026-11-01): Hobb's farm,
    /// Tobin's kitchen and Elin's herbs in Ashvale, Old Pim's galley in Saltreach, Talo's pool in Sunwell, Gerd and Hilde
    /// in Emberfall. Each gets a small shop (<c>shop_folk_*</c>) and runs it (the talk then offers "Let's do business").
    /// Safe to run again.
    /// </summary>
    public static class FolkTradeBuilder
    {
        struct Trade { public string npc, shop, name, greeting; public ItemCategory[] buys; public string[] stock; }

        static readonly Trade[] Trades =
        {
            new Trade { npc = "npc_hobb", shop = "shop_folk_hobb", name = "Hobb's Farm Cart", greeting = "Fresh from the field. Well — fresh this week.",
                        buys = new[] { ItemCategory.Consumable, ItemCategory.Material }, stock = new[] { "item_bread", "item_red_apple", "item_wild_berries", "item_raw_meat" } },
            new Trade { npc = "npc_tobin", shop = "shop_folk_tobin", name = "Tobin's Kitchen Door", greeting = "Marta doesn't need to know. Something hot?",
                        buys = new[] { ItemCategory.Consumable }, stock = new[] { "item_cooked_meat", "item_bread", "item_hot_tea" } },
            new Trade { npc = "npc_elin", shop = "shop_folk_elin", name = "Elin's Herbs", greeting = "Selwyn would charge you double. Don't tell him.",
                        buys = new[] { ItemCategory.Material, ItemCategory.Consumable }, stock = new[] { "item_cave_herb", "item_minor_health_potion", "item_tea_leaves" } },
            new Trade { npc = "npc_crew_pim", shop = "shop_folk_pim", name = "Old Pim's Galley", greeting = "Ship's stores. Don't ask whose ship.",
                        buys = new[] { ItemCategory.Consumable }, stock = new[] { "item_salted_fish", "item_ship_biscuit", "item_hot_tea" } },
            new Trade { npc = "npc_talo", shop = "shop_folk_talo", name = "Talo's Pool", greeting = "Water's the village's. The skins and the dates are mine.",
                        buys = new[] { ItemCategory.Consumable }, stock = new[] { "item_waterskin", "item_dried_dates", "item_bread" } },
            new Trade { npc = "npc_c8_gerd", shop = "shop_folk_gerd", name = "Gerd's Goods", greeting = "Whatever you need for the mountain, I've got it. For a price.",
                        buys = new[] { ItemCategory.Misc, ItemCategory.Material, ItemCategory.Consumable }, stock = new[] { "item_torch", "item_lantern_oil", "item_waterskin", "item_bread", "item_cooked_meat" } },
            new Trade { npc = "npc_c8_hilde", shop = "shop_folk_hilde", name = "Hilde's Furs", greeting = "Warm leather, sewn tight. The pass doesn't forgive thin coats.",
                        buys = new[] { ItemCategory.Armor }, stock = new[] { "item_leather_cap", "item_leather_gloves", "item_leather_boots", "item_padded_tunic" } },
        };

        [MenuItem("Ashvale/Folk: shops for the towns' traders")]
        public static void Build()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) { Debug.LogError("[FolkTrade] no GameDatabase"); return; }
            var shops = new List<ShopDefinition>(db.shops ?? new ShopDefinition[0]);
            int made = 0;
            foreach (var t in Trades)
            {
                var npc = Npc(t.npc);
                if (npc == null) { Debug.LogWarning("[FolkTrade] no " + t.npc); continue; }
                if (!string.IsNullOrEmpty(npc.runsService) && npc.runsService != t.shop) { Debug.LogWarning("[FolkTrade] " + t.npc + " already runs " + npc.runsService); continue; }
                string path = "Assets/_Game/Data/Shops/" + t.shop + ".asset";
                var shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>(path);
                if (shop == null) { shop = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(shop, path); }
                shop.id = t.shop; shop.shopName = t.name; shop.keeper = npc.displayName; shop.greeting = t.greeting;
                shop.buys = t.buys; shop.refreshDays = 2; shop.repairs = false;
                var stock = new List<StockEntry>();
                foreach (var id in t.stock)
                {
                    var it = db.FindItem(id);
                    if (it == null) { Debug.LogWarning("[FolkTrade] missing " + id); continue; }
                    bool one = it.maxStack <= 1;
                    stock.Add(new StockEntry { item = it, min = one ? 1 : 2, max = one ? 1 : 5, chance = 1f, always = true });
                }
                shop.stock = stock.ToArray();
                EditorUtility.SetDirty(shop);
                if (!shops.Contains(shop)) shops.Add(shop);
                npc.runsService = t.shop; EditorUtility.SetDirty(npc);
                made++;
            }
            db.shops = shops.ToArray(); EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log("[FolkTrade] " + made + " folk shops.");
        }

        static NpcDefinition Npc(string id)
        {
            foreach (var g in AssetDatabase.FindAssets("t:NpcDefinition"))
            {
                var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (d != null && d.id == id) return d;
            }
            return null;
        }
    }
}
