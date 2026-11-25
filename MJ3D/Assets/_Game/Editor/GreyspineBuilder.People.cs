using System.Collections.Generic;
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
                            ItemCategory.Quest, GreyspineStory.VaelorMapItem, new Color(0.78f, 0.62f, 1f),   // its own magic map icon (it had the medallion's), 2026-11-24
                            0, 0.1f, 1);
            vmap.shortLabel = "Q"; EditorUtility.SetDirty(vmap);
            // what the ice axe and the crampons are made with (2026-11-17): from the golem, and from Wren
            var shard = Item(EmberfallCrafts.HeartShard, "Heart-Crystal Shard", "A splinter of the crystal golem's heart, still faintly warm, harder than any steel. Odran can set it as the point of an ice axe or the teeth of crampons.",
                             ItemCategory.Quest, "item_glow_crystal", new Color(0.7f, 0.4f, 0.95f), 0, 0.3f, 2);
            shard.shortLabel = "Q"; EditorUtility.SetDirty(shard);
            var irons = Item(EmberfallCrafts.MorneIrons, "Vaelor's Climbing Irons", "Two worn iron spikes on leather thongs: what Vaelor Morne climbed with as a boy. Old iron, well made; Odran can forge it into new gear.",
                             ItemCategory.Quest, "item_iron_ore", new Color(0.55f, 0.5f, 0.45f), 0, 0.6f, 2);
            irons.shortLabel = "Q"; EditorUtility.SetDirty(irons);
            Item(GreyspineStory.MountainMapItem, "Map of the Greyspine", "Bram Coldwater's map: the foothills, the pass, the Snowfields, the old mine and its levels, and the high crossing, shaded dark — \"where nobody goes in winter\".",
                 ItemCategory.Misc, "item_captain_compass", new Color(0.7f, 0.65f, 0.55f), 40, 0.1f, 1);
        }

        static void MakePeopleQuests()
        {
            // the crossing's list: a main quest with a line to tick for each thing (the user, 2026-11-17: "a main quest like
            // Chapter II's, a to-do list of what to gather"). Each line is a flag GreyspineManager sets when he carries or
            // wears the thing; nothing is taken from him when it's done.
            SideQuest(GreyspineStory.QuestManifest, "What the Crossing Takes", "Bram Coldwater, Emberfall's headman, says it plainly: without the gear you won't get over the high crossing, and you won't get down the far side. " +
                      "Warm clothes from head to foot, and the climbing gear. Hilde, Odran and Sefa make it — bring them what it's made of. " +
                      "The ice axe and the crampons need more than iron: something as hard as the mine's golem, and old climbing iron.",
                      GreyspineStory.BramNpc, GreyspineStory.ManifestDone, "Gather everything on the list", 400);
            {
                var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>("Assets/_Game/Data/Quests/" + GreyspineStory.QuestManifest + ".asset");
                QuestObjective Line(string item, string text) => new QuestObjective { kind = ObjectiveKind.Flag, key = EmberfallCrafts.GotFlag(item), count = 1, text = text };
                q.main = true;
                q.objectives = new[]
                {
                    Line(EmberfallCrafts.FurHat, "A fur hat (Hilde)"), Line(EmberfallCrafts.FurMittens, "Fur mittens (Hilde)"), Line(EmberfallCrafts.FurBoots, "Fur boots (Hilde)"),
                    Line(EmberfallCrafts.FurCloak, "A fur cloak (Hilde)"),
                    Line(EmberfallCrafts.Rope, "A climbing rope (Sefa)"), Line(EmberfallCrafts.Goggles, "Snow goggles (Sefa)"), Line(EmberfallCrafts.Pitons, "Pitons (Odran)"),
                    Line(EmberfallCrafts.IceAxe, "An ice axe (Odran: iron, a heart-crystal shard, old climbing irons)"),
                    Line(EmberfallCrafts.Crampons, "Crampons on your fur boots (Odran: the boots, iron, a heart-crystal shard, old climbing irons)"),
                    // (the firewood line taken off the list, the user 2026-11-24)
                };
                EditorUtility.SetDirty(q);
            }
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
                    "The guest house is by the west wall: twenty-five a night, the village's rule, not mine. The bed's dry and the long hearth draws. It was my family's house, before my brother left.", false, null,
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
                    "Come with me. There's a room under the guest house you haven't seen.", false, null,
                    Ch("Show me.", null, null, E(EffectKind.StartQuest, GreyspineStory.QuestMedallion), E(EffectKind.SetFlag, GreyspineStory.MedallionBrought), E(EffectKind.PlayCutscene, "c8_secret_room"))),
                N("after", "Keep the medallion safe. When you find him, give it to him — he'll know it came from me.", true, new[] { C(F, GreyspineStory.MedallionBrought) },
                    Ch("I will.", null)));
        }

        static DialogueGraph Bram()
        {
            var NF = ConditionKind.FlagNotSet;
            return Graph("dlg_c8_bram",
                N("hello", "Bram Coldwater. Forty winters on these mountains, most of my toes still on, and headman of Emberfall because nobody else would have it. What do you want of us?", true, null,
                    Ch("I'm trying to get home. Over the mountains.", "manifest", new[] { C(NF, GreyspineStory.ManifestGiven) }),
                    Ch("Tell me about the mine.", "mine"),
                    Ch("I need money. Will the village lend?", null, null, E(EffectKind.OpenService, EmberfallLoans.Service)),   // (2026-11-17)
                    Ch("Goodbye.", null)),
                N("manifest", "Then hear it from the man who answers for this village: without the gear you will not get over the high crossing, and you will not get down the far side. " +
                    "Fur from head to foot. An ice axe and crampons for the walls, rope and pitons for the drops, goggles for when the wind turns white. " +
                    "I'll write it down. Hilde, Odran and Sefa make it all — bring them the makings and a few coins.", false, null,
                    Ch("Thank you.", null, null, E(EffectKind.SetFlag, GreyspineStory.ManifestGiven), E(EffectKind.StartQuest, GreyspineStory.QuestManifest))),
                N("mine", "The government dug violet crystal out of that hill for twenty years. Sent people down to do it — ours, and prisoners in chains. " +
                    "The stuff poisoned the streams, killed the trees. Then it ran out, and they left. The metal's still down there, if you've the nerve. And have Sefa make you a miner's chart first — those tunnels go on for miles, and they all look the same.", false, null,
                    Ch("Goodbye.", null)));
        }

        static DialogueGraph Crafter(string id, string who, string hello, string ask = null, string answer = null)
        {
            var choices = new System.Collections.Generic.List<DialogueChoice> { Ch("Show me what you make. (and sell to you)", null, null, E(EffectKind.OpenService, EmberfallCrafts.ServicePrefix + who)) };
            if (ask != null) choices.Add(Ch(ask, "ask"));
            choices.Add(Ch("Goodbye.", null));
            var nodes = new System.Collections.Generic.List<DialogueNode> { N("hello", hello, true, null, choices.ToArray()) };
            if (ask != null) nodes.Add(N("ask", answer, false, null, Ch("Show me what you make.", null, null, E(EffectKind.OpenService, EmberfallCrafts.ServicePrefix + who)), Ch("Goodbye.", null)));
            return Graph("dlg_c8_" + who, nodes.ToArray());
        }

        /// <summary>Hilde knows where the yeti lives (the user, 2026-11-24: "the NPC who makes clothes can say it's in region 4").</summary>
        public const string HildeYetiAsk = "Where would I find a yeti?",
            HildeYetiAnswer = "Up on the High Crossing, the last stretch before the far side. Between the two ice walls, just off the way, there's a heap of boulders with a hollow under it. That's its bed. " +
                              "There's always one there. Kill it and another comes down out of the high snow inside five days, as if the mountain sends it. " +
                              "Four of its furs and two bear pelts, and I'll make you trousers no cold gets into. Go with a fire in your pack and your best blade.";

        public const string TraderShop = "shop_c8_trader";
        const float OreStockChance = 0.2f;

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
            sh.buys = new ItemCategory[0]; sh.refreshDays = 3; sh.repairs = true;   // (clothes and tools wear now: he mends them, 2026-11-17)
            var stock = new System.Collections.Generic.List<Economy.StockEntry>();
            foreach (var (id, mn, mx) in new[] { (EmberfallCrafts.StonePickaxe, 1, 1), (EmberfallCrafts.MinerHat, 1, 1), ("item_lantern_oil", 10, 10), (FlintItem, 1, 2),   // (the lantern of 2026-11-17 taken off again 2026-11-18, the user: "take the lantern out of the shop, keep only the miner's hat"; the oil is for the hat's lamp; ten flasks always, 2026-11-19)
                                                 ("item_bread", 3, 6), ("item_cooked_meat", 2, 4), ("item_torch", 2, 4),   // (no fishing rod in Chapter VIII, the user 2026-11-24)
                                                 (StickPile.SticksItem, 6, 12), (EmberfallCrafts.Firewood, 6, 12),
                                                 (EmberfallCrafts.HearthScroll, 1, 2),   // the way back to the square (also in the mine's chests)
                                                 (EmberfallCrafts.Goggles, 1, 1), (EmberfallCrafts.FellingAxe, 1, 1),   // ready-made and dear (the user, 2026-11-18: "make the goggles and the axe buyable"; asked: Gerd, dear; Sefa and Odran still make them for less)
                                                 (EmberfallCrafts.BookOf(MineBooks.HealSkill), 1, 1) })   // the one healing book, never found in the mine: very dear   // wood is traded: he sells it (firewood dear) and buys it
            {
                var it = db.FindItem(id);
                if (it != null) stock.Add(new Economy.StockEntry { item = it, min = mn, max = mx, chance = 1f, always = true });
            }
            // iron ore: now and then a few lumps come up with a pack train, not to be counted on (the user, 2026-11-17:
            // "what you need to smelt iron can be bought only rarely; most times you must go into the mine")
            // (the wool cap and cloak he sold are gone from the game, the user 2026-11-24: "only the fur hat and cloak; wool
            // doesn't exist". Old saves' wool becomes fur: GameStateMapper.Retired. The furs stay Hilde's to make.)
            // now and then a hunter's pelts come in (the user, 2026-11-18: "sometimes the trader has animal materials to buy:
            // the animals you need are sometimes hard to find"): each its own chance at a restock, one or two
            foreach (var (pelt, chance, mx) in new[] { (EmberfallCrafts.WolfPelt, 0.35f, 2), (EmberfallCrafts.RamFleece, 0.3f, 2), (EmberfallCrafts.CatPelt, 0.25f, 1), (EmberfallCrafts.BearPelt, 0.15f, 1) })
            {
                var pd = db.FindItem(pelt);
                if (pd != null) stock.Add(new Economy.StockEntry { item = pd, min = 1, max = mx, chance = chance, always = false });
            }
            var ore = db.FindItem(EmberfallCrafts.IronOre);
            if (ore != null) stock.Add(new Economy.StockEntry { item = ore, min = 1, max = 3, chance = OreStockChance, always = false });
            sh.stock = stock.ToArray();
            sh.stockVersion = 7;   // (7, 2026-11-19: ten flasks of oil. 2: one piece of wool; 3: a lantern; 4, 2026-11-18: goggles, the felling axe, the flint back. A shelf saved before is rolled again on load)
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
            MakeJobQuests();   // the village's chain of jobs (2026-11-18)
            MakeTraderShop();
            var defs = new[]
            {
                NpcDef(GreyspineStory.WrenNpc, "Wren Morne", "Vaelor's younger sister", "V5_wren", Wren()),
                NpcDef(GreyspineStory.BramNpc, "Bram Coldwater", "Headman of Emberfall, mountain guide", "V5_c8_bram", Bram()),
                NpcDef(GreyspineStory.HildeNpc, "Hilde Varn", "Furrier", "V5_c8_hilde", Crafter("dlg_c8_hilde", EmberfallCrafts.Furrier,
                    "Cold, aren't you? Bring me pelts and I'll make you warm. Wolf, cat, ram, bear — and if you're mad enough, yeti.", HildeYetiAsk, HildeYetiAnswer)),
                NpcDef(GreyspineStory.OdranNpc, "Odran Kell", "Smith", "V5_c8_odran", Crafter("dlg_c8_odran", EmberfallCrafts.Smith,
                    "Iron. That's what I need, and that's what you'll need. There's plenty in the old mine, and nobody brave enough to dig it.")),
                NpcDef(GreyspineStory.SefaNpc, "Sefa Lind", "Gear-maker", "V5_c8_sefa", Crafter("dlg_c8_sefa", EmberfallCrafts.Gearmaker,
                    "Rope, goggles, masks — the things that keep you alive when your clothes can't. Bring me the makings.")),
                NpcDef(GreyspineStory.IlvaneNpc, "Master Ilvane", "Mage of the tower", "V5_c8_ilvane", Ilvane()),
                NpcDef(GreyspineStory.GerdNpc, "Gerd Ashby", "Trader", "V5_c8_gerd", Gerd()),
                NpcDef(GreyspineStory.RefugeeANpc, "Tomas", "Refugee from the lowlands", "V5_c8_tomas", Refugee("dlg_c8_refugee_a",
                    "They burned Harrowfield in the spring. Said we'd been hiding a rebel. We hadn't.",
                    "Soldiers in grey, before dawn. Whoever ran, ran here. Emberfall takes people in and doesn't ask questions. The government never comes up this high — it's too cold for them.")),
                NpcDef(GreyspineStory.RefugeeBNpc, "Agna", "Once a prisoner in the mine", "V5_c8_agna", Refugee("dlg_c8_refugee_b",
                    "Two years I dug in that mine. Chains on my ankles, crystal dust in my lungs.",
                    "When the vein ran dry they blew the deep shafts and walked away. Some of us were still down there. I want to know what happened to them. If you go down... look for them.")),
            };
            // where each works by day (the traders inside their tents, behind the counter)
            Vector3 Tent(int i) => Polar(TentRadius + 0.35f, TentDegrees[i]);
            Vector3[] at =
            {
                Polar(18f, 186f) + new Vector3(2.5f, 0f, 0f),   // Wren, in front of the guest house
                Polar(6f, 60f),                                  // Bram, on the square
                Tent(0),                                         // Hilde, the furrier's tent
                Polar(16f, 112f),                                // Odran, at the smithy
                Tent(2),                                         // Sefa, the gear-maker's tent
                Polar(26f, 100f),                                // Ilvane, at the tower's foot
                Tent(1),                                         // Gerd, the trader's tent
                Polar(11f, 0f), Polar(11f, 175f),                // Tomas and Agna, by the braziers
            };
            Npc.NpcSpot Place(string id, Vector3 p, float yaw, string name)
            {
                var sp = new GameObject(name).AddComponent<Npc.NpcSpot>(); sp.transform.SetParent(root, false);
                sp.transform.localPosition = new Vector3(p.x, sh.HeightAt(c.x + p.x, c.z + p.z) - c.y, p.z);
                sp.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                sp.id = id;
                return sp;
            }
            // the two braziers on the square: where people warm up in the evening, and on a bitter morning
            foreach (var (id, deg) in new[] { (EmberfallPeople.FireA, 0f), (EmberfallPeople.FireB, 180f) })
            {
                var p = Polar(12.5f, deg); if (NearWay(sh, c + p, 3f)) p = Polar(7f, deg + 40f);
                var fire = Place(id, p + (Vector3.zero - p).normalized * 1.6f, Face(Vector3.zero, p), "By the Brazier " + id);
                fire.spread = 1.8f;
            }
            // whose home is which house (an index into the homes built, in the plan's order); Ilvane's is the tower
            int[] homeOf = { 0, 2, 1, 6, 5, -1, 3, 4, 4 };
            string[] houseNames = { "Wren's house", "Bram's house", "Hilde's house", "Odran's house", "Sefa's house", "the tower", "Gerd's house", "the refugees' hall", "the refugees' hall" };
            // each one's day: work, the brazier at dusk, home for the night (hours: work, fire, home)
            (float work, float fire, float home, string fireId, string doing)[] days =
            {
                (7f, 19f, 22f, EmberfallPeople.FireA, "waiting by the guest house"), (7f, 17f, 20f, EmberfallPeople.FireB, "watching the pass from the square"),
                (8f, 18f, 21f, EmberfallPeople.FireA, "sewing in her tent"), (6f, 19f, 21f, EmberfallPeople.FireB, "at the forge"),
                (8f, 18f, 21f, EmberfallPeople.FireB, "splicing rope in her tent"), (9f, 17f, 17f, EmberfallPeople.FireA, "at the tower's door"),
                (8f, 19f, 22f, EmberfallPeople.FireA, "minding his tent"), (7f, 16f, 20f, EmberfallPeople.FireA, "carrying wood"), (8f, 16f, 20f, EmberfallPeople.FireB, "mending by the fire"),
            };
            var spots = new Transform[defs.Length];
            for (int i = 0; i < defs.Length; i++)
            {
                var p = at[i];
                if (NearWay(sh, c + p, 3f)) p = Polar(8f, 30f + i * 40f);
                var work = Place(EmberfallPeople.WorkSpot(i), p, Face(p, Vector3.zero), "Spot " + defs[i].displayName);
                spots[i] = work.transform;
                Vector3 door = homeOf[i] < 0 || homeDoors.Count == 0 ? towerDoor : homeDoors[homeOf[i] % homeDoors.Count];
                var home = Place(EmberfallPeople.HomeSpot(i), door, Face(door, Vector3.zero), "Home " + defs[i].displayName);
                home.home = true; home.houseName = houseNames[i];
                var d = days[i];
                var day = new List<ScheduleEntry>();
                // Tomas lights the square's two braziers at first light, one and then the other, before his day's work
                // (the user, 2026-11-17: "the village's fires don't light themselves"; each trader lights his own tent's)
                if (defs[i].id == GreyspineStory.RefugeeANpc)
                {
                    day.Add(new ScheduleEntry { startHour = VillageBrazier.LitFrom, spot = EmberfallPeople.FireA, activity = "lighting the square's braziers" });
                    day.Add(new ScheduleEntry { startHour = VillageBrazier.LitFrom + 0.4f, spot = EmberfallPeople.FireB, activity = "lighting the square's braziers" });
                }
                day.Add(new ScheduleEntry { startHour = d.work, spot = EmberfallPeople.WorkSpot(i), activity = d.doing });
                if (d.fire < d.home) day.Add(new ScheduleEntry { startHour = d.fire, spot = d.fireId, activity = "warming up at the brazier" });
                day.Add(new ScheduleEntry { startHour = d.home, spot = EmberfallPeople.HomeSpot(i), activity = "at home, in " + houseNames[i] });
                defs[i].schedule = day.ToArray();
                EditorUtility.SetDirty(defs[i]);
            }
            AddJobTalk(defs);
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
