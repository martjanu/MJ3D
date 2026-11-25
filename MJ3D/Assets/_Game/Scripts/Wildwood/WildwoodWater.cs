using System.Collections.Generic;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Water the hero can wade (the river's shallows, a fen pool): standing in it breaks his trail, so the dogs lose it.
    /// The area is an ellipse (or a box) of <see cref="halfSize"/> in the object's own space.
    /// </summary>
    public class WildwoodWater : MonoBehaviour
    {
        public Vector2 halfSize = new Vector2(4f, 4f);
        public bool box;
        /// <summary>Dry land in its middle (a mere's island): this radius, in metres (0 = none).</summary>
        public float hole;
        /// <summary>What the drinking window calls it ("the river", "the pool").</summary>
        public string label = "the water";
        /// <summary>The fen's standing water: it sickens unless boiled (<see cref="WaterEdge"/>).</summary>
        public bool foul;
        /// <summary>Ground higher than the water's surface by more than this (m) is dry rock that only hides the water's
        /// edge, not water (0 = the whole area is water). The caves' pools lie in a rock gorge: half their box was the
        /// banks, and he counted as wading on dry stone (the user, 2026-11-24: "why does it say I'm in water here?").</summary>
        public float dryAbove;

        /// <summary>Every water area that's switched on.</summary>
        public static IReadOnlyList<WildwoodWater> Everything => All;

        /// <summary>The point of this water nearest a world spot (the spot itself if it's in the water), at the water's level.</summary>
        public Vector3 Nearest(Vector3 world)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            float sx = Mathf.Max(0.0001f, transform.lossyScale.x), sz = Mathf.Max(0.0001f, transform.lossyScale.z);
            float x = l.x * sx, z = l.z * sz;
            if (box) { x = Mathf.Clamp(x, -halfSize.x, halfSize.x); z = Mathf.Clamp(z, -halfSize.y, halfSize.y); }
            else
            {
                float nx = x / Mathf.Max(0.01f, halfSize.x), nz = z / Mathf.Max(0.01f, halfSize.y), n = Mathf.Sqrt(nx * nx + nz * nz);
                if (n > 1f) { x /= n; z /= n; }
                float d = Mathf.Sqrt(x * x + z * z);
                if (hole > 0f && d < hole + 0.5f) { float k = (hole + 0.5f) / Mathf.Max(0.01f, d); x *= k; z *= k; }
            }
            if (dryAbove > 0f && !WetAt(x, z)) NearestWet(ref x, ref z, l.x * sx, l.z * sz);
            return transform.TransformPoint(new Vector3(x / sx, 0f, z / sz));
        }

        // the wet part of the box, on a metre grid (built the first time it's asked)
        bool[,] wet;
        const float Cell = 1f;

        bool WetAt(float x, float z)
        {
            if (dryAbove <= 0f) return true;
            var g = WetGrid();
            if (g == null) return true;
            int i = Mathf.Clamp(Mathf.RoundToInt((x + halfSize.x) / Cell), 0, g.GetLength(0) - 1);
            int j = Mathf.Clamp(Mathf.RoundToInt((z + halfSize.y) / Cell), 0, g.GetLength(1) - 1);
            return g[i, j];
        }

        bool[,] WetGrid()
        {
            if (wet != null) return wet;
            var t = Terrain.activeTerrain;
            if (t == null) return null;
            int nx = Mathf.Max(1, Mathf.CeilToInt(2f * halfSize.x / Cell) + 1), nz = Mathf.Max(1, Mathf.CeilToInt(2f * halfSize.y / Cell) + 1);
            wet = new bool[nx, nz];
            float sx = Mathf.Max(0.0001f, transform.lossyScale.x), sz = Mathf.Max(0.0001f, transform.lossyScale.z), top = transform.position.y + dryAbove;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    Vector3 w = transform.TransformPoint(new Vector3((-halfSize.x + i * Cell) / sx, 0f, (-halfSize.y + j * Cell) / sz));
                    wet[i, j] = t.SampleHeight(w) + t.transform.position.y <= top;
                }
            return wet;
        }

        /// <summary>The wet cell nearest a spot (local metres); leaves it as it is if there is none.</summary>
        void NearestWet(ref float x, ref float z, float fromX, float fromZ)
        {
            var g = WetGrid();
            if (g == null) return;
            float best = float.MaxValue, bx = x, bz = z;
            for (int i = 0; i < g.GetLength(0); i++)
                for (int j = 0; j < g.GetLength(1); j++)
                {
                    if (!g[i, j]) continue;
                    float cx = -halfSize.x + i * Cell, cz = -halfSize.y + j * Cell, d = (cx - fromX) * (cx - fromX) + (cz - fromZ) * (cz - fromZ);
                    if (d < best) { best = d; bx = cx; bz = cz; }
                }
            x = bx; z = bz;
        }

        static readonly List<WildwoodWater> All = new List<WildwoodWater>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); frame = -1; }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        static int frame = -1;
        static bool heroIn;

        /// <summary>The hero stands in water this frame.</summary>
        public static bool HeroIn
        {
            get
            {
                if (frame == Time.frameCount) return heroIn;
                frame = Time.frameCount; heroIn = false;
                var hero = Hero.Current;
                if (hero == null) return false;
                foreach (var w in All) if (w.Contains(hero.transform.position)) { heroIn = true; break; }
                return heroIn;
            }
        }

        public bool Contains(Vector3 world)
        {
            if (dryAbove > 0f && world.y > transform.position.y + dryAbove) return false;   // up on planks or a rock over it
            Vector3 l = transform.InverseTransformPoint(world);
            float x = l.x * transform.lossyScale.x, z = l.z * transform.lossyScale.z;   // back to metres
            if (hole > 0f && x * x + z * z < hole * hole) return false;
            if (box) return Mathf.Abs(x) <= halfSize.x && Mathf.Abs(z) <= halfSize.y && WetAt(x, z);
            float nx = x / Mathf.Max(0.01f, halfSize.x), nz = z / Mathf.Max(0.01f, halfSize.y);
            return nx * nx + nz * nz <= 1f && WetAt(x, z);
        }
    }
}
