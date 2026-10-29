using System.Collections.Generic;
using Ashvale.Wildwood;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    public static partial class WildwoodBuilder
    {
        /// <summary>The fen's pools (local x, z, half width, half depth): no grass grows in them. Filled by the region
        /// being built, emptied once its growth is laid.</summary>
        static readonly List<Vector4> growthClear = new List<Vector4>();

        /// <summary>The ground's growth kinds (forest_kit.py's "ground" group) and whether each casts a shadow.</summary>
        static readonly (string name, bool shadows)[] GrowthKinds =
        {
            ("FK_GrassTuft", false), ("FK_GrassWild", false), ("FK_GrassPatch", false), ("FK_Clover", false), ("FK_Shrub", true),
            ("FK_ShrubLow", true), ("FK_BerryBush", true), ("FK_Blueberry", false), ("FK_Heather", false), ("FK_Bracken", true),
            ("FK_Sedge", false), ("FK_MossPatch", false), ("FK_Sapling", true),
        };

        /// <summary>How much of each kind a region grows (weights, in <see cref="GrowthKinds"/>' order): the road's meadow
        /// grass and clover, the pines' heather, blueberries and moss, the fen's sedge, the old wood's bracken and moss.</summary>
        static int[] GrowthMix(int index)
        {
            switch (index)
            {
                case WildwoodStory.Road: return new[] { 30, 14, 18, 12, 4, 3, 3, 2, 1, 4, 0, 2, 2 };
                case WildwoodStory.Pines: return new[] { 16, 4, 8, 3, 0, 4, 2, 14, 12, 10, 0, 14, 3 };
                case WildwoodStory.Marsh: return new[] { 16, 14, 10, 4, 0, 4, 0, 0, 3, 4, 26, 10, 0 };
                default: return new[] { 12, 0, 8, 4, 5, 8, 4, 8, 2, 18, 0, 18, 6 };
            }
        }

        /// <summary>Lay the region's ground growth (<see cref="GroundGrowth"/>): patches of one kind, 3 to 8 plants round a
        /// spot, thickest where a slow noise says so; off the paths, the clearings and the pools. About one plant per 2.7 m².</summary>
        static void Growth(Transform parent, int index, List<Vector3[]> paths, List<Vector4> keepClear)
        {
            var kinds = new List<GroundGrowth.Kind>();
            var map = new int[GrowthKinds.Length];
            for (int k = 0; k < GrowthKinds.Length; k++)
            {
                map[k] = -1;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/" + GrowthKinds[k].name + ".fbx");
                var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
                var mr = src != null ? src.GetComponentInChildren<MeshRenderer>() : null;
                if (mf == null || mr == null) { Debug.LogWarning("[Wildwood] missing ground growth " + GrowthKinds[k].name); continue; }
                map[k] = kinds.Count;
                kinds.Add(new GroundGrowth.Kind { name = GrowthKinds[k].name, mesh = mf.sharedMesh, materials = mr.sharedMaterials, shadows = GrowthKinds[k].shadows });
            }
            if (kinds.Count == 0) { growthClear.Clear(); return; }
            var mix = GrowthMix(index); int sum = 0;
            foreach (var w in mix) sum += w;
            var rng = new System.Random(9100 + index);
            float pathMargin = index == WildwoodStory.Road ? 3.3f : 1.5f, ox = (float)rng.NextDouble() * 100f, oz = (float)rng.NextDouble() * 100f;
            var data = new List<float>(60000);
            int patches = index == WildwoodStory.Marsh ? 3600 : 4200;
            for (int i = 0; i < patches * 3 && data.Count < patches * 5 * GroundGrowth.Stride; i++)
            {
                var c = new Vector3((float)(rng.NextDouble() * 2 - 1) * (Half - 2f), 0f, (float)(rng.NextDouble() * 2 - 1) * (Half - 2f));
                if (rng.NextDouble() > 0.25 + 0.75 * Mathf.PerlinNoise(ox + c.x * 0.03f, oz + c.z * 0.03f)) continue;   // thick here, thin there
                int r = rng.Next(sum), kind = 0;
                for (; kind < mix.Length - 1; kind++) { if (r < mix[kind]) break; r -= mix[kind]; }
                if (map[kind] < 0) continue;
                bool big = GrowthKinds[kind].shadows;
                int count = big ? rng.Next(1, 4) : rng.Next(3, 9);
                float spread = big ? 2.5f : 1.8f;
                for (int j = 0; j < count; j++)
                {
                    var p = c + new Vector3((float)(rng.NextDouble() * 2 - 1) * spread, 0f, (float)(rng.NextDouble() * 2 - 1) * spread);
                    if (Mathf.Abs(p.x) > Half - 1f || Mathf.Abs(p.z) > Half - 1f) continue;
                    if (Blocked(p, paths, keepClear, pathMargin) || InPool(p)) continue;
                    data.Add(p.x); data.Add(p.z); data.Add((float)rng.NextDouble() * 360f); data.Add(0.75f + (float)rng.NextDouble() * 0.5f); data.Add(map[kind]);
                }
            }
            var g = new GameObject("Ground Growth").AddComponent<GroundGrowth>();
            g.transform.SetParent(parent, false);
            g.kinds = kinds.ToArray();
            g.plants = data.ToArray();
            growthClear.Clear();
        }

        static bool InPool(Vector3 p)
        {
            foreach (var w in growthClear) if (Mathf.Abs(p.x - w.x) < w.z && Mathf.Abs(p.z - w.y) < w.w) return true;
            return false;
        }
    }
}
