using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.Items;
using Ashvale.Pit;
using Ashvale.Skills;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VI's scene (build plan step B): Scenes/Chapter6 Pit/Pit.unity — a dim light and the "Pit" root with its
    /// <see cref="PitManager"/> and a runtime NavMesh surface; every floor is built at runtime. Stand-in materials in
    /// Materials/Pit (the Blender kit replaces them in step G). Menu "Ashvale/Build Chapter VI Pit (scene)"; press Play in
    /// the scene for a throwaway test game on floor 1.
    /// </summary>
    public static class PitBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Chapter6 Pit/Pit.unity";
        const string MatDir = "Assets/_Game/Materials/Pit";

        /// <summary>Nyx and the 20 prisoner types (Blender exports in Art/Chapter5/V_*.fbx) as Resources/Visuals/V5_* prefabs.</summary>
        [MenuItem("Ashvale/Build Chapter VI people (Nyx, prisoners)")]
        public static void BuildPeople()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            VellmarkVisualsBuilder.BuildSome(VellmarkVisualsBuilder.Chapter6);
        }

        [MenuItem("Ashvale/Build Chapter VI Pit (scene)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Pit");
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Chapter6 Pit")) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter6 Pit");
            var stone = Mat("Pit Stone", new Color(0.33f, 0.32f, 0.31f), 0.15f);
            var rim = Mat("Pit Rim", new Color(0.13f, 0.12f, 0.12f), 0.35f);
            var scratch = Mat("Pit Scratch", new Color(0.66f, 0.63f, 0.58f), 0.1f);
            var lamp = BuilderUtil.SetEmission(Mat("Pit Lamp", new Color(1f, 0.75f, 0.45f), 0.4f), new Color(1.6f, 1.1f, 0.6f));
            var figure = Mat("Pit Figure", Color.white, 0.1f);
            var slab = Mat("Pit Platform Stone", new Color(0.42f, 0.39f, 0.35f), 0.2f);
            var chain = Mat("Pit Chain", new Color(0.22f, 0.2f, 0.19f), 0.5f);
            chain.SetFloat("_Metallic", 0.7f);
            MakeWeapons();
            MakePoisonIcon();
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 0.12f; sun.color = new Color(0.6f, 0.68f, 0.8f);
            sun.transform.rotation = Quaternion.Euler(70f, 30f, 0f);

            // made (or loaded) only now: opening the new scene unloads assets nothing in it refers to yet
            var prisoner = Enemy("pit_prisoner", "Prisoner", 45f, 5f, 3.3f, 7f, 10);
            var killer = Enemy("pit_killer", "Killer", 60f, 8f, 3.6f, 9f, 16);
            MakeSpells();
            MakeRags();
            var guard = Enemy("pit_guard", "Guard", 140f, 14f, 3.8f, 14f, 30);
            var cook = Enemy("pit_cook", "Cook", 60f, 7f, 3.4f, 10f, 12);
            guard.relentless = true; guard.leashRange = 40f; cook.relentless = true; cook.leashRange = 40f;
            var centipede = Creature("pit_centipede", "Cave Centipede", 30f, 7f, 3.6f, 7f, 8, CreatureKind.Centipede, "Centipede", new Color(0.55f, 0.3f, 0.18f));
            var bat = Creature("pit_bat", "Pit Bat", 14f, 4f, 5f, 9f, 5, CreatureKind.Bat, "Bat", new Color(0.42f, 0.37f, 0.35f));
            guard.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_pit_guard.prefab");
            cook.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_pit_cook.prefab");
            MakeQuests();
            var corvin = Person("npc_corvin", "Old Corvin Ash", "Prisoner, floor 1", "V5_corvin", Corvin());
            var nyx = Person("npc_nyx", "Nyx", "At the bottom of the Pit", "V5_nyx", Nyx());

            var root = new GameObject("Pit");
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << LayerMask.NameToLayer("Ground")) | (1 << LayerMask.NameToLayer("Wall"));
            var pm = root.AddComponent<PitManager>();
            var so = new SerializedObject(pm);
            so.FindProperty("stone").objectReferenceValue = stone;
            so.FindProperty("rim").objectReferenceValue = rim;
            so.FindProperty("scratch").objectReferenceValue = scratch;
            so.FindProperty("lamp").objectReferenceValue = lamp;
            so.FindProperty("figure").objectReferenceValue = figure;
            so.FindProperty("platformStone").objectReferenceValue = slab;
            so.FindProperty("chain").objectReferenceValue = chain;
            so.FindProperty("groundLayer").intValue = LayerMask.NameToLayer("Ground");
            so.FindProperty("wallLayer").intValue = LayerMask.NameToLayer("Wall");
            so.FindProperty("interactLayer").intValue = LayerMask.NameToLayer("Interactable");
            so.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemy.prefab").GetComponent<EnemyAI>();
            so.FindProperty("prisonerDef").objectReferenceValue = prisoner;
            so.FindProperty("killerDef").objectReferenceValue = killer;
            so.FindProperty("guardDef").objectReferenceValue = guard;
            so.FindProperty("centipedeDef").objectReferenceValue = centipede;
            so.FindProperty("batDef").objectReferenceValue = bat;
            so.FindProperty("cookDef").objectReferenceValue = cook;
            so.FindProperty("corvinNpc").objectReferenceValue = corvin;
            so.FindProperty("nyxNpc").objectReferenceValue = nyx;
            so.FindProperty("ratDef").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Game/Data/Enemies/GiantRat.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.06f, 0.065f, 0.075f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.04f); RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 40f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Pit] scene built: " + ScenePath);
        }

        // ------------------------------------------------------------------ the story (step F): quests, Corvin, Nyx

        static void MakeQuests()
        {
            Quest(PitStory.QuestBottom, "The Bottom", "Old Corvin Ash says nobody gets out of the Pit — but that there's something at the bottom. Someone, maybe. The guards still send food that far down.",
                  PitStory.CorvinNpc, PitStory.BottomReached, "Reach the bottom of the Pit", 200);
            Quest(PitStory.QuestNyx, "The Woman in the Dark", "At the bottom of the Pit a woman lies in a nest of rags, poisoned through and starving. She calls herself Nyx. Clean food, and something for the poison — bring them down to her.",
                  PitStory.NyxNpc, PitStory.NyxUp, "Feed Nyx until she can stand (no poison, a full stomach)", 400);
            Quest(PitStory.QuestEscape, "Out of the Pit", "Nyx knows a way out: up on the platform past the top floor, through the staff's kitchen, and out by the staff's own door. Leave the guards to her.",
                  PitStory.NyxNpc, PitStory.Escaped, "Ride the platform to floor 0 with Nyx and get out by the staff door", 600);
        }

        static void Quest(string id, string title, string desc, string giver, string flag, string objective, int xp)
        {
            const string dir = "Assets/_Game/Data/Quests";
            string path = dir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.description = desc; q.main = true; q.giver = giver; q.turnInHint = "";
            q.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = flag, count = 1, text = objective } };
            q.reward = new QuestReward { xp = xp, itemCount = 1 };
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("quests");
            if (list == null) return;
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == q) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = q;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static NpcDefinition Person(string id, string name, string title, string visual, DialogueGraph talk)
        {
            const string dir = "Assets/_Game/Data/Npcs";
            string path = dir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.title = title; d.dialogue = talk; d.height = 1f;
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + visual + ".prefab");   // stand-in until step G
            d.schedule = new ScheduleEntry[0];
            EditorUtility.SetDirty(d);
            return d;
        }

        static DialogueCondition C(ConditionKind k, string key) => new DialogueCondition { kind = k, key = key };
        static DialogueEffect E(EffectKind k, string key) => new DialogueEffect { kind = k, key = key };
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

        static DialogueGraph Corvin()
        {
            return Graph("dlg_pit_corvin",
                N("after", "You brought someone up with you. I can see it in your face. Go — while the two of you still can.", true,
                  new[] { C(ConditionKind.FlagSet, PitStory.NyxUp) }),
                // unfed for a week he grows weak, and dies if nobody feeds him (2026-11-07, the user; PitWorld.CorvinAges)
                N("weak", "...You. Good. I haven't eaten in days, {lad}. The slab's no use to an old man; they push me off it. A portion would keep me going.", true,
                  new[] { C(ConditionKind.FlagSet, PitStory.MetCorvin), C(ConditionKind.FlagSet, PitStory.CorvinWeakFlag) },
                  Ch("Here. Eat something.", null, null, E(EffectKind.Custom, "corvin_feed")),
                  Ch("That rope on your belt — would you part with it?", "rope", new[] { C(ConditionKind.FlagNotSet, PitStory.GotRope) }),
                  Ch("I'm sorry. Not now.", null)),
                N("again", "Still breathing? Good. Down is the only way the slab goes. Ride it, if you've the stomach.", true,
                  new[] { C(ConditionKind.FlagSet, PitStory.MetCorvin) },
                  Ch("Here, have something to eat.", null, null, E(EffectKind.Custom, "corvin_feed")),
                  Ch("That rope on your belt — would you part with it?", "rope", new[] { C(ConditionKind.FlagNotSet, PitStory.GotRope) }),
                  Ch("What did you say was at the bottom?", "bottom"), Ch("Farewell.", null)),
                // his rope and hook for two portions of food (2026-11-06, the user; PitStory.TradeRope)
                N("rope", "This? I'm too old to climb it. Two portions of food and it's yours — bread, stew, anything that isn't a man.", false, null,
                  Ch("Here. Two portions.", null, null, E(EffectKind.Custom, "corvin_rope")), Ch("Not now.", null)),
                N("bottom", "Someone. The guards still send food that far. Why would they, unless they want someone kept alive down there?", false, null,
                  Ch("I'll find out.", null)),
                N("first", "So they threw you down too. Sit. Breathe. You'll want to remember how, down here.", true, null,
                  Ch("Where am I?", "where"), Ch("When does the food come?", "slab"), Ch("How do I get out?", "out")),
                N("where", "The Pit. Eighty floors, the rumour goes, and the bottom under them. Food comes down once a day on the slab — whatever the floors above leave of it.", false, null,
                  Ch("When does it come?", "slab"), Ch("How do I get out?", "out")),
                // the slab's day (2026-11-06, the user: floor 1 should hear how often the platform comes down; the numbers are
                // PitTuning's). 2026-11-07, the user: nobody tells of the gas any more, it comes as a surprise
                N("slab", "Every morning, when the grey shows up there. It stops half a minute at each floor where someone's still breathing — eat fast, or take what you can carry. Then down it goes. At the bottom it shakes, and comes back up fast, and it stops for nobody.", false, null,
                  Ch("How do I get out?", "out", new[] { C(ConditionKind.FlagNotSet, PitStory.MetCorvin) }),
                  Ch("Farewell.", null, new[] { C(ConditionKind.FlagSet, PitStory.MetCorvin) })),
                N("out", "Nobody gets out. That's what they say. But there's something at the bottom. Someone, maybe. The guards still send food that far down.", false, null,
                  Ch("Then I'll go down and see.", null, null, E(EffectKind.SetFlag, PitStory.MetCorvin), E(EffectKind.StartQuest, PitStory.QuestBottom))));
        }

        static DialogueGraph Nyx()
        {
            var careChoices = new[]
            {
                // her care in a window: her food, poison and health, and what to give (2026-11-07, the user)
                Ch("Let me see what you need.", null, null, E(EffectKind.Custom, "nyx_window")),
                Ch("How are you holding up?", "care", null, E(EffectKind.Custom, "nyx_status")),
                Ch("I'll be back.", null),
            };
            return Graph("dlg_pit_nyx",
                N("with", "The slab comes back down every morning, and at the bottom it goes back up — fast, all the way. We ride it past the top. Leave the guards to me. Keep up.", true,
                  new[] { C(ConditionKind.FlagSet, PitStory.Taught) }, Ch("Let's go.", null)),
                N("up", "I can stand. Don't look so pleased with yourself. ...Thank you. Come here. I'll show you something the guards never took from me.", true,
                  new[] { C(ConditionKind.FlagSet, PitStory.NyxUp) },
                  Ch("Show me.", "taught", null, E(EffectKind.Custom, "nyx_teach"))),
                N("taught", "In the dark, you're not where they think you are. You're behind them. Now: the way out.", false, null, Ch("Tell me.", "with")),
                N("care", "Well? Did you bring anything?", true, new[] { C(ConditionKind.FlagSet, PitStory.NyxMet) }, careChoices),
                N("first", "...Another one. Come to finish me, or to watch?", true, null, Ch("Neither. Who are you?", "who")),
                N("who", "Nyx. That's all you're getting. I can't stand. What they send this far down is rot. Bring me something clean, and something for the poison — and maybe I'll tell you more.", false, null,
                  Ch("I'll see what I can do.", null, null, E(EffectKind.SetFlag, PitStory.NyxMet), E(EffectKind.StartQuest, PitStory.QuestNyx))));
        }

        // ------------------------------------------------------------------ the Pit's spells (step E) and the rags

        const string SkillDir = "Assets/_Game/Data/Skills/Pit";

        /// <summary>The five spells learned in the Pit (scrolls, wall writing, Nyx). Ids are permanent (saves).</summary>
        static void MakeSpells()
        {
            if (!AssetDatabase.IsValidFolder(SkillDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Skills", "Pit");
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Spell(db, "skill_pit_ember", "Ember", "A small flame kept burning on your palm: light in the dark, and it singes whoever comes close. Cast again to put it out. Costs mana every second it burns.",
                  "EM", new Color(1f, 0.55f, 0.2f), SkillKind.Ember, s => { s.element = Combat.DamageType.Fire; s.manaCost = 0f; s.cooldown = 0.5f; s.castTime = 0f; s.baseDamage = 6f; s.manaPerSecond = 50f; });   // (50 a second, 2026-11-07, the user)
            Spell(db, "skill_pit_purge", "Purge", "Sweat the poison out of your blood. It takes a tenth of the poison, and a good part of what's in your stomach.",
                  "PU", new Color(0.5f, 0.85f, 0.35f), SkillKind.Purge, s => { s.manaCost = 30f; s.cooldown = 20f; s.castTime = 0.6f; s.baseDamage = 0f; s.poisonCure = 0.1f; s.hungerCost = 0.15f; });
            Spell(db, "skill_pit_stillness", "Stillness", "The one you point at can't move for a few heartbeats. Long enough to get away, or to reach the platform.",
                  "ST", new Color(0.65f, 0.75f, 0.92f), SkillKind.Stillness, s => { s.manaCost = 15f; s.cooldown = 12f; s.castTime = 0.2f; s.baseDamage = 0f; s.range = 10f; s.rootSeconds = 4f; });
            Spell(db, "skill_pit_ratsense", "Rat Sense", "Sniff the air like the rats do: for a while, what's clean shows green and what will sicken you shows red.",
                  "RS", new Color(0.75f, 0.68f, 0.5f), SkillKind.RatSense, s => { s.manaCost = 10f; s.cooldown = 30f; s.castTime = 0f; s.baseDamage = 0f; s.duration = 20f; });
            Spell(db, "skill_pit_shadowstep", "Shadowstep", "Nyx's trick. In the dark, vanish and come out behind your enemy with a blade in its back: worst for one who never saw you coming. No light on you, no lamp near.",
                  "SS", new Color(0.35f, 0.22f, 0.45f), SkillKind.Shadowstep, s => { s.element = Combat.DamageType.Physical; s.manaCost = 20f; s.cooldown = 8f; s.castTime = 0f; s.baseDamage = 16f; s.range = 9f; s.critChance = 0.35f; });
        }

        static void Spell(GameDatabase db, string id, string name, string desc, string label, Color color, SkillKind kind, System.Action<SkillDefinition> set)
        {
            string path = SkillDir + "/" + id + ".asset";
            var s = AssetDatabase.LoadAssetAtPath<SkillDefinition>(path);
            if (s == null) { s = ScriptableObject.CreateInstance<SkillDefinition>(); AssetDatabase.CreateAsset(s, path); }
            s.id = id; s.displayName = name; s.description = desc; s.shortLabel = label; s.color = color; s.kind = kind;
            s.radius = 0f; s.knockback = 0f; s.stunSeconds = 0f; s.rootSeconds = 0f; s.healAmount = 0f; s.range = 0f; s.critChance = 0.05f;
            set(s);
            EditorUtility.SetDirty(s);
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("skills");
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == s) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = s;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The prisoner's full set (the rags, 2026-10-28; the rest, 2026-11-06): worn from the moment he's thrown in,
        /// and none of it comes off in the Pit. Also on its own menu, so the items can be made without rebuilding the Pit.</summary>
        [MenuItem("Ashvale/Chapter VI/Make the prisoner's set (items)")]
        public static void MakeRags()
        {
            MakeSetPiece(PitItems.Rags, "Prisoner's rags", "Grey sacking with a number daubed on the back. They itch, they stink, and they don't come off.",
                EquipSlot.Chest, 1f, 1f, new Color(0.5f, 0.48f, 0.44f), "RG");
            MakeSetPiece(PitItems.HeadRag, "Prisoner's head rag", "A strip of the same sacking, knotted over the scalp. It keeps the drips off, mostly.",
                EquipSlot.Helmet, 0f, 0.1f, new Color(0.4f, 0.34f, 0.27f), "HR");
            MakeSetPiece(PitItems.MouthRag, "Prisoner's mouth rag", "Tied over the nose and mouth against the stink of the floors below. It doesn't help much.",
                EquipSlot.Face, 0f, 0.1f, new Color(0.36f, 0.31f, 0.26f), "MR");
            MakeSetPiece(PitItems.Manacles, "Prisoner's manacles", "Rusted iron cuffs riveted shut round the wrists. The chain between them was snapped long ago; a few links still swing.",
                EquipSlot.Gloves, 1f, 1f, new Color(0.3f, 0.22f, 0.17f), "MN");
            MakeSetPiece(PitItems.FootWraps, "Prisoner's foot wraps", "Bare feet bound in strips of sacking, wound up the shins. Cold stone comes straight through.",
                EquipSlot.Boots, 0f, 0.2f, new Color(0.42f, 0.37f, 0.3f), "FW");
            MakeSetPiece(PitItems.NumberTag, "Prisoner's number tag", "A dented tin plate on a cord, his number punched into it. The knot has been melted shut.",
                EquipSlot.Amulet, 0f, 0.1f, new Color(0.62f, 0.62f, 0.58f), "NO");
            MakeSetPiece(PitItems.TwineRing, "Twine ring", "A loop of knotted twine round one finger, pulled so tight it has sunk into the skin.",
                EquipSlot.Ring, 0f, 0f, new Color(0.62f, 0.5f, 0.32f), "TW");
            MakeSetPiece(PitItems.NailRing, "Bent-nail ring", "A rusted nail bent round a finger by someone else's hands. It won't open again.",
                EquipSlot.Ring, 0f, 0f, new Color(0.4f, 0.3f, 0.24f), "NL");
            AssetDatabase.SaveAssets();
        }

        static void MakeSetPiece(string id, string name, string description, EquipSlot slot, float armor, float weight, Color color, string label)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            string path = ItemDir + "/" + id + ".asset";
            if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Items", "Pit");
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.description = description;
            d.category = slot == EquipSlot.Ring || slot == EquipSlot.Amulet ? ItemCategory.Accessory : ItemCategory.Armor;
            d.slot = slot; d.armor = armor; d.cannotRemove = true;
            d.value = 0; d.weight = weight; d.maxStack = 1; d.maxDurability = 0f; d.canRollRarity = false;
            d.iconColor = color; d.shortLabel = label;
            EditorUtility.SetDirty(d);
            if (db == null) return;
            var so = new SerializedObject(db);
            var items = so.FindProperty("items");
            for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == d) return;
            items.arraySize++;
            items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = d;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ the prisoners as enemies (step D)

        const string EnemyDir = "Assets/_Game/Data/Enemies/Pit";

        /// <summary>A prisoner underneath (<see cref="PitPrisoner"/> gives it its look and its days): no pack alert, no
        /// loot (no packs, no pockets), XP for the kill. Ids are permanent (saves, statistics).</summary>
        /// <summary>A Pit creature (the cc-fork session's approved models in Resources/Creatures, tinted to their renders).</summary>
        public static EnemyDefinition Creature(string id, string name, float hp, float dmg, float speed, float aggro, int xp, CreatureKind kind, string model, Color tint)
        {
            var d = Enemy(id, name, hp, dmg, speed, aggro, xp);
            d.creature = kind; d.creatureModel = model; d.color = tint; d.visualPrefab = null; d.scale = 1f; d.attackRange = 1.1f;
            EditorUtility.SetDirty(d);
            return d;
        }

        static EnemyDefinition Enemy(string id, string name, float hp, float dmg, float speed, float aggro, int xp)
        {
            if (!AssetDatabase.IsValidFolder(EnemyDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Pit");
            string path = EnemyDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name;
            d.maxHealth = hp; d.armor = 0f; d.moveSpeed = speed; d.aggroRange = aggro; d.leashRange = 16f; d.relentless = false;
            d.packAlertRadius = 0f; d.isRanged = false; d.attackDamage = dmg; d.attackRange = 1.2f; d.windup = 0.5f; d.recovery = 0.5f;
            d.attackCooldown = 1.3f; d.knockback = 0.4f; d.xp = xp; d.masteryKills = 40; d.lootTable = null; d.scale = 1f;
            EditorUtility.SetDirty(d);
            return d;
        }

        // ------------------------------------------------------------------ the Pit's improvised weapons (step C)

        const string ItemDir = "Assets/_Game/Data/Items/Pit";

        /// <summary>The improvised weapons prisoners carry and the hero can take into his main hand (worn as his weapon
        /// while held): weak, no wear, worth nothing. Ids are permanent (saves).</summary>
        static void MakeWeapons()
        {
            if (!AssetDatabase.IsValidFolder(ItemDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Items", "Pit");
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Weapon(db, "pit_shiv", "Shiv", "A spoon handle ground to a point on the stone. Quick, and it doesn't reach far.", 5f, 0.6f, 1.2f, new Color(0.62f, 0.62f, 0.6f), "SH");
            Weapon(db, "pit_bone_club", "Bone club", "A thighbone. Heavy at one end. Nobody asks whose.", 7f, 1.1f, 1.4f, new Color(0.85f, 0.8f, 0.68f), "BC");
            Weapon(db, "pit_chain", "Length of chain", "A few rusted links wrenched off the wall. Swung, it reaches further than a blade.", 6f, 0.9f, 1.9f, new Color(0.35f, 0.3f, 0.27f), "CH");
            // 2026-11-07, the user: more of them, carried by prisoners and traded (never on the platform)
            var knife = Weapon(db, "pit_glass_knife", "Glass knife", "A long shard of a broken jug, its broad end bound in rag. Fast, short, and the wounds it leaves keep bleeding.", 6f, 0.55f, 1.1f, new Color(0.62f, 0.74f, 0.7f), "GK");
            knife.bleedChance = 0.3f; knife.bleedPerSecond = 2f; knife.bleedSeconds = 4f; EditorUtility.SetDirty(knife);
            Weapon(db, "pit_bone_spear", "Bone spear", "Two long bones lashed end to end, a split one ground to a point. It keeps them at arm's length and then some.", 8f, 1.2f, 2.3f, new Color(0.82f, 0.78f, 0.66f), "SP");
            Weapon(db, "pit_chain_flail", "Chain flail", "A stick, a length of chain, a stone tied at its end. Slow to swing, and nothing in the Pit hits harder.", 10f, 1.5f, 1.9f, new Color(0.4f, 0.38f, 0.35f), "FL");
            var lid = Weapon(db, "pit_pot_lid", "Pot lid", "The dented iron lid of a cook pot, held by its knob. In the off hand it takes the worst out of a blow (a quarter less harm).", 0f, 1f, 1.4f, new Color(0.45f, 0.3f, 0.22f), "LD");
            lid.category = ItemCategory.Armor; lid.slot = EquipSlot.OffHand; EditorUtility.SetDirty(lid);
            AssetDatabase.SaveAssets();
        }

        static ItemDefinition Weapon(GameDatabase db, string id, string name, string desc, float damage, float interval, float range, Color color, string label)
        {
            string path = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.description = desc;
            d.category = ItemCategory.Weapon; d.slot = EquipSlot.Weapon;
            d.damage = damage; d.attackInterval = interval; d.range = range; d.twoHanded = false;
            d.value = 0; d.weight = 0.5f; d.maxStack = 1; d.maxDurability = 0f; d.canRollRarity = false;
            d.iconColor = color; d.shortLabel = label;
            EditorUtility.SetDirty(d);
            if (db == null) return d;
            var so = new SerializedObject(db);
            var items = so.FindProperty("items");
            for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == d) return d;
            items.arraySize++;
            items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = d;
            so.ApplyModifiedPropertiesWithoutUndo();
            return d;
        }

        /// <summary>The poison gauge's icon (Resources/HudIcons/hud_poison.png): a sickly green drop with two bubbles and a
        /// dark outline, in the style of the water drop.</summary>
        static void MakePoisonIcon()
        {
            const int n = 64;
            const string path = "Assets/_Game/Art/Resources/HudIcons/hud_poison.png";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            bool Inside(float x, float y, float grow)
            {
                const float cx = 32f, cy = 24f, r = 17f, tip = 58f;
                float rr = r + grow;
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= rr * rr) return true;
                if (y < cy || y > tip + grow) return false;
                float half = rr * (1f - (y - cy) / (tip + grow - cy));
                return Mathf.Abs(x - cx) <= half;
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    Color c = new Color(0f, 0f, 0f, 0f);
                    if (Inside(px, py, 3f)) c = new Color(0.14f, 0.12f, 0.1f, 1f);
                    if (Inside(px, py, 0f))
                    {
                        float t = Mathf.Clamp01(py / 56f);
                        c = Color.Lerp(new Color(0.3f, 0.52f, 0.16f, 1f), new Color(0.62f, 0.84f, 0.34f, 1f), t);
                        if ((px - 25f) * (px - 25f) + (py - 30f) * (py - 30f) < 16f) c = new Color(0.82f, 0.95f, 0.6f, 1f);
                        if ((px - 37f) * (px - 37f) + (py - 19f) * (py - 19f) < 9f) c = new Color(0.78f, 0.92f, 0.55f, 1f);
                    }
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        /// <summary>The health gauge's icon (Resources/HudIcons/hud_health.png, 2026-11-07: Nyx's health at the Bottom): a red
        /// heart with a highlight and a dark outline, in the style of the poison drop.</summary>
        public static void MakeHealthIcon()
        {
            const int n = 64;
            const string path = "Assets/_Game/Art/Resources/HudIcons/hud_health.png";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            bool Inside(float x, float y, float grow)
            {
                // two lobes up top, a point at the bottom (texture y is up)
                float r = 13f + grow;
                if ((x - 21f) * (x - 21f) + (y - 40f) * (y - 40f) <= r * r) return true;
                if ((x - 43f) * (x - 43f) + (y - 40f) * (y - 40f) <= r * r) return true;
                float top = 40f, bottom = 7f - grow;
                if (y > top || y < bottom) return false;
                float half = (24f + grow) * (y - bottom) / (top - bottom);
                return Mathf.Abs(x - 32f) <= half;
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    Color c = new Color(0f, 0f, 0f, 0f);
                    if (Inside(px, py, 3f)) c = new Color(0.14f, 0.1f, 0.1f, 1f);
                    if (Inside(px, py, 0f))
                    {
                        float t = Mathf.Clamp01(py / 56f);
                        c = Color.Lerp(new Color(0.55f, 0.08f, 0.08f, 1f), new Color(0.9f, 0.25f, 0.22f, 1f), t);
                        if ((px - 20f) * (px - 20f) + (py - 44f) * (py - 44f) < 16f) c = new Color(1f, 0.65f, 0.6f, 1f);
                    }
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite; imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        static Material Mat(string name, Color c, float smooth)
        {
            var m = BuilderUtil.LitMaterial(MatDir + "/" + name + ".mat", c, smooth);
            m.enableInstancing = true;
            return m;
        }
    }
}
