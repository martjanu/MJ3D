using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Bakes the Greyspine's tileable terrain textures (Chapter VIII): withered foothill grass, grey mountain rock and
    /// snow, in colour (terrain layers have no tint of their own). Procedural noise, no third-party assets.
    /// Menu: Ashvale/Chapter 8/Bake Mountain Textures (safe to run again; GreyspineBuilder runs it when they're missing).
    /// </summary>
    public static class MountainTextureBaker
    {
        const int Size = 512;
        public const string Dir = "Assets/_Game/Art/Textures/Mountain";
        struct Spec { public string tex; public Color lo, hi; public float bump; public System.Func<float, float, float> height; }

        public static bool Ready => AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Snow_Albedo.png") != null;

        [MenuItem("Ashvale/Chapter 8/Bake Mountain Textures")]
        public static void Bake()
        {
            Directory.CreateDirectory(Dir);
            var specs = new[]
            {
                // the foothills' grass, greyed by the crystal's poison
                new Spec { tex = "MountainGrass", lo = new Color(0.26f, 0.3f, 0.17f), hi = new Color(0.5f, 0.5f, 0.32f), bump = 3f,
                    height = (u, v) => Fbm(u, v, 24, 4, 3) * 0.6f + Fbm(u, v, 90, 2, 5) * 0.4f },
                // grey mountain rock: layered, cracked
                new Spec { tex = "MountainRock", lo = new Color(0.3f, 0.3f, 0.31f), hi = new Color(0.58f, 0.57f, 0.55f), bump = 4f,
                    height = (u, v) => Mathf.Clamp01(Fbm(u, v, 6, 5, 11) * 0.5f + Strata(u, v) * 0.08f + Cell(u, v, 7, 13) * 0.45f - 0.08f) },
                // snow: soft drifts, a faint sparkle, blue in the hollows
                new Spec { tex = "Snow", lo = new Color(0.82f, 0.86f, 0.92f), hi = new Color(0.98f, 0.98f, 1f), bump = 1.2f,
                    height = (u, v) => Fbm(u, v, 5, 4, 21) * 0.8f + Fbm(u, v, 64, 2, 23) * 0.2f },
            };
            foreach (var sp in specs)
            {
                var h = new float[Size * Size]; var c = new Color[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (float)x / Size, v = (float)y / Size;
                        float hh = Mathf.Clamp01(sp.height(u, v)); h[y * Size + x] = hh;
                        var col = Color.Lerp(sp.lo, sp.hi, Mathf.SmoothStep(0f, 1f, hh)); col.a = 1f;
                        c[y * Size + x] = col;
                    }
                Save(sp.tex + "_Albedo", c, false);
                Save(sp.tex + "_Normal", NormalFromHeight(h, sp.bump), true);
            }
            AssetDatabase.Refresh();
            Debug.Log("[Mountain] textures baked in " + Dir);
        }

        static float Strata(float u, float v) => Mathf.Abs(Mathf.Sin((v * 9f + Fbm(u, v, 4, 2, 17) * 1.5f) * Mathf.PI * 2f));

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
    }
}
