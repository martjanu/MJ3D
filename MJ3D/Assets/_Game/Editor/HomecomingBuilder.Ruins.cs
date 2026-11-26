using System.Collections.Generic;
using Ashvale.Homecoming;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX's Ashvale (build plan step 4): Scenes/Chapter9 Ashvale/AshvaleRuins.unity, made from a copy of Chapter
    /// I's Town scene. Everyone gone (no residents, no trade); some houses fallen in (broken walls, burnt beams, rubble,
    /// a thread of smoke), the standing ones scorched; food, water, potions and torches to find; the Hollow's mouth
    /// half buried but open (once she has sent him down); the south gate broken open, a stretch of the road outside it
    /// to walk in by (HomecomingBuilder.RuinsHer.cs, with her places and the counters she keeps). The scene's manager is
    /// <see cref="AshvaleRuins"/>. Menu "Ashvale/Chapter 9/Build Ashvale in ruins (scene)".
    /// </summary>
    public static partial class HomecomingBuilder
    {
        public const string RuinsPath = SceneDir + "/AshvaleRuins.unity";
        const string TownPath = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";
        const string FK = "Assets/_Game/Art/ForestKit/";
        /// <summary>The buildings that fell in (by name in the Town scene).</summary>
        static readonly string[] Fallen = { "House 1", "House 3", "Hobb's Barn", "General Trader" };

        static Material mAsh, mScorch;

        [MenuItem("Ashvale/Chapter 9/Build Ashvale in ruins (scene)")]
        public static void BuildRuins()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Homecoming] stop play mode first"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter9 Ashvale");
            MakeLeaders();   // (before the scene opens: it would unload them)
            AssetDatabase.DeleteAsset(RuinsPath);
            if (!AssetDatabase.CopyAsset(TownPath, RuinsPath)) { Debug.LogError("[Homecoming] couldn't copy the town"); return; }
            var scene = EditorSceneManager.OpenScene(RuinsPath, OpenSceneMode.Single);
            mAsh = BuilderUtil.LitMaterial("Assets/_Game/Materials/Westlands/WL Ash.mat", new Color(0.13f, 0.12f, 0.11f), 0.05f);
            mScorch = BuilderUtil.LitMaterial("Assets/_Game/Materials/Westlands/WL Scorch.mat", new Color(0.07f, 0.065f, 0.06f), 0.02f);

            var town = GameObject.Find("Town").transform;
            // nobody lives here now
            foreach (var n in new[] { "Town Manager", "Spot elin_herbs", "Spot inn_corner" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
            foreach (var n in new[] { "Residents", "NPC Spots" }) { var c = town.Find(n); if (c != null) Object.DestroyImmediate(c.gameObject); }
            foreach (var spot in Object.FindObjectsByType<NpcSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Object.DestroyImmediate(spot.gameObject);
            // the market's stalls knocked over and left
            var sq = GameObject.Find("Square Props");
            if (sq != null) foreach (Transform t in sq.transform) if (t.name.StartsWith("stall")) t.localRotation = Quaternion.Euler(0f, t.localEulerAngles.y, 78f);

            var ruins = new GameObject("Ruins").transform;
            var buildings = town.Find("Buildings");
            // the painted names of who lived where: nobody does now
            if (buildings != null) foreach (var tm in buildings.GetComponentsInChildren<TextMesh>(true)) tm.gameObject.SetActive(false);
            int k = 0;
            foreach (var name in Fallen)
            {
                var b = buildings != null ? buildings.Find(name) : null;
                if (b == null) { Debug.LogWarning("[Homecoming] no building " + name); continue; }
                var bounds = Bounds(b.gameObject);
                b.gameObject.SetActive(false);
                FallenHouse(ruins, bounds, b.eulerAngles.y, k++);
            }
            // the standing ones: soot up their walls, ash on the ground before them
            if (buildings != null)
                foreach (Transform b in buildings)
                {
                    if (!b.gameObject.activeSelf || b.GetComponentInChildren<Renderer>() == null || b.name.StartsWith("Crops") || b.name == "Field") continue;
                    var bb = Bounds(b.gameObject);
                    if (bb.size.x < 3f) continue;
                    Patch(ruins, new Vector3(bb.center.x + bb.extents.x * 0.4f, 0.03f, bb.min.z - 0.8f), 2.2f);
                    Patch(ruins, new Vector3(bb.center.x - bb.extents.x * 0.5f, 0.03f, bb.max.z + 0.8f), 1.6f);
                }
            // the square: a burnt cart, scorched cobbles, a thread of smoke still from the inn's back
            Patch(ruins, new Vector3(-3f, 0.03f, 4f), 3.5f);
            Patch(ruins, new Vector3(5f, 0.03f, -6f), 2.6f);
            Smoke(ruins, new Vector3(30f, 0f, -2f), 0.8f);

            // the Hollow's mouth: half buried in fallen rock, but open
            var mouth = town.Find("Mossfang Hollow Entrance");
            if (mouth != null)
            {
                var door = mouth.GetComponentInChildren<Doorway>();
                if (door != null)
                {
                    door.requiresRegistration = false;
                    door.keyFlag = HomecomingStory.DownTheHollow; door.keyItem = null;
                    door.lockedMessage = "Not yet. Someone's standing by the way down — talk to them first.";
                    EditorUtility.SetDirty(door);
                }
                var plate = mouth.Find("Name Plate");
                if (plate != null) plate.gameObject.SetActive(false);   // the guild's painted board is gone
                var c = mouth.position;
                for (int i = 0; i < 7; i++)
                {
                    Vector3 p = c + Quaternion.Euler(0f, -60f + i * 22f, 0f) * new Vector3(0f, 0f, -4.6f);
                    if (i == 3) continue;   // the way in
                    Kit(i % 2 == 0 ? "FK_Boulder" : "FK_RockB", ruins, p, i * 51f, 0.8f + (i % 3) * 0.2f, true);
                }
            }
            // the south gate: broken open, the road he walks in by (and nothing back that way now)
            SouthRoad(town, ruins);
            SquareWell(town);

            // what's left to take: food, water, potions, torches
            Stash(ruins, "c9_ashvale_inn", new Vector3(20f, 0f, 5.5f), new[] { "item_bread", "item_waterskin", "item_cooked_meat" }, new[] { 3, 2, 2 }, 0);
            Stash(ruins, "c9_ashvale_alchemist", new Vector3(-23f, 0f, -2f), new[] { "item_minor_health_potion", "item_minor_mana_potion" }, new[] { 4, 3 }, 0);
            Stash(ruins, "c9_ashvale_guild", new Vector3(4f, 0f, 19f), new[] { "item_torch", "item_waterskin", "item_red_apple" }, new[] { 4, 1, 4 }, 60);
            Stash(ruins, "c9_ashvale_house", new Vector3(8f, 0f, -22f), new[] { "item_bread", "item_red_apple", "item_torch" }, new[] { 2, 3, 2 }, 15);

            // the manager, her place at the Hollow's mouth, the way in from the road
            var mgrGo = new GameObject("Ashvale In Ruins");
            var mgr = mgrGo.AddComponent<AshvaleRuins>();
            var her = new GameObject("Her Spot").transform; her.SetParent(mgrGo.transform, false);
            her.position = HerRoadAt;   // on the road inside the gate until they meet (the user, 2026-11-25)
            her.rotation = Quaternion.LookRotation(GateLineAt - HerRoadAt);
            var so = new SerializedObject(mgr);
            so.FindProperty("elin").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/npc_c9_elin.asset");
            so.FindProperty("lira").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/npc_c9_lira.asset");
            so.FindProperty("herSpot").objectReferenceValue = her;
            var mouthSpot = new GameObject("Hollow Mouth").transform; mouthSpot.SetParent(mgrGo.transform, false);
            mouthSpot.position = new Vector3(23f, 0f, 25f); mouthSpot.rotation = Quaternion.LookRotation(new Vector3(-0.45f, 0f, -1f));
            so.FindProperty("hollowSpot").objectReferenceValue = mouthSpot;
            var line = new GameObject("Gate Line").transform; line.SetParent(mgrGo.transform, false); line.position = GateLineAt;
            so.FindProperty("gateLine").objectReferenceValue = line;
            // the betrayal and the assault
            so.FindProperty("vaelor").objectReferenceValue = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/" + TravellerFight.VaelorNpc + ".asset");
            so.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AI.EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            AI.EnemyDefinition Def(string dir, string id) => AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>("Assets/_Game/Data/Enemies/" + dir + "/" + id + ".asset");
            so.FindProperty("soldier").objectReferenceValue = Def("Westlands", "c9_soldier");
            so.FindProperty("archer").objectReferenceValue = Def("Westlands", "c9_army_archer");
            so.FindProperty("mage").objectReferenceValue = Def("Westlands", "c9_battle_mage");
            so.FindProperty("commander").objectReferenceValue = Def("Hollow9", "c9_commander");
            so.FindProperty("herElin").objectReferenceValue = Def("Hollow9", "c9_her_elin");
            so.FindProperty("herLira").objectReferenceValue = Def("Hollow9", "c9_her_lira");
            Transform Mark(string name, Vector3 at, float yaw) { var t = new GameObject(name).transform; t.SetParent(mgrGo.transform, false); t.position = at; t.rotation = Quaternion.Euler(0f, yaw, 0f); return t; }
            // the ways the squads come in: the west side, the south-west by the barn, the north by the church, the east
            Vector3[] ways = { new Vector3(-36f, 0f, 22f), new Vector3(-36f, 0f, -6f), new Vector3(-14f, 0f, -36f), new Vector3(-6f, 0f, 36f), new Vector3(38f, 0f, -12f) };
            var entries = so.FindProperty("armyEntries"); entries.arraySize = ways.Length;
            for (int i = 0; i < ways.Length; i++) entries.GetArrayElementAtIndex(i).objectReferenceValue = Mark("Army Way In " + (i + 1), ways[i], 0f);
            so.FindProperty("commanderSpot").objectReferenceValue = Mark("Commander", new Vector3(24f, 0f, -33f), 0f);
            so.FindProperty("gateSpot").objectReferenceValue = Mark("Her At The Gate", new Vector3(24f, 0f, -37f), 0f);
            so.FindProperty("gateHeroSpot").objectReferenceValue = Mark("Hero Before The Gate", new Vector3(24f, 0f, -27f), 180f);
            so.ApplyModifiedPropertiesWithoutUndo();
            // the houses that can burn: every one still standing
            if (buildings != null)
                foreach (Transform b in buildings)
                {
                    if (!b.gameObject.activeSelf || b.GetComponentInChildren<Renderer>() == null || b.name.StartsWith("Crops") || b.name == "Field" || b.name == "Bell Tower Kit") continue;
                    var bb = Bounds(b.gameObject);
                    if (bb.size.x < 3f || bb.size.z < 3f) continue;
                    var house = b.gameObject.AddComponent<BurningHouse>();
                    house.center = bb.center; house.size = bb.size;
                }
            var sp = new GameObject("Spawn - " + HomecomingStory.ArriveFromRoad).AddComponent<SpawnPoint>();
            sp.id = HomecomingStory.ArriveFromRoad; sp.transform.SetParent(mgrGo.transform, false);
            sp.transform.position = RoadArrivalAt; sp.transform.rotation = Quaternion.identity;   // outside the gate, facing it
            var gsp = new GameObject("Spawn - gallery_ashvale_ruins").AddComponent<SpawnPoint>();
            gsp.id = "gallery_ashvale_ruins"; gsp.transform.SetParent(mgrGo.transform, false);
            gsp.transform.position = new Vector3(20f, 0.1f, 18f);

            // the interiors: Ashvale's own furniture (copied in from Town), damaged (the interiors audit, 2026-11-09)
            // her day's places first (the debris keeps clear of her spots and her bedroll)
            HerPlaces(mgrGo.transform, buildings);
            Debug.Log("[Ruins] " + AshvaleRuinsDamage.Run());
            // the two counters left standing: hers to open (after the damage, which keeps clear of the service points)
            KeepCounters(buildings);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, RuinsPath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == RuinsPath)) scenes.Add(new EditorBuildSettingsScene(RuinsPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Homecoming] Ashvale in ruins built: " + RuinsPath);
        }

        /// <summary>The army's commander and her (as the government's battle mage, Elin or Lira). Their looks: Blender/tools/ch9_people.py.</summary>
        static void MakeLeaders()
        {
            const string dir = "Assets/_Game/Data/Enemies/Hollow9";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/_Game/Data/Enemies", "Hollow9");
            AI.EnemyDefinition Def(string id, string name, string visual, float hp, float dmg, float armor, float speed, int xp)
            {
                string path = dir + "/" + id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>(path);
                if (d == null) { d = ScriptableObject.CreateInstance<AI.EnemyDefinition>(); AssetDatabase.CreateAsset(d, path); }
                d.id = id; d.displayName = name; d.maxHealth = hp; d.attackDamage = dmg; d.armor = armor; d.moveSpeed = speed; d.xp = xp;
                d.aggroRange = 60f; d.leashRange = 120f; d.relentless = true; d.packAlertRadius = 30f; d.masteryKills = 1; d.lootTable = null; d.scale = 1f;
                d.creature = AI.CreatureKind.None; d.creatureModel = null; d.windup = 0.6f; d.recovery = 0.45f; d.attackCooldown = 1.4f; d.knockback = 1f;
                d.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + visual + ".prefab");
                EditorUtility.SetDirty(d);
                return d;
            }
            var c = Def("c9_commander", "The Commander", "V5_c9_commander", 3500f, 60f, 20f, 4.0f, 1200);
            c.isRanged = false; c.attackRange = 1.7f; c.scale = 1.15f; c.role = AI.EnemyRole.Captain; c.auraRadius = 16f; c.auraDamageBonus = 0.3f; c.auraSpeedBonus = 0.15f;
            EditorUtility.SetDirty(c);
            foreach (var who in new[] { ("c9_her_elin", "Elin", "V5_c9_elin_mage"), ("c9_her_lira", "Lira", "V5_c9_lira_mage") })
            {
                var h = Def(who.Item1, who.Item2, who.Item3, 9000f, 85f, 10f, 4.2f, 1500);   // (balance 2026-10-30: 6000/70 fell in ~35 s with Vaelor at your side)
                h.isRanged = true; h.attackRange = 13f; h.projectileSpeed = 18f; h.attackType = Combat.DamageType.Holy; h.projectileColor = new Color(1f, 0.85f, 0.35f);
                EditorUtility.SetDirty(h);
            }
            AssetDatabase.SaveAssets();
        }

        static Bounds Bounds(GameObject g)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one * 4f);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject Kit(string fbx, Transform parent, Vector3 world, float yaw, float scale, bool solid)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(FK + fbx + ".fbx");
            if (src == null) { Debug.LogWarning("[Homecoming] missing " + fbx); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = world; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.isStatic = true;
            if (solid)
            {
                var b = Bounds(go);
                var col = go.AddComponent<BoxCollider>();
                col.center = go.transform.InverseTransformPoint(b.center); col.size = new Vector3(b.size.x, b.size.y, b.size.z) / scale * 0.85f;
                go.layer = LayerMask.NameToLayer("Wall");
            }
            return go;
        }

        /// <summary>A house fallen in, on its old footprint: the stone stumps of its walls (with gaps), its roof beams
        /// burnt and down across the floor, heaps of rubble, ash over everything, a thread of smoke.</summary>
        static void FallenHouse(Transform parent, Bounds b, float yaw, int seed)
        {
            var root = new GameObject("Fallen House " + seed).transform; root.SetParent(parent, false);
            var rng = new System.Random(4400 + seed);
            Vector3 c = new Vector3(b.center.x, 0f, b.center.z);
            float hx = Mathf.Max(2.5f, b.extents.x), hz = Mathf.Max(2.5f, b.extents.z);
            // the floor: ash
            var ash = BuilderUtil.Shape(PrimitiveType.Cube, "Ash", root, c + Vector3.up * 0.02f, new Vector3(hx * 2f, 0.04f, hz * 2f), mAsh, false);
            ash.isStatic = true;
            // the wall stumps (Blender/tools/ruin_pieces.py): 2 m runs broken off ragged, a gap here and there
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float len = alongX ? hx * 2f : hz * 2f;
                int pieces = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                for (int i = 0; i < pieces; i++)
                {
                    if (rng.NextDouble() < 0.25) continue;   // fallen right down
                    float along = -len / 2f + 1f + i * 2f;
                    Vector3 p = alongX ? c + new Vector3(along, 0f, side == 0 ? hz : -hz) : c + new Vector3(side == 2 ? hx : -hx, 0f, along);
                    bool low = rng.NextDouble() < 0.45;
                    Ruin(low ? "AVR_WallStumpLow" : "AVR_WallStump", root, p, (alongX ? 0f : 90f) + (side % 2 == 1 ? 180f : 0f));
                    var col = new GameObject("Stump").AddComponent<BoxCollider>();
                    float h = low ? 0.7f : 1.2f;
                    col.transform.SetParent(root, false); col.transform.position = p + Vector3.up * (h / 2f);
                    col.size = alongX ? new Vector3(2f, h, 0.5f) : new Vector3(0.5f, h, 2f);
                    col.gameObject.layer = LayerMask.NameToLayer("Wall"); col.gameObject.isStatic = true;
                }
            }
            // the roof's beams, burnt, down across the floor
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = c + new Vector3(((float)rng.NextDouble() * 2f - 1f) * hx * 0.55f, 0f, ((float)rng.NextDouble() * 2f - 1f) * hz * 0.55f);
                var beam = Ruin("AVR_BurntBeam", root, p, (float)rng.NextDouble() * 360f);
                if (beam != null) { var bc = beam.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.11f, 0f); bc.size = new Vector3(0.3f, 0.25f, 3f); beam.layer = LayerMask.NameToLayer("Wall"); }
            }
            // rubble heaps
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = c + new Vector3(((float)rng.NextDouble() * 2f - 1f) * hx * 0.6f, 0f, ((float)rng.NextDouble() * 2f - 1f) * hz * 0.6f);
                var heap = Ruin("AVR_Rubble", root, p, (float)rng.NextDouble() * 360f);
                if (heap != null) { var bc = heap.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.4f, 0f); bc.size = new Vector3(1.8f, 0.8f, 1.4f); heap.layer = LayerMask.NameToLayer("Wall"); }
            }
            // a corner post still standing
            var post = Ruin("AVR_CharredPost", root, c + new Vector3(hx - 0.2f, 0f, -hz + 0.2f), (float)rng.NextDouble() * 360f);
            if (post != null) { var bc = post.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 1.1f, 0f); bc.size = new Vector3(0.3f, 2.2f, 0.3f); post.layer = LayerMask.NameToLayer("Wall"); }
            if (seed % 2 == 0) Smoke(root, c, 0.9f);
        }

        /// <summary>A ruin piece (Art/Props/Ashvale/Ruins, from Blender/tools/ruin_pieces.py) where it stands in the world.</summary>
        static GameObject Ruin(string name, Transform parent, Vector3 world, float yaw)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Props/Ashvale/Ruins/" + name + ".fbx");
            if (src == null) { Debug.LogWarning("[Homecoming] missing ruin piece " + name); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = world; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.isStatic = true;
            return go;
        }

        /// <summary>A dark scorch on the ground (soot fanned out from a wall, burnt cobbles).</summary>
        static void Patch(Transform parent, Vector3 at, float r)
        {
            var g = BuilderUtil.Shape(PrimitiveType.Cylinder, "Scorch", parent, at, new Vector3(r * 2f, 0.01f, r * 1.4f), mScorch, false);
            g.transform.rotation = Quaternion.Euler(0f, at.x * 37f % 360f, 0f);
            g.isStatic = true;
        }

        static void Smoke(Transform parent, Vector3 at, float size)
        {
            var s = new GameObject("Smoke").AddComponent<RuinSmoke>();
            s.transform.SetParent(parent, false); s.transform.position = at + Vector3.up * 0.5f;
            s.size = size;
        }

        /// <summary>Something left behind to take (a crate or a barrel that remembers what was taken; the Wildwood's stash).</summary>
        static void Stash(Transform parent, string id, Vector3 at, string[] items, int[] counts, int gold)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Saltreach/SR_Crate.fbx");
            var go = src != null ? (GameObject)PrefabUtility.InstantiatePrefab(src, parent) : new GameObject("Crate");
            go.name = "Left Behind " + id;
            go.transform.position = at;
            go.layer = LayerMask.NameToLayer("Interactable");
            var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 0.9f, 1f); bc.center = new Vector3(0f, 0.45f, 0f);
            go.AddComponent<Corpse>();
            var stash = go.AddComponent<Wildwood.HutStash>();
            stash.id = id;
            stash.items = System.Array.ConvertAll(items, n => AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + n + ".asset"));
            stash.counts = counts; stash.gold = gold;
            foreach (var it in stash.items) if (it == null) Debug.LogWarning("[Homecoming] a stash item is missing in " + id);
        }
    }
}
