using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter III data: the fishmen (the dusk kind and the deep kind of the black hours), what they drop, the keeper's
    /// two jobs (the tide, then thirty fish) and his little shop at the top of the lighthouse.
    /// </summary>
    public static partial class CoastBuilder
    {
        const string EnemyFolder = "Assets/_Game/Data/Enemies", LootFolder = "Assets/_Game/Data/Loot", ShopFolder = "Assets/_Game/Data/Shops";
        public const string FishmanId = "enemy_fishman", DeepFishmanId = "enemy_fishman_deep";

        static ItemDefinition Itm(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + id + ".asset");

        /// <summary>Fishmen, the keeper's quests and shop. Returns the quests and the shop to register.</summary>
        static void BuildFishmenData(List<Object> quests, List<Object> shops, List<Object> enemies)
        {
            // ---- what they drop: a little salt, a fish, now and then a pearl
            LootTable Loot(string name, int gmin, int gmax, params LootEntry[] e)
            {
                string p = LootFolder + "/" + name + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(p);
                if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, p); }
                t.goldMin = gmin; t.goldMax = gmax; t.entries = e; t.gearChance = 0f; t.gearPool = new ItemDefinition[0];
                EditorUtility.SetDirty(t); return t;
            }
            LootEntry E(string id, float ch, int mn = 1, int mx = 1) => new LootEntry { item = Itm(id), chance = ch, min = mn, max = mx };
            var lFish = Loot("Loot_Fishman", 2, 8, E("item_fish_herring_raw", 0.25f), E("item_salted_fish", 0.1f), E("item_pearl", 0.03f));
            var lDeep = Loot("Loot_DeepFishman", 6, 18, E("item_fish_mackerel_raw", 0.3f), E("item_pearl", 0.08f), E("item_lantern_oil", 0.15f, 1, 2));

            // ---- the fishmen: hunched, sea-green, crawling up out of the harbour
            var proto = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyFolder + "/SkeletonWarrior.asset");
            var orc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/OrcVisual.prefab");
            EnemyDefinition Enemy(string asset, string id, string name, Color tint, float hp, float armor, float speed, float dmg, float windup, float cd, int xp, float scale, LootTable loot)
            {
                string p = EnemyFolder + "/" + asset + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
                if (d == null) { d = proto != null ? Object.Instantiate(proto) : ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, p); }
                else if (proto != null) EditorUtility.CopySerialized(proto, d);
                d.name = asset; d.id = id; d.displayName = name; d.tags = CreatureTag.Beast;
                d.visualPrefab = orc; d.visualTint = tint; d.creature = CreatureKind.None; d.color = tint;
                d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.attackDamage = dmg; d.attackRange = 1.4f; d.windup = windup; d.attackCooldown = cd;
                d.poisonPerSecond = 0f; d.poisonSeconds = 0f; d.knockback = 0.8f; d.isRanged = false;
                d.aggroRange = 13f; d.leashRange = 80f; d.relentless = true; d.packAlertRadius = 10f; d.role = EnemyRole.None;
                d.xp = xp; d.scale = scale; d.lootTable = loot;
                EditorUtility.SetDirty(d); return d;
            }
            var fishman = Enemy("Fishman", FishmanId, "Fishman", new Color(0.32f, 0.52f, 0.5f), 160f, 4f, 3.4f, 16f, 0.55f, 1.4f, 40, 1f, lFish);
            var deep = Enemy("DeepFishman", DeepFishmanId, "Deep Fishman", new Color(0.16f, 0.3f, 0.36f), 340f, 8f, 4.1f, 30f, 0.5f, 1.2f, 95, 1.15f, lDeep);
            enemies.Add(fishman); enemies.Add(deep);

            // ---- the keeper's jobs
            quests.Add(Quest(CoastManager.TideQuest, "The Tide Comes In", true, "Tobias Wren",
                "Every night, as the light goes, the drowned town crawls up out of the harbour. Tobias says the ones that come out in the black hours are worse. Kill some at dusk and some in the dead of night — then go back up the lighthouse and tell him he isn't mad.",
                "Climb back up to Tobias at the top of the lighthouse.", Rw(80, 900),
                Obj(ObjectiveKind.Kill, FishmanId, 5, "Kill fishmen at dusk"),
                Obj(ObjectiveKind.Kill, DeepFishmanId, 3, "Kill fishmen in the dead of night (pitch black)")));
            quests.Add(Quest(CoastManager.FishQuest, "Thirty Fish", true, "Tobias Wren",
                "Tobias can't leave the lamp, and the piers are no place for an old man after dark. Catch him thirty fish — any kind, raw — and bring them up to him.",
                "Bring the fish up to Tobias in the lighthouse.", Rw(120, 800),
                Obj(ObjectiveKind.Collect, "item_fish_*_raw", 30, "Catch fish (any kind, raw)")));

            // ---- his shop: rain gear and oil; he takes your odds and ends off your hands
            string sp = ShopFolder + "/" + CoastBuilder.KeeperShop + ".asset";
            var shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>(sp);
            if (shop == null) { shop = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(shop, sp); }
            StockEntry S(string id, int mn, int mx, float ch = 1f, bool always = false) => new StockEntry { item = Itm(id), min = mn, max = mx, chance = ch, always = always };
            shop.id = CoastBuilder.KeeperShop; shop.shopName = "The Keeper's Stores"; shop.keeper = "Tobias Wren";
            shop.greeting = "Oil, oilskins and hard biscuit. And I'll take whatever junk you've dragged up my stairs — I can always use it for something.";
            shop.buys = new[] { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Accessory, ItemCategory.Material, ItemCategory.Consumable, ItemCategory.Misc };
            shop.stock = new[]
            {
                S("item_sou_wester", 1, 1, 1f, true), S("item_oilskin_coat", 1, 1, 1f, true),
                S("item_lantern_oil", 8, 20, 1f, true), S("item_ship_biscuit", 3, 8), S("item_salted_fish", 2, 5), S("item_torch", 1, 3, 0.7f),
            };
            shop.refreshDays = 2; shop.repairs = false;
            EditorUtility.SetDirty(shop);
            shops.Add(shop);
        }
    }
}
