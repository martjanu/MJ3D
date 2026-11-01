using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.Skills;
using Ashvale.Stats;
using Ashvale.Dungeon;
using Ashvale.Ghost;
using Ashvale.Items;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IV: the hold under the ghost galleon. Builds the hauntings (enemy definitions + loot), Salt Tea, the
    /// hold's materials and look, its dungeon config (ship-shaped decks), the ShipHold scene (a copy of the dungeon
    /// scene set up as the "hold" expedition), the Chapter4Content resource, the sanity full-screen pass (a URP
    /// renderer feature on both renderers), and the test scenes Chapter4Test_Hold / Chapter4Test_Sanity.
    /// </summary>
    public static class HoldBuilder
    {
        const string EnemyDir = "Assets/_Game/Data/Enemies", LootDir = "Assets/_Game/Data/Loot", ItemDir = "Assets/_Game/Data/Items";
        const string MatDir = "Assets/_Game/Materials/Hold", ScenesDir = "Assets/_Game/Scenes", TestDir = "Assets/_Game/Scenes/Tests";
        const string CfgPath = "Assets/_Game/Data/Dungeon/DungeonConfig_ShipHold.asset";

        [MenuItem("Ashvale/Build Chapter IV hold (dungeon, hauntings, sanity)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Hold] stop play mode first"); return; }
            var tea = SaltTea();
            Relics();
            ChartItems();
            var defs = Hauntings(tea);
            var look = Look();
            var cfg = Config(defs, tea);
            Content(defs, tea, cfg);
            Ezra();
            Chapter4VisualsBuilder.AssignDefinitions();   // the Blender models, when built
            Quest();
            InstallSanityPass();
            Scene(cfg, look);
            Tests();
            AssetDatabase.SaveAssets();
            Debug.Log("[Hold] Chapter IV hold built: " + defs.Count + " hauntings, ShipHold scene, sanity pass, tests.");
        }

        // ---------------- items ----------------

        static ItemDefinition Item(string id, bool create = true)
        {
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null && create) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, p); }
            if (d != null) { d.id = id; EditorUtility.SetDirty(d); }
            return d;
        }

        static ItemDefinition SaltTea()
        {
            var d = Item("item_salt_tea");
            d.displayName = "Salt Tea"; d.category = ItemCategory.Consumable;
            d.description = "Black tea brewed with a pinch of sea salt, the way old sailors swear by. It steadies the hands and quiets the whispering. Restores 20 sanity.";
            d.value = 18; d.weight = 0.3f; d.iconColor = new Color(0.55f, 0.75f, 0.72f); d.maxStack = 10;
            d.shortLabel = "ST"; d.slot = EquipSlot.None;
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/item_salt_tea.png");
            d.restoreSanity = 20f; d.restoreWater = 0.15f;
            EditorUtility.SetDirty(d);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(db);
                var arr = so.FindProperty("items");
                bool have = false;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == d) have = true;
                if (!have) { arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = d; }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
            }
            return d;
        }

        // ---------------- the Chained Hall: relics, Ezra, the quest ----------------

        static void AddToDb(params ItemDefinition[] items)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var arr = so.FindProperty("items");
            foreach (var d in items)
            {
                bool have = false;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == d) have = true;
                if (!have) { arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = d; }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
        }

        static ItemDefinition Thing(string id, string name, ItemCategory cat, string desc, Color c, float weight, int stack = 1)
        {
            var d = Item(id);
            d.displayName = name; d.category = cat; d.description = desc; d.value = 0; d.weight = weight; d.iconColor = c; d.maxStack = stack;
            d.shortLabel = name.Substring(0, 2).ToUpperInvariant(); d.slot = EquipSlot.None;
            d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>The Hold Chart (a logbook found on the Gun Deck) and a leaf for each deck below it.</summary>
        static void ChartItems()
        {
            var list = new List<ItemDefinition>();
            var chart = Thing(HoldChart.ItemId, "Hold Chart", ItemCategory.Quest,
                "A sailcloth-bound book your crewmate stitched together, the hold drawn in it deck by deck — where the stairs are, where it's safe to rest — and the rooms you've walked fill in as you go. Your crewmate can copy a torn leaf of another deck into it. Click it, or press Tab below decks, to read it.",
                new Color(0.86f, 0.74f, 0.5f), 0.6f);
            list.Add(chart);
            var leafIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/item_chart_leaf.png");
            for (int f = 2; f <= HoldFloors.Count; f++)
            {
                var leaf = Thing(HoldChart.LeafId(f), "Chart Leaf: " + HoldFloors.Label(f), ItemCategory.Quest,
                    "A leaf torn out of an old logbook, " + HoldFloors.Label(f) + " drawn on it in faded ink. Your crewmate on deck can copy it into the Hold Chart.",
                    new Color(0.85f, 0.78f, 0.6f), 0.05f);
                leaf.icon = leafIcon; leaf.shortLabel = "LF";
                EditorUtility.SetDirty(leaf);
                list.Add(leaf);
            }
            AddToDb(list.ToArray());
        }

        static void Relics()
        {
            var whistle = Thing(Seals.All[0].relicId, "Bosun's Whistle", ItemCategory.Quest, "A little brass bosun's call on a cord, ice-cold to hold. Press it to the Bosun's Seal in the Chained Hall.", new Color(0.8f, 0.85f, 0.95f), 0.1f);
            var compass = Thing(Seals.All[1].relicId, "Captain's Compass", ItemCategory.Quest, "A heavy brass compass. Its needle doesn't point north; it points down. Press it to the Captain's Seal.", new Color(1f, 0.82f, 0.45f), 0.3f);
            var rosary = Thing(Seals.All[2].relicId, "Chaplain's Rosary", ItemCategory.Quest, "Bone beads on a salt-stiff string, worn smooth by a frightened man's fingers. Press it to the Chaplain's Seal.", new Color(0.88f, 0.95f, 0.88f), 0.1f);
            var flint = Thing(Seals.All[3].relicId, "Gunner's Flint", ItemCategory.Quest, "A black flint from the gunner's lock, still sharp. It throws sparks when nothing has touched it. Press it to the Gunner's Seal.", new Color(1f, 0.5f, 0.35f), 0.1f);
            var pail = Thing("item_bucket_empty", "Empty Bucket", ItemCategory.Misc, "A wooden bucket, salt-crusted. Tie it to the rope at the rail and haul up seawater.", new Color(0.62f, 0.5f, 0.36f), 1f);
            var sea = Thing("item_bucket_seawater", "Bucket of Seawater", ItemCategory.Misc, "Black, cold seawater, too salt to drink. Pour it into the filter on deck.", new Color(0.35f, 0.5f, 0.6f), 4f);
            var salt = Thing(HolyBomb.SaltId, "Sea Salt", ItemCategory.Misc, "A pinch of grey sea salt scraped off the filter cloth. Ghosts hate it. One of three things that make a holy bomb.", new Color(0.9f, 0.9f, 0.85f), 0.05f, 20);
            var cloth = Thing(HolyBomb.ClothId, "Sailcloth Strip", ItemCategory.Misc, "A strip of old sailcloth, salt-stiff. The hold is full of it. One of three things that make a holy bomb.", new Color(0.7f, 0.68f, 0.6f), 0.1f, 20);
            var bomb = Thing(HolyBomb.ItemId, "Holy Bomb", ItemCategory.Misc, "A corked bottle of blessed brine with a salt-packed wick, made by your crewmate from an empty bottle, salt, oil and sailcloth. Right-click to set it down as a mine: a ghost that drifts over it is torn apart, and so is any other bomb lying close by. Don't shake it.", new Color(0.7f, 0.95f, 0.9f), 0.5f, 10);
            var red = Thing(ChapelStage.GlassIds[0], "Red Lamp-Glass", ItemCategory.Quest, "A lamp chimney of red glass, the Lookout's. It belongs in a brazier in the chapel.", new Color(1f, 0.3f, 0.2f), 0.3f);
            var blue = Thing(ChapelStage.GlassIds[1], "Blue Lamp-Glass", ItemCategory.Quest, "A lamp chimney of blue glass, the Gunner's. It belongs in a brazier in the chapel.", new Color(0.35f, 0.55f, 1f), 0.3f);
            var gold = Thing(ChapelStage.GlassIds[2], "Gold Lamp-Glass", ItemCategory.Quest, "A lamp chimney of amber glass, the Helmsman's. It belongs in a brazier in the chapel.", new Color(1f, 0.82f, 0.35f), 0.3f);
            var plank = Thing(Escape.PlankId, "Ship's Plank", ItemCategory.Material, "A deck plank pried up off the galleon — rotten at the ends, sound in the middle. Your crewmate wants ten of them for the boat.", new Color(0.62f, 0.48f, 0.32f), 2f, 20);
            AddToDb(whistle, compass, rosary, flint, pail, sea, salt, cloth, bomb, red, blue, gold, plank);
        }

        static DialogueChoice Ch(string text, string next, params DialogueEffect[] fx) => new DialogueChoice { text = text, next = next, effects = fx };
        static DialogueCondition IsSet(string f) => new DialogueCondition { kind = ConditionKind.FlagSet, key = f };

        static void Ezra()
        {
            const string NpcDir = "Assets/_Game/Data/Npcs", DlgDir = "Assets/_Game/Data/Dialogues";
            string gp = DlgDir + "/dlg_c4_ezra.asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(gp);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, gp); }
            g.id = "dlg_c4_ezra";
            var bye = Ch("I'll be back.", "");
            var back = Ch("Tell me again...", "hello");
            DialogueEffect Act(string id) => new DialogueEffect { kind = EffectKind.Custom, key = id, value = 0 };
            var deckBack = Ch("Something else...", "deck");
            g.nodes = new[]
            {
                // the end of the chapter: up on deck, waiting for the boat and the moon
                new DialogueNode { id = "deck", entry = true, entryConditions = new[] { IsSet(Escape.OnDeckFlag) },
                    line = "The sea, all the way to the edge of the world. I'd forgotten what it looked like. ...Have you anything to eat? A hundred years is a long time between meals.",
                    choices = new[] { Ch("Here — eat something.", "", Act("c4_ezra_eat")), Ch("How do we get off her?", "boat"), Ch("Why only under a full moon?", "moon"), bye } },
                new DialogueNode { id = "boat",
                    line = "A boat. She'd go down under us if we tried to sail her. Your friend can build one — ten sound planks off this deck, sailcloth for the seams, pitch to caulk her. Pry the planks up, bring him the rest.",
                    choices = new[] { deckBack, bye } },
                new DialogueNode { id = "moon",
                    line = "She takes you aboard by a full moon, and only by a full moon will she let you go. Every night is full now — she's nothing left to hide it with. When the boat's ready, wait for dark. Then we go.",
                    choices = new[] { deckBack, bye } },
                // walking up through the hold behind you
                new DialogueNode { id = "escort", entry = true, entryConditions = new[] { IsSet(Escape.EscortFlag) },
                    line = "Lead on. I'm right behind you — and if anything comes, I'll be behind you a good deal further. Up, up. I want to see the sky.",
                    choices = new[] { Ch("Stay close.", "") } },
                new DialogueNode { id = "free", entry = true, entryConditions = new[] { IsSet("c4_seals_all") },
                    line = "Free. My legs don't remember how to stand yet, but they will. Go on ahead — I'll be right behind you. I owe you more than you know.",
                    choices = new[] { bye } },
                new DialogueNode { id = "hello", entry = true,
                    line = "You came back. Good. The cold is bad today... Ask what you like. I've had a hundred years to think of the answers.",
                    choices = new[]
                    {
                        Ch("Who are you?", "who"),
                        Ch("What breaks the seals?", "relics"),
                        Ch("What's down the three stairs?", "stairs"),
                        Ch("How do I stand against what's down here?", "salt", new DialogueEffect { kind = EffectKind.SetFlag, key = HolyBomb.HintFlag, value = 1 }, new DialogueEffect { kind = EffectKind.StartQuest, key = HolyBomb.QuestId, value = 0 }),
                    } },
                new DialogueNode { id = "who",
                    line = "Ezra Holloway. I signed on this ship when she still flew colours and had a name of her own. I was... I kept her books. Counted her stores. A careful man. Much good it did me.",
                    choices = new[] { Ch("Who did this to you?", "qm"), back, bye } },
                new DialogueNode { id = "salt",
                    line = "Steel won't trouble what walks down here for long. Salt will — the old sailors knew it. Salt, lamp oil, a twist of sailcloth, corked up in brine: a holy bomb. That friend of yours up on deck is a sailor. Ask him if he can make them. Believe me... before you're done down here, you'll need them.",
                    choices = new[] { back, bye } },
                new DialogueNode { id = "qm",
                    line = "Her quartermaster. He wanted what I knew, and when I wouldn't give it, he gave me to the pillars instead. He sealed them with the crew's own things, so no stranger could undo it. Only someone who found what the crew left behind.",
                    choices = new[] { back, bye } },
                new DialogueNode { id = "relics",
                    line = "Four seals, four relics: the Bosun's whistle, the Captain's compass, the Chaplain's rosary, the Gunner's flint. Press each to its own pillar. The bosun's whistle... ask on deck. Someone up there picked up more than he knows.",
                    choices = new[] { Ch("Where do the stairs go?", "stairs"), back, bye } },
                new DialogueNode { id = "stairs",
                    line = "Three ways down, and each one keeps a relic. The left, where the dead men walk. The middle, where nothing makes a sound. The right, the old chapel. Each wants something different of you. Go carefully. This ship remembers everything.",
                    choices = new[] { Ch("The left — the dead men?", "dead"), Ch("The middle — the silent one?", "silent"), Ch("The right — the chapel?", "chapel"), back, bye } },
                new DialogueNode { id = "dead",
                    line = "The Dead Men's Stair. Two decks of the crew that wouldn't lie down — skeletons, the drowned, things that crawl up out of the planks. There's no slipping past them: you fight. Kill your way to the long hall at the bottom. The Captain sits there on his throne, dead and not resting. His curses bite the mind as well as the flesh. The compass is with him. Look behind the shelves on the way down — the crew hid more than relics.",
                    choices = new[] { Ch("And the middle stair?", "silent"), Ch("And the chapel?", "chapel"), back, bye } },
                new DialogueNode { id = "silent",
                    line = "The Silent Stair. Don't fight there — you can't. The ghosts below have no bodies to cut. They drift, they watch, and if they see you they follow, and your mind goes with every one that does. Keep to the dark, hide behind the cargo and in the cupboards, and keep your light small — they come to light like moths. Three decks of it, and at the bottom the great one, lying on the Chaplain's rosary. Holy bombs are the only thing that hurts it. Let it see you, and you're dead.",
                    choices = new[] { Ch("And the left stair?", "dead"), Ch("And the chapel?", "chapel"), back, bye } },
                new DialogueNode { id = "chapel",
                    line = "The chapel. Nothing there will lift a hand to you. It's a lock, not a fight: four statues of the last watch, braziers, coloured glass, a compass rose in the floor. The crew left letters, and the Chaplain left his book — read them, all of them. Do it in the right order and the compass opens on the Gunner's flint. Get it wrong and the ship whispers to you. It's not kind.",
                    choices = new[] { Ch("And the left stair?", "dead"), Ch("And the middle stair?", "silent"), back, bye } },
            };
            EditorUtility.SetDirty(g);
            string np = NpcDir + "/npc_c4_ezra.asset";
            var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(np);
            if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, np); }
            n.id = "npc_c4_ezra"; n.displayName = "Ezra Holloway"; n.title = "The Man in the Chains";
            n.personality = "soft-spoken, grateful, patient — a careful man"; n.bodyColor = new Color(0.32f, 0.34f, 0.4f); n.height = 1.05f;
            n.dialogue = g; n.runsService = "";
            n.schedule = new[] { new ScheduleEntry { startHour = 0f, spot = "", activity = "chained" } };
            n.appearsWithFlag = ""; n.goneWithFlag = "";
            EditorUtility.SetDirty(n);
            var c = AssetDatabase.LoadAssetAtPath<Chapter4Content>("Assets/_Game/Art/Resources/Chapter4Content.asset");
            if (c != null) { c.ezra = n; EditorUtility.SetDirty(c); }
        }

        static void Quest()
        {
            const string QuestDir = "Assets/_Game/Data/Quests";
            string path = QuestDir + "/" + Seals.QuestId + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = Seals.QuestId; q.title = "The Four Seals"; q.main = true; q.giver = "Ezra Holloway";
            q.description = "Below the hold, in a hall of four pillars, a man hangs in chains: Ezra Holloway, sealed there by the ship's quartermaster. Each pillar's seal breaks only to a relic of the old crew. Find them and press each to its pillar.";
            q.turnInHint = "Break all four seals in the Chained Hall.";
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            q.reward = new QuestReward { gold = 0, xp = 2500, rankPoints = 0, item = null, itemCount = 1 };
            QuestObjective O(int i, string where) => new QuestObjective { kind = ObjectiveKind.Flag, key = Seals.All[i].Flag, count = 1, text = "Break the " + Seals.All[i].pillarName + " (" + Seals.All[i].relicName + " — " + where + ")" };
            q.objectives = new[] { O(0, "ask on deck"), O(1, "the Dead Men's Stair"), O(2, "the Silent Stair"), O(3, "the Chapel Stair") };
            EditorUtility.SetDirty(q);
            RegisterQuest(q);

            // side quest: Ezra says you'll need holy bombs; the survivor on deck knows how to make them
            string bp = QuestDir + "/" + HolyBomb.QuestId + ".asset";
            var b = AssetDatabase.LoadAssetAtPath<QuestDefinition>(bp);
            if (b == null) { b = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(b, bp); }
            b.id = HolyBomb.QuestId; b.title = "Salt and Sailcloth"; b.main = false; b.giver = "Ezra Holloway";
            b.description = "\"Steel won't trouble what walks down here for long. Salt will.\" Ezra says the old sailors made holy bombs of salt, lamp oil and sailcloth, and that you'll need them before you're done below. Your crewmate on deck is a sailor — ask him if he knows the trick.";
            b.turnInHint = "Done.";
            b.requires = null; b.requiresFlag = null; b.endsChapter = false;
            b.reward = new QuestReward { gold = 0, xp = 400, rankPoints = 0, item = null, itemCount = 1 };
            b.objectives = new[]
            {
                new QuestObjective { kind = ObjectiveKind.Flag, key = HolyBomb.AskedFlag, count = 1, text = "Ask your crewmate on deck if he can make holy bombs" },
                new QuestObjective { kind = ObjectiveKind.Flag, key = HolyBomb.MadeFlag, count = 1, text = "Bring him sea salt, lamp oil and a sailcloth strip, and have him make one" },
            };
            EditorUtility.SetDirty(b);
            RegisterQuest(b);

            // the end of the chapter: Ezra up to the deck, then a boat by moonlight
            string ep = QuestDir + "/" + Escape.EscortQuest + ".asset";
            var e = AssetDatabase.LoadAssetAtPath<QuestDefinition>(ep);
            if (e == null) { e = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(e, ep); }
            e.id = Escape.EscortQuest; e.title = "Up Into the Air"; e.main = true; e.giver = "Ezra Holloway";
            e.description = "Ezra Holloway is free of his chains — but a hundred years below have left him lost in the ship and too weak to fight. Bring him up through the hold to the galleon's deck. Keep the dead off him: if he falls, you'll both wake in the Chained Hall. (A teleport scroll read in the hall takes you both up.)";
            e.turnInHint = "Done.";
            e.requires = null; e.requiresFlag = null; e.endsChapter = false;
            e.reward = new QuestReward { gold = 0, xp = 1500, rankPoints = 0, item = null, itemCount = 1 };
            e.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = Escape.OnDeckFlag, count = 1, text = "Bring Ezra up to the galleon's deck" } };
            EditorUtility.SetDirty(e);
            RegisterQuest(e);

            string bq = QuestDir + "/" + Escape.BoatQuest + ".asset";
            var bt = AssetDatabase.LoadAssetAtPath<QuestDefinition>(bq);
            if (bt == null) { bt = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(bt, bq); }
            bt.id = Escape.BoatQuest; bt.title = "A Boat by Moonlight"; bt.main = true; bt.giver = "Ezra Holloway";
            bt.description = "The fog is gone; the galleon is just an old dead ship now, and she won't sail. Your crewmate can build a boat with oars from ten planks pried off her deck, six strips of sailcloth and three pots of ship's pitch. And you can only leave by night, under a full moon — the way she took you aboard.";
            bt.turnInHint = "Done.";
            bt.requires = null; bt.requiresFlag = null; bt.endsChapter = false;
            bt.reward = new QuestReward { gold = 0, xp = 2000, rankPoints = 0, item = null, itemCount = 1 };
            bt.objectives = new[]
            {
                new QuestObjective { kind = ObjectiveKind.Flag, key = Escape.BoatFlag, count = 1, text = "Pry 10 planks off the deck; bring your crewmate them, 6 sailcloth and 3 ship's pitch" },
                new QuestObjective { kind = ObjectiveKind.Flag, key = Escape.EscapedFlag, count = 1, text = "At night, lower the boat at the port rail and leave the galleon" },
            };
            EditorUtility.SetDirty(bt);
            RegisterQuest(bt);
        }

        static void RegisterQuest(QuestDefinition q)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(db);
                var arr = so.FindProperty("quests");
                bool have = false;
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == q) have = true;
                if (!have) { arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = q; }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
            }
        }

        // ---------------- the hauntings ----------------

        static LootTable Loot(string name, int gmin, int gmax, float gearChance, ItemDefinition[] gear, params LootEntry[] e)
        {
            string p = LootDir + "/" + name + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(p);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, p); }
            t.goldMin = gmin; t.goldMax = gmax; t.entries = e; t.gearChance = gearChance; t.gearPool = gear; t.luck = gearChance > 0.5f ? 0.5f : 0.1f;
            EditorUtility.SetDirty(t); return t;
        }

        static LootEntry E(ItemDefinition it, float ch, int mn = 1, int mx = 1) => new LootEntry { item = it, chance = ch, min = mn, max = mx };

        static EnemyDefinition Clone(string protoAsset, string asset, string id, string name, Color tint, float hp, float armor, float speed, float dmg, float scale, int xp, LootTable loot, CreatureTag tags, float aura, float auraRadius, SpookKind spook)
        {
            var proto = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/" + protoAsset + ".asset");
            string p = EnemyDir + "/" + asset + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
            if (d == null) { d = Object.Instantiate(proto); AssetDatabase.CreateAsset(d, p); }
            else EditorUtility.CopySerialized(proto, d);
            d.name = asset; d.id = id; d.displayName = name; d.tags = tags;
            d.visualTint = tint; d.color = tint;
            d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.attackDamage = dmg; d.scale = scale; d.xp = xp; d.lootTable = loot;
            d.relentless = false; d.role = EnemyRole.None; d.leashRange = 40f; d.aggroRange = 10f; d.masteryKills = 40;
            d.fearAura = aura; d.fearRadius = auraRadius; d.spook = spook;
            d.resistances = new Resistance[0];
            EditorUtility.SetDirty(d); return d;
        }

        // ---------------- Chapter IV gear (the hold's loot) and durability for the old jewellery ----------------

        static StatBonus B(Stat s, float flat, float pct = 0f) => new StatBonus(s, flat, pct);

        /// <summary>A gear piece cloned from an existing one (icon, model look, rarity rules), then given its own stats.</summary>
        static ItemDefinition Gear(string protoId, string id, string name, string desc, float armor, float maxDur, int value, Color color, GearRole role, params StatBonus[] bonuses)
        {
            var proto = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + protoId + ".asset");
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null) { d = Object.Instantiate(proto); AssetDatabase.CreateAsset(d, p); }
            else EditorUtility.CopySerialized(proto, d);
            d.name = id; d.id = id; d.displayName = name; d.description = desc;
            d.armor = armor; d.maxDurability = maxDur; d.value = value; d.iconColor = color; d.role = role; d.bonuses = bonuses;
            d.shortLabel = name.Substring(0, 2).ToUpperInvariant();
            var own = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
            if (own != null) d.icon = own;   // Chapter IV's own pieces have their own pictures, not the old item's
            EditorUtility.SetDirty(d);
            return d;
        }

        /// <summary>A rusted ship's key: opens one locked chest in the hold, and snaps off in the lock.</summary>
        static ItemDefinition ShipsKey()
        {
            var proto = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/item_dungeon_key.asset");
            string p = ItemDir + "/item_ships_key.asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null) { d = Object.Instantiate(proto); AssetDatabase.CreateAsset(d, p); }
            else EditorUtility.CopySerialized(proto, d);
            d.name = "item_ships_key"; d.id = "item_ships_key"; d.displayName = "Rusted Ship's Key";
            d.description = "A heavy iron key, green with sea-rust. It opens one of the locked sea-chests in the hold — and snaps off in the lock. Click it beside a locked chest (or just open the chest); right-click drops it.";
            d.category = ItemCategory.Misc; d.maxStack = 10; d.value = 0; d.weight = 0.1f; d.iconColor = new Color(0.45f, 0.6f, 0.55f); d.shortLabel = "KY";
            EditorUtility.SetDirty(d);
            AddToDb(d);
            return d;
        }

        /// <summary>Chapter IV's own spells (salt, lamplight and the dead): five tomes found only in the hold.</summary>
        static string[] ChapterSpells()
        {
            var skills = new List<SkillDefinition>();
            var ids = new List<string>();
            void Book(string baseSkill, string id, string name, string desc, float dmgMul, float manaMul, DamageType el, Color col, SpellStyle style, System.Action<SkillDefinition> tweak)
            {
                SkillDefinition src = null;
                foreach (var g in AssetDatabase.FindAssets("t:SkillDefinition")) { var s0 = AssetDatabase.LoadAssetAtPath<SkillDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (s0 != null && s0.id == baseSkill) { src = s0; break; } }
                if (src == null) { Debug.LogWarning("[Hold] base skill missing " + baseSkill); return; }
                string path = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(src)).Replace('\\', '/') + "/" + id + ".asset";
                var sk = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
                if (sk == null) { sk = Object.Instantiate(src); AssetDatabase.CreateAsset(sk, path); }
                else EditorUtility.CopySerialized(src, sk);
                sk.name = id; sk.id = id; sk.displayName = name; sk.description = desc;
                sk.baseDamage = src.baseDamage * dmgMul; sk.manaCost = src.manaCost * manaMul;
                sk.element = el; sk.color = col; sk.style = style; sk.shortLabel = name.Substring(0, 2).ToUpperInvariant();
                tweak?.Invoke(sk);
                EditorUtility.SetDirty(sk);
                skills.Add(sk);
                var b = Thing("item_book_" + id, "Tome: " + name, ItemCategory.SkillBook, "A spell written in a dead man's hand in the margins of a ship's log. " + desc, col, 1f, 5);
                b.teachesSkill = sk; b.value = 600;
                EditorUtility.SetDirty(b);
                AddToDb(b);
                ids.Add(b.id);
            }
            Book("skill_riptide", "skill_salt_lance", "Salt Lance", "A spear of white salt crystal flies in a straight line and pierces everything on it; the dead burn where it touches.",
                 1.3f, 1.05f, DamageType.Holy, new Color(0.85f, 0.93f, 1f), SpellStyle.Plain, s => { s.slowFactor = 0.6f; s.slowSeconds = 2f; s.range = Mathf.Max(16f, s.range); });
            Book("skill_storm_chain", "skill_corposant", "Corposant", "St. Elmo's fire: green flame leaps from your hand to one enemy and on to the next, mast to mast.",
                 1.35f, 1.05f, DamageType.Lightning, new Color(0.45f, 1f, 0.65f), SpellStyle.WhiteArc, s => { s.chainJumps = Mathf.Max(5, s.chainJumps); });
            Book("skill_meteor", "skill_drowned_bell", "Drowned Bell", "A drowned ship's bell tolls at the cursor; its sound breaks over everything near it and leaves them reeling.",
                 1.3f, 1f, DamageType.Holy, new Color(1f, 0.82f, 0.42f), SpellStyle.Plain, s => { s.delay = 1.1f; s.radius = Mathf.Max(3.5f, s.radius); s.stunSeconds = 1.6f; });
            Book("skill_frostnova_1", "skill_lamplight", "Lamplight", "A flare of lamplight bursts from you; the dead around you burn and stand frozen, blinded.",
                 2.6f, 1.6f, DamageType.Holy, new Color(1f, 0.78f, 0.45f), SpellStyle.Plain, s => { s.radius = Mathf.Max(6f, s.radius * 1.4f); s.rootSeconds = 0f; s.stunSeconds = 1.2f; s.slowFactor = 1f; s.slowSeconds = 0f; });
            Book("skill_life_drain", "skill_soul_tether", "Soul Tether", "A grey thread from your heart to an enemy's: it drinks what keeps them standing and gives it to you.",
                 1.55f, 1.1f, DamageType.Spirit, new Color(0.7f, 0.88f, 0.75f), SpellStyle.Shadow, s => { s.drainShare = Mathf.Max(0.6f, s.drainShare); });
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(db);
                var arr = so.FindProperty("skills");
                foreach (var sk in skills)
                {
                    bool have = false;
                    for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sk) have = true;
                    if (!have) { arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sk; }
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
            }
            return ids.ToArray();
        }

        static ItemDefinition[] ChapterGear()
        {
            // the jewellery and staffs that never wore out now do (old saves load them full)
            foreach (var (id, dur) in new[] { ("item_apprentice_staff", 60f), ("item_ember_staff", 80f), ("item_copper_ring", 40f), ("item_band_of_might", 50f), ("item_ring_of_the_fox", 50f),
                                              ("item_pearl_ring", 45f), ("item_bone_amulet", 40f), ("item_sages_pendant", 50f), ("item_coral_charm", 55f) })
            {
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + id + ".asset");
                if (d != null && d.maxDurability <= 0f) { d.maxDurability = dur; EditorUtility.SetDirty(d); }
            }
            var list = new[]
            {
                Gear("item_apprentice_robe", "item_drowned_officers_coat", "Drowned Officer's Coat", "A ship's officer's coat, sea-black and stiff with salt. Whoever wore it last still left some of his will in the weave: spells come easier in it.",
                     2.5f, 70f, 340, new Color(0.25f, 0.35f, 0.5f), GearRole.Mage, B(Stat.SpellPower, 0f, 0.14f), B(Stat.ManaRegen, 0.6f), B(Stat.MaxMana, 20f)),
                Gear("item_scholars_hat", "item_witchlight_hood", "Witch-Light Hood", "A deep hood of grey sailcloth. In the dark a green glimmer stays caught in its folds.",
                     1f, 45f, 220, new Color(0.35f, 0.7f, 0.5f), GearRole.Mage, B(Stat.SpellPower, 0f, 0.09f), B(Stat.MaxMana, 20f)),
                Gear("item_sages_pendant", "item_sea_glass_pendant", "Sea-Glass Pendant", "A shard of green sea-glass in a wire cage. Hold it to the light and there's a drowned sky inside.",
                     0f, 50f, 300, new Color(0.4f, 0.85f, 0.7f), GearRole.Mage, B(Stat.SpellPower, 0f, 0.15f), B(Stat.ManaRegen, 0.5f)),
                Gear("item_coral_charm", "item_drowned_signet", "Drowned Man's Signet", "A heavy gold signet, the crest worn smooth by the sea. Cold on the finger, and the head clears.",
                     0f, 45f, 260, new Color(0.85f, 0.7f, 0.35f), GearRole.Any, B(Stat.Intelligence, 3f), B(Stat.MaxMana, 15f)),
                Gear("item_ember_staff", "item_ghostwood_staff", "Ghostwood Staff", "Pale driftwood from the galleon's broken yard, bound in tarred cord. It hums when the fog is thick.",
                     0f, 90f, 380, new Color(0.7f, 0.8f, 0.8f), GearRole.Mage, B(Stat.SpellPower, 0f, 0.3f), B(Stat.ManaRegen, 0.7f), B(Stat.MaxMana, 25f)),
                Gear("item_sou_wester", "item_salt_tricorn", "Salt-Crusted Tricorn", "A boarding officer's hat, the brim white with dried salt. Keeps the rain off and the blows a little.",
                     1.5f, 45f, 170, new Color(0.3f, 0.3f, 0.32f), GearRole.Any, B(Stat.MaxHealth, 20f), B(Stat.Vitality, 1f)),
                Gear("item_oilskin_coat", "item_bosuns_oilcloth", "Bosun's Oilcloth", "A long tarred oilcloth coat. Nothing gets through it but cold — and not much of that.",
                     4f, 70f, 270, new Color(0.22f, 0.24f, 0.2f), GearRole.Any, B(Stat.Vitality, 2f), B(Stat.MaxHealth, 25f)),
                Gear("item_iron_gauntlets", "item_barnacle_gauntlets", "Barnacled Gauntlets", "Iron gauntlets dredged up from the bilge, crusted with barnacles. They hit like a ship's ram.",
                     5f, 130f, 230, new Color(0.45f, 0.5f, 0.48f), GearRole.Warrior, B(Stat.Strength, 2f), B(Stat.AttackDamage, 2f)),
                Gear("item_sea_boots", "item_boarding_boots", "Boarding Boots", "Hobnailed sea boots for leaping a gunwale. They grip a wet deck like nothing else.",
                     3.5f, 70f, 190, new Color(0.35f, 0.28f, 0.2f), GearRole.Any, B(Stat.MoveSpeed, 0f, 0.06f), B(Stat.Dexterity, 1f)),
                Gear("item_band_of_might", "item_captains_bone_ring", "Captain's Bone Ring", "Carved from a sailor's knuckle-bone and bound in gold. The hand that wears it doesn't shake.",
                     0f, 50f, 240, new Color(0.85f, 0.82f, 0.72f), GearRole.Warrior, B(Stat.Strength, 3f), B(Stat.AttackDamage, 2f)),
                Gear("item_iron_mace", "item_boarding_axe", "Boarding Axe", "A bearded axe for cutting rigging and boarding nets. The edge is notched; the haft is black with old hands.",
                     0f, 150f, 360, new Color(0.6f, 0.62f, 0.66f), GearRole.Warrior, B(Stat.Strength, 3f)),
                Gear("item_rondel_dagger", "item_bosuns_marlinspike", "Bosun's Marlinspike", "A polished iron spike for splicing rope. Sharpened to a needle, it slips between ribs just as easily.",
                     0f, 110f, 300, new Color(0.7f, 0.72f, 0.75f), GearRole.Rogue, B(Stat.Dexterity, 3f), B(Stat.CritChance, 0.04f)),
                Gear("item_kite_shield", "item_hatch_shield", "Hatch-Cover Shield", "A square of planking pried off a hatch, banded with iron and an iron ring for a grip. Ugly, heavy, and nothing gets through.",
                     8f, 160f, 280, new Color(0.45f, 0.36f, 0.26f), GearRole.Warrior, B(Stat.Vitality, 2f), B(Stat.MaxHealth, 20f)),
                Gear("item_sand_goggles", "item_salt_mask", "Salt-Rimed Mask", "A drowned man's half-mask of hammered tin, crusted white with salt. Behind it the whispering seems further away.",
                     1f, 60f, 210, new Color(0.85f, 0.88f, 0.9f), GearRole.Any, B(Stat.MaxHealth, 15f), B(Stat.Vitality, 1f)),
                Gear("item_silk_gloves", "item_chaplains_mitts", "Chaplain's Mitts", "Fingerless wool mitts with a cross stitched on each back. The chaplain's hands were never warm, but they were steady.",
                     1f, 55f, 240, new Color(0.55f, 0.5f, 0.62f), GearRole.Mage, B(Stat.SpellPower, 0f, 0.07f), B(Stat.MaxMana, 15f)),
            };
            // the weapons' own numbers (stronger than anything before them), and the mask isn't desert gear
            foreach (var d in list)
            {
                if (d.id == "item_boarding_axe") { d.damage = 24f; d.attackInterval = 1.15f; d.range = 1.6f; d.twoHanded = false; }
                if (d.id == "item_bosuns_marlinspike") { d.damage = 15f; d.attackInterval = 0.6f; d.range = 1.3f; }
                if (d.id == "item_salt_mask") { d.heatProtection = 0f; d.coldProtection = 0f; d.stormProtection = false; d.travelGear = false; }
                EditorUtility.SetDirty(d);
            }
            AddToDb(list);
            return list;
        }

        static List<EnemyDefinition> Hauntings(ItemDefinition tea)
        {
            var g = ChapterGear();   // the hold's loot: Chapter IV's own gear (the old "deep fishman" pool was empty)
            var salted = Item("item_salted_fish", false);
            var potion = Item("item_minor_health_potion", false);
            var mana = Item("item_minor_mana_potion", false);
            var clothItem = Item(HolyBomb.ClothId, false);
            // Chapter IV: no gold and no junk (nowhere to sell it out here) — what keeps you alive in the hold:
            // food, potions, oil, torches, tea; now and then a ship's key for a locked chest; rarely a tome or a piece of gear
            var oil = Item("item_lantern_oil", false); var torch = Item("item_torch", false);
            var biscuit = Item("item_ship_biscuit", false); var regen = Item("item_regen_draught", false);
            var key = ShipsKey();
            var bottle = Thing(HolyBomb.BottleId, "Empty Bottle", ItemCategory.Material, "A thick green glass bottle with its cork, rinsed out by the sea. Your crewmate makes holy bombs in these.", new Color(0.55f, 0.75f, 0.6f), 0.2f, 10);
            AddToDb(bottle);
            var pitch = Thing("item_ship_pitch", "Ship's Pitch", ItemCategory.Material, "A pot of black pitch scraped from the hull seams; it burns slow and smoky. Your crewmate makes torches with it.", new Color(0.35f, 0.3f, 0.25f), 0.2f, 20);
            AddToDb(pitch);
            var leaves = Thing("item_tea_leaves", "Tea Leaves", ItemCategory.Material, "A damp twist of black tea from a dead sailor's ration tin. Your crewmate can brew it into Salt Tea with a bucket of seawater.", new Color(0.45f, 0.6f, 0.4f), 0.05f, 20);
            AddToDb(leaves);
            var tallow = Thing("item_tallow", "Greasy Tallow", ItemCategory.Material, "A soft grey lump of fat, rancid and slick — the dead crew still carry the galley's candle-tallow in their pockets. Your crewmate can render it down into lantern oil.", new Color(0.85f, 0.8f, 0.6f), 0.2f, 20);
            AddToDb(tallow);
            var scroll = Item("item_scroll_teleport", false); var lantern = Item("item_storm_lantern", false);   // rarely, a storm lantern   // now and then a way back up to the tent
            string[] tomeIds = ChapterSpells();   // Chapter IV's own tomes only — nothing from the chapters before
            LootEntry[] Tomes(float each) { var l = new List<LootEntry>(); foreach (var id in tomeIds) { var b = Item(id, false); if (b != null) l.Add(E(b, each)); } return l.ToArray(); }
            LootEntry[] With(LootEntry[] a, LootEntry[] b) { var l = new List<LootEntry>(a); l.AddRange(b); return l.ToArray(); }
            var lCommon = Loot("Loot_HoldDead", 0, 0, 0.02f, g, With(new[] { E(salted, 0.14f), E(biscuit, 0.12f, 1, 2), E(potion, 0.1f), E(mana, 0.06f), E(oil, 0.1f), E(torch, 0.08f),
                                                                            E(tea, 0.05f), E(clothItem, 0.2f), E(key, 0.12f), E(scroll, 0.025f), E(lantern, 0.004f), E(leaves, 0.08f, 1, 2), E(bottle, 0.1f), E(pitch, 0.1f), E(tallow, 0.22f, 1, 2) }, Tomes(0.0025f)));
            var lShade = Loot("Loot_HoldShade", 0, 0, 0.02f, g, With(new[] { E(tea, 0.1f), E(mana, 0.14f), E(oil, 0.08f), E(key, 0.08f), E(scroll, 0.03f), E(lantern, 0.004f), E(leaves, 0.05f), E(bottle, 0.06f), E(pitch, 0.04f) }, Tomes(0.003f)));
            var lRag = Loot("Loot_RagMan", 0, 0, 0.1f, g, With(new[] { E(tea, 0.35f), E(potion, 0.3f), E(oil, 0.3f, 1, 2), E(torch, 0.3f, 1, 2), E(key, 0.25f), E(scroll, 0.06f), E(lantern, 0.02f), E(leaves, 0.15f, 1, 2), E(bottle, 0.2f, 1, 2), E(pitch, 0.2f, 1, 2), E(tallow, 0.4f, 1, 2) }, Tomes(0.01f)));
            var lElite = Loot("Loot_HoldElite", 0, 0, 0.3f, g, With(new[] { E(tea, 1f, 1, 2), E(potion, 0.7f, 1, 2), E(mana, 0.5f), E(regen, 0.3f), E(oil, 0.5f, 1, 2), E(key, 0.6f), E(scroll, 0.15f), E(lantern, 0.06f), E(leaves, 0.3f, 1, 3), E(bottle, 0.3f, 1, 2), E(pitch, 0.3f, 1, 2), E(tallow, 0.6f, 1, 3) }, Tomes(0.03f)));
            Loot("Loot_HoldChest", 0, 0, 0.15f, g, With(new[] { E(tea, 0.5f, 1, 2), E(potion, 0.45f), E(mana, 0.3f), E(salted, 0.35f, 1, 2), E(biscuit, 0.3f, 1, 2), E(clothItem, 0.6f, 2, 3),
                                                                    E(oil, 0.5f, 1, 2), E(torch, 0.35f, 1, 2), E(key, 0.1f), E(scroll, 0.08f), E(lantern, 0.04f), E(leaves, 0.25f, 1, 3), E(bottle, 0.3f, 1, 2), E(pitch, 0.3f, 1, 2) }, Tomes(0.012f)));
            Loot("Loot_HoldLockedChest", 0, 0, 0.45f, g, With(new[] { E(scroll, 0.3f), E(lantern, 0.12f), E(leaves, 0.4f, 2, 4), E(bottle, 0.4f, 1, 3), E(pitch, 0.3f, 1, 2), E(tea, 0.7f, 1, 3), E(potion, 0.7f, 1, 2), E(mana, 0.5f, 1, 2), E(regen, 0.35f), E(oil, 0.6f, 1, 3),
                                                                    E(Item(HolyBomb.ItemId, false), 0.25f, 1, 2), E(clothItem, 0.5f, 2, 3) }, Tomes(0.035f)));

            var list = new List<EnemyDefinition>();
            // the drowned crew: grey, waterlogged, slow and heavy-handed
            var deck = Clone("Fishman", "DrownedDeckhand", "enemy_drowned_deckhand", "Drowned Deckhand", new Color(0.46f, 0.55f, 0.52f), 380f, 6f, 2.6f, 34f, 1f, 140, lCommon, CreatureTag.Undead, 0.5f, 5f, SpookKind.None);
            deck.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_sailor.prefab");   // a sailor of the drowned crew (SeaDress greys him and hangs the weed)
            deck.windup = 0.8f; deck.attackCooldown = 1.6f; deck.packAlertRadius = 9f; EditorUtility.SetDirty(deck); list.Add(deck);
            var corsair = Clone("SkeletonWarrior", "BoneCorsair", "enemy_bone_corsair", "Bone Corsair", new Color(0.8f, 0.78f, 0.7f), 330f, 4f, 4.2f, 30f, 1f, 150, lCommon, CreatureTag.Undead, 0.4f, 5f, SpookKind.None);
            corsair.windup = 0.45f; corsair.attackCooldown = 1.0f; EditorUtility.SetDirty(corsair); list.Add(corsair);
            var musket = Clone("SkeletonArcher", "BoneMusketeer", "enemy_bone_musketeer", "Bone Musketeer", new Color(0.78f, 0.76f, 0.66f), 260f, 2f, 3f, 40f, 1f, 150, lCommon, CreatureTag.Undead, 0.4f, 5f, SpookKind.None);
            musket.isRanged = true; musket.attackRange = 11f; musket.windup = 1.1f; musket.attackCooldown = 3.2f; musket.projectileSpeed = 26f; musket.projectileColor = new Color(1f, 0.75f, 0.35f);
            EditorUtility.SetDirty(musket); list.Add(musket);
            var shade = Clone("Ghost", "WailingShade", "enemy_wailing_shade", "Wailing Shade", new Color(0.7f, 0.85f, 0.85f), 300f, 0f, 2.8f, 28f, 1.1f, 180, lShade, CreatureTag.Ghost | CreatureTag.Undead, 1.5f, 8f, SpookKind.Shade);
            shade.attackType = DamageType.Spirit; shade.relentless = true; shade.aggroRange = 12f; shade.windup = 0.6f; shade.attackCooldown = 1.6f; shade.attackRange = 1.2f;
            shade.resistances = new[] { new Resistance(DamageType.Physical, 0.5f) };
            EditorUtility.SetDirty(shade); list.Add(shade);
            var rag = Clone("SkeletonWarrior", "RagMan", "enemy_rag_man", "Rag Man", new Color(0.4f, 0.37f, 0.32f), 650f, 10f, 5.2f, 55f, 1.15f, 320, lRag, CreatureTag.Undead, 2f, 9f, SpookKind.RagMan);
            rag.visualPrefab = null; rag.creature = CreatureKind.RagMan; rag.bodyMaterial = null; rag.relentless = true; rag.aggroRange = 14f; rag.windup = 0.5f; rag.attackCooldown = 1.4f; rag.knockback = 1.5f;
            rag.resistances = new[] { new Resistance(DamageType.Fire, 1.5f) };   // sailcloth and straw
            EditorUtility.SetDirty(rag); list.Add(rag);
            var lurker = Clone("DeepFishman", "BilgeLurker", "enemy_bilge_lurker", "Bilge Lurker", new Color(0.14f, 0.24f, 0.22f), 460f, 8f, 3.8f, 45f, 1.05f, 220, lCommon, CreatureTag.Beast, 1f, 6f, SpookKind.Lurker);
            lurker.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/AnglerVisual.prefab");   // the deep fishmen's own body
            lurker.relentless = true; EditorUtility.SetDirty(lurker); list.Add(lurker);
            var bosun = Clone("Fishman", "DrownedBosun", "enemy_drowned_bosun", "Drowned Bosun", new Color(0.38f, 0.45f, 0.5f), 1500f, 14f, 2.8f, 62f, 1.45f, 800, lElite, CreatureTag.Undead, 1.6f, 9f, SpookKind.None);
            bosun.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_warrior_b.prefab");   // a big man drowned (SeaDress greys him, the weed and the chain)
            bosun.knockback = 2.5f; bosun.role = EnemyRole.Captain; bosun.auraRadius = 9f; bosun.auraDamageBonus = 0.2f; bosun.auraSpeedBonus = 0.1f; bosun.windup = 0.9f;
            EditorUtility.SetDirty(bosun); list.Add(bosun);
            var cshade = Clone("Ghost", "CaptainsShade", "enemy_captains_shade", "Captain's Shade", new Color(0.62f, 0.8f, 0.78f), 1100f, 0f, 2.6f, 48f, 1.5f, 750, lElite, CreatureTag.Ghost | CreatureTag.Undead, 2f, 10f, SpookKind.Shade);
            cshade.attackType = DamageType.Spirit; cshade.relentless = true; cshade.aggroRange = 13f; cshade.windup = 0.7f; cshade.attackCooldown = 1.8f; cshade.attackRange = 1.5f;
            cshade.resistances = new[] { new Resistance(DamageType.Physical, 0.5f) };
            EditorUtility.SetDirty(cshade); list.Add(cshade);
            // the phantom of a broken mind: worth nothing, gone when you pull yourself together
            var phantom = Clone("Ghost", "Phantom", "enemy_phantom", "Phantom", new Color(0.85f, 0.88f, 0.9f), 120f, 0f, 3.4f, 18f, 1f, 0, null, CreatureTag.Ghost, 0f, 0f, SpookKind.Phantom);
            phantom.attackType = DamageType.Spirit; phantom.relentless = true; phantom.aggroRange = 40f; phantom.leashRange = 200f; phantom.windup = 0.5f; phantom.attackCooldown = 1.5f; phantom.masteryKills = 1;
            EditorUtility.SetDirty(phantom); list.Add(phantom);

            // ---- the Dead Men's decks (floors 9–10) and the Captain's Hall ----
            // corpses nailed under the planks: they rise when you step near
            var plank = Clone("Fishman", "PlankCorpse", "enemy_plank_corpse", "Plank Corpse", new Color(0.5f, 0.5f, 0.44f), 420f, 5f, 2.4f, 38f, 1f, 170, lCommon, CreatureTag.Undead, 0.9f, 5f, SpookKind.Riser);
            plank.visualPrefab = deck.visualPrefab; plank.windup = 0.7f; plank.attackCooldown = 1.5f; plank.relentless = true; plank.aggroRange = 8f;
            EditorUtility.SetDirty(plank); list.Add(plank);
            // the ship's dogs, what's left of them: fast, in packs, little bite each
            var hound = Clone("Jackal", "BoneHound", "enemy_bone_hound", "Bone Hound", new Color(0.82f, 0.8f, 0.72f), 240f, 2f, 5.6f, 24f, 1f, 130, lCommon, CreatureTag.Undead | CreatureTag.Beast, 0.6f, 5f, SpookKind.None);
            hound.creature = CreatureKind.Jackal; hound.windup = 0.3f; hound.attackCooldown = 0.9f; hound.packAlertRadius = 12f; hound.aggroRange = 13f;
            EditorUtility.SetDirty(hound); list.Add(hound);
            // sailors dead of the plague: slow, and a cloud of it when they fall
            var plague = Clone("Fishman", "PlagueSailor", "enemy_plague_sailor", "Plague Sailor", new Color(0.55f, 0.6f, 0.4f), 520f, 4f, 2.2f, 36f, 1.05f, 200, lCommon, CreatureTag.Undead, 1.2f, 6f, SpookKind.Plague);
            plague.visualPrefab = deck.visualPrefab; plague.windup = 0.9f; plague.attackCooldown = 1.8f; plague.attackType = DamageType.Necrotic;
            plague.resistances = new[] { new Resistance(DamageType.Necrotic, 0f) };
            EditorUtility.SetDirty(plague); list.Add(plague);
            // a shadow of the hero's own fear: no loot, gone when sanity comes back
            var shadow = Clone("Ghost", "ShadowOfFear", "enemy_shadow", "Shadow", new Color(0.08f, 0.08f, 0.12f), 200f, 0f, 3.6f, 22f, 1.1f, 0, null, CreatureTag.Ghost, 1.2f, 6f, SpookKind.Shadow);
            shadow.attackType = DamageType.Spirit; shadow.relentless = true; shadow.aggroRange = 30f; shadow.leashRange = 200f; shadow.windup = 0.5f; shadow.attackCooldown = 1.4f; shadow.masteryKills = 1;
            EditorUtility.SetDirty(shadow); list.Add(shadow);
            // the Captain, what the sea made of him: the lich on his throne (CaptainSkills throws the bolts, raises the dead, howls)
            var lich = Clone("SkeletonCaptain", "CaptainLich", "enemy_captain_lich", "The Captain", new Color(0.55f, 0.7f, 0.6f), 4200f, 12f, 2.4f, 40f, 1.5f, 2400, lElite, CreatureTag.Undead, 2.5f, 12f, SpookKind.None);
            lich.isRanged = true; lich.attackRange = 12f; lich.projectileSpeed = 18f; lich.projectileColor = new Color(0.35f, 0.9f, 0.5f); lich.attackType = DamageType.Necrotic;
            lich.relentless = true; lich.aggroRange = 20f; lich.leashRange = 60f; lich.windup = 1f; lich.attackCooldown = 3.6f; lich.role = EnemyRole.Captain; lich.auraRadius = 12f; lich.auraDamageBonus = 0.25f;
            lich.resistances = new[] { new Resistance(DamageType.Necrotic, 0f), new Resistance(DamageType.Holy, 1.6f), new Resistance(DamageType.Physical, 0.75f) };
            EditorUtility.SetDirty(lich); list.Add(lich);
            return list;
        }

        static EnemyDefinition Def(List<EnemyDefinition> l, string id) { foreach (var d in l) if (d.id == id) return d; return null; }

        // ---------------- the look ----------------

        static Material Mat(string name, Material src, Color c, float smooth, float metal = 0f)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Hold");
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = src != null ? new Material(src) : new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            else if (src != null) m.CopyPropertiesFromMaterial(src);
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Coast(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Coast/" + n + ".mat");

        static ShipHoldLook Look()
        {
            string p = "Assets/_Game/Data/Dungeon/ShipHoldLook.asset";
            var look = AssetDatabase.LoadAssetAtPath<ShipHoldLook>(p);
            if (look == null) { look = ScriptableObject.CreateInstance<ShipHoldLook>(); AssetDatabase.CreateAsset(look, p); }
            look.darkWood = Mat("Hold Dark Wood", Coast("Furn DarkWood"), new Color(0.28f, 0.22f, 0.18f), 0.2f);
            look.wood = Mat("Hold Wood", Coast("Furn Wood"), new Color(0.5f, 0.42f, 0.34f), 0.15f);
            look.iron = Mat("Hold Iron", Coast("Rusted Iron"), new Color(0.38f, 0.34f, 0.32f), 0.35f, 0.4f);
            look.rope = Mat("Hold Rope", Coast("Furn Rope"), new Color(0.62f, 0.55f, 0.42f), 0.05f);
            look.sack = Mat("Hold Sack", Coast("Furn Sack"), new Color(0.6f, 0.54f, 0.44f), 0.05f);
            look.linen = Mat("Hold Linen", Coast("Furn Linen"), new Color(0.58f, 0.56f, 0.5f), 0.05f);
            look.brass = Mat("Hold Brass", Coast("Brass"), new Color(0.6f, 0.48f, 0.25f), 0.5f, 0.6f);
            // black, still and see-through enough to make out the planks under it
            var water = Mat("Hold Bilge Water", null, new Color(0.03f, 0.05f, 0.055f, 0.72f), 0.95f, 0.1f);
            water.SetFloat("_Surface", 1f); water.SetFloat("_Blend", 0f);
            water.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            water.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            water.SetInt("_ZWrite", 0);
            water.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            water.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            water.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(water);
            look.water = water;
            var glass = Mat("Hold Lantern Glass", null, new Color(1f, 0.75f, 0.42f), 0.6f);
            glass.EnableKeyword("_EMISSION"); glass.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.3f) * 2.2f);
            glass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; EditorUtility.SetDirty(glass);
            look.lanternGlass = glass;
            look.salt = Mat("Hold Salt", null, new Color(0.92f, 0.92f, 0.88f), 0.35f);
            EditorUtility.SetDirty(look);
            return look;
        }

        // ---------------- the config ----------------

        static DungeonConfig Config(List<EnemyDefinition> l, ItemDefinition tea)
        {
            var baseCfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");
            var c = AssetDatabase.LoadAssetAtPath<DungeonConfig>(CfgPath);
            if (c == null) { c = Object.Instantiate(baseCfg); AssetDatabase.CreateAsset(c, CfgPath); }
            else EditorUtility.CopySerialized(baseCfg, c);
            c.name = "DungeonConfig_ShipHold";
            c.shipHold = true;
            c.cellSize = 2f; c.width = 84; c.height = 17;
            c.wallHeight = 3f;
            c.groundMaterial = Mat("Hold Planks", Coast("Grey Planks"), new Color(0.42f, 0.36f, 0.31f), 0.22f);
            c.wallMaterial = Mat("Hold Hull", Coast("Furn DarkWood"), new Color(0.24f, 0.19f, 0.15f), 0.18f);
            c.ambientLight = new Color(0.025f, 0.03f, 0.038f); c.sunIntensity = 0f;
            c.safeRadius = 11f; c.safeZoneCount = 3;
            c.trapsMin = 4; c.trapsMax = 6; c.nodesMin = 0; c.nodesMax = 0;
            c.spikeDamage = 0f; c.gasPoisonPerSecond = 0f;
            c.regrowth = 0.15f;
            PackMember M(string id, int mn, int mx) => new PackMember { enemy = Def(l, id), min = mn, max = mx };
            PackTemplate P(string name, int minF, int maxF, float w, params PackMember[] m) => new PackTemplate { name = name, members = m, minFloor = minF, maxFloor = maxF, weight = w, extraPerFloor = 0.4f };
            c.packs = new[]
            {
                P("Drowned watch", 1, 3, 2f, M("enemy_drowned_deckhand", 3, 4)),
                P("Corsairs", 1, 3, 1.6f, M("enemy_bone_corsair", 2, 3)),
                P("Boarding party", 1, 3, 1.3f, M("enemy_drowned_deckhand", 1, 2), M("enemy_bone_corsair", 1, 2)),
                P("A shade", 1, 3, 1.1f, M("enemy_wailing_shade", 1, 2)),
                P("Gun crew", 2, 3, 1.5f, M("enemy_bone_musketeer", 2, 2), M("enemy_bone_corsair", 1, 2)),
                P("The rag man", 2, 3, 0.9f, M("enemy_rag_man", 1, 1)),
                P("Lurkers", 3, 3, 1.6f, M("enemy_bilge_lurker", 1, 2)),
                P("The bosun's watch", 3, 3, 0.7f, M("enemy_drowned_bosun", 1, 1), M("enemy_drowned_deckhand", 2, 2)),
                P("The captain's shade", 3, 3, 0.6f, M("enemy_captains_shade", 1, 1), M("enemy_wailing_shade", 1, 1)),
                // the Dead Men's decks (floors 9–10): the undead crew in strength
                P("Dead watch", HoldFloors.DeadFirst, HoldFloors.DeadLast, 2f, M("enemy_bone_corsair", 2, 3), M("enemy_drowned_deckhand", 1, 2)),
                P("Under the planks", HoldFloors.DeadFirst, HoldFloors.DeadLast, 1.8f, M("enemy_plank_corpse", 2, 4)),
                P("The dogs", HoldFloors.DeadFirst, HoldFloors.DeadLast, 1.5f, M("enemy_bone_hound", 3, 5)),
                P("Plague ward", HoldFloors.DeadFirst, HoldFloors.DeadLast, 1.2f, M("enemy_plague_sailor", 1, 2), M("enemy_drowned_deckhand", 1, 1)),
                P("Gun crew below", HoldFloors.DeadFirst, HoldFloors.DeadLast, 1.2f, M("enemy_bone_musketeer", 2, 3), M("enemy_bone_hound", 1, 2)),
                P("The bosun's dead", HoldFloors.DeadLast, HoldFloors.DeadLast, 0.6f, M("enemy_drowned_bosun", 1, 1), M("enemy_plague_sailor", 1, 1), M("enemy_bone_hound", 2, 2)),
            };
            var chest = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/Loot_HoldChest.asset");
            var lockedChest = AssetDatabase.LoadAssetAtPath<LootTable>(LootDir + "/Loot_HoldLockedChest.asset");
            var key = Item("item_ships_key", false);
            FloorSettings F(int pmin, int pmax, int cmin = 2, int cmax = 3) => new FloorSettings { packsMin = pmin, packsMax = pmax, chestsMin = cmin, chestsMax = cmax, chestLoot = chest,
                lockedChance = 1f, lockedChestLoot = lockedChest, chestKey = key,
                trapChance = 0.18f, trapEnemy = Def(l, "enemy_wailing_shade"), trapCount = 3 };
            // one entry per hold floor: the three decks, the hall, the Silent decks (ghosts only, no packs), the Still Hall,
            // the Dead Men's decks, the Captain's Hall and the chapel (the handmade floors ignore theirs)
            c.floors = new FloorSettings[HoldFloors.Count];
            for (int f = 1; f <= HoldFloors.Count; f++)
                c.floors[f - 1] = f <= 3 ? F(4 + f, 5 + f)
                    : HoldFloors.Of(f) == HoldFloors.Kind.Silent ? F(0, 0, 1, 2)
                    : HoldFloors.Of(f) == HoldFloors.Kind.Dead ? F(7, 9, 2, 3)
                    : F(0, 0, 0, 0);
            EditorUtility.SetDirty(c);
            return c;
        }

        static void Content(List<EnemyDefinition> l, ItemDefinition tea, DungeonConfig cfg)
        {
            string p = "Assets/_Game/Art/Resources/Chapter4Content.asset";
            var c = AssetDatabase.LoadAssetAtPath<Chapter4Content>(p);
            if (c == null) { c = ScriptableObject.CreateInstance<Chapter4Content>(); AssetDatabase.CreateAsset(c, p); }
            c.enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemy.prefab").GetComponent<EnemyAI>();
            c.phantom = Def(l, "enemy_phantom");
            c.shadow = Def(l, "enemy_shadow");
            c.risen = Def(l, "enemy_plank_corpse");
            c.captain = Def(l, "enemy_captain_lich");
            var hold = new List<EnemyDefinition>();
            foreach (var d in l) if (d.spook != SpookKind.Phantom && d.spook != SpookKind.Shadow && d.id != "enemy_captain_lich") hold.Add(d);
            c.hold = hold.ToArray();
            c.saltTea = tea;
            c.holdConfig = cfg;
            EditorUtility.SetDirty(c);
        }

        // ---------------- the sanity full-screen pass ----------------

        static void InstallSanityPass()
        {
            string mp = "Assets/_Game/Materials/SanityScreen.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            var shader = Shader.Find("Ashvale/SanityScreen");
            if (shader == null) { Debug.LogError("[Hold] Ashvale/SanityScreen shader missing"); return; }
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, mp); }
            else mat.shader = shader;
            EditorUtility.SetDirty(mat);
            foreach (var rp in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rp);
                if (data == null) continue;
                FullScreenPassRendererFeature f = null;
                foreach (var rf in data.rendererFeatures) if (rf is FullScreenPassRendererFeature fs && rf.name == "Sanity Screen") f = fs;
                if (f == null)
                {
                    f = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                    f.name = "Sanity Screen";
                    AssetDatabase.AddObjectToAsset(f, data);
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long localId);
                    var so = new SerializedObject(data);
                    var feats = so.FindProperty("m_RendererFeatures");
                    var map = so.FindProperty("m_RendererFeatureMap");
                    feats.arraySize++; feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = f;
                    map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                f.passMaterial = mat;
                f.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
                f.requirements = ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth;
                f.fetchColorBuffer = true;
                f.SetActive(true);
                EditorUtility.SetDirty(f);
                EditorUtility.SetDirty(data);
            }
        }

        // ---------------- scenes ----------------

        static void Scene(DungeonConfig cfg, ShipHoldLook look)
        {
            string src = ScenesDir + "/Chapter1 Ashvale/Dungeon.unity", dst = ScenesDir + "/Chapter4 Galleon/" + GameSession.HoldScene + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(dst) != null) AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(src, dst);
            var scene = BuilderUtil.OpenScene(dst);
            var dm = Object.FindAnyObjectByType<DungeonManager>();
            cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>(CfgPath);
            look = AssetDatabase.LoadAssetAtPath<ShipHoldLook>("Assets/_Game/Data/Dungeon/ShipHoldLook.asset");
            var so = new SerializedObject(dm);
            so.FindProperty("config").objectReferenceValue = cfg;
            so.FindProperty("startFloor").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            dm.dungeonId = "hold"; dm.regionName = "The Hold Below"; dm.floorCount = HoldFloors.Count;   // three decks, the Chained Hall, and the three stairs below it
            dm.exitScene = GameSession.GhostShipScene; dm.exitArrival = GameSession.ArriveFromHold;
            dm.finalBoss = null; dm.miniBoss = null; dm.ambientTemperature = 0f; dm.leverDoors = false;
            dm.trapStyle = DungeonManager.TrapStyle.Ship; dm.expeditionQuest = ""; dm.styleDecor = new GameObject[0]; dm.puddleMaterial = null;
            dm.styleLight = new Color(1f, 0.62f, 0.32f);
            dm.holdLook = look;
            EditorUtility.SetDirty(dm);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == dst)) scenes.Add(new EditorBuildSettingsScene(dst, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void Tests()
        {
            Test("Chapter4Test_Hold", false);
            Test("Chapter4Test_Sanity", true);
        }

        static void Test(string name, bool panel)
        {
            var scene = BuilderUtil.NewEmptyScene();
            var go = new GameObject("Chapter IV Test Starter");
            var st = go.AddComponent<Chapter4TestStarter>(); st.campUp = true; st.hour = 10f; st.hold = true; st.sanityPanel = panel;
            var camGo = new GameObject("Placeholder Camera");
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            EditorSceneManager.SaveScene(scene, TestDir + "/" + name + ".unity");
        }
    }
}
