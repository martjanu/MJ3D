using System.Collections.Generic;
using Ashvale.Mountain;
using Ashvale.Quests;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VIII's scene: the four mountain regions side by side (1000 m apart), each a 320 m terrain with a winding
    /// way up from south to north, ridges, walls of mountain round the edges, its snowline and its climate.
    /// Menu "Ashvale/Build Chapter VIII Greyspine (scene)".
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const string ScenePath = SceneDir + "/Greyspine.unity";
        public const float RegionHalf = 160f, RegionHeight = 220f, Spacing = 1000f;

        /// <summary>One region's ground: how it rises, how rough it is, where the snow starts, its altitude.</summary>
        public class Shape
        {
            public int index;
            public float y0, y1, ridge, wayAmp, wayFreq, wayPhase, wayX;
            public float snowLine, baseAltitude;
            public bool southOpen, northOpen;
            /// <summary>Bare rock everywhere (the caves under the mine): no grass, no snow.</summary>
            public bool rock;
            /// <summary>A flat shelf (Emberfall): centre, radius, height; 0 radius = none.</summary>
            public Vector2 shelf; public float shelfR, shelfY;
            /// <summary>Sheer bands across the way that need gear (the 4th region): local z of each, height.</summary>
            public float[] walls = new float[0]; public float wallH;
            /// <summary>The far side of the high crossing: past the far edge the mountain drops away in a sheer face
            /// (Vaelor's way down; the 4th region).</summary>
            public bool dropNorth;
            /// <summary>Frozen ponds (x, z, radius): a level basin at the way's height there.</summary>
            public Vector3[] ponds = new Vector3[0];
            public bool OnPond(float x, float z, float margin) { foreach (var p in ponds) if (new Vector2(x - p.x, z - p.y).magnitude < p.z + margin) return true; return lake.z > 0f && new Vector2(x - lake.x, z - lake.y).magnitude < lake.z + margin + 4f; }
            /// <summary>The lake under the falls the caves' river comes out by (x, z, radius; 0 = none): a level basin (the
            /// Foothills, by the chapter's start: the user, 2026-11-24).</summary>
            public Vector3 lake;
            public float LakeY => Mathf.Lerp(y0, y1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-RegionHalf, RegionHalf, lake.y))) + 1.5f;
            public float PondY(Vector3 p) => Mathf.Lerp(y0, y1, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-RegionHalf, RegionHalf, p.y))) - 0.3f;

            public float WayX(float z) => wayX + Mathf.Sin(z * wayFreq + wayPhase) * wayAmp;

            public float HeightAt(float x, float z)
            {
                float H = RegionHalf;
                float t = Mathf.InverseLerp(-H, H, z);
                float y = Mathf.Lerp(y0, y1, Mathf.SmoothStep(0f, 1f, t));
                float way = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 22f, Mathf.Abs(x - WayX(z))));   // 0 on the way, 1 off it
                float seed = index * 17.3f;
                float ridged = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.012f + seed, z * 0.012f + seed * 0.7f) * 2f - 1f);
                y += ridged * ridged * ridge * way;
                y += (Mathf.PerlinNoise(x * 0.04f + seed * 2f, z * 0.04f + 3.3f) - 0.5f) * 5f * (0.4f + 0.6f * way);
                // the walls of mountain round the region, open where the way goes on
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                float wall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(H - 34f, H - 4f, edge)) * 70f;
                bool atEnd = Mathf.Abs(z) > H - 40f && Mathf.Abs(x - WayX(z)) < 16f && (z > 0f ? northOpen : southOpen);
                if (atEnd) wall *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 16f, Mathf.Abs(x - WayX(z))));
                y += wall;
                if (shelfR > 0f)
                {
                    float d = new Vector2(x - shelf.x, z - shelf.y).magnitude;
                    y = Mathf.Lerp(shelfY + (Mathf.PerlinNoise(x * 0.05f, z * 0.05f) - 0.5f) * 1.2f, y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shelfR, shelfR + 25f, d)));
                }
                foreach (var wz in walls) y += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(wz - 1.5f, wz + 1.5f, z)) * wallH;
                foreach (var p in ponds)
                {
                    float d = new Vector2(x - p.x, z - p.y).magnitude;
                    y = Mathf.Lerp(PondY(p), y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.z, p.z + 16f, d)));
                }
                if (lake.z > 0f)
                {
                    float d = new Vector2(x - lake.x, z - lake.y).magnitude;
                    y = Mathf.Lerp(LakeY - 0.25f + (Mathf.PerlinNoise(x * 0.2f, z * 0.2f) - 0.5f) * 0.2f, y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lake.z + 1f, lake.z + 15f, d)));
                }
                if (dropNorth) y = Mathf.Lerp(y, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(H - 27f, H - 22f, z)));
                return y;
            }
        }

        public static Shape[] Shapes()
        {
            var shapes = new[]
            {
                new Shape { index = GreyspineStory.Foothills, y0 = 4f, y1 = 42f, ridge = 26f,
                            snowLine = 75f, baseAltitude = 700f, southOpen = false, northOpen = true },
                new Shape { index = GreyspineStory.HighPass, y0 = 6f, y1 = 62f, ridge = 36f,
                            snowLine = 30f, baseAltitude = 1250f, southOpen = true, northOpen = true },
                new Shape { index = GreyspineStory.Plateau, y0 = 10f, y1 = 34f, ridge = 30f,
                            snowLine = -50f, baseAltitude = 1800f, southOpen = true, northOpen = true,
                            shelf = new Vector2(-15f, 15f), shelfR = 48f, shelfY = 24f },
                new Shape { index = GreyspineStory.Crossing, y0 = 10f, y1 = 70f, ridge = 44f,
                            snowLine = -50f, baseAltitude = 2400f, southOpen = true, northOpen = true,
                            walls = new[] { -30f, 60f }, wallH = 11f, dropNorth = true },
            };
            // the way's line is the runtime table's (the map of the Greyspine draws the same one)
            foreach (var sh in shapes) { var l = GreyspineWay.Of(sh.index); sh.wayX = l.x; sh.wayAmp = l.amp; sh.wayFreq = l.freq; sh.wayPhase = l.phase; }
            AddPonds(shapes);
            // the lake below the falls, west of the way near the chapter's start (it was on the Plateau below Emberfall)
            var foot = shapes[0]; foot.lake = new Vector3(foot.WayX(-92f) - 28f, -92f, 11f);
            return shapes;
        }

        public static Vector3 Origin(int region) => new Vector3((region - 1) * Spacing, 0f, 0f);

        [MenuItem("Ashvale/Build Chapter VIII Greyspine (scene)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            if (!MountainTextureBaker.Ready) MountainTextureBaker.Bake();
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter8 Greyspine");
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            MakeHudIcons();
            MakeQuests();
            MakeItems();
            MakeCampfirePrefab();
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            GameLighting();
            var mgr = new GameObject("Greyspine").AddComponent<GreyspineManager>();
            var surfaces = new List<NavMeshSurface>();
            var terrains = new List<(Terrain t, float[,,] paint)>();
            foreach (var sh in Shapes())
            {
                var surf = Region(mgr.transform, sh, out var terrain);
                surfaces.Add(surf);
                terrains.Add((terrain, paint)); paint = null;
            }
            Physics.SyncTransforms();
            for (int i = 0; i < surfaces.Count; i++)
            {
                surfaces[i].BuildNavMesh();
                string nav = SceneDir + "/NavMesh-Greyspine-" + (i + 1) + ".asset";
                AssetDatabase.DeleteAsset(nav);
                AssetDatabase.CreateAsset(surfaces[i].navMeshData, nav);
            }
            for (int i = 1; i < surfaces.Count; i++) surfaces[i].gameObject.SetActive(false);
            EditorSceneManager.SaveScene(scene, ScenePath);
            foreach (var (t, p) in terrains) { t.terrainData.SetAlphamaps(0, 0, p); EditorUtility.SetDirty(t.terrainData); }
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Greyspine] scene built: " + ScenePath);
        }

        static void GameLighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(1f, 0.96f, 0.9f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.46f, 0.5f, 0.58f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 220f;
            RenderSettings.fogColor = new Color(0.72f, 0.77f, 0.84f);
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = 150f;
            dso.FindProperty("dayIntensity").floatValue = 1.15f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.46f, 0.5f, 0.58f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.04f, 0.05f, 0.09f);
            dso.FindProperty("gradualNights").boolValue = true;   // (night as dark as dawn and darker, by degrees, no full moon: 2026-11-17)
            dso.FindProperty("skyDay").colorValue = new Color(0.7f, 0.77f, 0.86f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.78f, 0.6f, 0.55f);
            dso.FindProperty("skyNight").colorValue = new Color(0.02f, 0.03f, 0.06f);
            dso.FindProperty("fogStart").floatValue = 60f;
            dso.FindProperty("fogEnd").floatValue = 220f;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        static NavMeshSurface Region(Transform parent, Shape sh, out Terrain terrain)
        {
            var root = new GameObject("Region " + sh.index + " - " + GreyspineStory.RegionName(sh.index));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = Origin(sh.index);
            var region = root.AddComponent<GreyspineRegion>();
            region.index = sh.index;
            var climate = root.AddComponent<MountainClimate>();
            climate.baseAltitude = sh.baseAltitude; climate.altitudePerMeter = 8f; climate.highY = sh.y1 + sh.ridge;
            if (sh.index == GreyspineStory.Foothills) { climate.blizzardChance = 0f; climate.blizzardChanceHigh = 0.03f; climate.lightChance = 0.12f; }
            terrain = RegionTerrain(root.transform, sh);
            DressRegion(root.transform, sh, terrain);
            StickPiles(root.transform, sh);
            if (sh.index == GreyspineStory.Foothills) StartCache(root.transform, sh);
            if (sh.index == GreyspineStory.Plateau) Emberfall(root.transform, sh);
            float H = RegionHalf;
            // where he arrives: from below (south) and from above (north)
            region.entries = new Transform[2]; region.entryYaws = new[] { 0f, 180f };
            for (int e = 0; e < 2; e++)
            {
                float z = e == 0 ? -H + 46f : H - 46f;
                var t = new GameObject(e == 0 ? "Entry From Below" : "Entry From Above").transform;
                t.SetParent(root.transform, false);
                t.localPosition = new Vector3(sh.WayX(z), sh.HeightAt(sh.WayX(z), z) + 0.2f, z);
                region.entries[e] = t;
            }
            if (sh.index == GreyspineStory.Plateau) MineMouth(root.transform, sh, region);
            if (sh.lake.z > 0f) LakeFalls(root.transform, sh, region);
            if (sh.index == GreyspineStory.Crossing) YetiLairIn(root.transform, sh);
            Climbs(root.transform, sh);
            Winter(root.transform, sh);
            Springs(root.transform, sh);
            var spawner = root.AddComponent<MountainSpawner>();
            spawner.enemyPrefab = AssetDatabase.LoadAssetAtPath<AI.EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            spawner.packs = AnimalsFor(sh.index);
            if (sh.shelfR > 0f) { spawner.safeCenter = VillageCenter(sh); spawner.safeRadius = VillageRadius + 6f; }
            if (sh.northOpen) Pass(root.transform, sh, H - 22f, sh.index < GreyspineStory.Crossing ? sh.index + 1 : sh.index, 0, sh.index < GreyspineStory.Crossing);
            if (sh.southOpen) Pass(root.transform, sh, -H + 22f, sh.index - 1, 1, true);
            var surf = root.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.Children;
            surf.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surf.layerMask = 1 << groundLayer | 1 << LayerMask.NameToLayer("Wall");
            return surf;
        }

        /// <summary>
        /// The lake at the foot of the falls (the Foothills, west of the way near the chapter's start; the user, 2026-11-24:
        /// "at the start of chapter VIII a lake with a waterfall: when you've gone through the whole cave you come down that
        /// waterfall into the pond; it isn't deep, you can walk in it; once you've unlocked it you can climb up and it takes
        /// you back to level 6"). The caves' river falls out of a dark mouth high in the rock (GK_WaterfallCliff) into a
        /// shallow pond (wadeable); steps and rungs up its side lead back in (<see cref="LakeFalls"/>), once he's been down.
        /// Entry 3 of the region: where the falls drop him.
        /// </summary>
        static void LakeFalls(Transform region, Shape sh, GreyspineRegion reg)
        {
            interactLayer = LayerMask.NameToLayer("Interactable");
            float x = sh.lake.x, z = sh.lake.y, r = sh.lake.z, y = sh.LakeY;
            var root = new GameObject("Lake Below The Falls").transform; root.SetParent(region, false); root.localPosition = new Vector3(x, y, z);
            var pool = Kit("FK_MarshPool", root, new Vector3(0f, 0.05f, 0f), 0f, 1f);
            if (pool != null) pool.transform.localScale = new Vector3(r / 4f, 1f, r * 0.85f / 2.9f);
            var w = new GameObject("Lake Water").AddComponent<Wildwood.WildwoodWater>();
            w.transform.SetParent(root, false); w.halfSize = new Vector2(r * 0.95f, r * 0.8f); w.label = "the lake";
            w.gameObject.AddComponent<Ashvale.Audio.WaterSound>().half = w.halfSize;
            // the falls, on the pond's north side, falling toward the camera (on the west side they stood between it and him)
            float back = r * 0.85f;
            var cliff = Kit("GK_WaterfallCliff", root, new Vector3(0f, -0.2f, back + 1.2f), 180f, 1.15f);
            if (cliff != null)
            {
                var block = new GameObject("Rock"); block.transform.SetParent(cliff.transform, false); block.layer = wallLayer;
                var bc = block.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 7f, -2.6f); bc.size = new Vector3(13f, 14f, 3.6f);   // (behind its face: the model's front is +Z; at +2.6 it stood in the pond and shut him in, 2026-11-24)
            }
            var spray = new GameObject("Spray").AddComponent<ParticleSystem>(); spray.transform.SetParent(root, false); spray.transform.localPosition = new Vector3(0f, 0.3f, back - 0.3f);
            { var m = spray.main; m.startLifetime = 1.8f; m.startSpeed = 1.6f; m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.5f); m.startColor = new Color(0.9f, 0.95f, 1f, 0.3f); m.maxParticles = 250;
              var em = spray.emission; em.rateOverTime = 45f; var shp = spray.shape; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(3.2f, 0.4f, 1.2f);
              spray.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SceneDir + "/Snowflake.mat"); }
            { var ws = spray.gameObject.AddComponent<Ashvale.Audio.WaterSound>(); ws.half = new Vector2(2f, 3f); ws.outer = 55f; ws.loud = 0.85f; }   // the falls roar
            // the way back up, beside the falls (steps and rungs on the cliff's right side as you face it)
            var up = new GameObject("Up Beside The Falls"); up.transform.SetParent(root, false); up.layer = interactLayer;
            up.transform.localPosition = new Vector3(-3.9f, 0f, back - 0.3f);
            var uc = up.AddComponent<SphereCollider>(); uc.radius = 1.3f; uc.center = Vector3.up * 0.8f; uc.isTrigger = false;
            up.AddComponent<LakeFalls>();
            // where the falls drop him: in the pond under them, facing the way
            var e = new GameObject("Entry From The Lake").transform; e.SetParent(region, false);
            e.localPosition = new Vector3(x, y + 0.2f, z + back - 3.5f);
            var list = new System.Collections.Generic.List<Transform>(reg.entries); while (list.Count < 4) list.Add(null);
            list[3] = e; reg.entries = list.ToArray();
            var yaws = new System.Collections.Generic.List<float>(reg.entryYaws); while (yaws.Count < 4) yaws.Add(0f);
            yaws[3] = 180f; reg.entryYaws = yaws.ToArray();
        }

        /// <summary>Where the yeti lives on the High Crossing, by the way between the two ice walls: always one there, back five
        /// days after it's killed (<see cref="YetiLair"/>; the user, 2026-11-24). Boulders heaped round a hollow in the snow.</summary>
        public const float YetiLairZ = 0f, YetiLairSide = 16f;
        static void YetiLairIn(Transform region, Shape sh)
        {
            float z = YetiLairZ, x = sh.WayX(z) + YetiLairSide, y = sh.HeightAt(x, z);
            var root = new GameObject("Yeti Lair").transform; root.SetParent(region, false); root.localPosition = new Vector3(x, y, z);
            root.localRotation = Quaternion.Euler(0f, -90f, 0f);   // facing the way
            Kit("GK_SnowBoulder", root, new Vector3(3.5f, -0.3f, 2.5f), 30f, 1.3f);
            Kit("GK_SnowBoulder", root, new Vector3(-3.8f, -0.3f, 2f), 160f, 1.1f);
            Kit("GK_SnowBoulder", root, new Vector3(0.5f, -0.4f, 4.5f), 80f, 1.5f);
            Kit("GK_IceRock", root, new Vector3(-2.5f, 0f, -2.5f), 20f, 0.9f);
            Kit("GK_SnowDrift", root, new Vector3(1.5f, 0f, -3f), 0f, 1.2f);
            var lair = root.gameObject.AddComponent<YetiLair>();
            lair.yeti = AssetDatabase.LoadAssetAtPath<AI.EnemyDefinition>(EnemyDir + "/c8_yeti.asset");
            lair.enemyPrefab = AssetDatabase.LoadAssetAtPath<AI.EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
        }

        /// <summary>Where the mountain needs gear: a rope shortcut in regions 1–3 (between two bends of the way), the ice
        /// walls of the high crossing (ice axe and crampons, up and down), and the final descent at its far end.</summary>
        static void Climbs(Transform parent, Shape sh)
        {
            interactLayer = LayerMask.NameToLayer("Interactable");
            ClimbPoint Point(string name, float z, float side, string[] needs, string look, string doing)
            {
                float x = sh.WayX(z) + side;
                var go = new GameObject(name); go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(x, sh.HeightAt(x, z), z);
                go.layer = interactLayer;
                var c = go.AddComponent<SphereCollider>(); c.radius = 1.2f; c.center = Vector3.up * 0.8f; c.isTrigger = false;
                var cp = go.AddComponent<ClimbPoint>(); cp.needs = needs; cp.look = look; cp.doing = doing;
                var marker = Kit("GK_SnowRock", go.transform, Vector3.zero, 0f, 0.6f, false);
                return cp;
            }
            if (sh.index < GreyspineStory.Crossing)
            {
                var rope = new[] { EmberfallCrafts.Rope };
                var low = Point("Rope Point (below)", -60f, 6f, rope, "Above you the rock goes up in a sheer step. A rope would get you up — and save the long way round.", "You throw the rope over a spur and climb, boots scraping the rock.");
                var high = Point("Rope Point (above)", 20f, 6f, rope, "A sheer step down. With a rope you could save the long way round.", "You make the rope fast and let yourself down, hand under hand.");
                var lt = new GameObject("Land").transform; lt.SetParent(low.transform, false); lt.localPosition = Vector3.back * 2f;
                var ht = new GameObject("Land").transform; ht.SetParent(high.transform, false); ht.localPosition = Vector3.forward * 2f;
                low.to = ht; high.to = lt;
            }
            else
            {
                var ice = new[] { EmberfallCrafts.IceAxe, EmberfallCrafts.Crampons };
                foreach (var wz in sh.walls)
                {
                    var below = Point("Ice Wall (below)", wz - 5f, 0f, ice, "A wall of blue ice, three times your height. Your boots slide off it; your hands find nothing to hold.",
                        "Axe in, crampons in, axe in. You climb the ice a body's length at a time.");
                    var above = Point("Ice Wall (above)", wz + 5f, 0f, ice, "The ice wall drops away below you. Going down it without an axe and crampons would be a fall.",
                        "You face the ice and climb down it, kicking the crampons in at every step.");
                    var bt = new GameObject("Land").transform; bt.SetParent(below.transform, false); bt.localPosition = Vector3.back * 1.5f;
                    var at = new GameObject("Land").transform; at.SetParent(above.transform, false); at.localPosition = Vector3.forward * 1.5f;
                    below.to = at; above.to = bt;
                }
                float ez = RegionHalf - 30f, ex = sh.WayX(ez);
                var edge = new GameObject("The Far Edge"); edge.transform.SetParent(parent, false);
                edge.transform.localPosition = new Vector3(ex, sh.HeightAt(ex, ez), ez);
                edge.layer = interactLayer;
                var ec = edge.AddComponent<SphereCollider>(); ec.radius = 2f; ec.center = Vector3.up; ec.isTrigger = false;
                edge.AddComponent<FinalDescent>();
                Kit("GK_IceRock", edge.transform, new Vector3(2.5f, 0f, 1f), 30f, 1f, false);
                Kit("GK_SnowDrift", edge.transform, new Vector3(-2.5f, 0f, 1.5f), 0f, 1f, false);
            }
        }

        /// <summary>A pass box across the way at local z, leading to another region (the 4th region's north end is the
        /// final descent, built later: no pass there yet).</summary>
        static void Pass(Transform parent, Shape sh, float z, int to, int entry, bool real)
        {
            if (!real) return;
            var go = new GameObject("Pass to " + GreyspineStory.RegionName(to));
            go.transform.SetParent(parent, false);
            float x = sh.WayX(z);
            go.transform.localPosition = new Vector3(x, sh.HeightAt(x, z), z);
            var box = go.AddComponent<BoxCollider>(); box.size = new Vector3(30f, 24f, 8f); box.isTrigger = true;
            go.layer = LayerMask.NameToLayer("Trigger");
            var p = go.AddComponent<RegionPass>(); p.toRegion = to; p.toEntry = entry;
        }

        static Terrain RegionTerrain(Transform parent, Shape sh)
        {
            float H = RegionHalf;
            var data = new TerrainData();
            const int res = 513;
            data.heightmapResolution = res;
            data.size = new Vector3(H * 2f, RegionHeight, H * 2f);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = -H + ix / (float)(res - 1) * H * 2f, z = -H + iz / (float)(res - 1) * H * 2f;
                    h[iz, ix] = Mathf.Clamp01(sh.HeightAt(x, z) / RegionHeight);
                }
            data.SetHeights(0, 0, h);
            data.terrainLayers = new[] { Layer("MountainGrass", 5f), Layer("MountainRock", 9f), Layer("Snow", 7f) };
            const int ar = 512;
            data.alphamapResolution = ar;
            var al = new float[ar, ar, 3];
            for (int iz = 0; iz < ar; iz++)
                for (int ix = 0; ix < ar; ix++)
                {
                    float x = -H + ix / (float)(ar - 1) * H * 2f, z = -H + iz / (float)(ar - 1) * H * 2f;
                    float y = sh.HeightAt(x, z);
                    float dx = sh.HeightAt(x + 1f, z) - sh.HeightAt(x - 1f, z), dz = sh.HeightAt(x, z + 1f) - sh.HeightAt(x, z - 1f);
                    float steep = Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) * 0.5f) * Mathf.Rad2Deg;
                    float line = sh.snowLine + (Mathf.PerlinNoise(x * 0.03f + 7f, z * 0.03f + 2f) - 0.5f) * 10f;
                    float snow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(line - 3f, line + 3f, y));
                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 40f, steep));
                    snow *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(42f, 55f, steep));
                    float grass = (1f - rock) * (1f - snow);
                    rock *= 1f - snow;
                    if (sh.rock) { grass = 0f; snow = 0f; rock = 1f; }
                    al[iz, ix, 0] = grass; al[iz, ix, 1] = rock; al[iz, ix, 2] = snow;
                }
            string asset = SceneDir + "/Terrain-Greyspine-" + sh.index + ".asset";
            AssetDatabase.DeleteAsset(asset);
            AssetDatabase.CreateAsset(data, asset);
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Mountain";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-H, 0f, -H);
            go.layer = groundLayer;
            var terrain = go.GetComponent<Terrain>();
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm != null) terrain.materialTemplate = tm;
            terrain.heightmapPixelError = 3f;
            terrain.basemapDistance = 400f;
            paint = al;   // painted after the scene is saved (see Build)
            return terrain;
        }

        /// <summary>Trees and rocks off the way (the Greyspine kit's snowy and withered trees replace these in step 4).</summary>
        static void DressRegion(Transform parent, Shape sh, Terrain terrain)
        {
            var f = new GameObject("Trees and Rocks").transform; f.SetParent(parent, false);
            var rng = new System.Random(8100 + sh.index);
            float H = RegionHalf;
            int n = 0, want = sh.index == GreyspineStory.Foothills ? 700 : sh.index == GreyspineStory.HighPass ? 520 : 360;
            for (int i = 0; i < want * 8 && n < want; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * (H - 30f), z = (float)(rng.NextDouble() * 2 - 1) * (H - 30f);
                if (Mathf.Abs(x - sh.WayX(z)) < 9f) continue;
                if (sh.shelfR > 0f && new Vector2(x - sh.shelf.x, z - sh.shelf.y).magnitude < sh.shelfR + 4f) continue;
                if (sh.OnPond(x, z, 5f)) continue;
                float y = sh.HeightAt(x, z);
                float dx = sh.HeightAt(x + 1f, z) - sh.HeightAt(x - 1f, z), dz = sh.HeightAt(x, z + 1f) - sh.HeightAt(x, z - 1f);
                if (Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) * 0.5f) * Mathf.Rad2Deg > 32f) continue;
                bool snowy = y > sh.snowLine;
                // the crystal's blight lies thickest low down, where the poisoned streams run (the design: some woods withered)
                bool blighted = Mathf.PerlinNoise(x * 0.012f + sh.index * 3f, z * 0.012f + 1.7f) > 0.58f;
                double r = rng.NextDouble();
                string kind = snowy ? (r < 0.45 ? "GK_SnowPine" : r < 0.65 ? "GK_SnowPineYoung" : r < 0.75 ? "GK_SnowDeadTree" : r < 0.83 ? "GK_SnowRock" : r < 0.9 ? "GK_SnowBoulder" : r < 0.95 ? "GK_IceRock" : "GK_SnowDrift")
                            : blighted ? (r < 0.45 ? "GK_WitheredTree" : r < 0.75 ? "GK_WitheredShrub" : r < 0.92 ? "GK_DeadGrass" : "FK_Rock")
                            : (r < 0.36 ? "FK_Pine" : r < 0.5 ? "FK_PineYoung" : r < 0.6 ? "GK_WitheredTree" : r < 0.75 ? "GK_DeadGrass" : r < 0.85 ? "GK_WitheredShrub" : r < 0.94 ? "FK_Rock" : "FK_Boulder");
                var piece = Kit(kind, f, new Vector3(x, y - 0.1f, z), (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.45f);
                if (piece != null) { n++; Fellable(piece); }
            }
        }

        static void MakeQuests()
        {
            string path = "Assets/_Game/Data/Quests/" + GreyspineStory.QuestCrossing + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = GreyspineStory.QuestCrossing; q.title = "Over the Greyspine";
            q.description = "The roads are watched, so the way home goes over the mountains. Climb the Greyspine, find a way to live through its cold, and get down the other side toward Ashvale.";
            q.main = true; q.giver = ""; q.turnInHint = "";
            q.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = GreyspineStory.Done, count = 1, text = "Cross the Greyspine" } };
            q.reward = new QuestReward { xp = 1200, itemCount = 1 };
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            EditorUtility.SetDirty(q);
            var db = AssetDatabase.LoadAssetAtPath<Items.GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db == null) return;
            var so = new SerializedObject(db);
            var list = so.FindProperty("quests");
            for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == q) return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = q;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
