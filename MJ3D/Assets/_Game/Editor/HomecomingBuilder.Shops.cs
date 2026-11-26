using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Homecoming;
using Ashvale.Items;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Her in Chapter IX's Ashvale as the town's only shopkeeper (the user, 2026-11-25): her day (the spots are made by
    /// <see cref="BuildRuins"/>), her talk with "I need to buy a few things", and the two shops still standing with
    /// Chapter IX's shelves, one pair under each girl's name (<see cref="KeptCounter.ShopFor"/>). Menu "Ashvale/Chapter
    /// 9/Build her shops and her day (data)"; <see cref="BuildHollow"/> runs it too.
    /// </summary>
    public static partial class HomecomingBuilder
    {
        public const string HerRoad = "c9_her_road", HerSquare = "c9_her_square", HerGuild = "c9_her_guild", HerHollow = "c9_her_hollow",
                            HerInnTable = "c9_her_inn_table", HerBed = "c9_her_bed";

        /// <summary>She takes whatever he brings to either counter (the user, 2026-11-26: "I must be able to sell every item
        /// to Elin"): she's the only one left to buy anything (an empty list buys all but the bound story items).</summary>
        static readonly ItemCategory[] Anything = new ItemCategory[0];
        /// <summary>The fewest torches on either shelf (the user, 2026-11-26: "many torches, not one at a time"): a torch
        /// doesn't stack, so each is its own slot; the shelf holds up to the economy's 24. Not an "always" entry: those put
        /// one stack on the shelf, and a torch's stack is one (the shelf showed a single torch).</summary>
        const int Torches = 12;

        [MenuItem("Ashvale/Chapter 9/Build her shops and her day (data)")]
        public static void BuildHerShops()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Homecoming] stop play mode first"); return; }
            var talk = HerTalk();
            foreach (var id in new[] { "npc_c9_elin", "npc_c9_lira" })
            {
                var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/" + id + ".asset");
                if (d == null) { Debug.LogWarning("[Homecoming] no " + id + ": run Build the Hollow (data) first"); continue; }
                d.dialogue = talk;
                HerDay(d);
            }
            foreach (var lira in new[] { false, true })
            {
                string name = lira ? "Lira" : "Elin";
                Shop(KeptCounter.ShopFor(KeptCounter.Alchemist, lira), "Selwyn's Curiosities", name, "Selwyn left in a hurry. Take what you need — I'll write it in his book.",
                     Anything, true, false,
                     Stock("item_minor_health_potion", 6, 10, 1f, true), Stock("item_minor_mana_potion", 6, 10, 1f, true),
                     Stock("item_regen_draught", 2, 4, 1f, true), Stock("item_stamina_tonic", 2, 4, 1f, true),
                     Stock("item_hollow_map", 1, 1, 1f, true), Stock("item_torch", Torches, Torches + 6, 1f, false),
                     Stock(Rootstaff, 1, 1, 0.6f, false), Stock(Robe, 1, 1, 0.6f, false));
                Shop(KeptCounter.ShopFor(KeptCounter.Smith, lira), "Garrick's Smithy", name, "Garrick took his tools, not his stock. The good pieces are at the back.",
                     Anything, false, true,
                     Stock(Runeblade, 1, 1, 0.7f, false), Stock(Fang, 1, 1, 0.7f, false), Stock(Maul, 1, 1, 0.7f, false),
                     Stock(Helm, 1, 1, 0.65f, false), Stock(Hauberk, 1, 1, 0.65f, false), Stock(Gauntlets, 1, 1, 0.65f, false), Stock(Greaves, 1, 1, 0.65f, false),
                     Stock("item_torch", Torches, Torches + 6, 1f, false));
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Homecoming] her day, her talk and the four Chapter IX shops built");
        }

        /// <summary>Her day once they've met: about the town in the morning, a meal at the inn, about again, the Hollow's
        /// mouth at dusk (where the digging is heard), to bed at the inn.</summary>
        static void HerDay(NpcDefinition d)
        {
            d.schedule = new[]
            {
                new ScheduleEntry { startHour = 6.5f, spot = HerSquare, activity = "about the town" },
                new ScheduleEntry { startHour = 12f, spot = HerInnTable, activity = "eating at the inn" },
                new ScheduleEntry { startHour = 13.5f, spot = HerSquare, activity = "about the town" },
                new ScheduleEntry { startHour = 18.5f, spot = HerHollow, activity = "listening at the Hollow" },
                new ScheduleEntry { startHour = 21.5f, spot = HerBed, activity = "asleep at the inn" },
            };
            EditorUtility.SetDirty(d);
        }

        static StockEntry Stock(string itemId, int min, int max, float chance, bool always)
        {
            var path = AssetDatabase.FindAssets(itemId + " t:ItemDefinition");
            ItemDefinition item = null;
            foreach (var g in path)
            {
                var it = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (it != null && it.id == itemId) { item = it; break; }
            }
            if (item == null) Debug.LogWarning("[Homecoming] no item " + itemId + " for her shops");
            return new StockEntry { item = item, min = min, max = max, chance = chance, always = always };
        }

        static void Shop(string id, string shopName, string keeper, string greeting, ItemCategory[] buys, bool mageGear, bool repairs, params StockEntry[] stock)
        {
            string path = "Assets/_Game/Data/Shops/" + id + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<ShopDefinition>(path);
            if (s == null) { s = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(s, path); }
            s.id = id; s.shopName = shopName; s.keeper = keeper; s.greeting = greeting;
            s.buys = buys; s.buysMageGear = mageGear; s.repairs = repairs; s.refreshDays = 3;
            s.stockVersion = 3;   // (2026-11-26: torches at the alchemist's too, then a dozen or more: shelves rolled before are rolled again)
            s.stock = System.Array.FindAll(stock, e => e.item != null);
            EditorUtility.SetDirty(s);
            AddTo("shops", s);
        }
    }
}
