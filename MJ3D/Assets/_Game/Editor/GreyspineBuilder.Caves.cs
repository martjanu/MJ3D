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
    /// Level 6, the caves under the mine (Chapter VIII, "The incident in the mine"): untouched natural caves, bare rock
    /// walls, an underground river crossed again and again by deep pools (wade and swim them, come out soaked, dry by a
    /// fire of driftwood), blue crystal and glowstone lights, blind creatures, a few finds, and at the far end the
    /// waterfall that carries him out to the lake below Emberfall. Menu "Ashvale/Chapter 8/Build the caves under the mine (scene)".
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const string CavesPath = SceneDir + "/GreyspineCaves.unity";

        [MenuItem("Ashvale/Chapter 8/Build the caves under the mine (scene)")]
        public static void BuildCaves()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            groundLayer = LayerMask.NameToLayer("Ground"); wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            var fish = Enemy("c8_blind_fish", "GiantRat", "Blind Cave Fish", 55f, 12f, 20, CreatureKind.BlindFish, new Color(0.85f, 0.85f, 0.9f), 1.1f, Loot("Loot_c8_fish", 0, ("item_raw_meat", 0.8f, 1, 1), ("item_bones", 0.3f, 1, 1)));   // (every monster leaves something, 2026-11-17)
            var crawler = Enemy("c8_rock_crawler", "CaveSpider", "Rock Crawler", 95f, 15f, 34, CreatureKind.Centipede, new Color(0.45f, 0.42f, 0.4f), 1.2f, Loot("Loot_c8_crawler", 0, ("item_crawler_chitin", 0.85f, 1, 2), (EmberfallCrafts.CrystalShard, 0.15f, 1, 1)));
            var bat = Enemy("c8_cave_bat", "GiantRat", "Cave Bat", 35f, 8f, 12, CreatureKind.Bat, new Color(0.3f, 0.28f, 0.32f), 0.9f, Loot("Loot_c8_bat", 0, ("item_c10_bat_wing", 0.7f, 1, 2)));
            AssetDatabase.SaveAssets();

            var scene = BuilderUtil.NewEmptyScene();
            var sunGo = new GameObject("Faint Light");
            var sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 0.12f; sun.color = new Color(0.45f, 0.55f, 0.8f); sun.shadows = LightShadows.None;
            sunGo.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.2f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 18f; RenderSettings.fogEndDistance = 70f;
            RenderSettings.fogColor = new Color(0.02f, 0.03f, 0.05f);

            var root = new GameObject("Caves");
            var climate = root.AddComponent<MountainClimate>();
            climate.baseAltitude = 1300f; climate.altitudePerMeter = 0f; climate.lightChance = 0f; climate.blizzardChance = 0f; climate.blizzardChanceHigh = 0f;
            var sh = new Shape { index = 6, y0 = 2f, y1 = 8f, ridge = 34f, wayAmp = 30f, wayFreq = 0.02f, wayPhase = 0.6f, wayX = 0f,
                                 snowLine = 999f, baseAltitude = 1300f, southOpen = false, northOpen = false, rock = true };
            var terrain = RegionTerrain(root.transform, sh);
            float H = RegionHalf;
            // the river's deep pools across the way: wade or swim, and come out soaked
            int k = 0;
            foreach (float z in new[] { -100f, -60f, -20f, 20f, 60f, 100f })
            {
                float x = sh.WayX(z), y = sh.HeightAt(x, z);
                var pool = Kit("FK_MarshPool", root.transform, new Vector3(x, y + 0.05f, z), 0f, 1f);
                if (pool != null) pool.transform.localScale = new Vector3(3.4f, 1f, 1.5f);
                var w = new GameObject("Pool " + (++k)).AddComponent<Wildwood.WildwoodWater>();
                w.transform.SetParent(root.transform, false); w.transform.localPosition = new Vector3(x, y, z);
                w.halfSize = new Vector2(4f * 3.4f, 2.9f * 1.5f); w.box = true;
                w.gameObject.AddComponent<Ashvale.Audio.WaterSound>().half = w.halfSize;   // the river runs through it
                Lamp(Kit("GK_IceRock", root.transform, new Vector3(x + 15f, sh.HeightAt(x + 15f, z), z), 40f, 1.2f).transform, new Vector3(0f, 1.2f, 0f), 12f, 1.8f);
            }
            // blue crystal and glowstone along the walls, the only light there is
            var rng = new System.Random(8601);
            for (int i = 0; i < 40; i++)
            {
                float z = -H + 30f + i * (2f * H - 60f) / 39f, side = (i % 2 == 0 ? 1f : -1f) * (9f + (float)rng.NextDouble() * 6f), x = sh.WayX(z) + side;
                var g = Kit(i % 3 == 0 ? "GK_Glowstone" : "GK_IceRock", root.transform, new Vector3(x, sh.HeightAt(x, z), z), (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.5f);
                if (g == null) continue;
                var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = Vector3.up;
                l.type = LightType.Point; l.range = 13f; l.intensity = 2.4f; l.shadows = LightShadows.None;
                l.color = i % 3 == 0 ? new Color(0.55f, 0.85f, 1f) : new Color(0.35f, 0.55f, 1f);
            }
            StickPiles(root.transform, sh);
            // finds: blue crystal the mages trade for, and what the old miners left
            (float z, string kit, string[] items, int[] counts, string msg)[] finds =
            {
                (-70f, "GK_IceRock", new[] { EmberfallCrafts.BlueCrystal }, new[] { 2 }, "Blue crystal grows out of the rock here, clean and cold. You break off two pieces."),
                (-5f, "GK_Pack", new[] { "item_lantern_oil", EmberfallCrafts.SilverOre }, new[] { 2, 3 }, "An old miner's pack, rotted through. He must have fallen too, long ago. Lamp oil, and a bag of silver he never spent."),
                (45f, "GK_Crates", new[] { EmberfallCrafts.BlueCrystal, EmberfallCrafts.Glowstone }, new[] { 3, 1 }, "Crates washed down by the river. Inside: blue crystal and a lump of glowstone."),
                (90f, "GK_IceRock", new[] { EmberfallCrafts.BlueCrystal }, new[] { 2 }, "More of the blue crystal, glittering under the spray."),
            };
            int fi = 0;
            foreach (var f in finds)
            {
                float x = sh.WayX(f.z) - 7f;
                var go = new GameObject("Find " + (++fi)); go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(x, sh.HeightAt(x, f.z), f.z);
                Kit(f.kit, go.transform, Vector3.zero, 0f, 1f, false);
                go.layer = interactLayer;
                var c = go.AddComponent<SphereCollider>(); c.radius = 1.1f; c.center = Vector3.up * 0.4f; c.isTrigger = false;
                var fd = go.AddComponent<FoundItem>(); fd.id = "caves_" + fi; fd.items = f.items; fd.counts = f.counts; fd.message = f.msg;
            }
            // the landing (under the hole) and the waterfall out
            var cm = root.AddComponent<CavesManager>();
            {   // grey daylight down the hole he fell through
                var shaft = new GameObject("Light from the Hole").AddComponent<Light>(); shaft.transform.SetParent(root.transform, false);
                float sz = -H + 30f; shaft.transform.localPosition = new Vector3(sh.WayX(sz), sh.HeightAt(sh.WayX(sz), sz) + 14f, sz);
                shaft.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                shaft.type = LightType.Spot; shaft.spotAngle = 60f; shaft.range = 30f; shaft.intensity = 6f; shaft.color = new Color(0.75f, 0.82f, 0.95f); shaft.shadows = LightShadows.None;
            }
            float lz = -H + 30f; var land = new GameObject("Landing").transform; land.SetParent(root.transform, false);
            land.localPosition = new Vector3(sh.WayX(lz), sh.HeightAt(sh.WayX(lz), lz) + 0.2f, lz); cm.landing = land;
            float wz = H - 30f, wx = sh.WayX(wz);
            var fall = new GameObject("The Waterfall"); fall.transform.SetParent(root.transform, false);
            fall.transform.localPosition = new Vector3(wx, sh.HeightAt(wx, wz), wz);
            fall.layer = interactLayer;
            var fc = fall.AddComponent<SphereCollider>(); fc.radius = 2.5f; fc.center = Vector3.up; fc.isTrigger = false;
            fall.AddComponent<WaterfallExit>();
            var lake = Kit("FK_MarshPool", fall.transform, new Vector3(0f, 0.05f, 2f), 0f, 1f, false); if (lake != null) lake.transform.localScale = new Vector3(2f, 1f, 1.2f);
            Kit("GK_IceRock", fall.transform, new Vector3(-4f, 0f, 3f), 0f, 1.5f, false); Kit("GK_IceRock", fall.transform, new Vector3(4f, 0f, 3f), 90f, 1.5f, false);
            var mist = new GameObject("Spray").AddComponent<ParticleSystem>(); mist.transform.SetParent(fall.transform, false); mist.transform.localPosition = new Vector3(0f, 0.5f, 2f);
            { var m = mist.main; m.startLifetime = 2f; m.startSpeed = 1.5f; m.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f); m.startColor = new Color(0.8f, 0.9f, 1f, 0.25f); m.maxParticles = 300;
              var em = mist.emission; em.rateOverTime = 60f; var shp = mist.shape; shp.shapeType = ParticleSystemShapeType.Box; shp.scale = new Vector3(6f, 0.5f, 1f);
              mist.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(SceneDir + "/Snowflake.mat"); }
            { var ws = fall.AddComponent<Ashvale.Audio.WaterSound>(); ws.half = new Vector2(4f, 2f); ws.outer = 40f; ws.loud = 0.8f; }   // the falls roar
            Lamp(fall.transform, new Vector3(0f, 3f, 2f), 14f, 2.2f);
            // its creatures (blind, they hunt by sound)
            var spawner = root.AddComponent<MountainSpawner>();
            spawner.enemyPrefab = AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/_Game/Prefabs/Enemy.prefab");
            spawner.packs = new[]
            {
                new MountainSpawner.Pack { enemy = fish, min = 2, max = 3, weight = 1.2f }, new MountainSpawner.Pack { enemy = crawler, min = 1, max = 2, weight = 1f },
                new MountainSpawner.Pack { enemy = bat, min = 3, max = 5, weight = 0.8f },
            };
            spawner.dayBudget = 6; spawner.nightBudget = 6; spawner.spawnMin = 22f; spawner.spawnMax = 40f;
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
            Debug.Log("[Greyspine] the caves under the mine built: " + CavesPath);
        }
    }
}
