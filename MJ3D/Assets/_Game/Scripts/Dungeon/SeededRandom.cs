using System.Collections.Generic;

namespace Ashvale.Dungeon
{
    /// <summary>Stable 32-bit FNV-1a hash. Unlike string.GetHashCode it is identical on every runtime and run.</summary>
    public static class StableHash
    {
        public static int Fnv1a(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; }
                return (int)h;
            }
        }

        /// <summary>Seed for one generation stream, e.g. Derive(master, "floor:2/layout").</summary>
        public static int Derive(int masterSeed, string stream) =>
            Fnv1a(masterSeed.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" + stream);
    }

    /// <summary>
    /// Deterministic random stream for generation (never UnityEngine.Random, never time).
    /// One instance per stream (layout, content, safezones...) so changing one pass doesn't reshuffle others.
    /// </summary>
    public class SeededRandom
    {
        readonly System.Random rng;

        public SeededRandom(int seed) { rng = new System.Random(seed); }
        public SeededRandom(int masterSeed, string stream) : this(StableHash.Derive(masterSeed, stream)) { }

        public System.Random Raw => rng;

        /// <summary>Integer in [min, maxExclusive).</summary>
        public int Range(int min, int maxExclusive) => maxExclusive <= min ? min : rng.Next(min, maxExclusive);
        /// <summary>Integer in [min, max] inclusive.</summary>
        public int RangeInclusive(int min, int max) => Range(min, max + 1);
        public float Float01() => (float)rng.NextDouble();
        public float Range(float min, float max) => min + (max - min) * Float01();
        public bool Chance(float p) => rng.NextDouble() < p;

        public T Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];

        /// <summary>Index chosen in proportion to the weights (returns -1 if all weights are zero).</summary>
        public int WeightedIndex(IReadOnlyList<float> weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++) total += weights[i] > 0f ? weights[i] : 0f;
            if (total <= 0f) return -1;
            float roll = Float01() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f) continue;
                roll -= weights[i];
                if (roll <= 0f) return i;
            }
            return weights.Count - 1;
        }

        public void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }
    }
}
