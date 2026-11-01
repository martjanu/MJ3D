using System.Collections.Generic;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Vellmark's market square stalls (Chapter V, 2026-10-31): the seven stallholders the city builder put at the stalls
    /// get a trade each — a shop (<c>shop_vm_stall_N</c>) they buy and sell from, and a title — and the cartographer
    /// sells the Map of Vellmark (<see cref="City.VellmarkChart"/>). Safe to run again: everything is found and updated.
    /// Run after "Build Vellmark" (that one resets the stallholders' titles to "Merchant").
    /// </summary>
    public static class VellmarkMarket
    {
        const string ItemDir = "Assets/_Game/Data/Items", ShopDir = "Assets/_Game/Data/Shops", NpcDir = "Assets/_Game/Data/Npcs";

        struct Stall
        {
            public string title, shopName, greeting;
            public ItemCategory[] buys;
            public bool buysMageGear;
            public string[] stock;
        }

        static readonly ItemCategory[] Everything = { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Accessory, ItemCategory.Consumable, ItemCategory.Material, ItemCategory.SkillBook, ItemCategory.Misc };

        static readonly Stall[] Stalls =
        {
            new Stall { title = "Cartographer", shopName = "Pennywort's Maps & Charts", greeting = "Lost? Everybody's lost in Vellmark. A map, friend — every street, every inn, the Guild, the Arena. Before the Market Toll, a bargain.",
                        buys = new[] { ItemCategory.Misc }, stock = new[] { City.VellmarkChart.MapItemId } },
            new Stall { title = "Greengrocer", shopName = "Marla's Greens", greeting = "Fresh this morning, most of it. The Food Duty's on top — don't look at me, look at the Magistracy.",
                        buys = new[] { ItemCategory.Consumable }, stock = new[] { "item_bread", "item_red_apple", "item_wild_berries", "item_dried_dates", "item_salted_fish", "item_cooked_meat", "item_hot_tea" } },
            new Stall { title = "Rag-and-Bone Man", shopName = "Dorrin Vale, Buyer of Anything", greeting = "Old boots, old swords, old nets, old anything. I buy it all — the Trade Levy takes its bite, but I don't argue with the city.",
                        buys = Everything, buysMageGear = true, stock = new[] { "item_empty_bottle", "item_junk_net", "item_sailcloth", "item_junk_driftwood" } },
            new Stall { title = "Herbalist", shopName = "Isolde Crane's Remedies", greeting = "Tonics, draughts and herbs. The Physic Duty's the city's; the cure's mine.",
                        buys = new[] { ItemCategory.Consumable, ItemCategory.Material }, stock = new[] { "item_minor_health_potion", "item_minor_mana_potion", "item_regen_draught", "item_stamina_tonic", "item_cave_herb", "item_tea_leaves" } },
            new Stall { title = "Tinker", shopName = "Pell Marrow, Tinker", greeting = "Pots mended, lamps trimmed, rods restrung. And sold, if you'd rather.",
                        buys = new[] { ItemCategory.Misc, ItemCategory.Material }, stock = new[] { "item_torch", "item_lantern", "item_lantern_oil", "item_fishing_rod", "item_waterskin", "item_small_bag", "item_bucket_empty" } },
            new Stall { title = "Chandler", shopName = "Wenna Tallow's Lights", greeting = "Candles, oil and storm lanterns. They taxed the oil again — light's a luxury in this city.",
                        buys = new[] { ItemCategory.Material, ItemCategory.Misc }, stock = new[] { "item_tallow", "item_lantern_oil", "item_storm_lantern", "item_torch", "item_sea_salt" } },
            new Stall { title = "Second-hand Arms", shopName = "Rook's Used Steel", greeting = "Every blade here's seen a fight, and lived. Mostly. The Arms Levy's on top, mind.",
                        buys = new[] { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Accessory }, stock = new[] { "item_worn_shortsword", "item_rondel_dagger", "item_iron_mace", "item_wooden_shield", "item_leather_cap", "item_leather_gloves", "item_leather_boots", "item_padded_tunic", "item_chainmail" } },
            // hot food off the griddle (the user, 2026-11-01: somebody has to sell food)
            new Stall { title = "Cook", shopName = "Tilda's Hot Food", greeting = "Hot off the griddle! Sausage, pie, a fish fresh off the boat. The Food Duty's on top — eat first, curse the Magistracy after.",
                        buys = new[] { ItemCategory.Consumable }, stock = new[] { "item_cooked_meat", "item_fest_spiced_sausage", "item_fest_fish_pie", "item_fish_cod_cooked", "item_fish_herring_cooked", "item_bread", "item_hot_tea" } },
        };

        [MenuItem("Ashvale/Chapter 5/Build the market stalls")]
        public static void Build()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) { Debug.LogError("[VellmarkMarket] No GameDatabase."); return; }
            var map = MakeMap();
            var items = new List<ItemDefinition>(db.items ?? new ItemDefinition[0]);
            if (!items.Contains(map)) items.Add(map);
            db.items = items.ToArray();
            var shops = new List<ShopDefinition>(db.shops ?? new ShopDefinition[0]);
            int made = 0;
            for (int i = 0; i < Stalls.Length; i++)
            {
                var st = Stalls[i];
                var npc = AssetDatabase.LoadAssetAtPath<NpcDefinition>(NpcDir + "/npc_c5_merchant_" + i + ".asset");
                if (npc == null) { Debug.LogWarning("[VellmarkMarket] No stallholder " + i); continue; }
                string id = City.TownTalk.StallShopPrefix + i, path = ShopDir + "/" + id + ".asset";
                var shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>(path);
                if (shop == null) { shop = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(shop, path); }
                shop.id = id; shop.shopName = st.shopName; shop.keeper = npc.displayName; shop.greeting = st.greeting;
                shop.buys = st.buys; shop.buysMageGear = st.buysMageGear; shop.refreshDays = 2; shop.repairs = false;
                var stock = new List<StockEntry>();
                foreach (var itemId in st.stock)
                {
                    var it = itemId == City.VellmarkChart.MapItemId ? map : Find(db, itemId);
                    if (it == null) { Debug.LogWarning("[VellmarkMarket] Missing item " + itemId); continue; }
                    bool one = it.maxStack <= 1;
                    stock.Add(new StockEntry { item = it, min = one ? 1 : 3, max = one ? 2 : 8, chance = 1f, always = true });
                }
                shop.stock = stock.ToArray();
                EditorUtility.SetDirty(shop);
                if (!shops.Contains(shop)) shops.Add(shop);
                npc.title = st.title; npc.runsService = id;
                EditorUtility.SetDirty(npc);
                made++;
            }
            db.shops = shops.ToArray();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            BakeChart();
            Debug.Log("[VellmarkMarket] " + made + " stalls, the Map of Vellmark.");
        }

        /// <summary>The city chart painted once into Art/Resources/Maps/Vellmark.png (the game loads it; painting it at
        /// run time took over a second).</summary>
        static void BakeChart()
        {
            const string path = "Assets/_Game/Art/Resources/Maps/Vellmark.png";
            var tex = City.VellmarkChart.Paint();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp;
                imp.npotScale = TextureImporterNPOTScale.None; imp.maxTextureSize = 1024; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.None;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
        }

        static ItemDefinition Find(GameDatabase db, string id)
        {
            foreach (var it in db.items) if (it != null && it.id == id) return it;
            return null;
        }

        /// <summary>The Map of Vellmark: held in the off hand it shows the minimap; Tab opens the whole city.</summary>
        static ItemDefinition MakeMap()
        {
            string path = ItemDir + "/" + City.VellmarkChart.MapItemId + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            var like = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/item_sunscar_map.asset");
            d.id = City.VellmarkChart.MapItemId; d.displayName = "Map of Vellmark";
            d.description = "Hob Pennywort's map of the city: every district, street and landmark, and room in the margins for what people tell you. Hold it to see where you are; press Tab to study it.";
            d.shortLabel = "VM"; d.icon = like != null ? like.icon : null; d.iconColor = new Color(0.78f, 0.82f, 0.68f);
            d.category = ItemCategory.Misc; d.slot = EquipSlot.OffHand; d.weight = 0.2f; d.value = 40; d.maxStack = 1;
            d.canRollRarity = false;
            EditorUtility.SetDirty(d);
            return d;
        }
    }
}
