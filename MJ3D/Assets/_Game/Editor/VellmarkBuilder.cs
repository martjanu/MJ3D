using System.Collections.Generic;
using Ashvale.City;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using District = Ashvale.City.VellmarkMap.District;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Builds Vellmark, the City of Adventurers (Chapter V), from the plan in <see cref="VellmarkMap"/>:
    /// terrain (flat city, Crown Hill, the river channel, the bay and the sea), the water, the walls with towers and
    /// gates, the breakwaters and sea gate, lamp-lit main streets, every district filled with whole houses facing
    /// their lanes in that district's own tier (brick town houses, High Ward manors, Rookery shacks, grey stone for the
    /// public buildings and the walls), the landmarks, the market with the ruler's statue, the gardens, the graveyard,
    /// the harbour's piers and lighthouse; then the people (NPC definitions, spots and schedules), spawn points and
    /// the NavMesh. Menu: Ashvale/Build Vellmark Scene. Safe to run again (the scene is rebuilt from scratch).
    /// </summary>
    public static class VellmarkBuilder
    {
        const string SceneDir = "Assets/_Game/Scenes/Chapter5 Vellmark", ScenePath = SceneDir + "/Vellmark.unity", MatDir = "Assets/_Game/Materials/City", TestDir = "Assets/_Game/Scenes/Tests";
        const float HalfX = 400f, HalfZ = 320f, TerrainHeight = 60f, BaseY = 20f;
        const float SeaLevel = -0.9f;

        static Transform root; static CityKit kit; static Mesh meshBank; static int meshCount;
        static readonly List<Light> lamps = new List<Light>();
        static readonly List<(Vector2 c, float r)> taken = new List<(Vector2, float)>();   // round footprints (props, landmarks)
        static readonly List<(Vector2 c, float w, float d, float yaw)> boxes = new List<(Vector2, float, float, float)>();   // house footprints (oriented)
        static bool BoxHit(Vector2 c, float w, float d, float yaw, float margin)
        {
            Vector2[] A = Corners(c, w + margin * 2f, d + margin * 2f, yaw);
            foreach (var b in boxes)
            {
                if (Vector2.Distance(b.c, c) > (w + d + b.w + b.d) * 0.5f + margin) continue;
                if (SatOverlap(A, Corners(b.c, b.w, b.d, b.yaw))) return true;
            }
            return false;
        }
        static Vector2[] Corners(Vector2 c, float w, float d, float yaw)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f); var r = new Vector2[4]; int i = 0;
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) { var v = rot * new Vector3(sx * w / 2f, 0f, sz * d / 2f); r[i++] = c + new Vector2(v.x, v.z); }
            (r[2], r[3]) = (r[3], r[2]);   // clockwise order
            return r;
        }
        static bool SatOverlap(Vector2[] a, Vector2[] b)
        {
            foreach (var poly in new[] { a, b })
                for (int i = 0; i < 4; i++)
                {
                    var e = poly[(i + 1) % 4] - poly[i]; var axis = new Vector2(-e.y, e.x).normalized;
                    float amin = float.MaxValue, amax = float.MinValue, bmin = float.MaxValue, bmax = float.MinValue;
                    foreach (var p in a) { float v = Vector2.Dot(p, axis); amin = Mathf.Min(amin, v); amax = Mathf.Max(amax, v); }
                    foreach (var p in b) { float v = Vector2.Dot(p, axis); bmin = Mathf.Min(bmin, v); bmax = Mathf.Max(bmax, v); }
                    if (amax < bmin || bmax < amin) return false;
                }
            return true;
        }
        static readonly List<(string id, Vector3 at, float yaw, bool indoors)> spots = new List<(string, Vector3, float, bool)>();
        static int groundLayer, wallLayer;
        static System.Random rng;

        [MenuItem("Ashvale/Build Vellmark Scene (Chapter V city)")]
        public static void BuildScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Vellmark] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall");
            lamps.Clear(); taken.Clear(); boxes.Clear(); spots.Clear(); rng = new System.Random(11);
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Chapter5 Vellmark")) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter5 Vellmark");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "City");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // the mesh bank: every combined building mesh is a sub-asset of one file (keeps the scene file small)
            AssetDatabase.DeleteAsset(SceneDir + "/Vellmark-Meshes.asset");
            meshBank = new Mesh { name = "Vellmark Meshes" }; AssetDatabase.CreateAsset(meshBank, SceneDir + "/Vellmark-Meshes.asset"); meshCount = 0;
            kit = MakeKit();
            kit.keepMesh = m => { m.name = "m" + (meshCount++); AssetDatabase.AddObjectToAsset(m, meshBank); };

            // light and day: a brighter, busier city sky than Saltreach; lamps come on at dusk
            var sunGo = new GameObject("Sun"); var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, 0.96f, 0.9f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.54f, 0.6f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun; dso.FindProperty("sunYaw").floatValue = -30f;
            dso.FindProperty("pitchBlackNights").boolValue = false; dso.FindProperty("dayIntensity").floatValue = 1.4f;
            dso.FindProperty("noonColor").colorValue = new Color(1f, 0.97f, 0.9f); dso.FindProperty("lowSunColor").colorValue = new Color(1f, 0.62f, 0.42f);
            dso.FindProperty("moonColor").colorValue = new Color(0.45f, 0.55f, 0.85f); dso.FindProperty("moonIntensity").floatValue = 0.08f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.5f, 0.55f, 0.62f); dso.FindProperty("ambientNight").colorValue = new Color(0.03f, 0.035f, 0.06f);
            dso.FindProperty("skyDay").colorValue = new Color(0.6f, 0.72f, 0.86f); dso.FindProperty("skyDusk").colorValue = new Color(0.85f, 0.55f, 0.4f); dso.FindProperty("skyNight").colorValue = new Color(0.01f, 0.015f, 0.035f);
            dso.FindProperty("fogStart").floatValue = 60f; dso.FindProperty("fogEnd").floatValue = 320f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var rootGo = new GameObject("Vellmark"); root = rootGo.transform;
            var surface = rootGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children; surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);

            BuildTerrain(root);
            BuildWater();
            BuildWaterVolumes();
            BuildWalls();
            BuildHarbour();
            BuildLandmarks();
            BuildMarket();
            BuildStreets();
            BuildDistricts();
            BuildGardens();
            BuildGraveyard();
            BuildStatues();
            BuildSpawns();
            BuildPeople();

            var lp = dso.FindProperty("lamps"); lp.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            dso.ApplyModifiedPropertiesWithoutUndo();

            var mgr = new GameObject("Vellmark Manager"); mgr.AddComponent<VellmarkManager>();
            var wg = mgr.AddComponent<WindowGlow>(); var wso = new SerializedObject(wg); var wm = wso.FindProperty("materials"); wm.arraySize = 1;
            wm.GetArrayElementAtIndex(0).objectReferenceValue = kit.glass; wso.ApplyModifiedPropertiesWithoutUndo();
            var spawner = mgr.AddComponent<NpcSpawner>();
            var sso = new SerializedObject(spawner); sso.FindProperty("includeDatabaseResidents").boolValue = false;
            var ra = sso.FindProperty("residents"); ra.arraySize = people.Count; for (int i = 0; i < people.Count; i++) ra.GetArrayElementAtIndex(i).objectReferenceValue = people[i];
            sso.ApplyModifiedPropertiesWithoutUndo();

            Physics.SyncTransforms();
            BuildRoofVolumes();
            surface.BuildNavMesh();
            string navPath = SceneDir + "/NavMesh-Vellmark.asset"; AssetDatabase.DeleteAsset(navPath); AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            BuildTestScene();
            AssetDatabase.SaveAssets();
            PaintTerrain(AssetDatabase.LoadAssetAtPath<TerrainData>(SceneDir + "/Terrain-Vellmark.asset"));
            Debug.Log("[Vellmark] scene built: " + ScenePath + " — " + meshCount + " meshes, " + lamps.Count + " lamps, " + people.Count + " people, " + taken.Count + " buildings/props");
        }

        static void BuildTestScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("Chapter V Test Starter"); go.AddComponent<Chapter5TestStarter>().hour = 10f;
            var camGo = new GameObject("Placeholder Camera"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            EditorSceneManager.SaveScene(scene, TestDir + "/Chapter5Test_Vellmark.unity");
        }

        // ====================================================================== materials

        static Material Mat(string name, Color c, float smooth = 0.15f, string tex = null, float metal = 0f, Color? emission = null, float tile = 1f)
        {
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                var a = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Albedo.png");
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Normal.png");
                if (a != null) m.SetTexture("_BaseMap", a);
                if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
                m.SetTextureScale("_BaseMap", new Vector2(tile, tile));
            }
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; } else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true; EditorUtility.SetDirty(m);
            return m;
        }

        static Material Transparent(string name, Color c, float smooth)
        {
            var m = Mat(name, c, smooth);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent; m.SetOverrideTag("RenderType", "Transparent");
            return m;
        }

        static CityKit MakeKit()
        {
            var k = new CityKit { rng = new System.Random(7) };
            k.brick = Mat("VM Brick", new Color(0.95f, 0.9f, 0.88f), 0.1f, "City/Brick"); k.brick2 = Mat("VM Brick 2", new Color(0.85f, 0.78f, 0.74f), 0.1f, "City/Brick"); k.brickDark = Mat("VM Brick Dark", new Color(0.62f, 0.55f, 0.52f), 0.1f, "City/Brick");
            k.stone = Mat("VM Stone", new Color(0.82f, 0.8f, 0.76f), 0.1f, "Town/StoneWall"); k.stoneDark = Mat("VM Stone Dark", new Color(0.5f, 0.5f, 0.48f), 0.1f, "Town/StoneWall"); k.trim = Mat("VM Trim", new Color(0.8f, 0.78f, 0.72f), 0.2f);
            k.slate = Mat("VM Slate", new Color(0.9f, 0.92f, 1f), 0.25f, "City/Slate"); k.slate2 = Mat("VM Slate 2", new Color(0.75f, 0.75f, 0.82f), 0.25f, "City/Slate");
            k.glass = Mat("VM Window Lit", new Color(1f, 0.82f, 0.5f), 0.7f, null, 0f, new Color(1f, 0.75f, 0.4f) * 1.6f); k.glassDark = Mat("VM Window Dark", new Color(0.12f, 0.14f, 0.2f), 0.85f);
            k.door = Mat("VM Door", new Color(0.26f, 0.16f, 0.09f), 0.2f, "Town/FloorPlanks"); k.iron = Mat("VM Iron", new Color(0.16f, 0.16f, 0.17f), 0.5f, null, 0.6f);
            k.planks = Mat("VM Planks", new Color(0.95f, 0.9f, 0.85f), 0.1f, "City/Planks"); k.planksDark = Mat("VM Planks Dark", new Color(0.55f, 0.5f, 0.45f), 0.1f, "City/Planks");
            k.tar = Mat("VM Tar", new Color(0.12f, 0.11f, 0.1f), 0.3f); k.canvas = Mat("VM Canvas", new Color(0.62f, 0.56f, 0.45f), 0.05f); k.wood = Mat("VM Wood", new Color(0.42f, 0.3f, 0.18f), 0.15f, "Town/FloorPlanks");
            k.lamp = Mat("VM Lamp Glass", new Color(1f, 0.85f, 0.55f), 0.6f, null, 0f, new Color(1f, 0.75f, 0.4f) * 3f); k.water = Transparent("VM Fountain Water", new Color(0.3f, 0.5f, 0.58f, 0.7f), 0.95f);
            k.grass = Mat("VM Grass", new Color(0.4f, 0.55f, 0.3f), 0.05f, "Town/Grass"); k.leaves = Mat("VM Leaves", new Color(0.3f, 0.5f, 0.25f), 0.05f); k.copper = Mat("VM Copper", new Color(0.35f, 0.55f, 0.45f), 0.5f, null, 0.7f);
            k.banner = Mat("VM Banner Blue", new Color(0.15f, 0.25f, 0.55f), 0.1f); k.bannerRed = Mat("VM Banner Red", new Color(0.6f, 0.12f, 0.12f), 0.1f); k.flame = Mat("VM Flame", new Color(1f, 0.6f, 0.2f), 0.5f, null, 0f, new Color(1f, 0.6f, 0.2f) * 4f);
            return k;
        }

        // ====================================================================== terrain and water

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>Ground height at x, z: the walled city is flat, Crown Hill rises in the east, water is cut below sea level.</summary>
        public static float HeightAt(float x, float z)
        {
            var p = new Vector2(x, z);
            float h = 0f;
            // the hill
            float dh = Vector2.Distance(p, VellmarkMap.HillTop);
            h += VellmarkMap.HillHeight * (1f - Smooth(VellmarkMap.HillRadius * 0.35f, VellmarkMap.HillRadius, dh));
            // outside the walls the land rolls a little
            bool inside = VellmarkMap.Inside(VellmarkMap.Wall, p);
            float edge = VellmarkMap.DistToPolygonEdge(VellmarkMap.Wall, p);
            if (!inside) h += (0.6f + Mathf.PerlinNoise(x * 0.012f + 7f, z * 0.012f) * 5f) * Smooth(6f, 40f, edge);
            // the sea west of the shore, the bay, the river and the pond
            if (x < VellmarkMap.ShoreX) h = Mathf.Min(h, -4f - (VellmarkMap.ShoreX - x) * 0.08f);
            if (VellmarkMap.Inside(VellmarkMap.Bay, p)) h = Mathf.Min(h, -4f);
            float rd = VellmarkMap.RiverDist(p); float hw = VellmarkMap.RiverWidth * 0.5f;
            if (rd < hw + 3f) h = Mathf.Min(h, Mathf.Lerp(-2.6f, h, Smooth(hw, hw + 3f, rd)));
            float pd = Vector2.Distance(p, VellmarkMap.Pond);
            if (pd < VellmarkMap.PondRadius + 3f) h = Mathf.Min(h, Mathf.Lerp(-1.8f, h, Smooth(VellmarkMap.PondRadius, VellmarkMap.PondRadius + 3f, pd)));
            return h;
        }

        static TerrainLayer Layer(string name, string tex, float tile, Color tint)
        {
            string p = MatDir + "/" + name + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Albedo.png");
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Normal.png");
            l.tileSize = new Vector2(tile, tile); l.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f); l.normalScale = 0.8f;
            EditorUtility.SetDirty(l); return l;
        }

        static Terrain BuildTerrain(Transform parent)
        {
            var data = new TerrainData(); const int res = 513;
            data.heightmapResolution = res; data.size = new Vector3(HalfX * 2f, TerrainHeight, HalfZ * 2f);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++) for (int ix = 0; ix < res; ix++)
            {
                float x = -HalfX + ix / (float)(res - 1) * HalfX * 2f, z = -HalfZ + iz / (float)(res - 1) * HalfZ * 2f;
                h[iz, ix] = Mathf.Clamp01((HeightAt(x, z) + BaseY) / TerrainHeight);
            }
            data.SetHeights(0, 0, h);
            var cobble = Layer("VM Cobble", "Town/Cobble", 1.6f, new Color(0.7f, 0.7f, 0.72f)); var grass = Layer("VM GrassL", "Town/Grass", 6f, new Color(0.62f, 0.7f, 0.5f));
            var dirt = Layer("VM Dirt", "Town/Dirt", 5f, new Color(0.62f, 0.58f, 0.5f)); var flag = Layer("VM Flagstone", "Town/Flagstone", 4f, new Color(0.78f, 0.78f, 0.76f)); var sand = Layer("VM Sand", "Desert/Sand", 6f, new Color(0.75f, 0.72f, 0.62f));
            data.terrainLayers = new[] { cobble, grass, dirt, flag, sand };
            // the asset first, the paint after (painted before CreateAsset the alphamap came out all-cobble)
            AssetDatabase.DeleteAsset(SceneDir + "/Terrain-Vellmark.asset"); AssetDatabase.CreateAsset(data, SceneDir + "/Terrain-Vellmark.asset");
            data.alphamapResolution = 256;   // painted at the very end of BuildScene (PaintTerrain): painted here the paint was lost on save
            var go = Terrain.CreateTerrainGameObject(data); go.name = "Ground"; go.transform.SetParent(parent, false); go.transform.position = new Vector3(-HalfX, -BaseY, -HalfZ); go.layer = groundLayer;
            var terrain = go.GetComponent<Terrain>();
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm != null) terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 4f; terrain.basemapDistance = 500f;
            return terrain;
        }

        static Vector3 G(Vector2 p) => new Vector3(p.x, HeightAt(p.x, p.y), p.y);
        static Vector3 G(float x, float z) => new Vector3(x, HeightAt(x, z), z);

        static void BuildWater()
        {
            var mSea = Transparent("VM Sea", new Color(0.1f, 0.24f, 0.3f, 0.86f), 0.92f); mSea.SetFloat("_Metallic", 0.15f);
            var seaShader = Shader.Find("Ashvale/Sea"); if (seaShader != null) { mSea.shader = seaShader; EditorUtility.SetDirty(mSea); }
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane); sea.name = "Sea"; Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(root, false); sea.transform.position = new Vector3(0f, SeaLevel, 0f); sea.transform.localScale = new Vector3(HalfX * 0.2f, 1f, HalfZ * 0.2f);
            sea.GetComponent<Renderer>().sharedMaterial = mSea;
            if (sea.GetComponent<SeaSurface>() == null) sea.AddComponent<SeaSurface>();
        }

        /// <summary>NavMesh modifier volumes over every piece of water, so nobody walks on the sea floor.</summary>
        static void BuildWaterVolumes()
        {
            var parent = new GameObject("Water Volumes").transform; parent.SetParent(root, false);
            int notWalkable = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
            void Vol(Vector3 centre, Vector3 size, float yaw)
            {
                var go = new GameObject("No Walk"); go.layer = groundLayer; go.transform.SetParent(parent, false); go.transform.position = centre; go.transform.rotation = Quaternion.Euler(0, yaw, 0);   // the surface only collects modifiers on its own layers
                var v = go.AddComponent<NavMeshModifierVolume>(); v.size = size; v.center = Vector3.zero; v.area = notWalkable;
            }
            Vol(new Vector3(VellmarkMap.ShoreX - HalfX / 2f, -8f, 0f), new Vector3(HalfX, 16f, HalfZ * 2f), 0f);
            float minx = float.MaxValue, maxx = float.MinValue, minz = float.MaxValue, maxz = float.MinValue;
            foreach (var p in VellmarkMap.Bay) { minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); minz = Mathf.Min(minz, p.y); maxz = Mathf.Max(maxz, p.y); }
            Vol(new Vector3((minx + maxx) / 2f, -2.5f, (minz + maxz) / 2f), new Vector3(maxx - minx + 1f, 4.4f, maxz - minz + 1f), 0f);   // the basin (the piers sit above its top)
            var r = VellmarkMap.River;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                Vector2 a = r[i], b = r[i + 1]; var m = (a + b) / 2f; float L = Vector2.Distance(a, b);
                Vol(new Vector3(m.x, -1.5f, m.y), new Vector3(VellmarkMap.RiverWidth + 3f, 3f, L + 2f), Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg);
            }
            Vol(new Vector3(VellmarkMap.Pond.x, -1f, VellmarkMap.Pond.y), new Vector3(VellmarkMap.PondRadius * 2f + 2f, 3f, VellmarkMap.PondRadius * 2f + 2f), 0f);
        }

        /// <summary>
        /// The bake collects the Wall layer, so every flat box top (roofs, wall walks, the fountain rim) would get its own
        /// island of NavMesh — and SamplePosition/warps could land people on them. Not Walkable volumes over everything
        /// higher than a step, from 2.2 m above its base up; and one over the fountain basin.
        /// </summary>
        static void BuildRoofVolumes()
        {
            var parent = new GameObject("Roof Volumes").transform; parent.SetParent(root, false);
            int notWalkable = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
            int n = 0;
            foreach (var bc in root.GetComponentsInChildren<Collider>())
            {
                if (bc.gameObject.layer != wallLayer) continue;
                var b = bc.bounds;
                bool canopy = bc is SphereCollider;   // tree crowns sit above head height: cover them whole
                if (!canopy && b.size.y < 2.6f) continue;
                float y0 = canopy ? b.min.y - 0.3f : b.min.y + 2.2f, y1 = b.max.y + 0.6f;
                var go = new GameObject("No Roof"); go.layer = groundLayer; go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(b.center.x, (y0 + y1) / 2f, b.center.z);
                var v = go.AddComponent<NavMeshModifierVolume>(); v.center = Vector3.zero; v.size = new Vector3(b.size.x + 1f, y1 - y0, b.size.z + 1f); v.area = notWalkable;
                n++;
            }
            var f = new GameObject("No Fountain"); f.layer = groundLayer; f.transform.SetParent(parent, false);
            f.transform.position = new Vector3(VellmarkMap.Statue.x, 1f, VellmarkMap.Statue.y);
            var fv = f.AddComponent<NavMeshModifierVolume>(); fv.center = Vector3.zero; fv.size = new Vector3(15f, 4f, 15f); fv.area = notWalkable;
            Debug.Log("Vellmark: " + n + " roof volumes");
        }

        /// <summary>District ground: cobbles in town, grass in the Gardens, dirt in the Rookery, flagstone on Crown Hill
        /// and the square, sand on the shore. Runs on the saved asset after everything else — painted mid-build the
        /// alphamap came back all-cobble after the save.</summary>
        static void PaintTerrain(TerrainData data)
        {
            int ar = data.alphamapResolution;
            var a = new float[ar, ar, 5];
            for (int iz = 0; iz < ar; iz++) for (int ix = 0; ix < ar; ix++)
            {
                float x = -HalfX + ix / (float)(ar - 1) * HalfX * 2f, z = -HalfZ + iz / (float)(ar - 1) * HalfZ * 2f;
                var p = new Vector2(x, z); var d = VellmarkMap.DistrictAt(p);
                int li = 1;   // grass outside
                if (VellmarkMap.Inside(VellmarkMap.Wall, p))
                {
                    li = 0;
                    if (d == District.LanternGardens) li = 1; else if (d == District.Rookery) li = 2; else if (d == District.CrownHill) li = 3;
                    if (VellmarkMap.Inside(VellmarkMap.MarketSquare, p)) li = 3;
                    foreach (var s in VellmarkMap.MainStreets) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < 5f) li = 0;
                }
                if (x < VellmarkMap.ShoreX + 6f || VellmarkMap.Inside(VellmarkMap.Bay, p)) li = 4;
                if (VellmarkMap.RiverDist(p) < VellmarkMap.RiverWidth * 0.5f + 2f) li = 2;
                a[iz, ix, li] = 1f;
            }
            data.SetAlphamaps(0, 0, a); EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
        }

        // ====================================================================== fortifications

        static void BuildWalls()
        {
            var parent = new GameObject("Walls").transform; parent.SetParent(root, false);
            var W = VellmarkMap.Wall;
            for (int i = 0; i < W.Length; i++)
            {
                Vector2 a = W[i], b = W[(i + 1) % W.Length];
                // the shore side (last edge, from the south bay corner back to the north one) is the harbour's quay wall, lower
                bool shore = i == W.Length - 1;
                // leave the gates open: split the segment where a gate sits on it
                var cuts = new List<float>();
                foreach (var g in VellmarkMap.Gates)
                {
                    float t = Mathf.Clamp01(Vector2.Dot(g.at - a, b - a) / (b - a).sqrMagnitude);
                    if (Vector2.Distance(a + (b - a) * t, g.at) < 8f) cuts.Add(t);
                }
                if (shore) { BuildShoreWall(parent, a, b); continue; }
                float L = Vector2.Distance(a, b);
                if (cuts.Count == 0) kit.WallSegment(parent, G(a), G(b));
                else
                {
                    float t0 = cuts[0]; float half = 7.5f / L;
                    kit.WallSegment(parent, G(a), G(Vector2.Lerp(a, b, t0 - half))); kit.WallSegment(parent, G(Vector2.Lerp(a, b, t0 + half)), G(b));
                }
                kit.Tower(parent, G(a), 3.2f, 11f);
                taken.Add((a, 5f));
            }
            foreach (var g in VellmarkMap.Gates)
            {
                // the gate's yaw: its passage runs along the road's direction, i.e. across the wall line
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < W.Length; i++) { float d = VellmarkMap.DistToPolyline(new[] { W[i], W[(i + 1) % W.Length] }, g.at, out _, out _); if (d < bd) { bd = d; best = i; } }
                Vector2 dir = (W[(best + 1) % W.Length] - W[best]).normalized;
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                kit.Gate(parent, G(g.at), yaw);
                taken.Add((g.at, 10f));
                Spawn("gate_" + g.id, g.at + new Vector2(-dir.y, dir.x) * 12f * (VellmarkMap.Inside(VellmarkMap.Wall, g.at + new Vector2(-dir.y, dir.x) * 12f) ? 1f : -1f), yaw);
            }
        }

        /// <summary>The shore: a low quay wall along the sea with the bay cut in; the breakwaters out to the sea gate; the lighthouse.</summary>
        static void BuildShoreWall(Transform parent, Vector2 a, Vector2 b)
        {
            var bay = VellmarkMap.Bay;
            // north stretch (bay's north corner up to the wall corner a? a is the south bay corner = Wall[15], b = Wall[0] north)
            kit.WallSegment(parent, G(a), G(bay[5]), 5f, 2f);           // south of the bay
            kit.WallSegment(parent, G(bay[0]), G(b), 5f, 2f);           // north of the bay
            // the quay around the basin (a parapet 1 m high so you can see the water)
            for (int i = 0; i + 1 < bay.Length; i++) { var w = kit.WallSegment(parent, G(bay[i]) + Vector3.up * 0.1f, G(bay[i + 1]) + Vector3.up * 0.1f, 1.1f, 1.2f); }
            // breakwaters: stone arms with a walk on top, out to the sea gate towers
            foreach (var arm in new[] { VellmarkMap.BreakwaterN, VellmarkMap.BreakwaterS })
                for (int i = 0; i + 1 < arm.Length; i++) kit.WallSegment(parent, new Vector3(arm[i].x, SeaLevel - 0.4f, arm[i].y), new Vector3(arm[i + 1].x, SeaLevel - 0.4f, arm[i + 1].y), 4f, 5f);
            kit.Tower(parent, new Vector3(VellmarkMap.BreakwaterN[2].x, SeaLevel - 0.4f, VellmarkMap.BreakwaterN[2].y), 4f, 14f);
            kit.Tower(parent, new Vector3(VellmarkMap.BreakwaterS[2].x, SeaLevel - 0.4f, VellmarkMap.BreakwaterS[2].y), 4f, 14f);
            kit.Lighthouse(parent, new Vector3(VellmarkMap.Lighthouse.x, SeaLevel - 0.4f, VellmarkMap.Lighthouse.y));
            // the chain of the sea gate, slack between the towers
            var chain = new GameObject("Sea Gate Chain"); chain.transform.SetParent(parent, false);
            var n = VellmarkMap.BreakwaterN[2]; var s = VellmarkMap.BreakwaterS[2];
            for (int i = 0; i < 12; i++)
            {
                float t = (i + 0.5f) / 12f; var p = Vector2.Lerp(n, s, t);
                var link = GameObject.CreatePrimitive(PrimitiveType.Cube); link.name = "Link"; link.transform.SetParent(chain.transform, false); Object.DestroyImmediate(link.GetComponent<Collider>());
                link.transform.position = new Vector3(p.x, SeaLevel + 1.5f - Mathf.Sin(t * Mathf.PI) * 1.2f, p.y); link.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(s.x - n.x, s.y - n.y) * Mathf.Rad2Deg, 0f);
                link.transform.localScale = new Vector3(0.4f, 0.4f, Vector2.Distance(n, s) / 12f); link.GetComponent<Renderer>().sharedMaterial = kit.iron;
            }
        }

        // ====================================================================== harbour

        static void BuildHarbour()
        {
            var parent = new GameObject("Harbour").transform; parent.SetParent(root, false);
            var bay = VellmarkMap.Bay;
            for (int i = 0; i < VellmarkMap.Piers.Length; i++)
            {
                var p = VellmarkMap.Piers[i];
                float len = i == VellmarkMap.ArrivalPier ? 34f : 28f;
                // the piers start at the quay's inner edge (x = Bay[2].x) and run west into the basin
                var start = new Vector2(bay[2].x - 0.5f, p.y);
                kit.Pier(parent, new Vector3(start.x, 0.15f, start.y), -90f, len, i == VellmarkMap.ArrivalPier ? 5f : 4f);
                if (i == VellmarkMap.ArrivalPier) { var sp = new GameObject("Spawn - " + GameSession.ArriveChapter5).AddComponent<SpawnPoint>(); sp.id = GameSession.ArriveChapter5; sp.transform.position = new Vector3(start.x - (len - 4f), 0.4f, start.y); sp.transform.rotation = Quaternion.Euler(0, 90f, 0); }
                for (int k = 0; k < 3; k++) kit.Crate(parent, new Vector3(start.x - 4f - k * 7f, 0.25f, start.y + (k % 2 == 0 ? 1.4f : -1.4f)), Rf(0, 360), k % 2 == 1);
            }
            // quay side: bollards, nets, barrels, stalls of the fish market
            for (int k = 0; k < 10; k++) { var at = G(bay[2].x + 2f + (k % 2) * 3f, bay[2].y + 3f + k * 5f); kit.Crate(parent, at, Rf(0, 360), k % 3 != 0); }
            for (int k = 0; k < 5; k++) kit.NetFrame(parent, G(bay[2].x + 8f, bay[2].y + 6f + k * 9f), 90f);
            Spot("vm_quay_" , G(bay[2].x + 5f, VellmarkMap.Quay.y), 90f, 4);
            Spot("vm_pier_", new Vector3(bay[2].x - 14f, 0.3f, VellmarkMap.Piers[0].y), -90f, 2);
        }

        // ====================================================================== landmarks

        static VellmarkMap.Landmark LM(string id) { foreach (var l in VellmarkMap.Landmarks) if (l.id == id) return l; return default; }
        static float Rf(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        static void BuildLandmarks()
        {
            var parent = new GameObject("Landmarks").transform; parent.SetParent(root, false);
            // the cathedral stands on the north side of the square, facing it (south = yaw 0)
            var c = LM("cathedral"); kit.Cathedral(parent, G(c.at), 0f, c.size.x, c.size.y); boxes.Add((c.at + new Vector2(-5f, 0f), c.size.x + 14f, c.size.y + 6f, 0f)); Spot("vm_cathedral_door", G(c.at + new Vector2(-c.size.x / 2f - 3f, -12f)), 180f, 1);
            var ch = LM("cityhall"); kit.StoneHall(parent, G(ch.at), 0f, ch.size.x, ch.size.y, 9f, true, "City Hall"); boxes.Add((ch.at, ch.size.x + 4f, ch.size.y + 6f, 0f));
            var g = LM("guild"); kit.Guild(parent, G(g.at), 0f, g.size.x, g.size.y); boxes.Add((g.at, g.size.x + 6f, g.size.y + 8f, 0f)); Spot("vm_guild_yard", G(g.at + new Vector2(0, -6f)), 180f, 3); Spot("vm_guild_gate", G(g.at + new Vector2(0, -g.size.y / 2f - 4f)), 0f, 2);
            var ar = LM("arena"); kit.Arena(parent, G(ar.at), ar.size.x / 2f); taken.Add((ar.at, ar.size.x / 2f + 3f));
            var mg = LM("magistracy"); kit.StoneHall(parent, G(mg.at), 0f, mg.size.x, mg.size.y, 10f, true, "The Magistracy"); boxes.Add((mg.at, mg.size.x + 4f, mg.size.y + 8f, 0f)); Spot("vm_magistracy_door", G(mg.at + new Vector2(0, -mg.size.y / 2f - 4f)), 0f, 1);
            var ga = LM("garrison"); kit.StoneHall(parent, G(ga.at), 90f, ga.size.x, ga.size.y, 7f, false, "The Garrison", false); boxes.Add((ga.at, ga.size.x + 4f, ga.size.y + 6f, 90f)); Spot("vm_garrison_yard", G(ga.at + new Vector2(-ga.size.y / 2f - 4f, 0)), 90f, 3);
            var wh = LM("warehouses"); kit.StoneHall(parent, G(wh.at), 0f, wh.size.x, wh.size.y, 6f, false, "Warehouses", false); boxes.Add((wh.at, wh.size.x + 4f, wh.size.y + 6f, 0f));
            var fm = LM("fishmarket"); for (int i = 0; i < 5; i++) kit.Stall(parent, G(fm.at + new Vector2(-8f + i * 4f, 0)), 0f, i % 2 == 0 ? kit.canvas : kit.banner); boxes.Add((fm.at, 22f, 8f, 0f)); Spot("vm_fishmarket_", G(fm.at + new Vector2(-6f, -3f)), 0f, 3);
            var bm = LM("blackmarket"); kit.Shack(parent, G(bm.at), 0f, 7f, 5f, "Black Market"); boxes.Add((bm.at, 9f, 9f, 0f)); Spot("vm_blackmarket_door", G(bm.at + new Vector2(0, -4f)), 0f, 1);
            foreach (var inn in new[] { "harbour_inn", "market_inn", "guild_inn", "grand_hotel" })
            {
                var l = LM(inn); float yaw = inn == "market_inn" ? 90f : 0f;
                if (inn == "grand_hotel") kit.Manor(parent, G(l.at), yaw, l.size.x, l.size.y, 4, true, l.name); else kit.BrickHouse(parent, G(l.at), yaw, l.size.x, l.size.y, 3, l.name);
                boxes.Add((l.at, l.size.x + 2f, l.size.y + 5f, yaw));
                var front = l.at + (yaw == 90f ? new Vector2(-l.size.y / 2f - 3f, 0) : new Vector2(0, -l.size.y / 2f - 3f));
                Spot("vm_" + inn + "_door", G(front), yaw, 1);
            }
            var fl = LM("flophouse"); kit.Shack(parent, G(fl.at), 0f, fl.size.x, fl.size.y, fl.name); boxes.Add((fl.at, fl.size.x + 2f, fl.size.y + 4f, 0f));
            var sm = LM("smithy"); kit.BrickHouse(parent, G(sm.at), 0f, sm.size.x, sm.size.y, 2, "Smithy"); boxes.Add((sm.at + new Vector2(2f, 0f), sm.size.x + 8f, sm.size.y + 4f, 0f)); Spot("vm_smithy_anvil", G(sm.at + new Vector2(sm.size.x / 2f + 2.5f, -2f)), 0f, 1); kit.Crate(parent, G(sm.at + new Vector2(sm.size.x / 2f + 2.5f, 0.5f)), 0f, true);
            var fd = LM("fishing_dock"); kit.Pier(parent, new Vector3(fd.at.x, 0.1f, fd.at.y + 1f), 180f, 7f, 3f); Spot("vm_fishing_dock", new Vector3(fd.at.x, 0.3f, fd.at.y - 4f), 180f, 2);
        }

        // ====================================================================== market square

        static void BuildMarket()
        {
            var parent = new GameObject("Market Square").transform; parent.SetParent(root, false);
            var sq = VellmarkMap.MarketSquare; var c = VellmarkMap.Statue;
            kit.Fountain(parent, G(c), 7f);
            taken.Add((c, 9f));
            // the great statue of Aurelian Vane on the fountain: a plinth now, the stone figure is set by BuildStatues
            // stalls around the square's edge, inside the line of the square
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 360f / n; var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                var at = c + dir * 20f;
                if (!VellmarkMap.Inside(sq, at)) continue;
                kit.Stall(parent, G(at), -ang + 90f, i % 3 == 0 ? kit.bannerRed : i % 3 == 1 ? kit.canvas : kit.banner);
                if (i % 2 == 0) Spot("vm_stall_" + (i / 2), G(c + dir * 21.8f), -ang - 90f, 1);
                taken.Add((at, 2.5f));
            }
            for (int i = 0; i < 6; i++) { float ang = i * 60f + 30f; var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); kit.Bench(parent, G(c + dir * 11f), -ang - 90f); }
            // the guild rank board and the wanted board on the square's north side
            var board = kit.Plinth(parent, G(c + new Vector2(14f, 18f)), 0f, 0.6f, 2.6f, "Rank Board");
            Spot("vm_square_", G(c + new Vector2(0, -12f)), 0f, 6);
            Spot("vm_bard_spot", G(c + new Vector2(-9f, -6f)), 60f, 1);
        }

        // ====================================================================== streets and lamps

        static void BuildStreets()
        {
            var parent = new GameObject("Street Lamps").transform; parent.SetParent(root, false);
            int li = 0;
            foreach (var s in VellmarkMap.MainStreets)
            {
                float along = 0f; int side = 1;
                for (int i = 0; i + 1 < s.Length; i++)
                {
                    Vector2 a = s[i], b = s[i + 1]; float L = Vector2.Distance(a, b); Vector2 dir = (b - a) / L, nrm = new Vector2(-dir.y, dir.x);
                    for (float t = along; t < L; t += 14f, side = -side)
                    {
                        var at = a + dir * t + nrm * 4.2f * side;
                        if (VellmarkMap.InWater(at) || !VellmarkMap.Inside(VellmarkMap.Wall, at) || Taken(at, 1f) || BoxHit(at, 1f, 1f, 0f, 0.2f)) continue;
                        kit.Lamp(parent, G(at), Mathf.Atan2(-nrm.x * side, -nrm.y * side) * Mathf.Rad2Deg, out var light); lamps.Add(light); li++;
                        taken.Add((at, 0.8f));
                    }
                    along = (along + Mathf.Ceil((L - along) / 14f) * 14f) - L;
                }
            }
            // the lanes too, sparser (the Rookery has none: the slums are dark at night, by design)
            foreach (var s in VellmarkMap.Lanes)
            {
                float along = 11f; int side = 1;
                for (int i = 0; i + 1 < s.Length; i++)
                {
                    Vector2 a = s[i], b = s[i + 1]; float L = Vector2.Distance(a, b); Vector2 dir = (b - a) / L, nrm = new Vector2(-dir.y, dir.x);
                    for (float t = along; t < L; t += 22f, side = -side)
                    {
                        var at = a + dir * t + nrm * 2.3f * side;
                        if (VellmarkMap.InWater(at) || !VellmarkMap.Inside(VellmarkMap.Wall, at) || VellmarkMap.DistrictAt(at) == District.Rookery || Taken(at, 1f) || BoxHit(at, 1f, 1f, 0f, 0.2f)) continue;
                        kit.Lamp(parent, G(at), Mathf.Atan2(-nrm.x * side, -nrm.y * side) * Mathf.Rad2Deg, out var light); lamps.Add(light); li++;
                        taken.Add((at, 0.8f));
                    }
                    along = (along + Mathf.Ceil((L - along) / 22f) * 22f) - L;
                }
            }
            // one by every landmark's door
            foreach (var lm in VellmarkMap.Landmarks)
            {
                if (lm.district == District.Rookery) continue;
                float yaw = lm.id == "garrison" || lm.id == "market_inn" ? 90f : 0f;   // the yaws BuildLandmarks actually used
                float cs = Mathf.Cos(yaw * Mathf.Deg2Rad), sn = Mathf.Sin(yaw * Mathf.Deg2Rad);
                Vector2 local = new Vector2(3f, -(lm.size.y / 2f + 3.5f));
                var at = lm.at + new Vector2(local.x * cs + local.y * sn, -local.x * sn + local.y * cs);
                if (VellmarkMap.InWater(at) || Taken(at, 1f)) continue;
                kit.Lamp(parent, G(at), yaw, out var light); lamps.Add(light); li++; taken.Add((at, 0.8f));
            }
            // lamps on the piers and around the square
            foreach (var p in VellmarkMap.Piers) { kit.Lamp(parent, new Vector3(VellmarkMap.Bay[2].x - 26f, 0.3f, p.y + 1.8f), 0f, out var l); lamps.Add(l); }
            for (int i = 0; i < 8; i++) { float ang = i * 45f + 22f; var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); var at = VellmarkMap.Statue + dir * 15f; kit.Lamp(parent, G(at), -ang + 90f, out var l); lamps.Add(l); taken.Add((at, 0.8f)); }
            // bridges
            foreach (var b in VellmarkMap.Bridges)
            {
                VellmarkMap.DistToPolyline(VellmarkMap.River, b, out var q, out var dir);
                float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;   // across the river
                kit.Bridge(root, new Vector3(q.x, 0.05f, q.y), yaw, VellmarkMap.RiverWidth + 6f, 6f);
                taken.Add((q, 9f));
            }
        }

        // ====================================================================== districts: lots along lanes

        static bool Taken(Vector2 at, float r)
        {
            foreach (var t in taken) if (Vector2.Distance(t.c, at) < t.r + r) return true;
            return false;
        }

        static bool Clear(Vector2 c, float w, float d, float yaw, District want, float margin)
        {
            // every corner must sit inside the district, on land, off the streets, off the square and clear of the river, the wall and other footprints
            var rot = Quaternion.Euler(0f, yaw, 0f);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2)
            {
                var v = rot * new Vector3(sx * (w / 2f + margin), 0f, sz * (d / 2f + margin)); var p = c + new Vector2(v.x, v.z);
                if (VellmarkMap.DistrictAt(p) != want || VellmarkMap.InWater(p) || VellmarkMap.Inside(VellmarkMap.MarketSquare, p)) return false;
                if (VellmarkMap.RiverDist(p) < VellmarkMap.RiverWidth * 0.5f + 3f || Vector2.Distance(p, VellmarkMap.Pond) < VellmarkMap.PondRadius + 3f) return false;
                if (VellmarkMap.DistToPolygonEdge(VellmarkMap.Wall, p) < 4f) return false;
                foreach (var s in VellmarkMap.MainStreets) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < 3.8f) return false;
                foreach (var s in VellmarkMap.Lanes) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < 1.9f) return false;
                foreach (var br in VellmarkMap.Bridges) if (Vector2.Distance(p, br) < 10f) return false;
                foreach (var g in VellmarkMap.Gates) if (Vector2.Distance(p, g.at) < 16f) return false;
            }
            if (BoxHit(c, w, d, yaw, margin)) return false;
            // round footprints (landmarks, trees, the square) — against the box's corners and centre
            foreach (var t in taken) { if (Vector2.Distance(t.c, c) < t.r + Mathf.Max(w, d) * 0.5f + margin) { foreach (var k in Corners(c, w, d, yaw)) if (Vector2.Distance(t.c, k) < t.r + margin) return false; if (Vector2.Distance(t.c, c) < t.r) return false; } }
            return true;
        }

        static void BuildDistricts()
        {
            var parent = new GameObject("Houses").transform; parent.SetParent(root, false);
            int houses = 0;
            var streets = new List<Vector2[]>(VellmarkMap.Lanes); streets.AddRange(VellmarkMap.MainStreets);
            foreach (var lane in streets)
            {
                bool main = System.Array.IndexOf(VellmarkMap.MainStreets, lane) >= 0;
                for (int i = 0; i + 1 < lane.Length; i++)
                {
                    Vector2 a = lane[i], b = lane[i + 1]; float L = Vector2.Distance(a, b); Vector2 dir = (b - a) / L, nrm = new Vector2(-dir.y, dir.x);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float t = Rf(2f, 6f);
                        while (t < L - 3f)
                        {
                            var edge = a + dir * t; var d = VellmarkMap.DistrictAt(edge + nrm * side * 6f);
                            if (d == District.None || d == District.LanternGardens) { t += 6f; continue; }
                            // the tier and size for this district
                            float w, dep; int floors; string tier;
                            switch (d)
                            {
                                case District.CrownHill: w = Rf(10f, 14f); dep = Rf(9f, 12f); floors = rng.Next(2, 4); tier = "manor"; break;
                                case District.Rookery: w = Rf(3.6f, 5.5f); dep = Rf(3.2f, 4.5f); floors = 1; tier = "shack"; break;
                                case District.Lowtown: bool sh = rng.NextDouble() < 0.35; w = sh ? Rf(4f, 5.5f) : Rf(5.5f, 7.5f); dep = sh ? Rf(3.5f, 4.5f) : Rf(6f, 8f); floors = sh ? 1 : rng.Next(2, 4); tier = sh ? "shack" : "house"; break;
                                case District.Harbour: w = Rf(6f, 8f); dep = Rf(6.5f, 8.5f); floors = rng.Next(2, 4); tier = "house"; break;
                                default: w = Rf(5.5f, 8f); dep = Rf(6.5f, 9f); floors = rng.Next(3, 5); tier = "house"; break;
                            }
                            float setback = (main ? 5.5f : 3.6f) + dep / 2f;
                            var c = edge + nrm * side * setback;
                            // front faces the lane: local −z toward the street → forward (+z) points away from the lane
                            Vector2 away = nrm * side; float yaw = Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg;
                            if (Clear(c, w, dep, yaw, d, 0.6f))
                            {
                                var pos = G(c);
                                if (tier == "manor") kit.Manor(parent, pos, yaw, w, dep, floors, rng.NextDouble() < 0.4, "Manor");
                                else if (tier == "shack") kit.Shack(parent, pos, yaw, w, dep);
                                else kit.BrickHouse(parent, pos, yaw, w, dep, floors);
                                boxes.Add((c, w, dep, yaw)); houses++;
                                // a spot by the door (home) for the people
                                foreach (var (at, _) in kit.doors) { var wp = pos + Quaternion.Euler(0, yaw, 0) * at; spots.Add(("vm_door_" + d + "_" + houses, new Vector3(wp.x, HeightAt(wp.x, wp.z), wp.z), yaw + 180f, false)); }
                                t += w + Rf(1.2f, 3.5f);
                            }
                            else t += 2.5f;
                        }
                    }
                }
            }
            // Crown Hill manors get railings and trees in their gardens; the Guild Quarter gets banners; harbour lanes barrels
            var props = new GameObject("District Props").transform; props.SetParent(root, false);
            foreach (var lane in VellmarkMap.Lanes)
            {
                var d = VellmarkMap.DistrictAt(lane[0]);
                for (int i = 0; i + 1 < lane.Length; i++)
                {
                    Vector2 a = lane[i], b = lane[i + 1]; float L = Vector2.Distance(a, b); Vector2 dir = (b - a) / L, nrm = new Vector2(-dir.y, dir.x);
                    for (float t = 4f; t < L - 4f; t += 11f)
                    {
                        var at = a + dir * t + nrm * 2.2f * (t % 22f < 11f ? 1f : -1f);
                        if (VellmarkMap.InWater(at) || Taken(at, 0.9f) || BoxHit(at, 1.2f, 1.2f, 0f, 0.3f)) continue;
                        if (d == District.GuildQuarter) kit.Banner(props, G(at), Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, rng.NextDouble() < 0.5 ? kit.banner : kit.bannerRed);
                        else if (d == District.CrownHill) kit.Tree(props, G(at), Rf(0.8f, 1.1f));
                        else if (d == District.Harbour || d == District.Rookery || d == District.Lowtown) kit.Crate(props, G(at), Rf(0, 360), rng.NextDouble() < 0.5);
                        else if (rng.NextDouble() < 0.4) kit.Bench(props, G(at), Mathf.Atan2(nrm.x, nrm.y) * Mathf.Rad2Deg + 180f);
                        taken.Add((at, 0.8f));
                    }
                }
                Spot("vm_lane_" + d + "_", G(Vector2.Lerp(lane[0], lane[lane.Length - 1], 0.5f)), 0f, 2);
            }
            // second pass: fill every block with houses packed back to back, each facing its nearest street
            var all = new List<Vector2[]>(VellmarkMap.Lanes); all.AddRange(VellmarkMap.MainStreets);
            {
                float minx = float.MaxValue, maxx = float.MinValue, minz = float.MaxValue, maxz = float.MinValue;
                foreach (var p in VellmarkMap.Wall) { minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); minz = Mathf.Min(minz, p.y); maxz = Mathf.Max(maxz, p.y); }
                for (int pass = 0; pass < 2; pass++)
                {
                float step = pass == 0 ? 5.5f : 3.8f;
                for (float z = minz; z < maxz; z += step) for (float x = minx + (pass == 0 ? 0f : 1.9f); x < maxx; x += step)
                {
                    var c = new Vector2(x + Rf(-1f, 1f), z + Rf(-1f, 1f));
                    var d = VellmarkMap.DistrictAt(c);
                    if (d == District.None || d == District.LanternGardens) continue;
                    if (pass == 1 && d == District.CrownHill) continue;
                    if (d == District.CrownHill && (Mathf.RoundToInt(x / step) + Mathf.RoundToInt(z / step)) % 2 != 0) continue;   // manors want room
                    float best = float.MaxValue; Vector2 toStreet = Vector2.down;
                    foreach (var s in all) { float dd = VellmarkMap.DistToPolyline(s, c, out var q, out _); if (dd < best) { best = dd; toStreet = (q - c).normalized; } }
                    float w, dep; int floors; string tier;
                    switch (d)
                    {
                        case District.CrownHill: w = Rf(9f, 12f); dep = Rf(8f, 10f); floors = 2; tier = "manor"; break;
                        case District.Rookery: w = Rf(3.4f, 5f); dep = Rf(3f, 4.2f); floors = 1; tier = "shack"; break;
                        case District.Lowtown: bool sh = rng.NextDouble() < 0.4; w = sh ? Rf(3.8f, 5f) : Rf(5f, 6.5f); dep = sh ? Rf(3.2f, 4.2f) : Rf(5.5f, 7f); floors = sh ? 1 : 2; tier = sh ? "shack" : "house"; break;
                        default: w = Rf(5f, 6.5f); dep = Rf(5.5f, 7.5f); floors = rng.Next(2, 4); tier = "house"; break;
                    }
                    if (pass == 1 && tier == "house") { w = Rf(4f, 5f); dep = Rf(4.5f, 5.5f); floors = 2; }
                    float yaw = Mathf.Atan2(-toStreet.x, -toStreet.y) * Mathf.Rad2Deg;
                    // try the street-facing yaw, then the grid-aligned ones
                    bool placed = false;
                    foreach (var y2 in new[] { yaw, 0f, 90f, 180f, 270f })
                    {
                        if (!Clear(c, w, dep, y2, d, 0.3f)) continue;
                        var pos = G(c);
                        if (tier == "manor") kit.Manor(parent, pos, y2, w, dep, floors, rng.NextDouble() < 0.3, "Manor");
                        else if (tier == "shack") kit.Shack(parent, pos, y2, w, dep);
                        else kit.BrickHouse(parent, pos, y2, w, dep, floors);
                        boxes.Add((c, w, dep, y2)); houses++; placed = true;
                        foreach (var (at, _) in kit.doors) { var wp = pos + Quaternion.Euler(0, y2, 0) * at; spots.Add(("vm_door_" + d + "_" + houses, new Vector3(wp.x, HeightAt(wp.x, wp.z), wp.z), y2 + 180f, false)); }
                        break;
                    }
                }
                }
            }
            Debug.Log("[Vellmark] houses: " + houses);
        }

        // ====================================================================== gardens, graveyard, statues

        static void BuildGardens()
        {
            var parent = new GameObject("Lantern Gardens").transform; parent.SetParent(root, false);
            var poly = VellmarkMap.Districts[District.LanternGardens];
            float minx = float.MaxValue, maxx = float.MinValue, minz = float.MaxValue, maxz = float.MinValue;
            foreach (var p in poly) { minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); minz = Mathf.Min(minz, p.y); maxz = Mathf.Max(maxz, p.y); }
            int trees = 0;
            for (int i = 0; i < 900 && trees < 60; i++)   // an open park, not a wood: the camera has to see through it
            {
                var p = new Vector2(Rf(minx, maxx), Rf(minz, maxz));
                if (!VellmarkMap.Inside(poly, p) || VellmarkMap.InWater(p) || VellmarkMap.RiverDist(p) < VellmarkMap.RiverWidth * 0.5f + 2.5f || Vector2.Distance(p, VellmarkMap.Pond) < VellmarkMap.PondRadius + 9f || Taken(p, 5f) || BoxHit(p, 3f, 3f, 0f, 0f)) continue;
                bool nearStreet = false; foreach (var s in VellmarkMap.MainStreets) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < 6f) nearStreet = true;
                if (nearStreet) continue;
                kit.Tree(parent, G(p), Rf(0.65f, 1.0f)); taken.Add((p, 3.5f)); trees++;
                if (trees % 6 == 0) { var bp = p + new Vector2(3f, 0); if (!Taken(bp, 1f) && !VellmarkMap.InWater(bp)) { kit.Bench(parent, G(bp), Rf(0, 360)); taken.Add((bp, 1f)); } }
            }
            // a lantern walk round the pond
            for (int i = 0; i < 8; i++) { float ang = i * 45f; var at = VellmarkMap.Pond + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * (VellmarkMap.PondRadius + 5f); if (VellmarkMap.InWater(at)) continue; kit.Lamp(parent, G(at), -ang + 90f, out var l); lamps.Add(l); taken.Add((at, 0.8f)); }
            Spot("vm_pond_", G(VellmarkMap.Pond + new Vector2(0, -VellmarkMap.PondRadius - 6f)), 0f, 4);
            Spot("vm_garden_", G(new Vector2(minx + 40f, (minz + maxz) / 2f - 10f)), 0f, 4);
        }

        static void BuildGraveyard()
        {
            var parent = new GameObject("Graveyard").transform; parent.SetParent(root, false);
            var g = LM("graveyard");
            for (int r = 0; r < 4; r++) for (int c = 0; c < 8; c++)
            {
                var at = g.at + new Vector2(-g.size.x / 2f + 2f + c * 3.6f, -g.size.y / 2f + 2f + r * 4.5f);
                if (VellmarkMap.InWater(at) || Taken(at, 0.5f)) continue;
                kit.Grave(parent, G(at), Rf(-8f, 8f)); taken.Add((at, 0.8f));
            }
            // the catacombs' entrance: a stone arch into the ground on the graveyard's east side
            kit.Plinth(parent, G(g.at + new Vector2(g.size.x / 2f + 3f, 0)), 0f, 4f, 3.5f, "Catacombs Entrance");
            taken.Add((g.at, Mathf.Max(g.size.x, g.size.y) * 0.6f));
            for (int i = 0; i < 6; i++) kit.Tree(parent, G(g.at + new Vector2(-g.size.x / 2f - 4f + (i % 2) * (g.size.x + 8f), -g.size.y / 2f + i * 6f)), 1.0f);
            Spot("vm_graveyard_", G(g.at), 0f, 2);
        }

        /// <summary>Stone figures: the four chapel sailors as the Avenue of Heroes' statues along Lantern Way, one with its face broken off; Aurelian Vane huge on the fountain.</summary>
        static void BuildStatues()
        {
            var parent = new GameObject("Statues").transform; parent.SetParent(root, false);
            var way = VellmarkMap.MainStreets[0];
            string[] figs = { "helmsman", "lookout", "gunner", "chaplain", "helmsman", "lookout" };
            string[] names = { "Corwin Hale", "Mira of the Reach", "Bran Oakhart", "(name chiselled off)", "Sela Thorn", "(the next legend)" };
            for (int i = 0; i < 6; i++)
            {
                float t = 0.15f + i * 0.14f; var a = way[0]; var b = way[way.Length - 1]; var p = Vector2.Lerp(a, b, t); var dir = (b - a).normalized; var nrm = new Vector2(-dir.y, dir.x);
                var at = p + nrm * (i % 2 == 0 ? 7f : -7f);
                if (Taken(at, 1.5f)) continue;
                var plinth = kit.Plinth(parent, G(at), 0f, 2.2f, 1.6f, "Statue - " + names[i]);
                if (i < 5)
                {
                    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Chapter5/Statue_" + figs[i] + ".fbx");
                    if (fbx != null)
                    {
                        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx); inst.transform.SetParent(plinth.transform, false);
                        inst.transform.localPosition = new Vector3(0, 1.6f, 0); inst.transform.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 90f : -90f, 0); inst.transform.localScale = Vector3.one * 1.15f;
                        if (i == 3) { var head = inst.transform.Find("V_st_chaplain_Mage_Head"); if (head != null) head.localScale = new Vector3(1f, 0.55f, 1f); }
                    }
                }
                taken.Add((at, 2f));
            }
            // Aurelian Vane: the helmsman figure three times life size over the fountain, in a different stone
            var vane = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Chapter5/Statue_helmsman.fbx");
            var column = kit.Plinth(parent, G(VellmarkMap.Statue) + Vector3.up * 2.9f, 0f, 3.4f, 5f, "Statue of High Sovereign Aurelian Vane");
            if (vane != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(vane); inst.transform.SetParent(column.transform, false);
                inst.transform.localPosition = new Vector3(0, 5f, 0); inst.transform.localRotation = Quaternion.Euler(0, 180f, 0); inst.transform.localScale = Vector3.one * 3.2f;
                var wheel = inst.transform.Find("st_helmsman_wheel"); if (wheel != null) wheel.gameObject.SetActive(false);
                foreach (var tr in inst.GetComponentsInChildren<Transform>()) if (tr.name.StartsWith("st_helmsman_spoke") || tr.name.StartsWith("st_helmsman_hub") || tr.name.StartsWith("st_helmsman_post")) tr.gameObject.SetActive(false);
            }
        }

        // ====================================================================== spawns and spots

        static void Spawn(string id, Vector2 at, float yaw)
        {
            var sp = new GameObject("Spawn - " + id).AddComponent<SpawnPoint>(); sp.id = id;
            sp.transform.position = new Vector3(at.x, HeightAt(at.x, at.y) + 0.1f, at.y); sp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static void BuildSpawns()
        {
            Spawn("gallery_vellmark", VellmarkMap.Statue + new Vector2(0, -16f), 0f);
            Spawn(GameSession.ArriveLoad, VellmarkMap.Quay, 90f);
        }

        /// <summary>A named spot (or a cluster of n spots around it, named id1..idn, roaming between each other).</summary>
        static void Spot(string id, Vector3 at, float yaw, int n)
        {
            if (n <= 1) { spots.Add((id, at, yaw, false)); return; }
            for (int i = 0; i < n; i++) { float ang = i * 360f / n; var off = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0, Mathf.Sin(ang * Mathf.Deg2Rad)) * (n >= 4 ? 5f : 2.5f); spots.Add((id + (i + 1), new Vector3(at.x + off.x, HeightAt(at.x + off.x, at.z + off.z), at.z + off.z), yaw, false)); }
        }

        // ====================================================================== the people

        static readonly List<NpcDefinition> people = new List<NpcDefinition>();

        static void BuildPeople()
        {
            people.Clear();
            var parent = new GameObject("Spots").transform; parent.SetParent(root, false);
            var made = new Dictionary<string, NpcSpot>();
            NpcSpot MakeSpot(string id, Vector3 at, float yaw)
            {
                if (made.TryGetValue(id, out var s)) return s;
                var go = new GameObject("Spot " + id); go.transform.SetParent(parent, false); go.transform.position = at + Vector3.up * 0.05f; go.transform.rotation = Quaternion.Euler(0, yaw, 0);
                s = go.AddComponent<NpcSpot>(); s.id = id; made[id] = s; return s;
            }
            foreach (var (id, at, yaw, _) in spots) MakeSpot(id, at, yaw);
            // clusters roam between their members (ids that end in a number share a prefix)
            var clusters = new Dictionary<string, List<NpcSpot>>();
            foreach (var kv in made)
            {
                string p = kv.Key.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
                if (p == kv.Key) continue;
                if (!clusters.TryGetValue(p, out var l)) { l = new List<NpcSpot>(); clusters[p] = l; }
                l.Add(kv.Value);
            }
            foreach (var kv in clusters) foreach (var s in kv.Value) { s.roam = kv.Value.ToArray(); s.stay = new Vector2(8f, 20f); }
            // door spots (homes) roam a little too: the house doors of a district share a cluster so townsfolk potter about their lane
            var doorsByDistrict = new Dictionary<string, List<NpcSpot>>();
            foreach (var kv in made) if (kv.Key.StartsWith("vm_door_")) { string d = kv.Key.Split('_')[2]; if (!doorsByDistrict.TryGetValue(d, out var l)) { l = new List<NpcSpot>(); doorsByDistrict[d] = l; } l.Add(kv.Value); }

            string Pick(IEnumerable<string> ids) { var l = new List<string>(ids); return l.Count > 0 ? l[rng.Next(l.Count)] : null; }
            string First(string prefix) { foreach (var k in made.Keys) if (k.StartsWith(prefix)) return k; return null; }
            List<string> Doors(District d) { var l = new List<string>(); foreach (var k in made.Keys) if (k.StartsWith("vm_door_" + d + "_")) l.Add(k); return l; }

            var dir = "Assets/_Game/Data/Npcs";
            int n = 0;
            NpcDefinition Add(string id, string name, string title, string visual, params object[] sched)
            {
                string path = dir + "/npc_c5_" + id + ".asset";
                var def = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
                if (def == null) { def = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(def, path); }
                def.id = "npc_c5_" + id; def.displayName = name; def.title = title; def.height = 1f;
                def.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_" + visual + ".prefab");
                var list = new List<ScheduleEntry>();
                for (int i = 0; i + 2 < sched.Length; i += 3) { var sp = (string)sched[i + 1]; if (sp == null) continue; list.Add(new ScheduleEntry { startHour = System.Convert.ToSingle(sched[i]), spot = sp, activity = (string)sched[i + 2] }); }
                def.schedule = list.ToArray(); EditorUtility.SetDirty(def); people.Add(def); n++;
                return def;
            }
            string sq = First("vm_square_"), quay = First("vm_quay_"), pier = First("vm_pier_"), fm = First("vm_fishmarket_"), pond = First("vm_pond_"), garden = First("vm_garden_"), grave = First("vm_graveyard_"), yard = First("vm_guild_yard"), gyard = First("vm_garrison_yard");
            // guards: gates, the square, the magistracy, patrolling the lanes
            Add("guard_north", "Guard", "City Guard", "guard", 6f, "gate_north_post", "on watch", 22f, gyard, "off duty");
            Add("guard_east", "Guard", "City Guard", "guard", 6f, "gate_east_post", "on watch", 22f, gyard, "off duty");
            Add("guard_south", "Guard", "City Guard", "guard", 6f, "gate_south_post", "on watch", 22f, gyard, "off duty");
            Add("guard_square", "Guard", "City Guard", "guard", 7f, sq, "keeping the peace", 23f, gyard, "off duty");
            Add("guard_magistracy", "Guard", "Magistracy Guard", "guard", 0f, "vm_magistracy_door", "guarding the Magistracy");
            Add("guard_hill", "Guard", "City Guard", "guard", 8f, First("vm_lane_CrownHill_"), "patrolling", 20f, gyard, "off duty");
            foreach (var g in VellmarkMap.Gates) { var inside = VellmarkMap.Inside(VellmarkMap.Wall, g.at + new Vector2(0, 10f)); MakeSpot("gate_" + g.id + "_post", G(g.at + (g.id == "east" ? new Vector2(-9f, 3f) : g.id == "north" ? new Vector2(3f, -9f) : new Vector2(3f, 9f))), g.yaw + 180f); }
            // the square: merchants at stalls, townsfolk, the bard, an official, a priest
            int stall = 0; foreach (var k in made.Keys) if (k.StartsWith("vm_stall_")) { Add("merchant_" + stall, new[] { "Hob Pennywort", "Marla Finch", "Dorrin Vale", "Isolde Crane", "Pell Marrow", "Wenna Tallow", "Gaspard Rook" }[stall % 7], "Merchant", stall % 2 == 0 ? "merchant" : "commoner_f", 7f, k, "selling", 20f, Pick(Doors(District.OldTown)), "at home"); stall++; }
            Add("bard", "Finnegan Lark", "Bard", "bard", 9f, "vm_bard_spot", "singing on the square", 21f, "vm_market_inn_door", "at the inn", 2f, Pick(Doors(District.Lowtown)), "asleep");
            Add("priest", "Father Orrin", "Priest of the Tides", "priest", 6f, "vm_cathedral_door", "at the cathedral", 22f, "vm_cathedral_door", "at prayer");
            Add("official", "Clerk Ambrose Pike", "Clerk of the Magistracy", "official", 8f, "vm_magistracy_door", "on the Magistracy's business", 12f, sq, "reading proclamations", 14f, "vm_magistracy_door", "at the Magistracy", 20f, Pick(Doors(District.CrownHill)), "at home");
            Add("lamplighter", "Old Tobin", "Lamplighter", "lamplighter", 18f, First("vm_lane_OldTown_"), "lighting the lamps", 19f, sq, "lighting the lamps", 20f, First("vm_lane_Harbour_"), "lighting the lamps", 22f, Pick(Doors(District.Lowtown)), "at home", 6f, Pick(Doors(District.Lowtown)), "asleep");
            // the harbour
            for (int i = 0; i < 4; i++) Add("sailor_" + i, new[] { "Jax", "Tomlin", "Ruddy Kell", "Bosun Marr" }[i], "Sailor", "sailor", 6f, i % 2 == 0 ? quay : pier, "working the quay", 19f, "vm_harbour_inn_door", "at the Drowned Gull", 1f, pier, "asleep on the pier");
            for (int i = 0; i < 3; i++) Add("fisher_" + i, new[] { "Old Nettie", "Cob Haddock", "Weylan" }[i], "Fisherman", "fisherman", 5f, i == 0 ? "vm_fishing_dock" : fm, i == 0 ? "fishing" : "at the fish market", 18f, Pick(Doors(District.Harbour)), "at home");
            // the guild quarter: adventurers in parties, the smith
            string[][] parties = { new[] { "warrior_m", "mage_m", "rogue_m" }, new[] { "warrior_f", "mage_f", "rogue_f" }, new[] { "warrior_b", "mage_m", "rogue_f" } };
            string[][] pnames = { new[] { "Sir Aldous Ferne", "Magister Quill", "Shade" }, new[] { "Brenna Steelhand", "Ysolde Ashvane", "Nix" }, new[] { "Grom Ironjaw", "Elder Mortlake", "Wren" } };
            for (int p = 0; p < 3; p++) for (int m = 0; m < 3; m++)
                Add("adv_" + p + "_" + m, pnames[p][m], new[] { "Warrior", "Mage", "Rogue" }[m] + " of the Guild", parties[p][m], 8f + p, yard, "at the guild", 12f + p * 2, p == 0 ? sq : p == 1 ? First("vm_lane_GuildQuarter_") : garden, "between quests", 19f, "vm_guild_inn_door", "at the Broken Blade", 1f, yard, "asleep at the guild");
            Add("smith", "Hagen Blackforge", "Smith", "smith", 6f, "vm_smithy_anvil", "at the anvil", 21f, Pick(Doors(District.GuildQuarter)), "at home");
            // crown hill: nobles strolling, a servant
            Add("noble_f", "Lady Seraphine Vane-Morrow", "Noblewoman", "noble_f", 10f, First("vm_lane_CrownHill_"), "taking the air", 14f, garden, "in the gardens", 18f, Pick(Doors(District.CrownHill)), "at home");
            Add("noble_m", "Lord Edric Hallow", "Nobleman", "noble_m", 9f, "vm_grand_hotel_door", "at the Sovereign", 13f, sq, "at the market", 17f, First("vm_lane_CrownHill_"), "strolling", 21f, Pick(Doors(District.CrownHill)), "at home");
            // townsfolk by district
            string[] mnames = { "Bertram", "Colm", "Dunstan", "Ewan", "Fergal", "Garth", "Hamish", "Idris", "Jory Pell", "Kester", "Lorcan", "Mungo", "Niall", "Osric", "Piran" };
            string[] fnames = { "Agnes", "Bridie", "Cerys", "Dilys", "Enid", "Ffion", "Gwen", "Hester", "Ione", "Jenna", "Kerra", "Lowenna", "Morwen", "Nessa", "Olwen" };
            int mi = 0, fi = 0;
            void Folk(District d, int count, string role, string visualM, string visualF, string dayA, string dayB, string act)
            {
                var doors = Doors(d); if (doors.Count == 0) return;
                for (int i = 0; i < count; i++)
                {
                    bool f = i % 2 == 1; string nm = f ? fnames[(fi++) % fnames.Length] : mnames[(mi++) % mnames.Length];
                    string home = doors[rng.Next(doors.Count)];
                    Add(d.ToString().ToLower() + "_" + role + "_" + i, nm, role, f ? visualF : visualM, 7f + i % 3, i % 2 == 0 ? dayA : dayB, act, 13f, home, "at home", 15f, First("vm_lane_" + d + "_") ?? dayA, "about the lane", 20f, home, "at home");
                }
            }
            Folk(District.OldTown, 6, "Townsperson", "commoner_m", "commoner_f", sq, First("vm_lane_OldTown_"), "at the market");
            Folk(District.Harbour, 4, "Dockhand", "commoner_m", "commoner_f", quay, First("vm_lane_Harbour_"), "on the quay");
            Folk(District.GuildQuarter, 3, "Townsperson", "commoner_m", "commoner_f", First("vm_lane_GuildQuarter_"), yard, "about the quarter");
            Folk(District.Lowtown, 6, "Townsperson", "commoner_m", "commoner_f", First("vm_lane_Lowtown_"), grave, "about Lowtown");
            Folk(District.Rookery, 5, "Beggar", "beggar", "beggar", First("vm_lane_Rookery_"), "vm_blackmarket_door", "in the Rookery");
            Add("dealer", "Silas Crake", "Dealer", "dealer", 10f, "vm_blackmarket_door", "dealing", 3f, Pick(Doors(District.Rookery)), "gone to ground");
            Add("beggar_square", "Tam", "Beggar", "beggar", 8f, sq, "begging", 22f, Pick(Doors(District.Rookery)), "in the Rookery");
            Add("walker_gardens", "Maud", "Townsperson", "commoner_f", 9f, pond, "by the pond", 17f, garden, "walking", 21f, Pick(Doors(District.OldTown)), "at home");
            AssetDatabase.SaveAssets();
            Debug.Log("[Vellmark] people: " + n + ", spots: " + made.Count);
        }
    }
}
