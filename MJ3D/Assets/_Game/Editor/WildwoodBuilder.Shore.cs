using System.Collections.Generic;
using Ashvale.Assault;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XI's shore (build plan step 5; design §9): Scenes/Chapter11 Jungle/Shore.unity — the jungle's edge, a band
    /// of reeds, the cold camp in a hollow among them, three spyglass spots along the water, the sewer's outfall pipe,
    /// and across the Crown Mere the Capital on its island (<see cref="CapitalShape"/>'s far view) with three patrols on
    /// the Harbour Wall to watch. Menu "Ashvale/Chapter 11/Build Shore (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string ShorePath = JungleDir + "/Shore.unity";
        /// <summary>The island's centre from the shore scene's origin (the camp side).</summary>
        public static readonly Vector3 ShoreCapital = new Vector3(0f, -1f, 650f);

        [MenuItem("Ashvale/Chapter 11/Build Shore (scene)")]
        public static void BuildShore()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Shore] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            JungleItems();
            JungleQuests();
            Quest(AssaultStory.QuestNight, "The Night of the Assault", "Dusk, rain, and the four of you at the outfall pipe. Each has a part: Nyx the bell, Ezra the Water Gate, Vaelor the ward, and you under it all, through the sewers to open the Iron Gate.",
                "", AssaultStory.WardensWon, "Open the way to the Golden Gate", 4000);
            var scene = BuilderUtil.NewEmptyScene();
            CapitalShape.Bank = new MeshBank(JungleDir + "/Shore-Meshes");   // the city's meshes beside the scene, not in it
            Materials();
            JungleMaterials();
            Lighting();
            RenderSettings.fog = true; RenderSettings.fogStartDistance = 300f; RenderSettings.fogEndDistance = 1400f; RenderSettings.fogColor = new Color(0.45f, 0.5f, 0.52f);
            var dn = Object.FindFirstObjectByType<DayNightLighting>();
            if (dn != null) { var so = new SerializedObject(dn); so.FindProperty("fogStart").floatValue = 300f; so.FindProperty("fogEnd").floatValue = 1400f; so.ApplyModifiedPropertiesWithoutUndo(); }

            var root = new GameObject("Shore");
            var mgr = root.AddComponent<ShoreManager>();
            root.AddComponent<AssaultWeather>();
            var walk = new GameObject("Walkable").transform; walk.SetParent(root.transform, false);
            var ground = BuilderUtil.Shape(PrimitiveType.Plane, "Ground", walk, new Vector3(0f, 0f, -55f), new Vector3(32f, 1f, 22f), mJGround, true, null, true);
            ground.layer = groundLayer; ground.isStatic = true;
            Box("Edge South", walk, new Vector3(0f, 2f, -164f), new Vector3(330f, 4f, 2f), null, wallLayer);
            Box("Edge West", walk, new Vector3(-160f, 2f, -55f), new Vector3(2f, 4f, 220f), null, wallLayer);
            Box("Edge East", walk, new Vector3(160f, 2f, -55f), new Vector3(2f, 4f, 220f), null, wallLayer);
            Box("The Water", walk, new Vector3(0f, 2f, 52f), new Vector3(330f, 4f, 2f), null, wallLayer);   // the lake: no swimming to the island
            var mud = new GameObject("Mud").transform; mud.SetParent(walk, false);   // the lake's muddy edge, 16 m deep
            for (int row = 0; row < 2; row++) MudWay(mud, new Vector3(-160f, 0f, 40f + row * 8f), new Vector3(160f, 0f, 40f + row * 8f), 9f, 4300 + row);
            var lake = BuilderUtil.Shape(PrimitiveType.Plane, "Crown Mere", root.transform, new Vector3(0f, -0.2f, 650f), new Vector3(180f, 1f, 122f), mJWater, false, null, true);
            lake.isStatic = true;
            AssaultKitSetup.Piece("AK_Island", root.transform, ShoreCapital + Vector3.up * 0.4f, Quaternion.identity, new Vector3(320f, 1f, 320f));
            var capital = CapitalShape.Build(root.transform, ShoreCapital, false);

            // the reeds along the water, the camp hidden in them
            var rng = new System.Random(4242);
            var keep = new List<Vector4>();
            Vector3 campAt = new Vector3(-40f, 0f, 22f);
            keep.Add(new Vector4(campAt.x, campAt.z, 7f, 0f));
            for (int i = 0; i < 900; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 155f, 0f, 6f + (float)rng.NextDouble() * 36f);
                if (Blocked(p, new List<Vector3[]>(), keep, 0f)) continue;
                AKit(rng.NextDouble() < 0.6 ? "AK_Papyrus" : "AK_Rushes", walk, p, (float)rng.NextDouble() * 360f, 1.2f + (float)rng.NextDouble() * 0.6f);
            }
            var campGo = AKit("AK_ColdCamp", walk, campAt, 0f, 1f, false) ?? new GameObject("Camp");
            campGo.name = "Cold Camp";
            campGo.layer = interactLayer;
            var cc = campGo.AddComponent<SphereCollider>(); cc.radius = 1.2f;
            var camp = campGo.AddComponent<JungleCamp>(); camp.talk = 2; camp.cold = true;
            AKit("AK_Shelter", walk, campAt + new Vector3(3.5f, 0f, -1.5f), 200f, 1f);
            AKit("AK_DriftLog", walk, campAt + new Vector3(-2.8f, 0f, 1f), 70f, 1f);
            var spots = new Transform[3];
            for (int i = 0; i < 3; i++) { spots[i] = new GameObject("Camp Spot " + i).transform; spots[i].SetParent(walk, false); spots[i].localPosition = campAt + Quaternion.Euler(0f, 30f + i * 100f, 0f) * Vector3.forward * 3f; }

            // the jungle's edge behind
            for (int i = 0, n = 0; i < 4000 && n < 520; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 155f, 0f, -160f + (float)rng.NextDouble() * 150f);
                if (p.z > -40f && rng.NextDouble() < 0.7) continue;   // thinner toward the water
                string k = rng.NextDouble() < 0.4 ? "AK_StranglerFig" : rng.NextDouble() < 0.5 ? "AK_RubberTree" : "AK_BananaPlant";
                var t = AKit(k, walk, p, (float)rng.NextDouble() * 360f, 0.9f + (float)rng.NextDouble() * 0.5f);
                if (t == null) continue;
                if (k != "AK_BananaPlant") { var col = new GameObject("Trunk"); col.transform.SetParent(t.transform, false); col.layer = wallLayer; col.isStatic = true; var cap = col.AddComponent<CapsuleCollider>(); cap.radius = k == "AK_StranglerFig" ? 1.6f : 0.4f; cap.height = 3f; cap.center = Vector3.up * 1.5f; }
                n++;
            }

            // the outfall: the drains come out under the water here, by the old pier
            var outfall = new GameObject("Outfall").transform; outfall.SetParent(walk, false); outfall.localPosition = new Vector3(80f, 0f, 40f);
            AKit("AK_Outfall", walk, new Vector3(80f, 0f, 44f), 0f, 1.6f);
            AKit("AK_OldPier", walk, new Vector3(92f, 0.05f, 46f), 0f, 1.2f);

            // three spyglass spots, each watching one patrol on the Harbour Wall
            (float a0, float a1, Vector3 at, string learnt)[] watch =
            {
                (160f, 176f, new Vector3(-110f, 0f, 38f), "Two spears walk the Harbour Wall between the bell tower and the Water Gate, and stop at the gate to talk. Every few minutes."),
                (184f, 206f, new Vector3(0f, 0f, 40f), "A crossbowman paces the wall west of the Water Gate, slow, never looking down."),
                (128f, 150f, new Vector3(110f, 0f, 36f), "A lantern goes along the eastern stretch, past the bell tower and back. One man, on his own."),
            };
            for (int i = 0; i < watch.Length; i++)
            {
                var pat = new GameObject("Far Patrol " + i);
                pat.transform.SetParent(capital, false);
                var pts = new Vector3[5];
                for (int k = 0; k < pts.Length; k++) pts[k] = ShoreCapital + CapitalLayout.Polar(CapitalLayout.HarbourR - 0.4f, Mathf.Lerp(watch[i].a0, watch[i].a1, k / 4f)) + Vector3.up * 10.2f;
                pat.transform.position = pts[0];
                var fp = pat.AddComponent<FarPatrol>(); fp.points = pts;
                var vis = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_c11_guard_crossbow.prefab")
                          ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_ww_guard.prefab");
                if (vis != null) { var v = (GameObject)PrefabUtility.InstantiatePrefab(vis, pat.transform); v.transform.localPosition = Vector3.zero; v.transform.localScale = Vector3.one * 2.2f; }   // (seen at 400 m over the merlons)
                var lamp = new GameObject("Lantern").AddComponent<Light>(); lamp.transform.SetParent(pat.transform, false); lamp.transform.localPosition = new Vector3(0.4f, 1.6f, 0.3f);
                lamp.type = LightType.Point; lamp.range = 8f; lamp.intensity = 3f; lamp.color = new Color(1f, 0.7f, 0.35f); lamp.shadows = LightShadows.None;
                var spot = AKit(i == 1 ? "AK_ShoreRock" : "AK_ShoreLog", walk, watch[i].at, i * 50f, 0.9f, false) ?? new GameObject("Spyglass Spot");
                spot.name = "Spyglass " + (i + 1);
                spot.layer = interactLayer;
                var sc = spot.AddComponent<SphereCollider>(); sc.radius = 1.4f; sc.center = Vector3.up * 0.6f;
                var sg = spot.AddComponent<Spyglass>(); sg.index = i; sg.patrol = fp; sg.learnt = watch[i].learnt;
                // Vaelor's spyglass on its tripod beside the spot, looking out at the wall
                var glassSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Resources/CutsceneProps/CP_Spyglass.fbx");
                if (glassSrc != null)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(glassSrc, walk);
                    g.name = "Spyglass Tripod " + (i + 1);
                    Vector3 at = watch[i].at + new Vector3(2.4f, 0f, 0.4f);
                    Vector3 look = ShoreCapital + CapitalLayout.Polar(CapitalLayout.HarbourR, Mathf.Lerp(watch[i].a0, watch[i].a1, 0.5f)) - at; look.y = 0f;
                    g.transform.localPosition = at; g.transform.rotation = Quaternion.LookRotation(look);
                }
            }

            // the Three
            var three = new JungleWalker[3];
            (JungleWalker.Who who, string look)[] who = { (JungleWalker.Who.Vaelor, "V5_c1_aldric"), (JungleWalker.Who.Ezra, "C4_Ezra"), (JungleWalker.Who.Nyx, "V5_nyx") };
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject(who[i].who.ToString());
                go.transform.SetParent(root.transform, false); go.transform.position = spots[i].position;
                go.layer = interactLayer;
                var agent = go.AddComponent<NavMeshAgent>(); agent.radius = 0.4f; agent.height = 1.8f;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/" + who[i].look + ".prefab");
                if (src != null) { var v = (GameObject)PrefabUtility.InstantiatePrefab(src, go.transform); v.transform.localPosition = Vector3.zero; }
                go.AddComponent<Player.CharacterAnimator>();
                var w = go.AddComponent<JungleWalker>(); w.who = who[i].who; w.talkLeader = i == 0;
                var col = go.AddComponent<CapsuleCollider>(); col.radius = 0.5f; col.height = 1.8f; col.center = Vector3.up * 0.9f;
                go.AddComponent<SmallTalk>().who = who[i].who;
                three[i] = w;
            }

            var surface = walk.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = JungleDir + "/NavMesh-Shore.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);

            var mso = new SerializedObject(mgr);
            mso.FindProperty("camp").objectReferenceValue = campGo.transform;
            mso.FindProperty("outfall").objectReferenceValue = outfall;
            mso.FindProperty("capital").objectReferenceValue = capital;
            mso.FindProperty("vaelor").objectReferenceValue = three[0];
            mso.FindProperty("ezra").objectReferenceValue = three[1];
            mso.FindProperty("nyx").objectReferenceValue = three[2];
            var cs = mso.FindProperty("campSpots"); cs.arraySize = 3;
            for (int i = 0; i < 3; i++) cs.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            mso.ApplyModifiedPropertiesWithoutUndo();

            ScenePacker.Pack(scene, JungleDir + "/Shore-Scatter.asset");   // the plain kit pieces out of the scene file too
            EditorSceneManager.SaveScene(scene, ShorePath);
            CapitalShape.Bank = null;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == ShorePath)) scenes.Add(new EditorBuildSettingsScene(ShorePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Shore] scene built: " + ShorePath);
        }
    }
}
