using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Bakes tileable procedural cave textures (albedo + normal) and wires them into Cave_Wall / Cave_Ground.
    /// Periodic value noise so every cell quad (UV 0..1) tiles seamlessly. Menu: Ashvale/Bake Cave Textures.
    /// </summary>
    public static class CaveTextureBaker
    {
        const int Size = 512;
        const string Dir = "Assets/_Game/Art/Textures/Cave";

        [MenuItem("Ashvale/Bake Cave Textures")]
        public static void Bake()
        {
            Directory.CreateDirectory(Dir);
            // --- wall: layered rock with cracks ---
            var wallH = new float[Size * Size];
            var wallC = new Color[Size * Size];
            var rock = new Color(0.36f, 0.33f, 0.30f); var dark = new Color(0.16f, 0.14f, 0.13f); var moss = new Color(0.22f, 0.30f, 0.16f); var mineral = new Color(0.45f, 0.40f, 0.33f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float n = Fbm(u, v, 4, 5, 11);                      // broad lumps
                    float strata = Mathf.Abs(Mathf.Sin((v * 6f + Fbm(u, v, 3, 3, 23) * 1.5f) * Mathf.PI)); // horizontal layering
                    float crack = Mathf.Pow(1f - Mathf.Abs(Fbm(u, v, 12, 4, 37) * 2f - 1f), 8f);        // ridged noise -> cracks
                    float h = Mathf.Clamp01(n * 0.7f + strata * 0.2f - crack * 0.6f + Fbm(u, v, 40, 2, 51) * 0.12f);
                    wallH[y * Size + x] = h;
                    float m = Mathf.Clamp01((Fbm(u, v, 3, 3, 71) - 0.55f) * 4f) * Mathf.Clamp01(1f - v * 1.4f + 0.3f); // moss lower & patchy
                    var c = Color.Lerp(dark, rock, h);
                    c = Color.Lerp(c, mineral, Mathf.Clamp01((Fbm(u, v, 9, 2, 91) - 0.6f) * 5f) * 0.6f);
                    c = Color.Lerp(c, moss, m * 0.8f);
                    c = Color.Lerp(c, dark, crack * 0.8f);
                    wallC[y * Size + x] = c;
                }
            Save("Cave_Wall_Albedo", wallC, false);
            Save("Cave_Wall_Normal", NormalFromHeight(wallH, 6f), true);

            // --- ground: packed earth, pebbles, damp patches ---
            var gH = new float[Size * Size];
            var gC = new Color[Size * Size];
            var earth = new Color(0.30f, 0.25f, 0.20f); var earthDark = new Color(0.17f, 0.14f, 0.11f); var pebble = new Color(0.42f, 0.40f, 0.36f); var damp = new Color(0.14f, 0.13f, 0.12f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float n = Fbm(u, v, 6, 4, 13);
                    // pebbles: warped cellular noise, only in clustered patches, mixed sizes
                    float wu = u + (Fbm(u, v, 8, 2, 83) - 0.5f) * 0.03f, wv = v + (Fbm(u, v, 8, 2, 97) - 0.5f) * 0.03f;
                    float patch = Mathf.Clamp01((Fbm(u, v, 3, 3, 101) - 0.42f) * 4f);
                    float big = Mathf.Clamp01((Cell(wu, wv, 14, 17) - 0.55f) * 5f);
                    float small = Mathf.Clamp01((Cell(wu, wv, 34, 41) - 0.6f) * 7f) * Mathf.Clamp01((Fbm(u, v, 5, 2, 113) - 0.45f) * 4f);
                    float peb = Mathf.Clamp01(big * patch + small * 0.7f);
                    float wet = Mathf.Clamp01((Fbm(u, v, 2, 3, 29) - 0.5f) * 3f);
                    float h = Mathf.Clamp01(n * 0.5f + peb * 0.45f + Fbm(u, v, 48, 2, 59) * 0.1f - wet * 0.15f);
                    gH[y * Size + x] = h;
                    var c = Color.Lerp(earthDark, earth, n);
                    c = Color.Lerp(c, new Color(0.26f, 0.22f, 0.16f), Mathf.Clamp01((Fbm(u, v, 4, 2, 131) - 0.5f) * 3f) * 0.5f);
                    c = Color.Lerp(c, Color.Lerp(pebble, new Color(0.33f, 0.30f, 0.27f), Fbm(u, v, 20, 1, 149)), peb * 0.9f);
                    c = Color.Lerp(c, damp, wet * 0.6f);
                    gC[y * Size + x] = c;
                }
            Save("Cave_Ground_Albedo", gC, false);
            Save("Cave_Ground_Normal", NormalFromHeight(gH, 4f), true);
            AssetDatabase.Refresh();

            Wire("Assets/_Game/Materials/Cave_Wall.mat", "Cave_Wall", 0.85f, 1.0f);
            Wire("Assets/_Game/Materials/Cave_Ground.mat", "Cave_Ground", 0.9f, 0.8f);
            AssetDatabase.SaveAssets();
            Debug.Log("Cave textures baked.");
        }

        static void Wire(string matPath, string prefix, float smoothnessInv, float normalScale)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { Debug.LogWarning("missing " + matPath); return; }
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + prefix + "_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/" + prefix + "_Normal.png");
            mat.SetTexture("_BaseMap", albedo); mat.mainTexture = albedo;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", normal); mat.SetFloat("_BumpScale", normalScale);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Smoothness", 1f - smoothnessInv);
            EditorUtility.SetDirty(mat);
        }

        static void Save(string name, Color[] px, bool normalMap)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            var path = Dir + "/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = !normalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
                imp.maxTextureSize = Size; imp.SaveAndReimport();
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

        // ---- periodic noise ----
        static float Hash(int x, int y, int seed)
        {
            unchecked { int h = x * 374761393 + y * 668265263 + seed * 1274126177; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0x7fffffff) / (float)0x7fffffff; }
        }
        static float Value(float u, float v, int period, int seed)
        {
            float fx = u * period, fy = v * period;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0; tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period; x0 %= period; y0 %= period;
            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }
        static float Fbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f; int p = period;
            for (int i = 0; i < octaves; i++) { sum += Value(u, v, p, seed + i * 7) * amp; norm += amp; amp *= 0.5f; p *= 2; }
            return sum / norm;
        }
        /// <summary>Cellular (Worley) noise: 1 at feature points, 0 at cell borders; periodic.</summary>
        static float Cell(float u, float v, int period, int seed)
        {
            float fx = u * period, fy = v * period; int cx = Mathf.FloorToInt(fx), cy = Mathf.FloorToInt(fy);
            float best = 9f;
            for (int oy = -1; oy <= 1; oy++) for (int ox = -1; ox <= 1; ox++)
            {
                int gx = cx + ox, gy = cy + oy; int wx = ((gx % period) + period) % period, wy = ((gy % period) + period) % period;
                float px = gx + Hash(wx, wy, seed), py = gy + Hash(wx, wy, seed + 3);
                float dx = px - fx, dy = py - fy; float dd = dx * dx + dy * dy; if (dd < best) best = dd;
            }
            return Mathf.Clamp01(1f - Mathf.Sqrt(best) * 1.6f);
        }
    }
}
