using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Homestead;
using Ashvale.Items;
using Ashvale.Quests;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter 0: the homestead in the forest (Scenes/Chapter0 Homestead/Homestead.unity) and the tutorial's data —
    /// the quest chain "Itchy Feet", the cellar's two spellbooks, the harness and the whistle. Menu: Ashvale/Build Chapter 0.
    /// The clearing is closed by a hidden ring; everything the tutorial clicks is a HomesteadThing with an id the
    /// HomesteadManager understands. Positions: HomesteadMap.
    /// </summary>
    public static class HomesteadBuilder
    {
        const string SceneDir = "Assets/_Game/Scenes/Chapter0 Homestead", ScenePath = SceneDir + "/Homestead.unity";
        const string MatDir = "Assets/_Game/Materials/Homestead", ItemDir = "Assets/_Game/Data/Items", QuestDir = "Assets/_Game/Data/Quests", SkillDir = "Assets/_Game/Data/Skills";
        const string Nature = "Assets/_Game/Art/Kenney/Nature/";
        static readonly string[] Trees = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_pineRoundA", "tree_pineRoundC", "tree_pineTallB", "tree_default_dark", "tree_oak_dark", "tree_pineTallA" };

        static Material mGrass, mDirt, mPlaster, mPlanks, mRoof, mStone, mWood, mDark, mWater, mHorse, mSack;
        static int groundLayer, wallLayer, interactLayer, enemyLayer;
        static Transform root;
        static HomesteadManager mgr;

        [MenuItem("Ashvale/Build Chapter 0 (homestead scene + tutorial data)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Homestead] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable"); enemyLayer = LayerMask.NameToLayer("Enemy");
            BuildData();
            Materials();
            var scene = BuilderUtil.NewEmptyScene();

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.3f; sun.color = new Color(1f, 0.96f, 0.88f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, 35f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.45f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 150f; RenderSettings.fogColor = new Color(0.55f, 0.65f, 0.6f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = 35f;
            dso.FindProperty("dayIntensity").floatValue = 1.3f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.45f, 0.52f, 0.45f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.03f, 0.04f, 0.06f);
            dso.FindProperty("skyDay").colorValue = new Color(0.6f, 0.74f, 0.82f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.85f, 0.55f, 0.4f);
            dso.FindProperty("skyNight").colorValue = new Color(0.02f, 0.025f, 0.05f);
            dso.FindProperty("fogStart").floatValue = 60f;
            dso.FindProperty("fogEnd").floatValue = 150f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var rootGo = new GameObject("Homestead");
            root = rootGo.transform;
            var surface = rootGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            mgr = new GameObject("Homestead Manager").AddComponent<HomesteadManager>();

            Ground();
            Forest();
            House();
            Cellar();
            Yard();
            StableAndMeadow();
            PondAndPier();
            Odds();
            Road();

            Spawn(GameSession.ArriveChapter0, HomesteadMap.Bed + new Vector3(0f, 0f, -1.3f), 180f);
            Spawn("gallery_homestead", HomesteadMap.Door + new Vector3(0f, 0f, -3f), 0f);

            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Chapter0 Homestead")) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter0 Homestead");
            string navPath = SceneDir + "/NavMesh-Homestead.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            HomesteadDressing.Apply(root);   // the Blender props over the stand-in boxes (after the bake: they carry no colliders)
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Homestead] scene built: " + ScenePath);
        }

        // ================================================================= data

        static void BuildData()
        {
            var items = new List<ItemDefinition>();
            ItemDefinition Book(string id, string skillId, string name, string desc, Color c)
            {
                var sk = FindSkill(skillId);
                var d = Item(id); d.displayName = name; d.category = ItemCategory.SkillBook; d.description = desc; d.value = 60; d.weight = 0.8f; d.iconColor = c; d.maxStack = 1;
                d.shortLabel = "SB"; d.slot = EquipSlot.None; d.teachesSkill = sk; d.icon = Icon(id);
                items.Add(d); return d;
            }
            Book("item_book_skill_fireball_1", "skill_fireball_1", "Old Spellbook: Fireball", "Your grandmother's. The pages are scorched at the corners, which seems like a good sign. Read it, then open the spellbook (K) and put it on Q.", new Color(1f, 0.5f, 0.2f));
            Book("item_book_skill_chainlightning_1", "skill_chainlightning_1", "Old Spellbook: Chain Lightning", "Under the first book, a thinner one that smells of thunderstorms.", new Color(0.6f, 0.75f, 1f));
            var harness = Item("item_horse_harness"); harness.displayName = "Horse Harness"; harness.category = ItemCategory.Misc; harness.description = "Collar, traces and reins, oiled last winter. Use it on the horse once she's called, and she'll stand to the cart.";
            harness.value = 40; harness.weight = 3f; harness.iconColor = new Color(0.5f, 0.32f, 0.18f); harness.maxStack = 1; harness.shortLabel = "HA"; harness.slot = EquipSlot.None; harness.icon = Icon("item_horse_harness"); items.Add(harness);
            var whistle = Item("item_horse_whistle"); whistle.displayName = "Horse Whistle"; whistle.category = ItemCategory.Misc; whistle.description = "A bone whistle on a thong. One note and she comes — if she can hear it, and if she feels like it. Use it from the bag in the meadow.";
            whistle.value = 5; whistle.weight = 0.1f; whistle.iconColor = new Color(0.9f, 0.85f, 0.7f); whistle.maxStack = 1; whistle.shortLabel = "WH"; whistle.slot = EquipSlot.None; whistle.icon = Icon("item_horse_whistle"); items.Add(whistle);
            // new items made from an existing one's numbers and icon; the pond's trout from the herring, cooked at the fire pit for supper
            ItemDefinition CopyOf(string id, string fromId, string name, string desc)
            {
                var src = AssetDatabase.LoadAssetAtPath<ItemDefinition>(ItemDir + "/" + fromId + ".asset");
                var d = Item(id);
                if (src != null) EditorUtility.CopySerialized(src, d);
                d.name = id; d.id = id; d.displayName = name; d.description = desc; d.iconColor = new Color(0.62f, 0.66f, 0.5f);
                items.Add(d); return d;
            }
            var troutCooked = CopyOf(HomesteadManager.TroutCookedId, "item_fish_herring_cooked", "Cooked Trout", "Pond trout, crisp skin, done over the fire pit the way you've done it a hundred evenings.");
            var troutRaw = CopyOf(HomesteadManager.TroutRawId, "item_fish_herring_raw", "Raw Trout", "A speckled pond trout. Cook it at the fire pit before you eat it.");
            troutRaw.cooksInto = troutCooked; troutCooked.cooksInto = null;
            // the berry bush by the garden: a handful of food, smaller than an apple
            var berries = CopyOf(HomesteadManager.BerriesId, "item_red_apple", "Wild Berries", "Blackberries from the bush by the garden, the ones the birds missed. A small handful of food.");
            berries.iconColor = new Color(0.45f, 0.25f, 0.55f); berries.restoreHunger *= 0.5f; berries.value = Mathf.Max(1, berries.value / 2);
            BuildWolf();

            var quests = new List<QuestDefinition>
            {
                Quest(HomesteadManager.QWake, "Itchy Feet: Up", "Another morning on the homestead. Get out of bed — click where you want to go, turn the camera with Z and X, and click things to use them.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FWoke, 1, "Get up (click the bed)")),
                Quest(HomesteadManager.QBreakfast, "Itchy Feet: Breakfast", "Nothing gets done on an empty stomach. The pantry is by the stove; eat from your bag (I) and watch the hunger bar fill.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FAte, 1, "Take bread from the pantry and eat it")),
                Quest(HomesteadManager.QCellar, "Itchy Feet: The Dark Cellar", "Grandmother's chest is in the cellar under the yard, and the cellar is pitch black. The old torch is in your bag.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FTorch, 1, "Go down the hatch and equip the torch (I)"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FChest, 1, "Open the chest")),
                Quest(HomesteadManager.QSpellbook, "Itchy Feet: The Old Spellbook", "Two spellbooks, and a body that has done nothing but chores for years. Read the books (I), open the spellbook (K) and put Fireball on Q. Then open your character sheet (C) and spend your points: every skill up to 5.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FSlotted, 1, "Put Fireball on Q (read the book, then K)"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FSharp, 1, "Sharpen your skills: raise every skill to 5 (C)")),
                Quest(HomesteadManager.QPractice, "Itchy Feet: Practice", "The training dummy in the yard has taken worse. Click it to swing at it, then cast Fireball (Q) at it.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FHit, 1, "Hit the dummy with your sword"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FCast, 1, "Cast Fireball at the dummy (Q)")),
                Quest(HomesteadManager.QChores, "Itchy Feet: Chores Before Evening", "If you're really going, the day's work still wants doing — in any order. The harness hangs in the stable; the apple tree is by the garden; the horse is in her meadow.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FHarness, 1, "Take the harness from the stable"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FApples, 1, "Pick apples"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FHorse, 1, "Visit the horse in the meadow")),
                Quest(HomesteadManager.QSupper, "Itchy Feet: Supper From the Pond", "Supper won't catch itself. Grandfather's old rod lives at the end of the pier: click the pier end to fish, then cook the catch at the fire pit on the shore.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FFished, 1, "Catch a fish from the pier"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FCooked, 1, "Cook it at the fire pit")),
                Quest(HomesteadManager.QWolves, "Itchy Feet: Wolves at Dusk", "Wolves out of the forest, and they want the horse. Drive them off — if she goes down, it all starts again.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FWolves, 1, "Protect your horse from the wolves")),
                Quest(HomesteadManager.QBedtime, "Itchy Feet: One Last Night", "Dusk. One more night in your own bed.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FSlept, 1, "Sleep in your bed")),
                Quest(HomesteadManager.QDeparture, "Itchy Feet: Hitch and Go", "The whistle is by the door. Call her from the meadow, harness her, and that's the quiet life over.", "",
                      Obj(ObjectiveKind.Flag, HomesteadManager.FCalled, 1, "Call the horse with the whistle (I, in the meadow)"),
                      Obj(ObjectiveKind.Flag, HomesteadManager.FHitched, 1, "Harness her (click the horse)")),
            };
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var so = new SerializedObject(db);
            Append(so.FindProperty("items"), items.ToArray());
            Append(so.FindProperty("quests"), quests.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        const string WolfPath = "Assets/_Game/Data/Enemies/Wolf.asset";

        /// <summary>Chapter 0's wolves: a Jackal's body in grey (until the Blender wolf exists at Resources/Creatures/Wolf),
        /// weak enough for a level-1 hero with a sword and a Fireball, no XP (the hero stays level 1 in Chapter 0).</summary>
        static AI.EnemyDefinition BuildWolf()
        {
            var w = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>(WolfPath);
            if (w == null)
            {
                w = ScriptableObject.CreateInstance<AI.EnemyDefinition>();
                var jackal = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>("Assets/_Game/Data/Enemies/Jackal.asset");
                if (jackal != null) EditorUtility.CopySerialized(jackal, w);
                AssetDatabase.CreateAsset(w, WolfPath);
            }
            w.name = "Wolf"; w.id = "enemy_wolf"; w.displayName = "Grey Wolf"; w.tags = CreatureTag.Beast;
            w.maxHealth = 60f; w.armor = 1f; w.attackDamage = 7f; w.moveSpeed = 5.2f; w.aggroRange = 16f; w.leashRange = 80f; w.relentless = true;
            w.packAlertRadius = 12f; w.xp = 0; w.lootTable = null;
            w.creature = AI.CreatureKind.Jackal; w.creatureModel = WolvesAtDusk.WolfModel; w.color = WolvesAtDusk.WolfGrey; w.scale = 1.15f;
            EditorUtility.SetDirty(w);
            return w;
        }

        static Skills.SkillDefinition FindSkill(string id)
        {
            foreach (var g in AssetDatabase.FindAssets("t:SkillDefinition", new[] { SkillDir })) { var s = AssetDatabase.LoadAssetAtPath<Skills.SkillDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (s != null && s.id == id) return s; }
            return null;
        }
        static Sprite Icon(string id) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Resources/Icons/" + id + ".png");
        static ItemDefinition Item(string id)
        {
            string p = ItemDir + "/" + id + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(p);
            if (d == null) { d = ScriptableObject.CreateInstance<ItemDefinition>(); AssetDatabase.CreateAsset(d, p); }
            d.id = id; EditorUtility.SetDirty(d); return d;
        }
        static QuestDefinition Quest(string id, string title, string desc, string hint, params QuestObjective[] objectives)
        {
            string path = QuestDir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.main = true; q.giver = ""; q.description = desc; q.turnInHint = hint; q.requires = ""; q.requiresFlag = "";
            q.reward = new QuestReward { gold = 0, xp = 0, rankPoints = 0, item = null, itemCount = 1 }; q.objectives = objectives; q.endsChapter = false;
            EditorUtility.SetDirty(q); return q;
        }
        static QuestObjective Obj(ObjectiveKind kind, string key, int count, string text) => new QuestObjective { kind = kind, key = key, count = count, text = text };
        static void Append(SerializedProperty arr, Object[] items)
        {
            var have = new HashSet<Object>();
            for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var it in items) { if (it == null || have.Contains(it)) continue; arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = it; }
        }

        // ================================================================= materials and primitives

        static void Materials()
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Homestead");
            mGrass = Mat("HS Grass", new Color(0.36f, 0.52f, 0.26f)); mDirt = Mat("HS Dirt", new Color(0.45f, 0.36f, 0.25f)); mPlaster = Mat("HS Plaster", new Color(0.82f, 0.76f, 0.64f));
            mPlanks = Mat("HS Planks", new Color(0.55f, 0.4f, 0.25f)); mRoof = Mat("HS Roof", new Color(0.4f, 0.26f, 0.18f)); mStone = Mat("HS Stone", new Color(0.5f, 0.5f, 0.48f));
            mWood = Mat("HS Wood", new Color(0.42f, 0.3f, 0.18f)); mDark = Mat("HS Dark", new Color(0.12f, 0.1f, 0.09f)); mHorse = Mat("HS Horse", new Color(0.42f, 0.26f, 0.15f)); mSack = Mat("HS Sack", new Color(0.7f, 0.62f, 0.45f));
            mWater = Mat("HS Water", new Color(0.2f, 0.35f, 0.45f, 0.75f), 0.9f, true);
        }

        static Material Mat(string name, Color c, float smooth = 0.15f, bool transparent = false)
        {
            string p = MatDir + "/" + name.Replace(' ', '_') + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            if (transparent) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
            EditorUtility.SetDirty(m); return m;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, float yaw = 0f, bool collide = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = size; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (m != null) g.GetComponent<Renderer>().sharedMaterial = m; else g.GetComponent<Renderer>().enabled = false;
            if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.layer = layer; g.isStatic = true; return g;
        }
        static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, bool collide = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = new Vector3(size.x, size.y / 2f, size.z);
            g.GetComponent<Renderer>().sharedMaterial = m; if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>());
            g.layer = layer; g.isStatic = true; return g;
        }
        static GameObject Place(string fbx, Transform parent, Vector3 pos, float yaw, float height, bool isStatic = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Nature + fbx + ".fbx");
            if (src == null) { Debug.LogWarning("[Homestead] missing " + fbx); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); go.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, b.size.y)); }
            go.isStatic = isStatic; return go;
        }
        static HomesteadThing Thing(GameObject go, string id, string label, float range = 2.4f)
        {
            go.layer = interactLayer;
            if (go.GetComponent<Collider>() == null) { var bc = go.AddComponent<BoxCollider>(); if (LocalBounds(go, out var b)) { bc.center = b.center; bc.size = b.size; } }
            var t = go.AddComponent<HomesteadThing>(); t.id = id; t.label = label; t.range = range; return t;
        }

        /// <summary>The renderers' bounds in the object's own space (its rotation and scale taken out). World bounds run
        /// back through InverseTransformVector gave turned objects negative or zero box sizes (the parked cart, the
        /// harness peg, the cellar chest: "BoxCollider does not support negative scale or size").</summary>
        static bool LocalBounds(GameObject go, out Bounds local)
        {
            local = default; bool any = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = go.transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { local = new Bounds(p, Vector3.zero); any = true; } else local.Encapsulate(p);
                }
            }
            return any;
        }
        static void Spawn(string id, Vector3 at, float yaw)
        {
            var sp = new GameObject("Spawn - " + id).AddComponent<SpawnPoint>(); sp.id = id; sp.transform.SetParent(root, false);
            sp.transform.position = at + Vector3.up * 0.1f; sp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
        /// <summary>A fence line of Kenney pieces with an invisible wall under it (the pieces have no colliders).</summary>
        static void Fence(Transform parent, Vector3 a, Vector3 b, float gapAt = -1f, float gapW = 0f)
        {
            Vector3 d = b - a; float len = d.magnitude; Vector3 dir = d / len; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            const float piece = 2f;
            for (float x = 0f; x < len - 0.1f; x += piece)
            {
                float mid = x + piece / 2f;
                if (gapAt >= 0f && Mathf.Abs(mid - gapAt) < gapW / 2f) continue;
                Place("fence_simple", parent, a + dir * mid, yaw + 90f, 1.1f);
                Box("Fence Wall", parent, a + dir * mid + Vector3.up * 0.6f, new Vector3(0.2f, 1.2f, Mathf.Min(piece, len - x)), null, wallLayer, yaw);
            }
        }

        // ================================================================= the clearing

        static void Ground()
        {
            var g = new GameObject("Ground").transform; g.SetParent(root, false);
            var meadow = GameObject.CreatePrimitive(PrimitiveType.Plane); meadow.name = "Grass"; meadow.transform.SetParent(g, false);
            meadow.transform.localScale = new Vector3(26f, 1f, 26f);   // 260 m
            meadow.GetComponent<Renderer>().sharedMaterial = mGrass; meadow.layer = groundLayer; meadow.isStatic = true;
            // the hidden ring at the edge of the clearing: the forest is solid as far as the hero is concerned
            const int seg = 48; float r = HomesteadMap.ClearingRadius;
            for (int i = 0; i < seg; i++)
            {
                float deg = (i + 0.5f) * 360f / seg;
                Vector3 p = new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, 1.5f, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
                Box("Ring", g, p, new Vector3(2f * Mathf.PI * r / seg + 0.3f, 3f, 2f), null, wallLayer, deg);
            }
        }

        static void Forest()
        {
            var f = new GameObject("Forest").transform; f.SetParent(root, false);
            var rng = new System.Random(7); int n = 0;
            Vector3 roadDir = (HomesteadMap.RoadForest - HomesteadMap.RoadBend).normalized;
            for (int i = 0; i < 6000 && n < 900; i++)
            {
                float a = (float)rng.NextDouble() * 360f, rr = HomesteadMap.ClearingRadius - 4f + (float)rng.NextDouble() * (HomesteadMap.ForestOuter - HomesteadMap.ClearingRadius + 4f);
                var p = new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * rr, 0f, Mathf.Cos(a * Mathf.Deg2Rad) * rr);
                // the road keeps a corridor through the trees
                Vector3 toP = p - HomesteadMap.RoadBend; float along = Vector3.Dot(toP, roadDir); float off = (toP - roadDir * along).magnitude;
                if (along > -8f && off < 5f) continue;
                Vector3 toCellar = p - HomesteadMap.Cellar; toCellar.y = 0f; if (toCellar.sqrMagnitude < 9f * 9f) continue;   // the cellar room stands out there
                float density = Mathf.Clamp01((rr - HomesteadMap.ClearingRadius + 6f) / 20f) * 0.85f + 0.15f;
                if (rng.NextDouble() > density) continue;
                if (Place(Trees[rng.Next(Trees.Length)], f, p, (float)rng.NextDouble() * 360f, 7f + (float)rng.NextDouble() * 6f) != null) n++;
            }
            // a few trees inside the clearing too, and bushes along its edge
            foreach (var p in new[] { new Vector3(-24f, 0f, 20f), new Vector3(20f, 0f, -14f), new Vector3(-38f, 0f, 4f), new Vector3(12f, 0f, 34f), new Vector3(-6f, 0f, -34f) })
                Place(Trees[rng.Next(Trees.Length)], f, p, (float)rng.NextDouble() * 360f, 9f);
            for (int i = 0; i < 70; i++)
            {
                float a = (float)rng.NextDouble() * 360f, rr = HomesteadMap.ClearingRadius - 6f + (float)rng.NextDouble() * 5f;
                Place(rng.NextDouble() < 0.5 ? "plant_bush" : "plant_bushLarge", f, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * rr, 0f, Mathf.Cos(a * Mathf.Deg2Rad) * rr), (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble());
            }
        }

        static void House()
        {
            var h = new GameObject("House").transform; h.SetParent(root, false);
            float W = HomesteadMap.HouseW, D = HomesteadMap.HouseD, H = HomesteadMap.HouseH, T = HomesteadMap.WallT;
            Vector3 c = HomesteadMap.House;
            const float gap = 1.8f, doorH = 2.4f;
            Box("Floor", h, c + new Vector3(0f, -0.05f, 0f), new Vector3(W, 0.12f, D), mPlanks, groundLayer);
            Box("Wall Back", h, c + new Vector3(0f, H / 2f, D / 2f - T / 2f), new Vector3(W, H, T), mPlaster, wallLayer);
            Box("Wall Left", h, c + new Vector3(-W / 2f + T / 2f, H / 2f, 0f), new Vector3(T, H, D), mPlaster, wallLayer);
            Box("Wall Right", h, c + new Vector3(W / 2f - T / 2f, H / 2f, 0f), new Vector3(T, H, D), mPlaster, wallLayer);
            float side = (W - gap) / 2f;
            Box("Wall Front L", h, c + new Vector3(-gap / 2f - side / 2f, H / 2f, -D / 2f + T / 2f), new Vector3(side, H, T), mPlaster, wallLayer);
            Box("Wall Front R", h, c + new Vector3(gap / 2f + side / 2f, H / 2f, -D / 2f + T / 2f), new Vector3(side, H, T), mPlaster, wallLayer);
            Box("Lintel", h, c + new Vector3(0f, doorH + (H - doorH) / 2f, -D / 2f + T / 2f), new Vector3(gap, H - doorH, T), mPlaster, wallLayer);
            Box("Doorstep", h, c + new Vector3(0f, -0.08f, -D / 2f - 0.6f), new Vector3(gap + 0.8f, 0.16f, 1.2f), mStone, groundLayer);
            // the roof: two slopes meeting over the ridge (no collider inside; the camera looks down into the rooms)
            float ridge = H + 2.2f, half = W / 2f + 0.5f, slope = Mathf.Sqrt(half * half + (ridge - H) * (ridge - H));
            float pitch = Mathf.Atan2(ridge - H, half) * Mathf.Rad2Deg;
            // (Wall layer with colliders: the camera's OcclusionFader ghosts what it hits between it and the hero; they sit above head height so the bake ignores them)
            var rl = Box("Roof L", h, c + new Vector3(-half / 2f, (H + ridge) / 2f, 0f), new Vector3(slope, 0.18f, D + 1f), mRoof, wallLayer); rl.transform.rotation = Quaternion.Euler(0f, 0f, -pitch);
            var rr = Box("Roof R", h, c + new Vector3(half / 2f, (H + ridge) / 2f, 0f), new Vector3(slope, 0.18f, D + 1f), mRoof, wallLayer); rr.transform.rotation = Quaternion.Euler(0f, 0f, pitch);
            var roofGroup = new GameObject("Roof Group"); roofGroup.transform.SetParent(h, false); rl.transform.SetParent(roofGroup.transform, true); rr.transform.SetParent(roofGroup.transform, true);
            roofGroup.AddComponent<OcclusionGroup>();
            var chimney = Box("Chimney", h, c + new Vector3(3.2f, H + 1.2f, 0.2f), new Vector3(0.8f, 3f, 0.8f), mStone, wallLayer); chimney.transform.SetParent(roofGroup.transform, true);
            DressHouse(h, roofGroup.transform);
            // furniture: the bed, the pantry, the stove, the table
            var bed = new GameObject("Bed"); bed.transform.SetParent(h, false); bed.transform.position = HomesteadMap.Bed;
            Box("Frame", bed.transform, HomesteadMap.Bed + new Vector3(0f, 0.25f, 0f), new Vector3(1.3f, 0.5f, 2.2f), mWood, wallLayer);
            Box("Mattress", bed.transform, HomesteadMap.Bed + new Vector3(0f, 0.58f, 0f), new Vector3(1.2f, 0.18f, 2.1f), mSack, 0, 0f, false);
            Box("Pillow", bed.transform, HomesteadMap.Bed + new Vector3(0f, 0.72f, 0.8f), new Vector3(0.8f, 0.14f, 0.45f), mPlaster, 0, 0f, false);
            Thing(bed, "bed", "Your bed", 2.6f).standAt = new Vector3(0f, 0f, -1.4f);
            var pantry = Box("Pantry", h, HomesteadMap.Pantry + new Vector3(0f, 1.0f, 0f), new Vector3(1.4f, 2.0f, 0.7f), mWood, wallLayer);
            Thing(pantry, "pantry", "The pantry", 2.4f);
            Box("Stove", h, HomesteadMap.Stove + new Vector3(0f, 0.55f, 0f), new Vector3(1.2f, 1.1f, 0.9f), mDark, wallLayer);
            Box("Table", h, HomesteadMap.Table + new Vector3(0f, 0.72f, 0f), new Vector3(1.6f, 0.08f, 0.9f), mWood, wallLayer);
            Box("Table Leg", h, HomesteadMap.Table + new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.5f), mWood, 0, 0f, false);
        }

        static void Cellar()
        {
            var cl = new GameObject("Cellar").transform; cl.SetParent(root, false);
            Vector3 c = HomesteadMap.Cellar; float W = HomesteadMap.CellarW, D = HomesteadMap.CellarD, H = HomesteadMap.CellarH, T = 0.3f;
            Box("Cellar Floor", cl, c + new Vector3(0f, -0.05f, 0f), new Vector3(W, 0.1f, D), mStone, groundLayer);
            Box("Cellar Wall N", cl, c + new Vector3(0f, H / 2f, D / 2f + T / 2f), new Vector3(W + 2f * T, H, T), mStone, wallLayer);
            Box("Cellar Wall S", cl, c + new Vector3(0f, H / 2f, -D / 2f - T / 2f), new Vector3(W + 2f * T, H, T), mStone, wallLayer);
            Box("Cellar Wall W", cl, c + new Vector3(-W / 2f - T / 2f, H / 2f, 0f), new Vector3(T, H, D), mStone, wallLayer);
            Box("Cellar Wall E", cl, c + new Vector3(W / 2f + T / 2f, H / 2f, 0f), new Vector3(T, H, D), mStone, wallLayer);
            var roof = Box("Cellar Roof", cl, c + new Vector3(0f, H + T / 2f, 0f), new Vector3(W + 2f * T, T, D + 2f * T), mDark, 0, 0f, false);   // (hidden while inside, see the manager)
            mgr.CellarRoof = roof;   // hidden while the hero is down there (the camera looks down into the room)
            var chest = Dungeon.KitProps.Spawn("Chest", cl, HomesteadMap.CellarChest, 180f, 1f) ?? Box("Chest", cl, HomesteadMap.CellarChest + Vector3.up * 0.4f, new Vector3(1.1f, 0.8f, 0.7f), mWood, wallLayer);
            foreach (var col in chest.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            Thing(chest, "chest", "Grandmother's chest", 2.2f);
            var ladder = Box("Ladder", cl, HomesteadMap.CellarLadder + new Vector3(0f, H / 2f, -D / 2f + 0.25f), new Vector3(0.9f, H, 0.12f), mWood, wallLayer);
            Thing(ladder, "ladder", "The ladder up", 2.2f).standAt = new Vector3(0f, -H / 2f, 0.9f);
            for (int i = 0; i < 3; i++) Box("Rung", cl, HomesteadMap.CellarLadder + new Vector3(0f, 0.5f + i * 0.8f, -D / 2f + 0.3f), new Vector3(0.9f, 0.06f, 0.06f), mWood, 0, 0f, false);
            Box("Barrels", cl, c + new Vector3(-1.6f, 0.5f, 0.5f), new Vector3(0.9f, 1f, 0.9f), mWood, wallLayer);
            Box("Sacks", cl, c + new Vector3(1.6f, 0.35f, -0.5f), new Vector3(1.2f, 0.7f, 0.9f), mSack, wallLayer);
            // the hatch beside the house
            var hatch = Box("Hatch", root, HomesteadMap.Hatch + new Vector3(0f, 0.08f, 0f), new Vector3(1.4f, 0.16f, 1.6f), mWood, groundLayer);
            Thing(hatch, "hatch", "The cellar hatch", 2.2f);
        }

        static void Yard()
        {
            var y = new GameObject("Yard").transform; y.SetParent(root, false);
            var r = HomesteadMap.Yard;
            Fence(y, new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMin), HomesteadMap.YardGate.x - r.xMin, 3f);   // south, with the gate
            Fence(y, new Vector3(r.xMax, 0f, r.yMin), new Vector3(r.xMax, 0f, r.yMax));
            Fence(y, new Vector3(r.xMax, 0f, r.yMax), new Vector3(r.xMin, 0f, r.yMax));
            Fence(y, new Vector3(r.xMin, 0f, r.yMax), new Vector3(r.xMin, 0f, r.yMin));
            Box("Yard Path", y, (HomesteadMap.Door + HomesteadMap.YardGate) / 2f + new Vector3(0f, -0.03f, 0f), new Vector3(2f, 0.04f, Vector3.Distance(HomesteadMap.Door, HomesteadMap.YardGate) + 1f), mDirt, 0, Mathf.Atan2(HomesteadMap.YardGate.x - HomesteadMap.Door.x, HomesteadMap.YardGate.z - HomesteadMap.Door.z) * Mathf.Rad2Deg, false);
            // the well, the woodpile, the garden beds, the training dummy
            Cyl("Well", y, HomesteadMap.Well + new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1f, 1.6f), mStone, wallLayer, true);
            Box("Well Post", y, HomesteadMap.Well + new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 1.4f, 0.12f), mWood, 0, 0f, false);
            Thing(Cyl("Well Use", y, HomesteadMap.Well + new Vector3(0f, 0.5f, 0f), new Vector3(1.7f, 1f, 1.7f), mStone, interactLayer, true), "well", "The well. Cold, and tastes of iron.", 2.6f);
            var logs = Place("log_stackLarge", y, HomesteadMap.Woodpile, 20f, 1.3f); if (logs != null) Box("Woodpile Wall", y, HomesteadMap.Woodpile + Vector3.up * 0.6f, new Vector3(2.6f, 1.2f, 1.4f), null, wallLayer, 20f);
            for (int i = 0; i < 3; i++) Box("Garden Bed", y, HomesteadMap.Garden + new Vector3(0f, 0.12f, i * 1.3f - 1.3f), new Vector3(3.2f, 0.25f, 0.9f), mDirt, wallLayer);
            // the dummy: a post with a sack body — it takes hits and never falls
            var dummy = new GameObject("Training Dummy"); dummy.transform.SetParent(y, false); dummy.transform.position = HomesteadMap.Dummy; dummy.layer = enemyLayer;
            Box("Post", dummy.transform, HomesteadMap.Dummy + new Vector3(0f, 0.9f, 0f), new Vector3(0.18f, 1.8f, 0.18f), mWood, 0, 0f, false);
            Box("Body", dummy.transform, HomesteadMap.Dummy + new Vector3(0f, 1.25f, 0f), new Vector3(0.7f, 0.9f, 0.5f), mSack, 0, 0f, false);
            Box("Arms", dummy.transform, HomesteadMap.Dummy + new Vector3(0f, 1.5f, 0f), new Vector3(1.4f, 0.14f, 0.14f), mWood, 0, 0f, false);
            Box("Head", dummy.transform, HomesteadMap.Dummy + new Vector3(0f, 1.95f, 0f), new Vector3(0.4f, 0.4f, 0.4f), mSack, 0, 0f, false);
            var cc = dummy.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0f, 1.1f, 0f); cc.height = 2.2f; cc.radius = 0.45f;
            var dmg = dummy.AddComponent<Damageable>(); dmg.Configure(100000f, 1000f, 0f, null, CreatureTag.None); dmg.HealthFloor = 1f;
            mgr.Dummy = dmg;
            // the cart by the gate
            var cartPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/Wagon.prefab");
            GameObject cart = cartPrefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(cartPrefab, y) : Dungeon.KitProps.Spawn("Cart", y, HomesteadMap.Cart, 0f, 1.15f);
            if (cart != null)
            {
                cart.name = "Cart (parked)"; cart.transform.position = HomesteadMap.Cart; cart.transform.rotation = Quaternion.Euler(0f, 200f, 0f);
                HideCartHorse(cart.transform);   // she's in her meadow
                Box("Cart Wall", y, HomesteadMap.Cart + Vector3.up * 0.6f, new Vector3(2.2f, 1.2f, 3.6f), null, wallLayer, 200f);
                Thing(cart, "cart", "The old cart", 3f);
            }
        }

        /// <summary>The wagon model's horse and harness parts (Blender/Wagon.blend names them horse_*, ear, leg, hoof, mane,
        /// tail, collar, trace): hidden on the parked cart.</summary>
        static readonly string[] CartHorseParts = { "horse_", "ear", "leg", "hoof", "mane", "tail", "collar", "trace" };
        public static int HideCartHorse(Transform cart)
        {
            int n = 0;
            foreach (var t in cart.GetComponentsInChildren<Transform>(true))
                foreach (var p in CartHorseParts)
                    if (t.name.StartsWith(p, System.StringComparison.OrdinalIgnoreCase)) { t.gameObject.SetActive(false); n++; break; }
            return n;
        }


        static void StableAndMeadow()
        {
            var s = new GameObject("Stable").transform; s.SetParent(root, false);
            Vector3 c = HomesteadMap.Stable; float W = HomesteadMap.StableW, D = HomesteadMap.StableD, H = HomesteadMap.StableH, yaw = HomesteadMap.StableYaw;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            GameObject L(string n, Vector3 local, Vector3 size, Material m, int layer, bool collide = true) => Box(n, s, c + q * local, size, m, layer, yaw, collide);
            L("Floor", new Vector3(0f, -0.04f, 0f), new Vector3(W, 0.1f, D), mDirt, groundLayer);
            L("Back", new Vector3(0f, H / 2f, D / 2f), new Vector3(W, H, 0.3f), mPlanks, wallLayer);
            L("Side L", new Vector3(-W / 2f, H / 2f, 0f), new Vector3(0.3f, H, D), mPlanks, wallLayer);
            L("Side R", new Vector3(W / 2f, H / 2f, 0f), new Vector3(0.3f, H, D), mPlanks, wallLayer);
            L("Roof", new Vector3(0f, H + 0.1f, 0f), new Vector3(W + 1f, 0.2f, D + 1f), mRoof, wallLayer).AddComponent<OcclusionGroup>();
            L("Stall", new Vector3(-W / 4f, 0.6f, 1f), new Vector3(0.15f, 1.2f, D / 2f), mWood, wallLayer);
            L("Hay", new Vector3(W / 4f, 0.5f, D / 4f), new Vector3(2.4f, 1f, 2.4f), mSack, wallLayer);
            var peg = Box("Harness Peg", s, HomesteadMap.Harness + q * new Vector3(2.5f, 1.4f, D / 2f - 0.5f), new Vector3(0.9f, 0.9f, 0.3f), mWood, 0, yaw, false);
            Thing(peg, "harness", "The harness on its peg", 2.6f).standAt = new Vector3(0f, -1.4f, -0.9f);
            // the meadow: fenced, a gate on the west side, the trough, the horse
            var r = HomesteadMap.Meadow; var m = new GameObject("Meadow").transform; m.SetParent(root, false);
            Fence(m, new Vector3(r.xMin, 0f, r.yMin), new Vector3(r.xMin, 0f, r.yMax), HomesteadMap.MeadowGate.z - r.yMin, 3.5f);
            Fence(m, new Vector3(r.xMin, 0f, r.yMax), new Vector3(r.xMax, 0f, r.yMax));
            Fence(m, new Vector3(r.xMax, 0f, r.yMax), new Vector3(r.xMax, 0f, r.yMin));
            Fence(m, new Vector3(r.xMax, 0f, r.yMin), new Vector3(r.xMin, 0f, r.yMin));
            Box("Trough", m, HomesteadMap.Trough + Vector3.up * 0.3f, new Vector3(2f, 0.6f, 0.8f), mWood, wallLayer);
            Box("Trough Water", m, HomesteadMap.Trough + Vector3.up * 0.5f, new Vector3(1.8f, 0.05f, 0.6f), mWater, 0, 0f, false);
            var horse = Horse(m, HomesteadMap.Horse, 250f);
            mgr.Horse = horse.transform;
            mgr.enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemy.prefab").GetComponent<AI.EnemyAI>();
            mgr.wolf = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>(WolfPath);
            Thing(horse, "horse", "Your horse", 3f);
        }

        /// <summary>A horse out of boxes (the proper model: later — the wagon's horse, once it is its own prefab).</summary>
        public const string HorseModelPath = "Assets/_Game/Art/Props/Horse.fbx";
        public const string HouseModelPath = "Assets/_Game/Art/Props/HomesteadHouse.fbx";
        static readonly string[] HouseBoxes = { "Wall Back", "Wall Left", "Wall Right", "Wall Front L", "Wall Front R", "Lintel", "Doorstep", "Roof L", "Roof R", "Chimney" };

        /// <summary>The Blender log house (Blender/Homestead_House.blend, approved 2026-10-26) over the box house: the boxes
        /// keep their colliders (walls for the NavMesh, the roof for the camera's see-through fade) but stop drawing; the
        /// model's roof sits in the roof group so it fades with it. Nothing changes if the model is missing.</summary>
        public static void DressHouse(Transform house, Transform roofGroup)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HouseModelPath);
            if (model == null || house.Find("House Model") != null) return;
            foreach (var n in HouseBoxes)
            {
                var t = house.Find(n) ?? roofGroup.Find(n);
                if (t != null && t.TryGetComponent(out Renderer r)) r.enabled = false;
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, house);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = "House Model"; inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            var roof = inst.transform.Find("Roof");
            if (roof != null) roof.SetParent(roofGroup, true);
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
        }

        static GameObject Horse(Transform parent, Vector3 at, float yaw)
        {
            var h = new GameObject("Horse"); h.transform.SetParent(parent, false); h.transform.position = at; h.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Quaternion q = h.transform.rotation;
            // the Blender horse (Blender/Horse.blend, approved 2026-10-26); the old box horse only if the model is missing
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HorseModelPath);
            if (model != null)
            {
                var m = (GameObject)PrefabUtility.InstantiatePrefab(model, h.transform);
                m.name = "Horse Model"; m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity;
                var col = h.AddComponent<CapsuleCollider>(); col.direction = 2; col.center = new Vector3(0f, 1.2f, 0f); col.radius = 0.55f; col.height = 2.6f;
                h.isStatic = false; return h;
            }
            GameObject P(string n, Vector3 local, Vector3 size, Material m) { var g = Box(n, h.transform, at + q * local, size, m, 0, yaw, false); g.isStatic = false; return g; }
            P("Body", new Vector3(0f, 1.25f, 0f), new Vector3(0.8f, 0.9f, 1.9f), mHorse);
            P("Neck", new Vector3(0f, 1.85f, 1.05f), new Vector3(0.4f, 0.9f, 0.5f), mHorse).transform.rotation = q * Quaternion.Euler(-30f, 0f, 0f);
            P("Head", new Vector3(0f, 2.25f, 1.55f), new Vector3(0.36f, 0.42f, 0.8f), mHorse);
            P("Mane", new Vector3(0f, 2.1f, 0.95f), new Vector3(0.12f, 0.8f, 0.7f), mDark).transform.rotation = q * Quaternion.Euler(-30f, 0f, 0f);
            P("Tail", new Vector3(0f, 1.2f, -1.05f), new Vector3(0.18f, 0.9f, 0.18f), mDark);
            foreach (var (x, z) in new[] { (-0.28f, 0.7f), (0.28f, 0.7f), (-0.28f, -0.7f), (0.28f, -0.7f) }) P("Leg", new Vector3(x, 0.45f, z), new Vector3(0.2f, 0.9f, 0.22f), mHorse);
            var cc = h.AddComponent<CapsuleCollider>(); cc.direction = 2; cc.center = new Vector3(0f, 1.2f, 0f); cc.radius = 0.55f; cc.height = 2.6f;
            h.isStatic = false; return h;
        }

        static void PondAndPier()
        {
            var p = new GameObject("Pond").transform; p.SetParent(root, false);
            Vector3 c = HomesteadMap.Pond; float r = HomesteadMap.PondRadius;
            Cyl("Shore", p, c + new Vector3(0f, 0.01f, 0f), new Vector3(r * 2f + 3f, 0.04f, r * 2f + 3f), mDirt, 0, false);
            Cyl("Water", p, c + new Vector3(0f, 0.04f, 0f), new Vector3(r * 2f, 0.04f, r * 2f), mWater, 0, false);
            // not walkable: a modifier volume over the water, up to just under the pier's deck (the grass under it is inside)
            // (a thin wall-layer disc through the ground plane: the bake sees it as solid, the pier deck above it is clear)
            Cyl("Water Block", p, c + new Vector3(0f, 0f, 0f), new Vector3(r * 2f - 1f, 0.4f, r * 2f - 1f), null, wallLayer, true).GetComponent<Renderer>().enabled = false;
            // the pier: planks from the shore out over the water, a low step up from the bank
            Vector3 a = HomesteadMap.PierRoot, b = HomesteadMap.PierEnd; Vector3 d = b - a; float len = d.magnitude; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Box("Pier Deck", p, (a + b) / 2f + new Vector3(0f, 0.26f, 0f), new Vector3(1.8f, 0.14f, len + 1f), mPlanks, groundLayer, yaw);
            for (int i = 0; i < 3; i++) foreach (float sx in new[] { -0.8f, 0.8f }) Box("Pile", p, Vector3.Lerp(a, b, (i + 0.5f) / 3f) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(sx, -0.5f, 0f), new Vector3(0.18f, 1.4f, 0.18f), mWood, 0, yaw, false);
            Thing(Box("Pier End", p, b + new Vector3(0f, 0.3f, 0f), new Vector3(1.6f, 0.4f, 0.6f), null, interactLayer, yaw), "pier", "The pier. The fish are out there somewhere.", 2.6f).GetComponent<Renderer>().enabled = false;
            // the fire pit on the shore
            var fire = Dungeon.KitProps.Spawn("Campfire", p, HomesteadMap.FirePit, 0f, 1f);
            if (fire == null) Cyl("Fire Pit", p, HomesteadMap.FirePit + Vector3.up * 0.15f, new Vector3(1.4f, 0.3f, 1.4f), mStone, wallLayer, true);
            var sp = new GameObject("Fire Pit (cook)").AddComponent<ServicePoint>(); sp.transform.SetParent(p, false); sp.transform.position = HomesteadMap.FirePit;
            sp.serviceId = ServicePoint.Campfire; sp.range = 2.6f; sp.gameObject.layer = interactLayer; var sc = sp.gameObject.AddComponent<SphereCollider>(); sc.radius = 0.9f; sc.center = Vector3.up * 0.4f;
            foreach (var l in new[] { 0f, 1f, 2f }) Place("rock_largeA", p, c + new Vector3(Mathf.Sin((l * 120f + 40f) * Mathf.Deg2Rad) * (r + 1.5f), 0f, Mathf.Cos((l * 120f + 40f) * Mathf.Deg2Rad) * (r + 1.5f)), l * 50f, 1.2f);
        }

        static void Odds()
        {
            var o = new GameObject("Odds").transform; o.SetParent(root, false);
            var apple = Place("tree_oak", o, HomesteadMap.AppleTree, 30f, 7f);
            if (apple != null) { Box("Apple Trunk", o, HomesteadMap.AppleTree + Vector3.up, new Vector3(0.8f, 2f, 0.8f), null, wallLayer); Thing(Cyl("Apples", o, HomesteadMap.AppleTree + Vector3.up * 2.5f, new Vector3(3f, 2f, 3f), null, interactLayer, true), "apples", "The apple tree", 3.2f).GetComponent<Renderer>().enabled = false; }
            var bush = Place("plant_bushLarge", o, HomesteadMap.BerryBush, 0f, 1.4f);
            if (bush != null) Thing(Box("Berries", o, HomesteadMap.BerryBush + Vector3.up * 0.7f, new Vector3(1.8f, 1.4f, 1.8f), null, interactLayer), "berries", "A berry bush, picked over by the birds.", 2.4f).GetComponent<Renderer>().enabled = false;
            // the wolf den at the forest edge: rocks and a dark mouth
            foreach (var (dx, dz, yaw, hgt) in new[] { (0f, 0f, 0f, 2.6f), (2.6f, 0.8f, 70f, 2f), (-2.4f, 1f, 140f, 2.2f), (0.8f, 2.4f, 200f, 1.8f) })
                Place("rock_largeB", o, HomesteadMap.WolfDen + new Vector3(dx, 0f, dz), yaw, hgt);
            Box("Den Mouth", o, HomesteadMap.WolfDen + new Vector3(0f, 0.6f, -1.6f), new Vector3(2f, 1.2f, 0.4f), mDark, 0, 0f, false);
        }

        static void Road()
        {
            var r = new GameObject("Road").transform; r.SetParent(root, false);
            Vector3[] pts = { HomesteadMap.YardGate + new Vector3(0f, 0f, -1f), HomesteadMap.RoadOut, HomesteadMap.RoadBend, HomesteadMap.RoadForest };
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector3 a = pts[i], b = pts[i + 1]; Vector3 d = b - a; float len = d.magnitude;
                Box("Road", r, (a + b) / 2f + new Vector3(0f, -0.03f, 0f), new Vector3(3f, 0.04f, len + 2f), mDirt, 0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, false);
            }
            // the fallen log across the road at the forest edge: the way out, until the end
            var log = Place("log_large", r, HomesteadMap.FallenLog, Mathf.Atan2(HomesteadMap.RoadForest.x - HomesteadMap.RoadBend.x, HomesteadMap.RoadForest.z - HomesteadMap.RoadBend.z) * Mathf.Rad2Deg + 90f, 1.4f);
            Box("Log Wall", r, HomesteadMap.FallenLog + Vector3.up * 0.7f, new Vector3(6f, 1.4f, 1.4f), null, wallLayer, Mathf.Atan2(HomesteadMap.RoadForest.x - HomesteadMap.RoadBend.x, HomesteadMap.RoadForest.z - HomesteadMap.RoadBend.z) * Mathf.Rad2Deg + 90f);
        }
    }
}
