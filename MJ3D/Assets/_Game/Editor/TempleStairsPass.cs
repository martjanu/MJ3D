using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The Temple of the Sun could not be climbed: its front steps were buried inside the 2 m platform, leaving a wall
    /// nobody (hero or monster) could step up. This rebuilds two real flights of 25 cm steps — ground → platform and
    /// platform → terrace — and lays one-way "jump down" links along the platform and terrace edges so creatures up
    /// there can drop to the sand. Re-bakes the desert NavMesh. Safe to run again.
    /// </summary>
    public static class TempleStairsPass
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";
        const string NavPath = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert/NavMesh-Desert.asset";
        const float Rise = 0.25f, Tread = 0.8f, Width = 8f;

        [MenuItem("Ashvale/Fix Temple Stairs (walkable + jump-down links)")]
        public static void Run()
        {
            var scene = BuilderUtil.OpenScene(ScenePath);
            var temple = GameObject.Find("Temple of the Sun");
            if (temple == null) { Debug.LogError("[TempleStairs] no temple in the desert scene"); return; }
            var t = temple.transform;
            Vector3 c = t.position;
            var platform = t.Find("Platform");
            Material mat = platform != null ? platform.GetComponent<Renderer>().sharedMaterial : null;
            // what you walk on must be on the Ground layer: clicks only hit Ground (Wall made the temple unclickable)
            int ground = LayerMask.NameToLayer("Ground");
            foreach (var n in new[] { "Platform", "Terrace" }) { var p = t.Find(n); if (p != null) p.gameObject.layer = ground; }
            Build(t, c, mat, ground);
            var spawn = GameObject.Find("Spawn - temple_exit");
            if (spawn != null) spawn.transform.position = new Vector3(c.x, Ground(c.x, c.z - 25f) + 0.3f, c.z - 25f);   // in front of the new stairs

            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface != null)
            {
                Physics.SyncTransforms();
                surface.BuildNavMesh();
                AssetDatabase.DeleteAsset(NavPath);
                AssetDatabase.CreateAsset(surface.navMeshData, NavPath);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TempleStairs] stairs rebuilt, links laid, NavMesh re-baked");
        }

        /// <summary>Stairs + drop links for the temple at <paramref name="c"/> (platform 40×30×2, terrace 30×20 on top, front toward -Z).</summary>
        public static void Build(Transform t, Vector3 c, Material mat, int layer)
        {
            // clear what an earlier build left
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var ch = t.GetChild(i);
                if (ch.name == "Step" || ch.name == "Stairs" || ch.name == "Drop Links") Object.DestroyImmediate(ch.gameObject);
            }
            var stairs = new GameObject("Stairs").transform; stairs.SetParent(t, false);
            Flight(stairs, c, c.y, c.z - 15f, mat, layer, "Lower");          // sand → platform top (y + 2), platform front at z - 15
            Flight(stairs, c, c.y + 2f, c.z - 7f, mat, layer, "Upper");      // platform → terrace top (y + 4), terrace front at z - 7

            // one-way drops: platform edges to the sand, terrace sides to the platform
            var links = new GameObject("Drop Links").transform; links.SetParent(t, false);
            foreach (float x in new[] { -18f, -14f, 14f, 18f })   // front, beside the stairs (clear of the two stone heads at ±9)
                Drop(links, c + new Vector3(x, 2f, -14.2f), c + new Vector3(x, 0f, -16.6f));
            for (float z = -12f; z <= 12.01f; z += 4f)
            {
                Drop(links, c + new Vector3(-19.2f, 2f, z), c + new Vector3(-21.6f, 0f, z));   // west side
                Drop(links, c + new Vector3(19.2f, 2f, z), c + new Vector3(21.6f, 0f, z));     // east side
            }
            for (float x = -12f; x <= 12.01f; x += 6f) Drop(links, c + new Vector3(x, 2f, 14.2f), c + new Vector3(x, 0f, 16.8f));   // back
            for (float z = -4f; z <= 10.01f; z += 4.5f)
            {
                Drop(links, c + new Vector3(-14.2f, 4f, z), c + new Vector3(-16.6f, 2f, z), false);   // terrace west → platform
                Drop(links, c + new Vector3(14.2f, 4f, z), c + new Vector3(16.6f, 2f, z), false);     // terrace east → platform
            }
        }

        static void Flight(Transform parent, Vector3 c, float baseY, float frontZ, Material mat, int layer, string name)
        {
            // 8 solid blocks, each from the base up to its tread: no gaps underneath, a clean 25 cm riser each
            for (int i = 0; i < 8; i++)
            {
                float top = Rise * (i + 1), depth = (8 - i) * Tread;
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = name + " Step " + (i + 1);
                s.transform.SetParent(parent, false);
                s.transform.position = new Vector3(c.x, baseY + top * 0.5f, frontZ - depth * 0.5f);
                s.transform.localScale = new Vector3(Width, top, depth);
                if (mat != null) s.GetComponent<Renderer>().sharedMaterial = mat;
                s.layer = layer;
                GameObjectUtility.SetStaticEditorFlags(s, StaticEditorFlags.BatchingStatic);   // the NavMeshSurface collects it by layer (NavigationStatic is obsolete)
            }
        }

        static void Drop(Transform parent, Vector3 from, Vector3 to, bool toSand = true)
        {
            if (toSand) to.y = Ground(to.x, to.z);   // landing on the sand: follow the dunes
            var go = new GameObject("Drop");
            go.transform.SetParent(parent, false);
            go.transform.position = from;
            var link = go.AddComponent<NavMeshLink>();
            link.startPoint = Vector3.zero;
            link.endPoint = to - from;
            link.width = 2.5f;
            link.bidirectional = false;   // down only: you climb up by the stairs
            link.autoUpdate = false;
        }

        static float Ground(float x, float z)
        {
            var terrain = Terrain.activeTerrain;
            return terrain != null ? terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y : 0f;
        }
    }
}
