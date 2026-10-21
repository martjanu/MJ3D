using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Saltreach's houses: four streets of real houses along the coast, every one of them enterable. Each house has
    /// rooms (inner walls with doorways), about half have an upstairs (a staircase, an upper floor with bedrooms) and
    /// some a cellar under the back room (stone steps down through a hatch; the terrain is dug out underneath).
    /// What's inside depends on who lived there (see CoastBuilder.Furniture.cs). Floors are levelled into the slope.
    /// </summary>
    public static partial class CoastBuilder
    {
        public class HousePlan
        {
            public string name, kind, label;
            public Vector3 c;          // centre on the ground (y = floor)
            public float yaw;          // 180 = door to the north
            public int w, d;           // footprint (even metres)
            public bool upper, cellar;
            public int doorX;          // door centre along the front (local x)
            public int seed;
            public float wallH => upper ? GroundH + UpperH : SingleH;
        }

        const float GroundH = 3f, UpperH = 3f, SingleH = 4f, Th = 0.4f, CellarDepth = 2.6f;

        static readonly List<HousePlan> plans = new List<HousePlan>();

        struct Flat { public Vector3 c; public float yaw, hw, hd, y, margin; }
        static readonly List<Flat> flats = new List<Flat>(), pits = new List<Flat>();

        /// <summary>Levelled ground under the houses and dug-out cellars (applied last in HeightAt).</summary>
        static float ApplyFlats(float x, float z, float h)
        {
            foreach (var f in flats) h = FlatAt(f, x, z, h);
            foreach (var f in pits) h = FlatAt(f, x, z, h);
            return h;
        }

        static float FlatAt(Flat f, float x, float z, float h)
        {
            Vector3 l = Quaternion.Euler(0f, -f.yaw, 0f) * new Vector3(x - f.c.x, 0f, z - f.c.z);
            float dx = Mathf.Max(0f, Mathf.Abs(l.x) - f.hw), dz = Mathf.Max(0f, Mathf.Abs(l.z) - f.hd);
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist >= f.margin) return h;
            return Mathf.Lerp(f.y, h, Mathf.SmoothStep(0f, 1f, dist / Mathf.Max(0.01f, f.margin)));
        }

        // ====================================================================== planning

        static readonly string[] CommonKinds = { "fisher", "netmaker", "family", "widow", "poor", "sailor", "clerk", "boarding", "fisher", "family", "sailor", "netmaker", "poor", "widow", "clerk", "fisher" };

        static string Label(string kind)
        {
            switch (kind)
            {
                case "fisher": return "a fisherman's cottage";
                case "netmaker": return "the net-maker's house";
                case "family": return "a sailor's family home";
                case "widow": return "the widow's house";
                case "poor": return "a one-room cottage";
                case "sailor": return "a sailor's lodging";
                case "clerk": return "a clerk's house";
                case "boarding": return "the boarding house";
                case "office": return "the Harbour Office";
                case "chandlery": return "the chandlery";
                case "tavern": return "The Drowned Gull";
                case "baker": return "the bakery";
                case "doctor": return "the doctor's house";
                case "school": return "the schoolhouse";
                case "captain": return "the old captain's house";
                case "carpenter": return "the carpenter's workshop";
                case "cooper": return "the cooper's workshop";
                case "smokehouse": return "the smokehouse";
                case "warehouse": return "a warehouse";
                case "hut": return "the fisherman's hut";
                default: return "a house";
            }
        }

        static bool TwoStoreys(string kind, System.Random rng)
        {
            switch (kind)
            {
                case "office": case "tavern": case "netmaker": case "family": case "doctor": case "baker": case "captain": case "boarding": return true;
                case "clerk": case "sailor": return rng.NextDouble() < 0.5;
                default: return false;
            }
        }

        static bool HasCellar(string kind, System.Random rng)
        {
            switch (kind)
            {
                case "family": case "captain": case "tavern": case "baker": case "cooper": return true;
                case "widow": case "clerk": case "fisher": return rng.NextDouble() < 0.35;
                default: return false;
            }
        }

        /// <summary>Lay out the four streets (all doors face the sea), the warehouses and the quay hut.</summary>
        static void PlanTown()
        {
            plans.Clear(); flats.Clear(); pits.Clear();
            var rng = new System.Random(4242);
            int common = 0;
            var pinned = new Dictionary<string, string>
            {
                { "A:-1", "office" }, { "A:+3", "smokehouse" }, { "B:+1", "chandlery" }, { "B:-1", "tavern" },
                { "C:+1", "baker" }, { "C:-1", "doctor" }, { "D:-2", "school" }, { "D:+2", "captain" },
                { "D:-4", "carpenter" }, { "D:+4", "cooper" }, { "B:+4", "boarding" },
            };
            void Row(string row, float z, float xmin, float xmax, System.Func<float, float, bool> blocked)
            {
                // west half (counting out from the middle) and east half, so the pinned kinds sit near the square
                foreach (int dir in new[] { -1, 1 })
                {
                    float cursor = dir < 0 ? -2f : 2f;
                    int idx = 0;
                    for (int guard = 0; guard < 40; guard++)
                    {
                        int w = new[] { 10, 12, 12, 14 }[rng.Next(4)];
                        int d = row == "A" || row == "D" ? 12 : new[] { 10, 12 }[rng.Next(2)];
                        float gap = 3f + rng.Next(3);
                        float a = cursor, b = cursor + dir * w;
                        float lo = Mathf.Min(a, b), hi = Mathf.Max(a, b);
                        if (lo < xmin || hi > xmax) break;
                        if (blocked(lo, hi)) { cursor += dir * 4f; continue; }
                        idx++;
                        string key = row + ":" + (dir < 0 ? "-" : "+") + idx;
                        string kind = pinned.TryGetValue(key, out var k) ? k : CommonKinds[common++ % CommonKinds.Length];
                        if (kind == "tavern" || kind == "office" || kind == "captain") { w = 14; d = 12; b = cursor + dir * w; lo = Mathf.Min(a, b); hi = Mathf.Max(a, b); if (blocked(lo, hi) || lo < xmin || hi > xmax) { cursor += dir * 4f; continue; } }
                        var p = new HousePlan
                        {
                            name = "House " + key + " (" + kind + ")", kind = kind, label = Label(kind),
                            c = new Vector3((lo + hi) / 2f, 0f, z), yaw = 180f, w = w, d = d, seed = (key + kind).GetHashCode() & 0xffff
                        };
                        var hr = new System.Random(p.seed);
                        p.upper = TwoStoreys(kind, hr);
                        p.cellar = HasCellar(kind, hr) && w >= 12 && d >= 12;
                        int half = w / 2;
                        int[] doors = { -1, 1, -3, 3 };
                        p.doorX = doors[hr.Next(w >= 12 ? 4 : 2)];
                        if ((half + p.doorX - 1) % 2 != 0) p.doorX += 1;   // keep the wall segments on the 2 m tile grid
                        plans.Add(p);
                        cursor = b + dir * gap;
                    }
                }
            }
            bool Square(float lo, float hi, float half) => hi > -half && lo < half;
            bool Chapel(float lo, float hi) => hi > SaltreachMap.Chapel.x - 22f && lo < SaltreachMap.Chapel.x + 22f;
            Row("A", 32f, -146f, 90f, (lo, hi) => Square(lo, hi, 25f) || (hi > -64f && lo < -52f));    // leave the alley by the fisherman's hut
            Row("B", 13f, -146f, 146f, (lo, hi) => Square(lo, hi, 26f));
            Row("C", -7f, -146f, 146f, (lo, hi) => Square(lo, hi, 26f) || Chapel(lo, hi));
            Row("D", -27f, -146f, 146f, (lo, hi) => Square(lo, hi, 7f) || Chapel(lo, hi));
            // the warehouses on the east quay and the hut by the west pier
            plans.Add(new HousePlan { name = "Warehouse 1", kind = "warehouse", label = Label("warehouse"), c = new Vector3(104f, 0f, 33f), yaw = 180f, w = 18, d = 12, doorX = -1, seed = 91 });
            plans.Add(new HousePlan { name = "Warehouse 2", kind = "warehouse", label = Label("warehouse"), c = new Vector3(128f, 0f, 33f), yaw = 180f, w = 18, d = 12, doorX = 1, seed = 92 });
            plans.Add(new HousePlan { name = "Fisherman's Hut", kind = "hut", label = Label("hut"), c = new Vector3(-58f, 0f, 44.5f), yaw = 90f, w = 6, d = 6, doorX = 0, seed = 93 });

            // level the ground under every house, dig out the cellars
            foreach (var p in plans)
            {
                float y = Mathf.Max(p.c.y, BaseHeight(p.c.x, p.c.z));
                // the floor sits on the highest corner so the slope never pokes through it
                foreach (var corner in new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) })
                {
                    Vector3 l = new Vector3(corner.x * p.w / 2f, 0f, corner.z * p.d / 2f);
                    Vector3 wp = p.c + Quaternion.Euler(0f, p.yaw, 0f) * l;
                    y = Mathf.Max(y, BaseHeight(wp.x, wp.z));
                }
                p.c.y = p.kind == "hut" ? 0.16f : p.kind == "warehouse" ? 0f : Mathf.Round(y * 10f) / 10f + 0.05f;
                flats.Add(new Flat { c = p.c, yaw = p.yaw, hw = p.w / 2f + 1.2f, hd = p.d / 2f + 1.6f, y = p.c.y - 0.06f, margin = 3.5f });
                if (p.cellar)
                {
                    var r = CellarRect(p);
                    Vector3 cc = p.c + Quaternion.Euler(0f, p.yaw, 0f) * new Vector3(r.center.x, 0f, r.center.y);
                    pits.Add(new Flat { c = cc, yaw = p.yaw, hw = r.width / 2f + 0.45f, hd = r.height / 2f + 0.45f, y = p.c.y - CellarDepth - 0.2f, margin = 0.6f });
                }
            }
        }

        /// <summary>The ground before any levelling (the analytic shape).</summary>
        static float BaseHeight(float x, float z) { suppressFlats = true; float h = HeightAt(x, z); suppressFlats = false; return h; }
        static bool suppressFlats;

        // ====================================================================== house geometry

        /// <summary>Interior half-extents.</summary>
        static float IW(HousePlan p) => p.w / 2f - Th;
        static float ID(HousePlan p) => p.d / 2f - Th;
        /// <summary>The stairs climb along the wall on this side (+1 east / -1 west, local).</summary>
        static int StairSide(HousePlan p) => p.doorX > 0 ? -1 : 1;
        static float StairX(HousePlan p) => StairSide(p) * (IW(p) - StairW / 2f - 0.02f);
        static float StairZ0(HousePlan p) => -ID(p) + 1.5f;
        const float StairRun = 4.4f, StairW = 1.7f;   // wide enough that the walkable strip survives the agent radius
        /// <summary>Where the ground floor is split into front and back rooms (local z).</summary>
        static float SplitZ(HousePlan p) => -ID(p) + (2f * ID(p)) * 0.5f;

        /// <summary>Cellar under the back room, on the side away from the stairs (local x/z rect).</summary>
        static Rect CellarRect(HousePlan p)
        {
            // under the side away from the stairs, front room and back room both (the hatch is in the back room)
            int side = -StairSide(p);
            float outer = IW(p) - 1.2f, inner = 0.3f;
            float back = ID(p) - 1.2f, front = -ID(p) + 1.2f;
            float x0 = side > 0 ? inner : -outer, x1 = side > 0 ? outer : -inner;
            return Rect.MinMaxRect(x0, front, x1, back);
        }

        class Built
        {
            public HousePlan p;
            public Transform t, furn;
            public BuildingInterior bi;
            public HouseLevels lv;
            public readonly List<Renderer> roof = new List<Renderer>(), upper = new List<Renderer>(), ground = new List<Renderer>(), cellar = new List<Renderer>();
            public readonly List<Renderer> parts = new List<Renderer>(); public readonly List<Vector3> partN = new List<Vector3>(); public readonly List<int> partL = new List<int>();
            public readonly List<Rect> reservedG = new List<Rect>(), reservedU = new List<Rect>(), reservedC = new List<Rect>();
            public readonly List<RoomSpec> rooms = new List<RoomSpec>();
            /// <summary>Stair click boxes and the floors they take clicks on (23 = ground or upper, 12 = cellar or ground).</summary>
            public readonly List<Collider> stairPicks = new List<Collider>(); public readonly List<int> stairPickLevels = new List<int>();
        }

        public class RoomSpec { public string role; public Rect r; public int level; public float y; }

        static Built BuildHouse(Transform parent, HousePlan p)
        {
            var b = new Built { p = p };
            var t = new GameObject(p.name).transform;
            t.SetParent(parent, false);
            t.position = p.c; t.rotation = Quaternion.Euler(0f, p.yaw, 0f);
            b.t = t;
            var rng = new System.Random(p.seed);
            Material wallM = p.kind == "hut" ? mPlanks : p.kind == "warehouse" ? mStone : rng.NextDouble() < 0.5 ? mPlaster : mPlasterDark;
            Material roofM = rng.NextDouble() < 0.5 ? mRoof : mRoofDark;
            float H = p.kind == "warehouse" ? 6f : p.kind == "hut" ? 3.4f : p.wallH;
            float iw = IW(p), id = ID(p);

            Transform shell = new GameObject("Shell").transform; shell.SetParent(t, false);
            var walls = new List<Renderer>(); var normals = new List<Vector3>();
            GameObject L(string n, Vector3 pos, Vector3 sz, Material m, int layer, Transform par = null)
            {
                var g = Box(n, par ?? shell, t.TransformPoint(pos), sz, m, layer, p.yaw);
                return g;
            }
            void Wall(string n, Vector3 pos, Vector3 sz, Vector3 normal) { var g = L(n, pos, sz, wallM, wallLayer); walls.Add(g.GetComponent<Renderer>()); normals.Add(normal); }

            // ---- outer walls, the door gap on the front (-z)
            const float gap = 2f, doorH = 2.6f;
            Wall("Wall Back", new Vector3(0f, H / 2f, p.d / 2f - Th / 2f), new Vector3(p.w, H, Th), Vector3.forward);
            Wall("Wall Left", new Vector3(-p.w / 2f + Th / 2f, H / 2f, 0f), new Vector3(Th, H, p.d - 2f * Th), Vector3.left);
            Wall("Wall Right", new Vector3(p.w / 2f - Th / 2f, H / 2f, 0f), new Vector3(Th, H, p.d - 2f * Th), Vector3.right);
            float dl = p.doorX - gap / 2f + p.w / 2f, dr = p.w / 2f - (p.doorX + gap / 2f);
            if (dl > 0.01f) Wall("Wall Front L", new Vector3(-p.w / 2f + dl / 2f, H / 2f, -p.d / 2f + Th / 2f), new Vector3(dl, H, Th), Vector3.back);
            if (dr > 0.01f) Wall("Wall Front R", new Vector3(p.w / 2f - dr / 2f, H / 2f, -p.d / 2f + Th / 2f), new Vector3(dr, H, Th), Vector3.back);
            Wall("Lintel", new Vector3(p.doorX, doorH + (H - doorH) / 2f, -p.d / 2f + Th / 2f), new Vector3(gap, H - doorH, Th), Vector3.back);
            // a stone skirt down into the ground (hollow: the cellar is under it), the doorstep
            foreach (var sk in new[] { new Vector4(0f, -p.d / 2f, p.w + 0.3f, 0.35f), new Vector4(0f, p.d / 2f, p.w + 0.3f, 0.35f), new Vector4(-p.w / 2f, 0f, 0.35f, p.d), new Vector4(p.w / 2f, 0f, 0.35f, p.d) })
                L("Skirt", new Vector3(sk.x, -1.2f, sk.y), new Vector3(sk.z, 2.4f, sk.w), mStone, 0).GetComponent<Collider>().enabled = false;
            L("Doorstep", new Vector3(p.doorX, -0.12f, -p.d / 2f - 0.7f), new Vector3(gap + 0.8f, 0.3f, 1.4f), mStone, groundLayer);
            L("Threshold", new Vector3(p.doorX, -0.06f, -p.d / 2f + Th / 2f), new Vector3(gap, 0.14f, Th + 0.1f), mStone, groundLayer);   // no gap under the doorway

            // ---- the ground floor (with the hatch hole when there's a cellar)
            Rect hatch = Rect.zero;
            if (p.cellar)
            {
                var cr = CellarRect(p);
                float hx = -StairSide(p) > 0 ? cr.xMax - 0.85f : cr.xMin + 0.85f;
                hatch = new Rect(hx - 0.8f, Mathf.Max(SplitZ(p) + 0.45f, cr.yMax - 3.7f), 1.6f, 3.5f);
            }
            foreach (var piece in FloorPieces(new Rect(-iw, -id, iw * 2f, id * 2f), hatch))
                b.ground.Add(L("Floor", new Vector3(piece.center.x, -0.05f, piece.center.y), new Vector3(piece.width + 0.02f, 0.12f, piece.height + 0.02f), mPlanks, groundLayer).GetComponent<Renderer>());

            // ---- inner walls
            float zs = SplitZ(p);
            if (p.kind != "warehouse" && p.kind != "hut" && p.kind != "school" && p.d >= 10)
            {
                float x0 = -iw, x1 = iw;
                if (p.upper) { if (StairSide(p) > 0) x1 = StairX(p) - StairW / 2f - 0.1f; else x0 = StairX(p) + StairW / 2f + 0.1f; }
                float doorAt = Mathf.Clamp(-p.doorX * 0.5f, x0 + 1.2f, x1 - 1.2f);
                Partition(b, t, "Inner Wall", x0, x1, zs, 0f, GroundH, doorAt, 2, wallM);
                b.rooms.Add(new RoomSpec { role = "front", r = new Rect(-iw, -id, iw * 2f, zs - (-id)), level = 2, y = 0f });
                b.rooms.Add(new RoomSpec { role = "back", r = Rect.MinMaxRect(x0, zs, x1, id), level = 2, y = 0f });
                b.reservedG.Add(new Rect(doorAt - 0.9f, zs - 1f, 1.8f, 2f));
                // an L-shaped walkway from the front door to the inner doorway, so no counter or table closes it off
                b.reservedG.Add(Rect.MinMaxRect(doorAt - 0.8f, -id, doorAt + 0.8f, zs));
                b.reservedG.Add(Rect.MinMaxRect(Mathf.Min(doorAt, p.doorX) - 0.8f, -id, Mathf.Max(doorAt, p.doorX) + 0.8f, -id + 1.6f));
            }
            else b.rooms.Add(new RoomSpec { role = "hall", r = new Rect(-iw, -id, iw * 2f, id * 2f), level = 2, y = 0f });
            b.reservedG.Add(new Rect(p.doorX - 1.1f, -id, 2.2f, 1.8f));   // keep the door clear

            // ---- upstairs: staircase, the upper floor with the stairwell, bedrooms
            if (p.upper)
            {
                float sx = StairX(p), z0 = StairZ0(p), ztop = z0 + StairRun;
                Stairs(b, t, new Vector3(sx, 0f, z0), StairRun, GroundH, StairW, 0f, false);
                b.reservedG.Add(new Rect(sx - StairW / 2f - 0.1f, z0 - 1.2f, StairW + 0.2f, StairRun + 1.2f));
                // the way to the foot of the stairs from the room: a clear strip beside and in front of them
                float roomSide = -StairSide(p);
                b.reservedG.Add(Rect.MinMaxRect(Mathf.Min(sx, sx + roomSide * (StairW / 2f + 1.9f)), -id, Mathf.Max(sx, sx + roomSide * (StairW / 2f + 1.9f)), z0 + 0.6f));
                var well = new Rect(sx - StairW / 2f - 0.05f, z0 - 0.2f, StairW + 0.1f, StairRun + 0.2f);
                foreach (var piece in FloorPieces(new Rect(-iw, -id, iw * 2f, id * 2f), well))
                    b.upper.Add(L("Upper Floor", new Vector3(piece.center.x, GroundH - 0.1f, piece.center.y), new Vector3(piece.width + 0.02f, 0.2f, piece.height + 0.02f), mPlanks, groundLayer).GetComponent<Renderer>());
                // a rail along the stairwell on the room side
                float railX = sx - StairSide(p) * (StairW / 2f + 0.05f);
                b.upper.Add(L("Stair Rail", new Vector3(railX, GroundH + 0.5f, (well.yMin + well.yMax) / 2f), new Vector3(0.08f, 1f, well.height), mWood, wallLayer).GetComponent<Renderer>());
                b.upper.Add(L("Stair Rail End", new Vector3(sx, GroundH + 0.5f, well.yMin), new Vector3(StairW + 0.1f, 1f, 0.08f), mWood, wallLayer).GetComponent<Renderer>());
                b.reservedU.Add(new Rect(well.xMin - 0.2f, well.yMin - 0.3f, well.width + 0.4f, well.height + 1.6f));   // the well and the landing at its top
                b.reservedU.Add(Rect.MinMaxRect(-iw, ztop - 0.3f, iw, ztop + 1.5f));   // a clear landing right across the house at the top of the stairs
                // bedrooms: a wall across (two doors when wide), the landing at the front
                float ux0 = -iw, ux1 = iw;
                if (StairSide(p) > 0) ux1 = sx - StairW / 2f - 0.1f; else ux0 = sx + StairW / 2f + 0.1f;
                float uz = ztop + 1.5f;   // the bedrooms start past a clear landing
                if (p.w >= 12 && id - uz >= 2.4f)
                {
                    float mid = (ux0 + ux1) / 2f;
                    Partition(b, t, "Upper Wall", ux0, ux1, uz, GroundH, UpperH, float.NaN, 3, wallM, new[] { (ux0 + mid) / 2f, (mid + ux1) / 2f });
                    PartitionAlongZ(b, t, "Upper Wall Mid", mid, uz, id, GroundH, UpperH, 3, wallM);
                    b.rooms.Add(new RoomSpec { role = "upper_a", r = Rect.MinMaxRect(ux0, uz, mid, id), level = 3, y = GroundH });
                    b.rooms.Add(new RoomSpec { role = "upper_b", r = Rect.MinMaxRect(mid, uz, ux1, id), level = 3, y = GroundH });
                    b.rooms.Add(new RoomSpec { role = "landing", r = Rect.MinMaxRect(-iw, -id, iw, uz), level = 3, y = GroundH });
                    b.reservedU.Add(Rect.MinMaxRect((ux0 + mid) / 2f - 0.8f, uz - 1f, (ux0 + mid) / 2f + 0.8f, id));   // a door and an aisle to the back wall
                    b.reservedU.Add(Rect.MinMaxRect((mid + ux1) / 2f - 0.8f, uz - 1f, (mid + ux1) / 2f + 0.8f, id));
                }
                else
                {
                    b.rooms.Add(new RoomSpec { role = "upper_a", r = new Rect(-iw, -id, iw * 2f, id * 2f), level = 3, y = GroundH });
                }
            }

            // ---- the cellar: stone steps down through the hatch, a stone room under the back
            if (p.cellar)
            {
                var cr = CellarRect(p);
                float cy = -CellarDepth;
                b.cellar.Add(L("Cellar Floor", new Vector3(cr.center.x, cy - 0.1f, cr.center.y), new Vector3(cr.width, 0.2f, cr.height), mCellar, groundLayer).GetComponent<Renderer>());
                foreach (var e in new[] { new Vector4(cr.center.x, cr.yMin - 0.15f, cr.width + 0.6f, 0.3f), new Vector4(cr.center.x, cr.yMax + 0.15f, cr.width + 0.6f, 0.3f), new Vector4(cr.xMin - 0.15f, cr.center.y, 0.3f, cr.height), new Vector4(cr.xMax + 0.15f, cr.center.y, 0.3f, cr.height) })
                {
                    var g = L("Cellar Wall", new Vector3(e.x, cy + CellarDepth / 2f - 0.05f, e.y), new Vector3(e.z, CellarDepth + 0.1f, e.w), mStone, wallLayer);
                    b.cellar.Add(g.GetComponent<Renderer>());
                }
                Stairs(b, t, new Vector3(hatch.center.x, 0f, hatch.yMax - 0.05f), 3.3f, -CellarDepth, 1.5f, 180f, true);
                b.reservedG.Add(new Rect(hatch.xMin - 0.3f, hatch.yMin - 0.3f, hatch.width + 0.6f, hatch.height + 1.6f));   // and the way in at its back end
                b.reservedG.Add(Rect.MinMaxRect(hatch.xMin - 2f, hatch.yMax - 0.4f, hatch.xMax + 2f, id));                  // reached from the room
                b.reservedC.Add(new Rect(hatch.xMin - 0.2f, hatch.yMin - 1.5f, hatch.width + 0.4f, hatch.height + 1.6f));   // the steps and the way off them
                b.rooms.Add(new RoomSpec { role = "cellar", r = cr, level = 1, y = cy });
                // the trapdoor, propped open
                var lid = L("Hatch Lid", new Vector3(hatch.center.x + (-StairSide(p) > 0 ? -0.9f : 0.9f), 0.55f, hatch.yMin + 0.9f), new Vector3(0.06f, 1.1f, 1.5f), mWood, 0);
                lid.GetComponent<Collider>().enabled = false;
                b.ground.Add(lid.GetComponent<Renderer>());
            }

            // ---- roof (gable), ceiling for single storeys
            float span = Mathf.Min(p.w, p.d) + 0.8f, len = Mathf.Max(p.w, p.d) + 0.6f;
            var roofRoot = new GameObject("Roof").transform;
            roofRoot.SetParent(t, false);
            roofRoot.localPosition = new Vector3(0f, H, 0f);
            roofRoot.localRotation = Quaternion.Euler(0f, p.w >= p.d ? 90f : 0f, 0f);
            roofRoot.localScale = new Vector3(1f, 0.55f, 1f);
            float s = span / Mathf.Sqrt(2f);
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof"; Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.transform.SetParent(roofRoot, false);
            roof.transform.localScale = new Vector3(s, s, len); roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            roof.GetComponent<Renderer>().sharedMaterial = roofM;
            b.roof.Add(roof.GetComponent<Renderer>());
            b.roof.Add(L("Ceiling", new Vector3(0f, H - 0.05f, 0f), new Vector3(p.w, 0.1f, p.d), wallM, 0).GetComponent<Renderer>());
            foreach (var r in b.roof) if (r.GetComponent<Collider>() != null) r.GetComponent<Collider>().enabled = false;

            // ---- components
            var bi = t.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(p.w - 2f * Th, H, p.d - 2f * Th);
            bi.below = p.cellar ? CellarDepth + 0.6f : 1f;
            bi.roof = new Renderer[0];
            bi.walls = walls.ToArray();
            bi.wallNormals = normals.ToArray();
            bi.hideWhenInside = new GameObject[0];
            b.bi = bi;
            TownDresser.DressShell(bi, new System.Random(p.seed));
            var facade = t.Find("Facade");
            if (facade != null) foreach (var r in facade.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Weathered(r.sharedMaterials);
            // the chimney DressShell added is roof too
            foreach (var r in bi.roof) if (r != null && !b.roof.Contains(r)) b.roof.Add(r);
            bi.roof = new Renderer[0];

            b.furn = new GameObject("Furniture").transform; b.furn.SetParent(t, false);
            Furnish(b, rng);

            var lv = t.gameObject.AddComponent<HouseLevels>();
            lv.upperFloorY = p.upper ? GroundH : 0f;
            lv.cellarFloorY = p.cellar ? -CellarDepth : 0f;
            lv.roof = b.roof.ToArray(); lv.upper = b.upper.ToArray(); lv.ground = b.ground.ToArray(); lv.cellar = b.cellar.ToArray();
            lv.partitions = b.parts.ToArray(); lv.partitionNormals = b.partN.ToArray(); lv.partitionLevels = b.partL.ToArray();
            lv.contents = b.furn.GetComponentsInChildren<Renderer>(true);
            var picks = new List<Collider>(); var pickL = new List<int>();
            foreach (var st in b.furn.GetComponentsInChildren<SaltStash>(true))
            {
                if (!st.TryGetComponent<Collider>(out var pc)) continue;
                float ly = t.InverseTransformPoint(st.transform.position).y;
                picks.Add(pc); pickL.Add(ly < -1.2f ? 1 : p.upper && ly > GroundH - 0.6f ? 3 : 2);
            }
            picks.AddRange(b.stairPicks); pickL.AddRange(b.stairPickLevels);
            lv.picks = picks.ToArray(); lv.pickLevels = pickL.ToArray();
            b.lv = lv;
            t.gameObject.isStatic = true;
            return b;
        }

        /// <summary>A rectangle minus a hole, as up to four rectangles.</summary>
        static List<Rect> FloorPieces(Rect full, Rect hole)
        {
            var l = new List<Rect>();
            if (hole.width <= 0f || hole.height <= 0f) { l.Add(full); return l; }
            hole = Rect.MinMaxRect(Mathf.Max(full.xMin, hole.xMin), Mathf.Max(full.yMin, hole.yMin), Mathf.Min(full.xMax, hole.xMax), Mathf.Min(full.yMax, hole.yMax));
            if (hole.yMin > full.yMin) l.Add(Rect.MinMaxRect(full.xMin, full.yMin, full.xMax, hole.yMin));
            if (hole.yMax < full.yMax) l.Add(Rect.MinMaxRect(full.xMin, hole.yMax, full.xMax, full.yMax));
            if (hole.xMin > full.xMin) l.Add(Rect.MinMaxRect(full.xMin, hole.yMin, hole.xMin, hole.yMax));
            if (hole.xMax < full.xMax) l.Add(Rect.MinMaxRect(hole.xMax, hole.yMin, full.xMax, hole.yMax));
            return l;
        }

        /// <summary>An inner wall across the house (along x) at z, with doorways at the given x positions.</summary>
        static void Partition(Built b, Transform t, string name, float x0, float x1, float z, float y0, float h, float doorAt, int level, Material m, float[] doors = null)
        {
            var gaps = new List<float>();
            if (doors != null) gaps.AddRange(doors); else if (!float.IsNaN(doorAt)) gaps.Add(doorAt);
            gaps.Sort();
            const float dw = 1.4f, dh = 2.4f, th = 0.18f;
            float cur = x0;
            void Seg(float a, float c)
            {
                if (c - a < 0.05f) return;
                var g = Box(name, b.t.Find("Shell"), t.TransformPoint(new Vector3((a + c) / 2f, y0 + h / 2f, z)), new Vector3(c - a, h, th), m, wallLayer, b.p.yaw);
                b.parts.Add(g.GetComponent<Renderer>()); b.partN.Add(Vector3.forward); b.partL.Add(level);
            }
            foreach (float gx in gaps)
            {
                Seg(cur, gx - dw / 2f);
                var top = Box(name + " Lintel", b.t.Find("Shell"), t.TransformPoint(new Vector3(gx, y0 + dh + (h - dh) / 2f, z)), new Vector3(dw, h - dh, th), m, wallLayer, b.p.yaw);
                b.parts.Add(top.GetComponent<Renderer>()); b.partN.Add(Vector3.forward); b.partL.Add(level);
                cur = gx + dw / 2f;
            }
            Seg(cur, x1);
        }

        /// <summary>An inner wall along z (between two back rooms).</summary>
        static void PartitionAlongZ(Built b, Transform t, string name, float x, float z0, float z1, float y0, float h, int level, Material m)
        {
            var g = Box(name, b.t.Find("Shell"), t.TransformPoint(new Vector3(x, y0 + h / 2f, (z0 + z1) / 2f)), new Vector3(0.18f, h, z1 - z0), m, wallLayer, b.p.yaw);
            b.parts.Add(g.GetComponent<Renderer>()); b.partN.Add(Vector3.right); b.partL.Add(level);
        }

        /// <summary>
        /// A straight staircase from a bottom-front point, climbing toward +z (local) by <paramref name="rise"/>
        /// (negative = down into a cellar). A walkable ramp collider under visible steps.
        /// </summary>
        static void Stairs(Built b, Transform t, Vector3 start, float run, float rise, float width, float dirYaw, bool cellar)
        {
            // dirYaw 0: the run goes toward local +z; 180: toward -z
            var q = Quaternion.Euler(0f, dirYaw, 0f);
            System.Func<float, float, float, Vector3> LP = (x, y, z) => t.TransformPoint(start + q * new Vector3(x, y, z));
            float yaw = b.p.yaw + dirYaw;
            float pitch = -Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            string file = cellar ? "Furniture/SR_CellarStairs" : "Furniture/SR_Stairs";
            var parentG = cellar ? b.cellar : b.ground;
            var holder = new GameObject(cellar ? "Cellar Stairs" : "Stairs").transform; holder.SetParent(b.t, false);
            holder.localPosition = start;
            var m = AssetDatabase.LoadAssetAtPath<GameObject>(Art + file + ".fbx") != null ? Model(file, holder, t.TransformPoint(start), yaw + 180f, false, 1f) : null;
            if (m != null)
                foreach (var r in m.GetComponentsInChildren<Renderer>()) parentG.Add(r);
            else
            {
                int steps = Mathf.Max(6, Mathf.RoundToInt(Mathf.Abs(rise) / 0.23f));
                float sr = run / steps, sh = rise / steps;
                for (int i = 0; i < steps; i++)
                {
                    float topY = (i + 1) * sh;
                    var st = cellar
                        ? Box("Step", holder, LP(0f, topY - 0.1f, (i + 0.5f) * sr), new Vector3(width, 0.2f, sr + 0.02f), mStone, 0, yaw, false)
                        : Box("Step", holder, LP(0f, topY / 2f, (i + 0.5f) * sr), new Vector3(width, topY, sr + 0.02f), mPlanks, 0, yaw, false);
                    parentG.Add(st.GetComponent<Renderer>());
                }
                if (!cellar)
                {
                    // the handrail on the room side
                    float hx = -StairSide(b.p) * (width / 2f) * (dirYaw == 0f ? 1f : -1f);
                    var rail = Box("Handrail", holder, LP(hx, rise / 2f + 0.9f, run / 2f), new Vector3(0.06f, 0.06f, Mathf.Sqrt(run * run + rise * rise)), mWood, 0, yaw, false);
                    rail.transform.rotation = t.rotation * q * Quaternion.Euler(pitch, 0f, 0f);
                    parentG.Add(rail.GetComponent<Renderer>());
                    for (int i = 0; i <= 3; i++)
                    {
                        float f = i / 3f;
                        var post = Box("Baluster", holder, LP(hx, rise * f + 0.45f, run * f), new Vector3(0.06f, 0.9f, 0.06f), mWood, 0, yaw, false);
                        parentG.Add(post.GetComponent<Renderer>());
                    }
                }
            }
            // the ramp the hero walks on
            float slope = Mathf.Sqrt(run * run + rise * rise);
            var ramp = Box("Stair Ramp", holder, LP(0f, rise / 2f, run / 2f), new Vector3(width, 0.1f, slope + 0.2f), null, groundLayer, yaw);
            ramp.transform.rotation = t.rotation * q * Quaternion.Euler(pitch, 0f, 0f);
            ramp.GetComponent<Renderer>().enabled = false;
            // click the stairs to use them: from below you go up, from above you come down
            {
                var click = new GameObject(cellar ? "Cellar Stairs (click)" : "Stairs (click)");
                click.transform.SetParent(holder, false);
                click.transform.position = LP(0f, rise / 2f, run / 2f);
                click.transform.rotation = t.rotation * q;
                click.layer = interactLayer;
                var bc = click.AddComponent<BoxCollider>(); bc.size = new Vector3(width, Mathf.Abs(rise) + 0.4f, run);
                var sw = click.AddComponent<StairWay>();
                Vector3 a = LP(0f, 0f, -0.7f), z = LP(0f, rise, run + 0.9f);
                sw.bottom = a.y < z.y ? a : z; sw.top = a.y < z.y ? z : a;
                b.stairPicks.Add(bc); b.stairPickLevels.Add(cellar ? 12 : 23);
            }
            if (!cellar)
            {
                // the space under the stairs is a closet (nobody walks under a low ceiling)
                var under = Box("Under Stairs", holder, LP(0f, rise * 0.22f, run * 0.75f), new Vector3(width - 0.02f, rise * 0.44f, run * 0.5f - 0.05f), mPlanks, wallLayer, yaw);
                parentG.Add(under.GetComponent<Renderer>());
            }
        }
    }
}
