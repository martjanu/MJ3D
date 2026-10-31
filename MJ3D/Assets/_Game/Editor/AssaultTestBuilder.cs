using System.Collections.Generic;
using Ashvale.Assault;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter XI, step 1 (build plan §13): a plain test map for the assault's new systems — the night's four missions
    /// in order, the rewind and its cards, the stage clock, playing as the Three, a stage started again on a time-out or
    /// a death. Each mission has two short stages: walk to the lit goal. Not part of the game.
    /// </summary>
    public static class AssaultTestBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Tests/AssaultTest.unity";
        const string MatDir = "Assets/_Game/Scenes/Tests";

        [MenuItem("Ashvale/Chapter 11/Build Assault Test (scene)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[AssaultTest] stop play mode first"); return; }
            int ground = LayerMask.NameToLayer("Ground"), wall = LayerMask.NameToLayer("Wall");
            var stone = BuilderUtil.LitMaterial(MatDir + "/AssaultTest_Stone.mat", new Color(0.42f, 0.4f, 0.37f), 0.1f);
            var dark = BuilderUtil.LitMaterial(MatDir + "/AssaultTest_Wall.mat", new Color(0.25f, 0.24f, 0.23f), 0.05f);

            var scene = BuilderUtil.NewEmptyScene();
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.1f; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, 140f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.5f);

            var root = new GameObject("Assault Test").transform;
            var walk = new GameObject("Walkable").transform; walk.SetParent(root, false);
            var floor = BuilderUtil.Shape(PrimitiveType.Cube, "Floor", walk, new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), stone, true);
            floor.layer = ground;
            // a few walls so the four places read apart
            var walls = new[] { new Vector3(0f, 1.5f, 10f), new Vector3(0f, 1.5f, -10f), new Vector3(10f, 1.5f, 0f), new Vector3(-10f, 1.5f, 0f) };
            for (int i = 0; i < walls.Length; i++)
            {
                var w = BuilderUtil.Shape(PrimitiveType.Cube, "Wall " + i, walk, walls[i], i < 2 ? new Vector3(14f, 3f, 1f) : new Vector3(1f, 3f, 14f), dark, true);
                w.layer = wall;
            }

            var heroStart = Point(root, "Hero Start", new Vector3(0f, 0f, 0f));
            var runner = root.gameObject.AddComponent<AssaultNightRunner>();
            runner.placeHeroOnStart = true;
            runner.heroStart = heroStart;
            // each mission in its own corner: two stages, walk to the light
            runner.nyx = Mission(root, PartyMember.Nyx, new Vector3(-25f, 0f, 25f), "Along the shore to the wall", "Up to the bell tower");
            runner.ezra = Mission(root, PartyMember.Ezra, new Vector3(25f, 0f, 25f), "Hold the Water Gate", "Cut through to the Iron Gate");
            runner.vaelor = Mission(root, PartyMember.Vaelor, new Vector3(-25f, 0f, -25f), "Across the rooftops", "Up the Mage Tower");
            runner.hero = Mission(root, PartyMember.Hero, new Vector3(25f, 0f, -25f), "Down the pipe to the grate", "To the winch house");

            var surface = walk.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << ground | 1 << wall;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = MatDir + "/AssaultTest-NavMesh.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[AssaultTest] built: " + ScenePath);
        }

        static Transform Point(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false); t.position = at;
            return t;
        }

        static MissionRun Mission(Transform root, PartyMember m, Vector3 corner, string goal1, string goal2)
        {
            var go = new GameObject("Mission " + m);
            go.transform.SetParent(root, false);
            var run = go.AddComponent<MissionRun>();
            run.member = m;
            run.doneFlag = AssaultNight.DoneFlag(m);
            var s1 = Point(go.transform, "Stage 1 Start", corner);
            var s2 = Point(go.transform, "Stage 2 Start", corner + new Vector3(0f, 0f, -8f * Mathf.Sign(corner.z)));
            run.stages = new List<MissionStage>
            {
                new MissionStage { goal = goal1, seconds = 45f, start = s1 },
                new MissionStage { goal = goal2, seconds = 35f, start = s2 },
            };
            Goal(run, 0, corner + new Vector3(-8f * Mathf.Sign(corner.x), 0f, 0f));
            Goal(run, 1, corner + new Vector3(-8f * Mathf.Sign(corner.x), 0f, -8f * Mathf.Sign(corner.z)));
            return run;
        }

        static void Goal(MissionRun run, int stage, Vector3 at)
        {
            var g = Point(run.transform, "Goal " + (stage + 1), at).gameObject;
            var rp = g.AddComponent<ReachPoint>();
            rp.run = run; rp.stage = stage;
        }
    }
}
