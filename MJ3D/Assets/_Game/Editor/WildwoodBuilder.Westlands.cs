using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Homecoming;
using Ashvale.Wildwood;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX's roads (build plan step 5 and 12): Scenes/Chapter9 Ashvale/Westlands.unity — the Wildwood's systems in
    /// chapter-9 mode (<see cref="WildwoodManager"/> with chapter 9), five regions 1 km apart: the Western Meadows and the
    /// Empty Farmsteads west to Ashvale (the road wardens and the villages' volunteers, refugees on the road), then the
    /// flight home at five stars: the Ashwood, the Long River (wade it by night to lose the dogs) and the Lake Shore (the
    /// government's army, bounty hunters, trackers). Also the council's hall and the five montage sets of the opening.
    /// Menu "Ashvale/Chapter 9/Build Westlands (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string WestlandsPath = HomecomingBuilder.SceneDir + "/Westlands.unity";
        const string WestEnemyDir = "Assets/_Game/Data/Enemies/Westlands";
        const string WestMatDir = "Assets/_Game/Materials/Westlands";
        const string FT = "Assets/_Game/Art/Kenney/FantasyTown/", DS = "Assets/_Game/Art/Kenney/Desert/";
        const string AVK = "Assets/_Game/Art/Props/Ashvale/Kit/", GK = "Assets/_Game/Art/GreyspineKit/", SR = "Assets/_Game/Art/Saltreach/";

        static Material mField, mSand, mSnow, mCobble, mWhite, mRed, mSea;

        [MenuItem("Ashvale/Chapter 9/Build Westlands (scene)")]
        public static void BuildWestlands()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Westlands] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            foreach (var (root, name) in new[] { ("Assets/_Game/Materials", "Westlands"), ("Assets/_Game/Data/Enemies", "Westlands"), ("Assets/_Game/Scenes", "Chapter9 Ashvale") })
                if (!AssetDatabase.IsValidFolder(root + "/" + name)) AssetDatabase.CreateFolder(root, name);

            var scene = BuilderUtil.NewEmptyScene();
            Materials();
            WestMaterials();
            Lighting();
            List<HunterSpec> specs;
            enemyDir = WestEnemyDir;
            try { specs = MakeWestHunters(); }
            finally { enemyDir = EnemyDir; }
            var mgr = new GameObject("Westlands").AddComponent<WildwoodManager>();
            var mso = new SerializedObject(mgr);
            mso.FindProperty("chapter").intValue = 9;
            mso.FindProperty("companion").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Ashvale.Npc.NpcDefinition>("Assets/_Game/Data/Npcs/" + TravellerFight.VaelorNpc + ".asset");
            mso.ApplyModifiedPropertiesWithoutUndo();
            var dir = mgr.gameObject.AddComponent<SearchDirector>();
            mgr.gameObject.AddComponent<WildwoodWeather>();
            mgr.gameObject.AddComponent<ForestSounds>();
            WireDirector(dir, specs);

            var surfaces = new List<NavMeshSurface>();
            for (int r = HomecomingStory.Meadows; r <= HomecomingStory.LakeShore; r++) surfaces.Add(WestRegion(mgr.transform, r));
            Physics.SyncTransforms();
            for (int i = 0; i < surfaces.Count; i++)
            {
                surfaces[i].BuildNavMesh();
                string nav = HomecomingBuilder.SceneDir + "/NavMesh-Westlands-" + (i + 1) + ".asset";
                AssetDatabase.DeleteAsset(nav);
                AssetDatabase.CreateAsset(surfaces[i].navMeshData, nav);
            }
            for (int i = 1; i < surfaces.Count; i++) surfaces[i].gameObject.SetActive(false);
            CouncilHall();
            MontageSets();
            EditorSceneManager.SaveScene(scene, WestlandsPath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == WestlandsPath)) scenes.Add(new EditorBuildSettingsScene(WestlandsPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Westlands] scene built: " + WestlandsPath);
        }

        static void WestMaterials()
        {
            mField = BuilderUtil.LitMaterial(WestMatDir + "/WL Meadow.mat", new Color(0.33f, 0.4f, 0.2f), 0.05f);
            mSand = BuilderUtil.LitMaterial(WestMatDir + "/WL Sand.mat", new Color(0.72f, 0.62f, 0.44f), 0.05f);
            mSnow = BuilderUtil.LitMaterial(WestMatDir + "/WL Snow.mat", new Color(0.88f, 0.9f, 0.94f), 0.2f);
            mCobble = BuilderUtil.LitMaterial(WestMatDir + "/WL Cobbles.mat", new Color(0.42f, 0.4f, 0.38f), 0.1f);
            mWhite = BuilderUtil.LitMaterial(WestMatDir + "/WL Whitewash.mat", new Color(0.86f, 0.84f, 0.8f), 0.1f);
            mRed = BuilderUtil.LitMaterial(WestMatDir + "/WL Lighthouse Red.mat", new Color(0.6f, 0.16f, 0.12f), 0.2f);
            mSea = BuilderUtil.LitMaterial(WestMatDir + "/WL Sea.mat", new Color(0.1f, 0.22f, 0.3f), 0.9f);
        }

        /// <summary>The Wildwood region whose trees and ground growth a Chapter IX region borrows: oaks and birches in the
        /// meadows and the lake shore, the old wood's mix in the Ashwood, pines along the river.</summary>
        static int WestLook(int index) => index == HomecomingStory.Woods ? WildwoodStory.OldForest : index == HomecomingStory.River ? WildwoodStory.Pines : WildwoodStory.Road;

        /// <summary>One Chapter IX region: ground, edge, roads, its features, the patrols, campfires, hiding places, huts,
        /// animals, trees, a start and the way out north. Returns its NavMesh surface.</summary>
        static NavMeshSurface WestRegion(Transform parent, int index)
        {
            var go = new GameObject("Region " + index + " - " + HomecomingStory.RegionName(index));
            go.transform.SetParent(parent, false);
            go.transform.position = Origin(index);
            var region = go.AddComponent<WildwoodRegion>();
            region.index = index;
            region.fog = index == HomecomingStory.River;
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);
            var t = go.transform;
            bool flight = index >= HomecomingStory.Woods;

            var ground = BuilderUtil.Shape(PrimitiveType.Plane, "Ground", t, Vector3.zero, new Vector3(Half / 5f, 1f, Half / 5f),
                index == HomecomingStory.Woods ? mMoss : index == HomecomingStory.Farmsteads ? mGrass : mField, true, null, true);
            ground.layer = groundLayer; ground.isStatic = true;
            for (int side = 0; side < 4; side++)
            {
                Vector3 c = side == 0 ? new Vector3(0f, 2f, Half) : side == 1 ? new Vector3(0f, 2f, -Half) : side == 2 ? new Vector3(Half, 2f, 0f) : new Vector3(-Half, 2f, 0f);
                Vector3 size = side < 2 ? new Vector3(Half * 2f + 4f, 4f, 2f) : new Vector3(2f, 4f, Half * 2f + 4f);
                Box("Edge", t, c, size, null, wallLayer);
            }

            var keepClear = new List<Vector4>();
            var paths = new List<Vector3[]>();
            Vector3 start = new Vector3(0f, 0f, -Half + 12f), exit = new Vector3(0f, 0f, Half - 8f);
            int trees = 0;
            switch (index)
            {
                case HomecomingStory.Meadows:
                    // open grassland under the mountains' foot: the cart road west, a farm, a few copses
                    start = new Vector3(-20f, 0f, -Half + 14f); exit = new Vector3(30f, 0f, Half - 8f);
                    paths.Add(new[] { new Vector3(-Half, 0f, -40f), new Vector3(-30f, 0f, -20f), new Vector3(20f, 0f, 30f), new Vector3(30f, 0f, Half) });
                    Patrol(t, new[] { HunterKind.Guard }, true, false, new Vector3(-24f, 0f, -12f), new Vector3(-30f, 0f, -20f));
                    Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer }, false, true, new Vector3(50f, 0f, -60f), new Vector3(80f, 0f, 0f), new Vector3(40f, 0f, 40f), new Vector3(10f, 0f, -30f));
                    Patrol(t, new[] { HunterKind.Guard, HunterKind.Guard }, false, false, new Vector3(-90f, 0f, -36f), new Vector3(-30f, 0f, -18f), new Vector3(22f, 0f, 34f), new Vector3(-30f, 0f, -18f));
                    Solid(Kit("FK_Poster", t, new Vector3(-26f, 0f, -24f), 140f, 1f), new Vector3(1.6f, 2f, 0.3f));
                    Kit("FK_Signpost", t, new Vector3(-34f, 0f, -16f), 30f, 1f);
                    keepClear.Add(new Vector4(-26f, -20f, 7f, 0f));
                    trees = 160;
                    break;
                case HomecomingStory.Farmsteads:
                    // three farms nobody lives on any more (the monsters came through in spring); fields gone to seed
                    paths.Add(new[] { new Vector3(0f, 0f, -Half), new Vector3(-10f, 0f, -30f), new Vector3(15f, 0f, 40f), new Vector3(0f, 0f, Half) });
                    Farm(t, new Vector3(-60f, 0f, -50f), 30f, "a", keepClear);
                    Farm(t, new Vector3(60f, 0f, 0f), 200f, "b", keepClear);
                    Farm(t, new Vector3(-55f, 0f, 65f), 110f, "c", keepClear);
                    Patrol(t, new[] { HunterKind.Guard, HunterKind.Volunteer }, false, false, new Vector3(-10f, 0f, -30f), new Vector3(15f, 0f, 40f), new Vector3(-10f, 0f, -30f), new Vector3(-6f, 0f, -60f));
                    Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, new Vector3(40f, 0f, -60f), new Vector3(80f, 0f, 50f), new Vector3(20f, 0f, 80f));
                    Patrol(t, new[] { HunterKind.Guard }, true, false, new Vector3(6f, 0f, Half - 18f), new Vector3(0f, 0f, Half - 30f));
                    trees = 280;
                    break;
                case HomecomingStory.Woods:
                    // the Ashwood: thick, dark; the army sweeping it in lines
                    paths.Add(new[] { new Vector3(10f, 0f, -Half), new Vector3(-15f, 0f, -20f), new Vector3(20f, 0f, 50f), new Vector3(0f, 0f, Half) });
                    Patrol(t, new[] { HunterKind.Soldier, HunterKind.Soldier, HunterKind.ArmyArcher }, false, false, new Vector3(-70f, 0f, -40f), new Vector3(-10f, 0f, 0f), new Vector3(60f, 0f, -30f), new Vector3(-10f, 0f, -70f));
                    Patrol(t, new[] { HunterKind.BattleMage, HunterKind.Soldier }, false, false, new Vector3(40f, 0f, 50f), new Vector3(-30f, 0f, 70f), new Vector3(-60f, 0f, 20f));
                    Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, new Vector3(70f, 0f, 80f), new Vector3(20f, 0f, 20f));
                    Patrol(t, new[] { HunterKind.Soldier, HunterKind.ArmyArcher }, true, false, new Vector3(-6f, 0f, Half - 20f), new Vector3(0f, 0f, Half - 40f));
                    break;
                case HomecomingStory.River:
                    // the Long River across the whole region: wade it by night and the dogs lose the scent; the bridge is held
                    Strip(t, "River", new Vector3(-Half, 0.03f, 0f), new Vector3(Half, 0.03f, 0f), 18f, mWater, false);
                    Water(t, new Vector3(0f, 0f, 0f), new Vector2(Half, 9f), true);
                    growthClear.Add(new Vector4(0f, 0f, Half, 10f));
                    var bridge = Kit("FK_Bridge", t, new Vector3(-60f, 0f, 0f), 0f, 2.2f);
                    if (bridge != null) bridge.name = "Bridge";
                    keepClear.Add(new Vector4(-60f, 12f, 8f, 0f)); keepClear.Add(new Vector4(-60f, -12f, 8f, 0f));
                    for (int k = 0; k < 18; k++)
                    {
                        Kit(k % 2 == 0 ? "FK_Reeds" : "FK_Cattails", t, new Vector3(-110f + k * 13f, 0f, (k % 3 == 0 ? 9.6f : -9.6f)), k * 40f, 1f);
                    }
                    Patrol(t, new[] { HunterKind.Soldier, HunterKind.Soldier }, true, false, new Vector3(-60f, 0f, -13f), new Vector3(-60f, 0f, -30f));
                    Patrol(t, new[] { HunterKind.ArmyArcher }, true, false, new Vector3(-56f, 0f, 13f), new Vector3(-56f, 0f, 30f));
                    Patrol(t, new[] { HunterKind.Soldier, HunterKind.BattleMage }, false, false, new Vector3(30f, 0f, -20f), new Vector3(90f, 0f, -18f), new Vector3(60f, 0f, -70f), new Vector3(0f, 0f, -60f));
                    Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound, HunterKind.Hound }, false, false, new Vector3(-20f, 0f, -80f), new Vector3(20f, 0f, -30f), new Vector3(-50f, 0f, -40f));
                    Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, new Vector3(40f, 0f, 40f), new Vector3(-30f, 0f, 60f), new Vector3(70f, 0f, 90f));
                    break;
                case HomecomingStory.LakeShore:
                    // the lake to the east, birches and oaks; the way home goes north along its western shore
                    exit = new Vector3(-40f, 0f, Half - 8f);
                    var lake = BuilderUtil.Shape(PrimitiveType.Cylinder, "Lake", t, new Vector3(65f, 0.02f, 25f), new Vector3(90f, 0.01f, 120f), mWater, false, null, true);
                    lake.isStatic = true;
                    Water(t, new Vector3(65f, 0f, 25f), new Vector2(45f, 60f), false);
                    growthClear.Add(new Vector4(65f, 25f, 46f, 61f));
                    keepClear.Add(new Vector4(65f, 25f, 47f, 0f)); keepClear.Add(new Vector4(65f, 70f, 30f, 0f)); keepClear.Add(new Vector4(65f, -20f, 30f, 0f));
                    for (int k = 0; k < 14; k++)
                    {
                        float a = k * Mathf.PI * 2f / 14;
                        Kit(k % 2 == 0 ? "FK_Reeds" : "FK_Cattails", t, new Vector3(65f + Mathf.Sin(a) * 45.5f, 0f, 25f + Mathf.Cos(a) * 60.5f), k * 30f, 1f);
                    }
                    Kit("FK_Boardwalk", t, new Vector3(18f, 0.05f, 10f), 90f, 1f);
                    var boat = Fit(SR + "SR_Rowboat.fbx", t, new Vector3(23f, 0.05f, 12f), 70f, 0.8f);
                    if (boat != null) boat.isStatic = true;
                    paths.Add(new[] { new Vector3(-10f, 0f, -Half), new Vector3(-30f, 0f, 0f), new Vector3(-40f, 0f, Half) });
                    Patrol(t, new[] { HunterKind.Soldier, HunterKind.ArmyArcher, HunterKind.BattleMage }, false, false, new Vector3(-80f, 0f, -40f), new Vector3(-30f, 0f, 10f), new Vector3(-70f, 0f, 70f));
                    Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Adventurer, HunterKind.Archer }, false, false, new Vector3(0f, 0f, 60f), new Vector3(-60f, 0f, 90f), new Vector3(-90f, 0f, 20f));
                    Patrol(t, new[] { HunterKind.Soldier, HunterKind.Soldier }, true, false, new Vector3(-34f, 0f, Half - 22f), new Vector3(-40f, 0f, Half - 40f));
                    trees = 520;
                    break;
            }
            foreach (var p in paths) for (int i = 0; i + 1 < p.Length; i++) Strip(t, "Road", p[i] + Vector3.up * 0.02f, p[i + 1] + Vector3.up * 0.02f, flight ? 2.5f : 5f, mDirt, false);
            WestBelt(t, index, paths, flight ? 2.5f : 5f);
            if (!flight)
            {
                // the road's refugees (out of the burnt villages toward the mountains): peaceful; harm one and the stars climb
                var road = paths[0];
                Patrol(t, new[] { HunterKind.Traveller, HunterKind.Traveller }, false, false, road[2] + new Vector3(0f, 0f, 1.5f), road[3] + new Vector3(0f, 0f, -8f), road[2] + new Vector3(1.5f, 0f, 0f), road[1] + new Vector3(0f, 0f, 1.5f));
                Patrol(t, new[] { HunterKind.Traveller }, false, true, road[3] + new Vector3(0f, 0f, -10f), road[2] + new Vector3(-1.5f, 0f, 0f), road[1] + new Vector3(-1.5f, 0f, 0f), road[2] + new Vector3(-1.5f, 0f, 0f));
                Cart(t, road, 0.55f, false);
                // a refugees' camp beside the road
                Vector3 camp = index == HomecomingStory.Meadows ? new Vector3(40f, 0f, -10f) : new Vector3(25f, 0f, -45f);
                Kit("FK_CampRing", t, camp, 0f, 1f);
                Solid(Kit("FK_Tent", t, camp + new Vector3(-3.2f, 0f, 2.4f), 160f, 1f), new Vector3(2.2f, 1.4f, 2.6f));
                Solid(Kit("FK_Tent", t, camp + new Vector3(3f, 0f, 2.8f), 210f, 1f), new Vector3(2.2f, 1.4f, 2.6f));
                Kit("FK_LogPile", t, camp + new Vector3(0f, 0f, -3f), 80f, 0.7f);
                Patrol(t, new[] { HunterKind.Traveller }, true, false, camp + new Vector3(1.4f, 0f, -1.2f), camp);
                keepClear.Add(new Vector4(camp.x, camp.z, 8f, 0f));
            }
            keepClear.Add(new Vector4(start.x, start.z, 9f, 0f));
            keepClear.Add(new Vector4(exit.x, exit.z, 9f, 0f));

            Vector3[] fires = { new Vector3(-70f, 0f, -55f), new Vector3(75f, 0f, -75f), new Vector3(-75f, 0f, 75f) };
            for (int i = 0; i < fires.Length; i++) { Campfire(t, fires[i], index * 10 + i + 1); keepClear.Add(new Vector4(fires[i].x, fires[i].z, 5f, 0f)); }

            Vector3[] hide = { new Vector3(-75f, 0f, -80f), new Vector3(60f, 0f, -70f), new Vector3(-20f, 0f, -15f), new Vector3(85f, 0f, 45f), new Vector3(-85f, 0f, 35f), new Vector3(20f, 0f, 85f) };
            for (int i = 0; i < hide.Length; i++)
            {
                var hp = hide[i];
                if (Blocked(hp, paths, keepClear, 6f)) hp += new Vector3(9f, 0f, 9f);
                if (Blocked(hp, paths, keepClear, 6f)) hp += new Vector3(-18f, 0f, 4f);
                var kind = !flight && i == 1 ? HidingPlace.Kind.OverturnedCart : i % 2 == 0 ? HidingPlace.Kind.UnderRock : HidingPlace.Kind.HollowTree;
                HidingSpot(t, hp, "w" + index + "_" + i, kind);
                keepClear.Add(new Vector4(hp.x, hp.z, 4f, 0f));
            }
            if (index != HomecomingStory.Farmsteads)
            {
                Vector3 hut = index == HomecomingStory.Meadows ? new Vector3(70f, 0f, -45f) : index == HomecomingStory.Woods ? new Vector3(-50f, 0f, -20f)
                            : index == HomecomingStory.River ? new Vector3(55f, 0f, 45f) : new Vector3(-75f, 0f, -10f);
                Hut(t, hut, index * 53f % 360f, "hut9_r" + index, Mathf.Clamp(index - 1, 1, 4));
                keepClear.Add(new Vector4(hut.x, hut.z, 8f, 0f));
            }
            switch (index)
            {
                case HomecomingStory.Meadows:
                    Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, new Vector3(60f, 0f, 60f), new Vector3(85f, 0f, 80f), new Vector3(50f, 0f, 95f));
                    Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, new Vector3(-70f, 0f, 40f), new Vector3(-95f, 0f, 75f), new Vector3(-40f, 0f, 70f));
                    break;
                case HomecomingStory.Farmsteads:
                    Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, new Vector3(70f, 0f, 70f), new Vector3(95f, 0f, 40f), new Vector3(40f, 0f, 95f));
                    Animals(t, new[] { HunterKind.Boar }, false, false, new Vector3(-80f, 0f, 0f), new Vector3(-95f, 0f, 30f));
                    break;
                case HomecomingStory.Woods:
                    Animals(t, new[] { HunterKind.Bear }, true, false, new Vector3(70f, 0f, -20f));
                    Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, new Vector3(-60f, 0f, 40f), new Vector3(-90f, 0f, 70f), new Vector3(-30f, 0f, 80f));
                    break;
                case HomecomingStory.River:
                    Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, new Vector3(70f, 0f, -70f), new Vector3(95f, 0f, -40f));
                    break;
                case HomecomingStory.LakeShore:
                    Animals(t, new[] { HunterKind.Bear }, true, false, new Vector3(-90f, 0f, 60f));
                    break;
            }
            Trees(t, WestLook(index), paths, keepClear, trees);

            var startT = new GameObject("Start").transform; startT.SetParent(t, false); startT.localPosition = start + Vector3.up * 0.1f;
            region.start = startT; region.startYaw = 0f;
            if (index == HomecomingStory.Meadows) Spawn(t, GameSession.ArriveChapter9, start, 0f);
            if (index == HomecomingStory.Woods) Spawn(t, HomecomingStory.ArriveFlight, start, 0f);
            Spawn(t, "gallery_westlands_" + index, start, 0f);
            var ex = new GameObject("Exit North").transform; ex.SetParent(t, false); ex.localPosition = exit + Vector3.up * 1.5f;
            var bc = ex.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(14f, 3f, 4f);
            ex.gameObject.layer = triggerLayer;
            ex.gameObject.AddComponent<RegionExit>();
            return surface;
        }

        /// <summary>A well one can drink from and fill a waterskin at (the water window, as at a fountain).</summary>
        public static void WellWater(Transform well)
        {
            // beside the well, not under it: a well's model is scaled (the town's one unevenly)
            var go = new GameObject("Well Water"); go.transform.SetParent(well.parent, false);
            go.transform.position = new Vector3(well.position.x, well.parent != null ? well.parent.position.y : 0f, well.position.z);
            go.layer = LayerMask.NameToLayer("Interactable");
            var col = go.AddComponent<SphereCollider>(); col.radius = 1.1f; col.center = Vector3.up * 0.6f;
            var sp = go.AddComponent<ServicePoint>(); sp.serviceId = ServicePoint.Fountain; sp.label = ServicePoint.WellLabel; sp.range = 2.8f;
        }

        /// <summary>How far the scenery runs on past a region's edge, and how high its hills climb at the far side (m).</summary>
        const float BeltWidth = 110f, BeltRise = 30f;

        /// <summary>Past the edge (the user, 2026-11-25: "no black at the region's edge, real ground or scenery there"): a
        /// ring of ground that rises into hills, and a forest on it, that only the camera sees. No colliders: the edge's
        /// walls keep him in, and neither the NavMesh nor the hunters' sight sees any of it. Along the Long River a valley
        /// is left open and its water runs on into the hills, and every road that leaves the region runs on out through a
        /// valley of its own (the user, 2026-11-25).</summary>
        static void WestBelt(Transform t, int index, List<Vector3[]> paths, float roadWidth)
        {
            var root = new GameObject("Scenery Belt").transform; root.SetParent(t, false);
            bool river = index == HomecomingStory.River;
            float outer = Half + BeltWidth;
            // the roads' ends on the edge, and which way they go on (straight out of that side)
            var ways = new List<(Vector3 at, Vector3 dir)>();
            foreach (var p in paths)
                foreach (var end in new[] { p[0], p[p.Length - 1] })
                {
                    if (Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.z)) < Half - 0.5f) continue;
                    Vector3 dir = Mathf.Abs(end.x) >= Mathf.Abs(end.z) ? new Vector3(Mathf.Sign(end.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(end.z));
                    ways.Add((new Vector3(end.x, 0f, end.z), dir));
                }
            float ToRoad(float x, float z)
            {
                float best = float.MaxValue;
                foreach (var w in ways)
                {
                    var rel = new Vector3(x - w.at.x, 0f, z - w.at.z);
                    float along = Vector3.Dot(rel, w.dir);
                    if (along < -2f) continue;
                    best = Mathf.Min(best, (rel - w.dir * along).magnitude);
                }
                return best;
            }
            float Height(float x, float z)
            {
                float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half;
                if (d <= 0f) return -0.03f;
                float k = Mathf.Clamp01(d / BeltWidth);
                float h = BeltRise * k * k * (3f - 2f * k) * (0.7f + 0.6f * Mathf.PerlinNoise(x * 0.012f + index * 7.1f, z * 0.012f));
                h += 3f * Mathf.PerlinNoise(x * 0.05f, z * 0.05f + index) * k;
                if (river && Mathf.Abs(x) > Mathf.Abs(z)) h *= Mathf.SmoothStep(0f, 1f, (Mathf.Abs(z) - 9f) / 26f);   // the river's valley
                h *= Mathf.SmoothStep(0f, 1f, (ToRoad(x, z) - roadWidth) / 22f);                                    // the roads' valleys
                return Mathf.Max(h, d < 2f ? -0.03f : 0f);
            }
            // the ground: a square ring, 5 m cells, from just inside the edge out to the belt's far side
            const float Cell = 5f;
            float inner = Half - 2f;
            int n = Mathf.CeilToInt(outer * 2f / Cell);
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            var at = new Dictionary<int, int>();
            int V(int i, int j)
            {
                int key = i * (n + 1) + j;
                if (at.TryGetValue(key, out int v)) return v;
                float x = -outer + i * Cell, z = -outer + j * Cell;
                at[key] = verts.Count; verts.Add(new Vector3(x, Height(x, z), z)); uvs.Add(new Vector2(x / 8f, z / 8f));
                return at[key];
            }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float x0 = -outer + i * Cell, z0 = -outer + j * Cell;
                    if (x0 > -inner && x0 + Cell < inner && z0 > -inner && z0 + Cell < inner) continue;   // the region's own ground
                    int a = V(i, j), b = V(i, j + 1), c = V(i + 1, j + 1), d = V(i + 1, j);
                    tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d);
                }
            var mesh = new Mesh { name = "Westlands Belt " + index, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            string meshPath = HomecomingBuilder.SceneDir + "/Westlands-Belt-" + index + ".asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            var ground = new GameObject("Hills"); ground.transform.SetParent(root, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = index == HomecomingStory.Woods ? mMoss : index == HomecomingStory.Farmsteads ? mGrass : mField;
            ground.isStatic = true;
            foreach (var w in ways)
                Strip(root, "Road On", w.at + Vector3.up * 0.02f, w.at + w.dir * (outer - Half + 2f) + Vector3.up * 0.02f, roadWidth, mDirt, false);
            if (river)
            {
                // the Long River runs on into the hills both ways
                Strip(root, "River On", new Vector3(-outer, 0.03f, 0f), new Vector3(-Half, 0.03f, 0f), 18f, mWater, false);
                Strip(root, "River On", new Vector3(Half, 0.03f, 0f), new Vector3(outer, 0.03f, 0f), 18f, mWater, false);
            }
            // the forest on the hills: thicker in the woods, copses on the meadows
            var rng = new System.Random(9100 + index);
            int look = WestLook(index);
            int want = index == HomecomingStory.Meadows ? 260 : index == HomecomingStory.Farmsteads ? 320 : 480, placed = 0;
            for (int i = 0; i < want * 8 && placed < want; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * (outer - 4f), z = (float)(rng.NextDouble() * 2 - 1) * (outer - 4f);
                float d = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - Half;
                if (d < 3f) continue;
                if (river && Mathf.Abs(x) > Mathf.Abs(z) && Mathf.Abs(z) < 12f) continue;   // not in the water
                if (ToRoad(x, z) < roadWidth + 3f) continue;                                // nor on the road
                // meadows and farmland: in clumps, open between
                if (index <= HomecomingStory.Farmsteads && Mathf.PerlinNoise(x * 0.03f + 3f, z * 0.03f) < 0.45f) continue;
                var kind = PickTree(rng, look);
                var tree = Kit(kind.name, root, new Vector3(x, Height(x, z) - 0.1f, z), (float)rng.NextDouble() * 360f, 0.85f + (float)rng.NextDouble() * 0.5f);
                if (tree != null) placed++;
            }
        }

        /// <summary>An empty farm: the hut (searchable, nobody home), a fenced field gone to seed, a well, a log pile, an
        /// abandoned cart.</summary>
        static void Farm(Transform t, Vector3 at, float yaw, string id, List<Vector4> keepClear)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Hut(t, at, yaw, "hut9_farm_" + id, 2);
            Vector3 field = at + rot * new Vector3(0f, 0f, -14f);
            for (int x = -3; x <= 3; x++)
                for (int z = -2; z <= 2; z++)
                    Fit(DS + "crops_cornStageD.fbx", t, field + rot * new Vector3(x * 1.9f, 0f, z * 1.9f), yaw + x * 17f, 1.6f);
            for (int k = 0; k < 5; k++)
            {
                Kit("FK_Fence", t, field + rot * new Vector3(-7.5f + k * 3.1f, 0f, -6f), yaw, 1f);
                if (k != 2) Kit("FK_Fence", t, field + rot * new Vector3(-7.5f + k * 3.1f, 0f, 6f), yaw, 1f);
            }
            var well = Fit("Assets/_Game/Art/Props/Homestead/Well.fbx", t, at + rot * new Vector3(7f, 0f, 3f), yaw, 2.2f);
            Solid(well, new Vector3(1.6f, 1.2f, 1.6f));
            if (well != null) WellWater(well.transform);   // drink, fill the waterskin (the user, 2026-11-26)
            Solid(Kit("FK_LogPile", t, at + rot * new Vector3(-6f, 0f, 1.5f), yaw + 90f, 0.9f), new Vector3(2.2f, 1.1f, 2.6f));
            Solid(Fit(FT + "cart.fbx", t, at + rot * new Vector3(6f, 0f, 9f), yaw + 120f, 1.6f), new Vector3(1.6f, 1.4f, 2.6f));
            keepClear.Add(new Vector4(at.x, at.z, 12f, 0f));
            keepClear.Add(new Vector4(field.x, field.z, 10f, 0f));
        }

        /// <summary>Any model by path, at a local spot, scaled to a height (m); null if it's missing.</summary>
        static GameObject Fit(string path, Transform parent, Vector3 local, float yaw, float height)
        {
            var go = Prop(path, parent, local, yaw, Vector3.one);
            if (go == null) return null;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { var bb = rs[0].bounds; foreach (var r in rs) bb.Encapsulate(r.bounds); go.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, bb.size.y)); }
            return go;
        }

        // ================================================================= hunters (level 80–90)

        /// <summary>Chapter IX's hunters (balance: the hero comes down off the Greyspine about level 90, so the road wardens,
        /// volunteers and bounty hunters are Chapter VII's ×2.1 health, ×1.9 damage, as Chapter VIII's beasts were) and the
        /// government's army in white and gold (Blender/tools/ch9_people.py): soldiers, archers, battle mages throwing fire.</summary>
        static List<HunterSpec> MakeWestHunters()
        {
            var list = new List<HunterSpec>();
            HunterSpec Add(HunterKind k, EnemyDefinition d, float sight, bool nose = false, bool caller = false, bool peaceful = false, int xp = 30)
            { var s = new HunterSpec { kind = k, def = d, sight = sight, torch = !nose, nose = nose, caller = caller, peaceful = peaceful, knockoutXp = xp }; list.Add(s); return s; }
            EnemyDefinition Ranged(EnemyDefinition d, float range, float speed, float cooldown)
            { d.isRanged = true; d.attackRange = range; d.projectileSpeed = speed; d.windup = 0.8f; d.attackCooldown = cooldown; EditorUtility.SetDirty(d); return d; }

            Add(HunterKind.Guard, Person("c9_warden", "Road Warden", "V5_ww_guard", 500f, 53f, 3.8f, 14f, 120), 18f, xp: 90);
            Add(HunterKind.Volunteer, Person("c9_volunteer", "Village Volunteer", "V5_ww_volunteer", 126f, 15f, 4.0f, 0f, 25), 16f, caller: true, xp: 30);
            Add(HunterKind.Adventurer, Person("c9_bounty_hunter", "Bounty Hunter", "V5_ww_adventurer", 357f, 42f, 4.1f, 8f, 80), 18f, xp: 70);
            Add(HunterKind.Archer, Ranged(Person("c9_bounty_archer", "Bounty Archer", "V5_ww_archer", 231f, 34f, 3.9f, 2f, 70), 14f, 22f, 2f), 20f, xp: 70);
            Add(HunterKind.Tracker, Person("c9_tracker", "Tracker", "V5_ww_tracker", 294f, 38f, 4.1f, 6f, 70), 18f, xp: 70);
            var hound = Person("c9_hound", "Tracker's Hound", null, 147f, 27f, 7.6f, 0f, 40);
            hound.creature = CreatureKind.Jackal; hound.creatureModel = "Hound"; hound.color = new Color(0.42f, 0.32f, 0.22f); hound.attackRange = 1.1f; EditorUtility.SetDirty(hound);
            Add(HunterKind.Hound, hound, 10f, nose: true, xp: 40);
            Add(HunterKind.Traveller, Person("c9_refugee", "Refugee", "V5_commoner_m", 105f, 6f, 3.4f, 0f, 0), 15f, peaceful: true, xp: 0);
            // the government's army (out after the betrayal: the flight)
            Add(HunterKind.Soldier, Person("c9_soldier", "Crown Soldier", "V5_c9_soldier", 380f, 55f, 4.0f, 16f, 130), 19f, xp: 100);
            Add(HunterKind.ArmyArcher, Ranged(Person("c9_army_archer", "Army Archer", "V5_c9_army_archer", 240f, 46f, 3.9f, 6f, 110), 16f, 24f, 1.9f), 21f, xp: 90);
            var mage = Ranged(Person("c9_battle_mage", "Battle Mage", "V5_c9_battle_mage", 300f, 60f, 3.8f, 4f, 140), 15f, 16f, 2.4f);
            mage.attackType = Combat.DamageType.Fire; mage.projectileColor = new Color(1f, 0.5f, 0.15f); EditorUtility.SetDirty(mage);
            Add(HunterKind.BattleMage, mage, 20f, xp: 110);
            HunterSpec Beast(HunterKind k, EnemyDefinition d) { var s2 = new HunterSpec { kind = k, def = d, animal = true, torch = false, knockoutXp = 0 }; list.Add(s2); return s2; }
            Beast(HunterKind.Wolf, Animal("c9_wolf", "Grey Wolf", CreatureKind.Jackal, "Wolf", new Color(0.36f, 0.38f, 0.43f), 199f, 25f, 5.4f, 12f, 32));
            var bear = Animal("c9_bear", "Brown Bear", CreatureKind.Jackal, "Bear", new Color(0.3f, 0.2f, 0.12f), 882f, 53f, 4.6f, 10f, 95);
            bear.attackRange = 1.9f; bear.windup = 0.8f; bear.knockback = 2f; bear.armor = 8f; EditorUtility.SetDirty(bear);
            Beast(HunterKind.Bear, bear);
            Beast(HunterKind.Boar, Animal("c9_boar", "Wild Boar", CreatureKind.Jackal, "Boar", new Color(0.25f, 0.19f, 0.14f), 300f, 32f, 5.6f, 6f, 45));
            AssetDatabase.SaveAssets();
            return list;
        }

        // ================================================================= the opening's montage sets

        /// <summary>The five places the news goes round in the opening (<see cref="Cinematics.FourthVillainMontage"/>), far
        /// off to the side under "Cutscene Sets", each switched off until its shot: Vellmark's square, the Wildwood's
        /// crossroads with Maren's fire, Emberfall in the snow, the Saltreach lighthouse, Sunwell rebuilt beside its ruins.
        /// Each set's origin is where its people stand.</summary>
        static void MontageSets()
        {
            var sets = GameObject.Find("Cutscene Sets").transform;
            Transform Set(string name, float x)
            {
                var s = new GameObject(name).transform; s.SetParent(sets, false); s.position = new Vector3(x, 0f, 2000f);
                return s;
            }
            GameObject Floor(Transform s, Material m, float size) { var g = BuilderUtil.Shape(PrimitiveType.Plane, "Ground", s, Vector3.zero, new Vector3(size / 10f, 1f, size / 10f), m, false, null, true); return g; }

            // Vellmark: a square of stone houses, the crier's post with a fresh notice, a stall, a cart
            var v = Set("IX Vellmark", 0f);
            Floor(v, mCobble, 40f);
            for (int i = -3; i <= 3; i++)
            {
                Prop(AVK + (i % 2 == 0 ? "AVK_WallDoor.fbx" : "AVK_WallWindow.fbx"), v, new Vector3(i * 2f, 0f, 4f), 180f, Vector3.one);
                Prop(AVK + "AVK_WallWindowUpper.fbx", v, new Vector3(i * 2f, 3.4f, 4f), 180f, Vector3.one);
            }
            for (int i = 0; i < 4; i++) Prop(AVK + "AVK_Wall.fbx", v, new Vector3(-7f, 0f, 3f - i * 2f), 90f, Vector3.one);
            Kit("FK_Poster", v, new Vector3(-0.2f, 0f, 1.4f), 180f, 1f, false);
            Fit(FT + "stall-red.fbx", v, new Vector3(4.5f, 0f, 1f), 200f, 2.6f);
            Fit(FT + "cart.fbx", v, new Vector3(-6f, 0f, -4.5f), 70f, 1.6f);
            Fit(FT + "banner-red.fbx", v, new Vector3(2f, 2.4f, 3.8f), 180f, 1.6f);
            Fit(FT + "lantern.fbx", v, new Vector3(-3f, 0f, 2f), 0f, 3.2f);
            v.gameObject.SetActive(false);

            // the Wildwood's crossroads: the post with the notice; Maren's fire a little way off
            var c = Set("IX Crossroads", 200f);
            Floor(c, mGrass, 50f);
            Kit("FK_GuardPost", c, new Vector3(-3.5f, 0f, 2.5f), 180f, 1f, false);
            Kit("FK_Poster", c, new Vector3(0f, 0f, 0.5f), 180f, 1f, false);
            Kit("FK_Signpost", c, new Vector3(-1.8f, 0f, -1f), 30f, 1f, false);
            Strip(c, "Road", new Vector3(-20f, 0.02f, -2.5f), new Vector3(20f, 0.02f, -2.5f), 5f, mDirt, false);
            Kit("FK_CampRing", c, new Vector3(8f, 0f, 4f), 0f, 1.2f, false);
            Light(c, new Vector3(8f, 1f, 4f), new Color(1f, 0.6f, 0.3f), 8f, 2f);
            Kit("FK_Tent", c, new Vector3(11f, 0f, 6.5f), 210f, 1f, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12;
                Kit(i % 3 == 0 ? "FK_Birch" : i % 3 == 1 ? "FK_Oak" : "FK_OakB", c, new Vector3(Mathf.Sin(a) * 16f + 3f, 0f, Mathf.Cos(a) * 14f + 6f), i * 47f, 1f, false);
            }
            for (int i = 0; i < 10; i++) Kit(i % 2 == 0 ? "FK_Bush" : "FK_TallGrass", c, new Vector3(-8f + i * 2.3f, 0f, 8f + (i % 3)), i * 33f, 1f, false);
            c.gameObject.SetActive(false);

            // Emberfall: snow, the inn's front, braziers and lamp posts
            var e = Set("IX Emberfall", 400f);
            Floor(e, mSnow, 50f);
            Prop(GK + "GK_House.fbx", e, new Vector3(-2f, 0f, 7f), 180f, Vector3.one);
            Prop(GK + "GK_HouseSmall.fbx", e, new Vector3(7f, 0f, 5f), 200f, Vector3.one);
            Prop(GK + "GK_Stall.fbx", e, new Vector3(-6f, 0f, 1f), 120f, Vector3.one);
            Prop(GK + "GK_Brazier.fbx", e, new Vector3(2.2f, 0f, 1.2f), 0f, Vector3.one);
            Light(e, new Vector3(2.2f, 1.4f, 1.2f), new Color(1f, 0.55f, 0.25f), 7f, 2f);
            Prop(GK + "GK_LampPost.fbx", e, new Vector3(-2.6f, 0f, -0.5f), 0f, Vector3.one);
            Prop(GK + "GK_Woodpile.fbx", e, new Vector3(4f, 0f, 3f), 90f, Vector3.one);
            Kit("FK_Poster", e, new Vector3(0f, 0f, 1.6f), 180f, 1f, false);
            for (int i = 0; i < 10; i++) Prop(GK + (i % 2 == 0 ? "GK_SnowPine.fbx" : "GK_SnowPineYoung.fbx"), e, new Vector3(-14f + i * 3.2f, 0f, 13f + (i % 3) * 2f), i * 40f, Vector3.one);
            e.gameObject.SetActive(false);

            // the Saltreach lighthouse: the foot of the tower on its rock, the sea all round
            var l = Set("IX Lighthouse", 600f);
            BuilderUtil.Shape(PrimitiveType.Plane, "Sea", l, new Vector3(0f, -0.6f, 0f), new Vector3(12f, 1f, 12f), mSea, false, null, true);
            BuilderUtil.Shape(PrimitiveType.Cylinder, "Lighthouse Rock", l, new Vector3(0f, -0.4f, 3f), new Vector3(16f, 0.4f, 16f), mStone, false, null, true);
            for (int k = 0; k < 4; k++)
                BuilderUtil.Shape(PrimitiveType.Cylinder, "Lighthouse Tower", l, new Vector3(0f, 2.5f + k * 5f, 6.5f), new Vector3(5.2f - k * 0.35f, 2.5f, 5.2f - k * 0.35f), k % 2 == 0 ? mWhite : mRed, false, null, true);
            Prop(AVK + "AVK_WallDoorClosed.fbx", l, new Vector3(0f, 0f, 3.95f), 180f, Vector3.one * 0.9f);
            Fit(SR + "SR_Lantern_Post.fbx", l, new Vector3(-2.5f, 0f, 1f), 0f, 3f);
            Fit(SR + "SR_Barrel.fbx", l, new Vector3(2.6f, 0f, 2.2f), 30f, 1.1f);
            Fit(SR + "SR_FishNet.fbx", l, new Vector3(3.6f, 0f, 0.4f), 80f, 0.8f);
            Fit(SR + "SR_LobsterPot.fbx", l, new Vector3(-3.6f, 0f, 2.8f), 10f, 0.6f);
            l.gameObject.SetActive(false);

            // Sunwell: new mud-brick houses beside the old ruins; a notice on a new wall
            var s = Set("IX Sunwell", 800f);
            Floor(s, mSand, 60f);
            for (int i = -2; i <= 2; i++) Prop(AVK + (i == 0 ? "AVK_WallDoor.fbx" : "AVK_Wall.fbx"), s, new Vector3(i * 2f, 0f, 3.5f), 180f, Vector3.one);
            Kit("FK_Poster", s, new Vector3(0.2f, 0f, 1.9f), 180f, 1f, false);
            Fit(DS + "statue_columnDamaged.fbx", s, new Vector3(-9f, 0f, 6f), 0f, 4f);
            Fit(DS + "statue_column.fbx", s, new Vector3(-12f, 0f, 3f), 0f, 4.5f);
            Fit(DS + "statue_block.fbx", s, new Vector3(-10f, 0f, 0f), 30f, 1f);
            Fit(DS + "pot_large.fbx", s, new Vector3(3.6f, 0f, 1.8f), 0f, 0.9f);
            Fit(DS + "pot_small.fbx", s, new Vector3(4.3f, 0f, 1.2f), 0f, 0.5f);
            Fit(DS + "log_stackLarge.fbx", s, new Vector3(6f, 0f, 4f), 60f, 1f);
            for (int i = 0; i < 6; i++) Fit(DS + (i % 2 == 0 ? "tree_palmTall.fbx" : "tree_palm.fbx"), s, new Vector3(10f + i * 2.5f, 0f, 8f - i * 1.5f), i * 70f, 5f + i % 3);
            for (int i = 0; i < 5; i++) Fit(DS + "rock_largeA.fbx", s, new Vector3(-16f + i * 7f, 0f, 16f), i * 50f, 2.5f);
            s.gameObject.SetActive(false);
        }
    }
}
