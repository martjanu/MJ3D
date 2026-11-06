using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Stats;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Ruler's Day's merchants (the user, 2026-11-06): the Market Square's ring of fourteen stalls has six that stand
    /// empty all year; for the festival every one of them has a seller, so no stall is empty and none is squeezed in
    /// behind another. Mother Pell's griddle takes the north one; five travelling merchants the rest, each with goods of
    /// their own — and the dearest of them sell gear a step above anything else in the city (a little under the
    /// tournament's own prizes), at prices to save up for. Called by <see cref="VellmarkAct3Festival"/>.
    /// </summary>
    public static class VellmarkFestivalMerchants
    {
        const string ItemDir = "Assets/_Game/Data/Items", ShopDir = "Assets/_Game/Data/Shops";

        /// <summary>The ring's stalls nobody keeps (no stallholder's spot within 3 m), north first.</summary>
        public static List<Transform> EmptyRingStalls()
        {
            var list = new List<Transform>();
            var square = GameObject.Find("Market Square"); if (square == null) return list;
            var keepers = new List<Vector3>();
            foreach (var s in Object.FindObjectsByType<NpcSpot>(FindObjectsSortMode.None)) if (s.id != null && s.id.StartsWith("vm_stall_")) keepers.Add(s.transform.position);
            foreach (Transform t in square.transform)
            {
                if (!t.name.StartsWith("Stall")) continue;
                bool kept = false;
                foreach (var k in keepers) { var d = k - t.position; d.y = 0f; if (d.magnitude < 3f) kept = true; }
                if (!kept) list.Add(t);
            }
            list.Sort((a, b) => b.position.z.CompareTo(a.position.z));
            return list;
        }

        /// <summary>Where a stall's keeper stands: behind it, facing the square (the stallholders' own way).</summary>
        public static Vector3 KeeperAt(Transform stall, Vector3 statue, out Vector3 face)
        {
            Vector3 outward = stall.position - statue; outward.y = 0f; outward.Normalize();
            face = statue;
            return VellmarkAct2.Nav(stall.position + outward * 1.8f, 1.5f);
        }

        struct Merchant { public string id, name, title, look, shop, shopName, greeting, line; public ItemCategory[] buys; public string[] stock; }

        public static void Add(Transform spots, Vector3 statue, List<NpcDefinition> people, List<Transform> stalls)
        {
            var made = MakeItems();
            var merchants = new[]
            {
                new Merchant { id = "fest_arms", name = "Corvo Lir", title = "Swordsmith of Port Lir", look = "warrior_m", shop = "shop_vm_fest_arms", shopName = "Corvo's Lir Steel",
                               greeting = "Port Lir steel, folded and true. Once a year I bring it north, and once a year Vellmark pays what it's worth.",
                               line = "Port Lir steel, the best blades south of the mountains. Not cheap. Nothing good is.",
                               buys = new[] { ItemCategory.Weapon }, stock = new[] { "item_c5_fest_lir_longsword", "item_c5_fest_corsair_sabre", "item_c5_fest_tidecaller_staff" } },
                new Merchant { id = "fest_armour", name = "Ingrid Highmoor", title = "Armourer of Highmoor", look = "warrior_f", shop = "shop_vm_fest_armour", shopName = "Highmoor Plate",
                               greeting = "Highmoor plate and scale. Fitted on the spot. Try it on — the city's Arms Levy is on top, sorry to say.",
                               line = "Highmoor plate. It's turned more swords than you've seen.",
                               buys = new[] { ItemCategory.Armor }, stock = new[] { "item_c5_fest_scale_hauberk", "item_c5_fest_plumed_helm", "item_c5_fest_steel_gauntlets", "item_c5_fest_riding_boots" } },
                new Merchant { id = "fest_jewels", name = "Esmé Faraday", title = "Jeweller from the Capital", look = "noble_f", shop = "shop_vm_fest_jewels", shopName = "Faraday's Charms",
                               greeting = "Charms with a little something in them. Not magic, my dear — well. Not only magic.",
                               line = "A lion for the strong, a moonstone for the clever, a hawk's eye for the quick.",
                               buys = new[] { ItemCategory.Accessory }, stock = new[] { "item_c5_fest_lion_amulet", "item_c5_fest_moonstone_pendant", "item_c5_fest_hawkeye_charm" } },
                new Merchant { id = "fest_alchemist", name = "Aldous Fen", title = "Alchemist of the Capital", look = "mage_m", shop = "shop_vm_fest_alchemy", shopName = "Fen's Draughts",
                               greeting = "Stronger than anything Isolde Crane sells, and twice the price. You get what you pay for.",
                               line = "Draughts for the arena. Drink before, not after.",
                               buys = new[] { ItemCategory.Consumable, ItemCategory.Material }, stock = new[] { "item_c5_fest_greater_health", "item_c5_fest_greater_mana", "item_regen_draught", "item_stamina_tonic" } },
                new Merchant { id = "fest_spices", name = "Hassan Saffar", title = "Spice Trader of Port Lir", look = "merchant", shop = "shop_vm_fest_spices", shopName = "Saffar's Spices",
                               greeting = "Saffron, dates, figs, and wine with cinnamon in it. Taste the south, friend.",
                               line = "Spices from across the sea. The Food Duty they charge here! In Port Lir we'd call it robbery.",
                               buys = new[] { ItemCategory.Consumable }, stock = new[] { "item_fest_spiced_wine", "item_fest_fig_cake", "item_fest_saffron_bread", "item_dried_dates", "item_hot_tea" } },
            };
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var shops = new List<ShopDefinition>(db.shops ?? new ShopDefinition[0]);
            for (int i = 0; i < merchants.Length && i + 1 < stalls.Count; i++)
            {
                var m = merchants[i];
                var shop = Shop(db, m, made);
                if (!shops.Contains(shop)) shops.Add(shop);
                Vector3 at = KeeperAt(stalls[i + 1], statue, out var face);
                string spot = VellmarkAct2.Spot(spots, "vm_fest_" + m.id, at, face);
                var dlg = VellmarkAct2.Graph("c5_" + m.id,
                    VellmarkAct2.Node("hello", true, null, m.line,
                        VellmarkAct2.Choice("Show me your wares.", "", null, new DialogueEffect { kind = EffectKind.OpenService, key = m.shop }),
                        VellmarkAct2.Choice("Farewell.", "")));
                var d = VellmarkAct2.Person(m.id, m.name, m.title, m.look, dlg, m.shop, 7f, spot, "at the stall", 22f, "vm_market_inn_door", "at the inn");
                d.appearsWithFlag = RulersDay.OnFlag; EditorUtility.SetDirty(d);
                people.Add(d);
            }
            db.shops = shops.ToArray();
            var items = new List<ItemDefinition>(db.items ?? new ItemDefinition[0]);
            foreach (var it in made.Values) if (it != null && !items.Contains(it)) items.Add(it);
            db.items = items.ToArray();
            EditorUtility.SetDirty(db);
        }

        static ShopDefinition Shop(GameDatabase db, Merchant m, Dictionary<string, ItemDefinition> made)
        {
            string path = ShopDir + "/" + m.shop + ".asset";
            var shop = AssetDatabase.LoadAssetAtPath<ShopDefinition>(path);
            if (shop == null) { shop = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(shop, path); }
            shop.id = m.shop; shop.shopName = m.shopName; shop.keeper = m.name; shop.greeting = m.greeting;
            shop.buys = m.buys; shop.refreshDays = 1; shop.repairs = false;
            var stock = new List<StockEntry>();
            foreach (var id in m.stock)
            {
                if (!made.TryGetValue(id, out var it)) it = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + id + ".asset");
                if (it == null) { Debug.LogWarning("[Festival] no item " + id); continue; }
                bool one = it.maxStack <= 1;
                stock.Add(new StockEntry { item = it, min = one ? 1 : 3, max = one ? 1 : 8, chance = 1f, always = true });
            }
            shop.stock = stock.ToArray();
            EditorUtility.SetDirty(shop);
            return shop;
        }

        // ---------------------------------------------------------------- the goods

        static Dictionary<string, ItemDefinition> MakeItems()
        {
            var d = new Dictionary<string, ItemDefinition>();
            void Put(ItemDefinition it) { if (it != null) d[it.id] = it; }
            // the blades: a step above anything sold in Vellmark, a little under the lists' own champion's weapons
            Put(Gear("Greyspine/item_c8_greyspine_sword", "item_c5_fest_lir_longsword", "Lir Longsword", "LL", "A long, folded blade from the forges of Port Lir, balanced like a dancer. Brought north for Ruler's Day.", 880,
                     26f, 1.0f, 0f, B(Stat.Strength, 4f)));
            Put(Gear("Greyspine/item_c8_silver_sabre", "item_c5_fest_corsair_sabre", "Corsair's Sabre", "CS", "A curved southern sabre with a basket hilt. Quick in the hand, quicker in the right one.", 860,
                     16f, 0.56f, 0f, B(Stat.CritChance, 0.06f), B(Stat.Dexterity, 2f)));
            Put(Gear("item_ghostwood_staff", "item_c5_fest_tidecaller_staff", "Tidecaller Staff", "TS", "Pale driftwood capped with sea-glass, carved by the tide-priests of Port Lir.", 900,
                     8f, 1.0f, 0f, B(Stat.MaxMana, 40f), B(Stat.ManaRegen, 0.8f), B(Stat.SpellPower, 0f)));
            // the armour
            Put(Gear("item_chainmail", "item_c5_fest_scale_hauberk", "Highmoor Scale Hauberk", "SH", "Overlapping steel scales on oiled leather. Heavier than mail, and much harder to get through.", 900,
                     0f, 1f, 11f, B(Stat.MaxHealth, 30f)));
            Put(Gear("item_iron_helm", "item_c5_fest_plumed_helm", "Plumed Helm", "PH", "A Highmoor helm with a red plume, the kind the knights wear on parade. It stops a blade as well.", 520,
                     0f, 1f, 5f));
            Put(Gear("item_iron_gauntlets", "item_c5_fest_steel_gauntlets", "Highmoor Gauntlets", "HG", "Jointed steel gauntlets. Your grip feels stronger in them.", 480,
                     0f, 1f, 4f, B(Stat.Strength, 2f)));
            Put(Gear("item_leather_boots", "item_c5_fest_riding_boots", "Highmoor Riding Boots", "RB", "Tall boots of hard leather with steel shins. Light on the feet.", 480,
                     0f, 1f, 4f, B(Stat.Dexterity, 2f)));
            // the charms
            Put(Gear("item_drowned_signet", "item_c5_fest_lion_amulet", "Lion Amulet", "LA", "A gold lion's head on a heavy chain. Faraday swears it makes the wearer stronger. It seems to.", 760,
                     0f, 1f, 0f, B(Stat.Strength, 3f), B(Stat.Vitality, 3f)));
            Put(Gear("item_drowned_signet", "item_c5_fest_moonstone_pendant", "Moonstone Pendant", "MP", "A milky moonstone that holds the light a moment after the lamp is gone.", 760,
                     0f, 1f, 0f, B(Stat.Intelligence, 4f), B(Stat.MaxMana, 30f)));
            Put(Gear("item_drowned_signet", "item_c5_fest_hawkeye_charm", "Hawk's-Eye Charm", "HE", "A hawk's eye of amber set in silver. The world seems a little slower with it on.", 760,
                     0f, 1f, 0f, B(Stat.Dexterity, 3f), B(Stat.CritChance, 0.03f)));
            // the alchemist's draughts
            Put(Potion("item_minor_health_potion", "item_c5_fest_greater_health", "Greater Healing Draught", "GH", "Aldous Fen's own recipe: a red draught that closes wounds as you watch.", 90, 260f, 0f));
            Put(Potion("item_minor_mana_potion", "item_c5_fest_greater_mana", "Greater Mana Draught", "GM", "A blue draught, cold as a mountain stream. The mind clears at once.", 90, 0f, 220f));
            // the spice trader's fare
            Put(Food("item_hot_tea", "item_fest_spiced_wine", "Spiced Wine", "SW", "Red wine warmed with cinnamon and clove, the way they drink it in Port Lir.", 0.1f, 20f, 40f, 10f, 18));
            Put(Food("item_dried_dates", "item_fest_fig_cake", "Fig Cake", "FC", "Dense, dark and sweet: figs and honey pressed into a cake. Keeps for weeks.", 0.35f, 0f, 30f, 0f, 14));
            Put(Food("item_bread", "item_fest_saffron_bread", "Saffron Bread", "SB", "Golden bread with saffron and raisins. The smell alone draws a crowd.", 0.4f, 0f, 20f, 0f, 12));
            return d;
        }

        static StatBonus B(Stat s, float flat) => new StatBonus(s, flat);

        static ItemDefinition Clone(string proto, string id)
        {
            var src = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + proto + ".asset");
            if (src == null) { Debug.LogError("[Festival] no prototype " + proto); return null; }
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null) { d = Object.Instantiate(src); AssetDatabase.CreateAsset(d, p); } else EditorUtility.CopySerialized(src, d);
            d.name = id; d.id = id;
            return d;
        }

        static ItemDefinition Gear(string proto, string id, string name, string label, string text, int value, float damage, float interval, float armor, params StatBonus[] bonuses)
        {
            var d = Clone(proto, id); if (d == null) return null;
            d.displayName = name; d.shortLabel = label; d.description = text; d.value = value;
            if (damage > 0f) { d.damage = damage; d.attackInterval = interval; }
            if (armor > 0f) d.armor = armor;
            d.bonuses = bonuses;
            // a role's gear asks for its attribute (a little under the lists' champion's weapons, which ask 14)
            d.requirements = d.role == GearRole.Any ? new StatRequirement[0] : new[] { new StatRequirement(d.RoleStat, 12) };
            d.iconColor = new Color(1f, 0.86f, 0.5f);
            EditorUtility.SetDirty(d);
            return d;
        }

        static ItemDefinition Potion(string proto, string id, string name, string label, string text, int value, float health, float mana)
        {
            var d = Clone(proto, id); if (d == null) return null;
            d.displayName = name; d.shortLabel = label; d.description = text; d.value = value;
            d.restoreHealth = health; d.restoreMana = mana;
            EditorUtility.SetDirty(d);
            return d;
        }

        static ItemDefinition Food(string proto, string id, string name, string label, string text, float hunger, float health, float stamina, float over, int value)
        {
            var d = Clone(proto, id); if (d == null) return null;
            d.displayName = name; d.shortLabel = label; d.description = text;
            d.restoreHunger = hunger; d.restoreHealth = health; d.restoreStamina = stamina; d.overSeconds = over; d.value = value;
            d.iconColor = new Color(1f, 0.82f, 0.55f);
            EditorUtility.SetDirty(d);
            return d;
        }
    }
}
