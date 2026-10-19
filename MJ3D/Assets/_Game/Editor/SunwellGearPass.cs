using System.Collections.Generic;
using System.Linq;
using Ashvale.Dialogue;
using Ashvale.Items;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Batch 17 data for Sunwell, safe to run again:
    /// - desert clothes are clothes, not armour: no armour value, low durability (they fall apart at 0);
    /// - the sand veil and the goggles are worn on the new Face slot (no longer work from the bag);
    /// - Pell stops selling the camp kit: Elder Oshane gives hers once every Sunwell quest is done.
    /// </summary>
    public static class SunwellGearPass
    {
        const string ItemDir = "Assets/_Game/Data/Items";
        public const string KitGivenFlag = "ch2_kit_given";

        /// <summary>Every Sunwell quest that must be handed in before the Elder parts with her camp kit.</summary>
        public static readonly string[] SunwellQuests =
        {
            "q_ch2_land", "q_ch2_tracks", "q_ch2_temple", "q_ch2_mummy_priest",
            "q_ch2_well", "q_ch2_canyon", "q_ch2_giant_snake", "q_ch2_pelts", "q_ch2_venom",
        };

        [MenuItem("Ashvale/Apply Sunwell Gear (clothes, face slot, Elder's camp kit)")]
        public static void Run()
        {
            int n = 0;
            n += Clothes("item_desert_robe", 40f, "Layered pale linen that breathes. Keeps the sun off your skin. Clothes, not armour: it wears thin and falls apart.");
            n += Clothes("item_sun_hat", 30f, "Woven reed, wide as a cart wheel. Shade you can wear. Clothes, not armour.");
            n += Clothes("item_furlined_boots", 40f, "Hot by day, a blessing by night. Clothes, not armour.");
            n += Clothes("item_wool_wrap", 35f, "A heavy wool blanket-cloak, knotted round the neck like an amulet. Wear it and the desert night can't get through — but take it off by day, or you'll cook.");
            n += FaceItem("item_sand_veil", 30f, "A fine veil worn over the face (Face slot). Keeps the burning air off you.");
            n += FaceItem("item_sand_goggles", 40f, "Smoked glass in leather, worn on the face (Face slot). In a sandstorm you can see and walk freely.");

            var kit = Load("item_camp_kit");
            if (kit != null)
            {
                kit.description = "Elder Oshane's own tent, flint, pot and bedroll. Use it in the open desert to pitch camp: sleep safely, save, and wake there if the Sunscar kills you. Pack the tent up to take it with you. Needed for the coast road.";
                EditorUtility.SetDirty(kit);
            }

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            bool shop = false, elder = false, pell = false;
            if (db != null)
            {
                var trader = db.FindShop("shop_desert_trader");
                if (trader != null && trader.stock != null && trader.stock.Any(e => e.item != null && e.item.id == "item_camp_kit"))
                {
                    trader.stock = trader.stock.Where(e => e.item == null || e.item.id != "item_camp_kit").ToArray();
                    EditorUtility.SetDirty(trader);
                    shop = true;
                }
                foreach (var npc in db.residents)
                {
                    if (npc == null || npc.dialogue == null) continue;
                    if (npc.id == "npc_oshane" || npc.id == "oshane") elder = ElderKit(npc.dialogue);
                    if (npc.id == "npc_pell" || npc.id == "pell") pell = PellLine(npc.dialogue);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[SunwellGear] items " + n + ", camp kit off Pell's shelf " + shop + ", Elder gives kit " + elder + ", Pell's advice " + pell);
        }

        static ItemDefinition Load(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + id + ".asset");

        static int Clothes(string id, float durability, string desc)
        {
            var d = Load(id);
            if (d == null) return 0;
            d.armor = 0f;
            d.maxDurability = durability;
            d.description = desc;
            EditorUtility.SetDirty(d);
            return 1;
        }

        static int FaceItem(string id, float durability, string desc)
        {
            var d = Load(id);
            if (d == null) return 0;
            d.category = ItemCategory.Armor;
            d.slot = EquipSlot.Face;
            d.travelGear = false;
            d.armor = 0f;
            d.maxDurability = durability;
            d.maxStack = 1;
            d.description = desc;
            EditorUtility.SetDirty(d);
            return 1;
        }

        static bool ElderKit(DialogueGraph g)
        {
            var nodes = g.nodes != null ? g.nodes.ToList() : new List<DialogueNode>();
            nodes.RemoveAll(x => x != null && (x.id == "camp_kit" || x.id == "camp_kit2"));
            var conds = new List<DialogueCondition>();
            foreach (var q in SunwellQuests) conds.Add(new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = 4 });   // TurnedIn
            conds.Add(new DialogueCondition { kind = ConditionKind.FlagNotSet, key = KitGivenFlag });
            var kit = new DialogueNode
            {
                id = "camp_kit", entry = true, entryConditions = conds.ToArray(),
                line = "Sit, child. You have walked to every corner of our sand, fed our wells, buried our dead and burned the old priest's bones. Sunwell owes you more than water. Take this: my own tent, flint and bedroll. It crossed the Sunscar with me when I was young and foolish. Now it crosses back with you.",
                choices = new[]
                {
                    new DialogueChoice
                    {
                        text = "Thank you, Elder. I'll bring it home in one piece.", next = "camp_kit2",
                        effects = new[]
                        {
                            new DialogueEffect { kind = EffectKind.GiveItem, key = "item_camp_kit", value = 1 },
                            new DialogueEffect { kind = EffectKind.SetFlag, key = KitGivenFlag },
                        },
                    },
                },
            };
            var kit2 = new DialogueNode
            {
                id = "camp_kit2", entry = false,
                line = "Pitch it where the sand is flat and the wind is behind a rock. Sleep in it and the desert cannot take you far. And when you go north, go at dusk. The coast road is long.",
                choices = new DialogueChoice[0],
            };
            nodes.Insert(0, kit2);
            nodes.Insert(0, kit);
            g.nodes = nodes.ToArray();
            EditorUtility.SetDirty(g);
            return true;
        }

        static bool PellLine(DialogueGraph g)
        {
            if (g.nodes == null) return false;
            foreach (var n in g.nodes)
                if (n != null && n.id == "kit")
                {
                    n.line = "A robe and a hat for the day, boots and a wool wrap for the night, a veil or goggles on your face, a tent to sleep in, and more water than you can carry. Ahrin makes the clothes. I sell the rest. Mesa keeps you alive between. A tent? Not for sale, friend. The only good one in Sunwell is the Elder's, and she gives it to whom she likes.";
                    EditorUtility.SetDirty(g);
                    return true;
                }
            return false;
        }
    }
}
