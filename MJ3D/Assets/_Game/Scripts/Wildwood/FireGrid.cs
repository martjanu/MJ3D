using System;

namespace Ashvale.Wildwood
{
    /// <summary>What a patch of the fen burns like.</summary>
    public enum Fuel : byte { None, Ground, Grass, Reeds, Tree }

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
        public static float BurnTime(Fuel f) => f == Fuel.Reeds ? 12f : f == Fuel.Grass ? 18f : f == Fuel.Tree ? 55f : f == Fuel.Ground ? 9f : 0f;
        /// <summary>How readily it catches from a burning neighbour (per second, before the wind).</summary>
        /// (Tuned so the front runs about 1.6 m/s downwind through dry grass, 2 m cells.)
        public static float Catch(Fuel f) => f == Fuel.Reeds ? 0.15f : f == Fuel.Grass ? 0.11f : f == Fuel.Tree ? 0.05f : f == Fuel.Ground ? 0.025f : 0f;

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

        /// <summary>Burn until it's out (or the cap): a loaded game lays the burnt ground out again this way.</summary>
        public void RunToEnd(float maxSeconds = 1200f)
        {
            while (Active && Time < maxSeconds) Tick();
        }
    }
}
