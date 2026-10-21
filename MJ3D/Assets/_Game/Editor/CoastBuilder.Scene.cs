using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Desert;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Builds Coast.unity, the Saltreach graybox: a 520 × 360 m terrain (the dune you arrive on in the south, the
    /// town on its slope, the quay and the bay in the north, cliffs and a cove in the west, the lighthouse on its
    /// breakwater in the east), the sea, the walled town-hall square (fountain, fire, the town hall), walk-in
    /// houses dressed with Kenney wall tiles, piers with fishing spots, wrecks and the moored ship (Blender models,
    /// Art/Saltreach), dead lamp posts, finds (SaltStash), the chapel and cemetery, very dark nights, NavMesh.
    /// </summary>
    public static partial class CoastBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/Coast.unity";
        const string SceneDir = "Assets/_Game/Scenes/Coast";
        const string MatDir = "Assets/_Game/Materials/Coast";
        const string Art = "Assets/_Game/Art/Saltreach/";
        const float HalfX = 260f, HalfZ = 180f, TerrainHeight = 60f, BaseY = 15f;

        static int groundLayer, wallLayer, interactLayer;
        static Material mPlaster, mPlasterDark, mStone, mRoof, mRoofDark, mPlanks, mWood, mDark, mSea, mGlass, mWaterClear, mQuay, mIron, mGrave;
        static Transform root;
        static readonly List<Light> lamps = new List<Light>();

        [MenuItem("Ashvale/Build Coast Scene")]
        public static void BuildScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Coast] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            lamps.Clear(); weathered.Clear();
            MakeMaterials();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // light: pretty days, very dark nights
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.4f; sun.color = new Color(1f, 0.96f, 0.9f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.5f, 0.54f, 0.6f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = -30f;
            dso.FindProperty("dayIntensity").floatValue = 1.45f;
            dso.FindProperty("noonColor").colorValue = new Color(1f, 0.97f, 0.9f);
            dso.FindProperty("lowSunColor").colorValue = new Color(1f, 0.6f, 0.42f);
            dso.FindProperty("moonColor").colorValue = new Color(0.45f, 0.55f, 0.85f);
            dso.FindProperty("moonIntensity").floatValue = 0.035f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.5f, 0.55f, 0.62f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.012f, 0.016f, 0.03f);
            dso.FindProperty("skyDay").colorValue = new Color(0.62f, 0.75f, 0.86f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.8f, 0.55f, 0.45f);
            dso.FindProperty("skyNight").colorValue = new Color(0.008f, 0.012f, 0.025f);
            dso.FindProperty("fogStart").floatValue = 45f;
            dso.FindProperty("fogEnd").floatValue = 190f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            var rootGo = new GameObject("Saltreach");
            root = rootGo.transform;
            var surface = rootGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = (1 << groundLayer) | (1 << wallLayer);

            var terrain = BuildTerrain(root);
            BuildSea(root);
            BuildQuay();
            BuildSquare();
            BuildHouses();
            BuildPiers();
            BuildShips();
            BuildLighthouse();
            BuildChapel();
            BuildCove();
            BuildFinds();
            BuildScatter(terrain);

            var lp = dso.FindProperty("lamps");
            lp.arraySize = lamps.Count;
            for (int i = 0; i < lamps.Count; i++) lp.GetArrayElementAtIndex(i).objectReferenceValue = lamps[i];
            dso.ApplyModifiedPropertiesWithoutUndo();

            var mgr = new GameObject("Coast Manager");
            mgr.AddComponent<CoastManager>();
            mgr.AddComponent<CoastWeather>();

            Spawn(GameSession.ArriveChapter3, SaltreachMap.DuneCrest, 0f);
            Spawn("gallery_coast", SaltreachMap.WakeSpot, 0f);
            Spawn(GameSession.ArriveCoastRespawn, SaltreachMap.WakeSpot, 0f);

            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Coast");
            string navPath = SceneDir + "/NavMesh-Coast.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Coast] scene built: " + ScenePath);
        }

        static void Spawn(string id, Vector3 at, float yaw)
        {
            var sp = new GameObject("Spawn - " + id).AddComponent<SpawnPoint>();
            sp.id = id;
            sp.transform.position = new Vector3(at.x, HeightAt(at.x, at.z) + 0.1f, at.z);
            sp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // ====================================================================== terrain

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>World height of the ground (sea floor included) at x, z.</summary>
        public static float HeightAt(float x, float z)
        {
            // the town strip: street level 0 at the quay, rising gently up the old town's slope
            float h = z < -5f ? (-5f - z) * 0.12f : 0f;
            // the dune beyond the town, the crest where Chapter III begins
            if (z < -48f)
            {
                float dune = Mathf.Lerp(5.2f, 17f, Smooth(-48f, -116f, z));
                if (z < -120f) dune = Mathf.Lerp(17f, 9f, Smooth(-120f, -180f, z));
                float n = (Mathf.PerlinNoise(x * 0.025f + 3f, z * 0.025f) - 0.5f) * 4f * Smooth(-55f, -80f, z);
                h = Mathf.Max(h, dune + n);
            }
            // west: cliffs (with a gap down to the cove), east: a rocky headland
            float west = Smooth(-148f, -166f, x);
            float cliff = 13f + (Mathf.PerlinNoise(x * 0.05f, z * 0.05f) - 0.5f) * 4f;
            float coveCut = Smooth(18f, 34f, z) * (1f - Smooth(-200f, -212f, x));   // the cove opens north of z 25 between the cliffs
            h = Mathf.Lerp(h, Mathf.Lerp(cliff, 0.3f, coveCut), west);
            float east = Smooth(150f, 170f, x);
            h = Mathf.Lerp(h, Mathf.Max(h, 6f + Mathf.PerlinNoise(x * 0.04f, z * 0.04f) * 3f), east * (1f - Smooth(40f, 60f, z)));
            // the sea: the quay wall drops straight down; the cove has a sandy beach that slopes into the water
            float seaStart = SaltreachMap.QuayZ;
            if (x < -150f) seaStart = 40f + (x + 150f) * -0.15f;   // the cove beach
            if (z > seaStart)
            {
                bool beach = x < -150f;
                float depth = beach ? -(z - seaStart) * 0.25f - 0.2f : -4f - (z - seaStart) * 0.12f;
                h = Mathf.Min(h, Mathf.Max(-14f, depth));
            }
            return h;
        }

        static Terrain BuildTerrain(Transform parent)
        {
            var data = new TerrainData();
            const int res = 513;
            data.heightmapResolution = res;
            data.size = new Vector3(HalfX * 2f, TerrainHeight, HalfZ * 2f);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = -HalfX + ix / (float)(res - 1) * HalfX * 2f, z = -HalfZ + iz / (float)(res - 1) * HalfZ * 2f;
                    h[iz, ix] = Mathf.Clamp01((HeightAt(x, z) + BaseY) / TerrainHeight);
                }
            data.SetHeights(0, 0, h);
            var sand = Layer("CoastSand", "Desert/Sand", 6f, new Color(0.85f, 0.85f, 0.82f));
            var cobble = Layer("CoastCobble", "Town/Cobble", 4f, new Color(0.75f, 0.78f, 0.82f));
            var grass = Layer("CoastGrass", "Town/Grass", 6f, new Color(0.72f, 0.8f, 0.7f));
            var rock = Layer("CoastRock", "Desert/DesertRock", 9f, new Color(0.62f, 0.64f, 0.68f));
            var dirt = Layer("CoastDirt", "Town/Dirt", 5f, new Color(0.7f, 0.68f, 0.66f));
            data.terrainLayers = new[] { sand, cobble, grass, rock, dirt };
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Coast");
            AssetDatabase.DeleteAsset(SceneDir + "/Terrain-Coast.asset");
            AssetDatabase.CreateAsset(data, SceneDir + "/Terrain-Coast.asset");
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Ground";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-HalfX, -BaseY, -HalfZ);
            go.layer = groundLayer;
            var terrain = go.GetComponent<Terrain>();
            Paint(data);
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm != null) terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 400f;
            return terrain;
        }

        /// <summary>Sand on the dunes and the sea floor, cobbles and dirt in town, grass patches, rock on the steep.</summary>
        static void Paint(TerrainData data)
        {
            const int ar = 256;
            data.alphamapResolution = ar;
            var al = new float[ar, ar, 5];
            for (int iz = 0; iz < ar; iz++)
                for (int ix = 0; ix < ar; ix++)
                {
                    float nx = ix / (ar - 1f), nz = iz / (ar - 1f);
                    float x = -HalfX + nx * HalfX * 2f, z = -HalfZ + nz * HalfZ * 2f;
                    float steep = data.GetSteepness(nx, nz);
                    float y = HeightAt(x, z);
                    float w0 = 0f, w1 = 0f, w2 = 0f, w3 = 0f, w4 = 0f;
                    bool town = z > -46f && z < 53f && x > -150f && x < 152f;
                    if (y < -0.4f) w0 = 1f;                                      // sea floor and beach: sand
                    else if (town)
                    {
                        float n = Mathf.PerlinNoise(x * 0.08f, z * 0.08f);
                        bool street = Mathf.Abs(x) < 4f || Mathf.Abs(z - 44f) < 9f || Mathf.Abs(z + 8f) < 3f || Mathf.Abs(z + 28f) < 3f;
                        if (street) { w1 = 0.8f; w4 = 0.2f; }
                        else if (n > 0.55f) { w2 = 0.6f; w4 = 0.4f; }
                        else { w4 = 0.6f; w1 = 0.4f; }
                    }
                    else if (z < -46f) { w0 = 1f; if (Mathf.PerlinNoise(x * 0.05f, z * 0.05f) > 0.62f) { w2 = 0.5f; w0 = 0.5f; } }
                    else { w2 = 0.7f; w4 = 0.3f; }
                    float rk = Mathf.Clamp01((steep - 30f) / 12f);
                    float k = 1f - rk;
                    al[iz, ix, 0] = w0 * k; al[iz, ix, 1] = w1 * k; al[iz, ix, 2] = w2 * k; al[iz, ix, 3] = w3 * k + rk; al[iz, ix, 4] = w4 * k;
                }
            data.SetAlphamaps(0, 0, al);
            EditorUtility.SetDirty(data);
        }

        static TerrainLayer Layer(string name, string tex, float tile, Color tint)
        {
            string p = MatDir + "/" + name + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Albedo.png");
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Normal.png");
            l.tileSize = new Vector2(tile, tile);
            l.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f);
            l.normalScale = 0.8f;
            EditorUtility.SetDirty(l);
            return l;
        }

        // ====================================================================== materials and helpers

        static Material Mat(string name, Color c, float smooth = 0.15f, string tex = null, float metal = 0f)
        {
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "Coast");
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                var a = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Albedo.png");
                var n = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Textures/" + tex + "_Normal.png");
                if (a != null) m.SetTexture("_BaseMap", a);
                if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Transparent(string name, Color c, float smooth)
        {
            var m = Mat(name, c, smooth);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            return m;
        }

        static void MakeMaterials()
        {
            mPlaster = Mat("Weathered Plaster", new Color(0.78f, 0.8f, 0.82f), 0.1f, "Town/Plaster");
            mPlasterDark = Mat("Salt-stained Plaster", new Color(0.62f, 0.66f, 0.7f), 0.1f, "Town/Plaster");
            mStone = Mat("Sea Stone", new Color(0.62f, 0.65f, 0.68f), 0.2f, "Town/StoneWall");
            mQuay = Mat("Quay Flagstone", new Color(0.66f, 0.68f, 0.7f), 0.25f, "Town/Flagstone");
            mRoof = Mat("Slate Roof", new Color(0.36f, 0.42f, 0.5f), 0.3f, "Town/Roof_Shingles");
            mRoofDark = Mat("Old Slate Roof", new Color(0.28f, 0.3f, 0.34f), 0.3f, "Town/Roof_Shingles");
            mPlanks = Mat("Grey Planks", new Color(0.62f, 0.58f, 0.52f), 0.15f, "Town/FloorPlanks");
            mWood = Mat("Driftwood", new Color(0.42f, 0.36f, 0.3f), 0.1f, "Town/Timber");
            mDark = Mat("Dark Doorway", new Color(0.02f, 0.02f, 0.025f), 0f);
            mIron = Mat("Rusted Iron", new Color(0.32f, 0.26f, 0.22f), 0.35f, null, 0.5f);
            mGrave = Mat("Grave Stone", new Color(0.55f, 0.57f, 0.58f), 0.15f);
            mSea = Transparent("Sea", new Color(0.1f, 0.24f, 0.3f, 0.86f), 0.92f);
            mSea.SetFloat("_Metallic", 0.15f);
            mGlass = Transparent("Lamp Glass", new Color(0.65f, 0.75f, 0.8f, 0.35f), 0.95f);
            mWaterClear = Transparent("Fountain Water", new Color(0.3f, 0.5f, 0.55f, 0.7f), 0.95f);
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, float yaw = 0f, bool collide = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f); g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); else g.layer = layer;
            if (m != null && m.GetTexture("_BaseMap") != null) g.AddComponent<WorldTiling>();
            g.isStatic = true;
            return g;
        }

        static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collide = false, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name; g.transform.SetParent(parent, false);
            g.transform.position = pos; g.transform.localScale = size;
            if (euler.HasValue) g.transform.rotation = Quaternion.Euler(euler.Value);
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Object.DestroyImmediate(g.GetComponent<Collider>()); else g.layer = wallLayer;
            g.isStatic = true;
            return g;
        }

        /// <summary>A Blender model from Art/Saltreach at its real size (null if the file is missing).</summary>
        static GameObject Model(string file, Transform parent, Vector3 pos, float yaw, bool collider, float scale = 1f, Vector3? tilt = null)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Art + file + ".fbx");
            if (src == null) { Debug.LogWarning("[Coast] missing model " + file); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(tilt.HasValue ? tilt.Value.x : 0f, yaw, tilt.HasValue ? tilt.Value.z : 0f);
            go.transform.localScale = Vector3.one * scale;
            go.isStatic = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                r.gameObject.isStatic = true;
                string n = r.gameObject.name;
                if (n.EndsWith("_Glass") || n.EndsWith("_Lens")) r.sharedMaterial = mGlass;
                else if (n.EndsWith("_Water")) r.sharedMaterial = mWaterClear;
            }
            if (collider)
            {
                var b = Bounds(go);
                var c = go.AddComponent<BoxCollider>();
                c.center = go.transform.InverseTransformPoint(b.center);
                var s = go.transform.lossyScale;
                c.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
                if (Mathf.Abs(yaw % 90f) > 1f) c.size = new Vector3(c.size.x * 0.75f, c.size.y, c.size.z * 0.75f);   // a rotated AABB is too big
                go.layer = wallLayer;
            }
            return go;
        }

        static Bounds Bounds(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero); bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static Vector3 G(float x, float z, float up = 0f) => new Vector3(x, HeightAt(x, z) + up, z);

        static Transform Group(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }

        // ====================================================================== sea and quay

        static void BuildSea(Transform parent)
        {
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(parent, false);
            sea.transform.position = new Vector3(0f, SaltreachMap.SeaLevel, 160f);
            sea.transform.localScale = new Vector3(120f, 1f, 30f);   // 1200 × 300 m
            sea.GetComponent<Renderer>().sharedMaterial = mSea;
            sea.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // the hero never wades in: nothing under the waterline is walkable
            var vol = new GameObject("No Walking In The Sea").AddComponent<NavMeshModifierVolume>();
            vol.transform.SetParent(parent, false);
            vol.transform.position = new Vector3(0f, -10.5f, 120f);
            vol.size = new Vector3(1200f, 19f, 300f);
            vol.area = 1;
        }

        static void BuildQuay()
        {
            var q = Group("Quay");
            // the quay: flagstones along the whole harbour, the wall face dropping into the water
            Box("Quay Floor", q, new Vector3(0f, -0.15f, 46f), new Vector3(300f, 0.3f, 12f), mQuay, groundLayer);
            Box("Quay Wall", q, new Vector3(0f, -2.4f, SaltreachMap.QuayZ + 0.4f), new Vector3(300f, 4.8f, 0.8f), mStone, wallLayer);
            Box("Quay Edge", q, new Vector3(0f, 0.08f, SaltreachMap.QuayZ - 0.1f), new Vector3(300f, 0.16f, 0.6f), mStone, wallLayer, 0f, false);
            // a low invisible kerb so nobody walks off the quay where there's no pier
            // dead lamp posts along the quay (the lamps are out: the town is dark)
            for (float x = -138f; x <= 140f; x += 22f)
                if (Mathf.Abs(x) > 6f) Model("SR_Lantern_Post", q, new Vector3(x, 0f, 41f), 180f, false);
            // bollards and clutter
            var rng = new System.Random(11);
            for (float x = -140f; x <= 140f; x += 9f)
            {
                if (rng.NextDouble() < 0.4) Cyl("Bollard", q, new Vector3(x, 0.35f, 51.2f), new Vector3(0.45f, 0.35f, 0.45f), mIron, true);
                double r = rng.NextDouble();
                Vector3 p = new Vector3(x + (float)rng.NextDouble() * 5f, 0f, 43f + (float)rng.NextDouble() * 7f);
                if (Mathf.Abs(p.x) < 8f) continue;
                if (r < 0.15) Model("SR_Barrel", q, p, (float)rng.NextDouble() * 360f, true);
                else if (r < 0.25) Model("SR_Crate", q, p, (float)rng.NextDouble() * 90f, true);
                else if (r < 0.32) Model("SR_CrateBroken", q, p, (float)rng.NextDouble() * 360f, false);
                else if (r < 0.38) Model("SR_LobsterPot", q, p, (float)rng.NextDouble() * 360f, false);
                else if (r < 0.42) Model("SR_Barrel_Fish", q, p, (float)rng.NextDouble() * 360f, true);
            }
            Model("SR_FishNet", q, new Vector3(-40f, 0f, 43.5f), 0f, true);
            Model("SR_FishNet", q, new Vector3(64f, 0f, 43.5f), 10f, true);
            // cranes on the east quay
            for (int i = 0; i < 2; i++)
            {
                float x = 96f + i * 22f;
                Box("Crane Post", q, new Vector3(x, 4.5f, 49f), new Vector3(0.6f, 9f, 0.6f), mWood, wallLayer);
                Box("Crane Arm", q, new Vector3(x, 8.6f, 52f), new Vector3(0.4f, 0.4f, 7f), mWood, 0, 0f, false);
                Box("Crane Brace", q, new Vector3(x, 7.2f, 50.5f), new Vector3(0.25f, 0.25f, 3.6f), mWood, 0, 0f, false).transform.rotation = Quaternion.Euler(-40f, 0f, 0f);
                Cyl("Crane Rope", q, new Vector3(x, 6.5f, 55f), new Vector3(0.04f, 2.1f, 0.04f), mIron);
                Box("Crane Hook Crate", q, new Vector3(x, 4.1f, 55f), new Vector3(1f, 1f, 1f), mWood, 0, 20f, false);
            }
            // warehouses (closed) on the east quay
            for (int i = 0; i < 2; i++) Warehouse(q, new Vector3(100f + i * 24f, 0f, 33f));
            // the fishing spot on the quay right by the square
            Fishing(q, new Vector3(12f, 0f, 51.4f), 0f, "the quay", 6f);
        }

        static void Warehouse(Transform parent, Vector3 c)
        {
            var w = new GameObject("Warehouse").transform; w.SetParent(parent, false); w.position = c;
            Box("Body", w, c + new Vector3(0f, 3.5f, 0f), new Vector3(18f, 7f, 12f), mPlasterDark, wallLayer);
            Box("Plinth", w, c + new Vector3(0f, -0.8f, 0f), new Vector3(18.4f, 1.6f, 12.4f), mStone, wallLayer, 0f, false);
            var roof = Box("Roof", w, c + new Vector3(0f, 7.6f, 0f), new Vector3(18.8f, 1.2f, 12.8f), mRoofDark, 0, 0f, false);
            Box("Big Door", w, c + new Vector3(0f, 2.4f, 6.05f), new Vector3(5f, 4.8f, 0.15f), mWood, 0, 0f, false);
            Box("Bar", w, c + new Vector3(0f, 2.4f, 6.15f), new Vector3(5.4f, 0.3f, 0.12f), mIron, 0, 0f, false);
            var d = Box("Sign", w, c + new Vector3(0f, 2.4f, 6.4f), new Vector3(5.4f, 4.8f, 0.6f), mDark, interactLayer, 0f, true);
            d.GetComponent<Renderer>().enabled = false;
            var door = d.AddComponent<Doorway>(); door.kind = Doorway.Kind.Message; door.range = 3f;
            door.message = "The warehouse doors are chained shut — from the inside. Something scraped long grooves into the wood around the lock.";
        }

        static void Fishing(Transform parent, Vector3 at, float yaw, string label, float cast)
        {
            var go = new GameObject("Fishing Spot - " + label);
            go.transform.SetParent(parent, false);
            go.transform.position = at; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = interactLayer;
            var c = go.AddComponent<BoxCollider>(); c.center = new Vector3(0f, 0.6f, 0.6f); c.size = new Vector3(2.4f, 1.2f, 1.6f);
            var f = go.AddComponent<FishingSpot>(); f.label = label; f.castDistance = cast;
            // a small marker: a coil of rope and a bucket
            Cyl("Bucket", go.transform, at + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0.8f, 0.2f, -0.3f), new Vector3(0.35f, 0.2f, 0.35f), mWood);
        }

        // ====================================================================== the square

        static void BuildSquare()
        {
            var s = Group("Town Square");
            Vector3 c = SaltreachMap.SquareCenter;
            float hx = SaltreachMap.SquareHalf.x, hz = SaltreachMap.SquareHalf.y;
            float north = c.z + hz, south = c.z - hz;
            Box("Square Paving", s, new Vector3(c.x, -0.12f, c.z), new Vector3(hx * 2f, 0.3f, hz * 2f), mQuay, groundLayer);
            // walls with two gates: south (the road up to the old town) and east (to the quay)
            float wh = 3.6f, th = 0.8f;
            void Wall(string n, Vector3 a, Vector3 b)
            {
                Vector3 mid = (a + b) * 0.5f, d = b - a;
                Box(n, s, new Vector3(mid.x, wh / 2f - 0.3f, mid.z), new Vector3(Mathf.Max(th, Mathf.Abs(d.x) + th), wh, Mathf.Max(th, Mathf.Abs(d.z) + th)), mStone, wallLayer);
                Box(n + " Cap", s, new Vector3(mid.x, wh - 0.2f, mid.z), new Vector3(Mathf.Max(th, Mathf.Abs(d.x) + th) + 0.2f, 0.25f, Mathf.Max(th, Mathf.Abs(d.z) + th) + 0.2f), mStone, 0, 0f, false);
            }
            float th2 = SaltreachMap.TownHallHalf.x;
            Wall("Wall N-W", new Vector3(-hx, 0f, north), new Vector3(-th2, 0f, north));
            Wall("Wall N-E", new Vector3(th2, 0f, north), new Vector3(hx, 0f, north));
            Wall("Wall W", new Vector3(-hx, 0f, south), new Vector3(-hx, 0f, north));
            Wall("Wall E-1", new Vector3(hx, 0f, south), new Vector3(hx, 0f, c.z - 1f));
            Wall("Wall E-2", new Vector3(hx, 0f, c.z + 4.5f), new Vector3(hx, 0f, north));
            Wall("Wall S-W", new Vector3(-hx, 0f, south), new Vector3(-2.8f, 0f, south));
            Wall("Wall S-E", new Vector3(2.8f, 0f, south), new Vector3(hx, 0f, south));
            Gate(s, new Vector3(0f, 0f, south), 0f);
            Gate(s, new Vector3(hx, 0f, c.z + 1.75f), 90f);

            // the fountain: drink, and fill the waterskin
            var f = Model("SR_Fountain", s, SaltreachMap.Fountain, 0f, true);
            if (f == null) f = Cyl("Fountain", s, SaltreachMap.Fountain + Vector3.up * 0.4f, new Vector3(3.6f, 0.4f, 3.6f), mStone, true);
            var ws = new GameObject("Fountain Water Source");
            ws.transform.SetParent(s, false); ws.transform.position = SaltreachMap.Fountain + Vector3.up * 0.8f; ws.layer = interactLayer;
            var wc = ws.AddComponent<SphereCollider>(); wc.radius = 2.1f;
            var w = ws.AddComponent<WaterSource>(); w.label = "the fountain"; w.range = 3.4f;

            // the fire pit: cooking
            var fire = Model("SR_FirePit", s, SaltreachMap.FirePit, 30f, false);
            var fp = new GameObject("Square Fire");
            fp.transform.SetParent(s, false); fp.transform.position = SaltreachMap.FirePit; fp.layer = interactLayer;
            var fc = fp.AddComponent<BoxCollider>(); fc.center = new Vector3(0f, 0.5f, 0f); fc.size = new Vector3(2f, 1f, 1.6f);
            var sp = fp.AddComponent<ServicePoint>(); sp.serviceId = ServicePoint.SquareFire; sp.range = 2.8f;
            var ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ember.GetComponent<Collider>());
            ember.name = "Embers"; ember.transform.SetParent(fp.transform, false);
            ember.transform.localPosition = new Vector3(0f, 0.25f, 0f); ember.transform.localScale = new Vector3(0.7f, 0.25f, 0.7f);
            var em = Mat("Embers", new Color(1f, 0.45f, 0.12f), 0.3f); em.EnableKeyword("_EMISSION"); em.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.12f) * 3f);
            ember.GetComponent<Renderer>().sharedMaterial = em;
            var lg = new GameObject("Fire Light"); lg.transform.SetParent(fp.transform, false); lg.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 14f; l.intensity = 2f; l.shadows = LightShadows.Soft;
            ember.AddComponent<FireFlicker>().fireLight = l;

            // benches, barrels, a cart
            Box("Bench", s, new Vector3(11.5f, 0.25f, -2.5f), new Vector3(2.2f, 0.5f, 0.6f), mWood, wallLayer, 20f);
            Box("Bench", s, new Vector3(4.5f, 0.25f, -3.2f), new Vector3(2.2f, 0.5f, 0.6f), mWood, wallLayer, -15f);
            Model("SR_Barrel", s, new Vector3(-16.5f, 0f, 18f), 0f, true);
            Model("SR_Barrel", s, new Vector3(-15.4f, 0f, 18.6f), 40f, true);
            Model("SR_Crate", s, new Vector3(16.6f, 0f, -6.5f), 12f, true);
            Model("SR_CrateBroken", s, new Vector3(-14f, 0f, -6f), 60f, false);

            TownHall(s);
        }

        static void Gate(Transform parent, Vector3 at, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            foreach (float side in new[] { -1f, 1f })
                Box("Gate Pillar", parent, at + q * new Vector3(side * 3.1f, 2.1f, 0f), new Vector3(1.1f, 4.6f, 1.1f), mStone, wallLayer, yaw);
            Box("Gate Lintel", parent, at + q * new Vector3(0f, 4.2f, 0f), new Vector3(7.2f, 0.7f, 1f), mStone, 0, yaw, false);
            // the iron gate leaves hang open, rusted in place
            foreach (float side in new[] { -1f, 1f })
                Box("Gate Leaf", parent, at + q * new Vector3(side * 2.6f, 1.5f, -1.1f), new Vector3(0.08f, 3f, 2.2f), mIron, 0, yaw + side * 8f, false);
        }

        static void TownHall(Transform parent)
        {
            Vector3 c = SaltreachMap.TownHall;
            float w = SaltreachMap.TownHallHalf.x * 2f, d = SaltreachMap.TownHallHalf.y * 2f;
            var bi = Shell(parent, "Town Hall", c, 0f, w, d, 5f, mPlaster, mRoofDark, 2.8f, true);
            var t = bi.transform;
            // inside: a long table, benches, a notice board, a cold hearth; the tent goes up on the west side
            Box("Long Table", t, t.TransformPoint(new Vector3(3f, 0.45f, 1f)), new Vector3(1.4f, 0.9f, 5f), mWood, wallLayer);
            Box("Bench", t, t.TransformPoint(new Vector3(1.8f, 0.25f, 1f)), new Vector3(0.5f, 0.5f, 4.6f), mWood, wallLayer);
            Box("Bench", t, t.TransformPoint(new Vector3(4.2f, 0.25f, 1f)), new Vector3(0.5f, 0.5f, 4.6f), mWood, wallLayer);
            Box("Notice Board", t, t.TransformPoint(new Vector3(0f, 2.1f, d / 2f - 0.5f)), new Vector3(2.6f, 1.6f, 0.12f), mWood, 0, 0f, false);
            for (int i = 0; i < 5; i++) Box("Notice", t, t.TransformPoint(new Vector3(-0.9f + i * 0.45f, 2.1f + (i % 2) * 0.3f, d / 2f - 0.57f)), new Vector3(0.32f, 0.42f, 0.02f), Mat("Paper", new Color(0.85f, 0.8f, 0.68f)), 0, 0f, false);
            Box("Cold Hearth", t, t.TransformPoint(new Vector3(-w / 2f + 0.9f, 1f, 2f)), new Vector3(1f, 2f, 2.4f), mStone, wallLayer);
            var tent = new GameObject("Tent Spot (camp kit)"); tent.transform.SetParent(t, false); tent.transform.position = SaltreachMap.TentSpot;
            var pl = new GameObject("Hall Light"); pl.transform.SetParent(t, false); pl.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            var l = pl.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.6f, 0.68f, 0.8f); l.intensity = 0.35f; l.range = 12f; l.shadows = LightShadows.None;   // grey light through the high windows
        }

        // ====================================================================== houses

        /// <summary>
        /// A walk-in house shell (like the Chapter I shops): walls with a door gap on the local -z face, floor, roof
        /// and ceiling that hide while the hero is inside, Kenney wall tiles (windows, doors) on the outside.
        /// </summary>
        static BuildingInterior Shell(Transform parent, string name, Vector3 c, float yaw, float w, float d, float h, Material wallM, Material roofM, float gap, bool dress)
        {
            const float Th = 0.4f, DoorH = 2.8f;
            float y = c.y;
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = new Vector3(c.x, y, c.z);
            t.rotation = Quaternion.Euler(0f, yaw, 0f);
            var walls = new List<Renderer>(); var normals = new List<Vector3>();
            void Part(string n, Vector3 pos, Vector3 sz, Vector3 normal)
            {
                var g = Box(n, t, t.TransformPoint(pos), sz, wallM, wallLayer, yaw);
                walls.Add(g.GetComponent<Renderer>()); normals.Add(normal);
            }
            Part("Wall Back", new Vector3(0f, h / 2f, d / 2f - Th / 2f), new Vector3(w, h, Th), Vector3.forward);
            Part("Wall Left", new Vector3(-w / 2f + Th / 2f, h / 2f, 0f), new Vector3(Th, h, d - 2f * Th), Vector3.left);
            Part("Wall Right", new Vector3(w / 2f - Th / 2f, h / 2f, 0f), new Vector3(Th, h, d - 2f * Th), Vector3.right);
            float seg = (w - gap) / 2f;
            Part("Wall Front L", new Vector3(-w / 2f + seg / 2f, h / 2f, -d / 2f + Th / 2f), new Vector3(seg, h, Th), Vector3.back);
            Part("Wall Front R", new Vector3(w / 2f - seg / 2f, h / 2f, -d / 2f + Th / 2f), new Vector3(seg, h, Th), Vector3.back);
            Part("Lintel", new Vector3(0f, DoorH + (h - DoorH) / 2f, -d / 2f + Th / 2f), new Vector3(gap, h - DoorH, Th), Vector3.back);
            Box("Floor", t, t.TransformPoint(new Vector3(0f, 0.05f, 0f)), new Vector3(w - 0.1f, 0.1f, d - 0.1f), mPlanks, groundLayer, yaw);
            Box("Plinth", t, t.TransformPoint(new Vector3(0f, -1f, 0f)), new Vector3(w + 0.3f, 2f, d + 0.3f), mStone, 0, yaw, false);
            Box("Doorstep", t, t.TransformPoint(new Vector3(0f, -0.05f, -d / 2f - 0.6f)), new Vector3(gap + 0.6f, 0.3f, 1.2f), mStone, groundLayer, yaw);

            float span = Mathf.Min(w, d) + 0.8f, len = Mathf.Max(w, d) + 0.6f;
            var roofRoot = new GameObject("Roof").transform;
            roofRoot.SetParent(t, false);
            roofRoot.localPosition = new Vector3(0f, h, 0f);
            roofRoot.localRotation = Quaternion.Euler(0f, w >= d ? 90f : 0f, 0f);
            roofRoot.localScale = new Vector3(1f, 0.55f, 1f);
            float s = span / Mathf.Sqrt(2f);
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof"; Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.transform.SetParent(roofRoot, false);
            roof.transform.localScale = new Vector3(s, s, len); roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            roof.GetComponent<Renderer>().sharedMaterial = roofM;
            var ceiling = Box("Ceiling", t, t.TransformPoint(new Vector3(0f, h - 0.05f, 0f)), new Vector3(w, 0.1f, d), wallM, 0, yaw, false);

            var bi = t.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(w - 2f * Th, h, d - 2f * Th);
            bi.roof = new[] { roof.GetComponent<Renderer>(), ceiling.GetComponent<Renderer>() };
            bi.walls = walls.ToArray();
            bi.wallNormals = normals.ToArray();
            bi.hideWhenInside = new GameObject[0];
            if (dress)
            {
                TownDresser.DressShell(bi, new System.Random((name + c.x).GetHashCode() & 0xffff));
                var facade = t.Find("Facade");
                if (facade != null) foreach (var r in facade.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Weathered(r.sharedMaterials);
            }
            t.gameObject.isStatic = true;
            return bi;
        }

        static readonly Dictionary<Material, Material> weathered = new Dictionary<Material, Material>();

        /// <summary>The Kenney kit's bright colours, washed out grey-blue by salt and years of sea wind.</summary>
        static Material[] Weathered(Material[] src)
        {
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                var m = src[i];
                if (m == null) continue;
                if (!weathered.TryGetValue(m, out var w))
                {
                    string p = MatDir + "/Weathered " + m.name + ".mat";
                    w = AssetDatabase.LoadAssetAtPath<Material>(p);
                    if (w == null) { w = new Material(m); AssetDatabase.CreateAsset(w, p); }
                    else w.CopyPropertiesFromMaterial(m);
                    w.SetColor("_BaseColor", new Color(0.8f, 0.79f, 0.76f));
                    w.SetFloat("_Smoothness", 0.1f);
                    EditorUtility.SetDirty(w);
                    weathered[m] = w;
                }
                dst[i] = w;
            }
            return dst;
        }

        /// <summary>A house you can't enter: solid, with a roof and a boarded-up door.</summary>
        static void SolidHouse(Transform parent, string name, Vector3 c, float yaw, float w, float d, float h, Material wallM, Material roofM)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.position = c; t.rotation = Quaternion.Euler(0f, yaw, 0f);
            Box("Body", t, t.TransformPoint(new Vector3(0f, h / 2f - 0.5f, 0f)), new Vector3(w, h + 1f, d), wallM, wallLayer, yaw);
            var roofRoot = new GameObject("Roof").transform; roofRoot.SetParent(t, false);
            roofRoot.localPosition = new Vector3(0f, h, 0f); roofRoot.localRotation = Quaternion.Euler(0f, w >= d ? 90f : 0f, 0f); roofRoot.localScale = new Vector3(1f, 0.55f, 1f);
            float span = Mathf.Min(w, d) + 0.8f, s = span / Mathf.Sqrt(2f);
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube); roof.name = "Roof"; Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.transform.SetParent(roofRoot, false); roof.transform.localScale = new Vector3(s, s, Mathf.Max(w, d) + 0.6f); roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            roof.GetComponent<Renderer>().sharedMaterial = roofM;
            Box("Door (boarded)", t, t.TransformPoint(new Vector3(0f, 1.3f, -d / 2f - 0.04f)), new Vector3(1.4f, 2.6f, 0.08f), mWood, 0, yaw, false);
            for (int i = 0; i < 2; i++) Box("Board", t, t.TransformPoint(new Vector3(0f, 0.8f + i * 1.1f, -d / 2f - 0.1f)), new Vector3(1.8f, 0.2f, 0.06f), mWood, 0, yaw + (i == 0 ? 8f : -6f), false);
            for (int i = -1; i <= 1; i += 2) Box("Window", t, t.TransformPoint(new Vector3(i * w * 0.3f, 2.2f, -d / 2f - 0.03f)), new Vector3(0.9f, 1f, 0.06f), mDark, 0, yaw, false);
        }

        static readonly List<BuildingInterior> openHouses = new List<BuildingInterior>();

        static void BuildHouses()
        {
            openHouses.Clear();
            var g = Group("Houses");
            var rng = new System.Random(2026);
            // the harbour row: doors face the quay (north)
            int n = 0;
            for (float x = -140f; x <= 140f; x += 13f)
            {
                if (Mathf.Abs(x) < 26f) continue;
                if (x > 88f) continue;   // the warehouses stand there
                float w = rng.NextDouble() < 0.5 ? 8f : 10f, d = 8f, h = rng.NextDouble() < 0.3 ? 6f : 4f;
                Vector3 c = new Vector3(x, 0f, 32f);
                bool open = n % 3 != 1;
                if (open) openHouses.Add(Shell(g, "Harbour House " + n, c, 180f, w, d, h, rng.NextDouble() < 0.5 ? mPlaster : mPlasterDark, rng.NextDouble() < 0.5 ? mRoof : mRoofDark, 2f, true));
                else SolidHouse(g, "Harbour House " + n, c, 180f, w, d, h, mPlasterDark, mRoofDark);
                n++;
            }
            // houses around the square, outside its walls (solid)
            foreach (var p in new[] { new Vector3(-26f, 0f, 12f), new Vector3(-26f, 0f, -2f), new Vector3(26f, 0f, -4f), new Vector3(-13f, 0f, -16f), new Vector3(13f, 0f, -16f) })
                SolidHouse(g, "Square House", p + Vector3.up * HeightAt(p.x, p.z), p.x < -20f ? 90f : p.x > 20f ? -90f : 0f, 8f, 8f, 5f, mPlasterDark, mRoof);
            // the old town up the slope: two rows along the lanes at z -20 and -36
            foreach (float z in new[] { -21f, -37f })
                for (float x = -128f; x <= 128f; x += 12f)
                {
                    if (Mathf.Abs(x) < 10f) continue;
                    if (z > -30f && Mathf.Abs(x) < 22f) continue;   // the square houses stand there
                    if (Mathf.Abs(x - SaltreachMap.Chapel.x) < 20f) continue;   // the chapel and its cemetery
                    float yaw = z > -30f ? 0f : 180f;
                    float w = rng.NextDouble() < 0.5 ? 8f : 9f, d = 7f, h = rng.NextDouble() < 0.35 ? 6f : 4f;
                    Vector3 c = new Vector3(x + (float)(rng.NextDouble() - 0.5) * 2f, 0f, z);
                    c.y = HeightAt(c.x, c.z) + 0.1f;
                    bool open = rng.NextDouble() < 0.55;
                    if (open) openHouses.Add(Shell(g, "Old Town House " + n, c, yaw, w, d, h, rng.NextDouble() < 0.6 ? mPlaster : mPlasterDark, rng.NextDouble() < 0.5 ? mRoof : mRoofDark, 2f, true));
                    else SolidHouse(g, "Old Town House " + n, c, yaw, w, d, h, rng.NextDouble() < 0.5 ? mPlaster : mPlasterDark, mRoofDark);
                    n++;
                }
            // the fisherman's hut by the west pier (the rod), the chandlery (lantern and oil), the harbour office
            var hut = Shell(g, "Fisherman's Hut", new Vector3(-58f, 0f, 44.5f), 90f, 6f, 6f, 3.4f, mPlanks, mRoofDark, 1.8f, false);
            openHouses.Add(hut);
            Model("SR_LobsterPot", hut.transform, hut.transform.TransformPoint(new Vector3(1.5f, 0.1f, 1.5f)), 30f, false);
            Model("SR_FishNet", hut.transform, hut.transform.TransformPoint(new Vector3(0f, 0.1f, 2.2f)), 90f, false, 0.7f);
            var chand = Shell(g, "Chandlery", new Vector3(36f, 0f, 21f), 90f, 10f, 8f, 4.5f, mPlaster, mRoof, 2.2f, true);
            Box("Counter", chand.transform, chand.transform.TransformPoint(new Vector3(0f, 0.5f, 0.5f)), new Vector3(4f, 1f, 0.7f), mWood, wallLayer, 90f);
            var office = Shell(g, "Harbour Office", new Vector3(-36f, 0f, 21f), -90f, 10f, 8f, 5f, mPlasterDark, mRoofDark, 2.2f, true);
            Box("Desk", office.transform, office.transform.TransformPoint(new Vector3(1.5f, 0.45f, 1.5f)), new Vector3(2f, 0.9f, 1f), mWood, wallLayer, -90f);
            Box("Ledger Shelf", office.transform, office.transform.TransformPoint(new Vector3(0f, 1.2f, 3.6f)), new Vector3(4f, 2.4f, 0.5f), mWood, wallLayer, -90f);
        }

        // ====================================================================== piers, ships, lighthouse

        static void BuildPiers()
        {
            var g = Group("Piers");
            float y = SaltreachMap.PierDeckY;
            for (int i = 0; i < SaltreachMap.PierX.Length; i++)
            {
                float x = SaltreachMap.PierX[i];
                bool broken = i == 1;
                var p = new GameObject("Pier " + (i + 1)).transform; p.SetParent(g, false);
                float z = SaltreachMap.QuayZ + 2f;
                int pieces = broken ? 4 : 6;
                for (int k = 0; k < pieces; k++, z += 4f)
                {
                    bool last = k == pieces - 1;
                    string file = last ? (broken ? "SR_Pier_Broken" : "SR_Pier_End") : "SR_Pier_Straight";
                    var m = Model(file, p, new Vector3(x, y, z), last ? 180f : 0f, false);
                    if (m == null) Box("Pier Deck", p, new Vector3(x, y - 0.15f, z), new Vector3(3f, 0.3f, 4f), mPlanks, 0, 0f, false);
                }
                float endZ = z - 4f + (broken ? 0.5f : 1.6f);
                // walkable deck (one collider for the whole pier) and invisible rails so nobody steps off
                float len = endZ - SaltreachMap.QuayZ;
                Box("Pier Walk", p, new Vector3(x, y - 0.12f, SaltreachMap.QuayZ + len / 2f), new Vector3(2.8f, 0.24f, len + 0.4f), null, groundLayer).GetComponent<Renderer>().enabled = false;
                foreach (float side in new[] { -1f, 1f })
                    Box("Pier Rail (invisible)", p, new Vector3(x + side * 1.6f, y + 0.6f, SaltreachMap.QuayZ + len / 2f + 0.5f), new Vector3(0.2f, 1.2f, len), null, wallLayer).GetComponent<Renderer>().enabled = false;
                Box("Pier End Rail (invisible)", p, new Vector3(x, y + 0.6f, endZ + 0.3f), new Vector3(3.4f, 1.2f, 0.2f), null, wallLayer).GetComponent<Renderer>().enabled = false;
                Fishing(p, new Vector3(x, y, endZ - 1.2f), 0f, i == 0 ? "the west pier" : i == 1 ? "the broken pier" : "the east pier", 7f);
            }
            // a rowboat tied at the west pier (the keeper's lessons come later)
            Model("SR_Rowboat", g, new Vector3(SaltreachMap.PierX[0] + 2.6f, SaltreachMap.SeaLevel - 0.25f, 62f), 0f, false);
        }

        static void BuildShips()
        {
            var g = Group("Ships");
            float sea = SaltreachMap.SeaLevel;
            Model("SR_Wreck_A", g, new Vector3(SaltreachMap.WreckA.x, sea - 2.2f, SaltreachMap.WreckA.z), 35f, false, 1f, new Vector3(-6f, 0f, 14f));
            Model("SR_Wreck_B", g, new Vector3(SaltreachMap.WreckB.x, sea - 1.6f, SaltreachMap.WreckB.z), -60f, false, 1f, new Vector3(12f, 0f, -18f));
            Model("SR_Wreck_A", g, new Vector3(SaltreachMap.WreckBow.x, sea - 3.4f, SaltreachMap.WreckBow.z), 110f, false, 1f, new Vector3(18f, 0f, 22f));
            // the ship still tied at the quay: deck about a metre over the water, broadside to the quay
            var ship = Model("SR_QuayShip", g, new Vector3(SaltreachMap.QuayShip.x, sea - 2f, SaltreachMap.QuayShip.z), 90f, false);
            if (ship != null)
            {
                var hull = new GameObject("Hull Blocker"); hull.transform.SetParent(ship.transform, false);
                hull.layer = wallLayer;
                var bc = hull.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 1.6f, 0f); bc.size = new Vector3(6.6f, 3.2f, 23f);
                var msg = new GameObject("Gangplank (later)"); msg.transform.SetParent(g, false);
                msg.transform.position = new Vector3(SaltreachMap.QuayShip.x, 0.4f, SaltreachMap.QuayZ - 0.6f); msg.layer = interactLayer;
                var mc = msg.AddComponent<BoxCollider>(); mc.size = new Vector3(3f, 1.2f, 1.2f); mc.center = new Vector3(0f, 0.6f, 0f);
                var d = msg.AddComponent<Doorway>(); d.kind = Doorway.Kind.Message; d.range = 3f;
                d.message = "The gangplank is gone and the deck stands a long jump from the quay. Ropes creak. Nobody answers when you call.";
            }
        }

        static void BuildLighthouse()
        {
            var g = Group("Lighthouse");
            // the breakwater: from the east end of the quay out to the lighthouse
            Vector3 a = new Vector3(134f, 0f, 46f), b = SaltreachMap.Lighthouse + new Vector3(0f, 0f, -6f);
            Vector3 mid = (a + b) * 0.5f, d = b - a;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Box("Breakwater", g, new Vector3(mid.x, -1.6f, mid.z), new Vector3(7f, 3.4f, d.magnitude + 4f), mStone, groundLayer, yaw);
            Box("Breakwater Kerb L", g, mid + Quaternion.Euler(0f, yaw, 0f) * new Vector3(-3.3f, 0.45f, 0f), new Vector3(0.5f, 0.9f, d.magnitude + 4f), mStone, wallLayer, yaw);
            Box("Breakwater Kerb R", g, mid + Quaternion.Euler(0f, yaw, 0f) * new Vector3(3.3f, 0.45f, 0f), new Vector3(0.5f, 0.9f, d.magnitude + 4f), mStone, wallLayer, yaw);
            var lh = Model("SR_Lighthouse", g, SaltreachMap.Lighthouse + new Vector3(0f, -0.1f, 0f), 180f, true);
            if (lh == null) Cyl("Lighthouse", g, SaltreachMap.Lighthouse + Vector3.up * 10f, new Vector3(7f, 10f, 7f), mPlaster, true);
            else
            {
                // the wall block is walkable around the tower
                var wallSec = lh.transform.Find("SR_Lighthouse_WallSection");
                Box("Lighthouse Base Walk", g, SaltreachMap.Lighthouse + new Vector3(0f, -0.3f, 0f), new Vector3(12f, 0.6f, 11f), null, groundLayer).GetComponent<Renderer>().enabled = false;
                Object.DestroyImmediate(lh.GetComponent<BoxCollider>());
                Cyl("Tower Blocker", g, SaltreachMap.Lighthouse + Vector3.up * 5f, new Vector3(7f, 5f, 7f), mStone, true).GetComponent<Renderer>().enabled = false;
            }
            var door = new GameObject("Lighthouse Door"); door.transform.SetParent(g, false);
            door.transform.position = SaltreachMap.Lighthouse + new Vector3(0f, 0f, -3.9f); door.layer = interactLayer;
            var dc = door.AddComponent<BoxCollider>(); dc.size = new Vector3(2f, 2.6f, 0.8f); dc.center = new Vector3(0f, 1.3f, 0f);
            var dw = door.AddComponent<Doorway>(); dw.kind = Doorway.Kind.Message; dw.range = 3f;
            dw.message = "The lighthouse door is barred from inside. Far above, something moves past a window — and a lamp is lit, just for a moment.";
        }

        // ====================================================================== chapel, cemetery, cove

        static void BuildChapel()
        {
            var g = Group("Sea Chapel");
            Vector3 c = SaltreachMap.Chapel; c.y = HeightAt(c.x, c.z);
            var t = new GameObject("Chapel").transform; t.SetParent(g, false); t.position = c;
            Box("Nave", t, c + new Vector3(0f, 3.5f, 0f), new Vector3(10f, 8f, 18f), mStone, wallLayer);
            Box("Plinth", t, c + new Vector3(0f, -1f, 0f), new Vector3(10.6f, 2f, 18.6f), mStone, 0, 0f, false);
            var roofRoot = new GameObject("Roof").transform; roofRoot.SetParent(t, false); roofRoot.position = c + new Vector3(0f, 7.5f, 0f); roofRoot.localScale = new Vector3(1f, 0.8f, 1f);
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(roof.GetComponent<Collider>()); roof.transform.SetParent(roofRoot, false);
            roof.transform.localScale = new Vector3(8f, 8f, 19f); roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f); roof.GetComponent<Renderer>().sharedMaterial = mRoofDark;
            Box("Steeple", t, c + new Vector3(0f, 9f, 8f), new Vector3(3.6f, 18f, 3.6f), mStone, wallLayer);
            var spire = Cyl("Spire", t, c + new Vector3(0f, 20.5f, 8f), new Vector3(3.4f, 3f, 3.4f), mRoofDark);
            Box("Doors", t, c + new Vector3(0f, 1.8f, 9.05f), new Vector3(2.4f, 3.6f, 0.12f), mWood, 0, 0f, false);
            Box("Rose Window", t, c + new Vector3(0f, 5.6f, 9.03f), new Vector3(2f, 2f, 0.08f), mDark, 0, 0f, false);
            var dg = new GameObject("Chapel Doors"); dg.transform.SetParent(t, false); dg.transform.position = c + new Vector3(0f, 0f, 9.6f); dg.layer = interactLayer;
            var dc = dg.AddComponent<BoxCollider>(); dc.size = new Vector3(3f, 3.6f, 1f); dc.center = new Vector3(0f, 1.8f, 0f);
            var dw = dg.AddComponent<Doorway>(); dw.kind = Doorway.Kind.Message; dw.range = 3f;
            dw.message = "The chapel doors won't move. Wet sand has been heaped against them from the inside, and the smell coming through the cracks is the sea — the deep, cold sea.";
            // the cemetery on the hill behind
            var rng = new System.Random(5);
            for (int i = 0; i < 34; i++)
            {
                float x = c.x - 16f + (float)rng.NextDouble() * 32f, z = c.z - 12f - (float)rng.NextDouble() * 22f;
                if (Mathf.Abs(x - c.x) < 6f && z > c.z - 12f) continue;
                var p = G(x, z);
                var stone = Box("Gravestone", g, p + new Vector3(0f, 0.55f, 0f), new Vector3(0.7f, 1.1f, 0.18f), mGrave, wallLayer, (float)rng.NextDouble() * 20f - 10f);
                stone.transform.rotation *= Quaternion.Euler((float)rng.NextDouble() * 14f - 7f, 0f, (float)rng.NextDouble() * 10f - 5f);
                if (rng.NextDouble() < 0.4) Box("Open Grave", g, p + new Vector3(0f, 0.02f, -1.2f), new Vector3(0.9f, 0.05f, 1.9f), mDark, 0, stone.transform.eulerAngles.y, false);
            }
            // a low cemetery wall
            Box("Cemetery Wall", g, G(c.x, c.z - 35f, 0.5f), new Vector3(36f, 1.2f, 0.5f), mStone, wallLayer);
        }

        static void BuildCove()
        {
            var g = Group("Cove");
            Vector3 c = G(SaltreachMap.Cove.x, SaltreachMap.Cove.z - 22f);
            // the cave mouth in the cliff (flooded for now)
            var mouth = Box("Cave Mouth", g, G(-196f, 30f, 2.4f), new Vector3(6f, 4.8f, 3f), mDark, 0, 70f, false);
            Box("Cave Lintel", g, G(-196f, 30f, 5.4f), new Vector3(8f, 1.6f, 3.4f), mStone, 0, 70f, false);
            var cg = new GameObject("Cave"); cg.transform.SetParent(g, false); cg.transform.position = G(-194f, 31f); cg.layer = interactLayer;
            var cc = cg.AddComponent<BoxCollider>(); cc.size = new Vector3(6f, 4f, 2f); cc.center = new Vector3(0f, 2f, 0f);
            var dw = cg.AddComponent<Doorway>(); dw.kind = Doorway.Kind.Message; dw.range = 4f;
            dw.message = "Sea water fills the cave to the roof. At low tide, maybe... Something white glimmers deep inside — bones, or shells.";
            Model("SR_Wreck_B", g, G(-180f, 58f, -0.6f), 150f, false, 0.8f, new Vector3(-8f, 0f, 30f));
            Model("SR_CrateBroken", g, G(-168f, 44f), 40f, false);
            Model("SR_Barrel", g, G(-171f, 47f), 0f, true, 1f, new Vector3(90f, 0f, 0f));
        }

        // ====================================================================== finds (SaltStash)

        static void Stash(Transform parent, string id, string label, Vector3 at, string model, string[] items, int[] counts, string note = null, bool vanish = false)
        {
            var go = new GameObject("Stash - " + id);
            go.transform.SetParent(parent, false);
            go.transform.position = at; go.layer = interactLayer;
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.5f, 0f); bc.size = new Vector3(1.2f, 1f, 1.2f);
            var s = go.AddComponent<SaltStash>(); s.id = id; s.label = label; s.itemIds = items; s.counts = counts; s.note = note; s.vanish = vanish;
            if (model == "chest")
            {
                Box("Sea Chest", go.transform, at + new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 0.6f), mWood, 0, 0f, false);
                Box("Chest Band", go.transform, at + new Vector3(0f, 0.32f, 0f), new Vector3(1.04f, 0.1f, 0.64f), mIron, 0, 0f, false);
            }
            else if (model == "satchel")
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(go.transform, false); b.transform.position = at + new Vector3(0f, 0.18f, 0f); b.transform.localScale = new Vector3(0.6f, 0.35f, 0.45f);
                b.GetComponent<Renderer>().sharedMaterial = Mat("Leather", new Color(0.35f, 0.24f, 0.15f));
            }
            else if (model == "shelf")
                Box("Pantry Shelf", go.transform, at + new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 1.8f, 0.4f), mWood, 0, 0f, false);
            else if (model == "lantern")
            {
                var b = Box("Lantern on the floor", go.transform, at + new Vector3(0f, 0.2f, 0f), new Vector3(0.25f, 0.4f, 0.25f), Mat("Brass", new Color(0.7f, 0.55f, 0.25f), 0.5f, null, 0.6f), 0, 0f, false);
            }
            else if (!string.IsNullOrEmpty(model)) Model(model, go.transform, at, 0f, false);
        }

        static Vector3 Inside(BuildingInterior b, float lx, float lz) => b.transform.TransformPoint(new Vector3(lx, 0.1f, lz));

        static void BuildFinds()
        {
            var g = Group("Finds");
            // right inside the square's south gate: a satchel someone dropped (the waterskin)
            Stash(g, "gate_satchel", "a dropped satchel", new Vector3(1.5f, 0f, SaltreachMap.SquareCenter.z - SaltreachMap.SquareHalf.y + 2.5f), "satchel",
                  new[] { "item_refill_waterskin", "item_ship_biscuit" }, new[] { 1, 2 },
                  "The satchel's strap is torn clean through. There's a waterskin inside, still sloshing — whoever carried it never got to drink.", true);
            // the fisherman's hut: the rod, salted fish
            var hut = GameObject.Find("Fisherman's Hut");
            if (hut != null)
            {
                var bi = hut.GetComponent<BuildingInterior>();
                Stash(g, "hut_rod", "the rod rack", Inside(bi, -1.6f, 1.6f), null, new[] { "item_fishing_rod", "item_boathook" }, new[] { 1, 1 },
                      "A good rod, waxed line, the hook still sharp. And a boathook leaning by it.", false);
                Box("Rod Rack", g, Inside(bi, -1.6f, 2.4f) + Vector3.up * 1f, new Vector3(1.2f, 2f, 0.2f), mWood, 0, 90f, false);
                Stash(g, "hut_barrel", "a barrel by the door", Inside(bi, 1.6f, -1.6f), "SR_Barrel_Fish", new[] { "item_salted_fish" }, new[] { 3 });
            }
            // the chandlery: a storm lantern, oil
            var ch = GameObject.Find("Chandlery");
            if (ch != null)
            {
                var bi = ch.GetComponent<BuildingInterior>();
                Stash(g, "chandlery_lantern", "the chandler's counter", Inside(bi, -1.5f, 0.5f), "lantern", new[] { "item_storm_lantern", "item_lantern_oil" }, new[] { 1, 2 },
                      "A storm lantern, still half full. The nights here are black as tar — you'll want it.", false);
                Stash(g, "chandlery_shelf", "the chandlery shelves", Inside(bi, 2.5f, 2.8f), "shelf", new[] { "item_lantern_oil", "item_sou_wester" }, new[] { 2, 1 });
            }
            // the harbour office: the harbourmaster's things, a water tome
            var of = GameObject.Find("Harbour Office");
            if (of != null)
            {
                var bi = of.GetComponent<BuildingInterior>();
                Stash(g, "office_chest", "the harbourmaster's sea chest", Inside(bi, -2.5f, 2f), "chest", new[] { "item_harbourmaster_cap", "item_anchor_shield", "item_book_skill_tide_bolt" }, new[] { 1, 1, 1 },
                      "Under the cap, a book with a sodden blue cover: \"Tide Bolt\". The last page of the harbour log is torn out.", false);
            }
            // houses: food, coast gear and the other water tomes
            string[][] loot =
            {
                new[] { "item_red_apple", "item_ship_biscuit" }, new[] { "item_salted_fish" }, new[] { "item_red_apple" },
                new[] { "item_sea_boots" }, new[] { "item_book_skill_whirlpool" }, new[] { "item_coral_charm" },
                new[] { "item_lantern_oil", "item_ship_biscuit" }, new[] { "item_sailors_cutlass" }, new[] { "item_pearl_ring" },
                new[] { "item_book_skill_riptide" }, new[] { "item_harpoon" }, new[] { "item_salted_fish", "item_red_apple" },
                new[] { "item_oilskin_coat" }, new[] { "item_lantern_oil" }, new[] { "item_book_skill_geyser" },
            };
            int[][] counts =
            {
                new[] { 3, 2 }, new[] { 2 }, new[] { 4 }, new[] { 1 }, new[] { 1 }, new[] { 1 }, new[] { 1, 2 }, new[] { 1 }, new[] { 1 },
                new[] { 1 }, new[] { 1 }, new[] { 2, 2 }, new[] { 1 }, new[] { 2 }, new[] { 1 },
            };
            var rng = new System.Random(77);
            int li = 0;
            for (int i = 0; i < openHouses.Count && li < loot.Length; i++)
            {
                var b = openHouses[i];
                if (b.name == "Fisherman's Hut") continue;
                if (i % 2 == 1 && li > 3) continue;   // spread them out
                string kind = loot[li][0].StartsWith("item_book") || loot[li][0].Contains("ring") || loot[li][0].Contains("charm") ? "chest" : loot[li][0].Contains("apple") || loot[li][0].Contains("biscuit") || loot[li][0].Contains("salted") ? "shelf" : "chest";
                float lx = (b.interiorSize.x / 2f - 1f) * (rng.NextDouble() < 0.5 ? -1f : 1f), lz = b.interiorSize.z / 2f - 0.9f;
                Stash(g, "house_" + li, kind == "shelf" ? "a pantry shelf" : "a chest under the window", Inside(b, lx, lz), kind, loot[li], counts[li]);
                li++;
            }
            // on the cove beach: something washed up
            Stash(g, "cove_wash", "a sea chest washed up on the sand", G(-170f, 42f), "chest", new[] { "item_pearl", "item_lantern_oil" }, new[] { 2, 1 },
                  "The lock is rusted through. Inside: oilcloth, two pearls, and a letter too wet to read.");
        }

        // ====================================================================== scatter

        static void BuildScatter(Terrain terrain)
        {
            var g = Group("Scatter");
            var rng = new System.Random(9);
            // dune grass and rocks south of town, boulders under the cliffs
            string[] rocks = { "rock_largeA", "rock_largeB", "rock_smallA", "rock_smallC", "rock_tallB", "stone_largeA" };
            string[] grass = { "grass_large", "grass_leafsLarge", "plant_bush", "plant_bushSmall" };
            for (int i = 0; i < 220; i++)
            {
                float x = -240f + (float)rng.NextDouble() * 480f, z = -170f + (float)rng.NextDouble() * 230f;
                bool town = z > -46f && x > -150f && x < 152f;
                if (town) continue;
                float y = HeightAt(x, z);
                if (y < 0f) continue;
                bool grassy = z < -50f && rng.NextDouble() < 0.7;
                string name = grassy ? grass[rng.Next(grass.Length)] : rocks[rng.Next(rocks.Length)];
                var go = TownDresser.Place("Assets/_Game/Art/Kenney/Nature/" + name + ".fbx", g, new Vector3(x, y, z), (float)rng.NextDouble() * 360f, grassy ? 0.8f : 1f + (float)rng.NextDouble() * 2.5f, !grassy);
            }
        }
    }
}
