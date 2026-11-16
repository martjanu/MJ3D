using System.Collections.Generic;
using Ashvale.Wildwood;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The hunt is everywhere (the user, 2026-11-13: "make far more NPCs, I really meet nobody; they're meant to be
    /// finding me and there are hardly any"; with 60 a region, the next day: "still too few: I can travel a long way
    /// and meet nobody. The men who guard a gate or a bridge may stand; a camp may keep one or two; everyone else
    /// walks, does something, all over the map, so that even by day I have to dodge them. Make it 150, a hundred of
    /// them walking; by night fewer, some 80, because some just won't search in the dark. Three quarters of the people
    /// go in twos and threes, a quarter alone"). After a region's own parties and posts are placed, this fills it up
    /// to <see cref="PeopleByDay"/> with more parties, spread over the whole region, each walking a long round of its
    /// own that keeps to one side of every river, cleft and ridge, out of the fen's bog and mere, and out of Varek's
    /// dell. Enough of them go home at dusk to leave <see cref="PeopleByNight"/>. The same seed gives the same parties.
    /// </summary>
    public static partial class WildwoodBuilder
    {
        /// <summary>How many people (hounds and beasts not counted) each of the four regions has by day, and by night.</summary>
        /// (The user, 2026-11-16: "at most 60, 80, 150, 100 through the regions": the road, the pines, the fen, the old
        /// wood; by night about half, as the fen's 150 went to 80.)
        public static readonly int[] PeopleByDay = { 60, 80, 150, 100 }, PeopleByNight = { 32, 43, 80, 53 };

        /// <summary>Who searches by night too, and who only by day, region by region.</summary>
        static readonly HunterKind[][] NightKinds =
        {
            new[] { HunterKind.Guard, HunterKind.Guard, HunterKind.Adventurer, HunterKind.Archer, HunterKind.Tracker },
            new[] { HunterKind.Adventurer, HunterKind.Archer, HunterKind.Adventurer, HunterKind.Tracker },
            new[] { HunterKind.Tracker, HunterKind.Adventurer, HunterKind.Archer, HunterKind.Tracker },
            new[] { HunterKind.Adventurer, HunterKind.Archer, HunterKind.Tracker, HunterKind.Adventurer },
        };
        static readonly HunterKind[][] DayKinds =
        {
            new[] { HunterKind.Volunteer, HunterKind.Traveller, HunterKind.Guard, HunterKind.Volunteer, HunterKind.Adventurer },
            new[] { HunterKind.Volunteer, HunterKind.Adventurer, HunterKind.Traveller, HunterKind.Archer },
            new[] { HunterKind.Volunteer, HunterKind.Tracker, HunterKind.Adventurer },
            new[] { HunterKind.Adventurer, HunterKind.Archer, HunterKind.Tracker },
        };

        /// <summary>Spots no round may use: region, local x, local z (cut off from the ground round them on the NavMesh;
        /// found by walking every leg of every round in play).</summary>
        static readonly Vector3[] CrowdNoGo = { new Vector3(4f, 29f, -206f), new Vector3(1f, -63f, 48f), new Vector3(2f, -7f, -307f), new Vector3(4f, 30f, 96f) };

        /// <summary>How many of a party are people (plain rule).</summary>
        public static int People(HunterKind[] group)
        {
            int n = 0;
            foreach (var k in group) if (k != HunterKind.Hound && k != HunterKind.Boar && k != HunterKind.Wolf && k != HunterKind.Bear && k != HunterKind.Deer && k != HunterKind.Snake && k != HunterKind.Spider) n++;
            return n;
        }

        /// <summary>How many walk together: 44 parties in a hundred are one man, 34 a pair, 22 three: a quarter of the
        /// people alone, three quarters in twos and threes.</summary>
        static int PartySize(System.Random rng)
        {
            double r = rng.NextDouble();
            return r < 0.44 ? 1 : r < 0.78 ? 2 : 3;
        }

        /// <summary>Fills region <paramref name="index"/> up to <see cref="PeopleByDay"/> people.</summary>
        static void Crowd(int index, Transform t, WildwoodMap.Shape s)
        {
            if (index < WildwoodStory.Road || index > WildwoodStory.OldForest) return;
            int night = 0, dayOnly = 0;
            int byDay = PeopleByDay[index - 1], byNight = PeopleByNight[index - 1];
            var taken = new List<Vector2>();
            foreach (var m in t.GetComponentsInChildren<PatrolMarker>(true))
            {
                if (!m.name.StartsWith("Patrol")) continue;
                if (m.dayOnly) dayOnly += People(m.group); else night += People(m.group);
                taken.Add(new Vector2(m.transform.localPosition.x, m.transform.localPosition.z));
            }
            var rng = new System.Random(9100 + index * 77);
            float half = WildwoodMap.Half - 30f;
            int added = 0, alone = 0;
            for (int tries = 0; tries < 30000 && night + dayOnly < byDay; tries++)
            {
                var c = new Vector2((float)(rng.NextDouble() * 2 - 1) * half, (float)(rng.NextDouble() * 2 - 1) * half);
                if ((c - s.start).magnitude < 70f) continue;   // nobody stands over him where he comes in
                bool crowded = false;
                foreach (var o in taken) if ((o - c).sqrMagnitude < 30f * 30f) { crowded = true; break; }
                if (crowded || !CrowdSpot(index, s, c)) continue;
                // a long round of three to five points about the middle (they cover ground: there is always somebody
                // coming), each leg clear of water, clefts and ridges
                int n = 3 + rng.Next(3);
                var pts = new Vector2[n];
                float a0 = (float)rng.NextDouble() * Mathf.PI * 2f;
                bool ok = true;
                for (int i = 0; i < n && ok; i++)
                {
                    float a = a0 + i * Mathf.PI * 2f / n, r = 30f + (float)rng.NextDouble() * 65f;
                    pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    ok = CrowdSpot(index, s, pts[i]);
                }
                for (int i = 0; i < n && ok; i++) ok = CrowdLeg(s, pts[i], pts[(i + 1) % n]);
                if (!ok) continue;
                bool noGo = false;
                foreach (var bad in CrowdNoGo) foreach (var q in pts) if ((int)bad.x == index && (q - new Vector2(bad.y, bad.z)).sqrMagnitude < 100f) noGo = true;
                if (noGo) continue;
                // whichever of the two (the night's searchers, the day's only) is behind its share gets this party
                bool goesHome = night * (byDay - byNight) > dayOnly * byNight || night >= byNight;
                var pool = goesHome ? DayKinds[index - 1] : NightKinds[index - 1];
                int size = Mathf.Min(PartySize(rng), byDay - night - dayOnly);
                var group = new List<HunterKind>();
                for (int i = 0; i < size; i++) group.Add(pool[rng.Next(pool.Length)]);
                if (group.Contains(HunterKind.Tracker) && rng.NextDouble() < 0.35) group.Add(HunterKind.Hound);
                Patrol(t, group.ToArray(), false, goesHome, Route(s, pts));
                if (goesHome) dayOnly += size; else night += size;
                if (size == 1) alone++;
                taken.Add(c); added++;
            }
            Debug.Log("[Wildwood] region " + index + ": " + added + " more parties (" + alone + " of them one man), " + (night + dayOnly) + " people by day, " + night + " by night");
        }

        /// <summary>Somewhere a searcher can stand: inside the region, off its waters, clefts and ridges; in the fen out of
        /// the bog's belt and the mere; in the old wood south of Varek's dell.</summary>
        static bool CrowdSpot(int index, WildwoodMap.Shape s, Vector2 p)
        {
            float lim = WildwoodMap.Half - 22f;
            if (Mathf.Abs(p.x) > lim || Mathf.Abs(p.y) > lim) return false;
            foreach (var ch in s.channels) if (LineDistance(ch.line, p) < ch.width * 0.5f + ch.bank + 9f) return false;
            foreach (var w in s.walls) if (LineDistance(w.line, p) < w.halfWidth + 9f) return false;
            foreach (var pond in s.ponds) if ((pond.at - p).magnitude < pond.radius + 5f) return false;
            if (index == WildwoodStory.Marsh && p.y > WildwoodMap.BogSouth - 10f && p.y < WildwoodMap.BogNorth + 10f) return false;
            if (index == WildwoodStory.Marsh && (p - WildwoodMap.EelHut).magnitude < 26f) return false;   // nobody's round goes by the eel-catcher's door
            if (index == WildwoodStory.OldForest && p.y > WildwoodMap.DellSouth.y - 14f) return false;
            return true;
        }

        /// <summary>A leg of a round crosses no river, cleft or ridge (a searcher's round keeps to its own side), and in
        /// the fen it doesn't cut across the bog's belt.</summary>
        static bool CrowdLeg(WildwoodMap.Shape s, Vector2 a, Vector2 b)
        {
            foreach (var ch in s.channels) if (Crosses(ch.line, a, b)) return false;
            foreach (var w in s.walls) if (Crosses(w.line, a, b)) return false;
            foreach (var pond in s.ponds) if (SegmentDistance(a, b, pond.at) < pond.radius + 3f) return false;
            if (s.index == WildwoodStory.Marsh && (a.y < WildwoodMap.BogSouth) != (b.y < WildwoodMap.BogSouth)) return false;
            if (s.index == WildwoodStory.Marsh && SegmentDistance(a, b, WildwoodMap.EelHut) < 18f) return false;
            return true;
        }

        static float LineDistance(Vector2[] line, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Length; i++) best = Mathf.Min(best, SegmentDistance(line[i], line[i + 1], p));
            return best;
        }

        static float SegmentDistance(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static bool Crosses(Vector2[] line, Vector2 a, Vector2 b)
        {
            for (int i = 0; i + 1 < line.Length; i++) if (SegmentsCross(line[i], line[i + 1], a, b)) return true;
            return false;
        }

        static bool SegmentsCross(Vector2 p, Vector2 q, Vector2 a, Vector2 b)
        {
            float d1 = Side(p, q, a), d2 = Side(p, q, b), d3 = Side(a, b, p), d4 = Side(a, b, q);
            return d1 * d2 < 0f && d3 * d4 < 0f;
        }

        static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
    }
}
