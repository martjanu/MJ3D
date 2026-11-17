using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter VIII, the Greyspine (design: ashvale-chapter8-design.md, build order: ashvale-chapter8-build-plan.md).
    /// Step 1 is the test slope: one piece of real mountain (240 m, about 110 m high) from withered foothill grass up past
    /// the snowline to a peak, with a cliff band, a winding way up, kit trees and rocks, and falling snow, to check the
    /// terrain, the NavMesh on steep ground, the camera and the look before the four regions are built.
    /// Menu "Ashvale/Chapter 8/Build test slope (scene)".
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const string SceneDir = "Assets/_Game/Scenes/Chapter8 Greyspine";
        public const string TestScenePath = SceneDir + "/TestSlope.unity";
        const float Half = 120f, TerrainHeight = 140f;
        /// <summary>Where snow starts (world height, m), give or take the noise.</summary>
        public const float SnowLine = 46f;

        static int groundLayer;
        static float[,,] paint;

        /// <summary>The grass, rock and snow, onto the saved terrain (the alphamaps written while it's being made don't stick).</summary>
        static void Paint(Terrain terrain)
        {
            if (paint == null) return;
            terrain.terrainData.SetAlphamaps(0, 0, paint);
            EditorUtility.SetDirty(terrain.terrainData);
            paint = null;
        }

        [MenuItem("Ashvale/Chapter 8/Build test slope (scene)")]
        public static void BuildTestSlope()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            if (!MountainTextureBaker.Ready) MountainTextureBaker.Bake();
            MakeHudIcons();
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter8 Greyspine");
            groundLayer = LayerMask.NameToLayer("Ground");
            var scene = BuilderUtil.NewEmptyScene();
            Lighting();
            var root = new GameObject("Test Slope").transform;
            root.gameObject.AddComponent<Ashvale.Mountain.MountainClimate>();
            var terrain = BuildTerrain(root, "Terrain-TestSlope");
            Dress(root, terrain);
            Snowfall(root, terrain);
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << groundLayer | 1 << LayerMask.NameToLayer("Wall");
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = SceneDir + "/NavMesh-TestSlope.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);
            EditorSceneManager.SaveScene(scene, TestScenePath);
            Paint(terrain);
            EditorSceneManager.SaveScene(scene, TestScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Greyspine] test slope built: " + TestScenePath);
        }

        /// <summary>The HUD's two new glyphs (white on clear, like the others): a thermometer and a water drop.</summary>
        public static void MakeHudIcons()
        {
            Icon("hud_thermo", (px, py) =>
            {
                // a tube with a bulb at the bottom, and tick marks on the right
                float tube = Mathf.Clamp01((0.13f - Mathf.Abs(px + 0.05f)) * 30f) * (py > -0.45f && py < 0.85f ? 1f : 0f);
                float top = Mathf.Clamp01((0.13f - new Vector2(px + 0.05f, py - 0.85f).magnitude) * 30f);
                float bulb = Mathf.Clamp01((0.3f - new Vector2(px + 0.05f, py + 0.62f).magnitude) * 30f);
                float tick = 0f;
                for (int k = 0; k < 4; k++) { float ty = -0.2f + k * 0.28f; if (Mathf.Abs(py - ty) < 0.045f && px > 0.14f && px < 0.4f) tick = 1f; }
                return Mathf.Max(Mathf.Max(tube, top), Mathf.Max(bulb, tick));
            });
            Icon("hud_wet", (px, py) =>
            {
                // a wet shirt dripping (2026-11-17, the user: "its icon must be other than the thirst's water drop"): the
                // tunic with its sleeves, the neck cut out, and three drops falling from its hem
                float body = Mathf.Min(Mathf.Min(0.4f - Mathf.Abs(px), py + 0.2f), 0.62f - py) * 30f;
                float sleeve = Mathf.Min(Mathf.Min(0.86f - Mathf.Abs(px), Mathf.Abs(px) - 0.2f), Mathf.Min(0.66f - py, py - (0.6f - (Mathf.Abs(px) - 0.2f) * 0.75f))) * 30f;
                float neck = (new Vector2(px, py - 0.66f).magnitude - 0.17f) * 30f;
                float shirt = Mathf.Min(Mathf.Max(body, sleeve), neck);
                float drops = -1f;
                foreach (float dx in new[] { -0.26f, 0f, 0.26f })
                {
                    float dy = dx == 0f ? -0.62f : -0.48f;
                    float c = (0.1f - new Vector2(px - dx, py - dy).magnitude) * 30f;
                    float tip = py > dy && py < dy + 0.2f ? (Mathf.Lerp(0.1f, 0f, (py - dy) / 0.2f) - Mathf.Abs(px - dx)) * 30f : -1f;
                    drops = Mathf.Max(drops, Mathf.Max(c, tip));
                }
                return Mathf.Clamp01(Mathf.Max(shirt, drops));
            });
        }

        /// <summary>Draw the wetness gauge's icon again ("Ashvale/Chapter 8/Redraw the wetness icon").</summary>
        [MenuItem("Ashvale/Chapter 8/Redraw the wetness icon")]
        public static void RedrawWetIcon() => MakeHudIcons();

        static void Icon(string name, System.Func<float, float, float> alpha)
        {
            const int n = 64;
            string path = "Assets/_Game/Art/Resources/HudIcons/" + name + ".png";
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha((x + 0.5f - 32f) / 28f, (y + 0.5f - 32f) / 28f)));
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null) { ti.textureType = TextureImporterType.Sprite; ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
        }

        static void Lighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.15f; sun.color = new Color(1f, 0.96f, 0.9f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.46f, 0.5f, 0.58f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60f; RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = new Color(0.72f, 0.77f, 0.84f);
        }

        // ================================================================ the ground

        /// <summary>The test slope's height (world y, m) at local x, z: low in the south, rising north to a peak; ridges
        /// that grow with height; a cliff band across the east half; a winding way up that stays walkable.</summary>
        public static float HeightAt(float x, float z)
        {
            float t = Mathf.InverseLerp(-Half, Half, z);
            float y = Mathf.Lerp(2f, 62f, Mathf.SmoothStep(0f, 1f, t));
            float ridged = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.011f + 5.3f, z * 0.011f + 9.1f) * 2f - 1f);
            float way = WayFactor(x, z);   // 0 on the way up, 1 away from it
            y += ridged * ridged * 30f * t * way;
            y += (Mathf.PerlinNoise(x * 0.045f + 1.7f, z * 0.045f + 3.3f) - 0.5f) * 5f;
            // the peak, north-east
            float pd = new Vector2(x - 40f, z - 85f).magnitude;
            y += Mathf.Exp(-pd * pd / (2f * 32f * 32f)) * 38f;
            // the cliff band: a 9 m step across the east, sharp, with the way up going round it in the west
            if (x > -15f) y += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 17f, z)) * 9f * Mathf.InverseLerp(-15f, -5f, x);
            else y += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 40f, z)) * 9f;
            return y;
        }

        /// <summary>The ground's slope in degrees at local x, z.</summary>
        public static float Steepness(float x, float z)
        {
            float dx = HeightAt(x + 1f, z) - HeightAt(x - 1f, z), dz = HeightAt(x, z + 1f) - HeightAt(x, z - 1f);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) * 0.5f) * Mathf.Rad2Deg;
        }

        /// <summary>The way up: a winding line from the south-west to the snow; ridges flatten near it.</summary>
        static float WayFactor(float x, float z)
        {
            float cx = -45f + Mathf.Sin(z * 0.025f) * 22f + z * 0.2f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 16f, Mathf.Abs(x - cx)));
        }

        static Terrain BuildTerrain(Transform parent, string asset)
        {
            var data = new TerrainData();
            const int res = 513;
            data.heightmapResolution = res;
            data.size = new Vector3(Half * 2f, TerrainHeight, Half * 2f);
            var h = new float[res, res];
            for (int iz = 0; iz < res; iz++)
                for (int ix = 0; ix < res; ix++)
                {
                    float x = -Half + ix / (float)(res - 1) * Half * 2f, z = -Half + iz / (float)(res - 1) * Half * 2f;
                    h[iz, ix] = Mathf.Clamp01(HeightAt(x, z) / TerrainHeight);
                }
            data.SetHeights(0, 0, h);
            data.terrainLayers = new[] { Layer("MountainGrass", 5f), Layer("MountainRock", 9f), Layer("Snow", 7f) };
            const int ar = 256;
            data.alphamapResolution = ar;
            var al = new float[ar, ar, 3];
            for (int iz = 0; iz < ar; iz++)
                for (int ix = 0; ix < ar; ix++)
                {
                    float nx = ix / (float)(ar - 1), nz = iz / (float)(ar - 1);
                    float x = -Half + nx * Half * 2f, z = -Half + nz * Half * 2f;
                    float y = HeightAt(x, z), steep = Steepness(x, z);   // (the terrain's own sampling isn't ready while it's built)
                    float line = SnowLine + (Mathf.PerlinNoise(x * 0.03f + 7f, z * 0.03f + 2f) - 0.5f) * 10f;
                    float snow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(line - 3f, line + 3f, y));
                    float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 40f, steep));
                    snow *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(42f, 55f, steep));   // sheer rock holds no snow
                    float grass = (1f - rock) * (1f - snow);
                    rock *= 1f - snow;
                    al[iz, ix, 0] = grass; al[iz, ix, 1] = rock; al[iz, ix, 2] = snow;
                }
            AssetDatabase.DeleteAsset(SceneDir + "/" + asset + ".asset");
            AssetDatabase.CreateAsset(data, SceneDir + "/" + asset + ".asset");
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Mountain";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(-Half, 0f, -Half);
            go.layer = groundLayer;
            var terrain = go.GetComponent<Terrain>();
            var tm = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/TerrainLit.mat");
            if (tm != null) terrain.materialTemplate = tm;
            paint = al;   // painted once the scene is saved (see Paint): painted any earlier, it's lost
            terrain.heightmapPixelError = 3f;
            terrain.basemapDistance = 400f;
            return terrain;
        }

        static TerrainLayer Layer(string tex, float tile)
        {
            string p = MountainTextureBaker.Dir + "/" + tex + ".terrainlayer";
            var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(p);
            if (l == null) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, p); }
            l.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MountainTextureBaker.Dir + "/" + tex + "_Albedo.png");
            l.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MountainTextureBaker.Dir + "/" + tex + "_Normal.png");
            l.tileSize = new Vector2(tile, tile);
            l.normalScale = 0.8f;
            l.smoothness = tex == "Snow" ? 0.35f : 0.05f;
            EditorUtility.SetDirty(l);
            return l;
        }

        // ================================================================ trees, rocks, snow

        /// <summary>The forest kit for now (snow-covered and withered versions come from the Greyspine kit, step 4):
        /// pines and dead trees below the snow, rocks and boulders everywhere, off the way up.</summary>
        static void Dress(Transform parent, Terrain terrain)
        {
            var f = new GameObject("Trees and Rocks").transform; f.SetParent(parent, false);
            var rng = new System.Random(8001);
            int n = 0;
            for (int i = 0; i < 4000 && n < 260; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * (Half - 4f), z = (float)(rng.NextDouble() * 2 - 1) * (Half - 4f);
                if (WayFactor(x, z) < 0.6f) continue;
                float y = terrain.SampleHeight(parent.TransformPoint(new Vector3(x, 0f, z)));
                var nrm = terrain.terrainData.GetInterpolatedNormal((x + Half) / (Half * 2f), (z + Half) / (Half * 2f));
                if (Vector3.Angle(nrm, Vector3.up) > 34f) continue;
                string kind;
                if (y > SnowLine + 8f) kind = rng.NextDouble() < 0.6 ? "FK_Rock" : "FK_DeadTree";
                else if (y > SnowLine - 6f) kind = rng.NextDouble() < 0.5 ? "FK_PineYoung" : rng.NextDouble() < 0.5 ? "FK_DeadTree" : "FK_Rock";
                else { double r = rng.NextDouble(); kind = r < 0.45 ? "FK_Pine" : r < 0.65 ? "FK_DeadTree" : r < 0.85 ? "FK_PineYoung" : "FK_Boulder"; }
                if (Kit(kind, f, new Vector3(x, y - 0.1f, z), (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.4f) != null) n++;
            }
        }

        static GameObject Kit(string name, Transform parent, Vector3 local, float yaw, float scale, bool isStatic = true)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>((name.StartsWith("GK_") ? GreyspineKitSetup.Dir : ForestKitSetup.Dir) + "/" + name + ".fbx");
            if (src == null) { Debug.LogWarning("[Greyspine] missing kit piece " + name); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f); go.transform.localScale = Vector3.one * scale;
            go.isStatic = isStatic;
            return go;
        }

        /// <summary>Snow falling over the high half (the real weather system comes in step 2).</summary>
        static void Snowfall(Transform parent, Terrain terrain)
        {
            var go = new GameObject("Snowfall");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 95f, 55f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.startLifetime = 14f; main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.maxParticles = 12000; main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0.04f;
            main.startColor = new Color(1f, 1f, 1f, 0.9f); main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 800f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(240f, 1f, 130f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.4f, 1.2f); vel.y = new ParticleSystem.MinMaxCurve(-1.6f, -1.0f); vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.3f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Ashvale.VFX.VfxAssets.Mat(Ashvale.VFX.VfxAssets.Glow, Ashvale.VFX.VfxBlend.Alpha, 1f)) { name = "Snowflake" };   // soft round flakes
            string mp = SceneDir + "/Snowflake.mat";
            AssetDatabase.DeleteAsset(mp); AssetDatabase.CreateAsset(mat, mp);
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }
    }
}
