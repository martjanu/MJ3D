using System.Collections.Generic;
using Ashvale.Canopy;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter X's people and what they say, its quests, items and shops (ashvale-chapter10-design.md: "The phases and
    /// errands"; the lines are Claude's, the user corrects them). Menu "Ashvale/Chapter 10/Build data"; the scene builder
    /// runs it too. Ids are permanent (<see cref="CanopyStory"/>).
    /// </summary>
    public static partial class CanopyBuilder
    {
        const string DataDir = "Assets/_Game/Data";
        const string ItemDir = DataDir + "/Items/Canopy", QuestDir = DataDir + "/Quests", NpcDir = DataDir + "/Npcs", DlgDir = DataDir + "/Dialogues", ShopDir = DataDir + "/Shops";
        const string Visuals = "Assets/_Game/Prefabs/Resources/Visuals/";
        public const string ArmouryShop = "shop_c10_armoury", HealerShop = "shop_c10_healer", KitchenShop = "shop_c10_kitchen";
        /// <summary>Dora's kitchen before you've fed it: the same food at a stranger's price (the user, 2026-11-27).</summary>
        public const string KitchenShopEarly = "shop_c10_kitchen_early";
        public const string HammockService = CanopyStory.HammockService;

        [MenuItem("Ashvale/Chapter 10/Build data")]
        public static void BuildData()
        {
            if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder(DataDir + "/Items", "Canopy");
            Items();
            Quests();
            Shops();
            People();
            Creatures();
            AssetDatabase.SaveAssets();
            Debug.Log("[Canopy] data built");
        }

        // ---------------------------------------------------------------- helpers

        static DialogueCondition C(ConditionKind k, string key, int v = 0) => new DialogueCondition { kind = k, key = key, value = v };
        static DialogueCondition Is(string flag) => C(ConditionKind.FlagSet, flag);
        static DialogueCondition Not(string flag) => C(ConditionKind.FlagNotSet, flag);
        static DialogueCondition Has(string item, int n = 1) => C(ConditionKind.HasItem, item, n);
        static DialogueCondition QS(string q, QuestState s) => C(ConditionKind.QuestState, q, (int)s);
        static DialogueCondition[] When(params DialogueCondition[] c) => c;
        static DialogueEffect E(EffectKind k, string key, int v = 0) => new DialogueEffect { kind = k, key = key, value = v };
        static DialogueEffect Set(string flag) => E(EffectKind.SetFlag, flag);
        static DialogueEffect Act(string id) => E(EffectKind.Custom, id);
        static DialogueChoice Ch(string text, string next, DialogueCondition[] conds = null, params DialogueEffect[] eff) => new DialogueChoice { text = text, next = next, conditions = conds, effects = eff };
        static DialogueChoice Bye(string text = "Later.") => Ch(text, null);
        static DialogueNode N(string id, string line, bool entry, DialogueCondition[] when, params DialogueChoice[] choices) => new DialogueNode { id = id, line = line, entry = entry, entryConditions = when, choices = choices };

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static void AddTo(string listName, Object o)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DataDir + "/GameDatabase.asset");
            var so = new SerializedObject(db);
            var list = so.FindProperty(listName);
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == o) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = o;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static ItemDefinition Item(string id, string name, string desc, ItemCategory cat, string icon, Color c, int value, float weight, int stack)
        {
            var d = Asset<ItemDefinition>(ItemDir + "/" + id + ".asset");
            d.id = id; d.displayName = name; d.description = desc; d.category = cat; d.slot = EquipSlot.None;
            d.value = value; d.weight = weight; d.maxStack = stack; d.iconColor = c;
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + icon + ".png");
            EditorUtility.SetDirty(d);
            AddTo("items", d);
            return d;
        }

        // ---------------------------------------------------------------- items

        static void Items()
        {
            Color q = new Color(0.85f, 0.7f, 0.35f);
            var haunch = Item(CanopyStory.BoarMeat, "Boar Haunch", "A heavy haunch off a climbing boar, still warm. Dora wants five, and she'll take more. Raw: cook it at the kitchen fire.", ItemCategory.Material, "item_raw_meat", new Color(0.75f, 0.35f, 0.3f), 12, 1.2f, 10);
            haunch.cooksInto = AssetDatabase.LoadAssetAtPath<GameDatabase>(DataDir + "/GameDatabase.asset").FindItem("item_cooked_meat");
            EditorUtility.SetDirty(haunch);
            Item(CanopyStory.SealedNote, "Aldren's Sealed Note", "A folded note under a blob of grey wax, for Merrow. Aldren watched you put it away. (Use it to break the seal.)", ItemCategory.Quest, "item_letter_reference", q, 0, 0.05f, 1);
            Item(CanopyStory.OpenedNote, "Aldren's Note (opened)", "The seal's broken. Inside, in a soldier's square hand: \"Merrow — see if he opens it. A.\"", ItemCategory.Quest, "item_letter_reference", q, 0, 0.05f, 1);
            Item(CanopyStory.ApeResin, "Howler Resin", "A lump of amber resin from the howler apes' tree. Old Fenn seals his boats with it.", ItemCategory.Quest, "item_spirit_dust", new Color(0.9f, 0.6f, 0.2f), 0, 0.4f, 1);
            Item(CanopyStory.BoatRope, "Coil of Boat Rope", "Tomas's rope: tarred, tight, enough for four boats.", ItemCategory.Quest, "item_sunpriest_rope", q, 0, 1f, 1);
            Item(CanopyStory.BatWing, "Giant Bat Wing", "A leathery wing off one of the giant bats of the low branches.", ItemCategory.Material, "item_vulture_feather", new Color(0.4f, 0.3f, 0.35f), 40, 0.3f, 10);
            var charm = Item(CanopyStory.BatCharm, "Agna's Bat-wing Charm", "Three bat wings stitched round a bead of resin by Agna. \"So everyone knows you fought for us.\"", ItemCategory.Quest, "item_voy_charm", new Color(0.6f, 0.45f, 0.5f), 0, 0.1f, 1);
            charm.shortLabel = "Q"; EditorUtility.SetDirty(charm);
            Item(CanopyStory.PatrolNotes, "Aldren's Patrol Notes", "Aldren's notes on the Capital's patrols: who walks the Water Gate, when the watch changes, where the lake inlet is dark.", ItemCategory.Quest, "item_letter_reference", q, 0, 0.1f, 1);
            Item(CanopyStory.GlowFungus, "Glow-fungus", "A cap of fungus from the deep branches that glows a cold green in the dark. Vaelor wants three.", ItemCategory.Quest, "item_spirit_dust", new Color(0.4f, 1f, 0.75f), 0, 0.1f, 5);
            Item(CanopyStory.Feather, "Giant Feather", "A flight feather as long as your arm, off one of the great birds of the crown.", ItemCategory.Material, "item_vulture_feather", new Color(0.8f, 0.75f, 0.6f), 45, 0.2f, 10);
            Item(CanopyStory.Silk, "Web Silk", "A sticky skein from the spiders of the deep branches.", ItemCategory.Material, "item_spider_silk", new Color(0.85f, 0.85f, 0.8f), 45, 0.2f, 10);
            Item(CanopyStory.GlowDust, "Glow Dust", "The shimmering dust off a giant moth's wings. It still glows a little.", ItemCategory.Material, "item_spirit_dust", new Color(0.8f, 0.9f, 0.6f), 55, 0.1f, 10);
            Item(UI.KipMap.ItemId, "Kip's Map of the Branches", "Three pages in a boy's careful hand: the camp's decks, the middle branches, the deep ones round the Dark Hollow. Every branch he's walked, and a few he fell off. Press Tab to study it.", ItemCategory.Misc, "item_hollow_map", new Color(0.8f, 0.72f, 0.5f), 150, 0.1f, 1);
            Item(CanopyStory.ViperSkin, "Tree Viper Skin", "A long green skin, scaled like fresh leaves. Leatherworkers pay well for it.", ItemCategory.Material, "item_snake_skin", new Color(0.4f, 0.65f, 0.3f), 70, 0.3f, 10);
            Item(CanopyStory.ViperFang, "Tree Viper Fang", "A hooked fang, still beaded with venom. Handle it by the root.", ItemCategory.Material, "item_worm_tooth", new Color(0.9f, 0.95f, 0.7f), 140, 0.05f, 10);
            Item(CanopyStory.HowlerPelt, "Howler Pelt", "A shaggy brown pelt off a howler ape, rough and warm.", ItemCategory.Material, "item_jackal_pelt", new Color(0.45f, 0.3f, 0.2f), 90, 1f, 10);
            Item(CanopyStory.ApeTusk, "Howler Tusk", "A yellowed canine as long as your finger. The camp's children would trade anything for one.", ItemCategory.Material, "item_worm_tooth", new Color(0.85f, 0.75f, 0.5f), 160, 0.1f, 10);
            // Vaelor's book: the Pit's own Ember (one spell), or its upgrade for those who have it
            var ember = AssetDatabase.LoadAssetAtPath<Skills.SkillDefinition>("Assets/_Game/Data/Skills/Pit/" + CanopyStory.EmberSkill + ".asset");
            var book = Item(CanopyStory.EmberBook, "Spellbook: Vaelor's Ember", "Vaelor's pages on a flame kept burning on your palm: light in the dark that singes whoever comes close, at a cost in mana every second. If you know Ember already, his pages make it burn wider and cheaper.",
                            ItemCategory.SkillBook, "item_book_skill_lamplight", new Color(1f, 0.6f, 0.25f), 0, 0.6f, 1);
            book.shortLabel = "SB"; book.teachesSkill = ember; EditorUtility.SetDirty(book);
        }

        // ---------------------------------------------------------------- quests

        static QuestObjective[] Obj(string flag, string text) => new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = flag, count = 1, text = text } };

        static void Quest(string id, bool main, string title, string desc, string giver, QuestObjective[] objectives, int xp)
        {
            var q = Asset<QuestDefinition>(QuestDir + "/" + id + ".asset");
            q.id = id; q.title = title; q.description = desc; q.main = main; q.giver = giver; q.turnInHint = "";
            q.objectives = objectives; q.reward = new QuestReward { xp = xp };
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            AddTo("quests", q);
        }

        static void Quests()
        {
            Quest(CanopyStory.QuestCamp, true, "The Camp in the Canopy", "A kilometre up in the jungle, every rebel who means to march on the Capital. Earn their trust, carry their news, sit at the war council.", "Bram Coldwater",
                  Obj(CanopyStory.Done, "Live through what comes"), 4000);
            Quest(CanopyStory.QuestIntroduce, true, "Nobody Knows You", "Bram: \"Introduce yourself to everyone. Nobody here knows you.\" Find every rebel of the camp and say who you are.", "Bram Coldwater",
                  Obj(CanopyStory.MetEveryone, "Meet the eight rebels of the camp"), 900);
            Quest(CanopyStory.QuestMeat, false, "Hungry People Don't Talk", "Dora Quell runs the camp's kitchen, and she won't talk to anyone who hasn't fed it. Climbing boars live in the branches below: bring her five haunches.", "Dora Quell",
                  Obj(CanopyStory.MeatBrought, "Bring Dora five boar haunches"), 900);
            Quest(CanopyStory.QuestNote, false, "No Spy", "Aldren Voss, the deserter, wants proof you're no spy: take his sealed note to Merrow.", "Aldren Voss",
                  Obj(CanopyStory.NoteDelivered, "Take Aldren's note to Merrow"), 700);
            Quest(CanopyStory.QuestGarrick, false, "A Familiar Face", "Bram says the smith at the armoury asked after you.", "Bram Coldwater",
                  Obj(CanopyStory.GarrickMet, "Go to the armoury"), 500);
            Quest(CanopyStory.QuestBoats, false, "Resin and Rope", "Old Fenn Rusk is building the boats for the assault, and he's short of two things: resin from the howler apes' tree, and rope from Tomas.", "Old Fenn Rusk",
                  Obj(CanopyStory.BoatsSupplied, "Bring Fenn the resin and the rope"), 1100);
            Quest(CanopyStory.QuestCharm, false, "Proof", "Agna wants proof you fought for them: three wings off the giant bats of the low branches, and she'll make a charm of them.", "Agna",
                  Obj(CanopyStory.CharmGiven, "Bring Agna three giant bat wings"), 1000);
            Quest(CanopyStory.QuestNews, true, "The News Chain", "Bram wants the plan's pieces to meet: Aldren's patrol notes to Fenn, Fenn's count of boats to Vaelor, Vaelor's timing back to Bram.", "Bram Coldwater",
                  Obj(CanopyStory.NewsDone, "Carry the news round the camp"), 1200);
            Quest(CanopyStory.QuestEmber, true, "Vaelor's Flame", "Vaelor needs glow-fungus from the deep branches to make you something. He won't say what it's for.", "Vaelor Morne",
                  Obj(CanopyStory.EmberTested, "Bring Vaelor three glow-fungus, then light the dark storeroom"), 1600);
            Quest(CanopyStory.QuestCouncil, true, "The War Council", "Everyone at the plans table at dusk. Tell Bram when you're ready.", "Bram Coldwater",
                  Obj(CanopyStory.CouncilHeld, "Sit at the war council at dusk"), 1500);
            Quest(CanopyStory.QuestEvening, true, "The Night Before", "The assault is at dawn. Eat with the others, spar, sleep in your hammock.", "Bram Coldwater",
                  Obj(CanopyStory.FireNight, "Rest before dawn"), 500);
        }

        // ---------------------------------------------------------------- shops

        static void Shop(string id, string name, string keeper, string greeting, bool repairs, ItemCategory[] buys, params (string id, int min, int max)[] stock)
        {
            var sh = Asset<Economy.ShopDefinition>(ShopDir + "/" + id + ".asset");
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(DataDir + "/GameDatabase.asset");
            sh.id = id; sh.shopName = name; sh.keeper = keeper; sh.greeting = greeting;
            sh.buys = buys; sh.refreshDays = 2; sh.repairs = repairs;
            var list = new List<Economy.StockEntry>();
            foreach (var (it, mn, mx) in stock)
            {
                var d = db.FindItem(it);
                if (d != null) list.Add(new Economy.StockEntry { item = d, min = mn, max = mx, chance = 1f, always = true });
                else Debug.LogWarning("[Canopy] shop " + id + ": no item " + it);
            }
            sh.stock = list.ToArray();
            EditorUtility.SetDirty(sh);
            AddTo("shops", sh);
        }

        static void Shops()
        {
            Shop(ArmouryShop, "The Armoury", "Garrick", "Whatever the rebels could carry up a kilometre of tree. I'll sharpen and strengthen what you've got, too.", true,
                 new[] { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Material },
                 ("item_c9_runeblade", 1, 1), ("item_c9_mossfang", 1, 1), ("item_c9_bone_maul", 1, 1), ("item_c9_rootheart_staff", 1, 1),
                 ("item_c9_deepguard_helm", 1, 1), ("item_c9_deepguard_hauberk", 1, 1), ("item_c9_deepguard_gauntlets", 1, 1), ("item_c9_deepguard_boots", 1, 1), ("item_c9_rootweave_robe", 1, 1),
                 ("item_torch", 3, 6), ("item_lantern_oil", 2, 4));
            Shop(HealerShop, "The Healer's Shelf", "Merrow", "Potions. Brewed from what grows up here. Pay what you can, and don't waste them.", false,
                 new[] { ItemCategory.Material },
                 ("item_minor_health_potion", 4, 8), ("item_minor_mana_potion", 4, 8), ("item_regen_draught", 2, 4));
            Shop(KitchenShop, "Dora's Kitchen", "Dora Quell", "Eat. You look like something the apes left.", false,
                 new[] { ItemCategory.Material },
                 ("item_cooked_meat", 4, 8), ("item_bread", 4, 8), ("item_waterskin", 2, 4));
            Shop(KitchenShopEarly, "Dora's Kitchen", "Dora Quell", "Strangers pay double. Bring me meat and we'll talk.", false,
                 new[] { ItemCategory.Material },
                 ("item_cooked_meat", 3, 5), ("item_bread", 3, 5), ("item_waterskin", 1, 2));
            AssetDatabase.LoadAssetAtPath<Economy.ShopDefinition>(ShopDir + "/" + KitchenShopEarly + ".asset").buyMarkup = 2f;
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<Economy.ShopDefinition>(ShopDir + "/" + KitchenShopEarly + ".asset"));
        }

        // ---------------------------------------------------------------- people

        static NpcDefinition Person(string id, string name, string title, string visual, DialogueGraph talk, string service, params object[] sched)
        {
            var d = Asset<NpcDefinition>(NpcDir + "/" + id + ".asset");
            d.id = id; d.displayName = name; d.title = title; d.height = 1f; d.dialogue = talk; d.runsService = service ?? "";
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + visual + ".prefab");
            if (d.visualPrefab == null) Debug.LogWarning("[Canopy] no visual " + visual + " for " + id);
            var list = new List<ScheduleEntry>();
            for (int i = 0; i + 2 < sched.Length; i += 3) list.Add(new ScheduleEntry { startHour = System.Convert.ToSingle(sched[i]), spot = (string)sched[i + 1], activity = (string)sched[i + 2] });
            list.Sort((a, b) => a.startHour.CompareTo(b.startHour));
            d.schedule = list.ToArray();
            EditorUtility.SetDirty(d);
            return d;
        }

        static DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            var g = Asset<DialogueGraph>(DlgDir + "/" + id + ".asset");
            g.id = id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        /// <summary>The first meeting: who they are, and the flag Bram's errand counts.</summary>
        static DialogueNode Meet(string npc, string line, params DialogueChoice[] choices)
        {
            var list = new List<DialogueChoice>(choices);
            for (int i = 0; i < list.Count; i++)
            {
                var c = list[i];
                var fx = new List<DialogueEffect>(c.effects ?? new DialogueEffect[0]) { Set(CanopyStory.MetPrefix + npc) };
                c.effects = fx.ToArray(); list[i] = c;
            }
            return N("meet", line, true, When(Not(CanopyStory.MetPrefix + npc)), list.ToArray());
        }

        /// <summary>All the camp's people (built into <see cref="CampPeople"/> for the scene's spawner).</summary>
        public static List<NpcDefinition> CampPeople = new List<NpcDefinition>();

        static void People()
        {
            CampPeople.Clear();
            string spar = "Spar with me?";
            CampPeople.Add(Person(CanopyStory.Bram, "Bram Coldwater", "Leader of the camp", "V5_ww_traveller", Graph("dlg_c10_bram",
                N("start", "So. {Epithet}, a kilometre up a tree. Welcome to the camp. Nobody here knows you, and half of them think you're a story. Go round and introduce yourself to everyone. And the smith at the armoury's been asking after you — says he knows you.", true,
                    When(QS(CanopyStory.QuestIntroduce, QuestState.Unavailable)),
                    Ch("I'll go round.", null, null, E(EffectKind.StartQuest, CanopyStory.QuestIntroduce), E(EffectKind.StartQuest, CanopyStory.QuestGarrick), Set(CanopyStory.MetPrefix + "bram"))),
                N("news4", "Vaelor's timing, Fenn's boats, Aldren's patrols. Ha. For the first time this looks like a plan and not a wish.", true,
                    When(Is(CanopyStory.NewsPrefix + "3"), Not(CanopyStory.NewsDone)),
                    Ch("All of it's in.", null, null, Set(CanopyStory.NewsDone), E(EffectKind.TakeItem, CanopyStory.PatrolNotes, 1))),
                N("council", "Everyone at the table at dusk, and we lay it out: the island, the walls, the way in. Tell me when you're ready and I'll call them.", true,
                    When(Is(CanopyStory.Phase3), Not(CanopyStory.CouncilHeld)),
                    Ch("Call the council.", null, null, Act("c10_council")), Bye()),
                N("gate", "One more thing before anyone sleeps. Someone has to lead the noise at the Water Gate: the fire, the horns, every eye on the island pulled south. Who?", true,
                    When(Is(CanopyStory.CouncilHeld), Not(CanopyStory.GateAldren), Not(CanopyStory.GateFenn), Not(CanopyStory.GateBram)),
                    Ch("Aldren. He knows the guards.", "gate_a", null, Set(CanopyStory.GateAldren)),
                    Ch("Fenn. He knows the water.", "gate_f", null, Set(CanopyStory.GateFenn)),
                    Ch("You, Bram. They'll follow you.", "gate_b", null, Set(CanopyStory.GateBram))),
                N("gate_a", "Aldren it is. He'll know half the faces on that wall, and they'll know his. That'll hurt. Good.", false, null, Bye("Good night, Bram.")),
                N("gate_f", "Fenn, then. Forty years on that lake: he'll bring the boats in where the watch can't see them burn.", false, null, Bye("Good night, Bram.")),
                N("gate_b", "Me. Ha. Then I'd better be loud. Go on, sleep.", false, null, Bye("Good night, Bram.")),
                N("after", "Dawn, then. Eat something, sleep in your hammock. Nobody sleeps much the night before, but try.", true,
                    When(Is(CanopyStory.CouncilHeld)), Bye("Good night, Bram.")),
                N("idle", "Talk to people. Run their errands. The camp trusts what it sees, not what it hears.", true, null,
                    Ch("Who still needs me?", "who"), Bye()),
                N("who", "Dora's always hungry, Aldren's always suspicious, Fenn's always short of something. And Vaelor's been staring at those plans like they owe him money.", false, null, Bye())),
                null, 6f, "c10_bram_platform", "running the camp", 17f, "c10_plans_table", "over the plans", 22f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Ezra, "Ezra Holloway", "The Warrior", "C4_Ezra", Graph("dlg_c10_ezra",
                Meet("ezra", "Look at this lot. Half of them hold a sword like it's a fish. Give me a week and they'll hold it like a sword. Give me two and they'll hold it like a fish again, but angrier.", Bye("Ha.")),
                N("hello", "Training. Shouting. More training. Best day I've had since the galleon.", true, null,
                    Ch(spar, null, null, Act("c10_spar_ezra")), Bye())),
                null, 7f, "c10_training", "training recruits", 12f, "c10_mess", "eating", 13f, "c10_training", "training recruits", 19f, "c10_mess", "eating", 21f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Nyx, "Nyx Calloway", "The Shadow", "V5_nyx", Graph("dlg_c10_nyx",
                Meet("nyx", "...You found me. Most don't bother climbing up here. Good.", Bye("Good.")),
                N("hello", "Wind's from the east. Smell it? Smoke, a long way off. ...Probably nothing.", true, null,
                    Ch(spar, null, null, Act("c10_spar_nyx")), Bye())),
                null, 0f, "c10_lookout", "keeping watch", 12f, "c10_mess", "eating", 13f, "c10_branch", "alone on a branch", 19f, "c10_mess", "eating", 20f, "c10_lookout", "keeping watch"));

            CampPeople.Add(Person(CanopyStory.Vaelor, "Vaelor Morne", "The Traveller", "V5_c1_aldric", Graph("dlg_c10_vaelor",
                Meet("vaelor", "The table's set. The island, the walls, the Keep, floor by floor. I keep looking for the mistake in them, and I can't find it. That frightens me more than finding one.", Bye()),
                N("news3", "Four boats? Then by night, two crossings each, and the Water Gate burning before the second. Tell Bram: the moon's dark in three days. That's our night.", true,
                    When(Is(CanopyStory.NewsPrefix + "2"), Not(CanopyStory.NewsPrefix + "3")),
                    Ch("I'll tell him.", null, null, Set(CanopyStory.NewsPrefix + "3"))),
                N("fungus", "You have them? Good. Hold still — no, not you, the fungus. ...There. Read it, and then go and light the dark storeroom by the lift. I want to know it works.", true,
                    When(QS(CanopyStory.QuestEmber, QuestState.Active), Has(CanopyStory.GlowFungus, 3), Not(CanopyStory.EmberGiven)),
                    Ch("Thank you.", null, null, E(EffectKind.TakeItem, CanopyStory.GlowFungus, 3), E(EffectKind.GiveItem, CanopyStory.EmberBook), Set(CanopyStory.FungusBrought), Set(CanopyStory.EmberGiven))),
                N("why", "It works? Of course it works. ...Why do you need it? You'll see. It's part of the plan.", true,
                    When(Is(CanopyStory.EmberTested)),
                    Ch("That's all I get?", "why2"), Ch(spar, null, null, Act("c10_spar_vaelor")), Bye()),
                N("why2", "That's all you get. Trust me a little longer.", false, null, Bye()),
                N("ask", "I need something from the deep branches: glow-fungus, three caps of it. It grows where the light doesn't. Take a torch: you'll want one down there.", true,
                    When(Is(CanopyStory.Phase2), QS(CanopyStory.QuestEmber, QuestState.Unavailable)),
                    Ch("Glow-fungus. Three.", null, null, E(EffectKind.StartQuest, CanopyStory.QuestEmber)), Bye()),
                N("hello", "Not now. I'm counting walls.", true, null, Bye())),
                null, 6f, "c10_plans_table", "studying the plans", 12f, "c10_mess", "eating", 13f, "c10_vaelor_hut", "in his hut", 19f, "c10_mess", "eating", 20f, "c10_vaelor_hut", "in his hut"));

            CampPeople.Add(Person(CanopyStory.Garrick, "Garrick", "Smith of Ashvale, the camp's armourer", "V5_c1_garrick", Graph("dlg_c10_garrick",
                N("first", "...", true, When(Not(CanopyStory.GarrickMet)), Ch("Garrick?", null, null, Act("c10_garrick"))),
                N("hello", "What'll it be? I've got what the rebels carried up, and the anvil's still good.", true, null,
                    Ch("Show me the armoury.", null, null, E(EffectKind.OpenService, ArmouryShop)), Bye())),
                ArmouryShop, 7f, "c10_armoury", "at the anvil", 21f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Dora, "Dora Quell", "Cook, once of Vellmark's Lowtown", "V5_c10_dora", Graph("dlg_c10_dora",
                Meet("dora", "New face. Hungry people don't talk, and I don't talk to people who haven't fed my kitchen. There are climbing boars in the branches below. Five haunches.", Ch("Five. Right.", null, null, E(EffectKind.StartQuest, CanopyStory.QuestMeat))),
                N("meat", "That's five. Look at that, you can hunt. Fine. You're fed from now on — and I'll tell you this: I left Lowtown because the Governor's men took my brother for a song he sang. Sit.", true,
                    When(QS(CanopyStory.QuestMeat, QuestState.Active), Has(CanopyStory.BoarMeat, 5)),
                    Ch("Thank you, Dora.", null, null, E(EffectKind.TakeItem, CanopyStory.BoarMeat, 5), Set(CanopyStory.MeatBrought))),
                N("wait", "Five haunches. I can count.", true, When(Not(CanopyStory.MeatBrought)),
                    Ch("Can I buy something to eat meanwhile?", null, null, E(EffectKind.OpenService, KitchenShopEarly)), Bye()),
                N("hello", "Eat. More meat's always welcome.", true, null,
                    Ch("What's cooking?", null, null, E(EffectKind.OpenService, KitchenShop)),
                    Ch("Here's another haunch.", null, When(Has(CanopyStory.BoarMeat, 1)), E(EffectKind.TakeItem, CanopyStory.BoarMeat, 1), E(EffectKind.GiveGold, null, 30), E(EffectKind.GiveXp, null, 120)),
                    Bye())),
                KitchenShop, 5f, "c10_kitchen", "cooking", 22f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Aldren, "Aldren Voss", "Deserter of the white-and-gold", "V5_c10_aldren", Graph("dlg_c10_aldren",
                Meet("aldren", "I wore that uniform for eleven years. I know what a spy looks like: he looks like a hero. Prove you're not one. Take this to Merrow. Don't lose it.",
                    Ch("All right.", null, null, E(EffectKind.StartQuest, CanopyStory.QuestNote), E(EffectKind.GiveItem, CanopyStory.SealedNote))),
                N("news1", "Bram wants my notes moving. Here. Patrols on the Water Gate, the watch change, the dark stretch of the lake inlet. Fenn next.", true,
                    When(QS(CanopyStory.QuestNews, QuestState.Active), Not(CanopyStory.NewsPrefix + "1")),
                    Ch("To Fenn.", null, null, E(EffectKind.GiveItem, CanopyStory.PatrolNotes), Set(CanopyStory.NewsPrefix + "1"))),
                N("cold", "Merrow told me. You opened it. ...At least you're bad at being a spy.", true,
                    When(Is(CanopyStory.NoteOpened), Not(CanopyStory.Phase3)), Bye()),
                N("warm", "Merrow says the seal was whole. All right. All right. You're one of us, then. I deserted the day they burned a village for hiding a man they never found.", true,
                    When(Is(CanopyStory.NoteDelivered)), Bye()),
                N("wait", "Merrow. The note.", true, null, Bye())),
                null, 7f, "c10_bram_platform", "on watch", 20f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Fenn, "Old Fenn Rusk", "Boatwright from the Crown Mere", "V5_c10_fenn", Graph("dlg_c10_fenn",
                Meet("fenn", "Forty years I built boats on the Capital's lake. Then they wanted boats with chains in them, for carrying people who didn't want to go. I came up here instead.", Bye()),
                N("boats", "I'm building four boats a kilometre up a tree, and I'm out of resin and rope. Resin's on the howler apes' tree — they won't like you taking it. Rope, ask Tomas.", true,
                    When(Is(CanopyStory.Phase2), QS(CanopyStory.QuestBoats, QuestState.Unavailable)),
                    Ch("Resin and rope.", null, null, E(EffectKind.StartQuest, CanopyStory.QuestBoats))),
                N("supplied", "Resin. Rope. Now they'll float. Probably.", true,
                    When(QS(CanopyStory.QuestBoats, QuestState.Active), Has(CanopyStory.ApeResin), Has(CanopyStory.BoatRope)),
                    Ch("Probably?", null, null, E(EffectKind.TakeItem, CanopyStory.ApeResin, 1), E(EffectKind.TakeItem, CanopyStory.BoatRope, 1), Set(CanopyStory.BoatsSupplied))),
                N("news2", "Aldren's notes. Hm. Hm. Then it's four boats, no more: more and the inlet watch sees us. Take that to Vaelor.", true,
                    When(Is(CanopyStory.NewsPrefix + "1"), Not(CanopyStory.NewsPrefix + "2"), Has(CanopyStory.PatrolNotes)),
                    Ch("Four boats. To Vaelor.", null, null, Set(CanopyStory.NewsPrefix + "2"))),
                N("hello", "Mind the planks. I measured them.", true, null, Bye())),
                null, 7f, "c10_boat_deck", "building boats", 20f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Merrow, "Merrow", "Survivor of Saltreach's violet night", "V5_c10_merrow", Graph("dlg_c10_merrow",
                Meet("merrow", "Don't stare at the veil. Saltreach, the violet night. I was on the quay. I came out of the water different, and I came here to make sure the ones who did it pay.", Bye()),
                N("sealed", "Aldren's seal. Unbroken. ...Good. It says: \"See if he opens it.\" He didn't.", true,
                    When(QS(CanopyStory.QuestNote, QuestState.Active), Has(CanopyStory.SealedNote)),
                    Ch("A test.", null, null, E(EffectKind.TakeItem, CanopyStory.SealedNote, 1), Set(CanopyStory.NoteDelivered))),
                N("opened", "The seal's broken. You read it, then: \"See if he opens it.\" ...I'll tell him. Don't make that face — it's a test, and now we both know the answer.", true,
                    When(QS(CanopyStory.QuestNote, QuestState.Active), Has(CanopyStory.OpenedNote)),
                    Ch("Sorry.", null, null, E(EffectKind.TakeItem, CanopyStory.OpenedNote, 1), Set(CanopyStory.NoteDelivered))),
                N("hello", "Potions, if you need them.", true, null,
                    Ch("Show me.", null, null, E(EffectKind.OpenService, HealerShop)), Bye())),
                HealerShop, 7f, "c10_healer", "at the healer's shelf", 21f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Kip, "Kip", "Runner and scout", "V5_c10_kip", Graph("dlg_c10_kip",
                Meet("kip", "You're {HIM}. {Epithet}! Can you really fold the air? Can you do it now? ...Later? Promise?", Bye("Later.")),
                N("news", "You're running the news? I'm the runner! ...Fine, you run it, I'll run next to you. Faster than you, though.", true,
                    When(QS(CanopyStory.QuestNews, QuestState.Active)), Bye()),
                N("hello", "I've been down to the deep branches twice. Three times. Don't tell Bram.", true, null,
                    Ch("Have you drawn the branches?", "map", When(Not(CanopyStory.KipMapBought))), Bye()),
                N("map", "Every one! Three pages: the camp, the middle, the deep. " + CanopyStory.KipMapPrice + " gold, because it took me ages. And I nearly fell twice.", false, null,
                    Ch("Here's " + CanopyStory.KipMapPrice + " gold.", "sold", null, E(EffectKind.SpendGold, null, CanopyStory.KipMapPrice), E(EffectKind.GiveItem, UI.KipMap.ItemId, 1), Set(CanopyStory.KipMapBought)),
                    Bye("Not now.")),
                N("sold", "Don't lose it. The red bits are where things bite. Press Tab to look.", false, null, Bye())),
                null, 6f, "c10_bram_platform", "running errands", 12f, "c10_mess", "eating", 14f, "c10_kitchen", "pestering Dora", 20f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Tomas, "Tomas", "Refugee from the lowlands", "V5_commoner_m", Graph("dlg_c10_tomas",
                Meet("tomas", "We made it up the mountain, and then up a tree. Agna says that's progress. They took our farm for the road to the mine. I want it back, or I want them to know what it cost.", Bye()),
                N("rope", "Fenn's rope? I tarred it myself. Here, the whole coil. Tell him it doesn't stretch.", true,
                    When(QS(CanopyStory.QuestBoats, QuestState.Active), Not(CanopyStory.RopeGot)),
                    Ch("Thank you.", null, null, E(EffectKind.GiveItem, CanopyStory.BoatRope), Set(CanopyStory.RopeGot))),
                N("hello", "Agna's been sharpening things. I don't ask.", true, null, Bye())),
                null, 7f, "c10_kitchen", "helping in the kitchen", 21f, "c10_huts", "asleep"));

            CampPeople.Add(Person(CanopyStory.Agna, "Agna", "Once a prisoner in the mine", "V5_pr_worn_2", Graph("dlg_c10_agna",
                Meet("agna", "Two years in that mine, digging their crystal. Then you and Vaelor's sister's people got us out. I'm not thanking you. I'm telling you I remember.", Bye()),
                N("ask", "Everyone here has fought for us one way or another. You? Prove it. The giant bats in the low branches: three wings, and I'll make you something so they all know.", true,
                    When(Is(CanopyStory.Phase2), QS(CanopyStory.QuestCharm, QuestState.Unavailable)),
                    Ch("Three wings.", null, null, E(EffectKind.StartQuest, CanopyStory.QuestCharm))),
                N("charm", "Three. Hold still. ...There. Wear it. Now they'll know.", true,
                    When(QS(CanopyStory.QuestCharm, QuestState.Active), Has(CanopyStory.BatWing, 3)),
                    Ch("Thank you, Agna.", null, null, E(EffectKind.TakeItem, CanopyStory.BatWing, 3), E(EffectKind.GiveItem, CanopyStory.BatCharm), Set(CanopyStory.CharmGiven))),
                N("hello", "Hm.", true, null, Bye())),
                null, 7f, "c10_training", "watching the drills", 21f, "c10_huts", "asleep"));

        }
    }
}
