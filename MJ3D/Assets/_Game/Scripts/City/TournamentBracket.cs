using System.Collections.Generic;

namespace Ashvale.City
{
    /// <summary>
    /// Ruler's Day's bracket (16 fighters, the user's choice 2026-10-28): the hero, the four named fighters and eleven
    /// A-rank adventurers who go out early. The hero's path is fixed by the story: Sir Otto Grell in round 1, Old Mordecai
    /// Venn in the quarter-final, Kael Draven in the semi-final, Rennick Hale in the final. The bouts the hero isn't in
    /// are decided by a seed from the save, so they're the same every time you look, and the named fighters always come
    /// through. The betting booth pays on those bouts at odds from the two ratings. Pure: tested.
    /// </summary>
    public static class TournamentBracket
    {
        public const int Hero = 0, Otto = 1, Mordecai = 2, Kael = 3, Rennick = 4;

        /// <summary>Everyone on the lists, by index (0 = the hero, named below). Ratings decide the odds.</summary>
        public static readonly string[] Names =
        {
            "you", "Sir Otto Grell", "Old Mordecai Venn", "Kael Draven", "Rennick Hale",
            "Brenna Thorne", "Garrow the Red", "Ilse Varga", "Tomas Wick", "Hallam Reyes", "Sable Orrin",
            "Dunstan Mere", "Petra Locke", "Joss Harlan", "Neve Calder", "Aldous Brack",
        };
        public static readonly int[] Ratings = { 70, 68, 72, 80, 90, 55, 62, 58, 50, 60, 57, 53, 61, 49, 56, 52 };

        /// <summary>Round 1's eight bouts, in bracket order: winners of 0–1 meet in the quarter-final, and so on.</summary>
        public static readonly int[,] Round1 =
        {
            { Hero, Otto }, { Mordecai, 5 }, { Kael, 6 }, { 7, 8 }, { Rennick, 9 }, { 10, 11 }, { 12, 13 }, { 14, 15 },
        };

        /// <summary>The fighters still in after <paramref name="round"/> rounds (0 = everyone), in bracket order;
        /// <paramref name="seed"/> decides the bouts between two unnamed fighters.</summary>
        public static List<int> Standing(int round, int seed)
        {
            var list = new List<int>();
            for (int i = 0; i < 8; i++) { list.Add(Round1[i, 0]); list.Add(Round1[i, 1]); }
            for (int r = 0; r < round && list.Count > 1; r++)
            {
                var next = new List<int>();
                for (int i = 0; i + 1 < list.Count; i += 2) next.Add(Winner(list[i], list[i + 1], seed, r));
                list = next;
            }
            return list;
        }

        /// <summary>The bouts of round <paramref name="round"/> (0 = round 1 … 3 = the final), each a pair.</summary>
        public static List<(int a, int b)> Bouts(int round, int seed)
        {
            var s = Standing(round, seed);
            var res = new List<(int, int)>();
            for (int i = 0; i + 1 < s.Count; i += 2) res.Add((s[i], s[i + 1]));
            return res;
        }

        /// <summary>Who comes through a bout. The hero always does (losing only sends you back to try again); the named
        /// fighters beat anyone else; between two unnamed ones the seed picks, leaning on the ratings.</summary>
        public static int Winner(int a, int b, int seed, int round)
        {
            if (a == Hero || b == Hero) return Hero;
            bool na = a <= Rennick, nb = b <= Rennick;
            if (na && !nb) return a;
            if (nb && !na) return b;
            if (na && nb) return Ratings[a] >= Ratings[b] ? a : b;
            int lo = System.Math.Min(a, b), hi = System.Math.Max(a, b);   // the same bout whichever way round it's asked
            return Roll(seed, round, lo, hi) < Chance(lo, hi) ? lo : hi;
        }

        /// <summary>The chance <paramref name="a"/> beats <paramref name="b"/>, from the ratings (0.15 … 0.85).</summary>
        public static float Chance(int a, int b)
        {
            float d = Ratings[a] - Ratings[b];
            float p = 1f / (1f + (float)System.Math.Exp(-d / 6f));
            return System.Math.Min(0.85f, System.Math.Max(0.15f, p));
        }

        /// <summary>What a winning bet on <paramref name="pick"/> pays per coin staked (stake included), before the city's tenth.</summary>
        public static float Odds(int pick, int other)
        {
            float p = (pick <= Rennick && other > Rennick) ? 0.9f : (other <= Rennick && pick > Rennick) ? 0.1f : Chance(pick, other);
            return (float)System.Math.Round(System.Math.Max(1.1f, 0.92f / p) * 10f) / 10f;
        }

        /// <summary>A stable number in [0, 1) for one bout.</summary>
        static float Roll(int seed, int round, int a, int b)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (int v in new[] { seed, round, System.Math.Min(a, b), System.Math.Max(a, b) }) { h ^= (uint)v; h *= 16777619u; h ^= h >> 13; }
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
