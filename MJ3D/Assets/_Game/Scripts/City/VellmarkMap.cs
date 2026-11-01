using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// The plan of Vellmark in world metres (x east, z north). Drawn from the approved plan sketch
    /// (1 px = 0.25 m; the sketch's y runs south, so z = -(y - 650) * 0.25). The sea is west, the road to the Pit north.
    /// Everything the builder places (walls, water, streets, districts, landmarks) comes from here, so the runtime
    /// (minimap, NPC districts, district music) can read the same plan.
    /// </summary>
    public static class VellmarkMap
    {
        public const float Scale = 0.25f;
        static Vector2 P(float px, float py) => new Vector2((px - 900f) * Scale, -(py - 650f) * Scale);

        public enum District { None, Harbour, OldTown, GuildQuarter, CrownHill, LanternGardens, Lowtown, Rookery }

        /// <summary>The city wall, clockwise, as a closed polygon (towers at every vertex).</summary>
        public static readonly Vector2[] Wall = { P(330,230), P(520,150), P(760,120), P(980,135), P(1200,170), P(1420,260), P(1580,420), P(1640,640), P(1600,880), P(1470,1060), P(1250,1180), P(980,1210), P(720,1170), P(520,1100), P(380,980), P(330,860) };
        /// <summary>The shore wall between the two bay corners runs along x = Wall[0].x; the sea is west of it.</summary>
        public static float ShoreX => P(330, 0).x;
        /// <summary>The harbour basin cut into the shore (water), closed by two breakwaters out to the sea gate.</summary>
        public static readonly Vector2[] Bay = { P(330,330), P(470,330), P(560,420), P(560,640), P(470,730), P(330,730) };
        public static readonly Vector2[] BreakwaterN = { P(330,330), P(180,350), P(120,420) };
        public static readonly Vector2[] BreakwaterS = { P(330,730), P(180,710), P(120,640) };
        public static readonly Vector2 Lighthouse = P(180, 345);
        public static readonly Vector2[] Piers = { P(470,420), P(470,530), P(470,640) };   // outer ends on the quay side; they run west into the bay
        public const int ArrivalPier = 1;
        public static readonly Vector2 Quay = P(560, 530);

        /// <summary>River centre line from the east wall to the sea.</summary>
        public static readonly Vector2[] River = { P(1700,690), P(1640,700), P(1560,720), P(1480,790), P(1380,860), P(1250,900), P(1130,940), P(1000,990), P(880,1040), P(760,1050), P(640,1020), P(540,980), P(430,930), P(340,900), P(280,890) };
        public const float RiverWidth = 9f;
        public static readonly Vector2 Pond = P(1170, 860); public const float PondRadius = 18f;
        public static readonly Vector2[] Bridges = { P(960,1030), P(1310,880), P(1460,800), P(640,1020) };   // (the park bridge moved upstream: where the river runs into the pond its north end landed in the water)   // Old Bridge, park bridge, High Ward bridge, Lowtown footbridge

        /// <summary>Main streets (lamp-lit): the roads below, then an avenue from every big building's door out to the
        /// nearest road (<see cref="Avenues"/>; the user, 2026-11-01: wide streets to the main buildings, no squeezing
        /// between houses). Set in the static constructor, once the landmarks are known.</summary>
        public static readonly Vector2[][] MainStreets;
        /// <summary>How many of <see cref="MainStreets"/> are the old roads (the rest are the avenues).</summary>
        public static readonly int RoadCount;

        static readonly Vector2[][] Roads =
        {
            new[] { P(540,530), P(700,520), P(860,520) },                       // Lantern Way: arrival pier -> square
            new[] { P(930,420), P(900,300), P(880,120) },                       // North road -> North gate
            new[] { P(1000,480), P(1200,450), P(1420,420), P(1640,470) },       // East road over Crown Hill -> East gate
            new[] { P(930,600), P(950,780), P(980,1000), P(1000,1210) },        // South road -> Old Bridge -> South gate
            new[] { P(1060,430), P(1250,480), P(1400,520) },                    // Hill road: City Hall -> Magistracy
            new[] { P(560,340), P(560,720) },                                   // Quay road
        };
        /// <summary>Side streets: the lanes that carry the houses of each district.</summary>
        public static readonly Vector2[][] Lanes =
        {
            new[] { P(600,360), P(760,330), P(900,300) }, new[] { P(640,460), P(760,440), P(860,440) }, new[] { P(600,620), P(760,650), P(880,630) }, new[] { P(640,720), P(800,760), P(1000,700) },   // harbour / old town
            new[] { P(560,180), P(700,160), P(820,200) }, new[] { P(980,200), P(1100,240), P(1150,320) }, new[] { P(700,240), P(830,250), P(1000,330) },          // guild quarter
            new[] { P(1130,360), P(1300,330), P(1450,330) }, new[] { P(1160,560), P(1320,560), P(1480,600), P(1560,560) }, new[] { P(1500,400), P(1560,520) },     // crown hill
            new[] { P(840,830), P(900,900), P(1000,880) }, new[] { P(1250,980), P(1380,960), P(1480,900) },                                                        // gardens
            new[] { P(860,1080), P(960,1100), P(1100,1120), P(1250,1100) }, new[] { P(800,1020), P(860,1140), P(960,1180) }, new[] { P(1100,1040), P(1300,1040), P(1420,1010) },   // lowtown
            new[] { P(400,800), P(500,780), P(600,820) }, new[] { P(420,880), P(560,900), P(700,920) }, new[] { P(480,1000), P(600,1060), P(720,1100) },             // rookery
        };

        public static readonly Dictionary<District, Vector2[]> Districts = new Dictionary<District, Vector2[]>
        {
            [District.Harbour] = new[] { P(560,330), P(760,300), P(800,560), P(760,760), P(560,730) },
            [District.OldTown] = new[] { P(760,300), P(1040,280), P(1120,520), P(1060,760), P(800,760), P(800,560) },
            [District.GuildQuarter] = new[] { P(540,150), P(760,122), P(980,135), P(1150,165), P(1120,330), P(1040,280), P(760,300) },
            [District.CrownHill] = new[] { P(1120,330), P(1420,262), P(1580,420), P(1640,640), P(1500,760), P(1120,520) },
            [District.LanternGardens] = new[] { P(800,760), P(1060,760), P(1500,760), P(1560,900), P(1380,1000), P(1050,1010), P(820,980) },
            [District.Lowtown] = new[] { P(820,980), P(1050,1010), P(1380,1000), P(1470,1060), P(1250,1180), P(980,1210), P(720,1170) },
            [District.Rookery] = new[] { P(560,730), P(800,760), P(820,980), P(720,1170), P(520,1100), P(380,980), P(330,860), P(470,730) },
        };

        public static readonly Vector2[] MarketSquare = { P(860,440), P(1000,420), P(1040,520), P(1000,620), P(880,630), P(840,540) };
        public static readonly Vector2 Statue = P(945, 530);
        public static readonly Vector2 HillTop = P(1430, 520); public const float HillHeight = 11f, HillRadius = 95f;

        /// <summary>Landmarks: name, centre, footprint (w × d), yaw (degrees, 0 = front faces south).</summary>
        public struct Landmark { public string id, name; public Vector2 at; public Vector2 size; public float yaw; public District district; }
        public static readonly Landmark[] Landmarks =
        {
            new Landmark { id = "cathedral", name = "Cathedral of the Tides", at = P(930, 375), size = new Vector2(32, 16), yaw = 180f, district = District.OldTown },
            new Landmark { id = "cityhall", name = "City Hall", at = P(1075, 395), size = new Vector2(22, 12), yaw = 180f, district = District.OldTown },
            new Landmark { id = "guild", name = "Adventurers' Guild", at = P(900, 220), size = new Vector2(38, 24), yaw = 180f, district = District.GuildQuarter },
            new Landmark { id = "arena", name = "The Arena", at = P(1070, 200), size = new Vector2(22, 22), yaw = 0f, district = District.GuildQuarter },
            new Landmark { id = "magistracy", name = "The Magistracy", at = P(1430, 420), size = new Vector2(28, 14), yaw = 180f, district = District.CrownHill },
            new Landmark { id = "garrison", name = "The Garrison", at = P(1520, 480), size = new Vector2(18, 12), yaw = 90f, district = District.CrownHill },
            new Landmark { id = "warehouses", name = "Harbour Warehouses", at = P(640, 420), size = new Vector2(28, 12), yaw = 180f, district = District.Harbour },
            new Landmark { id = "fishmarket", name = "Fish Market", at = P(640, 640), size = new Vector2(20, 10), yaw = 0f, district = District.Harbour },
            new Landmark { id = "graveyard", name = "Graveyard", at = P(1020, 1090), size = new Vector2(30, 20), yaw = 0f, district = District.Lowtown },
            new Landmark { id = "blackmarket", name = "Black Market", at = P(460, 830), size = new Vector2(16, 10), yaw = 0f, district = District.Rookery },
            new Landmark { id = "harbour_inn", name = "The Drowned Gull (inn)", at = P(700, 560), size = new Vector2(14, 10), yaw = 180f, district = District.Harbour },
            new Landmark { id = "market_inn", name = "The Crown & Anchor (inn)", at = P(1060, 560), size = new Vector2(14, 10), yaw = 270f, district = District.OldTown },
            new Landmark { id = "guild_inn", name = "The Broken Blade (inn)", at = P(800, 260), size = new Vector2(14, 10), yaw = 0f, district = District.GuildQuarter },
            new Landmark { id = "grand_hotel", name = "The Sovereign Hotel", at = P(1300, 400), size = new Vector2(18, 12), yaw = 180f, district = District.CrownHill },
            new Landmark { id = "flophouse", name = "Rook's Rest (flophouse)", at = P(600, 900), size = new Vector2(12, 8), yaw = 0f, district = District.Rookery },
            new Landmark { id = "smithy", name = "Smithy", at = P(1000, 260), size = new Vector2(12, 8), yaw = 180f, district = District.GuildQuarter },
            new Landmark { id = "fishing_dock", name = "Fishing Dock", at = P(960, 800), size = new Vector2(8, 4), yaw = 0f, district = District.LanternGardens },
        };

        public struct Gate { public string id; public Vector2 at; public float yaw; }
        public static readonly Gate[] Gates = { new Gate { id = "north", at = P(880,120), yaw = 0f }, new Gate { id = "east", at = P(1640,470), yaw = 90f }, new Gate { id = "south", at = P(1000,1210), yaw = 180f } };
        public static readonly Vector2 SeaGate = P(120, 530);

        static VellmarkMap()
        {
            var all = new List<Vector2[]>(Roads);
            RoadCount = all.Count;
            all.AddRange(Avenues());
            MainStreets = all.ToArray();
        }

        // ---------------- the big buildings' doors and their avenues ----------------

        /// <summary>The ground just outside a big building's way in (as the builder makes it), and the way it faces.</summary>
        public static Vector2 Entrance(Landmark l, out Vector2 front)
        {
            front = Vector2.down;   // the builder faces them south (local -z)
            switch (l.id)
            {
                case "cathedral": return l.at + new Vector2(-l.size.x / 2f - 3.5f, -6f);   // the door at the bell tower's foot, west end
                case "guild": return l.at + new Vector2(0f, -l.size.y / 2f - 2f);          // the yard gate
                case "market_inn": front = Vector2.left; return l.at + new Vector2(-l.size.y / 2f - 1.5f, 0f);
                case "garrison": front = Vector2.left; return l.at + new Vector2(-l.size.y / 2f - 2f, 0f);
                case "arena":
                    foreach (var g in Landmarks) if (g.id == "guild") front = (g.at - l.at).normalized;   // its gate faces the Guild
                    return l.at + front * (l.size.x / 2f + 1.5f);
                case "fishing_dock": return l.at + new Vector2(0f, -4f);
                case "fishmarket": return l.at + new Vector2(0f, -5f);
            }
            return l.at + new Vector2(0f, -l.size.y / 2f - 1.5f);
        }

        /// <summary>Inside a landmark's footprint (plus a margin)?</summary>
        public static bool InFootprint(Landmark l, Vector2 p, float margin)
        {
            float rad = l.yaw * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            Vector2 d = p - l.at;
            float lx = d.x * cs + d.y * sn, ly = -d.x * sn + d.y * cs;
            return Mathf.Abs(lx) <= l.size.x * 0.5f + margin && Mathf.Abs(ly) <= l.size.y * 0.5f + margin;
        }

        /// <summary>One avenue per big building: out of its door six metres, then straight to the nearest point of a road
        /// that can be reached without crossing water or another building.</summary>
        static List<Vector2[]> Avenues()
        {
            var list = new List<Vector2[]>();
            foreach (var l in Landmarks)
            {
                var door = Entrance(l, out var front);
                var step = door + front * 6f;
                if (InWater(step)) continue;
                Vector2 best = Vector2.zero; float bestD = float.MaxValue;
                foreach (var road in Roads)
                    for (int i = 0; i + 1 < road.Length; i++)
                    {
                        float L = Vector2.Distance(road[i], road[i + 1]);
                        for (float t = 0f; t <= L; t += 3f)
                        {
                            var q = Vector2.Lerp(road[i], road[i + 1], t / L);
                            float d = Vector2.Distance(step, q);
                            if (d >= bestD || !OpenWay(step, q, l)) continue;
                            best = q; bestD = d;
                        }
                    }
                if (bestD == float.MaxValue) continue;
                list.Add(bestD < 3f ? new[] { door, step } : new[] { door, step, best });
            }
            return list;
        }

        static bool OpenWay(Vector2 a, Vector2 b, Landmark self)
        {
            float L = Vector2.Distance(a, b);
            for (float t = 0f; t <= L; t += 1.5f)
            {
                var p = Vector2.Lerp(a, b, L > 0f ? t / L : 0f);
                if (InWater(p) && !NearBridge(p)) return false;
                foreach (var o in Landmarks) if (o.id != self.id && o.id != "fishing_dock" && InFootprint(o, p, 1.5f)) return false;
            }
            return true;
        }

        static bool NearBridge(Vector2 p) { foreach (var br in Bridges) if (Vector2.Distance(p, br) < 6f) return true; return false; }

        // ---------------- geometry helpers ----------------

        public static bool Inside(Vector2[] poly, Vector2 p)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) c = !c;
            return c;
        }

        public static float DistToPolyline(Vector2[] line, Vector2 p, out Vector2 closest, out Vector2 dir)
        {
            float best = float.MaxValue; closest = line[0]; dir = Vector2.right;
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = line[i], b = line[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                Vector2 q = a + ab * t; float d = Vector2.Distance(p, q);
                if (d < best) { best = d; closest = q; dir = ab.normalized; }
            }
            return best;
        }

        public static float DistToPolygonEdge(Vector2[] poly, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[j], b = poly[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.001f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        public static District DistrictAt(Vector2 p)
        {
            foreach (var kv in Districts) if (Inside(kv.Value, p)) return kv.Key;
            // the district polygons leave slivers between them: anything inside the wall belongs to the nearest one
            if (!Inside(Wall, p) || p.x < ShoreX || Inside(Bay, p)) return District.None;
            District best = District.None; float bd = float.MaxValue;
            foreach (var kv in Districts) { float d = DistToPolygonEdge(kv.Value, p); if (d < bd) { bd = d; best = kv.Key; } }
            return best;
        }

        public static float RiverDist(Vector2 p) => DistToPolyline(River, p, out _, out _);
        public static bool InWater(Vector2 p) => p.x < ShoreX || Inside(Bay, p) || RiverDist(p) < RiverWidth * 0.5f || Vector2.Distance(p, Pond) < PondRadius;

        public static string DistrictName(District d)
        {
            switch (d)
            {
                case District.Harbour: return "The Harbour";
                case District.OldTown: return "Old Town";
                case District.GuildQuarter: return "The Guild Quarter";
                case District.CrownHill: return "Crown Hill";
                case District.LanternGardens: return "Lantern Gardens";
                case District.Lowtown: return "Lowtown";
                case District.Rookery: return "The Rookery";
                default: return "Vellmark";
            }
        }
    }
}
