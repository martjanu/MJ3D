using System.Collections.Generic;
using Ashvale.Throne;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XII's epilogue (build plan §9): Scenes/Chapter12 Keep/Epilogue.unity — compact sets for the news montage,
    /// each from its own chapter's approved kit (the user: no loading between shots): Vellmark's square with Aurelian Vane's
    /// statue (the helmsman figure three times life size, as in Vellmark); Saltreach's quay; Emberfall in the snow; the
    /// Pit's mouth; Sunwell in the sand; the rebels' fire. Then the cemetery (rows of plain graves, six named ones along the
    /// path, Ezra's and Vaelor's apart at the end) and the cliff in the mountains at sunset. No NavMesh: the epilogue plays
    /// itself. Menu "Ashvale/Chapter 12/Build Epilogue (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        public const string EpiloguePath = KeepDir + "/Epilogue.unity";

        [MenuItem("Ashvale/Chapter 12/Build Epilogue (scene)")]
        public static void BuildEpilogue()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Epilogue] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            if (!AssetDatabase.IsValidFolder(KeepDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter12 Keep");
            var scene = BuilderUtil.NewEmptyScene();
            CapitalShape.Bank = new MeshBank(KeepDir + "/Epilogue-Meshes");
            Lighting();
            RenderSettings.fog = true; RenderSettings.fogStartDistance = 80f; RenderSettings.fogEndDistance = 700f; RenderSettings.fogColor = new Color(0.85f, 0.7f, 0.6f);
            KeepMaterials();
            kKit = CapitalShape.Kit(out kGold);
            var rootGo = new GameObject("The Epilogue");
            var mgr = rootGo.AddComponent<EpilogueManager>();
            mgr.sun = RenderSettings.sun;
            var sets = new GameObject("Sets").transform; sets.SetParent(rootGo.transform, false);
            var marks = new GameObject("Marks").transform; marks.SetParent(rootGo.transform, false);
            const string GK = "Assets/_Game/Art/GreyspineKit/", SR = "Assets/_Game/Art/Saltreach/", KD = "Assets/_Game/Art/Kenney/Desert/", FK = "Assets/_Game/Art/ForestKit/";

            // ---- Vellmark: the square, the houses round it, Vane's statue on its plinth
            Vector3 v = new Vector3(0f, 0f, 0f);
            var vm = new GameObject("Vellmark").transform; vm.SetParent(sets, false); vm.position = v;
            Floor(vm, "Square", v, 60f, 50f, mKFloor);
            for (int i = 0; i < 6; i++) { kKit.BrickHouse(vm, v + new Vector3(-25f + i * 10f, 0f, 18f), 180f, 8f, 7f, 3); }
            for (int i = 0; i < 3; i++) { kKit.FlatHouse(vm, v + new Vector3(-26f, 0f, -8f + i * 9f), 90f, 8f, 7f, 2); kKit.FlatHouse(vm, v + new Vector3(26f, 0f, -8f + i * 9f), 270f, 8f, 7f, 2); }
            kKit.Plinth(vm, v + Vector3.up * 0f, 0f, 3.4f, 2.9f, "Statue Plinth");
            var statue = Model("Assets/_Game/Art/Chapter5/Statue_helmsman.fbx", vm, v + Vector3.up * 2.9f, 180f, 3f);
            if (statue != null) { statue.name = "Vane Statue"; statue.isStatic = false; }
            mgr.vellmark = Mark(marks, "Montage: Vellmark", v, 0f);
            // re-parent the statue under the Vellmark mark so the scene finds it by name there
            if (statue != null) statue.transform.SetParent(mgr.vellmark, true);

            // ---- Saltreach: the quay, boats, nets
            Vector3 sr = v + new Vector3(0f, 0f, 120f);
            var srt = new GameObject("Saltreach").transform; srt.SetParent(sets, false);
            Floor(srt, "Quay", sr, 40f, 16f, mKFloor);
            var sea = BuilderUtil.Shape(PrimitiveType.Plane, "Sea", srt, sr + new Vector3(0f, -0.6f, 28f), new Vector3(10f, 1f, 4f), BuilderUtil.LitMaterial("Assets/_Game/Materials/Keep/KP Sea.mat", new Color(0.15f, 0.3f, 0.36f), 0.92f), false, null, true);
            foreach (var (x, m) in new[] { (-10f, "SR_Pier_Straight"), (8f, "SR_Pier_End") }) Model(SR + m + ".fbx", srt, sr + new Vector3(x, 0f, 9f), 0f, 1.2f);
            Model(SR + "SR_Rowboat.fbx", srt, sr + new Vector3(-6f, -0.3f, 14f), 30f, 1.2f);
            Model(SR + "SR_FishNet.fbx", srt, sr + new Vector3(4f, 0f, 4f), 0f); Model(SR + "SR_Barrel_Fish.fbx", srt, sr + new Vector3(-2f, 0f, 3f), 0f);
            Model(SR + "SR_Lantern_Post.fbx", srt, sr + new Vector3(10f, 0f, 2f), 0f);
            for (int i = 0; i < 4; i++) kKit.FlatHouse(srt, sr + new Vector3(-15f + i * 10f, 0f, -10f), 0f, 8f, 6f, 2);
            mgr.saltreach = Mark(marks, "Montage: Saltreach", sr, 0f);

            // ---- Emberfall: snow, pines, the mages' houses
            Vector3 ef = v + new Vector3(120f, 0f, 120f);
            var eft = new GameObject("Emberfall").transform; eft.SetParent(sets, false);
            Floor(eft, "Snow", ef, 50f, 40f, BuilderUtil.LitMaterial("Assets/_Game/Materials/Keep/KP Snow.mat", new Color(0.92f, 0.94f, 0.97f), 0.2f));
            foreach (var (x, z) in new[] { (-12f, 10f), (0f, 12f), (12f, 9f) }) Model(GK + "GK_House.fbx", eft, ef + new Vector3(x, 0f, z), 180f);
            Model(GK + "GK_MageTower.fbx", eft, ef + new Vector3(18f, 0f, 16f), 200f);
            for (int i = 0; i < 10; i++) Model(GK + (i % 2 == 0 ? "GK_SnowPine.fbx" : "GK_SnowPineYoung.fbx"), eft, ef + new Vector3(-24f + i * 5f, 0f, 20f + (i % 3) * 2f), i * 33f);
            Model(GK + "GK_LampPost.fbx", eft, ef + new Vector3(-4f, 0f, 4f), 0f); Model(GK + "GK_Brazier.fbx", eft, ef + new Vector3(4f, 0f, 3f), 0f);
            mgr.emberfall = Mark(marks, "Montage: Emberfall", ef, 0f);

            // ---- the Pit's mouth: rock, the gate, the light outside
            Vector3 pt = v + new Vector3(240f, 0f, 0f);
            var ptt = new GameObject("The Pit").transform; ptt.SetParent(sets, false);
            Floor(ptt, "Ground", pt, 40f, 40f, mKGravel);
            Model(GK + "GK_MineMouth.fbx", ptt, pt + new Vector3(0f, 0f, -4f), 0f, 1.8f);
            Model(GK + "GK_Gate.fbx", ptt, pt + new Vector3(0f, 0f, -1f), 0f, 1.4f);
            foreach (var (x, z) in new[] { (-9f, -6f), (9f, -7f), (-12f, 2f), (12f, 3f) }) Model(FK + "FK_RockHill.fbx", ptt, pt + new Vector3(x, 0f, z), x * 7f, 1.6f);
            mgr.pit = Mark(marks, "Montage: the Pit", pt, 0f);

            // ---- Sunwell: sand, tents, pots, rocks
            Vector3 sw = v + new Vector3(240f, 0f, 120f);
            var swt = new GameObject("Sunwell").transform; swt.SetParent(sets, false);
            Floor(swt, "Sand", sw, 50f, 40f, BuilderUtil.LitMaterial("Assets/_Game/Materials/Keep/KP Sand.mat", new Color(0.86f, 0.72f, 0.5f), 0.1f));
            foreach (var x in new[] { -10f, 0f, 10f }) Model(FK + "FK_Tent.fbx", swt, sw + new Vector3(x, 0f, 9f), 180f, 1.4f);
            foreach (var (m, x, z) in new[] { ("pot_large", -4f, 3f), ("pot_small", -3f, 4f), ("cactus_tall", 14f, 4f), ("rock_largeA", -16f, 12f), ("rock_largeC", 18f, 13f) }) Model(KD + m + ".fbx", swt, sw + new Vector3(x, 0f, z), x * 11f, 1.6f);
            mgr.sunwell = Mark(marks, "Montage: Sunwell", sw, 0f);

            // ---- the rebels' fire: a clearing in the forest
            Vector3 rb = v + new Vector3(360f, 0f, 0f);
            var rbt = new GameObject("The Rebels").transform; rbt.SetParent(sets, false);
            Floor(rbt, "Clearing", rb, 40f, 40f, mKGrass);
            for (int i = 0; i < 12; i++) { float a = i / 12f * Mathf.PI * 2f; Model(FK + (i % 2 == 0 ? "FK_Oak.fbx" : "FK_Birch.fbx"), rbt, rb + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 16f, i * 31f, 1f); }
            mgr.rebels = Mark(marks, "Montage: the rebels", rb, 0f);

            // ---- the cemetery: a lawn under trees, rows of plain graves, the named ones on the path, two apart at the end
            Vector3 cg = new Vector3(0f, 0f, 400f);
            var cem = new GameObject("The Cemetery").transform; cem.SetParent(sets, false);
            Floor(cem, "Cemetery Lawn", cg + new Vector3(0f, 0f, 30f), 90f, 90f, mKGrass);
            Strip(cem, "Path", cg + new Vector3(0f, 0.02f, -5f), cg + new Vector3(0f, 0.02f, 52f), 3f, mKGravel, false);
            for (int r = 0; r < 8; r++)
                for (int k = 0; k < 10; k++)
                {
                    float x = (k < 5 ? -26f + k * 4.5f : 6f + (k - 5) * 4.5f), z = 2f + r * 5f;
                    kKit.Grave(cem, cg + new Vector3(x, 0f, z), 180f + Random.Range(-4f, 4f));
                }
            for (int i = 0; i < 14; i++) kKit.Tree(cem, cg + new Vector3(i % 2 == 0 ? -40f : 40f, 0f, -4f + (i / 2) * 9f), 1.2f);
            var path = new GameObject("Named Graves").transform; path.SetParent(marks, false);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = cg + new Vector3(i % 2 == 0 ? -3f : 3f, 0f, 6f + i * 6f);
                kKit.Grave(cem, p, i % 2 == 0 ? 90f : 270f);
                var t = new GameObject("Named Grave " + (i + 1)).transform; t.SetParent(path, false); t.position = p; t.rotation = Quaternion.Euler(0f, i % 2 == 0 ? 90f : 270f, 0f);
            }
            Vector3 ez = cg + new Vector3(-1.4f, 0f, 58f), va = cg + new Vector3(1.4f, 0f, 58f);
            Floor(cem, "The Knoll", cg + new Vector3(0f, 0.05f, 60f), 14f, 10f, mKGrass);
            kKit.Grave(cem, ez, 180f); kKit.Grave(cem, va, 180f);
            kKit.Tree(cem, cg + new Vector3(5f, 0f, 63f), 1.4f);
            mgr.cemeteryGate = Mark(marks, "Cemetery Gate", cg + new Vector3(0f, 0f, -4f), 0f);
            mgr.cemeteryPath = path;
            mgr.ezraGrave = Mark(marks, "Ezra's Grave", ez, 0f);
            mgr.vaelorGrave = Mark(marks, "Vaelor's Grave", va, 0f);
            mgr.wrenAt = Mark(marks, "Wren", va + new Vector3(1.4f, 0f, -0.8f), 0f);
            mgr.horizon = Mark(marks, "The Horizon", cg + new Vector3(0f, 6f, 160f), 0f);
            kGold.WallSegment(cem, cg + new Vector3(-44f, 0f, -6f), cg + new Vector3(-3f, 0f, -6f), 1.6f, 0.6f);
            kGold.WallSegment(cem, cg + new Vector3(3f, 0f, -6f), cg + new Vector3(44f, 0f, -6f), 1.6f, 0.6f);

            // ---- the cliff: a rock over a long fall, the land in the sunset
            Vector3 cl = new Vector3(0f, 0f, 800f);
            var cliff = new GameObject("The Cliff").transform; cliff.SetParent(sets, false);
            Model(FK + "FK_RockHill.fbx", cliff, cl + new Vector3(0f, -6f, 0f), 0f, 4.5f);
            Model(FK + "FK_Rock.fbx", cliff, cl + new Vector3(0f, 0f, 0.4f), 20f, 1.2f);
            for (int i = 0; i < 18; i++) Model(GK + (i % 3 == 0 ? "GK_SnowRock.fbx" : "GK_SnowPine.fbx"), cliff, cl + new Vector3(-60f + i * 7f, -40f - (i % 4) * 6f, 120f + (i % 5) * 18f), i * 37f, 2f);
            var land = BuilderUtil.Shape(PrimitiveType.Plane, "The Land Below", cliff, cl + new Vector3(0f, -36f, 240f), new Vector3(90f, 1f, 50f), mKGrass, false, null, true);
            for (int i = 0; i < 9; i++) Model(FK + "FK_RockHill.fbx", cliff, cl + new Vector3(-320f + i * 80f, -40f, 520f + (i % 3) * 40f), i * 41f, 14f + (i % 4) * 3f);
            for (int i = 0; i < 30; i++) Model(GK + "GK_SnowPine.fbx", cliff, cl + new Vector3(-120f + (i % 10) * 26f, -36f, 140f + (i / 10) * 40f), i * 29f, 3f);
            land.isStatic = true;
            mgr.cliff = Mark(marks, "The Cliff", cl + new Vector3(0f, 1.2f, 0.4f), 0f);
            mgr.cliffView = Mark(marks, "The View", cl + new Vector3(0f, -20f, 300f), 0f);

            Spawn(rootGo.transform, ThroneStory.ArriveEpilogue, cg + new Vector3(0f, 0f, -2f), 0f);
            // a NavMesh on the cemetery lawn only, so the hero has ground to stand on when he arrives (he is hidden after)
            var surface = cem.gameObject.AddComponent<Unity.AI.Navigation.NavMeshSurface>();
            surface.collectObjects = Unity.AI.Navigation.CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << groundLayer;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = KeepDir + "/NavMesh-Epilogue.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);
            ScenePacker.Pack(scene, KeepDir + "/Epilogue-Scatter.asset");
            EditorSceneManager.SaveScene(scene, EpiloguePath);
            CapitalShape.Bank = null;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == EpiloguePath)) scenes.Add(new EditorBuildSettingsScene(EpiloguePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Epilogue] scene built: " + EpiloguePath);
        }
    }
}
