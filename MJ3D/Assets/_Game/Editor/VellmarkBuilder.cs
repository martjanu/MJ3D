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
        const float HalfX = 400f, HalfZ = 320f, TerrainHeight = 120f, BaseY = 20f;
        /// <summary>Mountain tops above this are Not Walkable: the ring of mountains is the edge of the world.</summary>
        const float PeakLine = 25f;
        const float SeaLevel = -0.9f;

        static Transform root; static CityKit kit; static Mesh meshBank; static int meshCount;
        static readonly List<Light> lamps = new List<Light>();
        static readonly List<(Vector2 c, float r)> taken = new List<(Vector2, float)>();   // round footprints (props, landmarks)
        static readonly List<Vector2> bridgeEnds = new List<Vector2>();   // pairs: the two landings of each bridge (checked after the bake)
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
            lamps.Clear(); taken.Clear(); boxes.Clear(); spots.Clear(); bridgeEnds.Clear(); rng = new System.Random(11);
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Chapter5 Vellmark")) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter5 Vellmark");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials", "City");
            var scene = BuilderUtil.NewEmptyScene();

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
            dso.FindProperty("moonColor").colorValue = new Color(0.45f, 0.55f, 0.85f); dso.FindProperty("moonIntensity").floatValue = 0.03f;   // the edges of the city go dark at night; the lamps light the streets (the user, 2026-11-06)
            dso.FindProperty("ambientDay").colorValue = new Color(0.5f, 0.55f, 0.62f); dso.FindProperty("ambientNight").colorValue = new Color(0.012f, 0.014f, 0.026f);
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
            BuildEmbankments();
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

            var mgr = new GameObject("Vellmark Manager"); WireDuels(mgr.AddComponent<VellmarkManager>());
            var wg = mgr.AddComponent<WindowGlow>(); var wso = new SerializedObject(wg); var wm = wso.FindProperty("materials"); wm.arraySize = 1;
            wm.GetArrayElementAtIndex(0).objectReferenceValue = kit.glass; wso.ApplyModifiedPropertiesWithoutUndo();
            var spawner = mgr.AddComponent<NpcSpawner>();
            var sso = new SerializedObject(spawner); sso.FindProperty("includeDatabaseResidents").boolValue = false;
            var ra = sso.FindProperty("residents"); ra.arraySize = people.Count; for (int i = 0; i < people.Count; i++) ra.GetArrayElementAtIndex(i).objectReferenceValue = people[i];
            sso.ApplyModifiedPropertiesWithoutUndo();

            Physics.SyncTransforms();
            BuildRoofVolumes();
            surface.BuildNavMesh();
            // the walls: no way through anywhere but the gates. Anywhere a walk still gets from just inside the wall
            // line to just outside it gets a sealing piece of wall, then the bake runs again
            for (int pass = 0; pass < 3; pass++)
            {
                int closed = SealWallGaps(parent: root.Find("Walls"));
                Debug.Log("[Vellmark] wall gap pass " + pass + ": closed " + closed);
                if (closed == 0) break;
                Object.DestroyImmediate(root.Find("Roof Volumes").gameObject);
                Physics.SyncTransforms(); BuildRoofVolumes(); surface.BuildNavMesh();
            }
            // the rule: any ground you can see you can click and walk to. Courtyards the houses close in completely
            // are opened by taking down the house nearest them, then the bake runs again
            for (int pass = 0; pass < 6; pass++)
            {
                var islands = FindIslands();
                if (islands.Count == 0) break;
                var houses = root.Find("Houses"); var removed = new HashSet<GameObject>(); int pockets = 0;
                var pocketParent = root.Find("Pocket Volumes"); if (pocketParent == null) { pocketParent = new GameObject("Pocket Volumes").transform; pocketParent.SetParent(root, false); }
                int notWalkable = UnityEngine.AI.NavMesh.GetAreaFromName("Not Walkable");
                foreach (var isl in islands)
                {
                    var bc = isl.bounds.center; float ground = HeightAt(bc.x, bc.z);
                    if (isl.bounds.min.y > ground + 0.6f)
                    {
                        // a roof, a stall top, a crate: up off the ground, so not walkable — the volume starts well above
                        // the street so a long NavMesh triangle's bounds can never cut into the ground under it
                        float y0 = ground + 0.45f, y1 = isl.bounds.max.y + 1f;
                        var go = new GameObject("No Top"); go.layer = groundLayer; go.transform.SetParent(pocketParent, false); go.transform.position = new Vector3(bc.x, (y0 + y1) / 2f, bc.z);
                        var v = go.AddComponent<NavMeshModifierVolume>(); v.center = Vector3.zero; v.size = new Vector3(isl.bounds.size.x + 0.6f, y1 - y0, isl.bounds.size.z + 0.6f); v.area = notWalkable;
                        pockets++; continue;
                    }
                    if (isl.area < 4f)
                    {
                        // a crack between two buildings: not walkable, so a click there snaps to the street beside it
                        if (isl.bounds.size.x > 6f || isl.bounds.size.z > 6f) continue;
                        var go = new GameObject("No Crack"); go.layer = groundLayer; go.transform.SetParent(pocketParent, false); go.transform.position = new Vector3(bc.x, ground + 0.5f, bc.z);
                        var v = go.AddComponent<NavMeshModifierVolume>(); v.center = Vector3.zero; v.size = new Vector3(isl.bounds.size.x + 0.4f, 2f, isl.bounds.size.z + 0.4f); v.area = notWalkable;
                        pockets++; continue;
                    }
                    // ground closed in by houses: take down the nearest one
                    GameObject best = null; float bd = 6f;
                    foreach (Transform h in houses)
                    {
                        if (removed.Contains(h.gameObject)) continue;
                        foreach (var c in h.GetComponents<Collider>()) { float d = Vector3.Distance(c.ClosestPoint(bc), bc); if (d < bd) { bd = d; best = h.gameObject; } }
                    }
                    if (best != null && removed.Add(best)) Object.DestroyImmediate(best);
                }
                Debug.Log("[Vellmark] reachability pass " + pass + ": " + islands.Count + " cut-off patches, removed " + removed.Count + " houses, closed " + pockets + " raised tops / cracks");
                if (removed.Count == 0 && pockets == 0) break;
                Object.DestroyImmediate(root.Find("Roof Volumes").gameObject);
                Physics.SyncTransforms(); BuildRoofVolumes(); surface.BuildNavMesh();
            }
            Debug.Log("[Vellmark] cut-off patches left: " + FindIslands().Count);
            SnapSpotsToNavMesh();
            {
                ScanGround(out var holes, out var islands);
                var sbH = new System.Text.StringBuilder(); for (int i = 0; i < Mathf.Min(12, holes.Count); i++) sbH.Append(holes[i].ToString("F0") + " ");
                Debug.Log("[Vellmark] walkability: " + holes.Count + " ground points without NavMesh, " + islands.Count + " cut off " + sbH);
                var path = new UnityEngine.AI.NavMeshPath();
                for (int i = 0; i + 1 < bridgeEnds.Count; i += 2)
                {
                    bool okA = UnityEngine.AI.NavMesh.SamplePosition(G(bridgeEnds[i]) + Vector3.up, out var ha, 2f, UnityEngine.AI.NavMesh.AllAreas);
                    bool okB = UnityEngine.AI.NavMesh.SamplePosition(G(bridgeEnds[i + 1]) + Vector3.up, out var hb, 2f, UnityEngine.AI.NavMesh.AllAreas);
                    string st = okA && okB && UnityEngine.AI.NavMesh.CalculatePath(ha.position, hb.position, UnityEngine.AI.NavMesh.AllAreas, path) ? path.status.ToString() : "no ends";
                    float len = 0f; for (int k = 1; k < path.corners.Length; k++) len += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                    Debug.Log("[Vellmark] bridge " + (i / 2) + ": " + st + " " + len.ToString("F0") + " m");
                }
            }
            string navPath = SceneDir + "/NavMesh-Vellmark.asset"; AssetDatabase.DeleteAsset(navPath); AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            VellmarkAct1.Apply(root, spawner);   // after the bake: its spots stand on the NavMesh
            VellmarkAct2.Apply(root, spawner, mgr.GetComponent<VellmarkManager>());
            VellmarkAct2B.Apply(root, spawner, mgr.GetComponent<VellmarkManager>());
            VellmarkInteriorsBuilder.AddDoors(root);   // the doors into the big buildings (their rooms: VellmarkInteriors)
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
            var scene = BuilderUtil.NewEmptyScene();
            var go = new GameObject("Chapter V Test Starter"); go.AddComponent<Chapter5TestStarter>().hour = 10f;
            var camGo = new GameObject("Placeholder Camera"); var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            EditorSceneManager.SaveScene(scene, TestDir + "/Chapter5Test_Vellmark.unity");
        }

        // ====================================================================== materials

        static Material Mat(string name, Color c, float smooth = 0.15f, string tex = null, float metal = 0f, Color? emission = null, float tile = 1f)
        {
            var m = BuilderUtil.LitMaterial(MatDir + "/" + name + ".mat", c, smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null)
            {
                BuilderUtil.ApplyTextures(m, "Assets/_Game/Art/Textures/" + tex);
                m.SetTextureScale("_BaseMap", new Vector2(tile, tile));
            }
            BuilderUtil.SetEmission(m, emission);
            m.enableInstancing = true;
            return m;
        }

        static Material Transparent(string name, Color c, float smooth) => BuilderUtil.MakeTransparent(Mat(name, c, smooth));

        internal static CityKit MakeKit()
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
            // the edge of the world: mountains on the north, east and south (the west is open sea)
            float dEdge = Mathf.Min(HalfX - x, Mathf.Min(HalfZ - z, z + HalfZ));
            float ridge = 0.7f + 0.6f * Mathf.PerlinNoise(x * 0.02f + 31f, z * 0.02f + 5f);
            h += 85f * ridge * Smooth(115f, 15f, dEdge);   // (the sea clamp below still wins west of the shore: headland cliffs)
            // the sea west of the shore, the bay, the river and the pond
            if (x < VellmarkMap.ShoreX) h = Mathf.Min(h, -4f - (VellmarkMap.ShoreX - x) * 0.08f);
            // the basin drops on its own side of the quay edge: a drop that started on the land side left a steep
            // sliver of bank behind the quay wall that looked like ground and wasn't walkable
            if (VellmarkMap.Inside(VellmarkMap.Bay, p)) h = Mathf.Min(h, Mathf.Lerp(h, -4f, Smooth(0.3f, 1.8f, VellmarkMap.DistToPolygonEdge(VellmarkMap.Bay, p))));
            float rd = VellmarkMap.RiverDist(p); float hw = VellmarkMap.RiverWidth * 0.5f;
            // river and pond are stone-walled channels: a straight drop at the edge, no sloping bank that looks like
            // ground but is under the water's Not Walkable volume (BuildEmbankments puts the walls on the drop)
            if (rd < hw + 0.6f) h = Mathf.Min(h, Mathf.Lerp(-2.6f, h, Smooth(hw - 0.3f, hw + 0.6f, rd)));
            float pd = Vector2.Distance(p, VellmarkMap.Pond);
            if (pd < VellmarkMap.PondRadius + 0.6f) h = Mathf.Min(h, Mathf.Lerp(-1.8f, h, Smooth(VellmarkMap.PondRadius - 0.3f, VellmarkMap.PondRadius + 0.6f, pd)));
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

        const string MiraPath = "Assets/_Game/Data/Enemies/DuelMira.asset";

        /// <summary>Chapter V duels: the enemy body and the duellists (Mira Vesk here: her V5_mira swordswoman,
        /// quick and light on her feet). Health and damage are set per duel from the hero's own health.</summary>
        public static void WireDuels(VellmarkManager vm)
        {
            var mira = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>(MiraPath);
            if (mira == null) { mira = ScriptableObject.CreateInstance<AI.EnemyDefinition>(); AssetDatabase.CreateAsset(mira, MiraPath); }
            mira.name = "DuelMira"; mira.id = "enemy_duel_mira"; mira.displayName = "Mira Vesk"; mira.tags = Combat.CreatureTag.None;
            mira.maxHealth = 400f; mira.armor = 3f; mira.moveSpeed = 4.6f; mira.aggroRange = 40f; mira.leashRange = 80f; mira.relentless = true;
            mira.attackDamage = 10f; mira.attackRange = 1.6f; mira.windup = 0.4f; mira.recovery = 0.45f; mira.attackCooldown = 1.1f;
            mira.xp = 0; mira.lootTable = null; mira.creature = AI.CreatureKind.None; mira.scale = 1f;
            // her own look (Blender, approved 2026-10-27); the swordswoman she borrowed before, if it isn't built
            mira.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_mira.prefab");
            if (mira.visualPrefab == null) mira.visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Resources/Visuals/V5_warrior_f.prefab");
            EditorUtility.SetDirty(mira); AssetDatabase.SaveAssets();
            vm.enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemy.prefab").GetComponent<AI.EnemyAI>();
            vm.duelists = new[] { mira };
            EditorUtility.SetDirty(vm);
        }

        static Vector3 G(Vector2 p) => new Vector3(p.x, HeightAt(p.x, p.y), p.y);
        static Vector3 G(float x, float z) => new Vector3(x, HeightAt(x, z), z);

        static void BuildWater()
        {
            var mSea = Transparent("VM Sea", new Color(0.1f, 0.24f, 0.3f, 0.86f), 0.92f); mSea.SetFloat("_Metallic", 0.15f);
            var seaShader = Shader.Find("Ashvale/Sea"); if (seaShader != null) { mSea.shader = seaShader; EditorUtility.SetDirty(mSea); }
            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane); sea.name = "Sea"; Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.SetParent(root, false); sea.transform.position = new Vector3(0f, SeaLevel, 0f); sea.transform.localScale = new Vector3(400f, 1f, 400f);   // 4 km: open water to the horizon, no edge of the world (the shader is world-space)
            sea.GetComponent<Renderer>().sharedMaterial = mSea;
            if (sea.GetComponent<SeaSurface>() == null) sea.AddComponent<SeaSurface>();
            // the seabed beyond the terrain, so nothing shows through the water past the map's edge
            var bed = GameObject.CreatePrimitive(PrimitiveType.Plane); bed.name = "Seabed"; Object.DestroyImmediate(bed.GetComponent<Collider>());
            bed.transform.SetParent(root, false); bed.transform.position = new Vector3(0f, -BaseY + 0.5f, 0f); bed.transform.localScale = new Vector3(400f, 1f, 400f);
            bed.GetComponent<Renderer>().sharedMaterial = Mat("VM Seabed", new Color(0.05f, 0.09f, 0.1f), 0.05f);
        }

        /// <summary>Walks every land edge of the city wall in 1.5 m steps (away from the gates): if the NavMesh lets a
        /// straight walk through from 5 m inside to 5 m outside, there's a gap — a 5 m piece of wall goes over it.</summary>
        static int SealWallGaps(Transform parent)
        {
            var W = VellmarkMap.Wall; int n = 0; var sealedAt = new List<Vector2>();
            for (int i = 0; i < W.Length - 1; i++)   // the last edge is the shore (quay, bay, breakwaters)
            {
                Vector2 a = W[i], b = W[i + 1]; float L = Vector2.Distance(a, b); Vector2 dir = (b - a) / L, nrm = new Vector2(-dir.y, dir.x);
                if (VellmarkMap.Inside(VellmarkMap.Wall, (a + b) / 2f + nrm * 3f)) nrm = -nrm;   // outward
                for (float t = 0.75f; t < L; t += 1.5f)
                {
                    var s0 = a + dir * t;
                    bool nearGate = false; foreach (var g in VellmarkMap.Gates) if (Vector2.Distance(g.at, s0) < 10f) nearGate = true;
                    if (nearGate || VellmarkMap.RiverDist(s0) < VellmarkMap.RiverWidth * 0.5f + 1f) continue;
                    bool done = false; foreach (var q in sealedAt) if (Vector2.Distance(q, s0) < 2f) done = true;
                    if (done) continue;
                    var pin = G(s0 - nrm * 5f); var pout = G(s0 + nrm * 5f);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(pin, out var hin, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (!UnityEngine.AI.NavMesh.SamplePosition(pout, out var hout, 1.5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                    if (UnityEngine.AI.NavMesh.Raycast(hin.position, hout.position, out _, UnityEngine.AI.NavMesh.AllAreas)) continue;   // blocked: good
                    var path = new UnityEngine.AI.NavMeshPath();
                    if (!UnityEngine.AI.NavMesh.CalculatePath(hin.position, hout.position, UnityEngine.AI.NavMesh.AllAreas, path) || path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) continue;
                    float len = 0f; for (int k = 1; k < path.corners.Length; k++) len += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                    if (len > 25f) continue;   // the way round (a gate): not a gap
                    GroundedWall(parent, s0 - dir * 2.5f, s0 + dir * 2.5f, 7f, 2.6f);
                    sealedAt.Add(s0); n++;
                    Debug.Log("[Vellmark] wall gap sealed at " + s0.ToString("F1"));
                }
            }
            return n;
        }

        /// <summary>Every piece of the baked NavMesh inside the walls (not the mountains) that has no way to the market
        /// square, grouped into patches (pieces within 3 m of each other) with their area and bounds.</summary>
        static List<(Bounds bounds, float area)> FindIslands()
        {
            var res = new List<(Bounds, float)>();
            if (!UnityEngine.AI.NavMesh.SamplePosition(G(VellmarkMap.Statue + new Vector2(0f, -12f)) + Vector3.up, out var sq, 5f, UnityEngine.AI.NavMesh.AllAreas)) return res;
            var tri = UnityEngine.AI.NavMesh.CalculateTriangulation(); var path = new UnityEngine.AI.NavMeshPath();
            var bad = new List<(Vector3 c, float a, Bounds b)>();
            var reachCache = new Dictionary<Vector2Int, bool>();
            for (int i = 0; i + 2 < tri.indices.Length; i += 3)
            {
                Vector3 a = tri.vertices[tri.indices[i]], b = tri.vertices[tri.indices[i + 1]], c = tri.vertices[tri.indices[i + 2]];
                var ctr = (a + b + c) / 3f; var c2 = new Vector2(ctr.x, ctr.z);
                if (!VellmarkMap.Inside(VellmarkMap.Wall, c2) || ctr.y > PeakLine) continue;
                float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f; if (area < 0.02f) continue;
                var key = new Vector2Int(Mathf.FloorToInt(ctr.x / 1f), Mathf.FloorToInt(ctr.z / 1f) * 1000 + Mathf.FloorToInt(ctr.y));
                if (!reachCache.TryGetValue(key, out bool ok))
                {
                    // snap onto the NavMesh first: a triangle's centroid sits off the detail surface and a path from
                    // it simply fails, which counted half the streets as cut off
                    ok = !UnityEngine.AI.NavMesh.SamplePosition(ctr, out var on, 0.6f, UnityEngine.AI.NavMesh.AllAreas)
                         || (UnityEngine.AI.NavMesh.CalculatePath(on.position, sq.position, UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete);
                    reachCache[key] = ok;
                }
                if (ok) continue;
                var bb = new Bounds(a, Vector3.zero); bb.Encapsulate(b); bb.Encapsulate(c);
                bad.Add((ctr, area, bb));
            }
            // group
            var used = new bool[bad.Count];
            for (int i = 0; i < bad.Count; i++)
            {
                if (used[i]) continue; used[i] = true;
                var bb = bad[i].b; float area = bad[i].a; var queue = new Queue<int>(); queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int k = queue.Dequeue();
                    for (int j = 0; j < bad.Count; j++)
                        if (!used[j] && Vector3.Distance(bad[k].c, bad[j].c) < 3f) { used[j] = true; bb.Encapsulate(bad[j].b); area += bad[j].a; queue.Enqueue(j); }
                }
                res.Add((bb, area));
            }
            return res;
        }

        /// <summary>Every 3 m inside the walls: ground that is not water and not inside something — is there NavMesh on it
        /// (holes), and can you walk there from the market square (islands)?</summary>
        static void ScanGround(out List<Vector3> holes, out List<Vector3> islands)
        {
            holes = new List<Vector3>(); islands = new List<Vector3>();
            int wallMask = 1 << wallLayer; var path = new UnityEngine.AI.NavMeshPath();
            if (!UnityEngine.AI.NavMesh.SamplePosition(G(VellmarkMap.Statue + new Vector2(0f, -12f)) + Vector3.up, out var sqHit, 5f, UnityEngine.AI.NavMesh.AllAreas)) return;
            float minx = float.MaxValue, maxx = float.MinValue, minz = float.MaxValue, maxz = float.MinValue;
            foreach (var w in VellmarkMap.Wall) { minx = Mathf.Min(minx, w.x); maxx = Mathf.Max(maxx, w.x); minz = Mathf.Min(minz, w.y); maxz = Mathf.Max(maxz, w.y); }
            for (float x = minx; x <= maxx; x += 3f) for (float z = minz; z <= maxz; z += 3f)
            {
                var p2 = new Vector2(x, z);
                if (!VellmarkMap.Inside(VellmarkMap.Wall, p2) || VellmarkMap.InWater(p2) || VellmarkMap.RiverDist(p2) < VellmarkMap.RiverWidth * 0.5f + 0.8f || Vector2.Distance(p2, VellmarkMap.Pond) < VellmarkMap.PondRadius + 0.8f) continue;
                if (VellmarkMap.DistToPolygonEdge(VellmarkMap.Wall, p2) < 2.5f) continue;
                var p = G(p2);
                if (Physics.CheckBox(p + Vector3.up * 1f, new Vector3(0.7f, 0.8f, 0.7f), Quaternion.identity, wallMask, QueryTriggerInteraction.Ignore)) continue;
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 1f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(h.position.y - p.y) > 0.8f) { holes.Add(p); continue; }
                UnityEngine.AI.NavMesh.CalculatePath(h.position, sqHit.position, UnityEngine.AI.NavMesh.AllAreas, path);
                if (path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) islands.Add(p);
            }
        }

        /// <summary>Stone walls down the river's banks and round the pond, from under the water up flush with the street.</summary>
        static void BuildEmbankments()
        {
            var parent = new GameObject("Embankments").transform; parent.SetParent(root, false);
            float hw = VellmarkMap.RiverWidth * 0.5f; const float floor = -2.9f, t = 0.8f;
            bool Skip(Vector2 p) => p.x < VellmarkMap.ShoreX + 1f || VellmarkMap.Inside(VellmarkMap.Bay, p) || Mathf.Abs(p.x) > HalfX - 2f || Mathf.Abs(p.y) > HalfZ - 2f;
            var r = VellmarkMap.River; int n = 0;
            for (int i = 0; i + 1 < r.Length; i++)
            {
                Vector2 a = r[i], b = r[i + 1]; float L = Vector2.Distance(a, b); Vector2 dir = (b - a) / L, nrm = new Vector2(-dir.y, dir.x);
                int steps = Mathf.Max(1, Mathf.CeilToInt(L / 4f));
                for (int k = 0; k < steps; k++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float off = (hw + t / 2f - 0.15f) * side;
                        Vector2 pa = a + dir * (L * k / steps) + nrm * off, pb = a + dir * (L * (k + 1) / steps) + nrm * off;
                        var mid = (pa + pb) / 2f;
                        if (Skip(pa) || Skip(pb) || Vector2.Distance(mid, VellmarkMap.Pond) < VellmarkMap.PondRadius + 1.5f) continue;
                        float top = (HeightAt(pa.x + nrm.x * side * 0.9f, pa.y + nrm.y * side * 0.9f) + HeightAt(pb.x + nrm.x * side * 0.9f, pb.y + nrm.y * side * 0.9f)) / 2f;
                        if (top < 0f) top = 0f;
                        kit.Embankment(parent, new Vector3(pa.x, floor, pa.y), new Vector3(pb.x, floor, pb.y), top - floor, t); n++;
                    }
            }
            const int seg = 40; float pr = VellmarkMap.PondRadius + t / 2f - 0.15f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector2 pa = VellmarkMap.Pond + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * pr, pb = VellmarkMap.Pond + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * pr;
                if (VellmarkMap.RiverDist((pa + pb) / 2f) < hw + 1f) continue;   // where the river runs in
                float top = Mathf.Max(0f, (HeightAt(pa.x * 1f + (pa.x - VellmarkMap.Pond.x) * 0.05f, pa.y + (pa.y - VellmarkMap.Pond.y) * 0.05f) + HeightAt(pb.x + (pb.x - VellmarkMap.Pond.x) * 0.05f, pb.y + (pb.y - VellmarkMap.Pond.y) * 0.05f)) / 2f);
                kit.Embankment(parent, new Vector3(pa.x, -2.1f, pa.y), new Vector3(pb.x, -2.1f, pb.y), top + 2.1f, t); n++;
            }
            Debug.Log("[Vellmark] embankment segments: " + n);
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
                // tops kept well under street level (the channel floor is −2.6): a box's corners reach past the
                // channel, and when they reached up to the street they cut holes in the ground beside it
                Vol(new Vector3(m.x, -2.4f, m.y), new Vector3(VellmarkMap.RiverWidth + 1f, 2.4f, L + 2f), Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg);
            }
            Vol(new Vector3(VellmarkMap.Pond.x, -1.8f, VellmarkMap.Pond.y), new Vector3(VellmarkMap.PondRadius * 2f + 1f, 1.8f, VellmarkMap.PondRadius * 2f + 1f), 0f);   // floor −1.8, top −0.9
            // the mountain tops: everything above the peak line is out of bounds
            Vol(new Vector3(0f, PeakLine + 60f, 0f), new Vector3(HalfX * 2f + 20f, 120f, HalfZ * 2f + 20f), 0f);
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
            foreach (var col in root.GetComponentsInChildren<Collider>())
            {
                if (col.gameObject.layer != wallLayer) continue;
                if (col.gameObject.name == "Embankment") continue;   // its top IS the street (and the bridges land on it)
                if (col is BoxCollider box)
                {
                    // the WHOLE box, foot to roof, turned with it: the bake leaves a walkable layer at ground level
                    // inside a box sunk into the terrain (walls are sunk 1.5 m, hill houses on their uphill side), which
                    // let walks pass through the city wall; roofs and wall walks go too
                    var sc = box.transform.lossyScale; var size = Vector3.Scale(box.size, sc);
                    if (size.y < 2.6f) continue;   // low things (stalls, crates, benches): their tops are handled after the bake
                    var go = new GameObject("No Solid"); go.layer = groundLayer; go.transform.SetParent(parent, false);
                    go.transform.SetPositionAndRotation(box.transform.TransformPoint(box.center) + Vector3.up * 0.3f, box.transform.rotation);
                    var v = go.AddComponent<NavMeshModifierVolume>(); v.center = Vector3.zero; v.size = new Vector3(size.x + 0.3f, size.y + 0.8f, size.z + 0.3f); v.area = notWalkable;
                    n++; continue;
                }
                var b = col.bounds;
                bool canopy = col is SphereCollider;   // tree crowns sit above head height: cover them whole
                if (!canopy && b.size.y < 2.6f) continue;
                float groundTop = float.MinValue;
                for (int cx = -1; cx <= 1; cx++) for (int cz = -1; cz <= 1; cz++)
                    groundTop = Mathf.Max(groundTop, HeightAt(b.center.x + cx * (b.extents.x + 0.5f), b.center.z + cz * (b.extents.z + 0.5f)));
                float y0 = canopy ? b.min.y - 0.3f : Mathf.Max(b.min.y + 2.2f, groundTop + 2.0f), y1 = b.max.y + 0.6f;
                if (y1 - y0 < 0.3f) continue;
                var g2 = new GameObject("No Roof"); g2.layer = groundLayer; g2.transform.SetParent(parent, false);
                g2.transform.position = new Vector3(b.center.x, (y0 + y1) / 2f, b.center.z);
                var v2 = g2.AddComponent<NavMeshModifierVolume>(); v2.center = Vector3.zero; v2.size = new Vector3(b.size.x + 1f, y1 - y0, b.size.z + 1f); v2.area = notWalkable;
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
                    foreach (var s in VellmarkMap.MainStreets) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < MainHalfWidth + 1f) li = 0;
                }
                if (li == 1 && !VellmarkMap.Inside(VellmarkMap.Wall, p) && HeightAt(x, z) > 9f) li = 2;   // the mountains: bare earth and scree, not lawn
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
                if (cuts.Count == 0) GroundedWall(parent, a, b);
                else
                {
                    float t0 = cuts[0]; float half = 7.5f / L;
                    GroundedWall(parent, a, Vector2.Lerp(a, b, t0 - half)); GroundedWall(parent, Vector2.Lerp(a, b, t0 + half), b);
                }
                { float lo = float.MaxValue; for (int k = 0; k < 8; k++) { float an = k * Mathf.PI / 4f; lo = Mathf.Min(lo, HeightAt(a.x + Mathf.Cos(an) * 3.4f, a.y + Mathf.Sin(an) * 3.4f)); }   // stands on its lowest side
                  kit.Tower(parent, new Vector3(a.x, lo - 1.5f, a.y), 3.2f, 11f + HeightAt(a.x, a.y) - lo + 1.5f); }
                taken.Add((a, 5f));
            }
            foreach (var g in VellmarkMap.Gates)
            {
                // the gate's yaw: its passage runs along the road's direction, i.e. across the wall line
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < W.Length; i++) { float d = VellmarkMap.DistToPolyline(new[] { W[i], W[(i + 1) % W.Length] }, g.at, out _, out _); if (d < bd) { bd = d; best = i; } }
                Vector2 dir = (W[(best + 1) % W.Length] - W[best]).normalized;
                // the gate's arch spans its local x, the passage runs along local z: so local x goes along the wall line
                // (it was turned 90°, standing across the opening and leaving gaps on both sides of it)
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f;
                kit.Gate(parent, G(g.at), yaw);
                taken.Add((g.at, 10f));
                Spawn("gate_" + g.id, g.at + new Vector2(-dir.y, dir.x) * 12f * (VellmarkMap.Inside(VellmarkMap.Wall, g.at + new Vector2(-dir.y, dir.x) * 12f) ? 1f : -1f), yaw);
            }
        }

        /// <summary>
        /// A stretch of city wall that stands on the ground all along: cut into pieces of ≤ 6 m, each one's foot 1.5 m
        /// below the lowest ground under it (slopes, the river it crosses), its top level with the ground at its high
        /// end + <paramref name="h"/>. A segment placed from one end's height used to hang in the air over a dip.
        /// </summary>
        static void GroundedWall(Transform parent, Vector2 a, Vector2 b, float h = 7f, float t = 2.2f)
        {
            float L = Vector2.Distance(a, b); int n = Mathf.Max(1, Mathf.CeilToInt(L / 6f));
            for (int i = 0; i < n; i++)
            {
                Vector2 pa = Vector2.Lerp(a, b, i / (float)n), pb = Vector2.Lerp(a, b, (i + 1) / (float)n);
                float lo = float.MaxValue, hi = float.MinValue;
                for (int k = 0; k <= 4; k++) for (int side = -1; side <= 1; side++)
                {
                    var q = Vector2.Lerp(pa, pb, k / 4f) + new Vector2(-(pb - pa).y, (pb - pa).x).normalized * side * (t / 2f + 0.3f);
                    float y = HeightAt(q.x, q.y); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
                float foot = lo - 1.5f, top = hi + h;
                kit.WallSegment(parent, new Vector3(pa.x, foot, pa.y), new Vector3(pb.x, foot, pb.y), top - foot, t);
            }
        }

        /// <summary>The shore: a low quay wall along the sea with the bay cut in; the breakwaters out to the sea gate; the lighthouse.</summary>
        static void BuildShoreWall(Transform parent, Vector2 a, Vector2 b)
        {
            var bay = VellmarkMap.Bay;
            // north stretch (bay's north corner up to the wall corner a? a is the south bay corner = Wall[15], b = Wall[0] north)
            GroundedWall(parent, a, bay[5], 5f, 2f);           // south of the bay
            GroundedWall(parent, bay[0], b, 5f, 2f);           // north of the bay
            // the quay around the basin (a parapet 1 m high so you can see the water)
            // ...open where each pier meets it, or the piers would be dead ends (the hero arrives on one)
            for (int i = 0; i + 1 < bay.Length; i++)
            {
                Vector2 qa = bay[i], qb = bay[i + 1]; float L = Vector2.Distance(qa, qb); Vector2 dir = (qb - qa) / L;
                var cuts = new List<(float from, float to)>();
                foreach (var p in VellmarkMap.Piers)
                {
                    var pierRoot = new Vector2(qa.x, p.y);   // pier roots sit on the quay's inner (east) edge
                    if (Mathf.Abs(qa.x - qb.x) > 0.5f) continue;   // only the straight north–south edge carries piers
                    float t = Vector2.Dot(pierRoot - qa, dir); if (t < 0f || t > L) continue;
                    cuts.Add((t - 3.5f, t + 3.5f));
                }
                cuts.Sort((x, y) => x.from.CompareTo(y.from));
                float s0 = 0f;
                foreach (var c in cuts) { if (c.from - s0 > 0.5f) kit.WallSegment(parent, G(qa + dir * s0) + Vector3.up * 0.1f, G(qa + dir * c.from) + Vector3.up * 0.1f, 1.1f, 1.2f); s0 = c.to; }
                if (L - s0 > 0.5f) kit.WallSegment(parent, G(qa + dir * s0) + Vector3.up * 0.1f, G(qb) + Vector3.up * 0.1f, 1.1f, 1.2f);
            }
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
                // the deck runs 3 m onto the quay (the bank drops into the basin over ~1.5 m, which left a gap with no
                // NavMesh between deck and street) and sits low enough that the step up from the street is small
                kit.Pier(parent, new Vector3(start.x + 3.5f, -0.05f, start.y), -90f, len + 3.5f, i == VellmarkMap.ArrivalPier ? 5f : 4f);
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
            var ar = LM("arena"); VellmarkMap.Entrance(ar, out var arFront); kit.Arena(parent, G(ar.at), ar.size.x / 2f, Mathf.Atan2(arFront.x, arFront.y) * Mathf.Rad2Deg);   // the gate faces the Guild, where the herald and Mira stand taken.Add((ar.at, ar.size.x / 2f + 3f));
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
            int n = 14; bool foodStall = false;
            for (int i = 0; i < n; i++)
            {
                float ang = i * 360f / n; var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                var at = c + dir * 20f;
                if (!VellmarkMap.Inside(sq, at)) continue;
                kit.Stall(parent, G(at), -ang + 90f, i % 3 == 0 ? kit.bannerRed : i % 3 == 1 ? kit.canvas : kit.banner);
                if (i % 2 == 0) Spot("vm_stall_" + (i / 2), G(c + dir * 21.8f), -ang - 90f, 1);
                else if (!foodStall) { Spot("vm_stall_7", G(c + dir * 21.8f), -ang - 90f, 1); foodStall = true; }   // the cook's (hot food), at the first odd stall
                taken.Add((at, 2.5f));
            }
            for (int i = 0; i < 6; i++) { float ang = i * 60f + 30f; var dir = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)); kit.Bench(parent, G(c + dir * 11f), -ang - 90f); }
            // the guild rank board and the wanted board on the square's north side
            var board = kit.Plinth(parent, G(c + new Vector2(14f, 18f)), 0f, 0.6f, 2.6f, "Rank Board");
            Spot("vm_square_", G(c + new Vector2(0, -19.5f)), 0f, 6);   // south of the fountain (its basin is 14 m round the statue), short of the stalls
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
            // bridges: each end sits on the ground of its own bank (tilted when the banks differ, as on the slope of
            // Crown Hill), the deck 0.2 m above the street; the landings on both sides are kept clear of houses
            foreach (var b in VellmarkMap.Bridges)
            {
                VellmarkMap.DistToPolyline(VellmarkMap.River, b, out var q, out var dir);
                float yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;   // across the river (local +z = across)
                var across = new Vector2(-dir.y, dir.x);
                float len = VellmarkMap.RiverWidth + 6f;
                float hPlus = HeightAt(q.x + across.x * (len / 2f + 0.5f), q.y + across.y * (len / 2f + 0.5f));
                float hMinus = HeightAt(q.x - across.x * (len / 2f + 0.5f), q.y - across.y * (len / 2f + 0.5f));
                float pitch = -Mathf.Atan2(hPlus - hMinus, len + 1f) * Mathf.Rad2Deg;
                kit.Bridge(root, new Vector3(q.x, (hPlus + hMinus) / 2f - 0.25f, q.y), yaw, len, 6f, pitch);
                taken.Add((q, 9f));
                for (int side = -1; side <= 1; side += 2)
                    for (float k = 1f; k <= 9f; k += 4f) taken.Add((q + across * side * (len / 2f + k), 4f));   // the landing and the way off it
                bridgeEnds.Add(q + across * (len / 2f + 3f)); bridgeEnds.Add(q - across * (len / 2f + 3f));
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
                foreach (var s in VellmarkMap.MainStreets) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < MainHalfWidth) return false;
                foreach (var s in VellmarkMap.Lanes) if (VellmarkMap.DistToPolyline(s, p, out _, out _) < 1.9f) return false;
                foreach (var cap in caps) if (VellmarkMap.DistToPolyline(cap, p, out _, out _) < 2.6f) return false;   // a street's dead end stays open
                foreach (var br in VellmarkMap.Bridges) if (Vector2.Distance(p, br) < 10f) return false;
                foreach (var g in VellmarkMap.Gates) if (Vector2.Distance(p, g.at) < 16f) return false;
            }
            if (BoxHit(c, w, d, yaw, margin)) return false;
            // the way to its own door stays open (no house built with its door against a neighbour's wall)
            var front = DoorFront(c, d, yaw);
            if (BoxHit(front, 2.4f, 3.2f, yaw, 0f)) return false;
            // round footprints (landmarks, trees, the square) — against the box's corners and centre
            foreach (var t in taken) { if (Vector2.Distance(t.c, c) < t.r + Mathf.Max(w, d) * 0.5f + margin) { foreach (var k in Corners(c, w, d, yaw)) if (Vector2.Distance(t.c, k) < t.r + margin) return false; if (Vector2.Distance(t.c, c) < t.r) return false; } }
            return true;
        }

        /// <summary>The chase houses (VellmarkAct4.RoofHouses), as the city had them before the wide streets (2026-11-01).</summary>
        public static readonly (Vector2 c, float yaw, float w, float d)[] ChaseHouses =
        {
            (new Vector2(-43.972f, 58.933f), 350.54f, 7.104f, 9.040f), (new Vector2(-37.481f, 62.272f), 350.54f, 5.131f, 5.662f),
            (new Vector2(-37.680f, 68.636f), 169.38f, 5.534f, 5.404f), (new Vector2(-38.808f, 79.143f), 169.38f, 5.893f, 6.157f),
            (new Vector2(-40.918f, 84.706f), 349.38f, 4.845f, 5.381f),
        };

        /// <summary>Main streets' half width for houses (was 3.8 m: wider streets, the user 2026-11-01).</summary>
        const float MainHalfWidth = 5f;
        // a short stretch past every street's dead end, kept free of houses (so no lane runs into a wall)
        static readonly List<Vector2[]> caps = new List<Vector2[]>();

        /// <summary>The patch of street in front of a house's door (local -z), kept clear.</summary>
        static Vector2 DoorFront(Vector2 c, float d, float yaw)
        {
            var f = Quaternion.Euler(0f, yaw, 0f) * Vector3.back;
            return c + new Vector2(f.x, f.z) * (d / 2f + 1.7f);
        }

        /// <summary>Reserve the patch in front of a new house's door, so later houses keep off it.</summary>
        static void KeepDoorClear(Vector2 c, float d, float yaw) => boxes.Add((DoorFront(c, d, yaw), 2.4f, 3.2f, yaw));

        static void MakeCaps()
        {
            caps.Clear();
            var all = new List<Vector2[]>(VellmarkMap.Lanes); all.AddRange(VellmarkMap.MainStreets);
            for (int k = 0; k < all.Count; k++)
            {
                var line = all[k];
                bool avenue = k >= VellmarkMap.Lanes.Length + VellmarkMap.RoadCount;
                for (int end = 0; end < 2; end++)
                {
                    if (avenue && end == 0) continue;   // an avenue starts at a door: that end is meant to meet a wall
                    Vector2 e = end == 0 ? line[0] : line[line.Length - 1], prev = end == 0 ? line[1] : line[line.Length - 2];
                    bool joins = false;
                    for (int j = 0; j < all.Count && !joins; j++) if (j != k && VellmarkMap.DistToPolyline(all[j], e, out _, out _) < 4f) joins = true;
                    if (joins || !VellmarkMap.Inside(VellmarkMap.Wall, e)) continue;
                    var dir = (e - prev).normalized;
                    caps.Add(new[] { e, e + dir * 8f });
                }
            }
        }

        static void BuildDistricts()
        {
            var parent = new GameObject("Houses").transform; parent.SetParent(root, false);
            int houses = 0;
            MakeCaps();
            // the five houses The Fall's roof chase runs over (VellmarkAct4 gives them flat roofs): where and as they've
            // always stood, put down first so the rest of the block fills round them
            foreach (var h in ChaseHouses)
            {
                kit.BrickHouse(parent, G(h.c), h.yaw, h.w, h.d, 2);
                boxes.Add((h.c, h.w, h.d, h.yaw)); KeepDoorClear(h.c, h.d, h.yaw); houses++;
                foreach (var (at, _) in kit.doors) { var wp = G(h.c) + Quaternion.Euler(0, h.yaw, 0) * at; spots.Add(("vm_door_" + VellmarkMap.DistrictAt(h.c) + "_" + houses, new Vector3(wp.x, HeightAt(wp.x, wp.z), wp.z), h.yaw + 180f, false)); }
            }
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
                            float setback = (main ? MainHalfWidth + 1.7f : 3.6f) + dep / 2f;
                            var c = edge + nrm * side * setback;
                            // front faces the lane: local −z toward the street → forward (+z) points away from the lane
                            Vector2 away = nrm * side; float yaw = Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg;
                            if (Clear(c, w, dep, yaw, d, 0.6f))
                            {
                                var pos = G(c);
                                if (tier == "manor") kit.Manor(parent, pos, yaw, w, dep, floors, rng.NextDouble() < 0.4, "Manor");
                                else if (tier == "shack") kit.Shack(parent, pos, yaw, w, dep);
                                else kit.BrickHouse(parent, pos, yaw, w, dep, floors);
                                boxes.Add((c, w, dep, yaw)); KeepDoorClear(c, dep, yaw); houses++;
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
                    foreach (var y2 in new[] { yaw, 0f, 90f, 180f, 270f })
                    {
                        if (!Clear(c, w, dep, y2, d, 0.3f)) continue;
                        var pos = G(c);
                        if (tier == "manor") kit.Manor(parent, pos, y2, w, dep, floors, rng.NextDouble() < 0.3, "Manor");
                        else if (tier == "shack") kit.Shack(parent, pos, y2, w, dep);
                        else kit.BrickHouse(parent, pos, y2, w, dep, floors);
                        boxes.Add((c, w, dep, y2)); KeepDoorClear(c, dep, y2); houses++;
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

        /// <summary>
        /// Every schedule spot in the open scene onto the walkable ground (within 5 m), after the bake: door spots were
        /// planned inside a house's footprint, the pier spot under the deck, lane spots on cut-off patches — 45 of them
        /// 1.3–4.1 m off the NavMesh, so people were snapped at spawn and never stood where the plan put them.
        /// Returns how many moved.
        /// </summary>
        [MenuItem("Ashvale/Chapter 5/Snap Vellmark spots onto the NavMesh")]
        public static int SnapSpotsToNavMesh()
        {
            int moved = 0, lost = 0;
            foreach (var s in Object.FindObjectsByType<NpcSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Vector3 p = s.transform.position;
                if (s.id != null && s.id.StartsWith("vm_chase_")) continue;   // Act 4's route: some are up on the roofs (VellmarkAct4 places them)
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 5f, UnityEngine.AI.NavMesh.AllAreas)) { lost++; Debug.LogWarning("[Vellmark] spot " + s.id + " has no NavMesh within 5 m at " + p.ToString("F1")); continue; }
                if (Vector3.Distance(hit.position, p) < 0.3f) continue;
                Undo.RecordObject(s.transform, "Snap spot");
                s.transform.position = hit.position + Vector3.up * 0.05f;
                moved++;
            }
            if (moved > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[Vellmark] spots snapped onto the NavMesh: " + moved + (lost > 0 ? ", " + lost + " with none near" : ""));
            return moved;
        }

        /// <summary>A named spot (or a cluster of n spots around it, named id1..idn, roaming between each other).</summary>
        static void Spot(string id, Vector3 at, float yaw, int n)
        {
            if (n <= 1) { spots.Add((id, at, yaw, false)); return; }
            for (int i = 0; i < n; i++) { float ang = i * 360f / n; var off = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), 0, Mathf.Sin(ang * Mathf.Deg2Rad)) * (n >= 4 ? 5f : 2.5f); spots.Add((id + (i + 1), new Vector3(at.x + off.x, HeightAt(at.x + off.x, at.z + off.z), at.z + off.z), yaw, false)); }
        }

        // ====================================================================== the people

        static readonly List<NpcDefinition> people = new List<NpcDefinition>();

        /// <summary>A stallholder's two breaks: the first starts 7:30 + 37.5 min × the stall, the second five hours later;
        /// each lasts 1 h 52 min, so three of eight are away at a time through the day.</summary>
        public const float MarketBreakLength = 1.875f;
        public static float MarketBreakA(int stall) => 7.5f + 0.625f * stall;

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
                if (p == kv.Key || p == "vm_stall_") continue;   // a stall is its keeper's own: no drifting to the next one (the user, 2026-11-01)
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
                list.Sort((a, b) => a.startHour.CompareTo(b.startHour));   // NpcDefinition.Current needs them in order (the last wraps past midnight)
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
            // the stallholders: at their stall 7–20, each with two set breaks (fetching stock, then a bite at the Crown &
            // Anchor), staggered so about five in eight are selling at any hour of the day (the user, 2026-11-01: "about
            // 60 %"); never a random wander. In the festival everyone stays at the stall (MarketHours, at run time).
            string[] keepers = { "Hob Pennywort", "Marla Finch", "Dorrin Vale", "Isolde Crane", "Pell Marrow", "Wenna Tallow", "Gaspard Rook", "Tilda Crumb" };
            var stallIds = new List<string>(); foreach (var k in made.Keys) if (k.StartsWith("vm_stall_")) stallIds.Add(k);
            stallIds.Sort((a, b) => int.Parse(a.Substring(9)).CompareTo(int.Parse(b.Substring(9))));
            for (int i = 0; i < stallIds.Count; i++)
            {
                int idx = int.Parse(stallIds[i].Substring(9));
                float a = MarketBreakA(idx), b = a + 5f, len = MarketBreakLength;
                string home = Pick(Doors(District.OldTown));
                Add("merchant_" + idx, keepers[idx % keepers.Length], "Merchant", idx % 2 == 0 ? "merchant" : "commoner_f",
                    7f, stallIds[i], "selling", a, home, "fetching stock", a + len, stallIds[i], "selling",
                    b, "vm_market_inn_door", "having a bite at the Crown & Anchor", b + len, stallIds[i], "selling", 20f, home, "at home");
            }
            Add("bard", "Finnegan Lark", "Bard", "bard", 9f, "vm_bard_spot", "singing on the square", 21f, "vm_market_inn_door", "at the inn", 2f, Pick(Doors(District.Lowtown)), "asleep");
            Add("priest", "Father Orrin", "Priest of the Tides", "priest", 6f, "vm_cathedral_door", "at the cathedral", 22f, "vm_cathedral_door", "at prayer");
            Add("official", "Clerk Ambrose Pike", "Clerk of the Magistracy", "official", 8f, "vm_magistracy_door", "on the Magistracy's business", 12f, sq, "reading proclamations", 14f, "vm_magistracy_door", "at the Magistracy", 20f, Pick(Doors(District.CrownHill)), "at home");
            Add("lamplighter", "Old Tobin", "Lamplighter", "lamplighter", 18f, First("vm_lane_OldTown_"), "lighting the lamps", 19f, sq, "lighting the lamps", 20f, First("vm_lane_Harbour_"), "lighting the lamps", 22f, Pick(Doors(District.Lowtown)), "at home", 6f, Pick(Doors(District.Lowtown)), "asleep");
            // the harbour
            for (int i = 0; i < 4; i++) Add("sailor_" + i, new[] { "Jax", "Tomlin", "Ruddy Kell", "Bosun Marr" }[i], "Sailor", "sailor", 6f, i % 2 == 0 ? quay : pier, "working the quay", 19f, "vm_harbour_inn_door", "at the Drowned Gull", 1f, pier, "asleep on the pier");
            for (int i = 0; i < 3; i++) Add("fisher_" + i, new[] { "Old Nettie", "Cob Haddock", "Weylan" }[i], "Fisherman", "fisherman", 5f, i == 0 ? "vm_fishing_dock1" : fm, i == 0 ? "fishing" : "at the fish market", 18f, Pick(Doors(District.Harbour)), "at home");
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
