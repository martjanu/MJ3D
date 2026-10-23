using System.IO;
using UnityEditor;
using UnityEngine;
using Ashvale.World;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Bakes tileable textures for the town's flat materials (grass, dirt, cobble, plaster, timber planks,
    /// stone wall, flagstone, floor planks) and adds WorldTiling to the scene renderers that use them.
    /// Albedo is kept near-neutral so each material's _BaseColor still sets the colour. Menu: Ashvale/Bake Town Textures.
    /// </summary>
    public static class TownTextureBaker
    {
        const int Size = 512;
        const string Dir = "Assets/_Game/Art/Textures/Town";
        struct Spec { public string mat, tex; public float meters, bump, smooth; public System.Func<float, float, float> height; public System.Func<float, float, float, float> tone; }

        [MenuItem("Ashvale/Bake Town Textures")]
        public static void Bake()
        {
            Directory.CreateDirectory(Dir);
            var specs = new[]
            {
                new Spec { mat = "Grass", tex = "Grass", meters = 2f, bump = 0.6f, smooth = 0.05f,
                    height = (u, v) => Fbm(u, v, 24, 4, 3) * 0.6f + Fbm(u, v, 90, 2, 5) * 0.4f,
                    tone = (u, v, h) => 0.55f + (h - 0.5f) * 0.5f + (Fbm(u, v, 4, 2, 7) - 0.5f) * 0.25f },
                new Spec { mat = "Dirt", tex = "Dirt", meters = 2f, bump = 0.5f, smooth = 0.05f,
                    height = (u, v) => Fbm(u, v, 10, 4, 11) * 0.7f + Cell(u, v, 30, 13) * 0.3f,
                    tone = (u, v, h) => 0.5f + (h - 0.5f) * 0.45f + Cell(u, v, 30, 13) * 0.15f },
                new Spec { mat = "Cobble", tex = "Cobble", meters = 2.5f, bump = 1.0f, smooth = 0.15f,
                    height = (u, v) => Mathf.Clamp01(Cell(u, v, 8, 17) * 1.15f - 0.08f + (Fbm(u, v, 40, 2, 19) - 0.5f) * 0.1f),
                    tone = (u, v, h) => 0.45f + h * 0.35f + (CellId(u, v, 8, 17) - 0.5f) * 0.2f },
                new Spec { mat = "Flagstone", tex = "Flagstone", meters = 2f, bump = 0.8f, smooth = 0.2f,
                    height = (u, v) => Mathf.Clamp01(Slab(u, v, 3, 3, 0.04f) + (Fbm(u, v, 30, 3, 23) - 0.5f) * 0.12f),
                    tone = (u, v, h) => 0.5f + (h - 0.5f) * 0.4f + (SlabId(u, v, 3, 3) - 0.5f) * 0.18f },
                new Spec { mat = "Stone Wall", tex = "StoneWall", meters = 2f, bump = 1.0f, smooth = 0.1f,
                    height = (u, v) => Mathf.Clamp01(Brick(u, v, 4, 8, 0.06f) + (Fbm(u, v, 30, 3, 29) - 0.5f) * 0.15f),
                    tone = (u, v, h) => 0.45f + h * 0.4f + (BrickId(u, v, 4, 8) - 0.5f) * 0.2f },
                new Spec { mat = "Plaster", tex = "Plaster", meters = 2f, bump = 0.4f, smooth = 0.1f,
                    height = (u, v) => Fbm(u, v, 16, 4, 31) * 0.5f + 0.25f,
                    tone = (u, v, h) => 0.62f + (h - 0.5f) * 0.25f + (Fbm(u, v, 3, 2, 33) - 0.5f) * 0.12f },
                new Spec { mat = "Timber", tex = "Timber", meters = 2f, bump = 0.7f, smooth = 0.15f,
                    height = (u, v) => Mathf.Clamp01(Plank(u, v, 6, 0.05f) + Grain(u, v, 37) * 0.15f),
                    tone = (u, v, h) => 0.5f + (h - 0.5f) * 0.3f + Grain(u, v, 37) * 0.25f + (PlankId(u, 6) - 0.5f) * 0.15f },
                new Spec { mat = "Floor Planks", tex = "FloorPlanks", meters = 2f, bump = 0.6f, smooth = 0.3f,
                    height = (u, v) => Mathf.Clamp01(Plank(v, u, 8, 0.05f) + Grain(v, u, 41) * 0.12f),
                    tone = (u, v, h) => 0.5f + (h - 0.5f) * 0.3f + Grain(v, u, 41) * 0.25f + (PlankId(v, 8) - 0.5f) * 0.15f },
            };
            foreach (var sp in specs)
            {
                var h = new float[Size * Size]; var c = new Color[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (float)x / Size, v = (float)y / Size;
                        float hh = Mathf.Clamp01(sp.height(u, v)); h[y * Size + x] = hh;
                        float t = Mathf.Clamp(sp.tone(u, v, hh), 0.05f, 1f); c[y * Size + x] = new Color(t, t, t, 1f);
                    }
                Save(sp.tex + "_Albedo", c, false);
                Save(sp.tex + "_Normal", NormalFromHeight(h, 4f), true);
            }
            AssetDatabase.Refresh();
            foreach (var sp in specs)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Town/" + sp.mat + ".mat");
                if (m == null) { Debug.LogWarning("missing material " + sp.mat); continue; }
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + sp.tex + "_Albedo.png");
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + sp.tex + "_Normal.png");
                if (m.GetTexture("_BaseMap") == null) m.SetColor("_BaseColor", m.GetColor("_BaseColor") * 1.6f);   // albedo is ~0.55 grey: lift tint once
                m.SetTexture("_BaseMap", albedo); m.mainTexture = albedo;
                m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", sp.bump); m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_Smoothness", sp.smooth);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            // per-object tiling in the Town scene
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            int added = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.sharedMaterial == null) continue;
                foreach (var sp in specs)
                {
                    if (r.sharedMaterial.name != sp.mat) continue;
                    var wt = r.GetComponent<WorldTiling>(); if (wt == null) { wt = r.gameObject.AddComponent<WorldTiling>(); added++; }
                    wt.metersPerTile = sp.meters; wt.Apply();
                }
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            Debug.Log("Town textures baked; WorldTiling added to " + added + " renderers.");
        }

        // ---- pattern helpers (all periodic in 0..1) ----
        static float Slab(float u, float v, int nx, int ny, float gap)
        {
            float fx = u * nx, fy = v * ny; float gx = Mathf.Abs(fx - Mathf.Floor(fx) - 0.5f) * 2f, gy = Mathf.Abs(fy - Mathf.Floor(fy) - 0.5f) * 2f;
            float e = Mathf.Max(gx, gy); return Mathf.Clamp01((1f - e) / gap) * 0.6f + 0.3f;
        }
        static float SlabId(float u, float v, int nx, int ny) => Hash(Mathf.FloorToInt(u * nx) % nx, Mathf.FloorToInt(v * ny) % ny, 61);
        static float Brick(float u, float v, int rows, int cols, float gap)
        {
            float fy = v * rows; int row = Mathf.FloorToInt(fy); float shift = (row % 2) * 0.5f; float fx = u * cols + shift;
            float gx = Mathf.Abs(fx - Mathf.Floor(fx) - 0.5f) * 2f, gy = Mathf.Abs(fy - Mathf.Floor(fy) - 0.5f) * 2f;
            float e = Mathf.Max(gx * 0.9f, gy); return Mathf.Clamp01((1f - e) / gap) * 0.55f + 0.3f;
        }
        static float BrickId(float u, float v, int rows, int cols)
        {
            float fy = v * rows; int row = Mathf.FloorToInt(fy); float shift = (row % 2) * 0.5f; int col = Mathf.FloorToInt(u * cols + shift);
            return Hash(((col % cols) + cols) % cols, row % rows, 67);
        }
        static float Plank(float u, float v, int n, float gap)
        {
            float fx = u * n; float gx = Mathf.Abs(fx - Mathf.Floor(fx) - 0.5f) * 2f;
            return Mathf.Clamp01((1f - gx) / gap) * 0.5f + 0.4f;
        }
        static float PlankId(float u, int n) => Hash(Mathf.FloorToInt(u * n) % n, 0, 71);
        static float Grain(float u, float v, int seed) => Mathf.Abs(Mathf.Sin((v * 3f + Fbm(u, v, 6, 2, seed) * 2.5f) * 14f)) * 0.6f * Fbm(u, v, 12, 2, seed + 1) + Fbm(u, v, 60, 2, seed + 2) * 0.3f;

        static void Save(string name, Color[] px, bool normalMap)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false); tex.SetPixels(px); tex.Apply();
            var path = Dir + "/" + name + ".png"; File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null) { imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = !normalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.maxTextureSize = Size; imp.SaveAndReimport(); }
        }
        static Color[] NormalFromHeight(float[] h, float strength)
        {
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++) for (int x = 0; x < Size; x++)
            {
                float l = h[y * Size + (x + Size - 1) % Size], r = h[y * Size + (x + 1) % Size];
                float d = h[((y + Size - 1) % Size) * Size + x], u = h[((y + 1) % Size) * Size + x];
                var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                px[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
            }
            return px;
        }
        static float Hash(int x, int y, int seed) { unchecked { int k = x * 374761393 + y * 668265263 + seed * 1274126177; k = (k ^ (k >> 13)) * 1274126177; return ((k ^ (k >> 16)) & 0x7fffffff) / (float)0x7fffffff; } }
        static float Value(float u, float v, int period, int seed)
        {
            float fx = u * period, fy = v * period; int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0; tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period; x0 %= period; y0 %= period;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx), Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx), ty);
        }
        static float Fbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f; int p = period;
            for (int i = 0; i < octaves; i++) { sum += Value(u, v, p, seed + i * 7) * amp; norm += amp; amp *= 0.5f; p *= 2; }
            return sum / norm;
        }
        static float Cell(float u, float v, int period, int seed)
        {
            float fx = u * period, fy = v * period; int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy); float best = 9f;
            for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
            {
                int gx = cx + ox, gy = cy + oy; int wx = ((gx % period) + period) % period, wy = ((gy % period) + period) % period;
                float px = gx + Hash(wx, wy, seed), py = gy + Hash(wx, wy, seed + 3); float dx = px - fx, dy = py - fy; float dd = dx * dx + dy * dy; if (dd < best) best = dd;
            }
            return Mathf.Clamp01(1f - Mathf.Sqrt(best) * 1.6f);
        }
        static float CellId(float u, float v, int period, int seed)
        {
            float fx = u * period, fy = v * period; int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy); float best = 9f; float id = 0f;
            for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
            {
                int gx = cx + ox, gy = cy + oy; int wx = ((gx % period) + period) % period, wy = ((gy % period) + period) % period;
                float px = gx + Hash(wx, wy, seed), py = gy + Hash(wx, wy, seed + 3); float dx = px - fx, dy = py - fy; float dd = dx * dx + dy * dy; if (dd < best) { best = dd; id = Hash(wx, wy, seed + 9); }
            }
            return id;
        }
    }
}
