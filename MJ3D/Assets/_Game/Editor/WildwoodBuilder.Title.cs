using System.Collections.Generic;
using Ashvale.Wildwood;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The title menu's backdrop for a Chapter VII save (backlog 67, 2026-11-08): a real night over the Wildwood, seen
    /// from a fixed camera high over the forest (<see cref="WildwoodTitleView"/>, about 20° down). The great road runs
    /// through the middle toward the horizon with travellers on it (two covered wagons with lanterns, two wardens with
    /// torches, a traveller with a lantern, a tracker and his hound with a torch: <see cref="TitleRoadTraveller"/>), forest
    /// on both sides, and the Greyspine's snowy ridges far off under the stars. A scene of its own, scenery only: the
    /// Wildwood scene would start a game. Menu "Ashvale/Build Chapter VII title backdrop (scene)".
    /// </summary>
    public static partial class WildwoodBuilder
    {
        const string TitleMountainMesh = "Assets/_Game/Art/Meshes/WildwoodTitleGreyspine.asset";

        [MenuItem("Ashvale/Build Chapter VII title backdrop (scene)")]
        public static void BuildTitle()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Wildwood] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            interactLayer = LayerMask.NameToLayer("Interactable"); triggerLayer = LayerMask.NameToLayer("Trigger");
            var scene = BuilderUtil.NewEmptyScene();
            Materials();
            Lighting();
            TitleNight();
            var t = new GameObject("Title Forest").transform;
            BuilderUtil.Shape(PrimitiveType.Plane, "Ground", t, new Vector3(0f, 0f, 1500f), new Vector3(700f, 1f, 360f), mMoss, false, null, true).isStatic = true;

            // the great road, from under the camera to the far forest
            var road = WildwoodTitleView.Road();
            for (int i = 0; i + 1 < road.Length; i++) Strip(t, "Road", road[i] + Vector3.up * 0.02f, road[i + 1] + Vector3.up * 0.02f, 6f, mDirt, false);
            var paths = new List<Vector3[]> { road };
            var clear = new List<Vector4>();
            TitleTrees(t, road);
            // the ground growth near the camera, drawn far enough to fill the view down the road
            var near = new GameObject("Near Ground").transform; near.SetParent(t, false); near.localPosition = new Vector3(0f, 0f, 10f);
            var local = new List<Vector3[]> { System.Array.ConvertAll(road, q => q - near.localPosition) };
            Growth(near, WildwoodStory.Pines, local, clear);
            var growth = near.GetComponentInChildren<GroundGrowth>();
            if (growth != null) growth.extraRange = 150f;
            // a few things by the road: a signpost, a fence run, the wanted poster at a guard post
            Kit("FK_Signpost", t, Side(road, 40f, 5.5f), 200f, 1f);
            Kit("FK_GuardPost", t, Side(road, 130f, -8f), 90f, 1f);
            Kit("FK_Poster", t, Side(road, 122f, -5.2f), 90f, 1f);
            for (int i = 0; i < 6; i++) Kit("FK_Fence", t, Side(road, 180f + i * 4f, 5f), 90f, 1f);
            TitleMountains(t);
            TitleTravellers(t, road);

            EditorSceneManager.SaveScene(scene, TitleScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == TitleScenePath)) scenes.Add(new EditorBuildSettingsScene(TitleScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Wildwood] title backdrop built: " + TitleScenePath);
        }

        /// <summary>The night the title shows (the hour comes from the title, 23:20): the fog far and dark blue, so the
        /// mountains show through it; the moon catching the snow from the far side of the road.</summary>
        static void TitleNight()
        {
            var dn = Object.FindFirstObjectByType<DayNightLighting>();
            if (dn != null)
            {
                var dso = new SerializedObject(dn);
                dso.FindProperty("fogStart").floatValue = WildwoodTitleView.FogStart;
                dso.FindProperty("fogEnd").floatValue = WildwoodTitleView.FogEnd;
                dso.FindProperty("skyNight").colorValue = WildwoodTitleView.Fog;
                dso.FindProperty("ambientNight").colorValue = new Color(0.035f, 0.045f, 0.075f);
                dso.ApplyModifiedPropertiesWithoutUndo();
            }
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional; moon.intensity = 0.16f; moon.color = new Color(0.6f, 0.7f, 1f); moon.shadows = LightShadows.None;
            moon.transform.rotation = Quaternion.Euler(22f, 160f, 0f);   // from beyond the mountains, toward the camera
        }

        /// <summary>A point beside the road <paramref name="along"/> metres from its start, <paramref name="side"/> metres to its right.</summary>
        static Vector3 Side(Vector3[] road, float along, float side)
        {
            for (int i = 0; i + 1 < road.Length; i++)
            {
                float len = Vector3.Distance(road[i], road[i + 1]);
                if (along > len) { along -= len; continue; }
                Vector3 d = (road[i + 1] - road[i]).normalized;
                return Vector3.Lerp(road[i], road[i + 1], along / len) + Vector3.Cross(Vector3.up, d) * side;
            }
            return road[road.Length - 1];
        }

        /// <summary>Forest on both sides of the road: thick near the camera (pines with oaks and birches toward the road),
        /// thinning into the far forest that runs on to the foot of the mountains. No colliders: nobody walks here.</summary>
        static void TitleTrees(Transform parent, Vector3[] road)
        {
            var f = new GameObject("Trees").transform; f.SetParent(parent, false);
            var rng = new System.Random(7700);
            var paths = new List<Vector3[]> { road };
            var none = new List<Vector4>();
            int n = 0;
            for (int i = 0; i < 30000 && n < 4200; i++)
            {
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * 280f, 0f, -150f + (float)rng.NextDouble() * 620f);
                if (Blocked(p, paths, none, 5f)) continue;
                // the edge of the road has the broadleaves; the deep wood is pine
                float fromRoad = Mathf.Abs(p.x - RoadX(road, p.z));
                var kind = PickTree(rng, fromRoad < 18f && rng.NextDouble() < 0.6 ? WildwoodStory.Road : WildwoodStory.Pines);
                if (Kit(kind.name, f, p, (float)rng.NextDouble() * 360f, 0.85f + (float)rng.NextDouble() * 0.5f) != null) n++;
            }
            // the far forest, out to the mountains' feet: pines only, bigger the farther (they read as a dark mass)
            var far = new GameObject("Far Trees").transform; far.SetParent(parent, false);
            n = 0;
            for (int i = 0; i < 20000 && n < 2600; i++)
            {
                float z = 470f + (float)rng.NextDouble() * 900f;
                float width = 300f + (z - 470f) * 1.4f;
                var p = new Vector3((float)(rng.NextDouble() * 2 - 1) * width, 0f, z);
                if (Mathf.Abs(p.x - RoadX(road, z)) < 8f) continue;
                if (Kit(rng.NextDouble() < 0.7 ? "FK_Pine" : "FK_PineYoung", far, p, (float)rng.NextDouble() * 360f, 1.3f + (z - 470f) / 900f * 1.2f) != null) n++;
            }
        }

        /// <summary>Where the road is across at depth <paramref name="z"/>.</summary>
        static float RoadX(Vector3[] road, float z)
        {
            for (int i = 0; i + 1 < road.Length; i++)
                if (z >= road[i].z && z <= road[i + 1].z) return Mathf.Lerp(road[i].x, road[i + 1].x, (z - road[i].z) / (road[i + 1].z - road[i].z));
            return z < road[0].z ? road[0].x : road[road.Length - 1].x;
        }

        /// <summary>Who is on the road tonight, walking it to and fro: the wagons with their lanterns, a pair of wardens and a
        /// tracker with his hound, all with torches, and a traveller with a lantern.</summary>
        static void TitleTravellers(Transform parent, Vector3[] road)
        {
            // the stretch the camera sees: from just under it to where the road goes into the far forest
            var path = new List<Vector3>();
            foreach (var q in road) if (q.z >= -60f && q.z <= 520f) path.Add(q);
            var line = path.ToArray();
            void Add(string name, string visual, string creature, Color tint, TitleRoadTraveller.Lamp lamp, float speed, float at, bool back, float side)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                var w = go.AddComponent<TitleRoadTraveller>();
                w.visual = visual; w.creature = creature; w.creatureTint = tint; w.lamp = lamp;
                w.path = line; w.speed = speed; w.startAt = at; w.startBackwards = back; w.side = side;
                go.transform.position = line[0];
            }
            Add("Wagon", "Wagon", null, Color.white, TitleRoadTraveller.Lamp.Lantern, 2.4f, 70f, false, 1.4f);
            Add("Wagon", "Wagon", null, Color.white, TitleRoadTraveller.Lamp.Lantern, 2.2f, 330f, true, 1.4f);
            Add("Road Warden", "V5_ww_guard", null, Color.white, TitleRoadTraveller.Lamp.Torch, 1.3f, 190f, true, -0.7f);
            Add("Road Warden", "V5_ww_guard", null, Color.white, TitleRoadTraveller.Lamp.None, 1.3f, 190f, true, 0.7f);
            Add("Traveller", "V5_ww_traveller", null, Color.white, TitleRoadTraveller.Lamp.Lantern, 1.1f, 20f, false, -1.8f);
            Add("Tracker", "V5_ww_tracker", null, Color.white, TitleRoadTraveller.Lamp.Torch, 1.5f, 260f, false, -0.6f);
            Add("Tracker's Hound", null, "Hound", new Color(0.45f, 0.34f, 0.24f), TitleRoadTraveller.Lamp.None, 1.5f, 261.6f, false, 0.7f);
        }

        /// <summary>The Greyspine on the horizon: a band of faceted ridges (up to about 330 m) 1.4–2.6 km off, rock below and snow on the
        /// heights, in one mesh (two materials), saved as an asset.</summary>
        static void TitleMountains(Transform parent)
        {
            var mesh = MountainMesh();
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(TitleMountainMesh);
            if (old != null) { EditorUtility.CopySerialized(mesh, old); mesh = old; }
            else AssetDatabase.CreateAsset(mesh, TitleMountainMesh);
            var rock = BuilderUtil.LitMaterial(MatDir + "/WW Title Mountain Rock.mat", new Color(0.3f, 0.32f, 0.38f), 0.05f);
            var snow = BuilderUtil.LitMaterial(MatDir + "/WW Title Mountain Snow.mat", new Color(0.86f, 0.9f, 0.98f), 0.25f);
            // the snow keeps a faint glow of its own under the moon, so the peaks read through the night haze
            snow.EnableKeyword("_EMISSION"); snow.SetColor("_EmissionColor", new Color(0.07f, 0.08f, 0.11f));
            snow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(snow);
            var go = new GameObject("Greyspine");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { rock, snow };
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
        }

        /// <summary>Ridged noise over a 5.2 × 1.2 km strip, faceted (each triangle its own normal, like the kit), lifted
        /// from nothing at its near edge to the peaks behind; triangles high up or flat enough take the snow.</summary>
        static Mesh MountainMesh()
        {
            const int nx = 150, nz = 34;
            const float x0 = -2600f, x1 = 2600f, z0 = 1400f, z1 = 2600f;
            var h = new float[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= nz; j++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)nx), z = Mathf.Lerp(z0, z1, j / (float)nz);
                    float ridge = 0f, amp = 1f, freq = 0.0016f, sum = 0f;
                    for (int o = 0; o < 4; o++)
                    {
                        float r = 1f - Mathf.Abs(Mathf.PerlinNoise(x * freq + 31.7f + o * 7.1f, z * freq + 11.3f) * 2f - 1f);
                        ridge += r * r * amp; sum += amp; amp *= 0.5f; freq *= 2.1f;
                    }
                    ridge /= sum;
                    float rise = Mathf.SmoothStep(0f, 1f, (z - z0) / ((z1 - z0) * 0.45f));
                    float sides = 1f - 0.35f * Mathf.Abs(x) / x1;
                    h[i, j] = (30f + ridge * 300f) * rise * sides;
                }
            var verts = new List<Vector3>();
            var rockTris = new List<int>();
            var snowTris = new List<int>();
            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 nrm = Vector3.Cross(b - a, c - a).normalized;
                float top = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                bool snowy = top > 190f || (top > 130f && nrm.y > 0.62f);
                int k = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                var list = snowy ? snowTris : rockTris;
                list.Add(k); list.Add(k + 1); list.Add(k + 2);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    Vector3 P(int a, int b) => new Vector3(Mathf.Lerp(x0, x1, a / (float)nx), h[a, b], Mathf.Lerp(z0, z1, b / (float)nz));
                    Vector3 p00 = P(i, j), p10 = P(i + 1, j), p01 = P(i, j + 1), p11 = P(i + 1, j + 1);
                    Tri(p00, p01, p11); Tri(p00, p11, p10);
                }
            var m = new Mesh { name = "Wildwood Title Greyspine", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(verts);
            m.subMeshCount = 2;
            m.SetTriangles(rockTris, 0);
            m.SetTriangles(snowTris, 1);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
