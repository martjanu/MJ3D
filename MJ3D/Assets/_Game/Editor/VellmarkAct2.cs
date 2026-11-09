using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.City;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter V, Act 2 — the guild's C → B jobs (<see cref="GuildJobs"/>): the four job quests, their enemies, the job
    /// board in the Guild yard, Vesna Crane (the levy) and her two guards, Ada Rook at the smugglers' landing, the belfry
    /// walk round the cathedral tower (its own NavMesh), the job sites (tower door, river grate, catacombs gate), and — a
    /// separate menu item — the Catacombs expedition scene. Safe to run twice. Blender models (board, shrine, silt, the
    /// creatures) are picked up when present; until then the board and shrine are click targets only and the creatures
    /// fall back to their primitive kind.
    /// </summary>
    public static class VellmarkAct2
    {
        const string QuestDir = "Assets/_Game/Data/Quests", DlgDir = "Assets/_Game/Data/Dialogues", NpcDir = "Assets/_Game/Data/Npcs", EnemyDir = "Assets/_Game/Data/Enemies";
        const string PropDir = "Assets/_Game/Art/Props/Vellmark", PrefabDir = "Assets/_Game/Prefabs/Vellmark", Visuals = "Assets/_Game/Prefabs/Resources/Visuals/V5_";
        const string CatacombsPath = "Assets/_Game/Scenes/Chapter5 Vellmark/Catacombs.unity";

        [MenuItem("Ashvale/Chapter 5/Add Act 2 (guild jobs) to the open Vellmark")]
        static void ApplyToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var root = GameObject.Find("Vellmark");
            var spawner = Object.FindFirstObjectByType<NpcSpawner>();
            var vm = Object.FindFirstObjectByType<VellmarkManager>();
            if (root == null || spawner == null || vm == null) { Debug.LogError("[Vellmark] Open the Vellmark scene first."); return; }
            Apply(root.transform, spawner, vm);
            VellmarkBuilder.SnapSpotsToNavMesh();
            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
        }

        public static void Apply(Transform root, NpcSpawner spawner, VellmarkManager vm)
        {
            SetupModelMaterials();
            var enemies = BuildEnemies();
            vm.jobEnemies = enemies.ToArray();
            EditorUtility.SetDirty(vm);
            foreach (var q in BuildQuests()) RegisterQuest(q);
            var parent = Child(root, "Act 2");
            var spots = root.Find("Spots");
            Board(parent);
            var people = new List<NpcDefinition>();
            string levy = Spot(spots, "vm_levy_desk", BoardPos() + new Vector3(3.2f, 0f, -1.5f), BoardPos() + new Vector3(0f, 0f, -6f));
            string g1 = Spot(spots, "vm_levy_guard_a", BoardPos() + new Vector3(4.6f, 0f, -0.2f), BoardPos() + new Vector3(0f, 0f, -6f));
            string g2 = Spot(spots, "vm_levy_guard_b", BoardPos() + new Vector3(5.2f, 0f, -2.6f), BoardPos() + new Vector3(0f, 0f, -6f));
            people.Add(Person("vesna_crane", "Vesna Crane", "Collector of the Adventurer Levy", "official", Vesna(), null, 8f, levy, "collecting the levy", 19f, "vm_guild_inn_door", "off duty"));
            people.Add(Person("levy_guard_a", "Guard", "Levy Guard", "guard", null, null, 8f, g1, "watching Vesna's back", 19f, "vm_guild_inn_door", "off duty"));
            people.Add(Person("levy_guard_b", "Guard", "Levy Guard", "guard", null, null, 8f, g2, "watching Vesna's back", 19f, "vm_guild_inn_door", "off duty"));
            var landing = Landing(parent, spots);
            var ada = Person("ada_rook", "Ada Rook", "Fog Runner", "rogue_f", Ada(), null, 0f, landing, "guarding the cargo");
            ada.appearsWithFlag = FogRunnersJob.Beaten; ada.goneWithFlag = FogRunnersJob.Resolved; EditorUtility.SetDirty(ada);
            people.Add(ada);
            AddResidents(spawner, people);
            Belfry(parent);
            Sites(parent);
            AssetDatabase.SaveAssets();
            Debug.Log("[Vellmark] Act 2: " + enemies.Count + " enemies, 4 jobs, " + people.Count + " people.");
        }

        // ---------------------------------------------------------------- enemies

        static List<EnemyDefinition> BuildEnemies()
        {
            var l = new List<EnemyDefinition>();
            var runner = Clone("DuelMira", "FogRunner", FogRunnersJob.RunnerId, "Fog Runner", new Color(0.45f, 0.42f, 0.38f), 400f, 6f, 3.8f, 32f, 1f, 170, CreatureTag.None);
            runner.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + "sailor.prefab"); runner.attackRange = 1.5f; runner.relentless = true; runner.aggroRange = 16f;
            l.Add(runner);
            var gar = Clone("BoneGolem", "Gargoyle", BellTowerJob.GargoyleId, "Gargoyle", new Color(0.5f, 0.52f, 0.55f), 440f, 14f, 4.4f, 34f, 1f, 190, CreatureTag.None);
            gar.creature = CreatureKind.Golem; gar.creatureModel = "Gargoyle"; gar.relentless = true; gar.aggroRange = 18f;
            l.Add(gar);
            var mother = Clone("BoneGolem", "GargoyleMother", BellTowerJob.MotherId, "The Nest-Mother", new Color(0.4f, 0.4f, 0.45f), 2400f, 18f, 3.8f, 44f, 1.6f, 900, CreatureTag.Boss);
            mother.creature = CreatureKind.Golem; mother.creatureModel = "Gargoyle"; mother.relentless = true; mother.aggroRange = 20f; mother.knockback = 3f;
            l.Add(mother);
            var eel = Clone("Cobra", "RiverEel", RiverJob.EelId, "Violet Eel", new Color(0.28f, 0.22f, 0.36f), 420f, 5f, 4.2f, 34f, 1.4f, 180, CreatureTag.Beast);
            eel.creature = CreatureKind.Snake; eel.creatureModel = "RiverEel"; eel.relentless = true; eel.aggroRange = 18f; eel.poisonPerSecond = 0f; eel.poisonSeconds = 0f;
            l.Add(eel);
            foreach (var d in l) EditorUtility.SetDirty(d);
            return l;
        }

        /// <summary>The catacombs' dwellers (they live in the expedition scene's config, not on the city).</summary>
        static EnemyDefinition Ghoul()
        {
            var g = Clone("RagMan", "Ghoul", "enemy_c5_ghoul", "Ghoul", new Color(0.55f, 0.58f, 0.5f), 430f, 5f, 4.0f, 36f, 1f, 185, CreatureTag.Undead);
            g.creature = CreatureKind.RagMan; g.creatureModel = "Ghoul"; g.attackType = DamageType.Necrotic; g.poisonPerSecond = 4f; g.poisonSeconds = 4f;
            g.lootTable = GhoulLoot();   // its own: the Rag Man's (cloned with it) dropped the galleon's salt tea, pitch and ship's key
            EditorUtility.SetDirty(g); return g;
        }

        /// <summary>What the catacombs' ghouls carry: grave things and a delver's odds and ends, nothing of Chapter IV's
        /// (the user, 2026-11-01: the sanity items and the galleon's drops belong to Chapter IV only).</summary>
        public static LootTable GhoulLoot()
        {
            const string path = "Assets/_Game/Data/Loot/Loot_c5_Ghoul.asset";
            var t = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (t == null) { t = ScriptableObject.CreateInstance<LootTable>(); AssetDatabase.CreateAsset(t, path); }
            LootEntry E(string id, float chance, int min = 1, int max = 1) => new LootEntry { item = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + id + ".asset"), chance = chance, min = min, max = max };
            t.goldMin = 3; t.goldMax = 14;
            t.entries = new[] { E("item_bones", 0.5f), E("item_minor_health_potion", 0.25f), E("item_torch", 0.2f), E("item_tallow", 0.3f), E("item_empty_bottle", 0.15f), E("item_cave_herb", 0.15f, 1, 2), E("item_scroll_teleport", 0.05f) };
            var plain = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Game/Data/Loot/Loot_SkeletonCaptain.asset");   // the common gear any delver might carry
            t.gearChance = 0.08f; t.gearPool = plain != null ? plain.gearPool : new ItemDefinition[0];
            EditorUtility.SetDirty(t);
            return t;
        }

        static EnemyDefinition Gravewight()
        {
            var g = Clone("RagMan", "Gravewight", "enemy_c5_gravewight", "The Gravewight", new Color(0.45f, 0.5f, 0.42f), 4600f, 16f, 3.4f, 46f, 1.9f, 1500, CreatureTag.Undead | CreatureTag.Boss);
            g.creature = CreatureKind.RagMan; g.creatureModel = "Ghoul"; g.attackType = DamageType.Necrotic; g.knockback = 3f; g.aggroRange = 14f; g.relentless = true;
            g.poisonPerSecond = 7f; g.poisonSeconds = 5f; g.attackRange = 2.6f;
            EditorUtility.SetDirty(g); return g;
        }

        internal static EnemyDefinition Clone(string proto, string asset, string id, string name, Color tint, float hp, float armor, float speed, float dmg, float scale, int xp, CreatureTag tags)
        {
            var src = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/" + proto + ".asset");
            string p = EnemyDir + "/" + asset + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(p);
            if (d == null) { d = Object.Instantiate(src); AssetDatabase.CreateAsset(d, p); }
            else EditorUtility.CopySerialized(src, d);
            d.name = asset; d.id = id; d.displayName = name; d.tags = tags; d.visualTint = tint; d.color = tint;
            d.maxHealth = hp; d.armor = armor; d.moveSpeed = speed; d.attackDamage = dmg; d.scale = scale; d.xp = xp;
            if ((tags & CreatureTag.Boss) != 0) d.lootTable = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Game/Data/Loot/Loot_SkeletonCaptain.asset");
            d.role = EnemyRole.None; d.leashRange = 40f;
            return d;
        }

        // ---------------------------------------------------------------- quests

        static List<QuestDefinition> BuildQuests()
        {
            var j = GuildJobs.TierC;
            return new List<QuestDefinition>
            {
                Quest(j[0], 650, Obj(FogRunnersJob.Resolved, "Deal with the smugglers at the north breakwater (they land at night)")),
                Quest(j[1], 700, Obj(BellTowerJob.Cleared, "Clear the gargoyles from the cathedral's belfry (the tower door)")),
                Quest(j[2], 750, Obj(CatacombsJob.Cleared, "Go down into the catacombs (the graveyard gate) and end what leads the ghouls")),
                Quest(j[3], 600, Obj(RiverJob.EelsDone, "Find what attacks the fishers at the Lantern Gardens dock"),
                                 Obj(RiverJob.Source, "Follow the river upstream, to where it comes in under the east wall")),
            };
        }

        internal static QuestDefinition Quest(GuildJobs.Job job, int xp, params QuestObjective[] objectives)
        {
            string path = QuestDir + "/" + job.quest + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = job.quest; q.title = job.title; q.main = false; q.giver = VellmarkStory.Clerk;
            q.description = job.district + ". " + job.blurb + " (Guild job: pay " + job.pay + " g, less the guild's cut.)";
            q.turnInHint = "Odile Sparrow pays you at her desk in the Guild's hall.";
            q.requires = VellmarkStory.TrialQuest; q.requiresFlag = null; q.endsChapter = false;
            q.reward = new QuestReward { gold = job.Net, xp = xp, rankPoints = 0, item = null, itemCount = 1 };
            q.objectives = objectives;
            EditorUtility.SetDirty(q);
            return q;
        }

        internal static QuestObjective Obj(string flag, string text) => new QuestObjective { kind = ObjectiveKind.Flag, key = flag, count = 1, text = text };

        internal static void RegisterQuest(QuestDefinition q)
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var list = new List<QuestDefinition>(db.quests ?? new QuestDefinition[0]);
            if (list.Contains(q)) return;
            list.Add(q); db.quests = list.ToArray(); EditorUtility.SetDirty(db);
        }

        // ---------------------------------------------------------------- talk

        static DialogueGraph Vesna()
        {
            return Graph("c5_vesna_crane",
                Node("hello", true, null,
                    "Vesna Crane, adventurer levy. Every " + GuildJobs.LevyEveryDays + " days, " + GuildJobs.Levy + " gold, from rank C up. Owe the city and the board has nothing for you. Simple.",
                    Choice("Pay what I owe.", "paid", null, Custom(VellmarkStory.PayLevyAction)),
                    Choice("What does the levy pay for?", "for"),
                    Choice("Farewell.", "")),
                Node("for", false, null,
                    "Your safety. The roads. The Ruler's peace. ...The Governor's new carriage. Do you want an itemised list? I have one. It's long.",
                    Choice("Pay what I owe.", "paid", null, Custom(VellmarkStory.PayLevyAction)),
                    Choice("No thank you.", "")),
                Node("paid", false, null,
                    "Noted. The city thanks you. I don't.",
                    Choice("Farewell.", "")));
        }

        static DialogueGraph Ada()
        {
            return Graph("c5_ada_rook",
                Node("cargo", true, null,
                    "Easy — I'm not armed. Look in the crates before you call the Watch. Flour. Salt fish. Lamp oil. It goes to Lowtown, where nobody can pay the tax on bread any more. That's the whole crime.",
                    Choice("The Watch will hear about this.", "turned", null, Custom(FogRunnersJob.TurnInAction)),
                    Choice("Go. I never saw you.", "free", null, Custom(FogRunnersJob.LetGoAction)),
                    Choice("Who pays you?", "who")),
                Node("who", false, null,
                    "Pays? Lowtown pays in thank-yous. The ones who pay in gold are the ones shipping violet crates north — and nobody ever stops them at the sea gate.",
                    Choice("The Watch will hear about this.", "turned", null, Custom(FogRunnersJob.TurnInAction)),
                    Choice("Go. I never saw you.", "free", null, Custom(FogRunnersJob.LetGoAction))),
                Node("turned", false, null,
                    "Of course. Rank and pay. I hope the bread tastes good up on Crown Hill.",
                    Choice("...", "")),
                Node("free", false, null,
                    "...Thank you. Lowtown won't forget it. Neither will I.",
                    Choice("Go, before the fog lifts.", "")));
        }

        internal static DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            string path = DlgDir + "/dlg_" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = "dlg_" + id; g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        internal static DialogueNode Node(string id, bool entry, DialogueCondition[] conds, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = conds, line = line, choices = choices };
        internal static DialogueChoice Choice(string text, string next, DialogueCondition[] conditions = null, params DialogueEffect[] effects)
            => new DialogueChoice { text = text, next = next, conditions = conditions, effects = effects };
        internal static DialogueEffect Custom(string action) => new DialogueEffect { kind = EffectKind.Custom, key = action };

        // ---------------------------------------------------------------- people

        internal static NpcDefinition Person(string id, string name, string title, string visual, DialogueGraph dialogue, string service, params object[] sched)
        {
            string path = NpcDir + "/npc_c5_" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (def == null) { def = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(def, path); }
            def.id = "npc_c5_" + id; def.displayName = name; def.title = title; def.height = 1f;
            def.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visuals + visual + ".prefab");
            def.dialogue = dialogue; def.runsService = service ?? "";
            var list = new List<ScheduleEntry>();
            for (int i = 0; i + 2 < sched.Length; i += 3) list.Add(new ScheduleEntry { startHour = System.Convert.ToSingle(sched[i]), spot = (string)sched[i + 1], activity = (string)sched[i + 2] });
            list.Sort((a, b) => a.startHour.CompareTo(b.startHour));   // NpcDefinition.Current needs them in order (the last wraps past midnight)
            def.schedule = list.ToArray();
            EditorUtility.SetDirty(def);
            return def;
        }

        internal static void AddResidents(NpcSpawner spawner, List<NpcDefinition> people)
        {
            var so = new SerializedObject(spawner);
            var arr = so.FindProperty("residents");
            var have = new HashSet<Object>();
            for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var p in people) { if (have.Contains(p)) continue; arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = p; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- places

        internal static Transform Child(Transform parent, string name)
        {
            var t = parent.Find(name);
            if (t == null) { t = new GameObject(name).transform; t.SetParent(parent, false); }
            return t;
        }

        internal static Vector3 Nav(Vector3 p, float radius = 6f) => UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up * 2f, out var hit, radius, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;

        internal static string Spot(Transform spots, string id, Vector3 at, Vector3 face)
        {
            at = Nav(at);
            var t = spots.Find("Spot " + id);
            var s = t != null ? t.GetComponent<NpcSpot>() : new GameObject("Spot " + id).AddComponent<NpcSpot>();
            s.transform.SetParent(spots, true); s.id = id;
            s.transform.position = at + Vector3.up * 0.05f;
            Vector3 d = face - at; d.y = 0f;
            s.transform.rotation = d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d) : Quaternion.identity;
            return id;
        }

        internal static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(PropDir + "/" + name + ".fbx");

        internal static void PlaceModel(Transform parent, string model, string name)
        {
            var old = parent.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
            var m = Model(model);
            if (m == null) { Debug.LogWarning("[Vellmark] No " + model + ".fbx yet: " + parent.name + " is a click target only."); return; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(m, parent);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = name; inst.transform.localPosition = Vector3.zero; inst.transform.localRotation = Quaternion.identity;
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
        }

        /// <summary>The Guild yard, in front of the Guild hall, beside the gate path.</summary>
        static Vector3 BoardPos()
        {
            Vector2 g = Vector2.zero, size = Vector2.zero;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == "guild") { g = l.at; size = l.size; }
            return Nav(new Vector3(g.x - 6f, 0f, g.y - size.y / 2f - 2.5f));
        }

        static void Board(Transform parent)
        {
            var t = Child(parent, "Guild Job Board");
            t.position = BoardPos(); t.rotation = Quaternion.Euler(0f, 180f, 0f);   // faces the street (south)
            t.gameObject.layer = Layers.Interactable;
            var col = t.GetComponent<BoxCollider>();
            if (col == null) col = t.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(2.6f, 2.4f, 0.6f); col.center = new Vector3(0f, 1.2f, 0f);
            if (t.GetComponent<GuildBoard>() == null) t.gameObject.AddComponent<GuildBoard>();
            PlaceModel(t, "JobBoard", "Model");
        }

        /// <summary>Where the north breakwater meets the shore: Ada Rook's spot, her crates, and the lookouts' ground.</summary>
        static string Landing(Transform parent, Transform spots)
        {
            System.Func<float, float, Vector3> P = (px, py) => new Vector3((px - 900f) * VellmarkMap.Scale, 0f, -(py - 650f) * VellmarkMap.Scale);
            Vector3 at = Nav(P(335, 335) + new Vector3(4f, 0f, -2f));
            string id = Spot(spots, FogRunnersJob.LandingSpot, at, at + new Vector3(10f, 0f, -4f));
            var crates = Child(parent, "Fog Runners' Cargo");
            for (int i = crates.childCount - 1; i >= 0; i--) Object.DestroyImmediate(crates.GetChild(i).gameObject);
            var barrel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Kenney/MiniDungeon/barrel.fbx");
            var chest = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Kenney/MiniDungeon/chest.fbx");
            Vector3[] offs = { new Vector3(-2.2f, 0f, 1.6f), new Vector3(-1.2f, 0f, 2.3f), new Vector3(-2.8f, 0f, 0.4f), new Vector3(-0.2f, 0f, 2.6f) };
            for (int i = 0; i < offs.Length; i++)
            {
                var src = i % 2 == 0 ? barrel : chest; if (src == null) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(src, crates);
                PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                g.transform.position = at + offs[i]; g.transform.rotation = Quaternion.Euler(0f, i * 37f, 0f); g.transform.localScale = Vector3.one * 1.6f;
            }
            return id;
        }

        /// <summary>The cathedral tower (CityKit.Cathedral: 9 m square, 30 m, on the nave's west end).</summary>
        static Vector3 TowerCenter()
        {
            var c = GameObject.Find("Cathedral");
            Vector2 size = Vector2.zero;
            foreach (var l in VellmarkMap.Landmarks) if (l.id == "cathedral") size = l.size;
            float tx = -size.x / 2f - 4.5f + 1f;
            return c != null ? c.transform.TransformPoint(new Vector3(tx, 0f, 0f)) : Vector3.zero;
        }

        const float BelfryY = 21f, TowerHalf = 5f, WalkWidth = 5.5f;   // (was 3.4: the gargoyles piled up and couldn't reach you, the user 2026-11-01)

        /// <summary>A stone walk round the belfry, a parapet on its edge, its own NavMeshSurface; the arrival, five perches,
        /// the stair head, and where the stair comes out below.</summary>
        static void Belfry(Transform parent)
        {
            var old = parent.Find("Belfry"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var b = new GameObject("Belfry").transform; b.SetParent(parent, false);
            Vector3 c = TowerCenter(); float baseY = c.y;
            b.position = new Vector3(c.x, baseY + BelfryY, c.z);
            var stone = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/City/VM Stone.mat");
            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/City/VM Stone Dark.mat");
            float o = TowerHalf + WalkWidth;
            void Slab(string n, Vector3 pos, Vector3 size, Material m, int layer)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n; g.layer = layer;
                g.transform.SetParent(b, false); g.transform.localPosition = pos; g.transform.localScale = size;
                g.GetComponent<Renderer>().sharedMaterial = m; g.isStatic = true;
            }
            // the walk (ground) and its parapet (walls)
            Slab("Walk N", new Vector3(0f, -0.25f, (TowerHalf + o) / 2f), new Vector3(o * 2f, 0.5f, WalkWidth), stone, Layers.Ground);
            Slab("Walk S", new Vector3(0f, -0.25f, -(TowerHalf + o) / 2f), new Vector3(o * 2f, 0.5f, WalkWidth), stone, Layers.Ground);
            Slab("Walk E", new Vector3((TowerHalf + o) / 2f, -0.25f, 0f), new Vector3(WalkWidth, 0.5f, TowerHalf * 2f), stone, Layers.Ground);
            Slab("Walk W", new Vector3(-(TowerHalf + o) / 2f, -0.25f, 0f), new Vector3(WalkWidth, 0.5f, TowerHalf * 2f), stone, Layers.Ground);
            Slab("Parapet N", new Vector3(0f, 0.55f, o - 0.2f), new Vector3(o * 2f, 1.1f, 0.4f), dark, Layers.Wall);
            Slab("Parapet S", new Vector3(0f, 0.55f, -o + 0.2f), new Vector3(o * 2f, 1.1f, 0.4f), dark, Layers.Wall);
            Slab("Parapet E", new Vector3(o - 0.2f, 0.55f, 0f), new Vector3(0.4f, 1.1f, o * 2f), dark, Layers.Wall);
            Slab("Parapet W", new Vector3(-o + 0.2f, 0.55f, 0f), new Vector3(0.4f, 1.1f, o * 2f), dark, Layers.Wall);
            // corbels under the walk
            for (int k = 0; k < 4; k++) for (int s = -1; s <= 1; s += 2)
            {
                Vector3 side = Quaternion.Euler(0f, k * 90f, 0f) * new Vector3(s * (TowerHalf + 1.5f), -1.1f, TowerHalf + WalkWidth / 2f);
                Slab("Corbel", side, new Vector3(0.6f, 1.3f, WalkWidth * 0.7f), dark, Layers.Wall);
            }
            var surface = b.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children; surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << Layers.Ground) | (1 << Layers.Wall);
            surface.BuildNavMesh();
            string navPath = "Assets/_Game/Scenes/Chapter5 Vellmark/NavMesh-Belfry.asset";
            AssetDatabase.DeleteAsset(navPath); AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            float mid = (TowerHalf + o) / 2f;
            Marker(b, BellTowerJob.ArriveName, new Vector3(-1.5f, 0f, -mid), 0f);
            Vector3[] perches = { new Vector3(-mid, 0f, mid), new Vector3(mid, 0f, mid), new Vector3(mid, 0f, -mid), new Vector3(-mid, 0f, -mid + 1f), new Vector3(0f, 0f, mid) };
            for (int i = 0; i < perches.Length; i++) Marker(b, BellTowerJob.PerchPrefix + i, perches[i], 180f);
            // the stair head on the walk (a trapdoor by the arrival) and where the stair lets you out below
            var stair = Site(b, BellTowerJob.StairSite, "The stair down", 2.4f);
            stair.transform.localPosition = new Vector3(1.8f, 0f, -mid);
            Slab("Trapdoor", new Vector3(1.8f, 0.02f, -mid), new Vector3(1.4f, 0.06f, 1.4f), AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/City/VM Door.mat"), 0);
            Object.DestroyImmediate(b.Find("Trapdoor").GetComponent<Collider>());
            var street = new GameObject(BellTowerJob.StreetName).transform; street.SetParent(parent, false);
            street.position = Nav(new Vector3(c.x, 0f, c.z - TowerHalf - 3f)); street.rotation = Quaternion.Euler(0f, 180f, 0f);
            var oldStreet = parent.Find(BellTowerJob.StreetName); if (oldStreet != null && oldStreet != street) Object.DestroyImmediate(oldStreet.gameObject);
        }

        static void Marker(Transform parent, string name, Vector3 local, float yaw)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = local; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        internal static JobSite Site(Transform parent, string id, string idle, float range)
        {
            var go = new GameObject("Site " + id); go.layer = Layers.Interactable; go.transform.SetParent(parent, false);
            var col = go.AddComponent<BoxCollider>(); col.size = new Vector3(1.6f, 2f, 1.6f); col.center = new Vector3(0f, 1f, 0f);
            var s = go.AddComponent<JobSite>(); s.id = id; s.idleMessage = idle; s.range = range;
            return s;
        }

        static void Sites(Transform parent)
        {
            var sites = Child(parent, "Job Sites");
            for (int i = sites.childCount - 1; i >= 0; i--) Object.DestroyImmediate(sites.GetChild(i).gameObject);
            Vector3 tower = TowerCenter();
            var door = Site(sites, BellTowerJob.DoorSite, "The tower door is locked. The verger says the belfry isn't safe — the guild has a job posted for it.", 3f);
            door.transform.position = Nav(new Vector3(tower.x, 0f, tower.z - TowerHalf - 1.2f), 4f);
            System.Func<float, float, Vector3> P = (px, py) => new Vector3((px - 900f) * VellmarkMap.Scale, 0f, -(py - 650f) * VellmarkMap.Scale);
            var grate = Site(sites, RiverJob.GrateSite, "An iron grate where the river runs in under the city wall.", 3.2f);
            grate.transform.position = Nav(P(1600, 712), 6f);   // on the embankment walk
            grate.transform.rotation = Quaternion.Euler(0f, -90f, 0f);   // the grate (the model's back) against the east wall, the silt toward you
            PlaceModel(grate.transform, "VioletSilt", "Silt");
            Vector3 gate = Vector3.zero;
            var plinth = GameObject.Find("Catacombs Entrance"); if (plinth != null) gate = plinth.transform.position;
            var cg = Site(sites, CatacombsJob.GateSite, "The catacombs' gate is chained. The gravediggers won't open it — not without the guild.", 3.5f);
            cg.transform.position = Nav(gate, 6f);
            // where you come back up
            var exits = Child(parent, "Spawns");
            var ex = exits.Find("Spawn - " + CatacombsJob.ExitArrival);
            var sp = ex != null ? ex.GetComponent<SpawnPoint>() : new GameObject("Spawn - " + CatacombsJob.ExitArrival).AddComponent<SpawnPoint>();
            sp.transform.SetParent(exits, true); sp.id = CatacombsJob.ExitArrival;
            sp.transform.position = cg.transform.position + Vector3.left * 2.5f; sp.transform.rotation = Quaternion.Euler(0f, 270f, 0f);
        }

        // ---------------------------------------------------------------- model materials

        /// <summary>The Blender palettes as Unity (sRGB) colours — FBX colours import too light. Names match the Blender
        /// materials (CreatureVisual tints the "Stone_/Hide_" ones with the enemy's colour). Emissive where they glow.</summary>
        static readonly (string model, string folder, (string name, Color c, float emit)[] mats)[] ModelMaterials =
        {
            ("Assets/_Game/Art/Resources/Creatures/Gargoyle.fbx", "Assets/_Game/Art/Creatures/Gargoyle Materials", new[]
            { ("Stone_Gargoyle", new Color(0.46f, 0.46f, 0.48f), 0f), ("Stone_GargoyleDark", new Color(0.30f, 0.30f, 0.33f), 0f), ("Eye_Gargoyle", new Color(1f, 0.45f, 0.08f), 2.5f), ("Fang_Gargoyle", new Color(0.85f, 0.82f, 0.72f), 0f) }),
            ("Assets/_Game/Art/Resources/Creatures/Ghoul.fbx", "Assets/_Game/Art/Creatures/Ghoul Materials", new[]
            { ("Hide_Ghoul", new Color(0.56f, 0.60f, 0.50f), 0f), ("Cloth_Ghoul", new Color(0.22f, 0.17f, 0.13f), 0f), ("Eye_Ghoul", new Color(0.65f, 1f, 0.55f), 2.5f), ("Fang_Ghoul", new Color(0.80f, 0.76f, 0.62f), 0f) }),
            ("Assets/_Game/Art/Resources/Creatures/RiverEel.fbx", "Assets/_Game/Art/Creatures/RiverEel Materials", new[]
            { ("Hide_Eel", new Color(0.26f, 0.20f, 0.34f), 0f), ("Hide_EelFin", new Color(0.36f, 0.26f, 0.46f), 0f), ("Belly_Eel", new Color(0.55f, 0.50f, 0.58f), 0f), ("Mark_Eel", new Color(0.70f, 0.35f, 1f), 1.5f), ("Eye_Eel", new Color(0.95f, 0.85f, 0.3f), 1.5f), ("Fang_Eel", new Color(0.85f, 0.82f, 0.75f), 0f) }),
        };
        static readonly (string name, Color c, float emit)[] PropPalette =
        {
            ("Prop_Wood", new Color(0.38f, 0.26f, 0.14f), 0f), ("Prop_DarkWood", new Color(0.22f, 0.14f, 0.08f), 0f), ("Prop_Plank", new Color(0.50f, 0.36f, 0.20f), 0f),
            ("Prop_Stone", new Color(0.40f, 0.39f, 0.37f), 0f), ("Prop_Iron", new Color(0.12f, 0.12f, 0.13f), 0f), ("Prop_Shingle", new Color(0.30f, 0.12f, 0.07f), 0f),
            ("Prop_Cloth", new Color(0.50f, 0.12f, 0.08f), 0f), ("Prop_Linen", new Color(0.85f, 0.80f, 0.68f), 0f), ("Prop_Fire", new Color(1f, 0.55f, 0.15f), 2.5f),
            ("Prop_Paper", new Color(0.86f, 0.80f, 0.64f), 0f), ("Prop_Wax", new Color(0.92f, 0.88f, 0.74f), 0f), ("Prop_Flower", new Color(0.78f, 0.18f, 0.22f), 0f),
            ("Prop_Leaf", new Color(0.24f, 0.42f, 0.18f), 0f), ("Prop_Silt", new Color(0.30f, 0.24f, 0.34f), 0f), ("Prop_Crystal", new Color(0.50f, 0.22f, 0.90f), 1.6f),
            ("Prop_Seal", new Color(0.62f, 0.10f, 0.08f), 0f),
            ("Prop_KrakenSkin", new Color(0.36f, 0.10f, 0.18f), 0f), ("Prop_KrakenSucker", new Color(0.85f, 0.60f, 0.60f), 0f),   // the Chapter III kraken's colours
        };

        internal static Material MakeMat(string folder, string name, Color c, float emit)
        {
            string p = folder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", name.StartsWith("Prop_Crystal") || name.StartsWith("Mark_") || name == "Prop_KrakenSkin" ? 0.75f : name.StartsWith("Hide_Eel") ? 0.55f : 0.12f);
            if (emit > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emit); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int i = folder.LastIndexOf('/');
            EnsureFolder(folder.Substring(0, i));
            AssetDatabase.CreateFolder(folder.Substring(0, i), folder.Substring(i + 1));
        }

        internal static void Remap(string modelPath, Dictionary<string, Material> mats)
        {
            if (!(AssetImporter.GetAtPath(modelPath) is ModelImporter imp)) return;
            foreach (var kv in mats) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.SaveAndReimport();
        }

        [MenuItem("Ashvale/Chapter 5/Set up Act 2 model materials")]
        public static void SetupModelMaterials()
        {
            foreach (var (model, folder, list) in ModelMaterials)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(model) == null) continue;
                EnsureFolder(folder);
                var mats = new Dictionary<string, Material>();
                foreach (var (n, c, e) in list) mats[n] = MakeMat(folder, n, c, e);
                Remap(model, mats);
            }
            string pf = PropDir + "/Materials"; EnsureFolder(pf);
            var pm = new Dictionary<string, Material>();
            foreach (var (n, c, e) in PropPalette) pm[n] = MakeMat(pf, n, c, e);
            foreach (var m in new[] { "JobBoard", "Shrine", "VioletSilt", "PrisonWagon", "KrakenTrophy" }) if (Model(m) != null) Remap(PropDir + "/" + m + ".fbx", pm);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- the catacombs (an expedition scene)

        [MenuItem("Ashvale/Chapter 5/Build the Catacombs scene")]
        public static void BuildCatacombs()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) EditorSceneManager.SaveScene(active);
            SetupModelMaterials();
            var ghoul = Ghoul(); var boss = Gravewight();
            var rat = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyDir + "/GiantRat.asset");
            var baseCfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>("Assets/_Game/Data/Dungeon/DungeonConfig.asset");
            string cfgPath = "Assets/_Game/Data/Dungeon/DungeonConfig_Catacombs.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<DungeonConfig>(cfgPath);
            if (cfg == null) { cfg = Object.Instantiate(baseCfg); AssetDatabase.CreateAsset(cfg, cfgPath); } else EditorUtility.CopySerialized(baseCfg, cfg);
            cfg.name = "DungeonConfig_Catacombs";
            cfg.groundMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/City/VM Stone Dark.mat");
            cfg.wallMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/City/VM Stone.mat");
            cfg.ambientLight = new Color(0.07f, 0.08f, 0.09f); cfg.safeZoneCount = 2;
            cfg.wallHeight = 3.2f; cfg.roughness = 0.08f; cfg.smoothingPasses = 2; cfg.chambersMin = 7; cfg.chambersMax = 9;
            var chest = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Game/Data/Loot/Loot_SkeletonCaptain.asset");
            PackMember M(EnemyDefinition e, int mn, int mx) => new PackMember { enemy = e, min = mn, max = mx };
            cfg.packs = new[]
            {
                new PackTemplate { name = "Ghouls", members = new[] { M(ghoul, 2, 3) }, minFloor = 1, maxFloor = 2, weight = 2f, extraPerFloor = 0.5f },
                new PackTemplate { name = "Ghoul and rats", members = new[] { M(ghoul, 1, 2), M(rat, 2, 4) }, minFloor = 1, maxFloor = 2, weight = 1.2f, extraPerFloor = 0.5f },
            };
            cfg.floors = new[] { new FloorSettings { packsMin = 5, packsMax = 6, chestsMin = 1, chestsMax = 2, chestLoot = chest }, new FloorSettings { packsMin = 6, packsMax = 7, chestsMin = 1, chestsMax = 3, chestLoot = chest } };
            EditorUtility.SetDirty(cfg);
            var shrine = ShrinePrefab();
            var decor = new List<GameObject>();
            // the crypt's own decor (the interiors audit, 2026-11-09: Blender/tools/vellmark_catacombs.py), Kenney's if missing
            string[] own = { "VI_CataPillar", "VI_CataUrn", "VI_CataBones", "VI_CataRubble", "VI_CataShoring", "VI_CataOssuary" };
            string[] kenney = { "column", "pot", "rocks", "stones", "wood-support", "barrel" };
            for (int i = 0; i < own.Length; i++)
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Chapter5/Interiors/" + own[i] + ".fbx")
                        ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Kenney/MiniDungeon/" + kenney[i] + ".fbx");
                if (g != null) decor.Add(g);
            }
            AssetDatabase.SaveAssets();

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CatacombsPath) != null) AssetDatabase.DeleteAsset(CatacombsPath);
            AssetDatabase.CopyAsset("Assets/_Game/Scenes/Chapter1 Ashvale/Dungeon.unity", CatacombsPath);
            var scene = EditorSceneManager.OpenScene(CatacombsPath, OpenSceneMode.Single);
            var dm = Object.FindAnyObjectByType<DungeonManager>();
            var so = new SerializedObject(dm);
            so.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DungeonConfig>(cfgPath);
            so.FindProperty("startFloor").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            dm.dungeonId = "catacombs"; dm.regionName = "The Catacombs"; dm.floorCount = 2;
            dm.exitScene = GameSession.VellmarkScene; dm.exitArrival = CatacombsJob.ExitArrival; dm.finalBoss = boss; dm.miniBoss = null;
            dm.ambientTemperature = 0f; dm.climate = false;
            dm.arrivalPrompt = "Cold stone and old bones. Something scrapes in the dark ahead.";
            dm.arrivalLine = "The gravediggers say the ghouls hunt by sound, and that something bigger keeps them down here."; dm.leverDoors = false; dm.trapStyle = DungeonManager.TrapStyle.Hollow;
            dm.expeditionQuest = CatacombsJob.Quest; dm.guildJob = true; dm.lastFloorFind = shrine;
            dm.styleDecor = decor.ToArray(); dm.styleDecorScale = 1.5f; dm.puddleMaterial = null; dm.styleLight = new Color(0.6f, 0.75f, 0.55f);
            EditorUtility.SetDirty(dm);
            EditorSceneManager.SaveScene(scene);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == CatacombsPath)) scenes.Add(new EditorBuildSettingsScene(CatacombsPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Chapter5 Vellmark/Vellmark.unity", OpenSceneMode.Single);
            Debug.Log("[Vellmark] Catacombs scene built: 2 floors, ghouls, the Gravewight, the shrine.");
        }

        static GameObject ShrinePrefab()
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/_Game/Prefabs", "Vellmark");
            string path = PrefabDir + "/ShrineOfThree.prefab";
            var root = new GameObject("Shrine of the Three");
            root.layer = Layers.Interactable;
            var col = root.AddComponent<BoxCollider>(); col.size = new Vector3(2.4f, 2.2f, 1.2f); col.center = new Vector3(0f, 1.1f, 0f);
            root.AddComponent<ShrineOfThree>();
            PlaceModel(root.transform, "Shrine", "Model");
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
