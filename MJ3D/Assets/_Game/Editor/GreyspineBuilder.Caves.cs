using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Mountain;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Level 6, the caves under the mine (Chapter VIII, "The incident in the mine"), rebuilt 2026-11-24 (the user: "level 6
    /// all water, only islets where the crystals are, and here and there planks"; "longer, with many more monsters"; "the
    /// sides must be a cave with a roof, roughly oval and uneven, not just mountains"; "no going round the water along the
    /// edges: the sides must rise steeply at once"; "it's as long as from the mine down to the lake at the chapter's start").
    /// A kilometre of underground river winding through the dark: wadeable everywhere (he's soaked and cold the whole way),
    /// a vaulted rock tube over it (the side toward the camera, and the roof, are seen from behind and so not drawn), islets
    /// of rock with blue crystal on them (the only light; dig a crystal out and it goes dark), plank walks between some,
    /// driftwood for fires, blind creatures, and at the far end the falls that carry him out to the lake below.
    /// Pitch black (<see cref="CavesManager"/>). Menu "Ashvale/Chapter 8/Build the caves under the mine (scene)".
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const string CavesPath = SceneDir + "/GreyspineCaves.unity";

        /// <summary>The cave's length (m, along +Z), the strip of ground it lies in, the height of the rock outside its walls.</summary>
        public const float CaveLength = 1000f, CaveStrip = 260f, CaveOutside = 60f;
        /// <summary>Where the river's surface lies (the bed is a hand below it; the islets stand out of it).</summary>
        public const float CaveWater = 0.08f;
        /// <summary>Ground higher than the water's surface by more than this is dry (an islet), not river.</summary>
        public const float PoolDryAbove = 0.3f;
        const float CaveTerrainBase = -4f, CaveTerrainHeight = 72f;

        /// <summary>The river's middle (x) at a point along it.</summary>
        public static float CaveX(float z) => 55f * Mathf.Sin(z * 0.011f + 0.4f) + 22f * Mathf.Sin(z * 0.027f + 1.3f);
        static float CaveSlope(float z) => 55f * 0.011f * Mathf.Cos(z * 0.011f + 0.4f) + 22f * 0.027f * Mathf.Cos(z * 0.027f + 1.3f);
        /// <summary>Half the river's width across (x), so that it is <see cref="CaveHalfWidth"/> wide square to its course.</summary>
        public static float CaveXHalf(float z) { float s = CaveSlope(z); return CaveHalfWidth(z) * Mathf.Sqrt(1f + s * s); }
        static float CaveHalfWidth(float z) => 12.5f + 4f * Mathf.Sin(z * 0.045f + 2f) + 3f * (Mathf.PerlinNoise(z * 0.02f, 3.1f) - 0.5f) * 2f;
        static float CaveRoof(float z) => 9f + 3.5f * Mathf.PerlinNoise(z * 0.03f, 7.7f);
        static float CaveEdgeNoise(float z, float side) => (Mathf.PerlinNoise(z * 0.09f, side > 0f ? 11.3f : 4.2f) - 0.5f) * 3f;

        struct Islet { public Vector3 c; public float r; }
        static List<Islet> islets;

        static List<Islet> MakeIslets()
        {
            var list = new List<Islet>();
            var rng = new System.Random(8624);
            for (float z = -440f; z <= 455f; z += 34f + (float)rng.NextDouble() * 14f)
            {
                float side = (float)(rng.NextDouble() * 2 - 1) * 0.55f;
                float r = 4f + (float)rng.NextDouble() * 2.5f;
                float x = CaveX(z) + side * (CaveXHalf(z) - r - 2f);
                list.Add(new Islet { c = new Vector3(x, 0f, z), r = r });
            }
            return list;
        }

        /// <summary>The ground's height (m, scene) at a point: the river bed, an islet, or the rock outside the walls.</summary>
        static float CaveGround(float x, float z)
        {
            float half = CaveLength * 0.5f;
            if (z < -half + 8f || z > half - 8f) return CaveOutside;
            float cx = CaveX(z), hw = CaveXHalf(z), d = x - cx;
            float edge = hw + CaveEdgeNoise(z, d);
            float ad = Mathf.Abs(d);
            if (ad > edge + 1.2f) return CaveOutside;
            float bed = -0.12f + (Mathf.PerlinNoise(x * 0.15f, z * 0.15f) - 0.5f) * 0.12f;
            if (ad > edge) return Mathf.Lerp(bed, CaveOutside, (ad - edge) / 1.2f);   // the wall: straight up out of the water
            float best = bed;
            if (islets != null)
                foreach (var it in islets)
                {
                    float dd = new Vector2(x - it.c.x, z - it.c.z).magnitude;
                    if (dd >= it.r) continue;
                    float t = 1f - dd / it.r;
                    best = Mathf.Max(best, Mathf.SmoothStep(0f, 1f, t) * 0.8f + (Mathf.PerlinNoise(x * 0.5f, z * 0.5f) - 0.5f) * 0.15f * t);
                }
            return best;
        }

        [MenuItem("Ashvale/Chapter 8/Build the caves under the mine (scene)")]
        public static void BuildCaves()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            var fish = Enemy("c8_blind_fish", "GiantRat", "Blind Cave Fish", 55f, 12f, 20, CreatureKind.BlindFish, new Color(0.85f, 0.85f, 0.9f), 1.1f, Loot("Loot_c8_fish", 0, (CaveFishRaw, 0.9f, 1, 1), ("item_bones", 0.3f, 1, 1)));   // (every monster leaves something, 2026-11-17; a fish, not meat: fish are food, 2026-11-24)
            var crawler = Enemy("c8_rock_crawler", "CaveSpider", "Rock Crawler", 95f, 15f, 34, CreatureKind.Centipede, new Color(0.45f, 0.42f, 0.4f), 1.2f, Loot("Loot_c8_crawler", 0, ("item_crawler_chitin", 0.85f, 1, 2), (EmberfallCrafts.CrystalShard, 0.15f, 1, 1)));
            var bat = Enemy("c8_cave_bat", "GiantRat", "Cave Bat", 35f, 8f, 12, CreatureKind.Bat, new Color(0.3f, 0.28f, 0.32f), 0.9f, Loot("Loot_c8_bat", 0, ("item_c10_bat_wing", 0.7f, 1, 2)));
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            // pitch black (the user, 2026-11-24): no sun, no ambient, a black fog; CavesManager keeps it so at run time
            RenderSettings.sun = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = Color.black;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 70f;
            RenderSettings.fogColor = Color.black;

            var root = new GameObject("Caves");
            var climate = root.AddComponent<MountainClimate>();
            climate.baseAltitude = 1300f; climate.altitudePerMeter = 0f; climate.lightChance = 0f; climate.blizzardChance = 0f; climate.blizzardChanceHigh = 0f;
            islets = MakeIslets();
            var terrain = CaveTerrain(root.transform);
            CaveShell(root.transform);
            CaveRiver(root.transform);
            float half = CaveLength * 0.5f;

            // the islets: blue crystal on each (dig it, and it goes dark), driftwood on most, planks between some
            var rng = new System.Random(8625);
            var fin = new GameObject("Islets").transform; fin.SetParent(root.transform, false);
            var sticks = AssetDatabase.LoadAssetAtPath<GameObject>(GreyspineKitSetup.Dir + "/GK_StickBundle.fbx");
            for (int i = 0; i < islets.Count; i++)
            {
                var it = islets[i];
                float top = CaveGround(it.c.x, it.c.z);
                var isl = new GameObject("Islet " + (i + 1)).transform; isl.SetParent(fin, false); isl.localPosition = new Vector3(it.c.x, top, it.c.z);
                int crystals = it.r > 5.3f ? 2 : 1;
                for (int c = 0; c < crystals; c++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = c == 0 ? 0.6f : it.r * 0.5f;
                    Vector3 p = new Vector3(it.c.x + Mathf.Cos(a) * d, 0f, it.c.z + Mathf.Sin(a) * d); p.y = CaveGround(p.x, p.z);
                    CaveCrystal(isl, p, (float)rng.NextDouble() * 360f, "c8_cave_crystal_" + (i + 1) + "_" + (c + 1));
                }
                if (rng.NextDouble() < 0.65)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f; Vector3 p = new Vector3(it.c.x + Mathf.Cos(a) * it.r * 0.45f, 0f, it.c.z + Mathf.Sin(a) * it.r * 0.45f); p.y = CaveGround(p.x, p.z);
                    var go = new GameObject("Driftwood"); go.transform.SetParent(isl, true); go.transform.position = p; go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    if (sticks != null) PrefabUtility.InstantiatePrefab(sticks, go.transform);
                    go.layer = interactLayer;
                    var sc = go.AddComponent<SphereCollider>(); sc.radius = 0.7f; sc.center = Vector3.up * 0.25f; sc.isTrigger = false;
                    go.AddComponent<StickPile>();
                }
                if (i + 1 < islets.Count && i % 3 != 2) Planks(root.transform, it, islets[i + 1], i);
            }
            // what the old miners left, washed down the river (the ids caves_2 and caves_3 are the saves' own: kept)
            (int islet, string id, string kit, string[] items, int[] counts, string msg)[] finds =
            {
                (4, "caves_2", "GK_Pack", new[] { "item_lantern_oil", EmberfallCrafts.SilverOre }, new[] { 2, 3 }, "An old miner's pack, rotted through. He must have fallen too, long ago. Lamp oil, and a bag of silver he never spent."),
                (11, "caves_3", "GK_Crates", new[] { EmberfallCrafts.BlueCrystal, EmberfallCrafts.Glowstone }, new[] { 3, 1 }, "Crates washed down by the river. Inside: blue crystal and a lump of glowstone."),
                (17, "caves_5", "GK_Pack", new[] { "item_lantern_oil", "item_bread" }, new[] { 2, 2 }, "A pack caught on the rocks, half full of water. Lamp oil in stoppered flasks, and bread gone hard as wood."),
            };
            foreach (var f in finds)
            {
                if (f.islet >= islets.Count) continue;
                var it = islets[f.islet];
                Vector3 p = it.c + new Vector3(-it.r * 0.4f, 0f, it.r * 0.3f); p.y = CaveGround(p.x, p.z);
                var go = new GameObject("Find " + f.id); go.transform.SetParent(root.transform, false); go.transform.localPosition = p;
                Kit(f.kit, go.transform, Vector3.zero, 0f, 1f, false);
                go.layer = interactLayer;
                var c = go.AddComponent<SphereCollider>(); c.radius = 1.1f; c.center = Vector3.up * 0.4f; c.isTrigger = false;
                var fd = go.AddComponent<FoundItem>(); fd.id = f.id; fd.items = f.items; fd.counts = f.counts; fd.message = f.msg;
            }

            var cm = root.AddComponent<CavesManager>();
            {   // grey daylight down the hole he fell through
                float sz = -half + 30f;
                var shaft = new GameObject("Light from the Hole").AddComponent<Light>(); shaft.transform.SetParent(root.transform, false);
                shaft.transform.localPosition = new Vector3(CaveX(sz), 14f, sz);
                shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shaft.type = LightType.Spot; shaft.spotAngle = 50f; shaft.range = 30f; shaft.intensity = 5f; shaft.color = new Color(0.75f, 0.82f, 0.95f); shaft.shadows = LightShadows.None;
                var land = new GameObject("Landing").transform; land.SetParent(root.transform, false);
                land.localPosition = new Vector3(CaveX(sz), CaveGround(CaveX(sz), sz) + 0.2f, sz); cm.landing = land;   // he comes to in the river, waist deep
            }
            // the falls at the far end: jump in and the river carries him out to the lake at the foot of the mountain
            float wz = half - 22f, wx = CaveX(wz);
            var fall = new GameObject("The Waterfall"); fall.transform.SetParent(root.transform, false);
            fall.transform.localPosition = new Vector3(wx, 0f, wz);
            fall.layer = interactLayer;
            var fc = fall.AddComponent<SphereCollider>(); fc.radius = 2.5f; fc.center = Vector3.up; fc.isTrigger = false;
            fall.AddComponent<WaterfallExit>();
            var mist = new GameObject("Spray").AddComponent<ParticleSystem>(); mist.transform.SetParent(fall.transform, false); mist.transform.localPosition = new Vector3(0f, 0.5f, 4f);
            { var m = mist.main; m.startLifetime = 2f; m.startSpeed = 1.5f; m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); m.startColor = new Color(0.8f, 0.9f, 1f, 0.25f); m.maxParticles = 300;
              var em = mist.emission; em.rateOverTime = 60f; var shp = mist.shape; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(10f, 0.5f, 1f);
              mist.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SceneDir + "/Snowflake.mat"); }
            { var ws = fall.AddComponent<Ashvale.Audio.WaterSound>(); ws.half = new Vector2(6f, 2f); ws.outer = 45f; ws.loud = 0.85f; }   // the falls roar
            CaveCrystal(fall.transform.parent, new Vector3(wx - CaveXHalf(wz) + 3f, CaveGround(wx - CaveXHalf(wz) + 3f, wz), wz - 4f), 30f, "c8_cave_crystal_falls");
            // the way back in from outside (once he has been down here): he comes up beside the falls, on the last islet
            {
                var back = new GameObject("Back In From The Lake").transform; back.SetParent(root.transform, false);
                float bz = wz - 14f; back.localPosition = new Vector3(CaveX(bz), CaveGround(CaveX(bz), bz) + 0.2f, bz);
                cm.backIn = back; cm.backInYaw = 180f;
            }
            // its creatures (blind, they hunt by sound): far more of them than before, all down the river
            var spawner = root.AddComponent<MountainSpawner>();
            spawner.enemyPrefab = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            spawner.packs = new[]
            {
                new MountainSpawner.Pack { enemy = fish, min = 3, max = 5, weight = 1.3f }, new MountainSpawner.Pack { enemy = crawler, min = 2, max = 3, weight = 1f },
                new MountainSpawner.Pack { enemy = bat, min = 4, max = 7, weight = 0.8f },
            };
            spawner.dayBudget = 12; spawner.nightBudget = 12; spawner.spawnMin = 24f; spawner.spawnMax = 40f;   // (6 before: twice as many at once, down three times the length)
            var surf = root.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Children;
            surf.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = 1 << groundLayer | 1 << wallLayer;
            Physics.SyncTransforms();
            surf.BuildNavMesh();
            string nav = SceneDir + "/NavMesh-GreyspineCaves.asset";
            AssetDatabase.DeleteAsset(nav); AssetDatabase.CreateAsset(surf.navMeshData, nav);
            EditorSceneManager.SaveScene(scene, CavesPath);
            Paint(terrain);
            EditorSceneManager.SaveScene(scene, CavesPath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == CavesPath)) scenes.Add(new EditorBuildSettingsScene(CavesPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            islets = null;
            Debug.Log("[Greyspine] the caves under the mine built: " + CavesPath);
        }

        /// <summary>The ground: a long strip, the river bed and its islets inside, solid rock (high) everywhere outside the walls.</summary>
        static Terrain CaveTerrain(Transform parent)
        {
            var data = new TerrainData();
            const int res = 1025;
            data.heightmapResolution = res;
            data.size = new Vector3(CaveStrip, CaveTerrainHeight, CaveLength);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = -CaveStrip * 0.5f + ix / (float)(res - 1) * CaveStrip, z = -CaveLength * 0.5f + iz / (float)(res - 1) * CaveLength;
                    h[iz, ix] = Mathf.Clamp01((CaveGround(x, z) - CaveTerrainBase) / CaveTerrainHeight);
                }
            data.SetHeights(0, 0, h);
            data.terrainLayers = new[] { Layer("MountainRock", 6f) };
            const int ar = 64;
            data.alphamapResolution = ar;
            var al = new float[ar, ar, 1];
            for (int iz = 0; iz < ar; iz++) for (int ix = 0; ix < ar; ix++) al[iz, ix, 0] = 1f;
            string asset = SceneDir + "/Terrain-Greyspine-6.asset";
            AssetDatabase.DeleteAsset(asset);
            AssetDatabase.CreateAsset(data, asset);
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "River Bed";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-CaveStrip * 0.5f, CaveTerrainBase, -CaveLength * 0.5f);
            go.layer = groundLayer;
            var terrain = go.GetComponent<Terrain>();
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm != null) terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 2f;
            terrain.basemapDistance = 400f;
            paint = al;
            return terrain;
        }

        /// <summary>
        /// The cave's rock: an uneven, roughly oval vault over the river, in pieces of 50 m. Its faces look inward, so from the
        /// camera (above it, outside) the roof and the near wall are seen from behind and not drawn: what shows is the far wall
        /// rising out of the water and curving over. Faceted, like the rest of the game's rock.
        /// </summary>
        static void CaveShell(Transform parent)
        {
            var mat = CaveRockMaterial();
            var shell = new GameObject("Cave Walls").transform; shell.SetParent(parent, false);
            const int N = 20; const float step = 2f, chunk = 50f;
            float half = CaveLength * 0.5f;
            for (float z0 = -half; z0 < half; z0 += chunk)
            {
                var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
                for (float z = z0; z < z0 + chunk - 0.01f; z += step)
                {
                    float za = Mathf.Max(z, -half + 8f), zb = Mathf.Min(z + step, half - 8f);
                    if (zb <= za) continue;
                    for (int k = 0; k < N; k++)
                    {
                        Vector3 a0 = Ring(za, k, N), a1 = Ring(za, k + 1, N), b0 = Ring(zb, k, N), b1 = Ring(zb, k + 1, N);
                        Vector3 mid = new Vector3(CaveX((za + zb) * 0.5f), CaveRoof((za + zb) * 0.5f) * 0.35f, (za + zb) * 0.5f);
                        Quad(verts, uvs, tris, a0, a1, b1, b0, mid, k, za, zb, N);
                    }
                }
                if (verts.Count == 0) continue;
                var mesh = new Mesh { name = "Cave Walls " + z0, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                string path = SceneDir + "/CaveWalls_" + (int)(z0 + half) + ".asset";
                AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject("Walls " + (int)(z0 + half)); go.transform.SetParent(shell, false); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>A point of the vault's cross-section at z: k = 0 the foot of the left wall, k = N the foot of the right.</summary>
        static Vector3 Ring(float z, int k, int N)
        {
            float a = Mathf.PI * (1f - k / (float)N);
            float hw = CaveXHalf(z), roof = CaveRoof(z);
            float side = Mathf.Cos(a);
            float edge = hw + CaveEdgeNoise(z, side) + 0.3f;
            // uneven: big bulges and hollows down its length, smaller knobs on top of them
            float n = 1f + (Mathf.PerlinNoise(z * 0.07f + k * 0.5f, k * 1.7f) - 0.5f) * 0.38f + (Mathf.PerlinNoise(z * 0.31f + 5f, k * 2.3f + 9f) - 0.5f) * 0.16f;
            // steep at the foot (the wall leaves the water almost straight up), then curving over into the roof
            float y = -0.6f + Mathf.Pow(Mathf.Sin(a), 0.8f) * roof * n;
            float x = CaveX(z) + side * edge * (k == 0 || k == N ? 1f : n);
            return new Vector3(x, y, z);
        }

        static void Quad(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int k, float za, float zb, int N)
        {
            // two triangles, each with its own corners (faceted), wound to face the inside of the tube
            Tri(v, uv, t, a, b, c, inside, k, za, zb, N);
            Tri(v, uv, t, a, c, d, inside, k, za, zb, N);
        }

        static void Tri(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int k, float za, float zb, int N)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Vector3 centre = (a + b + c) / 3f;
            if (Vector3.Dot(n, inside - centre) < 0f) { var s = b; b = c; c = s; }
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            // the rock texture laid on along the face's own facing (no streaks down the steep faces)
            Vector3 f = Vector3.Cross(b - a, c - a); f = new Vector3(Mathf.Abs(f.x), Mathf.Abs(f.y), Mathf.Abs(f.z));
            System.Func<Vector3, Vector2> P = q => f.y >= f.x && f.y >= f.z ? new Vector2(q.x, q.z) : f.x >= f.z ? new Vector2(q.z, q.y) : new Vector2(q.x, q.y);
            uv.Add(P(a) * 0.2f); uv.Add(P(b) * 0.2f); uv.Add(P(c) * 0.2f);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        static Material CaveRockMaterial()
        {
            string path = SceneDir + "/CaveRock.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MountainTextureBaker.Dir + "/MountainRock_Albedo.png"));
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(MountainTextureBaker.Dir + "/MountainRock_Normal.png");
            if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", new Color(0.7f, 0.72f, 0.78f));
            m.SetFloat("_Smoothness", 0.22f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The river's surface the whole way (the forest kit's dark pool water), and the wet areas that soak him.</summary>
        static void CaveRiver(Transform parent)
        {
            Material water = null;
            var pool = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/FK_MarshPool.fbx");
            if (pool != null)
                foreach (var r in pool.GetComponentsInChildren<Renderer>())
                    foreach (var sm in r.sharedMaterials) if (sm != null && sm.name.ToLowerInvariant().Contains("water")) water = sm;
            var river = new GameObject("The River").transform; river.SetParent(parent, false);
            float half = CaveLength * 0.5f; const float step = 2.5f, chunk = 100f;
            for (float z0 = -half; z0 < half; z0 += chunk)
            {
                var verts = new List<Vector3>(); var tris = new List<int>(); var uvs = new List<Vector2>();
                for (float z = Mathf.Max(z0, -half + 6f); z <= Mathf.Min(z0 + chunk, half - 6f) + 0.01f; z += step)
                {
                    float cx = CaveX(z), hw = CaveXHalf(z) + 2.5f;
                    verts.Add(new Vector3(cx - hw, CaveWater, z)); verts.Add(new Vector3(cx + hw, CaveWater, z));
                    uvs.Add(new Vector2((cx - hw) * 0.1f, z * 0.1f)); uvs.Add(new Vector2((cx + hw) * 0.1f, z * 0.1f));
                    int n = verts.Count;
                    if (n >= 4) { tris.Add(n - 4); tris.Add(n - 2); tris.Add(n - 3); tris.Add(n - 3); tris.Add(n - 2); tris.Add(n - 1); }
                }
                if (verts.Count < 4) continue;
                var mesh = new Mesh { name = "River " + z0 };
                mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
                string path = SceneDir + "/CaveRiver_" + (int)(z0 + half) + ".asset";
                AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(mesh, path);
                var go = new GameObject("River " + (int)(z0 + half)); go.transform.SetParent(river, false); go.isStatic = true;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = water; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // the water that soaks him: boxes 20 m long down the river; the islets (higher ground) are dry
            int k = 0;
            for (float z = -half + 10f; z < half - 10f; z += 20f)
            {
                float cz = z + 10f;
                var w = new GameObject("River Water " + (++k)).AddComponent<Wildwood.WildwoodWater>();
                w.transform.SetParent(river, false); w.transform.localPosition = new Vector3(CaveX(cz), 0f, cz);
                float wide = Mathf.Max(CaveXHalf(z), CaveXHalf(z + 20f), CaveXHalf(cz)) + 15f;   // (+ how far the river swings in 20 m)
                w.halfSize = new Vector2(wide, 10.5f); w.box = true; w.dryAbove = PoolDryAbove; w.label = "the river";
                if (k % 3 == 1) w.gameObject.AddComponent<Ashvale.Audio.WaterSound>().half = new Vector2(CaveXHalf(cz), 10f);   // the river runs through it
            }
        }

        /// <summary>A blue crystal growing on an islet: its light, and a pick takes it (then it's dark for good).</summary>
        static void CaveCrystal(Transform parent, Vector3 world, float yaw, string id)
        {
            var go = new GameObject("Blue Crystal"); go.transform.SetParent(parent, true);
            go.transform.position = world; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.layer = interactLayer;
            var model = Kit("GK_CaveCrystal", go.transform, Vector3.zero, 0f, 1f);
            var dug = Kit("GK_CaveCrystalMined", go.transform, Vector3.zero, 0f, 1f);
            if (dug != null) dug.SetActive(false);
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(go.transform, false); l.transform.localPosition = Vector3.up * 1.4f;
            l.type = LightType.Point; l.range = 11f; l.intensity = 2.6f; l.shadows = LightShadows.None; l.color = new Color(0.4f, 0.65f, 1f);
            var c = go.AddComponent<SphereCollider>(); c.radius = 1.1f; c.center = Vector3.up * 0.6f; c.isTrigger = false;
            var v = go.AddComponent<OreVein>(); v.ore = EmberfallCrafts.BlueCrystal; v.tier = 1; v.amount = 2; v.strikes = 3; v.persistId = id; v.dugModel = dug;
            go.AddComponent<WarmthSource>(); go.AddComponent<CrystalAura>();   // it warms, more than a fire (the user, 2026-11-24); dug out, it goes cold
        }

        /// <summary>A plank walk from one islet to the next, laid in 4 m lengths (GK_CavePlanks), its deck walkable.</summary>
        static void Planks(Transform parent, Islet a, Islet b, int i)
        {
            Vector3 d = b.c - a.c; d.y = 0f; float len = d.magnitude; if (len > 48f) return;
            Vector3 dir = d / len;
            Vector3 from = a.c + dir * (a.r - 1.2f), to = b.c - dir * (b.r - 1.2f);
            float run = (to - from).magnitude; if (run < 2f) return;
            int n = Mathf.CeilToInt(run / 4f);
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            var walk = new GameObject("Planks " + (i + 1)).transform; walk.SetParent(parent, false);
            for (int s = 0; s < n; s++)
            {
                float t = (s + 0.5f) / n;
                Vector3 p = Vector3.Lerp(from, to, t); p.y = 0f;
                var seg = Kit("GK_CavePlanks", walk, p, yaw + (s % 2 == 0 ? 1.5f : -1.5f), 1f);
                if (seg == null) continue;
                seg.transform.localScale = new Vector3(1f, 1f, run / n / 4f + 0.02f);
                var col = new GameObject("Deck"); col.transform.SetParent(seg.transform, false); col.layer = groundLayer;
                var bc = col.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.3f, 0f); bc.size = new Vector3(1.4f, 0.1f, 4f);
            }
        }
    }
}
