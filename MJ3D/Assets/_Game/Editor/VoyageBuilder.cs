using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Coast;
using Ashvale.Dialogue;
using Ashvale.Economy;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.Voyage;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Builds the crossing (Chapter III's last part): the Voyage scene (open sea, the moving water, lights), the ship's
    /// crew as voyage NPCs with their own talk and side jobs, the jobs' items and quests, the four quests of the
    /// fourth night, and the test scenes (Scenes/Tests/VoyageTest_*.unity) that start you aboard as a strong hero.
    /// </summary>
    public static class VoyageBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter3 Saltreach/Voyage.unity";
        const string TestDir = "Assets/_Game/Scenes/Tests";
        const string ItemDir = "Assets/_Game/Data/Items", QuestDir = "Assets/_Game/Data/Quests", NpcDir = "Assets/_Game/Data/Npcs", DlgDir = "Assets/_Game/Data/Dialogues";
        const string IconDir = "Assets/_Game/Art/Resources/Icons";
        public const string GalleyShop = "shop_voy_galley", BosunShop = "shop_voy_bosun";

        [MenuItem("Ashvale/Build Voyage (data + scene + tests)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Voyage] stop play mode first"); return; }
            var crew = BuildData();
            BuildScene(crew);
            BuildTests();
            BuildAnglerVisual();
            AssetDatabase.SaveAssets();
        }

        // ================================================================= the Moonbound's body

        const string AnglerFbx = "Assets/Models/Anglerfish/Anglerfish.fbx";
        const string AnglerPrefab = "Assets/_Game/Prefabs/Resources/Visuals/AnglerVisual.prefab";

        /// <summary>The fishman rig (OrcVisual) wearing the Anglerfish parts: each part hangs off the bone it moves with
        /// (head pieces off the head, arms and their fins off the arms, and so on). The parts were modelled in the
        /// rig's own space, so attaching them in the rest pose puts every one in place. The stock head is hidden.</summary>
        [MenuItem("Ashvale/Build Anglerfish Visual")]
        public static void BuildAnglerVisual()
        {
            var orc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/OrcVisual.prefab");
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(AnglerFbx);
            if (orc == null || fbx == null) { Debug.LogWarning("[Voyage] OrcVisual or Anglerfish.fbx missing"); return; }
            var mats = AnglerMaterials();
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(orc);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "AnglerVisual";
            inst.transform.position = Vector3.zero; inst.transform.rotation = Quaternion.identity; inst.transform.localScale = Vector3.one;
            var bones = new Dictionary<string, Transform>();
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            var parts = (GameObject)Object.Instantiate(fbx);
            parts.transform.SetParent(inst.transform, false);
            var list = new List<Transform>();
            foreach (Transform c in parts.transform) list.Add(c);
            foreach (var p in list)
            {
                string n = p.name;
                string bone = n.StartsWith("AF_Arm") || n.StartsWith("AF_Fin") ? (n.EndsWith("L") ? "arm-left" : "arm-right")
                    : n.StartsWith("AF_Leg") ? (n.EndsWith("L") ? "leg-left" : "leg-right")
                    : n == "AF_Torso" || n.StartsWith("AF_Dorsal") ? "torso" : "head";
                if (!bones.TryGetValue(bone, out var b)) b = inst.transform;
                p.SetParent(b, true);
                var r = p.GetComponent<Renderer>();
                if (r != null)
                {
                    var sm = r.sharedMaterials;
                    for (int i = 0; i < sm.Length; i++) if (sm[i] != null && mats.TryGetValue(sm[i].name.Replace(" (Instance)", ""), out var m)) sm[i] = m;
                    r.sharedMaterials = sm;
                    r.shadowCastingMode = n.StartsWith("AF_Eye") || n == "AF_LureBulb" ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                }
            }
            Object.DestroyImmediate(parts);
            if (bones.TryGetValue("head-mesh", out var hm)) { var r = hm.GetComponent<Renderer>(); if (r != null) r.enabled = false; }
            if (bones.TryGetValue("Sword", out var sw)) sw.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(inst, AnglerPrefab);
            Object.DestroyImmediate(inst);
            Debug.Log("[Voyage] built " + AnglerPrefab);
        }

        static Dictionary<string, Material> AnglerMaterials()
        {
            const string dir = "Assets/Models/Anglerfish/Materials";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Models/Anglerfish", "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var d = new Dictionary<string, Material>();
            void Make(string name, Color c, float smooth, Color emit)
            {
                string path = dir + "/" + name + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
                if (emit.maxColorComponent > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
                else m.DisableKeyword("_EMISSION");
                EditorUtility.SetDirty(m);
                d[name] = m;
            }
            Make("AF_Skin", new Color(0.12f, 0.22f, 0.3f), 0.62f, Color.black);
            Make("AF_Belly", new Color(0.36f, 0.45f, 0.5f), 0.5f, Color.black);
            Make("AF_Mouth", new Color(0.3f, 0.03f, 0.07f), 0.4f, new Color(0.12f, 0.0f, 0.02f));
            Make("AF_Teeth", new Color(0.92f, 0.93f, 0.86f), 0.7f, new Color(0.08f, 0.1f, 0.1f));
            Make("AF_Glow", new Color(0.7f, 1f, 1f), 0.8f, new Color(0.6f, 1.9f, 2.4f));
            Make("AF_Fin", new Color(0.14f, 0.32f, 0.42f), 0.55f, Color.black);
            return d;
        }

        // ================================================================= data

        static readonly List<Object> items = new List<Object>(), quests = new List<Object>();

        public static NpcDefinition[] BuildData()
        {
            items.Clear(); quests.Clear();
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

            ItemDefinition I(string id, string name, ItemCategory cat, string desc, int value, float weight, Color c)
            {
                string p = ItemDir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, p); }
                d.id = id; d.displayName = name; d.category = cat; d.description = desc; d.value = value; d.weight = weight; d.iconColor = c; d.maxStack = 1;
                d.shortLabel = name.Substring(0, 2).ToUpperInvariant();
                d.slot = EquipSlot.None;
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconDir + "/" + id + ".png");
                EditorUtility.SetDirty(d);
                items.Add(d); return d;
            }
            I(VoyageQuests.Onions, "Sack of Onions", ItemCategory.Quest, "A sack of onions from the hatchway. Old Pim swears it wasn't there.", 0, 2f, new Color(0.7f, 0.55f, 0.3f));
            I(VoyageQuests.CharmItem, "Jory's Charm", ItemCategory.Quest, "A little whale carved from bone on a leather thong, still warm from Jory's pocket. For Nell.", 0, 0.1f, new Color(0.9f, 0.88f, 0.8f));
            I(VoyageQuests.SpyglassItem, "Brass Spyglass", ItemCategory.Quest, "The bosun's spyglass, dented and well loved. The mate wants it back where it belongs.", 0, 0.6f, new Color(0.85f, 0.65f, 0.25f));
            I(VoyageQuests.ChartCase, "Chart Case", ItemCategory.Quest, "A long leather tube, freshly varnished. The captain's charts are inside — don't open it on deck.", 0, 0.8f, new Color(0.45f, 0.3f, 0.2f));
            I(UI.WorldMap.ItemId, "Captain Holt's Chart", ItemCategory.Quest,
              "A copy of the captain's chart of the known world: the old kingdom, the Sunscar, the coast and the Pale Sea, with the Kittiwake's course to Port Vell. Left-click it (or press Tab) to look.", 0, 0.2f, new Color(0.85f, 0.78f, 0.6f));

            QuestDefinition Q(string id, string title, bool main, string giver, string desc, string hint, int xp, params QuestObjective[] obj)
            {
                string p = QuestDir + "/" + id + ".asset";
                var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(p);
                if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, p); }
                q.id = id; q.title = title; q.main = main; q.giver = giver; q.description = desc; q.turnInHint = hint;
                q.requires = null; q.requiresFlag = null; q.objectives = obj; q.endsChapter = false;
                q.reward = new QuestReward { gold = 0, xp = xp, rankPoints = 0, item = null, itemCount = 1 };
                EditorUtility.SetDirty(q);
                quests.Add(q); return q;
            }
            QuestObjective O(ObjectiveKind k, string key, int n, string text) => new QuestObjective { kind = k, key = key, count = n, text = text };

            // ---- side jobs aboard: no gold, no experience — food, water and potions
            Q(VoyageQuests.Galley, "Galley Hands", false, "Old Pim",
              "Old Pim has lost a sack of onions somewhere between the hold and his galley, and he won't cook without them. It's probably in the main hatchway.",
              "Bring the onions to Old Pim in the forward cabin.", 0,
              O(ObjectiveKind.Collect, VoyageQuests.Onions, 1, "Find the sack of onions (the main hatch?)"));
            Q(VoyageQuests.Charm, "A Charm for Nell", false, "Jory",
              "Jory carved a little bone whale for Nell, the ship's girl — and hasn't the nerve to give it to her himself.",
              "Tell Jory she took it.", 0,
              O(ObjectiveKind.Flag, VoyageQuests.CharmGiven, 1, "Give Jory's charm to Nell"));
            Q(VoyageQuests.Spyglass, "The Bosun's Spyglass", false, "Edda Strand",
              "The first mate wants the bosun's spyglass back in its rack. The last anyone saw of it, someone was watching the horizon up on the forecastle.",
              "Bring it to Edda Strand.", 0,
              O(ObjectiveKind.Collect, VoyageQuests.SpyglassItem, 1, "Find the spyglass (up by the bell?)"));
            Q(VoyageQuests.Chart, "The Captain's Chart", false, "Captain Maren Holt",
              "The captain will show you where you are — on her chart, which the bosun has had below to varnish the case. Fetch it from him.",
              "Bring the chart case to the captain at the helm.", 0,
              O(ObjectiveKind.Flag, VoyageQuests.ChartFetched, 1, "Ask Bosun Kell for the chart case"),
              O(ObjectiveKind.Collect, VoyageQuests.ChartCase, 1, "Bring it to the captain"));
            // ---- the fourth night (experience only, like all of Chapter III)
            Q(VoyageQuests.Boarders, "Repel Boarders", true, "Captain Maren Holt",
              "Under the full moon a dead galleon came out of the fog and grappled alongside. Its crew are coming across the plank. Hold the deck.",
              "The last of them are over the side.", 2400,
              O(ObjectiveKind.Flag, VoyageQuests.Wave1, 1, "Throw back the first rush"),
              O(ObjectiveKind.Flag, VoyageQuests.Wave2, 1, "Throw back the second"),
              O(ObjectiveKind.Flag, VoyageQuests.Wave3, 1, "Throw back the frenzied ones"));
            Q(VoyageQuests.Moonbound, "The Moonbound", true, "Yourself",
              "Their champion leapt across from the galleon: a head taller than the rest and glowing like the moon. Bring him down.",
              "He's on his knees.", 3600,
              O(ObjectiveKind.Flag, VoyageQuests.BossDown, 1, "Defeat the Moonbound"));
            Q(VoyageQuests.HoldShip, "Hold On", true, "Yourself",
              "Something enormous has the Kittiwake from below. Its arms are tearing her apart. Stay alive — and keep the crew alive while you can.",
              "Nothing holds her now.", 0,
              O(ObjectiveKind.Flag, VoyageQuests.HeldOn, 1, "Survive the kraken's attack (one minute)"));
            Q(VoyageQuests.Abandon, "Abandon Ship", true, "Yourself",
              "The Kittiwake is going down. The only thing still afloat is the ghost galleon — across the plank.",
              "Across.", 0,
              O(ObjectiveKind.Flag, VoyageQuests.Escaped, 1, "Cross the plank to the ghost ship"));

            var crew = BuildCrew();

            // ---- two of the crew trade, any time (in the fight too: talking to them opens the trade at once)
            var shops = new List<Object>();
            if (db != null)
            {
                ShopDefinition Shop(string id, string name, string keeper, string greet, ItemCategory[] buys, bool repairs, params (string item, int min, int max)[] stock)
                {
                    string p = "Assets/_Game/Data/Shops/" + id + ".asset";
                    var sh = AssetDatabase.LoadAssetAtPath<ShopDefinition>(p);
                    if (sh == null) { sh = ScriptableObject.CreateInstance<ShopDefinition>(); AssetDatabase.CreateAsset(sh, p); }
                    var st = new List<StockEntry>();
                    foreach (var e in stock) { var it = db.FindItem(e.item); if (it != null) st.Add(new StockEntry { item = it, min = e.min, max = e.max, chance = 1f, always = true }); }
                    sh.id = id; sh.shopName = name; sh.keeper = keeper; sh.greeting = greet; sh.buys = buys; sh.stock = st.ToArray(); sh.refreshDays = 1; sh.repairs = repairs;
                    EditorUtility.SetDirty(sh); shops.Add(sh); return sh;
                }
                Shop(GalleyShop, "Old Pim's Galley Stores", "Old Pim", "Biscuit, fish, a skin of water — and don't tell the captain I'm selling her stores.",
                     new[] { ItemCategory.Consumable }, false,
                     ("item_waterskin", 4, 8), ("item_ship_biscuit", 4, 8), ("item_salted_fish", 3, 6), ("item_bread", 3, 6), ("item_stamina_tonic", 2, 4));
                Shop(BosunShop, "Bosun Kell's Locker", "Bosun Kell", "Steel, salves and lamp-glass. I'll mend your kit too, if the edge is worth saving.",
                     new[] { ItemCategory.Weapon, ItemCategory.Armor, ItemCategory.Consumable, ItemCategory.Misc }, true,
                     ("item_minor_health_potion", 3, 6), ("item_minor_mana_potion", 3, 6), ("item_regen_draught", 1, 3), ("item_sailors_cutlass", 1, 1),
                     ("item_boathook", 1, 1), ("item_harpoon", 1, 1), ("item_storm_lantern", 1, 1), ("item_torch", 2, 4));
                foreach (var n in crew)
                {
                    if (n.id == "npc_voy_pim") n.runsService = GalleyShop;
                    if (n.id == "npc_voy_bosun") n.runsService = BosunShop;
                    EditorUtility.SetDirty(n);
                }
            }

            if (db != null)
            {
                var so = new SerializedObject(db);
                Append(so.FindProperty("items"), items);
                Append(so.FindProperty("quests"), quests);
                Append(so.FindProperty("shops"), shops);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(db);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Voyage] data: " + items.Count + " items, " + quests.Count + " quests, " + crew.Length + " crew.");
            return crew;
        }

        static void Append(SerializedProperty arr, List<Object> add)
        {
            var have = new HashSet<Object>();
            for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var it in add)
            {
                if (it == null || have.Contains(it)) continue;
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = it;
            }
        }

        // ---------------- the crew aboard: their own talk ----------------

        static DialogueGraph Graph(string id, DialogueNode[] nodes)
        {
            string p = DlgDir + "/" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(p);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, p); }
            g.id = id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }
        static DialogueChoice C(string text, string next, DialogueCondition[] cond = null, params DialogueEffect[] fx) => new DialogueChoice { text = text, next = next, conditions = cond, effects = fx };
        static DialogueEffect Set(string flag) => new DialogueEffect { kind = EffectKind.SetFlag, key = flag, value = 1 };
        static DialogueEffect Give(string item, int n = 1) => new DialogueEffect { kind = EffectKind.GiveItem, key = item, value = n };
        static DialogueEffect Take(string item, int n = 1) => new DialogueEffect { kind = EffectKind.TakeItem, key = item, value = n };
        static DialogueEffect StartQ(string q) => new DialogueEffect { kind = EffectKind.StartQuest, key = q };
        static DialogueEffect DoneQ(string q) => new DialogueEffect { kind = EffectKind.CompleteQuest, key = q };
        static DialogueCondition[] State(string q, QuestState s) => new[] { new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)s } };
        static DialogueCondition[] Has(string item) => new[] { new DialogueCondition { kind = ConditionKind.HasItem, key = item, value = 1 } };
        static DialogueCondition[] Flag(string f) => new[] { new DialogueCondition { kind = ConditionKind.FlagSet, key = f } };
        static DialogueCondition[] NoFlag(string f) => new[] { new DialogueCondition { kind = ConditionKind.FlagNotSet, key = f } };
        static readonly DialogueChoice Bye = new DialogueChoice { text = "Back to it.", next = "" };

        static NpcDefinition[] BuildCrew()
        {
            string full = "ch3_voy_fullmoon_talk";
            // ---- the captain: the course, the chart
            var captain = Graph("dlg_voy_captain", new[]
            {
                new DialogueNode { id = "chart_done", entry = true, entryConditions = State(VoyageQuests.Chart, QuestState.Complete),
                    line = "My chart case — good. Here: I had Nell copy it out for you, it's the least I can do. That's where we are, and that's where we're going. The rest of the world is somebody else's problem.",
                    choices = new[] { C("Thank you, Captain.", "", null, DoneQ(VoyageQuests.Chart), Take(VoyageQuests.ChartCase), Give(UI.WorldMap.ItemId), Give("item_waterskin", 2), Give("item_bread", 2)) } },
                new DialogueNode { id = "hello", entry = true,
                    line = "A fair wind and an empty sea. That's how I like her. Five days to Port Vell, if nothing comes up out of it to say otherwise.",
                    choices = new[]
                    {
                        C("Where are we, exactly?", "where", State(VoyageQuests.Chart, QuestState.Unavailable)),
                        C("How far now?", "far"),
                        C("The crew keep talking about the full moon.", "moon"),
                        C("Is it dangerous out here?", "danger"),
                        Bye,
                    } },
                new DialogueNode { id = "where",
                    line = "Halfway between nowhere and Port Vell. If you want to see it properly, I've a chart — Kell has the case below, he's re-varnishing it. Fetch it up to me and I'll show you. Better: I'll give you a copy.",
                    choices = new[] { C("I'll fetch it.", "", null, StartQ(VoyageQuests.Chart)), Bye } },
                new DialogueNode { id = "far",
                    line = "Count the days on your fingers: five from Saltreach to Port Vell. Port Vell's a proper town — walls, a harbour master, an inn with real beds. You'll like it. Everyone does, for a week.",
                    choices = new[] { Bye } },
                new DialogueNode { id = "moon", onEnter = new[] { Set(full) },
                    line = "Sailors' talk. No ship that sailed from Saltreach on a full moon ever came home — so they say. Well, we sailed on a quarter moon. By the fourth night she'll be full, I'll grant you. We'll be well out by then.",
                    choices = new[] { C("And if they're right?", "right"), Bye } },
                new DialogueNode { id = "right",
                    line = "Then we'll have a story to tell in Port Vell, won't we. She's a big ship and they're a good crew. Nothing out here is bigger than the Kittiwake.",
                    choices = new[] { Bye } },
                new DialogueNode { id = "danger",
                    line = "The Pale Sea's deep. Old charts put monsters in the empty bits — that's mapmakers' fun. In twenty years I've seen whales, a waterspout, and a lot of fog. Fog's the worst of it.",
                    choices = new[] { Bye } },
            });
            // ---- the mate: the spyglass
            var mate = Graph("dlg_voy_mate", new[]
            {
                new DialogueNode { id = "glass_done", entry = true, entryConditions = State(VoyageQuests.Spyglass, QuestState.Complete),
                    line = "There it is. Up by the bell, I'll wager — Kell watching for land that isn't there. Here, take these. My mother swore by them, and she sailed till she was eighty.",
                    choices = new[] { C("Thanks.", "", null, DoneQ(VoyageQuests.Spyglass), Take(VoyageQuests.SpyglassItem), Give("item_minor_mana_potion", 2), Give("item_ship_biscuit", 2), Give("item_waterskin", 2)) } },
                new DialogueNode { id = "hello", entry = true,
                    line = "Mind the lines. Don't whistle on deck. And if you're bored, the bosun's lost his spyglass again — find it and I'll make it worth your while.",
                    choices = new[]
                    {
                        C("I'll look for the spyglass.", "", State(VoyageQuests.Spyglass, QuestState.Unavailable), StartQ(VoyageQuests.Spyglass)),
                        C("Why no whistling?", "whistle"),
                        C("What's in these waters?", "waters"),
                        Bye,
                    } },
                new DialogueNode { id = "whistle",
                    line = "Whistle on deck and you whistle up a wind. Whistle at night and you whistle up something else. I don't make the rules. The sea does.",
                    choices = new[] { Bye } },
                new DialogueNode { id = "waters",
                    line = "Sharks. Whales. Weed you could walk on. And further out — things that never come up in daylight. My grandfather saw an arm come out of the water once, longer than a mast. He was drunk. Mostly.",
                    choices = new[] { Bye } },
            });
            // ---- the bosun: the chart case
            var bosun = Graph("dlg_voy_bosun", new[]
            {
                new DialogueNode { id = "case", entry = true, entryConditions = Combine(State(VoyageQuests.Chart, QuestState.Active), NoFlag(VoyageQuests.ChartFetched)),
                    line = "The captain's case? Aye, it's dry now. Here — and don't let the spray get at it, it's three coats of varnish.",
                    choices = new[] { C("I'll be careful.", "", null, Set(VoyageQuests.ChartFetched), Give(VoyageQuests.ChartCase)) } },
                new DialogueNode { id = "hello", entry = true,
                    line = "Bosun Kell. I keep her rigging, her hull and her crew in order. Two of the three behave.",
                    choices = new[] { C("Seen anything out there?", "seen"), Bye } },
                new DialogueNode { id = "seen",
                    line = "Water. And last night... a light, way out on the water, green, low down. Gone when I looked again. I've lost my spyglass, else I'd have had a proper look.",
                    choices = new[] { Bye } },
            });
            // ---- Jory: the charm
            var jory = Graph("dlg_voy_jory", new[]
            {
                new DialogueNode { id = "charm_done", entry = true, entryConditions = State(VoyageQuests.Charm, QuestState.Complete),
                    line = "She took it? She — she said what? ...Never mind. Here, these are yours. I nicked them from the medicine chest. Don't tell the mate.",
                    choices = new[] { C("Your secret's safe.", "", null, DoneQ(VoyageQuests.Charm), Give("item_minor_health_potion", 2), Give("item_salted_fish", 2), Give("item_waterskin", 2)) } },
                new DialogueNode { id = "waiting", entry = true, entryConditions = State(VoyageQuests.Charm, QuestState.Active),
                    line = "Have you given it to her yet? Don't say it's from me. No — do say. No. Just give it to her.",
                    choices = new[] { Bye } },
                new DialogueNode { id = "hello", entry = true,
                    line = "You're the one from the dead town. Was it — was it horrible? Don't tell me. Hey... could you do me a favour?",
                    choices = new[]
                    {
                        C("What favour?", "favour", State(VoyageQuests.Charm, QuestState.Unavailable)),
                        C("Anything strange out here?", "strange"),
                        Bye,
                    } },
                new DialogueNode { id = "favour",
                    line = "I carved this. A whale. For Nell. She's — she's the ship's girl, she's always up the rigging. Give it to her? I can't. My mouth goes all wrong.",
                    choices = new[] { C("I'll take it to her.", "", null, StartQ(VoyageQuests.Charm), Give(VoyageQuests.CharmItem)), Bye } },
                new DialogueNode { id = "strange",
                    line = "Every night I count the days to the full moon. Four. The fourth night. They say nothing that sails from Saltreach on a full moon comes back... but we didn't sail on one. Right? Right.",
                    choices = new[] { Bye } },
            });
            // ---- Nell: receives the charm
            var nell = Graph("dlg_voy_nell", new[]
            {
                new DialogueNode { id = "charm", entry = true, entryConditions = Has(VoyageQuests.CharmItem),
                    line = "For me? From Jory? ...A whale. He carved it himself, look at the little eye. Tell him — tell him I'll wear it. And tell him to come and say it himself next time.",
                    choices = new[] { C("I'll tell him.", "", null, Take(VoyageQuests.CharmItem), Set(VoyageQuests.CharmGiven)) } },
                new DialogueNode { id = "hello", entry = true,
                    line = "Nell. Ship's girl. I've been up every mast on her. From the top you can see the curve of the world — honest!",
                    choices = new[] { C("Seen anything from up there?", "seen"), Bye } },
                new DialogueNode { id = "seen",
                    line = "Birds, mostly. They've been following us since Saltreach. Gulls don't do that, the bosun says. Not this far out.",
                    choices = new[] { Bye } },
            });
            // ---- Old Pim: the onions
            var pim = Graph("dlg_voy_pim", new[]
            {
                new DialogueNode { id = "onions_done", entry = true, entryConditions = State(VoyageQuests.Galley, QuestState.Complete),
                    line = "My onions! In the hatchway? I'll have words with somebody. Here — stew, hot, and a flask of the good water. No fish in it. Never fish.",
                    choices = new[] { C("Smells wonderful.", "", null, DoneQ(VoyageQuests.Galley), Take(VoyageQuests.Onions), Give("item_salted_fish", 3), Give("item_waterskin", 2)) } },
                new DialogueNode { id = "hello", entry = true,
                    line = "Out of my galley unless you're bringing something. ...You're not bringing something. Well — you could. Some lump's moved my sack of onions and I can't make a decent stew without.",
                    choices = new[]
                    {
                        C("I'll find your onions.", "", State(VoyageQuests.Galley, QuestState.Unavailable), StartQ(VoyageQuests.Galley)),
                        C("Why no fish?", "fish"),
                        Bye,
                    } },
                new DialogueNode { id = "fish",
                    line = "Because I've seen what comes up out of these waters on a full moon, that's why. Forty years at sea. Salt pork never looked at me funny.",
                    choices = new[] { Bye } },
            });
            // ---- everyone else: a word or two
            var deckhand = Graph("dlg_voy_deckhand", new[]
            {
                new DialogueNode { id = "hello", entry = true,
                    line = "Easy crossing, this. Big ship, good crew, fat wind. Two more days and it's Port Vell and a bath. Unless the moon has something to say about it — ha. Ha.",
                    choices = new[] { C("You don't sound sure.", "sure"), Bye } },
                new DialogueNode { id = "sure",
                    line = "Sea monsters, they tell the new hands. Arms longer than the ship. It's a story to keep you off the rail at night. ...Keep off the rail at night, though.",
                    choices = new[] { Bye } },
            });

            var list = new List<NpcDefinition>();
            NpcDefinition Crew(string id, string coastId, DialogueGraph dlg)
            {
                var src = AssetDatabase.LoadAssetAtPath<NpcDefinition>(NpcDir + "/" + coastId + ".asset");
                string path = NpcDir + "/" + id + ".asset";
                var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
                if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
                if (src != null) { n.displayName = src.displayName; n.title = src.title; n.personality = src.personality; n.bodyColor = src.bodyColor; n.height = src.height; }
                n.id = id; n.dialogue = dlg; n.runsService = "";
                n.schedule = new[] { new ScheduleEntry { startHour = 0f, spot = "", activity = "at sea" } };
                n.appearsWithFlag = ""; n.goneWithFlag = "";
                EditorUtility.SetDirty(n);
                list.Add(n); return n;
            }
            Crew("npc_voy_captain", "npc_crew_captain", captain);
            Crew("npc_voy_mate", "npc_crew_mate", mate);
            Crew("npc_voy_bosun", "npc_crew_bosun", bosun);
            Crew("npc_voy_jory", "npc_crew_jory", jory);
            Crew("npc_voy_tamsin", "npc_crew_tamsin", deckhand);
            Crew("npc_voy_wick", "npc_crew_wick", deckhand);
            Crew("npc_voy_hal", "npc_crew_hal", deckhand);
            Crew("npc_voy_bram", "npc_crew_bram", deckhand);
            Crew("npc_voy_pim", "npc_crew_pim", pim);
            Crew("npc_voy_nell", "npc_crew_nell", nell);
            return list.ToArray();
        }

        static DialogueCondition[] Combine(params DialogueCondition[][] parts)
        {
            var l = new List<DialogueCondition>();
            foreach (var p in parts) l.AddRange(p);
            return l.ToArray();
        }

        // ================================================================= the scene

        public static void BuildScene(NpcDefinition[] crew)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.54f, 0.6f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = -30f;
            dso.FindProperty("pitchBlackNights").boolValue = true;
            dso.FindProperty("dayIntensity").floatValue = 1.5f;
            dso.FindProperty("noonColor").colorValue = new Color(1f, 0.97f, 0.9f);
            dso.FindProperty("lowSunColor").colorValue = new Color(1f, 0.6f, 0.42f);
            dso.FindProperty("moonColor").colorValue = new Color(0.45f, 0.55f, 0.85f);
            dso.FindProperty("moonIntensity").floatValue = 0.05f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.52f, 0.57f, 0.64f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.015f, 0.02f, 0.035f);
            dso.FindProperty("skyDay").colorValue = new Color(0.6f, 0.75f, 0.88f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.8f, 0.55f, 0.45f);
            dso.FindProperty("skyNight").colorValue = new Color(0.01f, 0.014f, 0.03f);
            dso.FindProperty("fogStart").floatValue = 60f;
            dso.FindProperty("fogEnd").floatValue = 260f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            // the open sea, all the way to the fog
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.position = new Vector3(0f, VoyageMap.SeaLevel, 0f);
            sea.transform.localScale = new Vector3(120f, 1f, 120f);
            sea.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Coast/Sea.mat");
            sea.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var ss = sea.AddComponent<SeaSurface>(); ss.metresPerQuad = 6f;

            var mgr = new GameObject("Voyage Manager");
            var vm = mgr.AddComponent<VoyageManager>();
            vm.shipModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/RescueShip/RescueShip.fbx");
            vm.ghostModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/GhostShip/GhostShip.fbx");
            vm.crew = crew;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab"))
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (go != null && go.GetComponent<EnemyAI>() != null) { vm.enemyPrefab = go.GetComponent<EnemyAI>(); break; }
            }
            vm.fishman = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/Fishman.asset");
            vm.deepFishman = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/DeepFishman.asset");

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Voyage] scene built: " + ScenePath);
        }

        // ================================================================= test scenes

        public static void BuildTests()
        {
            Test("VoyageTest_Day1", VoyageTestStarter.Begin.FirstMorning);
            Test("VoyageTest_Attack", VoyageTestStarter.Begin.AttackEvening);
            Test("VoyageTest_Boss", VoyageTestStarter.Begin.Boss);
            Test("VoyageTest_Kraken", VoyageTestStarter.Begin.Kraken);
        }

        static void Test(string name, VoyageTestStarter.Begin begin)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Voyage Test Starter");
            go.AddComponent<VoyageTestStarter>().start = begin;
            var camGo = new GameObject("Placeholder Camera");
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            EditorSceneManager.SaveScene(scene, TestDir + "/" + name + ".unity");
        }
    }
}
