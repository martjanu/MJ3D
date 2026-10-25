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
            // ---- what they drop: almost always nothing (there are many of them — no farming). About one in ten has
            //      something: a fish, a little salted fish, very rarely a pearl. No gold.
            LootTable Loot(string name, int gmin, int gmax, params LootEntry[] e)
            {
                string p = LootFolder + "/" + name + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<LootTable>(p);
                if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, p); }
                t.goldMin = gmin; t.goldMax = gmax; t.entries = e; t.gearChance = 0f; t.gearPool = new ItemDefinition[0];
                EditorUtility.SetDirty(t); return t;
            }
            LootEntry E(string id, float ch, int mn = 1, int mx = 1) => new LootEntry { item = Itm(id), chance = ch, min = mn, max = mx };
            var lFish = Loot("Loot_Fishman", 0, 0, E("item_fish_herring_raw", 0.06f), E("item_salted_fish", 0.03f), E("item_pearl", 0.01f));
            var lDeep = Loot("Loot_DeepFishman", 0, 0, E("item_fish_mackerel_raw", 0.06f), E("item_lantern_oil", 0.04f, 1, 2), E("item_pearl", 0.02f));

            // ---- the fishmen: hunched, sea-green, crawling up out of the harbour
            var proto = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyFolder + "/SkeletonWarrior.asset");
            // the fishman model (the anglerfish body the Moonbound wears); FishmanLook.Dim gives it its everyday marsh skin
            var orc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/AnglerVisual.prefab")
                   ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/OrcVisual.prefab");
            EnemyDefinition Enemy(string asset, string id, string name, Color tint, float hp, float armor, float speed, float dmg, float windup, float cd, int xp, float scale, LootTable loot)
            {
                string p = EnemyFolder + "/" + asset + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
                if (d == null) { d = proto != null ? Object.Instantiate(proto) : ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, p); }
                else if (proto != null) EditorUtility.CopySerialized(proto, d);
                d.name = asset; d.id = id; d.displayName = name; d.tags = CreatureTag.Beast;
                d.visualPrefab = orc; d.visualTint = orc != null && orc.name == "AnglerVisual" ? Color.white : tint; d.creature = CreatureKind.None; d.color = tint;
                d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.attackDamage = dmg; d.attackRange = 1.4f; d.windup = windup; d.attackCooldown = cd;
                d.poisonPerSecond = 0f; d.poisonSeconds = 0f; d.knockback = 0.8f; d.isRanged = false;
                // they find you by sight (FishmanBrain: a view cone, walls block it, a carried light shows from afar);
                // this is only the short all-round sense for someone right next to them
                d.aggroRange = 3.5f; d.leashRange = 80f; d.relentless = true; d.packAlertRadius = 14f; d.role = EnemyRole.None;
                d.xp = xp; d.scale = scale; d.lootTable = loot;
                EditorUtility.SetDirty(d); return d;
            }
            var fishman = Enemy("Fishman", FishmanId, "Fishman", new Color(0.32f, 0.52f, 0.5f), 160f, 4f, 3.4f, 16f, 0.55f, 1.4f, 110, 0.9f, lFish);
            var deep = Enemy("DeepFishman", DeepFishmanId, "Deep Fishman", new Color(0.16f, 0.3f, 0.36f), 340f, 8f, 4.1f, 30f, 0.5f, 1.2f, 240, 1.05f, lDeep);
            enemies.Add(fishman); enemies.Add(deep);

            // ---- the keeper's jobs
            quests.Add(Quest(CoastManager.TideQuest, "The Tide Comes In", true, "Tobias Wren",
                "Every night, as the light goes, the drowned town crawls up out of the harbour. Tobias says the ones that come out in the black hours are worse. Kill some at dusk and some in the dead of night — then go back up the lighthouse and tell him he isn't mad.",
                "Climb back up to Tobias at the top of the lighthouse.", Rw(0, 900),
                Obj(ObjectiveKind.Kill, FishmanId, 5, "Kill fishmen at dusk"),
                Obj(ObjectiveKind.Kill, DeepFishmanId, 3, "Kill fishmen in the dead of night")));
            quests.Add(Quest(CoastManager.FishQuest, "Thirty Fish", true, "Tobias Wren",
                "Tobias can't leave the lamp, and the piers are no place for an old man after dark. Catch him thirty fish — any kind, raw — and bring them up to him.",
                "Bring the fish up to Tobias in the lighthouse.", Rw(0, 800),
                Obj(ObjectiveKind.Collect, "item_fish_*_raw", 30, "Catch fish (any kind, raw)")));

            // ---- the last jobs: mend the light, light it, a night in the town, the walk home, and a ship
            quests.Add(Quest(Chapter3Story.PartsQuest, "Mending the Light", true, "Tobias Wren",
                "The great lamp has been half blind for years. If it burned properly, a passing ship would see it and put in. Five parts are missing — and Tobias swears they're all still somewhere in the town: search the houses and their chests.",
                "Bring the parts up to Tobias.", Rw(0, 1200),
                Obj(ObjectiveKind.Collect, "item_lamp_prism", 1, "A lamp prism (the old captain kept things safe)"),
                Obj(ObjectiveKind.Collect, "item_lamp_burner", 1, "A brass burner (someone smoked fish with it)"),
                Obj(ObjectiveKind.Collect, "item_lamp_chimney", 1, "A lamp chimney (the chandlery sold glass)"),
                Obj(ObjectiveKind.Collect, "item_lamp_reflector", 1, "A silvered reflector (the harbour office?)"),
                Obj(ObjectiveKind.Collect, "item_lamp_clockwork", 1, "The clockwork drive (never delivered — a warehouse?)")));
            quests.Add(Quest(Chapter3Story.OilQuest, "Oil for the Lamp", true, "Tobias Wren",
                "The lamp is mended, but she drinks: twenty flasks of oil to fill her reservoir. Then she can be lit.",
                "Bring the oil up to Tobias.", Rw(0, 900),
                Obj(ObjectiveKind.Collect, "item_lantern_oil", 20, "Lantern oil (twenty flasks)")));
            quests.Add(Quest(Chapter3Story.ShoreQuest, "Shore Leave", true, "Tobias Wren",
                "Tobias hasn't set foot in the town in a year. He wants to sit by your fire in the square, drink from the fountain and spend one night under the sky. He'll set off at first light — and he's slow.",
                "Dawn. He made it through the night.", Rw(0, 1400),
                Obj(ObjectiveKind.Flag, Chapter3Story.AtCamp, 1, "Walk with Tobias to your camp in the square"),
                Obj(ObjectiveKind.Flag, Chapter3Story.NightDone, 1, "Keep him safe through the night")));
            quests.Add(Quest(Chapter3Story.HomeQuest, "The Long Way Home", true, "Tobias Wren",
                "Tobias stayed too long. Now he's hurrying home to light his lamp — and the dark will catch him on the way. Keep the fishmen off him until he's on his stair.",
                "He's on his stair — safe.", Rw(0, 1800),
                Obj(ObjectiveKind.Flag, Chapter3Story.Home, 1, "Get Tobias home to the lighthouse alive")));
            quests.Add(Quest(Chapter3Story.ShipQuest, "Passage Out", true, "Captain Maren Holt",
                "A ship saw the light and came in to the west quay. Her crew are looking about the town today; they sail before dark. Be aboard by then.",
                "Aboard.", Rw(0, 500),
                Obj(ObjectiveKind.Flag, Chapter3Story.MetCaptain, 1, "Talk to the captain"),
                Obj(ObjectiveKind.Flag, Chapter3Story.Boarded, 1, "Be aboard before dark (they all head back in the late afternoon)")));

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
