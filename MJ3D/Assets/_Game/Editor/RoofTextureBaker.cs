using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Bakes a tileable shingle texture (light grey albedo so _BaseColor tints it, plus a normal map)
    /// and applies it to every Materials/Town/Roof *.mat. Menu: Ashvale/Bake Roof Textures.
    /// </summary>
    public static class RoofTextureBaker
    {
        const int Size = 512, Rows = 8, Cols = 6;   // shingles per tile
        const string Dir = "Assets/_Game/Art/Textures/Town";

        [MenuItem("Ashvale/Bake Roof Textures")]
        public static void Bake()
        {
            Directory.CreateDirectory(Dir);
            var h = new float[Size * Size]; var c = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float rowF = v * Rows; int row = Mathf.FloorToInt(rowF); float fy = rowF - row;        // 0 at the row's bottom edge
                    float colShift = (row % 2) * 0.5f;
                    float colF = u * Cols + colShift; int col = Mathf.FloorToInt(colF); float fx = colF - col;
                    int wrapCol = ((col % Cols) + Cols) % Cols;
                    float jitter = Hash(wrapCol, row, 5) * 0.08f;
                    // rounded lower edge of each shingle: drop near the bottom with a curve
                    float edge = Mathf.Clamp01((fy - jitter) * 6f);
                    float dx = Mathf.Abs(fx - 0.5f) * 2f;                          // 0 centre .. 1 side
                    float sideGap = Mathf.Clamp01((1f - dx) * 14f);                  // thin gap between neighbours
                    float curve = 1f - dx * dx * 0.25f;                              // slight convex shingle
                    float grain = Noise(u * 40f, v * 40f, 3) * 0.08f;
                    float height = Mathf.Clamp01(edge * sideGap * curve * (0.85f + Hash(wrapCol, row, 9) * 0.15f) + grain);
                    h[y * Size + x] = height;
                    float tone = 0.62f + (Hash(wrapCol, row, 17) - 0.5f) * 0.22f + grain * 0.6f;
                    tone *= Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(edge * sideGap + 0.15f));  // shadow in the gaps
                    c[y * Size + x] = new Color(tone, tone, tone, 1f);
                }
            Save("Roof_Shingles_Albedo", c, false);
            Save("Roof_Shingles_Normal", NormalFromHeight(h, 5f), true);
            AssetDatabase.Refresh();
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Roof_Shingles_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Roof_Shingles_Normal.png");
            int n = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material Roof", new[] { "Assets/_Game/Materials/Town" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!Path.GetFileName(path).StartsWith("Roof")) continue;
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                var baseColor = m.GetColor("_BaseColor");
                m.SetTexture("_BaseMap", albedo); m.mainTexture = albedo;
                m.SetColor("_BaseColor", baseColor * 1.35f);                 // albedo is mid-grey, lift the tint back up
                m.SetTextureScale("_BaseMap", new Vector2(6f, 3f));
                m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 0.6f); m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_Smoothness", 0.2f);
                EditorUtility.SetDirty(m); n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Roof textures baked, materials updated: " + n);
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
                imp.sRGBTexture = !normalMap; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true; imp.maxTextureSize = Size;
                imp.SaveAndReimport();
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

        static float Hash(int x, int y, int seed)
        {
            unchecked { int k = x * 374761393 + y * 668265263 + seed * 1274126177; k = (k ^ (k >> 13)) * 1274126177; return ((k ^ (k >> 16)) & 0x7fffffff) / (float)0x7fffffff; }
        }
        static float Noise(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y); float tx = x - x0, ty = y - y0;
            tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
            int p = 40; int x1 = (x0 + 1) % p, y1 = (y0 + 1) % p; x0 = ((x0 % p) + p) % p; y0 = ((y0 % p) + p) % p;
            return Mathf.Lerp(Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx), Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx), ty);
        }
    }
}
