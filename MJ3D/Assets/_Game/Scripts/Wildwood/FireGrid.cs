using System;

namespace Ashvale.Wildwood
{
    /// <summary>What a patch of the fen burns like.</summary>
    public enum Fuel : byte { None, Ground, Grass, Reeds, Tree,
        /// <summary>The fen's dry peat along the fire's fingers: it catches readily and burns for more than a minute.</summary>
        Peat }

    public enum CellFire : byte { Unburnt, Burning, Burnt }

    /// <summary>
    /// The fen fire's spread (design, "The fen fire"): a grid of square cells over the burning band. Each cell has a fuel.
    /// A burning cell lights its eight neighbours by chance each step, more often downwind and in dry reeds and grass,
    /// less among the trees and on bare mud, never across water. It burns for a while by its fuel, then it's burnt out
    /// for good. Plain C#, seeded and stepped at a fixed rate, so the same fire always burns the same way (a loaded game
    /// can lay the burnt ground out again by running it to the end).
    /// </summary>
    public class FireGrid
    {
        public const float Step = 0.25f;

        public readonly int width, depth;
        public readonly float cell;
        readonly Fuel[] fuel;
        readonly CellFire[] state;
        readonly float[] left;
        readonly Random rng;
        /// <summary>The wind's direction on the grid (cells): the fire runs faster this way.</summary>
        public float windX = 0f, windZ = 1f;
        public int BurningCount { get; private set; }
        public int BurntCount { get; private set; }
        public float Time { get; private set; }

        public FireGrid(int width, int depth, float cell, int seed)
        {
            this.width = width; this.depth = depth; this.cell = cell;
            fuel = new Fuel[width * depth]; state = new CellFire[width * depth]; left = new float[width * depth];
            for (int i = 0; i < fuel.Length; i++) fuel[i] = Fuel.Grass;
            rng = new Random(seed);
        }

        public bool Inside(int x, int z) => x >= 0 && z >= 0 && x < width && z < depth;
        int I(int x, int z) => z * width + x;
        public Fuel FuelAt(int x, int z) => Inside(x, z) ? fuel[I(x, z)] : Fuel.None;
        public CellFire StateAt(int x, int z) => Inside(x, z) ? state[I(x, z)] : CellFire.Unburnt;
        public float BurnLeft(int x, int z) => Inside(x, z) ? left[I(x, z)] : 0f;
        public void SetFuel(int x, int z, Fuel f) { if (Inside(x, z)) fuel[I(x, z)] = f; }
        public bool Active => BurningCount > 0;

        /// <summary>How long a cell burns (s), by its fuel.</summary>
        /// (Balance, 2026-10-29: the front stands about 27 m deep in grass, too deep to run through; the whole band burns
        /// for about two minutes, and the straight way north opens after about one and a half.)
        public static float BurnTime(Fuel f) => f == Fuel.Peat ? 150f : f == Fuel.Reeds ? 12f : f == Fuel.Grass ? 18f : f == Fuel.Tree ? 130f : f == Fuel.Ground ? 9f : 0f;
        /// <summary>How readily it catches from a burning neighbour (per second, before the wind).</summary>
        /// (Tuned so the front runs about 1.6 m/s downwind through dry grass, 2 m cells.)
        public static float Catch(Fuel f) => f == Fuel.Peat ? 0.13f : f == Fuel.Reeds ? 0.15f : f == Fuel.Grass ? 0.11f : f == Fuel.Tree ? 0.05f : f == Fuel.Ground ? 0.025f : 0f;

        public bool Ignite(int x, int z)
        {
            if (!Inside(x, z)) return false;
            int i = I(x, z);
            if (state[i] != CellFire.Unburnt || fuel[i] == Fuel.None) return false;
            state[i] = CellFire.Burning; left[i] = BurnTime(fuel[i]); BurningCount++;
            return true;
        }

        static readonly int[] dx = { -1, 0, 1, -1, 1, -1, 0, 1 }, dz = { -1, -1, -1, 0, 0, 1, 1, 1 };
        readonly System.Collections.Generic.List<int> lit = new System.Collections.Generic.List<int>();

        /// <summary>One fixed step of <see cref="Step"/> seconds.</summary>
        public void Tick()
        {
            Time += Step;
            lit.Clear();
            for (int z = 0; z < depth; z++)
                for (int x = 0; x < width; x++)
                {
                    int i = I(x, z);
                    if (state[i] != CellFire.Burning) continue;
                    for (int k = 0; k < 8; k++)
                    {
                        int nx = x + dx[k], nz = z + dz[k];
                        if (!Inside(nx, nz)) continue;
                        int j = I(nx, nz);
                        if (state[j] != CellFire.Unburnt || fuel[j] == Fuel.None) continue;
                        // downwind ×2.2, across ×1, upwind ×0.3; diagonals a little less (they're further)
                        float along = (dx[k] * windX + dz[k] * windZ) / (k == 1 || k == 3 || k == 4 || k == 6 ? 1f : 1.414f);
                        float wind = along > 0.5f ? 2.2f : along < -0.5f ? 0.3f : 1f;
                        float p = Catch(fuel[j]) * wind * Step * (k == 1 || k == 3 || k == 4 || k == 6 ? 1f : 0.7f);
                        if (rng.NextDouble() < p) lit.Add(j);
                    }
                    left[i] -= Step;
                    if (left[i] <= 0f) { state[i] = CellFire.Burnt; BurningCount--; BurntCount++; }
                }
            foreach (int j in lit)
                if (state[j] == CellFire.Unburnt) { state[j] = CellFire.Burning; left[j] = BurnTime(fuel[j]); BurningCount++; }
        }

        /// <summary>Where the fen's fire can run (the user, 2026-11-13: "the fire must not spread as a circle to every
        /// side: it branches, so that I have to pick my way between the fires"; and the same evening, of the first try,
        /// one fan from the torch: "I just walked round its right side and there was no fire at all: it has to keep
        /// spreading, a great deal of flame"). Fans of fingers stand side by side right across the band, one every
        /// <see cref="FanPitch"/> cells: each fan three fingers from its root, wandering north with the wind and throwing
        /// off side branches, kept inside its own strip; between two fans' strips a lane is left that never burns, and the
        /// strips (so the lanes) wind together as they go north. True = peat that burns long; false = wet ground.
        /// <paramref name="spots"/>: the fans' roots, the torch's own first, then outward to both sides: the wind
        /// carries sparks along the band, and they catch one after another. The same seed gives the same fire.</summary>
        public static bool[] Fingers(int width, int depth, int seed, int startX, int startZ, out int[] spots)
        {
            var on = new bool[width * depth];
            var rng = new Random(seed * 31 + 7);
            float phase = (float)rng.NextDouble() * 6.28f;
            float Middle(int k, float z) => startX + k * FanPitch + 4.5f * (float)Math.Sin(z * 0.21f + phase);
            void Disc(float cx, float cz, float r)
            {
                for (int z = (int)Math.Floor(cz - r); z <= (int)Math.Ceiling(cz + r); z++)
                    for (int x = (int)Math.Floor(cx - r); x <= (int)Math.Ceiling(cx + r); x++)
                        if (x >= 0 && z >= 0 && x < width && z < depth && (x - cx) * (x - cx) + (z - cz) * (z - cz) <= r * r) on[z * width + x] = true;
            }
            var roots = new System.Collections.Generic.List<int>();
            for (int step = 0; step < 400; step++)
            {
                int k = step == 0 ? 0 : (step % 2 == 1 ? -(step + 1) / 2 : step / 2);   // 0, -1, 1, -2, 2 ...
                float cx = Middle(k, startZ);
                if (cx < FanHalf + 2f || cx > width - 1 - FanHalf - 2f) { if (Math.Abs(k) * FanPitch > width) break; continue; }
                roots.Add(startZ * width + (int)Math.Round(cx));
                Disc(cx, startZ, 2.3f);
                var todo = new System.Collections.Generic.List<float[]>();   // x, z, heading (radians off north), length, generation
                foreach (float a0 in new[] { 0f, -0.5f, 0.5f }) todo.Add(new[] { cx, startZ, a0, 400f, 0f });
                while (todo.Count > 0)
                {
                    var w = todo[todo.Count - 1]; todo.RemoveAt(todo.Count - 1);
                    float x = w[0], z = w[1], heading = w[2], wander = 0f;
                    int gen = (int)w[4], since = 0, next = 9 + rng.Next(7);
                    for (int i = 0; i < (int)w[3]; i++)
                    {
                        wander = Math.Max(-0.4f, Math.Min(0.4f, wander + (float)(rng.NextDouble() * 2 - 1) * 0.2f));
                        float ang = heading + wander;
                        x += (float)Math.Sin(ang); z += (float)Math.Cos(ang);
                        if (z < 0f || z > depth - 1) break;
                        // kept in its own strip: at the strip's edge it turns back in (the lane beyond stays clear)
                        float mid = Middle(k, z);
                        if (x < mid - FanHalf) { x = mid - FanHalf; heading = Math.Abs(heading) * 0.6f + 0.15f; wander = 0f; }
                        else if (x > mid + FanHalf) { x = mid + FanHalf; heading = -Math.Abs(heading) * 0.6f - 0.15f; wander = 0f; }
                        Disc(x, z, gen == 0 ? 1.25f : 1.05f);
                        if (gen == 0 && ++since >= next)
                        {
                            since = 0; next = 9 + rng.Next(7);
                            float side = rng.Next(2) == 0 ? -1f : 1f;
                            float off = Math.Max(-1.4f, Math.Min(1.4f, ang + side * (0.65f + (float)rng.NextDouble() * 0.45f)));
                            todo.Add(new[] { x, z, off, 6f + rng.Next(8), 1f });
                        }
                    }
                }
            }
            spots = roots.ToArray();
            return on;
        }
        /// <summary>The fans stand this many cells apart, and a fan's fingers keep within this many cells of its strip's
        /// middle: what is left between two strips is the lane (four or five cells clear: some ten metres).</summary>
        public const int FanPitch = 19;
        public const float FanHalf = 7f;

        /// <summary>Burn until it's out (or the cap): a loaded game lays the burnt ground out again this way.</summary>
        public void RunToEnd(float maxSeconds = 1200f)
        {
            while (Active && Time < maxSeconds) Tick();
        }
    }
}
