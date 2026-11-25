using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.Wildwood;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VII's scene (build plan steps A1–A2): Scenes/Chapter7 Wildwood/Wildwood.unity — the
    /// <see cref="WildwoodManager"/> and five <see cref="WildwoodRegion"/> roots (the road, the pines, the marsh, the old
    /// forest, the hidden hamlet), each a walled 240 m square with its own baked NavMesh, a start, an exit north into the
    /// next and its hidden campfires. The regions stand 1 km apart (only one is ever active). This first layout uses the
    /// Kenney nature kit; the Blender forest kit (step C) replaces it. Menu "Ashvale/Build Chapter VII Wildwood (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string SceneDir = "Assets/_Game/Scenes/Chapter7 Wildwood", ScenePath = SceneDir + "/Wildwood.unity";
        const string MatDir = "Assets/_Game/Materials/Wildwood";
        const string Nature = "Assets/_Game/Art/Kenney/Nature/";
        /// <summary>A region's half size (m) and the distance between region origins.</summary>
        public const float Half = 120f, Spacing = 1000f;

        static Material mGrass, mDirt, mMoss, mMud, mWater, mStone;
        static int groundLayer, wallLayer, interactLayer, triggerLayer;

        public static Vector3 Origin(int region) => new Vector3((region - 1) * Spacing, 0f, 0f);

        [MenuItem("Ashvale/Build Chapter VII Wildwood (scene)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Wildwood] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Wildwood");
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter7 Wildwood");
            MakeQuests();
            MakeItems();
            MakeForageItems();
            MakeTasks();
            MakeSpells();
            MakeSearchIcon();
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            Materials();   // after the new scene: opening it unloads assets nothing refers to yet
            Lighting();
            var specs = MakeHunters();   // after the new scene, like the materials
            AnimalLoot(specs);
            HunterLoot(specs);
            var mgr = new GameObject("Wildwood").AddComponent<WildwoodManager>();
            var dir = mgr.gameObject.AddComponent<SearchDirector>();
            mgr.gameObject.AddComponent<WildwoodWeather>();
            mgr.gameObject.AddComponent<ForestSounds>();
            WireDirector(dir, specs);
            var surfaces = new List<NavMeshSurface>();
            hillPaint.Clear(); navOnly.Clear();
            // the four forest regions on their hills (the rebuild of 2026-11-10); the hamlet's cavern as it was
            for (int r = WildwoodStory.Road; r <= WildwoodStory.OldForest; r++) surfaces.Add(HillRegion(mgr.transform, r));
            var hamlet = Region(mgr.transform, WildwoodStory.Village);
            hamlet.transform.position = WildwoodMap.Origin(WildwoodStory.Village);
            surfaces.Add(hamlet);

            Physics.SyncTransforms();
            for (int i = 0; i < surfaces.Count; i++)
            {
                var s = surfaces[i];
                s.BuildNavMesh();
                string nav = SceneDir + "/NavMesh-Wildwood-" + (i + 1) + ".asset";
                AssetDatabase.DeleteAsset(nav);
                AssetDatabase.CreateAsset(s.navMeshData, nav);
            }
            foreach (var g in navOnly) if (g != null) Object.DestroyImmediate(g);   // the stand's trunks were only there for the bake
            navOnly.Clear();
            // every region but the first starts switched off (the manager turns on the hero's)
            for (int i = 1; i < surfaces.Count; i++) surfaces[i].gameObject.SetActive(false);
            CouncilHall();
            EditorSceneManager.SaveScene(scene, ScenePath);
            PaintHills();   // the terrains' paint only sticks once the scene is saved
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Wildwood] scene built: " + ScenePath);
        }

        /// <summary>The search director's enemy prefab and the hunters' specs.</summary>
        static void WireDirector(SearchDirector dir, List<HunterSpec> specs)
        {
            var dso = new SerializedObject(dir);
            dso.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            var sp = dso.FindProperty("specs");
            sp.arraySize = specs.Count;
            for (int i = 0; i < specs.Count; i++)
            {
                var e = sp.GetArrayElementAtIndex(i); var s = specs[i];
                e.FindPropertyRelative("kind").enumValueIndex = (int)s.kind;
                e.FindPropertyRelative("def").objectReferenceValue = s.def;
                e.FindPropertyRelative("sight").floatValue = s.sight;
                e.FindPropertyRelative("torch").boolValue = s.torch;
                e.FindPropertyRelative("nose").boolValue = s.nose;
                e.FindPropertyRelative("caller").boolValue = s.caller;
                e.FindPropertyRelative("peaceful").boolValue = s.peaceful;
                e.FindPropertyRelative("knockoutXp").intValue = s.knockoutXp;
                e.FindPropertyRelative("animal").boolValue = s.animal;
            }
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        public const string TitleScenePath = SceneDir + "/WildwoodTitle.unity";

        // ================================================================= data

        static void MakeQuests()
        {
            Quest(WildwoodStory.QuestVillage, "Nyx's People", "Nyx's map and a sealed letter: her people are hidden somewhere deep in the Wildwood, past the road, the pines and the fen. " +
                  "Half the country is out looking for you. Keep off the roads, keep out of sight, travel by night — and get there.",
                  "", HamletStory.Arrived, "Reach the hidden hamlet in the old forest", 800);
            Quest(HamletStory.QuestLetter, "The Sealed Letter", "Nyx's people are real, and their chief is an old man with knife scars who doesn't smile. Give Maren Grau Nyx's letter, and the words she told you to say.",
                  HamletStory.MarenNpc, HamletStory.LetterGiven, "Give Maren Grau the letter and Nyx's words", 300);
            Quest(HamletStory.QuestOnward, "Over the Greyspine", "Maren's chests are open to you: two spellbooks, a weapon, a set of clothes, food and water. Take what you need, then tell him you're ready to go.",
                  HamletStory.MarenNpc, WildwoodStory.Done, "Choose your gear, then tell Maren you're ready", 500);
        }

        static void Quest(string id, string title, string desc, string giver, string flag, string objective, int xp)
        {
            string path = "Assets/_Game/Data/Quests/" + id + ".asset";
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
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == q) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = q;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Nyx's map (Tab) and her sealed letter for Maren Grau: quest items, bound for good (ids permanent).</summary>
        static void MakeItems()
        {
            const string dir = "Assets/_Game/Data/Items/Wildwood";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Items", "Wildwood");
            ItemDefinition Make(string id, string name, string desc, string icon, Color c)
            {
                string path = dir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                d.id = id; d.displayName = name; d.description = desc; d.category = ItemCategory.Quest; d.slot = EquipSlot.None;
                d.value = 0; d.weight = 0.1f; d.maxStack = 1; d.iconColor = c; d.shortLabel = "Q";
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + icon + ".png");
                EditorUtility.SetDirty(d);
                return d;
            }
            var map = Make(WildwoodStory.MapItem, "Nyx's Map", "Drawn in ink in her quick, sharp hand: the river, the road, the pines, the fen, the old wood — and an X where her people are. " +
                "Four little marks in the margin: a wolf, a moon, a raven, an eye. Tab (or click it) to look.", "item_saltreach_sketch", new Color(0.8f, 0.7f, 0.5f));
            var mountains = Make(HamletStory.MountainMapItem, "Map of the Greyspine", "Maren's map of the Greyspine: the foothills, the pass, the Snowfields and Emberfall, the old mine, and the high crossing shaded dark. Marked by people who walked it with a price on their heads. Don't let anyone see you reading it.",
                "item_sunscar_map", new Color(0.7f, 0.75f, 0.85f));
            var letter = Make(WildwoodStory.LetterItem, "Sealed Letter", "Nyx's letter for the chief of her people, sealed with black wax. Don't open it — she was very clear about that.",
                "item_letter_reference", new Color(0.3f, 0.25f, 0.3f));
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            foreach (var it in new[] { map, letter, mountains })
            {
                bool have = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == it) have = true;
                if (have) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================================================================= the hamlet's four spellbooks (16b)

        const string SkillDir = "Assets/_Game/Data/Skills/Wildwood";
        /// <summary>The four books Maren's chest offers (two are picked), in the order the window shows them.</summary>
        public static readonly string[] HamletBooks = { "item_book_skill_ww_mending_rain", "item_book_skill_ww_ward_thorns", "item_book_skill_ww_shadow_lance", "item_book_skill_ww_hailstorm" };

        /// <summary>Mending Rain (heal), Ward of Thorns (support), Shadow Lance (one target), Hailstorm (area): the skills and
        /// their books (ids permanent). Icons: stand-ins copied from older spells until their own are drawn.</summary>
        static void MakeSpells()
        {
            if (!AssetDatabase.IsValidFolder(SkillDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Skills", "Wildwood");
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var rain = Spell(db, "skill_ww_mending_rain", "Mending Rain", "A soft, glowing rain falls on you alone and closes your wounds while it lasts.",
                "MR", new Color(0.45f, 0.85f, 0.75f), Ashvale.Skills.SkillKind.MendingRain, sk => { sk.element = Ashvale.Combat.DamageType.Water; sk.manaCost = 30f; sk.cooldown = 20f; sk.castTime = 0.4f; sk.baseDamage = 0f; sk.healAmount = 60f; sk.duration = 5f; });
            var ward = Spell(db, "skill_ww_ward_thorns", "Ward of Thorns", "A ward of thorns grows round you: it takes the blows meant for you until it breaks, and whoever strikes you up close is torn by it.",
                "WT", new Color(0.45f, 0.65f, 0.25f), Ashvale.Skills.SkillKind.WardOfThorns, sk => { sk.element = Ashvale.Combat.DamageType.Physical; sk.manaCost = 25f; sk.cooldown = 18f; sk.castTime = 0.2f; sk.baseDamage = 8f; sk.healAmount = 50f; sk.duration = 8f; });
            var lance = Spell(db, "skill_ww_shadow_lance", "Shadow Lance", "A spear of black shadow, thrown straight and hard: everything in its line takes it, the first worst of all.",
                "SL", new Color(0.32f, 0.18f, 0.45f), Ashvale.Skills.SkillKind.Lance, sk => { sk.element = Ashvale.Combat.DamageType.Necrotic; sk.manaCost = 22f; sk.cooldown = 6f; sk.castTime = 0.3f; sk.baseDamage = 45f; sk.range = 12f; sk.projectileRadius = 0.5f; sk.critChance = 0.15f; });
            var hail = Spell(db, "skill_ww_hailstorm", "Hailstorm", "Call hail down on a spot: for a few seconds it beats on everything there, and the cold slows them.",
                "HS", new Color(0.75f, 0.88f, 1f), Ashvale.Skills.SkillKind.Hailstorm, sk => { sk.element = Ashvale.Combat.DamageType.Ice; sk.manaCost = 35f; sk.cooldown = 14f; sk.castTime = 0.5f; sk.baseDamage = 40f; sk.radius = 4f; sk.range = 14f; sk.duration = 3f; sk.slowFactor = 0.6f; sk.slowSeconds = 2f; });
            var books = new List<ItemDefinition>();
            foreach (var sk in new[] { rain, ward, lance, hail })
            {
                string id = "item_book_skill_" + sk.id.Substring("skill_".Length);
                string path = "Assets/_Game/Data/Items/Wildwood/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, path); }
                d.id = id; d.displayName = "Spellbook: " + sk.displayName; d.category = ItemCategory.SkillBook; d.slot = EquipSlot.None;
                d.description = sk.description + " Read it, then open the spellbook (K) to put it on a key."; d.value = 120; d.weight = 0.8f;
                d.maxStack = 1; d.shortLabel = "SB"; d.iconColor = sk.color; d.teachesSkill = sk;
                d.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/item_book_frostnova_1.png");
                EditorUtility.SetDirty(d); books.Add(d);
            }
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("items");
            foreach (var it in books)
            {
                bool have = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == it) have = true;
                if (have) continue;
                list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = it;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Ashvale.Skills.SkillDefinition Spell(GameDatabase db, string id, string name, string desc, string label, Color color, Ashvale.Skills.SkillKind kind, System.Action<Ashvale.Skills.SkillDefinition> set)
        {
            string path = SkillDir + "/" + id + ".asset";
            var sk = AssetDatabase.LoadAssetAtPath<Ashvale.Skills.SkillDefinition>(path);
            if (sk == null) { sk = ScriptableObject.CreateInstance<Ashvale.Skills.SkillDefinition>(); AssetDatabase.CreateAsset(sk, path); }
            sk.id = id; sk.displayName = name; sk.description = desc; sk.shortLabel = label; sk.color = color; sk.kind = kind;
            sk.radius = 0f; sk.knockback = 0f; sk.stunSeconds = 0f; sk.rootSeconds = 0f; sk.healAmount = 0f; sk.range = 0f; sk.critChance = 0.05f;
            set(sk);
            EditorUtility.SetDirty(sk);
            // its icon (a stand-in copy) imported as a sprite
            string icon = "Assets/_Game/Art/Resources/SkillIcons/" + id + ".png";
            if (AssetImporter.GetAtPath(icon) is TextureImporter ti && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            { ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single; ti.alphaIsTransparency = true; ti.SaveAndReimport(); }
            if (db != null)
            {
                var so = new SerializedObject(db);
                var list = so.FindProperty("skills");
                if (list != null)
                {
                    bool have = false;
                    for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == sk) have = true;
                    if (!have) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = sk; so.ApplyModifiedPropertiesWithoutUndo(); }
                }
            }
            return sk;
        }

        /// <summary>The search gauge's glyph: an open eye (white on clear, like the other HUD icons).</summary>
        static void MakeSearchIcon()
        {
            const int n = 64;
            const string path = "Assets/_Game/Art/Resources/HudIcons/hud_search.png";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = (x + 0.5f - 32f) / 28f, py = (y + 0.5f - 32f) / 28f;
                    // the lids: two arcs meeting at the corners (an almond)
                    float lid = (1f - px * px) * 0.62f;
                    float edge = Mathf.Abs(Mathf.Abs(py) - lid);
                    float a = Mathf.Abs(px) <= 1f ? Mathf.Clamp01((0.09f - edge) * 28f) : 0f;
                    // the iris (a ring) and the pupil
                    float r = Mathf.Sqrt(px * px + py * py);
                    a = Mathf.Max(a, Mathf.Clamp01((0.06f - Mathf.Abs(r - 0.34f)) * 30f));
                    a = Mathf.Max(a, Mathf.Clamp01((0.16f - r) * 30f));
                    if (Mathf.Abs(py) > lid + 0.06f) a = Mathf.Min(a, Mathf.Clamp01((0.09f - edge) * 28f));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null) { ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
        }

        // ================================================================= scene

        static void Materials()
        {
            mGrass = BuilderUtil.LitMaterial(MatDir + "/WW Grass.mat", new Color(0.24f, 0.33f, 0.18f), 0.05f);
            mDirt = BuilderUtil.LitMaterial(MatDir + "/WW Dirt Road.mat", new Color(0.38f, 0.3f, 0.21f), 0.05f);
            mMoss = BuilderUtil.LitMaterial(MatDir + "/WW Moss.mat", new Color(0.17f, 0.25f, 0.14f), 0.08f);
            mMud = BuilderUtil.LitMaterial(MatDir + "/WW Mud.mat", new Color(0.2f, 0.19f, 0.13f), 0.35f);
            mWater = BuilderUtil.LitMaterial(MatDir + "/WW Water.mat", new Color(0.12f, 0.2f, 0.22f), 0.9f);
            mStone = BuilderUtil.LitMaterial(MatDir + "/WW Stone.mat", new Color(0.36f, 0.35f, 0.33f), 0.1f);
            // the hiding places' mark (HidingMark): an asset, so a build keeps the marker shader
            const string markPath = "Assets/_Game/Materials/Resources/Materials/HidingMark.mat";
            var markShader = Shader.Find("Ashvale/Marker");
            if (markShader != null)
            {
                var mark = AssetDatabase.LoadAssetAtPath<Material>(markPath);
                if (mark == null) { mark = new Material(markShader); AssetDatabase.CreateAsset(mark, markPath); }
                else if (mark.shader != markShader) { mark.shader = markShader; EditorUtility.SetDirty(mark); }
            }
            // the food marks' (ForageMark): the same, but hidden by what stands in front of it
            const string foodPath = "Assets/_Game/Materials/Resources/Materials/ForageMark.mat";
            var foodShader = Shader.Find("Ashvale/World Mark");
            if (foodShader != null)
            {
                var food = AssetDatabase.LoadAssetAtPath<Material>(foodPath);
                if (food == null) { food = new Material(foodShader); AssetDatabase.CreateAsset(food, foodPath); }
                else if (food.shader != foodShader) { food.shader = foodShader; EditorUtility.SetDirty(food); }
            }
        }

        static void Lighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.color = new Color(1f, 0.95f, 0.85f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.36f, 0.42f, 0.36f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 35f; RenderSettings.fogEndDistance = 120f;
            RenderSettings.fogColor = new Color(0.42f, 0.5f, 0.46f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = 30f;
            dso.FindProperty("dayIntensity").floatValue = 1.1f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.36f, 0.42f, 0.36f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.025f, 0.03f, 0.05f);
            dso.FindProperty("blackFrom").floatValue = 20.5f; dso.FindProperty("blackUntil").floatValue = 5.5f;   // black from half past eight to first light
            dso.FindProperty("pitchBlackNights").boolValue = true;   // the black hours are black (the user, 2026-11-12); a full moon lifts them (StarTiers.FullMoonNight)
            dso.FindProperty("skyDay").colorValue = new Color(0.55f, 0.66f, 0.7f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.75f, 0.5f, 0.38f);
            dso.FindProperty("skyNight").colorValue = new Color(0.015f, 0.02f, 0.04f);
            dso.FindProperty("fogStart").floatValue = 35f;
            dso.FindProperty("fogEnd").floatValue = 120f;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }
        /// <summary>One region: ground, walls, its features, trees, a start, an exit, campfires; returns its NavMesh surface.</summary>
        static NavMeshSurface Region(Transform parent, int index)
        {
            var go = new GameObject("Region " + index + " - " + WildwoodStory.RegionName(index));
            go.transform.SetParent(parent, false);
            go.transform.position = Origin(index);
            var region = go.AddComponent<WildwoodRegion>();
            region.index = index;
            region.fog = index == WildwoodStory.Marsh;
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            var t = go.transform;

            var ground = BuilderUtil.Shape(PrimitiveType.Plane, "Ground", t, Vector3.zero, new Vector3(Half / 5f, 1f, Half / 5f), index == WildwoodStory.Marsh ? mMud : index == WildwoodStory.Village ? mStone : index >= WildwoodStory.OldForest ? mMoss : mGrass, true, null, true);
            ground.layer = groundLayer; ground.isStatic = true;
            // the edge: thick forest the hero can't push through (invisible walls)
            for (int side = 0; side < 4; side++)
            {
                Vector3 c = side == 0 ? new Vector3(0f, 2f, Half) : side == 1 ? new Vector3(0f, 2f, -Half) : side == 2 ? new Vector3(Half, 2f, 0f) : new Vector3(-Half, 2f, 0f);
                Vector3 size = side < 2 ? new Vector3(Half * 2f + 4f, 4f, 2f) : new Vector3(2f, 4f, Half * 2f + 4f);
                Box("Edge", t, c, size, null, wallLayer);
            }

            var keepClear = new List<Vector4>();   // x, z, radius (and a path's width in w for strips)
            var paths = new List<Vector3[]>();
            Vector3 start = new Vector3(0f, 0f, -Half + 12f), exit = new Vector3(0f, 0f, Half - 8f);
            switch (index)
            {
                case WildwoodStory.Road:
                    // the river along the south (they crossed it), the great road east–west across the middle
                    Strip(t, "River", new Vector3(-Half, 0.02f, -Half + 4f), new Vector3(Half, 0.02f, -Half + 4f), 7f, mWater, false);
                    Water(t, new Vector3(0f, 0f, -Half + 4f), new Vector2(Half, 3.5f), true);
                    // the watch at the crossroads, a pair walking the road, the villages' volunteers out by day
                    Patrol(t, new[] { HunterKind.Guard }, true, false, new Vector3(-40f, 0f, 14f), new Vector3(-40f, 0f, 4f));
                    Patrol(t, new[] { HunterKind.Guard, HunterKind.Guard }, false, false, new Vector3(-80f, 0f, 8f), new Vector3(-10f, 0f, 3f), new Vector3(60f, 0f, 3f), new Vector3(-10f, 0f, 3f));
                    Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer }, false, true, new Vector3(30f, 0f, -50f), new Vector3(70f, 0f, -20f), new Vector3(20f, 0f, -10f), new Vector3(-20f, 0f, -45f));
                    start = new Vector3(-30f, 0f, -Half + 14f);
                    // the crossroads: the watch's post and the wanted poster; a culvert under the road to crawl through
                    Solid(Kit("FK_GuardPost", t, new Vector3(-36f, 0f, 17f), 180f, 1f), new Vector3(3.4f, 2.4f, 2.4f));
                    Solid(Kit("FK_Poster", t, new Vector3(-46f, 0f, 15f), 180f, 1f), new Vector3(1.6f, 2f, 0.3f));
                    Kit("FK_Signpost", t, new Vector3(-44f, 0f, 1f), 30f, 1f);
                    Kit("FK_Culvert", t, new Vector3(20f, -0.6f, -2f), 0f, 1f);
                    for (int k = 0; k < 6; k++) Kit("FK_Fence", t, new Vector3(-100f + k * 3.1f, 0f, 9f), 0f, 1f);
                    for (int k = 0; k < 5; k++) Kit("FK_Fence", t, new Vector3(70f + k * 3.1f, 0f, 1f), 0f, 1f);
                    keepClear.Add(new Vector4(-38f, 15f, 7f, 0f)); keepClear.Add(new Vector4(20f, -2f, 5f, 0f));
                    paths.Add(new[] { new Vector3(-Half, 0f, 4f), new Vector3(-40f, 0f, 10f), new Vector3(20f, 0f, -2f), new Vector3(Half, 0f, 6f) });
                    exit = new Vector3(40f, 0f, Half - 8f);
                    break;
                case WildwoodStory.Pines:
                    paths.Add(new[] { new Vector3(-20f, 0f, -Half), new Vector3(10f, 0f, -30f), new Vector3(-15f, 0f, 40f), new Vector3(20f, 0f, Half) });
                    break;
                case WildwoodStory.Marsh:
                    for (int i = 0; i < 9; i++)
                    {
                        var rng = new System.Random(300 + i);
                        Vector3 p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 90f, 0.03f, (float)(rng.NextDouble() * 2 - 1) * 90f);
                        // a fen pool (the kit's is 8 x 5.8 m of water at scale 1): wadeable, it breaks the trail
                        float sx = 1.3f + (float)rng.NextDouble() * 1.6f, sz = 1.3f + (float)rng.NextDouble() * 1.6f;
                        var pool = Kit("FK_MarshPool", t, p, (float)rng.NextDouble() * 360f, 1f);
                        if (pool != null) { pool.transform.localScale = new Vector3(sx, 1f, sz); pool.transform.rotation = Quaternion.identity; }
                        Water(t, p, new Vector2(4.0f * sx, 2.9f * sz), false);
                        growthClear.Add(new Vector4(p.x, p.z, 4.0f * sx + 0.4f, 2.9f * sz + 0.4f));   // no grass in the water
                        Kit("FK_Lilypads", t, p + new Vector3(1.5f, 0f, 0.5f), i * 40f, 1f);
                        Kit("FK_Cattails", t, p + new Vector3(4.1f * sx, 0f, 0f), 0f, 1f);
                        Kit("FK_Reeds", t, p + new Vector3(-4.0f * sx, 0f, 1f), 0f, 1f);
                        // a boardwalk across it, plank runs end to end
                        for (int k = -1; k <= 1; k++) Kit("FK_Boardwalk", t, p + new Vector3(0f, 0f, k * 3f), 0f, 1f);
                    }
                    FenFireCamp(t, keepClear);
                    break;
                case WildwoodStory.OldForest:
                    exit = new Vector3(0f, 0f, Half - 8f);
                    // the hidden door (C13): the hill at the north edge, its mouth toward the way he comes; a clearing before it
                    // (where Varek Thorne catches up with him, D15)
                    HiddenDoorAt(t, new Vector3(0f, 0f, Half - 26f));
                    // the clearing before the posts (the hill faces south): Varek Thorne's fight (D15)
                    keepClear.Add(new Vector4(0f, Half - 42f, 19f, 0f));
                    VarekArena(t, new Vector3(0f, 0f, Half - 44f));
                    Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, new Vector3(-50f, 0f, -20f), new Vector3(10f, 0f, 30f), new Vector3(60f, 0f, -10f), new Vector3(0f, 0f, -60f));
                    Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, new Vector3(40f, 0f, 60f));
                    break;
                case WildwoodStory.Village:
                    exit = Vector3.zero;   // the end of the road (the hamlet is built in step D16)
                    break;
            }
            foreach (var p in paths) for (int i = 0; i + 1 < p.Length; i++) Strip(t, "Road", p[i] + Vector3.up * 0.02f, p[i + 1] + Vector3.up * 0.02f, index == WildwoodStory.Road ? 6f : 2.5f, mDirt, false);
            if (index == WildwoodStory.Road)
            {
                // the great road's traffic (C10): two carts each way, and travellers on foot by day
                Cart(t, paths[0], 0.15f, false); Cart(t, paths[0], 0.7f, true);
                Patrol(t, new[] { HunterKind.Traveller }, false, true, paths[0][0] + new Vector3(10f, 0f, 1.5f), paths[0][1] + new Vector3(0f, 0f, 1.5f), paths[0][2] + new Vector3(0f, 0f, 1.5f), paths[0][3] + new Vector3(-10f, 0f, 1.5f));
                Patrol(t, new[] { HunterKind.Traveller, HunterKind.Traveller }, false, true, paths[0][3] + new Vector3(-12f, 0f, -1.5f), paths[0][2] + new Vector3(0f, 0f, -1.5f), paths[0][1] + new Vector3(0f, 0f, -1.5f), paths[0][0] + new Vector3(12f, 0f, -1.5f));
            }
            keepClear.Add(new Vector4(start.x, start.z, 9f, 0f));
            if (index < WildwoodStory.Village) keepClear.Add(new Vector4(exit.x, exit.z, 9f, 0f));

            // the campfires: three hidden rings out of sight of the paths
            if (index <= WildwoodStory.OldForest)
            {
                Vector3[] fires = { new Vector3(-70f, 0f, -55f), new Vector3(75f, 0f, 20f), new Vector3(-55f, 0f, 70f) };
                for (int i = 0; i < fires.Length; i++) { Campfire(t, fires[i], index * 10 + i + 1); keepClear.Add(new Vector4(fires[i].x, fires[i].z, 5f, 0f)); }
            }

            // hiding places (step B6): six a region on a loose grid, so one is never more than a minute away
            if (index <= WildwoodStory.OldForest)
            {
                Vector3[] hide = { new Vector3(-75f, 0f, -80f), new Vector3(60f, 0f, -70f), new Vector3(-20f, 0f, -15f), new Vector3(85f, 0f, 45f), new Vector3(-85f, 0f, 35f), new Vector3(20f, 0f, 85f) };
                for (int i = 0; i < hide.Length; i++)
                {
                    var hp = hide[i];
                    if (Blocked(hp, paths, keepClear, 6f)) hp += new Vector3(9f, 0f, 9f);
                    var kind = index == WildwoodStory.Road && i == 1 ? HidingPlace.Kind.OverturnedCart : i % 2 == 0 ? HidingPlace.Kind.UnderRock : HidingPlace.Kind.HollowTree;
                    HidingSpot(t, hp, "r" + index + "_" + i, kind);
                    keepClear.Add(new Vector4(hp.x, hp.z, 4f, 0f));
                }
            }
            if (index <= WildwoodStory.OldForest)
            {
                Vector3 hut = index == WildwoodStory.Road ? new Vector3(70f, 0f, -45f) : index == WildwoodStory.Pines ? new Vector3(45f, 0f, 5f) : index == WildwoodStory.Marsh ? new Vector3(-60f, 0f, -20f) : new Vector3(-40f, 0f, -55f);
                Hut(t, hut, index * 47f % 360f, "hut_r" + index, index);
                keepClear.Add(new Vector4(hut.x, hut.z, 8f, 0f));
            }
            switch (index)
            {
                case WildwoodStory.Road:
                    Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, new Vector3(60f, 0f, 60f), new Vector3(85f, 0f, 80f), new Vector3(50f, 0f, 95f));
                    Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, new Vector3(-70f, 0f, 40f), new Vector3(-95f, 0f, 75f), new Vector3(-40f, 0f, 70f));
                    break;
                case WildwoodStory.Pines:
                    Animals(t, new[] { HunterKind.Bear }, true, false, new Vector3(-70f, 0f, -70f));
                    Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, new Vector3(70f, 0f, 70f), new Vector3(95f, 0f, 40f), new Vector3(60f, 0f, 95f));
                    Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, new Vector3(0f, 0f, 60f), new Vector3(-40f, 0f, 90f), new Vector3(30f, 0f, 90f));
                    break;
                case WildwoodStory.Marsh:
                    foreach (var sp in new[] { new Vector3(-50f, 0f, -40f), new Vector3(30f, 0f, -60f), new Vector3(60f, 0f, 40f), new Vector3(-20f, 0f, 50f) })
                        Animals(t, new[] { HunterKind.Snake }, true, false, sp);
                    Animals(t, new[] { HunterKind.Spider, HunterKind.Spider, HunterKind.Spider }, false, false, new Vector3(-80f, 0f, 0f), new Vector3(-95f, 0f, 30f), new Vector3(-70f, 0f, 30f));
                    break;
                case WildwoodStory.OldForest:
                    Animals(t, new[] { HunterKind.Bear }, true, false, new Vector3(70f, 0f, -20f));
                    Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, new Vector3(-60f, 0f, 40f), new Vector3(-90f, 0f, 70f), new Vector3(-30f, 0f, 80f));
                    Animals(t, new[] { HunterKind.Spider, HunterKind.Spider }, false, false, new Vector3(20f, 0f, -80f), new Vector3(45f, 0f, -95f));
                    break;
            }
            if (index == WildwoodStory.Pines)
            {
                // the woodcutters' camps (C11): their folk are out by day and shout for the hunters if they see him
                foreach (var camp in new[] { new Vector3(-35f, 0f, -65f), new Vector3(15f, 0f, 75f) })
                {
                    if (Blocked(camp, paths, new List<Vector4>(), 3f)) continue;
                    WoodcutterCamp(t, camp);
                    keepClear.Add(new Vector4(camp.x, camp.z, 9f, 0f));
                    Patrol(t, new[] { HunterKind.Traveller }, true, true, camp + new Vector3(1.6f, 0f, 1.6f), camp + new Vector3(4f, 0f, 2f));
                }
            }
            if (index == WildwoodStory.Pines)
            {
                Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Adventurer }, false, false, new Vector3(-60f, 0f, -40f), new Vector3(-20f, 0f, 10f), new Vector3(-60f, 0f, 60f), new Vector3(-90f, 0f, 10f));
                Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, new Vector3(50f, 0f, -30f), new Vector3(80f, 0f, 30f), new Vector3(30f, 0f, 60f));
            }
            if (index == WildwoodStory.Marsh)
                Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, new Vector3(-40f, 0f, 0f), new Vector3(40f, 0f, 20f), new Vector3(10f, 0f, 70f));
            if (index == WildwoodStory.Village) Hamlet(t, ref start);
            else Trees(t, index, paths, keepClear);

            var startT = new GameObject("Start").transform; startT.SetParent(t, false); startT.localPosition = start + Vector3.up * 0.1f;
            region.start = startT; region.startYaw = 0f;
            if (index == WildwoodStory.Road) Spawn(t, GameSession.ArriveChapter7, start, 0f);
            Spawn(t, "gallery_wildwood_" + index, start, 0f);
            if (index < WildwoodStory.OldForest)
            {
                var ex = new GameObject("Exit North").transform; ex.SetParent(t, false); ex.localPosition = exit + Vector3.up * 1.5f;
                var bc = ex.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(14f, 3f, 4f);
                ex.gameObject.layer = triggerLayer;
                ex.gameObject.AddComponent<RegionExit>();
            }
            return surface;
        }

        /// <summary>A region's own hunters: a group on a route (local points) or at a post (the first point, looking toward the second).</summary>
        static void Patrol(Transform parent, HunterKind[] group, bool post, bool dayOnly, params Vector3[] points)
        {
            var m = new GameObject("Patrol " + string.Join("+", System.Array.ConvertAll(group, k => k.ToString()))).AddComponent<PatrolMarker>();
            m.transform.SetParent(parent, false); m.transform.localPosition = points[0];
            m.group = group; m.post = post; m.dayOnly = dayOnly;
            foreach (var p in points) { var c = new GameObject("Point").transform; c.SetParent(m.transform, false); c.position = parent.TransformPoint(p); }
        }

        /// <summary>A hiding place from the forest kit: a slab of rock with a hollow under it, a hollow fallen trunk, or a cart
        /// tipped into the ditch. Clickable; the rock and the cart stand in the way.</summary>
        static void HidingSpot(Transform parent, Vector3 local, string id, HidingPlace.Kind kind)
        {
            Vector3 world = parent.TransformPoint(local);
            string model = kind == HidingPlace.Kind.UnderRock ? "FK_HollowRock" : kind == HidingPlace.Kind.HollowTree ? "FK_HollowLog" : "FK_OverturnedCart";
            var g = Kit(model, parent, local, local.x * 7f % 360f, 1f);
            if (g == null) return;
            g.name = model.Replace("FK_", "") + " " + id;
            var spot = new GameObject("Hiding Place " + id);
            spot.transform.SetParent(parent, false); spot.transform.position = world;
            spot.layer = interactLayer;
            var sc = spot.AddComponent<SphereCollider>(); sc.radius = 1.8f; sc.center = Vector3.up * 0.8f;
            var hp = spot.AddComponent<HidingPlace>(); hp.id = id; hp.kind = kind;
            if (kind != HidingPlace.Kind.HollowTree)
            {
                var wall = new GameObject("Block"); wall.transform.SetParent(g.transform, false);
                wall.transform.localPosition = new Vector3(0f, 1f, kind == HidingPlace.Kind.UnderRock ? -0.6f : -0.9f);   // the back (the opening faces +Z) wall.layer = wallLayer; wall.isStatic = true;
                wall.AddComponent<BoxCollider>().size = kind == HidingPlace.Kind.UnderRock ? new Vector3(4.2f, 2f, 1.6f) : new Vector3(3.2f, 2f, 0.3f);
            }
        }

        /// <summary>A searchable hut (C14 fills it): the forest kit's cabin with its walls solid (the door gap at its +Z
        /// side open: Blender's front, -Y, comes into Unity as +Z, and X mirrored), a bed, a table, a shelf, a chest and the
        /// hearth under the chimney inside.</summary>
        /// <summary>What each region's hut holds (C14): a weapon, a piece of clothing, food and water, a little coin; and
        /// whether someone lives there (regions 1 and 3: asleep in bed at night, awake by day).</summary>
        static readonly (string[] items, int[] counts, int gold, bool occupied)[] HutLoot =
        {
            (new[] { "item_worn_shortsword", "item_leather_boots", "item_bread", "item_refill_waterskin" }, new[] { 1, 1, 2, 1 }, 12, true),   // (a skin he can fill at the river: 2026-11-10)
            (new[] { "item_boarding_axe", "item_studded_vest", "item_cooked_meat", "item_wild_berries" }, new[] { 1, 1, 2, 3 }, 8, false),
            (new[] { "item_rondel_dagger", "item_leather_gloves", "item_salted_fish", "item_refill_waterskin", "item_minor_health_potion" }, new[] { 1, 1, 2, 1, 1 }, 5, true),
            (new[] { "item_hunting_spear", "item_leather_cap", "item_red_apple", "item_minor_health_potion" }, new[] { 1, 1, 3, 2 }, 20, false),
            // the bigger regions' further huts (2026-11-10; ids hut_r1b … hut_r4c): food and water, a little coin
            (new[] { "item_bread", "item_salted_fish", "item_waterskin" }, new[] { 2, 2, 1 }, 6, false),
            (new[] { "item_cooked_meat", "item_red_apple", "item_waterskin" }, new[] { 2, 3, 1 }, 9, true),
            (new[] { "item_salted_fish", "item_bread", "item_minor_health_potion" }, new[] { 3, 1, 1 }, 4, false),
            (new[] { "item_cooked_meat", "item_wild_berries", "item_waterskin" }, new[] { 2, 4, 1 }, 14, false),
            (new[] { "item_bread", "item_red_apple", "item_minor_health_potion" }, new[] { 2, 2, 1 }, 7, true),
            (new[] { "item_salted_fish", "item_wild_berries", "item_waterskin" }, new[] { 2, 3, 1 }, 5, false),
            (new[] { "item_cooked_meat", "item_bread", "item_minor_mana_potion" }, new[] { 2, 2, 1 }, 11, false),
        };

        static void Hut(Transform parent, Vector3 local, float yaw, string id, int region)
        {
            var hut = Kit("FK_Hut", parent, local, yaw, 1f);
            if (hut == null) return;
            hut.name = "Hut " + id;
            hut.AddComponent<OcclusionGroup>();   // walls and roof ghost together when they hide him
            var ht = hut.transform;
            void Wall(Vector3 c, Vector3 size) { var w = new GameObject("Wall"); w.transform.SetParent(ht, false); w.transform.localPosition = c; w.layer = wallLayer; w.isStatic = true; w.AddComponent<BoxCollider>().size = size; }
            const float W = 5f, D = 4f, H = 2.4f;
            Wall(new Vector3(0f, H / 2f, -D / 2f - 0.1f), new Vector3(W + 0.6f, H, 0.4f));                      // back (-Z)
            Wall(new Vector3(-W / 2f - 0.1f, H / 2f, 0f), new Vector3(0.4f, H, D + 0.6f));
            Wall(new Vector3(W / 2f + 0.1f, H / 2f, 0f), new Vector3(0.4f, H, D + 0.6f));
            Wall(new Vector3(-(0.55f + 1.0f), H / 2f, D / 2f + 0.1f), new Vector3(2.0f, H, 0.4f));              // front (+Z), each side of the door
            Wall(new Vector3(0.55f + 1.0f, H / 2f, D / 2f + 0.1f), new Vector3(2.0f, H, 0.4f));
            void In(string n, Vector3 at, float y) { var g = Kit(n, ht, at, y, 1f); if (g != null) g.transform.localPosition = at; }
            SolidBed(Kit("FK_HutBed", ht, new Vector3(1.8f, 0.1f, -0.8f), 0f, 1f), new Vector3(1.8f, 0.1f, -0.8f));
            In("FK_HutTable", new Vector3(-0.4f, 0.1f, 0.5f), 0f);
            In("FK_HutShelf", new Vector3(0.4f, 0.1f, -1.75f), 0f);
            In("FK_HutChest", new Vector3(1.9f, 0.1f, 1.3f), 90f);
            In("FK_Hearth", new Vector3(-1.6f, 0.1f, -1.4f), 0f);
            if (region < 1) return;   // the hamlet's own hut: lived in, nothing to search
            var loot = HutLoot[Mathf.Clamp(region - 1, 0, HutLoot.Length - 1)];
            // the chest: a container that remembers what was taken
            var chest = ht.Find("FK_HutChest");
            if (chest != null)
            {
                chest.gameObject.layer = interactLayer;
                var bc = chest.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(1.0f, 0.7f, 0.65f); bc.center = new Vector3(0f, 0.35f, 0f);
                chest.gameObject.AddComponent<Ashvale.Interaction.Corpse>();
                var stash = chest.gameObject.AddComponent<HutStash>();
                stash.id = id;
                stash.items = System.Array.ConvertAll(loot.items, n => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + n + ".asset"));
                stash.counts = loot.counts; stash.gold = loot.gold;
                foreach (var it in stash.items) if (it == null) Debug.LogWarning("[Wildwood] a hut item is missing in " + id);
            }
            // the bed: sleep here when nobody who lives here is about
            var bed = new GameObject("Hut Bed").AddComponent<WildwoodCover>();
            bed.transform.SetParent(ht, false); bed.transform.localPosition = new Vector3(1.8f, 0f, -0.8f);
            bed.thick = true; bed.radius = 1.2f; bed.label = "Hut Bed"; bed.gameObject.layer = interactLayer;
            var sc = bed.gameObject.AddComponent<SphereCollider>(); sc.radius = 1.0f; sc.center = Vector3.up * 0.5f;
            if (loot.occupied)
            {
                // who lives here: at the table by day, in bed at night
                var m = new GameObject("Hut Folk").AddComponent<PatrolMarker>();
                m.transform.SetParent(parent, false); m.transform.position = ht.TransformPoint(new Vector3(-0.4f, 0f, 1.2f));
                m.group = new[] { HunterKind.Traveller }; m.post = true; m.sleeper = true;
                var pt = new GameObject("Point").transform; pt.SetParent(m.transform, false); pt.position = ht.TransformPoint(new Vector3(1.8f, 0f, -0.8f));
                var p2 = new GameObject("Point").transform; p2.SetParent(m.transform, false); p2.position = ht.TransformPoint(new Vector3(-0.4f, 0f, 1.2f));
            }
        }

        /// <summary>A forest-kit piece (Art/ForestKit) at a local spot of <paramref name="parent"/>, turned and scaled; null
        /// if the kit isn't exported (then the region keeps whatever else stands there).</summary>
        static GameObject Kit(string name, Transform parent, Vector3 local, float yaw, float scale, bool isStatic = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/" + name + ".fbx");
            if (src == null) { Debug.LogWarning("[Wildwood] missing kit piece " + name); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.isStatic = isStatic;
            return go;
        }

        /// <summary>A bed one can't walk through (the user, 2026-11-25): a wall box round the frame, sized from the model as
        /// it lies in the hut. The sleep spot beside it ("Hut Bed") is clicked from a few metres away, so it stays usable.</summary>
        static void SolidBed(GameObject g, Vector3 local)
        {
            if (g == null) return;
            g.transform.localPosition = local;
            // the frame's box in the bed's own space (the hut may stand at any yaw, so not the world bounds)
            bool any = false; var b = new Bounds();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                var m = g.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            if (!any) { Solid(g, new Vector3(1.0f, 0.6f, 2.05f)); return; }
            var block = new GameObject("Block"); block.transform.SetParent(g.transform, false);
            block.transform.localPosition = b.center;
            block.layer = wallLayer; block.isStatic = true;
            block.AddComponent<BoxCollider>().size = b.size;
        }

        /// <summary>A box collider standing on the piece's foot (it gets in the way; the NavMesh goes round it).</summary>
        static void Solid(GameObject g, Vector3 size)
        {
            if (g == null) return;
            var b = new GameObject("Block"); b.transform.SetParent(g.transform, false); b.transform.localPosition = new Vector3(0f, size.y / 2f, 0f);
            b.layer = wallLayer; b.isStatic = true;
            b.AddComponent<BoxCollider>().size = size;
        }

        /// <summary>The hidden door (C13): the rock hill (solid but for its mouth's passage), the boulder in the mouth (a
        /// carving obstacle until it rolls aside), four posts with turning plates in a row before it, and the region's exit
        /// inside the passage (on to the hamlet; enabled once the plates are right). The hill faces back toward the start.</summary>
        static void HiddenDoorAt(Transform parent, Vector3 local)
        {
            var root = new GameObject("Hidden Door").transform;
            root.SetParent(parent, false); root.localPosition = local; root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var door = root.gameObject.AddComponent<HiddenDoor>();
            var hill = Kit("FK_RockHill", root, Vector3.zero, 0f, 1f);
            if (hill != null) hill.AddComponent<OcclusionGroup>();
            void Block(Vector3 c, Vector3 size) { var b = new GameObject("Rock"); b.transform.SetParent(root, false); b.transform.localPosition = c; b.layer = wallLayer; b.isStatic = true; b.AddComponent<BoxCollider>().size = size; }
            Block(new Vector3(-4.7f, 2.5f, -2.6f), new Vector3(5.4f, 5f, 7.4f));   // the hill each side of the passage
            Block(new Vector3(4.7f, 2.5f, -2.6f), new Vector3(5.4f, 5f, 7.4f));
            Block(new Vector3(0f, 2.5f, -5.2f), new Vector3(4.2f, 5f, 2.4f));      // and its back
            // the boulder in the mouth
            var boulder = Kit("FK_DoorBoulder", root, new Vector3(0f, 0f, 2.3f), 0f, 1f, false);
            if (boulder != null)
            {
                var ob = boulder.AddComponent<NavMeshObstacle>(); ob.carving = true; ob.shape = NavMeshObstacleShape.Box;
                ob.size = new Vector3(3.0f, 2.8f, 2.2f); ob.center = new Vector3(0f, 1.4f, 0f);
                door.boulder = boulder.transform;
            }
            // the way in: the region's exit, inside the passage
            var ex = new GameObject("Way In").transform; ex.SetParent(root, false); ex.localPosition = new Vector3(0f, 1.5f, -2.2f);
            var bc = ex.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(2.6f, 3f, 1.6f);
            ex.gameObject.layer = triggerLayer;
            door.way = ex.gameObject.AddComponent<RegionExit>();
            // four posts with their plates, left to right as he faces the hill
            var plates = new List<MarkPlate>();
            foreach (float x in new[] { 3.3f, 1.1f, -1.1f, -3.3f })   // the root is turned 180: +x here is his left
            {
                var post = Kit("FK_MarkPost", root, new Vector3(x, 0f, 7f), 0f, 1f);
                if (post == null) continue;
                Solid(post, new Vector3(0.4f, 1.8f, 0.4f));
                var plate = new GameObject("Mark Plate"); plate.transform.SetParent(post.transform, false);
                plate.transform.localPosition = new Vector3(0f, 1.2f, 0.3f); plate.layer = interactLayer;
                var pc = plate.AddComponent<SphereCollider>(); pc.radius = 0.5f;
                var ring = Kit("FK_MarkRing", plate.transform, Vector3.zero, 0f, 1f, false);
                var mp = plate.AddComponent<MarkPlate>(); mp.ring = ring != null ? ring.transform : null;
                plates.Add(mp);
            }
            door.plates = plates.ToArray();
        }

        /// <summary>Varek Thorne's fight (D15): the clearing's centre, a ring of carving obstacles (off until the fight) and
        /// his and his dog's definitions.</summary>
        static void VarekArena(Transform parent, Vector3 local)
        {
            var go = new GameObject("Varek Arena");
            go.transform.SetParent(parent, false); go.transform.localPosition = local;
            var fight = go.AddComponent<VarekFight>();
            const int n = 18; const float r = 17.5f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var seg = new GameObject("Ring");
                seg.transform.SetParent(go.transform, false);
                seg.transform.localPosition = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                seg.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, 0f);
                var ob = seg.AddComponent<NavMeshObstacle>(); ob.carving = true; ob.shape = NavMeshObstacleShape.Box;
                ob.size = new Vector3(2f * Mathf.PI * r / n + 0.6f, 3f, 1.2f); ob.center = new Vector3(0f, 1.5f, 0f);
            }
            var varek = Person("ww_varek", "Varek Thorne", "V5_varek", 1000f, 18f, 4.3f, 6f, 0);
            varek.isRanged = true; varek.attackRange = 13f; varek.projectileSpeed = 26f; varek.windup = 0.7f; varek.attackCooldown = 1.6f;
            varek.aggroRange = 40f; varek.leashRange = 60f; varek.relentless = true; varek.packAlertRadius = 0f; EditorUtility.SetDirty(varek);
            var dog = Person("ww_varek_hound", "Varek's Hound", null, 200f, 12f, 5.8f, 2f, 0);
            dog.creature = CreatureKind.Jackal; dog.creatureModel = "Hound"; dog.color = new Color(0.52f, 0.53f, 0.55f); dog.scale = 1.15f;
            dog.aggroRange = 40f; dog.relentless = true; dog.attackRange = 1.2f; EditorUtility.SetDirty(dog);
            var so = new SerializedObject(fight);
            so.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            so.FindProperty("varekDef").objectReferenceValue = varek;
            so.FindProperty("dogDef").objectReferenceValue = dog;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ================================================================= the hidden hamlet (D16)

        /// <summary>The rogues' hamlet under the hill: a dark cavern 48 m across (rock round its edge, solid), a fire in
        /// the middle, torches round the walls, a hut, tents, the trader's table and stores; Maren by the fire, the others
        /// about; the hero comes in from the passage at the south.</summary>
        static void Hamlet(Transform t, ref Vector3 start)
        {
            start = new Vector3(0f, 0f, -20f);
            const float R = 24f;
            var rng = new System.Random(5150);
            for (int i = 0; i < 40; i++)
            {
                float a = i * Mathf.PI * 2f / 40;
                var p = new Vector3(Mathf.Sin(a) * R, 0f, Mathf.Cos(a) * R);
                if (Mathf.Abs(p.x) < 3f && p.z < 0f) continue;   // the passage in
                var rock = Kit(rng.NextDouble() < 0.5 ? "FK_Boulder" : "FK_RockB", t, p, (float)rng.NextDouble() * 360f, 1.4f + (float)rng.NextDouble() * 0.8f);
                if (rock != null) Solid(rock, new Vector3(4f, 4f, 4f));
            }
            // the passage the hero comes in by (from the door in the hill), walled
            Box("Passage L", t, new Vector3(-3.4f, 2f, -R - 4f), new Vector3(1.2f, 4f, 10f), null, wallLayer);
            Box("Passage R", t, new Vector3(3.4f, 2f, -R - 4f), new Vector3(1.2f, 4f, 10f), null, wallLayer);
            Box("Passage End", t, new Vector3(0f, 2f, -R - 9f), new Vector3(8f, 4f, 1f), null, wallLayer);
            for (int i = 0; i < 6; i++) Kit("FK_Stones", t, new Vector3((float)(rng.NextDouble() * 2 - 1) * 2f, 0f, -R - 6f + i * 1.4f), i * 60f, 1f);
            // the hearth fire
            Kit("FK_CampRing", t, new Vector3(0f, 0f, 2f), 0f, 1.4f);
            Ashvale.Audio.FireSound.Add(Light(t, new Vector3(0f, 1.2f, 2f), new Color(1f, 0.6f, 0.3f), 14f, 3f).gameObject, Ashvale.Audio.FireSound.Size.Hearth);
            Kit("FK_LogPile", t, new Vector3(4f, 0f, 5f), 20f, 0.8f);
            // torches round the walls
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / 8;
                var p = new Vector3(Mathf.Sin(a) * (R - 4f), 0f, Mathf.Cos(a) * (R - 4f));
                Kit("FK_MarkPost", t, p, a * Mathf.Rad2Deg, 0.9f);
                Ashvale.Audio.FireSound.Add(Light(t, p + Vector3.up * 1.9f, new Color(1f, 0.58f, 0.28f), 9f, 2f).gameObject, Ashvale.Audio.FireSound.Size.Torch);
            }
            // where they live
            Hut(t, new Vector3(-13f, 0f, 9f), 120f, "hut_hamlet", 0);
            Solid(Kit("FK_Tent", t, new Vector3(11f, 0f, 11f), 200f, 1.1f), new Vector3(2.2f, 1.4f, 2.6f));
            Solid(Kit("FK_Tent", t, new Vector3(14f, 0f, -3f), 250f, 1.1f), new Vector3(2.2f, 1.4f, 2.6f));
            // the trader's table and the stores; Maren's chests by the far wall
            Kit("FK_HutTable", t, new Vector3(-10f, 0f, -7f), 30f, 1f);
            Kit("FK_HutShelf", t, new Vector3(-12f, 0f, -9f), 30f, 1f);
            for (int i = 0; i < 3; i++) Solid(Kit("FK_HutChest", t, new Vector3(-2.5f + i * 2.5f, 0f, 17f), 180f, 1.1f), new Vector3(1f, 0.7f, 0.65f));
            // the people (spots face the fire)
            var people = new GameObject("Hamlet People").AddComponent<HamletPeople>();
            people.transform.SetParent(t, false);
            var defs = new[]
            {
                NpcDef(HamletStory.MarenNpc, "Maren Grau", "Chief of the hidden hamlet", "V5_maren", Maren()),
                NpcDef(HamletStory.RunnerNpc, "Tam", "Runner between the hideouts", "V5_rogue_runner", Runner()),
                NpcDef(HamletStory.TraderNpc, "Brielle", "Archer, and the hamlet's trader", "V5_rogue_archer", Trader()),
                NpcDef(HamletStory.ThiefNpc, "Sorrel", "A young thief from Vellmark", "V5_rogue_thief", Thief()),
            };
            Vector3[] at = { new Vector3(0f, 0f, 6.5f), new Vector3(8f, 0f, 9f), new Vector3(-8.5f, 0f, -6f), new Vector3(-4f, 0f, -2f) };
            var spots = new Transform[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                var sp = new GameObject("Spot " + defs[i].displayName).transform; sp.SetParent(t, false); sp.localPosition = at[i];
                Vector3 look = new Vector3(0f, 0f, 2f) - at[i]; look.y = 0f;
                sp.localRotation = Quaternion.LookRotation(look.sqrMagnitude > 0.01f ? look : Vector3.back);
                spots[i] = sp;
            }
            var so = new SerializedObject(people);
            var pp = so.FindProperty("people"); pp.arraySize = defs.Length;
            for (int i = 0; i < defs.Length; i++) pp.GetArrayElementAtIndex(i).objectReferenceValue = defs[i];
            var ss = so.FindProperty("spots"); ss.arraySize = spots.Length;
            for (int i = 0; i < spots.Length; i++) ss.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The council's hall for the opening scene (<see cref="Ashvale.Cinematics.CouncilScene"/>), far off to the
        /// side and switched off: stone walls with high windows, columns, dark banners, a long table with a ring of
        /// candles; warm candlelight on the table, cold moonlight slanting in.</summary>
        static void CouncilHall()
        {
            const string CK = CouncilHallOwnPass.Dir;   // the Keep's own set (the interiors audit, 2026-11-09)
            var sets = new GameObject("Cutscene Sets").transform;
            var hall = new GameObject("Council Hall").transform;
            hall.SetParent(sets, false); hall.position = new Vector3(-2000f, 0f, 0f);
            const string AV = "Assets/_Game/Art/Props/Ashvale/", MD = "Assets/_Game/Art/Kenney/MiniDungeon/";
            for (int x = -2; x <= 2; x++)
                for (int z = -4; z <= 3; z++) Prop(CK + "CK_FloorStone.fbx", hall, new Vector3(x * 2f, 0f, z * 2f), 0f, Vector3.one);
            // the walls: two courses; the upper one on the long sides has the high windows
            for (int i = -2; i <= 2; i++)
                for (int k = 0; k < 2; k++)
                {
                    Prop(CK + "CK_Wall.fbx", hall, new Vector3(i * 2f, k * 3.4f, 7.2f), 180f, Vector3.one);
                    if (i != 0 || k == 1) Prop(CK + "CK_Wall.fbx", hall, new Vector3(i * 2f, k * 3.4f, -9.2f), 0f, Vector3.one);   // the doorway the messengers come in by
                }
            for (int i = -4; i <= 3; i++)
                for (int k = 0; k < 2; k++)
                {
                    string piece = CK + (k == 1 && (i & 1) == 0 ? "CK_WallWindow.fbx" : "CK_Wall.fbx");
                    Prop(piece, hall, new Vector3(-5.2f, k * 3.4f, i * 2f), 90f, Vector3.one);
                    Prop(piece, hall, new Vector3(5.2f, k * 3.4f, i * 2f), -90f, Vector3.one);
                }
            for (int i = 0; i < 4; i++)
            {
                float z = -6f + i * 4f;
                Prop(CK + "CK_Column.fbx", hall, new Vector3(-3.6f, 0f, z), 0f, Vector3.one * 4f);
                Prop(CK + "CK_Column.fbx", hall, new Vector3(3.6f, 0f, z), 0f, Vector3.one * 4f);
            }
            Prop(CK + "CK_Banner.fbx", hall, new Vector3(-1.6f, 2.2f, 8.0f), 0f, Vector3.one * 3f);   // hung inward (until 2026-11-09 they hung behind the wall)
            Prop(CK + "CK_Banner.fbx", hall, new Vector3(1.6f, 2.2f, 8.0f), 0f, Vector3.one * 3f);   // hung inward (until 2026-11-09 they hung behind the wall)
            // the long table, a ring of candles on it, tall candlesticks at its ends
            Prop(CK + "CK_Table.fbx", hall, new Vector3(0f, 0f, -0.3f), 90f, Vector3.one * 2.4f);
            Prop(CK + "CK_Table.fbx", hall, new Vector3(0f, 0f, 1.8f), 90f, Vector3.one * 2.4f);
            Prop(CK + "CK_CandleCrown.fbx", hall, new Vector3(0f, 0.74f, 0.75f), 0f, Vector3.one * 0.45f);
            Prop(CK + "CK_Candlestick.fbx", hall, new Vector3(-1f, 0.7f, 4.3f), 0f, Vector3.one * 0.6f);
            Prop(CK + "CK_Candlestick.fbx", hall, new Vector3(1f, 0.7f, 4.3f), 0f, Vector3.one * 0.6f);
            Light(hall, new Vector3(0f, 1.3f, 0.75f), new Color(1f, 0.62f, 0.32f), 4.5f, 1.3f);
            Light(hall, new Vector3(-1f, 1.6f, 4.3f), new Color(1f, 0.6f, 0.3f), 2.5f, 0.7f);
            Light(hall, new Vector3(1f, 1.6f, 4.3f), new Color(1f, 0.6f, 0.3f), 2.5f, 0.7f);
            for (int s = -1; s <= 1; s += 2)
            {
                var moon = new GameObject("Moonlight").AddComponent<Light>();
                moon.transform.SetParent(hall, false);
                moon.transform.localPosition = new Vector3(s * 5f, 5.4f, s * 2f);
                moon.transform.localRotation = Quaternion.LookRotation(new Vector3(-s * 4.5f, -5f, -s * 1f));
                moon.type = LightType.Spot; moon.spotAngle = 38f; moon.range = 12f; moon.intensity = 3f;
                moon.color = new Color(0.55f, 0.66f, 0.95f); moon.shadows = LightShadows.Soft;
            }
            hall.gameObject.SetActive(false);
        }

        /// <summary>Any model, by path, at a local spot (the council's hall uses the town and dungeon kits).</summary>
        static GameObject Prop(string path, Transform parent, Vector3 local, float yaw, Vector3 scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogWarning("[Wildwood] missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = scale;
            return go;
        }

        static Light Light(Transform parent, Vector3 local, Color c, float range, float intensity)
        {
            var l = new GameObject("Torch Light").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = local;
            l.type = LightType.Point; l.color = c; l.range = range; l.intensity = intensity; l.shadows = LightShadows.None;
            return l;
        }

        static Ashvale.Npc.NpcDefinition NpcDef(string id, string name, string title, string visual, Ashvale.Dialogue.DialogueGraph talk)
        {
            const string dir = "Assets/_Game/Data/Npcs";
            string path = dir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<Ashvale.Npc.NpcDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<Ashvale.Npc.NpcDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name; d.title = title; d.dialogue = talk; d.height = 1f;
            d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + visual + ".prefab");
            d.schedule = new Ashvale.Npc.ScheduleEntry[0];
            EditorUtility.SetDirty(d);
            return d;
        }

        static Ashvale.Dialogue.DialogueCondition C(Ashvale.Dialogue.ConditionKind k, string key) => new Ashvale.Dialogue.DialogueCondition { kind = k, key = key };
        static Ashvale.Dialogue.DialogueEffect E(Ashvale.Dialogue.EffectKind k, string key) => new Ashvale.Dialogue.DialogueEffect { kind = k, key = key };
        static Ashvale.Dialogue.DialogueChoice Ch(string text, string next, Ashvale.Dialogue.DialogueCondition[] conds = null, params Ashvale.Dialogue.DialogueEffect[] eff) => new Ashvale.Dialogue.DialogueChoice { text = text, next = next, conditions = conds, effects = eff };
        static Ashvale.Dialogue.DialogueNode N(string id, string line, bool entry = false, Ashvale.Dialogue.DialogueCondition[] when = null, params Ashvale.Dialogue.DialogueChoice[] choices) => new Ashvale.Dialogue.DialogueNode { id = id, line = line, entry = entry, entryConditions = when, choices = choices };

        static Ashvale.Dialogue.DialogueGraph Graph(string id, params Ashvale.Dialogue.DialogueNode[] nodes)
        {
            string path = "Assets/_Game/Data/Dialogues/" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<Ashvale.Dialogue.DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<Ashvale.Dialogue.DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        /// <summary>Maren Grau (the lines are Claude's, the user corrects them): who sent you, the letter and Nyx's words,
        /// the chests, "take what you need first", and the last talk (home to Ashvale, over the Greyspine, the map).</summary>
        static Ashvale.Dialogue.DialogueGraph Maren()
        {
            var F = Ashvale.Dialogue.ConditionKind.FlagSet; var NF = Ashvale.Dialogue.ConditionKind.FlagNotSet;
            var Custom = Ashvale.Dialogue.EffectKind.Custom;
            return Graph("dlg_ch7_maren",
                N("end", "Go on, then. Mind the passes, and the people on them.", true, new[] { C(F, WildwoodStory.Done) }, Ch("Goodbye, Maren.", null)),
                N("ready", "Packed? Good. Sit a moment before you go. Where is it you're going, Traveler?", true, new[] { C(F, HamletStory.GearTaken) },
                  Ch("Home. To Ashvale.", "home"), Ch("Not yet.", null)),
                N("home", "Home. ...After all this? Most {men} in your boots would want blood.", false, null,
                  Ch("I've had enough adventure for a lifetime. I want my quiet life back.", "way")),
                N("way", "Then listen. The next stretch is all mountains. The old road would get you there in half the time, but you can't set foot on a road, not with your face on every post from here to the coast. So it's over the Greyspine. Longer. Harder. It'll do you good.", false, null,
                  Ch("Over the mountains, then.", "map")),
                N("map", "Here. The safe way over, marked by people who walked it with the same price on their heads. Don't lose it, and don't let anyone see you reading it.", false, null,
                  Ch("Thank you, Maren. For all of it.", null, null, E(Custom, "c7_leave"))),
                N("gear", "The chests by the far wall are open to you. Two books, one weapon, one set of clothes. Food and water's on me.", true, new[] { C(F, HamletStory.LetterGiven) },
                  Ch("Show me the chests.", null, null, E(Custom, "c7_gear")), Ch("I want to go now.", "notyet"), Ch("Later.", null)),
                N("notyet", "Take what you need first. Then we'll talk about the road.", false, null, Ch("All right.", null)),
                N("first_k", "Before you say a word: news came down from the road. Someone peaceful lying dead in the forest, and your boots all round. Our people don't kill the innocent. Remember that, under my roof. ...Now. Who sent you?", true,
                  new[] { C(F, HamletStory.KilledInnocent), C(NF, HamletStory.LetterGiven) }, Ch("Nyx.", "nyx")),
                N("first", "You came through the old wood, and you knew the marks on the posts. Nobody walks in here by chance. Who sent you?", true,
                  new[] { C(NF, HamletStory.LetterGiven) }, Ch("Nyx.", "nyx")),
                N("nyx", "Nyx. ...Nyx doesn't send people. Nyx doesn't trust people. Prove it.", false, null,
                  Ch("She gave me this letter for you.", "read", new[] { C(Ashvale.Dialogue.ConditionKind.HasItem, WildwoodStory.LetterItem) }, E(Ashvale.Dialogue.EffectKind.TakeItem, WildwoodStory.LetterItem)),
                  Ch("Give me a moment.", null)),
                N("read", "(He breaks the black wax and reads it twice by the candle. Then he looks at you for a long time.) She says you'd have words for me.", false, null,
                  // the words; then his scene (the letter into the fire, the chests: Cinematics.MarenLetterScene)
                  Ch("“The cage is empty. He holds the key. Three will knock at the high door.”", null, null, E(Custom, "c7_letter"))));
        }

        static Ashvale.Dialogue.DialogueGraph Runner() => Graph("dlg_ch7_runner",
            N("hi", "I carry bread and news between the hideouts — whatever the forest roads allow. Heading for the Greyspine, I hear? Keep to the high paths, and never light a fire where the valley can see it.", true, null,
              Ch("What's up in the mountains?", "up"), Ch("Thanks, Tam.", null)),
            N("up", "Snow, goats, and people who don't ask names. Some of them ran from the government years ago. They'll help you, if you let them.", false, null, Ch("I'll remember.", null)));

        static Ashvale.Dialogue.DialogueGraph Trader() => Graph("dlg_ch7_trader",
            N("hi", "Arrows, poison, dried meat — I trade what we've got. Don't look at me like that. I'm not one of the gentle ones. The government's men killed my brother on a road like yours.", true, null,
              Ch("I'm sorry.", "sorry"), Ch("Another time.", null)),
            N("sorry", "Don't be sorry. Be careful.", false, null, Ch("I will.", null)));

        static Ashvale.Dialogue.DialogueGraph Thief() => Graph("dlg_ch7_thief",
            N("hi", "You're {him}, aren't you? From the posters! I— sorry. I'm Sorrel. I ran from Vellmark when they started hanging pickpockets. They say you walked right out of the Pit.", true, null,
              Ch("Something like that.", "t2")),
            N("t2", "...I won't tell anyone. Not a soul. Promise.", false, null, Ch("I believe you, Sorrel.", null)));

        /// <summary>The fen fire (the user's idea, 2026-10-29): the night party's camp on the way north through the fen,
        /// and the fire that starts there (<see cref="FenFire"/>; its band across the region, the wind from the south).</summary>
        static void FenFireCamp(Transform t, List<Vector4> keepClear)
        {
            var camp = new Vector3(0f, 0f, -30f);
            keepClear.Add(new Vector4(camp.x, camp.z, 7f, 0f));
            Kit("FK_CampRing", t, camp, 0f, 1f);
            Solid(Kit("FK_LogPile", t, camp + new Vector3(3f, 0f, -2.2f), 70f, 0.9f), new Vector3(2.2f, 1.1f, 2.6f));
            Solid(Kit("FK_Tent", t, camp + new Vector3(-3.5f, 0f, 2.5f), 150f, 1f), new Vector3(2.2f, 1.4f, 2.6f));
            for (int i = 0; i < 3; i++) Kit("FK_Stump", t, camp + Quaternion.Euler(0f, 30f + i * 110f, 0f) * new Vector3(0f, 0f, 2.2f), i * 60f, 0.8f);
            var f = new GameObject("Fen Fire").AddComponent<FenFire>();
            f.transform.SetParent(t, false);
            f.camp = camp;
            f.bandMin = new Vector2(-60f, -36f); f.bandMax = new Vector2(60f, 40f);
        }

        /// <summary>A woodcutters' camp: a tent, a log pile, a chopping block, a fire ring and stumps round it.</summary>
        static void WoodcutterCamp(Transform parent, Vector3 at)
        {
            Solid(Kit("FK_Tent", parent, at + new Vector3(-3f, 0f, 2.5f), 160f, 1f), new Vector3(2.2f, 1.4f, 2.6f));
            Solid(Kit("FK_LogPile", parent, at + new Vector3(3.5f, 0f, -2f), 80f, 1f), new Vector3(2.2f, 1.1f, 2.6f));
            Kit("FK_Chopblock", parent, at + new Vector3(2f, 0f, 1.8f), 30f, 1f);
            Kit("FK_CampRing", parent, at, 0f, 1f);
            for (int i = 0; i < 4; i++) Kit("FK_Stump", parent, at + Quaternion.Euler(0f, 40f + i * 75f, 0f) * new Vector3(0f, 0f, 6f), i * 50f, 0.9f);
        }

        /// <summary>A cart on the road (the game's covered wagon and horse), driving the path (local points) to and fro.</summary>
        static void Cart(Transform parent, Vector3[] localPath, float startAt, bool backwards)
        {
            var go = new GameObject("Road Cart");
            go.transform.SetParent(parent, false);
            go.layer = interactLayer;
            var cart = go.AddComponent<RoadCart>();
            cart.path = System.Array.ConvertAll(localPath, q => parent.TransformPoint(q + new Vector3(0f, 0f, backwards ? -1.4f : 1.4f)));
            cart.startAt = startAt; cart.startBackwards = backwards;
            go.transform.position = cart.path[0];
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/Wagon.prefab");
            if (src != null)
            {
                var vis = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform);
                vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity;
                foreach (var c in vis.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            }
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(2.2f, 2.4f, 6f); bc.center = new Vector3(0f, 1.2f, 0f);
        }

        /// <summary>Where a region's animals live: a group wandering its points (or lying in wait at the first: a den,
        /// the reeds), some only by night (the wolves).</summary>
        static void Animals(Transform parent, HunterKind[] group, bool lair, bool nightOnly, params Vector3[] points)
        {
            var m = new GameObject("Animals " + string.Join("+", System.Array.ConvertAll(group, k => k.ToString()))).AddComponent<PatrolMarker>();
            m.transform.SetParent(parent, false); m.transform.localPosition = points[0];
            m.group = group; m.post = lair; m.nightOnly = nightOnly;
            foreach (var p in points) { var c = new GameObject("Point").transform; c.SetParent(m.transform, false); c.position = parent.TransformPoint(p); }
        }

        /// <summary>Wadeable water (breaks the hero's trail): an ellipse or a box of half-size h (m).</summary>
        static void Water(Transform parent, Vector3 local, Vector2 h, bool box)
        {
            var w = new GameObject("Water Area").AddComponent<WildwoodWater>();
            w.transform.SetParent(parent, false); w.transform.localPosition = local;
            w.halfSize = h; w.box = box;
            if (box) { var ws = w.gameObject.AddComponent<Ashvale.Audio.WaterSound>(); ws.half = h; }   // the river runs: you hear it from its banks
        }

        // ================================================================= hunters

        const string EnemyDir = "Assets/_Game/Data/Enemies/Wildwood";
        /// <summary>Where <see cref="Person"/> keeps its definitions (Chapter IX's roads have their own, stronger).</summary>
        static string enemyDir = EnemyDir;

        // (balance, 2026-10-29: the hunters' damage ×1.4, the hounds faster and harder, Varek 1000 HP and his hound 200)
        /// <summary>The hunters' enemy definitions (stand-in looks from the Vellmark people until step C8 makes their
        /// models) and how each hunts. Stronger than the hero coming out of the Pit: a fight usually means death.</summary>
        static List<HunterSpec> MakeHunters()
        {
            if (!AssetDatabase.IsValidFolder(EnemyDir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Wildwood");
            var list = new List<HunterSpec>();
            HunterSpec Add(HunterKind k, EnemyDefinition d, float sight, bool nose = false, bool caller = false, bool peaceful = false, int xp = 30)
            { var s = new HunterSpec { kind = k, def = d, sight = sight, torch = !nose, nose = nose, caller = caller, peaceful = peaceful, knockoutXp = xp }; list.Add(s); return s; }
            Add(HunterKind.Adventurer, Person("ww_adventurer", "Bounty Hunter", "V5_ww_adventurer", 170f, 22f, 4.1f, 4f, 40), 18f, xp: 35);
            var archer = Person("ww_archer", "Bounty Archer", "V5_ww_archer", 110f, 18f, 3.9f, 1f, 35);
            archer.isRanged = true; archer.attackRange = 14f; archer.projectileSpeed = 22f; archer.windup = 0.8f; archer.attackCooldown = 2f; EditorUtility.SetDirty(archer);
            Add(HunterKind.Archer, archer, 20f, xp: 35);
            Add(HunterKind.Volunteer, Person("ww_volunteer", "Village Volunteer", "V5_ww_volunteer", 60f, 8f, 4.0f, 0f, 12), 16f, caller: true, xp: 15);
            Add(HunterKind.Guard, Person("ww_guard", "Road Warden", "V5_ww_guard", 240f, 28f, 3.8f, 8f, 60), 18f, xp: 45);
            Add(HunterKind.Tracker, Person("ww_tracker", "Tracker", "V5_ww_tracker", 140f, 20f, 4.1f, 3f, 35), 18f, xp: 35);
            // the runner (the stars' tiers, 2026-11-10): light and fast, he runs as fast as the hero does (4.4 m/s x the chase's 1.6)
            Add(HunterKind.Runner, Person("ww_runner", "Bounty Runner", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_ww_runner.prefab") != null ? "V5_ww_runner" : "V5_ww_tracker", 105f, 17f, 4.4f, 0f, 35), 20f, xp: 35);
            var hound = Person("ww_hound", "Tracker's Hound", null, 70f, 14f, 7.6f, 0f, 20);   // faster than a running man (balance, 2026-10-29)
            hound.creature = CreatureKind.Jackal; hound.creatureModel = "Hound"; hound.color = new Color(0.42f, 0.32f, 0.22f); hound.attackRange = 1.1f; EditorUtility.SetDirty(hound);
            Add(HunterKind.Hound, hound, 10f, nose: true, xp: 20);
            Add(HunterKind.Traveller, Person("ww_traveller", "Traveller", "V5_ww_traveller", 50f, 3f, 3.6f, 0f, 0), 15f, peaceful: true, xp: 0);
            // the animals (step C9): they attack anyone near, hero or hunter (WildAnimal)
            HunterSpec Beast(HunterKind k, EnemyDefinition d) { var s2 = new HunterSpec { kind = k, def = d, animal = true, torch = false, knockoutXp = 0 }; list.Add(s2); return s2; }
            Beast(HunterKind.Wolf, Animal("ww_wolf", "Grey Wolf", CreatureKind.Jackal, "Wolf", new Color(0.36f, 0.38f, 0.43f), 75f, 9f, 5.4f, 12f, 25));
            var bear = Animal("ww_bear", "Brown Bear", CreatureKind.Jackal, "Bear", new Color(0.3f, 0.2f, 0.12f), 380f, 26f, 4.6f, 10f, 120);
            bear.attackRange = 1.9f; bear.windup = 0.8f; bear.knockback = 2f; bear.armor = 4f; EditorUtility.SetDirty(bear);
            Beast(HunterKind.Bear, bear);
            Beast(HunterKind.Boar, Animal("ww_boar", "Wild Boar", CreatureKind.Jackal, "Boar", new Color(0.25f, 0.19f, 0.14f), 130f, 15f, 5.6f, 6f, 35));
            // the deer (2026-11-10): game to hunt; it never attacks first, and bolts when he comes near (WildAnimal)
            var deer = Animal("ww_deer", "Red Deer", CreatureKind.Jackal, "Deer", new Color(0.55f, 0.36f, 0.2f), 60f, 6f, 5.0f, 0f, 15);
            deer.leashRange = 12f; deer.packAlertRadius = 0f; EditorUtility.SetDirty(deer);
            Beast(HunterKind.Deer, deer);
            var snake = Animal("ww_snake", "Fen Adder", CreatureKind.Snake, "Cobra", new Color(0.24f, 0.3f, 0.15f), 45f, 8f, 3.4f, 5f, 18);
            snake.poisonPerSecond = 3f; snake.poisonSeconds = 5f; snake.scale = 0.8f; EditorUtility.SetDirty(snake);
            Beast(HunterKind.Snake, snake);
            var spider = Animal("ww_spider", "Marsh Spider", CreatureKind.Spider, "Spider", new Color(0.2f, 0.18f, 0.15f), 55f, 8f, 4.6f, 8f, 20);
            spider.poisonPerSecond = 2f; spider.poisonSeconds = 4f; EditorUtility.SetDirty(spider);
            Beast(HunterKind.Spider, spider);
            AssetDatabase.SaveAssets();
            return list;
        }

        static EnemyDefinition Animal(string id, string name, CreatureKind kind, string model, Color c, float hp, float dmg, float speed, float aggro, int xp)
        {
            var d = Person(id, name, null, hp, dmg, speed, 0f, xp);
            d.creature = kind; d.creatureModel = model; d.color = c; d.aggroRange = aggro; d.leashRange = 35f; d.packAlertRadius = 10f;
            d.attackRange = 1.2f; d.knockback = 0.6f;
            EditorUtility.SetDirty(d);
            return d;
        }

        static EnemyDefinition Person(string id, string name, string visual, float hp, float dmg, float speed, float armor, int xp)
        {
            string path = enemyDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (d == null) { d = ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
            d.id = id; d.displayName = name;
            d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.aggroRange = 18f; d.leashRange = 60f; d.relentless = false;
            d.packAlertRadius = 18f; d.isRanged = false; d.attackDamage = dmg; d.attackRange = 1.3f; d.windup = 0.55f; d.recovery = 0.45f;
            d.attackCooldown = 1.3f; d.knockback = 0.5f; d.xp = xp; d.masteryKills = 40; d.lootTable = null; d.scale = 1f;
            d.creature = CreatureKind.None; d.creatureModel = null;
            d.visualPrefab = visual != null ? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + visual + ".prefab") : null;
            EditorUtility.SetDirty(d);
            return d;
        }

        static void Campfire(Transform parent, Vector3 at, int spot)
        {
            var g = Kit("FK_CampRing", parent, at, spot * 37f % 360f, 1f, false);
            if (g == null) g = BuilderUtil.Shape(PrimitiveType.Cylinder, "Campfire", parent, parent.TransformPoint(at), new Vector3(1.2f, 0.1f, 1.2f), mStone, false, null, false);
            g.name = "Hidden Camp " + spot;
            g.layer = interactLayer;
            var c = g.AddComponent<SphereCollider>(); c.radius = 1.0f; c.center = Vector3.up * 0.3f; c.isTrigger = false;
            var cf = g.AddComponent<WildwoodCampfire>(); cf.spot = spot;
            Kit("FK_LogPile", parent, at + new Vector3(2.2f, 0f, 1.4f), spot * 23f % 360f, 0.6f);
        }

                /// <summary>Each region's trees from the forest kit (name, weight, trunk radius): broadleaves and birches by the road,
        /// pines in the pinewood, dead trees and birches in the fen, the ancients among oaks and pines in the old wood.</summary>
        static readonly (string name, int weight, float trunk)[][] KitTrees =
        {
            new[] { ("FK_Oak", 4, 0.35f), ("FK_OakB", 4, 0.3f), ("FK_Birch", 3, 0.18f), ("FK_PineYoung", 1, 0.12f) },
            new[] { ("FK_Pine", 6, 0.2f), ("FK_PineYoung", 4, 0.12f), ("FK_Birch", 1, 0.18f) },
            new[] { ("FK_DeadTree", 4, 0.3f), ("FK_Birch", 3, 0.18f), ("FK_PineYoung", 2, 0.12f), ("FK_OakB", 1, 0.3f) },
            new[] { ("FK_AncientTree", 2, 1.3f), ("FK_Oak", 4, 0.35f), ("FK_Pine", 3, 0.2f) },
            new[] { ("FK_AncientTree", 2, 1.3f), ("FK_Oak", 3, 0.35f) },
        };

        static (string name, int weight, float trunk) PickTree(System.Random rng, int index)
        {
            var list = KitTrees[index - 1]; int sum = 0;
            foreach (var e in list) sum += e.weight;
            int r = rng.Next(sum);
            foreach (var e in list) { if (r < e.weight) return e; r -= e.weight; }
            return list[0];
        }

        /// <summary>The crown's collider (Wall layer, all of it above head height: it neither blocks the walk nor the
        /// hunters' sight): the camera's line to the hero hits it, and the whole tree ghosts (<see cref="OcclusionFader"/>).</summary>
        static void Canopy(GameObject tree, string kind)
        {
            Vector3 c; float r, h;
            switch (kind)
            {
                case "FK_Oak": c = new Vector3(0f, 6.2f, 0f); r = 3.0f; h = 0f; break;
                case "FK_OakB": c = new Vector3(0f, 5.2f, 0f); r = 2.5f; h = 0f; break;
                case "FK_Birch": c = new Vector3(0f, 7.0f, 0f); r = 1.6f; h = 4.4f; break;
                case "FK_Pine": c = new Vector3(0f, 8.0f, 0f); r = 2.4f; h = 10f; break;
                case "FK_PineYoung": c = new Vector3(0f, 3.9f, 0f); r = 1.4f; h = 3.6f; break;
                case "FK_AncientTree": c = new Vector3(0f, 12.8f, 0f); r = 6.0f; h = 0f; break;
                case "AK_StranglerFig": c = new Vector3(0f, 12.6f, 0f); r = 5.8f; h = 0f; break;   // Chapter XI's jungle (assault_kit.py)
                case "AK_RubberTree": c = new Vector3(0f, 6.0f, 0f); r = 3.0f; h = 0f; break;
                case "AK_Cecropia": c = new Vector3(0f, 5.5f, 0f); r = 1.8f; h = 0f; break;
                case "AK_Palm": c = new Vector3(0f, 8.4f, 0f); r = 3.0f; h = 0f; break;
                default: return;   // the dead trees are bare: nothing to hide behind
            }
            var g = new GameObject("Canopy"); g.transform.SetParent(tree.transform, false); g.transform.localPosition = c;
            g.layer = wallLayer; g.isStatic = true;
            if (h <= 0f) g.AddComponent<SphereCollider>().radius = r;
            else { var cap = g.AddComponent<CapsuleCollider>(); cap.radius = r; cap.height = h; }
            tree.AddComponent<OcclusionGroup>();
        }

        /// <summary>The fen fire's band (local; <see cref="FenFire"/>): a tree in it gets its burnt-out model as an
        /// inactive "Charred" child, shown when its ground has burnt (<see cref="FenFireLook"/>).</summary>
        static void CharredTwin(GameObject tree, string kind, Vector3 local)
        {
            if (Mathf.Abs(local.x) > 61f || local.z < -37f || local.z > 41f) return;
            string name = "FK_Charred" + kind.Substring(3);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/" + name + ".fbx") == null) return;
            var twin = Kit(name, tree.transform, Vector3.zero, 0f, 1f, false);
            if (twin == null) return;   // (not every kind has one: the band's are the fen's four)
            twin.name = "Charred";
            twin.SetActive(false);
        }

        static void Trees(Transform parent, int index, List<Vector3[]> paths, List<Vector4> keepClear, int count = 0)
        {
            var f = new GameObject("Trees").transform; f.SetParent(parent, false);
            var rng = new System.Random(7000 + index);
            int want = count > 0 ? count : index == WildwoodStory.Marsh ? 420 : index == WildwoodStory.Village ? 260 : index == WildwoodStory.OldForest ? 520 : 700, n = 0;
            for (int i = 0; i < want * 6 && n < want; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (Half - 3f), 0f, (float)(rng.NextDouble() * 2 - 1) * (Half - 3f));
                var kind = PickTree(rng, index);
                bool giant = kind.name == "FK_AncientTree";
                if (Blocked(p, paths, keepClear, (index == WildwoodStory.Road ? 5f : 2.5f) + (giant ? 3f : 0f))) continue;
                float scale = 0.8f + (float)rng.NextDouble() * 0.45f;
                var tree = Kit(kind.name, f, p, (float)rng.NextDouble() * 360f, scale);
                if (tree == null) continue;
                // the trunk stands in the way (the NavMesh goes round it)
                var trunk = new GameObject("Trunk"); trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = Vector3.up * 1.5f;
                trunk.layer = wallLayer; trunk.isStatic = true;
                var cc = trunk.AddComponent<CapsuleCollider>(); cc.radius = kind.trunk + 0.15f; cc.height = 3f;
                Canopy(tree, kind.name);
                if (index == WildwoodStory.Marsh) CharredTwin(tree, kind.name, p);
                n++;
            }
            // fallen logs and stumps
            for (int i = 0, k = 0; i < 300 && k < 24; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (Half - 6f), 0f, (float)(rng.NextDouble() * 2 - 1) * (Half - 6f));
                if (Blocked(p, paths, keepClear, 3f)) continue;
                bool log = rng.NextDouble() < 0.45;
                var g = Kit(log ? "FK_FallenLog" : "FK_Stump", f, p, (float)rng.NextDouble() * 360f, 0.9f + (float)rng.NextDouble() * 0.3f);
                if (g != null && log) Solid(g, new Vector3(4.6f, 0.7f, 0.8f));
                k++;
            }
            // undergrowth: bushes and tall grass (cover, step B4), ferns, flowers, mushrooms; reeds in the fen
            string[] cover = index == WildwoodStory.Marsh ? new[] { "FK_Reeds", "FK_Bush", "FK_TallGrass", "FK_BushThick", "FK_Cattails" }
                           : new[] { "FK_Bush", "FK_BushThick", "FK_TallGrass", "FK_TallGrass", "FK_Bush" };
            for (int i = 0, b = 0; i < 1800 && b < 260; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (Half - 3f), 0f, (float)(rng.NextDouble() * 2 - 1) * (Half - 3f));
                if (Blocked(p, paths, keepClear, 1.5f)) continue;
                string k = cover[rng.Next(cover.Length)];
                float sc = 0.9f + (float)rng.NextDouble() * 0.35f;
                var plant = Kit(k, f, p, (float)rng.NextDouble() * 360f, sc);
                if (plant == null) continue;
                b++;
                // a bush, a stand of tall grass or reeds hides him; a thick bush is big enough to lie in and sleep
                var c = new GameObject("Cover").AddComponent<WildwoodCover>();
                c.transform.SetParent(f, false); c.transform.localPosition = p;
                c.thick = k == "FK_BushThick";
                c.radius = (c.thick ? 2.0f : k == "FK_Bush" ? 1.1f : k == "FK_Cattails" ? 0.7f : 1.0f) * sc;
                if (c.thick)
                {
                    c.gameObject.layer = interactLayer;
                    var s2 = c.gameObject.AddComponent<SphereCollider>(); s2.radius = c.radius * 0.8f; s2.center = Vector3.up * 0.6f;
                }
            }
            string[] small = { "FK_Fern", "FK_Fern", "FK_Flowers", "FK_Mushrooms" };
            for (int i = 0, d = 0; i < 900 && d < 220; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (Half - 3f), 0f, (float)(rng.NextDouble() * 2 - 1) * (Half - 3f));
                if (Blocked(p, paths, keepClear, 1.2f)) continue;
                string k = index == WildwoodStory.Marsh && rng.NextDouble() < 0.6 ? "FK_Reeds" : small[rng.Next(small.Length)];
                if (Kit(k, f, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.5f) != null) d++;
            }
            Growth(parent, index, paths, keepClear);
            // rocks: big ones stand in the way
            string[] rocks = { "FK_Rock", "FK_RockB", "FK_Boulder", "FK_Stones" };
            for (int i = 0; i < 46; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * (Half - 6f), 0f, (float)(rng.NextDouble() * 2 - 1) * (Half - 6f));
                if (Blocked(p, paths, keepClear, 3f)) continue;
                string k = rocks[rng.Next(rocks.Length)];
                float sc = 0.8f + (float)rng.NextDouble() * 0.6f;
                var rock = Kit(k, f, p, (float)rng.NextDouble() * 360f, sc);
                if (rock == null || k == "FK_Stones") continue;
                Solid(rock, k == "FK_Boulder" ? new Vector3(3.6f, 2.4f, 3.0f) : new Vector3(1.4f, 1f, 1.2f));
            }
        }

                static bool Blocked(Vector3 p, List<Vector3[]> paths, List<Vector4> keepClear, float pathMargin)
        {
            foreach (var k in keepClear) { float dx = p.x - k.x, dz = p.z - k.y; if (dx * dx + dz * dz < k.z * k.z) return true; }
            foreach (var path in paths)
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    Vector3 a = path[i], b = path[i + 1], ab = b - a; ab.y = 0f;
                    float tt = Mathf.Clamp01(Vector3.Dot(new Vector3(p.x - a.x, 0f, p.z - a.z), ab) / Mathf.Max(0.01f, ab.sqrMagnitude));
                    Vector3 q = a + ab * tt;
                    if ((new Vector3(p.x - q.x, 0f, p.z - q.z)).magnitude < pathMargin) return true;
                }
            return false;
        }

        /// <summary>A flat strip (a road, the river) from a to b (local), width w.</summary>
        static void Strip(Transform parent, string name, Vector3 a, Vector3 b, float w, Material m, bool collide)
        {
            Vector3 d = b - a; float len = new Vector3(d.x, 0f, d.z).magnitude;
            var g = BuilderUtil.Shape(PrimitiveType.Cube, name, parent, (a + b) * 0.5f, new Vector3(w, 0.02f, len + w * 0.5f), m, collide,
                Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f), true);
            g.isStatic = true;
        }

        static GameObject Place(string fbx, Transform parent, Vector3 worldPos, float yaw, float height, bool isStatic = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + fbx + ".fbx");
            if (src == null) { Debug.LogWarning("[Wildwood] missing " + fbx); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = worldPos; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); go.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, bb.size.y)); }
            go.isStatic = isStatic; return go;
        }

        static GameObject Box(string name, Transform parent, Vector3 localPos, Vector3 size, Material m, int layer)
        {
            var g = BuilderUtil.Shape(PrimitiveType.Cube, name, parent, localPos, size, m, true, null, true);
            if (m == null) g.GetComponent<Renderer>().enabled = false;
            g.layer = layer; g.isStatic = true; return g;
        }

        static void Spawn(Transform parent, string id, Vector3 localAt, float yaw)
        {
            var sp = new GameObject("Spawn - " + id).AddComponent<SpawnPoint>(); sp.id = id; sp.transform.SetParent(parent, false);
            sp.transform.localPosition = localAt + Vector3.up * 0.1f; sp.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
    }
}
