using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Bakes the creatures' tileable surface detail, one grey albedo + one normal map per kind of skin (fur, chitin,
    /// stone, scales, hide), for "Ashvale/Creature Lit" (triplanar; the material keeps the colour). The albedo is linear
    /// and averages 0.5, so ×2 in the shader leaves the authored colour as the mean. Menu: Ashvale/Bake Creature Textures.
    /// Run Ashvale/Apply Creature Skins afterwards (it also bakes when the textures are missing).
    /// </summary>
    public static class CreatureTextureBaker
    {
        public enum Skin { None, Fur, Chitin, Stone, Scale, Hide }
        public const string Dir = "Assets/_Game/Art/Textures/Creatures";
        const int Size = 512;

        public static string AlbedoPath(Skin s) => Dir + "/Creature_" + s + "_Detail.png";
        public static string NormalPath(Skin s) => Dir + "/Creature_" + s + "_Normal.png";

        [MenuItem("Ashvale/Bake Creature Textures")]
        public static void Bake()
        {
            Directory.CreateDirectory(Dir);
            foreach (Skin s in System.Enum.GetValues(typeof(Skin)))
            {
                if (s == Skin.None) continue;
                var h = new float[Size * Size];
                var a = new float[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (float)x / Size, v = (float)y / Size;
                        Sample(s, u, v, out h[y * Size + x], out a[y * Size + x]);
                    }
                // the albedo averages 0.5 whatever the pattern, so the material's colour stays the creature's colour
                double mean = 0; foreach (var t in a) mean += t; mean /= a.Length;
                var px = new Color[Size * Size];
                for (int i = 0; i < px.Length; i++) { float g = Mathf.Clamp01(a[i] - (float)mean + 0.5f); px[i] = new Color(g, g, g, 1f); }
                Save(AlbedoPath(s), px, false);
                Save(NormalPath(s), NormalFromHeight(h, Strength(s)), true);
            }
            AssetDatabase.Refresh();
            Debug.Log("[Creature skins] Textures baked into " + Dir);
        }

        static float Strength(Skin s)
        {
            switch (s) { case Skin.Fur: return 5f; case Skin.Chitin: return 4f; case Skin.Stone: return 7f; case Skin.Scale: return 6f; default: return 5f; }
        }

        /// <summary>One texel: <paramref name="h"/> the height (for the normal map), <paramref name="a"/> the albedo shade.</summary>
        static void Sample(Skin s, float u, float v, out float h, out float a)
        {
            switch (s)
            {
                case Skin.Fur:
                {
                    // strands: noise stretched along v, gathered into clumps that lie one way, a little wavy
                    float wu = u + (Fbm(u, v, 4, 2, 7) - 0.5f) * 0.05f;
                    float strands = Stretched(wu, v, 96, 6, 11) * 0.6f + Stretched(wu, v, 192, 12, 13) * 0.4f;
                    float clump = Fbm(u, v, 8, 3, 17);
                    h = Mathf.Clamp01(strands * 0.75f + clump * 0.35f - 0.05f);
                    a = 0.5f + (strands - 0.5f) * 0.55f + (clump - 0.5f) * 0.45f;
                    break;
                }
                case Skin.Chitin:
                {
                    // smooth plates with dark seams between them, a fine pitting, faint growth lines across each plate
                    float edge = Edge(u, v, 6, 21);
                    float seam = Mathf.Clamp01(1f - edge * 22f);
                    float pits = Mathf.Clamp01((Fbm(u, v, 64, 2, 23) - 0.62f) * 6f);
                    float lines = Mathf.Abs(Mathf.Sin((v * 40f + Fbm(u, v, 6, 2, 29) * 6f) * Mathf.PI)) * 0.12f;
                    h = Mathf.Clamp01(0.75f - seam * 0.6f - pits * 0.15f + lines);
                    a = 0.55f - seam * 0.35f - pits * 0.12f + (Fbm(u, v, 5, 3, 31) - 0.5f) * 0.25f;
                    break;
                }
                case Skin.Stone:
                {
                    // rough rock: lumps, ridged cracks, grit
                    float n = Fbm(u, v, 4, 5, 41);
                    float crack = Mathf.Pow(1f - Mathf.Abs(Fbm(u, v, 10, 4, 43) * 2f - 1f), 8f);
                    float grit = Fbm(u, v, 64, 2, 47);
                    h = Mathf.Clamp01(n * 0.8f - crack * 0.6f + grit * 0.15f);
                    a = 0.5f + (n - 0.5f) * 0.6f - crack * 0.4f + (grit - 0.5f) * 0.2f + (Fbm(u, v, 3, 2, 53) - 0.5f) * 0.3f;
                    break;
                }
                case Skin.Scale:
                {
                    // overlapping scales: rows of cells, each a dome brightest at its centre, dark where they overlap
                    float d = Dome(u, v, 16, 61);
                    float rim = Mathf.Clamp01(1f - d * 2.5f);
                    h = Mathf.Clamp01(d);
                    a = 0.45f + d * 0.3f - rim * 0.3f + (Fbm(u, v, 6, 3, 67) - 0.5f) * 0.3f;
                    break;
                }
                default:
                {
                    // hide: leathery wrinkles (ridged noise) and pores
                    float wr = Mathf.Pow(1f - Mathf.Abs(Fbm(u, v, 8, 4, 71) * 2f - 1f), 4f);
                    float fine = Mathf.Pow(1f - Mathf.Abs(Fbm(u, v, 24, 2, 73) * 2f - 1f), 3f);
                    float pores = Mathf.Clamp01((Cell(u, v, 48, 79) - 0.8f) * 6f);
                    h = Mathf.Clamp01(0.7f - wr * 0.45f - fine * 0.2f - pores * 0.2f);
                    a = 0.5f - wr * 0.25f - pores * 0.15f + (Fbm(u, v, 5, 3, 83) - 0.5f) * 0.35f;
                    break;
                }
            }
        }

        static void Save(string path, Color[] px, bool normalMap)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            if (AssetImporter.GetAtPath(path) is TextureImporter imp)
            {
                imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = false;   // both are data: the shader multiplies the colour by the grey ×2
                imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
                imp.anisoLevel = 4; imp.maxTextureSize = Size; imp.SaveAndReimport();
            }
        }

        static Color[] NormalFromHeight(float[] h, float strength)
        {
            var px = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float l = h[y * Size + (x + Size - 1) % Size], r = h[y * Size + (x + 1) % Size];
                    float d = h[((y + Size - 1) % Size) * Size + x], u = h[((y + 1) % Size) * Size + x];
                    var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    px[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            return px;
        }

        // ---- periodic noise (same family as CaveTextureBaker) ----
        static float Hash(int x, int y, int seed)
        {
            unchecked { int h = x * 374761393 + y * 668265263 + seed * 1274126177; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0x7fffffff) / (float)0x7fffffff; }
        }
        static float Value(float u, float v, int px, int py, int seed)
        {
            float fx = u * px, fy = v * py;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0; tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            x0 = ((x0 % px) + px) % px; y0 = ((y0 % py) + py) % py;
            int x1 = (x0 + 1) % px, y1 = (y0 + 1) % py;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
        static float Fbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f; int p = period;
            for (int i = 0; i < octaves; i++) { sum += Value(u, v, p, p, seed + i * 7) * amp; norm += amp; amp *= 0.5f; p *= 2; }
            return sum / norm;
        }
        /// <summary>Noise with many more cells across than along: hair-like streaks running along v.</summary>
        static float Stretched(float u, float v, int across, int along, int seed) => Value(u, v, across, along, seed);

        static void Nearest(float u, float v, int period, int seed, bool rows, out float d1, out float d2)
        {
            float fx = u * period, fy = v * period; int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy);
            d1 = 9f; d2 = 9f;
            for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
            {
                int gx = cx + ox, gy = cy + oy; int wx = ((gx % period) + period) % period, wy = ((gy % period) + period) % period;
                // scales sit in offset rows with little jitter; plates and pores are scattered freely
                float jx = rows ? 0.5f + (Hash(wx, wy, seed) - 0.5f) * 0.25f + ((wy & 1) == 0 ? 0f : 0.5f) : Hash(wx, wy, seed);
                float jy = rows ? 0.5f + (Hash(wx, wy, seed + 3) - 0.5f) * 0.25f : Hash(wx, wy, seed + 3);
                float dx = gx + jx - fx, dy = gy + jy - fy; float dd = Mathf.Sqrt(dx * dx + dy * dy);
                if (dd < d1) { d2 = d1; d1 = dd; } else if (dd < d2) d2 = dd;
            }
        }
        /// <summary>Cellular noise: 1 at feature points, 0 far from them.</summary>
        static float Cell(float u, float v, int period, int seed) { Nearest(u, v, period, seed, false, out float d1, out _); return Mathf.Clamp01(1f - d1 * 1.6f); }
        /// <summary>Distance to the nearest border between cells (0 on the seam).</summary>
        static float Edge(float u, float v, int period, int seed) { Nearest(u, v, period, seed, false, out float d1, out float d2); return (d2 - d1) * 0.5f; }
        /// <summary>Scales in rows: 1 at a scale's centre, falling to 0 at its rim.</summary>
        static float Dome(float u, float v, int period, int seed)
        {
            Nearest(u, v, period, seed, true, out float d1, out float d2);
            float dome = Mathf.Sqrt(Mathf.Clamp01(1f - d1 * d1 / 0.42f));    // a rounded cap over the scale's centre
            float rim = Mathf.Clamp01((d2 - d1) * 9f);                        // and a soft groove where two scales meet
            return dome * Mathf.Lerp(0.55f, 1f, rim);
        }
    }
}
