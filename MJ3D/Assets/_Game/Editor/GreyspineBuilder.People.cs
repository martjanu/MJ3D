using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Mountain;
using Ashvale.Npc;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Emberfall's people and what they say (Chapter VIII; the lines are Claude's, the user corrects them). Wren Morne,
    /// Vaelor's younger sister, gives him the house and, later, the medallion quest; Bram Coldwater gives the manifest (the only map of the mountains is Maren's, from Chapter VII)
    /// and gives the manifest; the furrier, the smith and the gear-maker make things; Master Ilvane buys crystal and
    /// speaks of the Three; two refugees tell what the government did.
    /// </summary>
    public static partial class GreyspineBuilder
    {
        static DialogueCondition C(ConditionKind k, string key, int v = 0) => new DialogueCondition { kind = k, key = key, value = v };
        static DialogueEffect E(EffectKind k, string key, int v = 0) => new DialogueEffect { kind = k, key = key, value = v };
        static DialogueChoice Ch(string text, string next, DialogueCondition[] conds = null, params DialogueEffect[] eff) => new DialogueChoice { text = text, next = next, conditions = conds, effects = eff };
        static DialogueNode N(string id, string line, bool entry = false, DialogueCondition[] when = null, params DialogueChoice[] choices) => new DialogueNode { id = id, line = line, entry = entry, entryConditions = when, choices = choices };

        static DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            string path = "Assets/_Game/Data/Dialogues/" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        static NpcDefinition NpcDef(string id, string name, string title, string visual, DialogueGraph talk)
        {
            string path = "Assets/_Game/Data/Npcs/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.title = title; d.dialogue = talk; d.height = 1f;
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + visual + ".prefab");
            d.schedule = new ScheduleEntry[0];
            EditorUtility.SetDirty(d);
            return d;
        }

        static void SideQuest(string id, string title, string desc, string giver, string flag, string objective, int xp)
        {
            string path = "Assets/_Game/Data/Quests/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.description = desc; q.main = false; q.giver = giver; q.turnInHint = "";
            q.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = flag, count = 1, text = objective } };
            q.reward = new QuestReward { xp = xp, itemCount = 1 };
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var so = new SerializedObject(db);
            var list = so.FindProperty("quests");
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == q) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = q;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void MakeStoryItems()
        {
            Color gold = new Color(0.85f, 0.7f, 0.35f);
            var med = Item(GreyspineStory.MedallionItem, "Vaelor's Medallion", "A worn silver medallion on a broken chain: a flame inside a circle of runes, the same violet runes as the orb's edge. Vaelor Morne lost it in the mine before he left Emberfall. It's meant for his hands.",
                           ItemCategory.Quest, "item_captain_compass", gold, 0, 0.1f, 1);
            med.shortLabel = "Q"; EditorUtility.SetDirty(med);
            var vmap = Item(GreyspineStory.VaelorMapItem, "Vaelor's Map", "His own drafts of the way over the high crossing: every wall, every safe drop marked in his small hand, and a line running on, down, west — to Ashvale.",
                            ItemCategory.Quest, "item_captain_compass", gold, 0, 0.1f, 1);
            vmap.shortLabel = "Q"; EditorUtility.SetDirty(vmap);
            Item(GreyspineStory.MountainMapItem, "Map of the Greyspine", "Bram Coldwater's map: the foothills, the pass, the Snowfields, the old mine and its levels, and the high crossing, shaded dark — \"where nobody goes in winter\".",
                 ItemCategory.Misc, "item_captain_compass", new Color(0.7f, 0.65f, 0.55f), 40, 0.1f, 1);
        }

        static void MakePeopleQuests()
        {
            SideQuest(GreyspineStory.QuestManifest, "Bram's Manifest", "Bram Coldwater wrote you a list: everything a body needs to cross the high pass in winter and get down the far side alive. " +
                      "Very warm clothes, an ice axe and crampons, rope and pitons, snow goggles. Emberfall's craftspeople make it all — bring them what it's made of.",
                      GreyspineStory.BramNpc, GreyspineStory.ManifestDone, "Gather everything on the manifest", 400);
            SideQuest(GreyspineStory.QuestMine, "The Silent Mine", "The old government mine above Emberfall is abandoned, but the metal for your gear is down there, and the refugees want to know what became of their people. " +
                      "Take a pickaxe and a light, and go down.", GreyspineStory.OdranNpc, GreyspineStory.MineCleared, "Reach the bottom of the old mine", 600);
            SideQuest(GreyspineStory.QuestMedallion, "Our Mother's Medallion", "Wren Morne's brother lost their mother's medallion deep in the mine, years ago, and never went back for it. Bring it to her.",
                      GreyspineStory.WrenNpc, GreyspineStory.MedallionBrought, "Bring Wren the medallion", 500);
        }

        static DialogueGraph Wren()
        {
            var F = ConditionKind.FlagSet; var NF = ConditionKind.FlagNotSet;
            return Graph("dlg_c8_wren",
                N("first", "You're not from the mountains. Nobody from the mountains walks that tired. ...Where are you going?", true, new[] { C(NF, GreyspineStory.MetWren) },
                    Ch("Home. West, over the Greyspine.", "home")),
                N("home", "Over the Greyspine? Not now you're not. The snow's come — the high crossing will kill you without the right gear. " +
                    "There's an empty house by the west wall. It was my brother's. It's yours while you're here. The bed's dry, the hearth draws.", false, null,
                    Ch("Thank you. Who's your brother?", "brother1", null, E(EffectKind.SetFlag, GreyspineStory.MetWren)),
                    Ch("Thank you.", null, null, E(EffectKind.SetFlag, GreyspineStory.MetWren))),
                N("brother1", "Vaelor. Vaelor Morne. ...You've heard the name. Everyone has. Don't believe all of it. Go and get warm.", false, null,
                    Ch("Goodbye.", null, null, E(EffectKind.SetFlag, GreyspineStory.AskedBrother))),
                N("again", "Warm enough? Up here, a roof and a fire are everything.", true, new[] { C(F, GreyspineStory.MetWren), C(NF, GreyspineStory.MedallionBrought) },
                    Ch("Tell me about your brother.", "brother2", new[] { C(NF, "ch8_wren_trust") }),
                    Ch("Is there a way over the high crossing?", "way"),
                    Ch("I found something in the mine. A medallion.", "medallion", new[] { C(ConditionKind.HasItem, GreyspineStory.MedallionItem) }),
                    Ch("Goodbye.", null)),
                N("brother2", "He taught himself to fold the air at twelve — step from the well to the tower in a blink. Then he grew up, and he left, and the posters came. " +
                    "I'll tell you more when I know you better. ...There is one thing. He lost our mother's medallion in the mine, the summer before he went. He always meant to go back for it. Bring it to me, and we'll talk.", false, null,
                    Ch("I'll look for it.", null, null, E(EffectKind.SetFlag, "ch8_wren_trust"), E(EffectKind.SetFlag, GreyspineStory.AskedBrother), E(EffectKind.StartQuest, GreyspineStory.QuestMedallion))),
                N("way", "Bram Coldwater's crossed it more than anyone alive — ask him what it takes. But the safe way down the far side... nobody knows that one. Nobody but my brother.", false, null,
                    Ch("Goodbye.", null)),
                N("medallion", "...That's it. The flame and the runes. He wore it every day of his life until the mine took it. " +
                    "Come with me. There's a room in his house you haven't seen.", false, null,
                    Ch("Show me.", null, null, E(EffectKind.StartQuest, GreyspineStory.QuestMedallion), E(EffectKind.SetFlag, GreyspineStory.MedallionBrought), E(EffectKind.PlayCutscene, "c8_secret_room"))),
                N("after", "Keep the medallion safe. When you find him, give it to him — he'll know it came from me.", true, new[] { C(F, GreyspineStory.MedallionBrought) },
                    Ch("I will.", null)));
        }

        static DialogueGraph Bram()
        {
            var NF = ConditionKind.FlagNotSet;
            return Graph("dlg_c8_bram",
                N("hello", "Bram Coldwater. Forty winters on these mountains and most of my toes still on. You're the one going over? In winter? Ha.", true, null,
                    Ch("What does it take to cross?", "manifest", new[] { C(NF, GreyspineStory.ManifestGiven) }),
                    Ch("Tell me about the mine.", "mine"),
                    Ch("Goodbye.", null)),
                N("manifest", "Here — I'll write it down for you. Fur from head to foot, a cloak worth the name. An ice axe and crampons for the walls. " +
                    "Rope and pitons for the drops. Goggles for when the wind turns white. Hilde, Odran and Sefa make it all — bring them the makings and a few coins.", false, null,
                    Ch("Thank you.", null, null, E(EffectKind.SetFlag, GreyspineStory.ManifestGiven), E(EffectKind.StartQuest, GreyspineStory.QuestManifest))),
                N("mine", "The government dug violet crystal out of that hill for twenty years. Sent people down to do it — ours, and prisoners in chains. " +
                    "The stuff poisoned the streams, killed the trees. Then it ran out, and they left. The metal's still down there, if you've the nerve. And have Sefa make you a miner's chart first — those tunnels go on for miles, and they all look the same.", false, null,
                    Ch("Goodbye.", null)));
        }

        static DialogueGraph Crafter(string id, string who, string hello)
        {
            return Graph("dlg_c8_" + who, N("hello", hello, true, null,
                Ch("Show me what you make. (and sell to you)", null, null, E(EffectKind.OpenService, EmberfallCrafts.ServicePrefix + who)),
                Ch("Goodbye.", null)));
        }

        public const string TraderShop = "shop_c8_trader";

        /// <summary>Emberfall's trader: the stone pickaxe, the miner's hat, lantern oil, flint, bread, a little wool (dear),
        /// and wood: dry sticks and split firewood (2026-11-16). He buys anything, wood too.</summary>
        static void MakeTraderShop()
        {
            string path = "Assets/_Game/Data/Shops/" + TraderShop + ".asset";
            var sh = AssetDatabase.LoadAssetAtPath<Economy.ShopDefinition>(path);
            if (sh == null) { sh = ScriptableObject.CreateInstance<Economy.ShopDefinition>(); AssetDatabase.CreateAsset(sh, path); }
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            sh.id = TraderShop; sh.shopName = "Gerd's Goods"; sh.keeper = "Gerd Ashby";
            sh.greeting = "Everything comes up the mountain on someone's back, so nothing's cheap. Pickaxes, lamps, oil, bread.";
            sh.buys = new ItemCategory[0]; sh.refreshDays = 3; sh.repairs = false;
            var stock = new System.Collections.Generic.List<Economy.StockEntry>();
            foreach (var (id, mn, mx) in new[] { (EmberfallCrafts.StonePickaxe, 1, 1), (EmberfallCrafts.MinerHat, 1, 1), ("item_lantern_oil", 3, 6), (FlintItem, 1, 2),
                                                 ("item_bread", 3, 6), ("item_cooked_meat", 2, 4), (EmberfallCrafts.WoolCap, 1, 1), (EmberfallCrafts.WoolCloak, 1, 1), ("item_torch", 2, 4), ("item_fishing_rod", 1, 1),
                                                 (StickPile.SticksItem, 6, 12), (EmberfallCrafts.Firewood, 6, 12),
                                                 (EmberfallCrafts.BookOf(MineBooks.HealSkill), 1, 1) })   // the one healing book, never found in the mine: very dear   // wood is traded: he sells it (firewood dear) and buys it
            {
                var it = db.FindItem(id);
                if (it != null) stock.Add(new Economy.StockEntry { item = it, min = mn, max = mx, chance = 1f, always = true });
            }
            sh.stock = stock.ToArray();
            EditorUtility.SetDirty(sh);
            var so = new SerializedObject(db);
            var list = so.FindProperty("shops");
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == sh) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sh;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static DialogueGraph Gerd()
        {
            return Graph("dlg_c8_gerd",
                N("hello", "Gerd Ashby. If it's for sale in Emberfall, I've got it — and it cost me a mule's back to get it here, so don't haggle.", true, null,
                    Ch("Let's trade.", null, null, E(EffectKind.OpenService, TraderShop)),
                    Ch("Goodbye.", null)));
        }

        static DialogueGraph Ilvane()
        {
            return Graph("dlg_c8_ilvane",
                N("hello", "A stranger, in winter. The tower doesn't get many. I buy crystal — violet shards from the mine, blue from the deep caves, if you ever find them.", true, null,
                    Ch("Sell you crystal.", null, null, E(EffectKind.OpenService, EmberfallCrafts.ServicePrefix + EmberfallCrafts.Mage)),
                    Ch("What is the violet crystal?", "crystal"),
                    Ch("Did you know Vaelor Morne?", "vaelor"),
                    Ch("Goodbye.", null)),
                N("crystal", "Poison, to everything that grows. To magic it's... a lens. It makes a spell enormous. What the government wanted with twenty years of it, nobody here can say.", false, null,
                    Ch("Goodbye.", null)),
                N("vaelor", "I taught him his first circle. The best student this tower ever had. Whatever they say of him down in the cities — ask his sister what he was. Not me.", false, null,
                    Ch("Goodbye.", null)));
        }

        static DialogueGraph Refugee(string id, string line1, string line2)
        {
            return Graph(id, N("hello", line1, true, null, Ch("What happened?", "more"), Ch("Goodbye.", null)),
                             N("more", line2, false, null, Ch("Goodbye.", null)));
        }

        /// <summary>The people and their spots round the square (local to the village centre).</summary>
        static void EmberfallFolk(Transform root, Shape sh, Vector3 c)
        {
            MakeStoryItems();
            MakePeopleQuests();
            MakeTraderShop();
            var defs = new[]
            {
                NpcDef(GreyspineStory.WrenNpc, "Wren Morne", "Vaelor's younger sister", "V5_wren", Wren()),
                NpcDef(GreyspineStory.BramNpc, "Bram Coldwater", "Mountain guide", "V5_ww_traveller", Bram()),
                NpcDef(GreyspineStory.HildeNpc, "Hilde Varn", "Furrier", "V5_commoner_f", Crafter("dlg_c8_hilde", EmberfallCrafts.Furrier,
                    "Cold, aren't you? Bring me pelts and I'll make you warm. Wolf, cat, ram, bear — and if you're mad enough, yeti.")),
                NpcDef(GreyspineStory.OdranNpc, "Odran Kell", "Smith", "V5_smith", Crafter("dlg_c8_odran", EmberfallCrafts.Smith,
                    "Iron. That's what I need, and that's what you'll need. There's plenty in the old mine, and nobody brave enough to dig it.")),
                NpcDef(GreyspineStory.SefaNpc, "Sefa Lind", "Gear-maker", "V5_rogue_f", Crafter("dlg_c8_sefa", EmberfallCrafts.Gearmaker,
                    "Rope, goggles, masks — the things that keep you alive when your clothes can't. Bring me the makings.")),
                NpcDef(GreyspineStory.IlvaneNpc, "Master Ilvane", "Mage of the tower", "V5_mage_m", Ilvane()),
                NpcDef(GreyspineStory.GerdNpc, "Gerd Ashby", "Trader", "V5_merchant", Gerd()),
                NpcDef(GreyspineStory.RefugeeANpc, "Tomas", "Refugee from the lowlands", "V5_commoner_m", Refugee("dlg_c8_refugee_a",
                    "They burned Harrowfield in the spring. Said we'd been hiding a rebel. We hadn't.",
                    "Soldiers in grey, before dawn. Whoever ran, ran here. Emberfall takes people in and doesn't ask questions. The government never comes up this high — it's too cold for them.")),
                NpcDef(GreyspineStory.RefugeeBNpc, "Agna", "Once a prisoner in the mine", "V5_pr_worn_2", Refugee("dlg_c8_refugee_b",
                    "Two years I dug in that mine. Chains on my ankles, crystal dust in my lungs.",
                    "When the vein ran dry they blew the deep shafts and walked away. Some of us were still down there. I want to know what happened to them. If you go down... look for them.")),
            };
            Vector3[] at =
            {
                Polar(18f, 186f) + new Vector3(2.5f, 0f, 0f),   // Wren, by his house
                Polar(6f, 60f), Polar(13f, 205f), Polar(16f, 112f), Polar(13f, 275f), Polar(26f, 100f), Polar(13f, 240f),
                Polar(11f, 0f), Polar(11f, 175f),
            };
            var spots = new Transform[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var p = at[i];
                if (NearWay(sh, c + p, 3f)) p = Polar(8f, 30f + i * 40f);
                var sp = new GameObject("Spot " + defs[i].displayName).transform; sp.SetParent(root, false);
                sp.localPosition = new Vector3(p.x, sh.HeightAt(c.x + p.x, c.z + p.z) - c.y, p.z);
                sp.localRotation = Quaternion.Euler(0f, Face(p, Vector3.zero), 0f);
                spots[i] = sp;
            }
            var people = root.gameObject.AddComponent<EmberfallPeople>();
            var so = new SerializedObject(people);
            var pp = so.FindProperty("people"); pp.arraySize = defs.Length;
            for (int i = 0; i < defs.Length; i++) pp.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
            var ss = so.FindProperty("spots"); ss.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++) ss.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
