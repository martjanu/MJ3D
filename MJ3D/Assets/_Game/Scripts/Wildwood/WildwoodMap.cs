using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Chapter VII's ground since the rebuild of 2026-11-10 (Docs/Ashvale/ashvale-chapter7-rebuild-plan.md): the four
    /// forest regions are 700 m squares of real hills. This is the one place that knows their shape: sizes, each
    /// region's height at a spot, its waters and clefts, its paths and its places. The builder lays the terrain from it,
    /// Nyx's map draws from it, the cutscenes and the tasks find their places in it. All points are local to a region
    /// (x east, z north, the region's middle at 0, 0); plain numbers, no scene needed (tests).
    /// </summary>
    public static class WildwoodMap
    {
        /// <summary>Half the playable square, half the terrain under it (the rest is forest only the camera sees), the
        /// distance between regions' middles, and the terrain's height range.</summary>
        public const float Half = 350f, TerrainHalf = 560f, Spacing = 2400f, MaxHeight = 140f;
        /// <summary>Which layout a save was made in (<see cref="WildwoodStory.LayoutKey"/>): 2 = these hills. A save from the
        /// old flat 240 m regions starts its region again.</summary>
        public const int Layout = 2;

        public static Vector3 Origin(int region) => new Vector3((region - 1) * Spacing, 0f, 0f);

        /// <summary>A river or a cleft: a line of points (x, z), cut into the ground.</summary>
        public class Channel
        {
            public string name;
            public Vector2[] line;
            /// <summary>Its width at the top, how deep its bed lies below the water (or below the ground beside it for a
            /// dry cleft), and how wide its banks slope.</summary>
            public float width, depth, bank;
            /// <summary>How far each side the land comes down to the water (a river's valley).</summary>
            public float valley = 55f;
            /// <summary>The water's height; a dry cleft has none (NaN).</summary>
            public float water = float.NaN;
            /// <summary>Too deep or too sheer to cross on foot (the builder shuts it out of the NavMesh), but for its fords.</summary>
            public bool barrier;
            /// <summary>Shallow crossings: x, z, and how far along the channel each reaches (m, each way).</summary>
            public Vector3[] fords = new Vector3[0];
            public bool Wet => !float.IsNaN(water);

            public float Distance(float x, float z, out float along)
            {
                float best = float.MaxValue; along = 0f; float run = 0f;
                for (int i = 0; i + 1 < line.Length; i++)
                {
                    Vector2 a = line[i], b = line[i + 1], ab = b - a;
                    float len = ab.magnitude;
                    float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / Mathf.Max(0.0001f, len * len));
                    float d = (new Vector2(x, z) - (a + ab * t)).magnitude;
                    if (d < best) { best = d; along = run + len * t; }
                    run += len;
                }
                return best;
            }

            /// <summary>The channel's z at an x (for a channel that runs east to west: which bank a spot is on).</summary>
            public float ZAt(float x)
            {
                for (int i = 0; i + 1 < line.Length; i++)
                    if (x >= line[i].x && x <= line[i + 1].x) return Mathf.Lerp(line[i].y, line[i + 1].y, (x - line[i].x) / Mathf.Max(0.0001f, line[i + 1].x - line[i].x));
                return x < line[0].x ? line[0].y : line[line.Length - 1].y;
            }

            public bool AtFord(float x, float z)
            {
                foreach (var f in fords) if (new Vector2(x - f.x, z - f.y).magnitude < f.z) return true;
                return false;
            }
        }

        /// <summary>Standing water: a pool or a mere (round, knee-deep), with a dry island in its middle if it has one.</summary>
        public class Pond
        {
            public Vector2 at;
            public float radius, island, water, depth = 0.6f;
            /// <summary>A spring on the hills (sweet water to drink and fill a skin at), not a fen pool.</summary>
            public bool spring;
            public bool Wet(float x, float z) { float d = (new Vector2(x, z) - at).magnitude; return d < radius && d > island; }
        }

        /// <summary>A ridge of rock nobody climbs: a line of points, its height and half its width; open where a gap is.</summary>
        public class Wall
        {
            public Vector2[] line;
            public float height = 16f, halfWidth = 7f;
            /// <summary>Ways through: x, z, radius.</summary>
            public Vector3[] gaps = new Vector3[0];
        }

        /// <summary>One region's ground.</summary>
        public class Shape
        {
            public int index;
            /// <summary>The ground's mean height, how much it rolls, how much it ridges away from the paths.</summary>
            public float baseY = 10f, roll = 10f, ridge = 5f;
            /// <summary>Flat country (the fen): no ridges, and the roll is slow.</summary>
            public bool flat;
            public Vector2 start, exit;
            /// <summary>Paths: each a line of points with its width in <see cref="pathWidths"/> (the first is the great
            /// road in region 1).</summary>
            public List<Vector2[]> paths = new List<Vector2[]>();
            public List<float> pathWidths = new List<float>();
            public List<Channel> channels = new List<Channel>();
            public List<Wall> walls = new List<Wall>();
            public List<Pond> ponds = new List<Pond>();
            /// <summary>Level ground for a camp, a hut, a clearing: x, z, radius.</summary>
            public List<Vector3> pads = new List<Vector3>();
            /// <summary>Notches in the rim where a way or a road goes on out of the region: x, z (on the edge), half width.</summary>
            public List<Vector3> passes = new List<Vector3>();

            float Seed => index * 37.7f;

            /// <summary>How far to the nearest path's middle, less half its width (below 0: on it).</summary>
            public float PathDistance(float x, float z)
            {
                float best = float.MaxValue;
                for (int p = 0; p < paths.Count; p++)
                {
                    var line = paths[p];
                    for (int i = 0; i + 1 < line.Length; i++)
                    {
                        Vector2 a = line[i], b = line[i + 1], ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                        float d = (new Vector2(x, z) - (a + ab * t)).magnitude - pathWidths[p] * 0.5f;
                        if (d < best) best = d;
                    }
                }
                return best;
            }

            /// <summary>The ground before anything is cut into it or levelled: the rolling hills and the rim.</summary>
            float Hills(float x, float z)
            {
                float s = Seed;
                float slow = Mathf.PerlinNoise(x * 0.0045f + s, z * 0.0045f + s * 0.6f) - 0.5f;
                float mid = Mathf.PerlinNoise(x * 0.013f + s * 1.7f, z * 0.013f + 4.1f) - 0.5f;
                float y = baseY + slow * 2f * roll + mid * roll * (flat ? 0.15f : 0.55f);
                if (!flat && ridge > 0f)
                {
                    float off = Mathf.Clamp01(PathDistance(x, z) / 14f);   // the paths keep to easy ground
                    float r = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.011f + s * 2.3f, z * 0.011f + s) * 2f - 1f);
                    y += r * r * ridge * off;
                }
                y += (Mathf.PerlinNoise(x * 0.06f + 9.2f, z * 0.06f + s) - 0.5f) * (flat ? 0.35f : 1.1f);
                return y;
            }

            float Rim(float x, float z)
            {
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (edge < Half - 20f) return 0f;
                float open = 1f;
                foreach (var p in passes)
                {
                    // a pass runs straight out through the rim from its notch
                    float across = Mathf.Abs(p.x) >= Half - 1f ? Mathf.Abs(z - p.y) : Mathf.Abs(x - p.x);
                    bool side = Mathf.Abs(p.x) >= Half - 1f ? Mathf.Sign(x) == Mathf.Sign(p.x) && Mathf.Abs(x) >= Mathf.Abs(z) : Mathf.Sign(z) == Mathf.Sign(p.y) && Mathf.Abs(z) >= Mathf.Abs(x);
                    if (side) open = Mathf.Min(open, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.z, p.z + 9f, across)));
                }
                float s = Seed;
                // the rim: a bank of rock that starts unevenly a little inside the square's edge, then hills rolling on
                float from = Half - 8f + (Mathf.PerlinNoise(x * 0.021f + s, z * 0.021f + 1.3f) - 0.5f) * 14f;
                float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, from + 26f, edge)) * (18f + 10f * Mathf.PerlinNoise(x * 0.017f + 3f, z * 0.017f + s));
                float beyond = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Half + 20f, TerrainHalf, edge)) * (10f + 34f * Mathf.PerlinNoise(x * 0.006f + s, z * 0.006f + 7f));
                return (rise + beyond) * open;
            }

            float WallsAt(float x, float z)
            {
                float add = 0f;
                foreach (var w in walls)
                {
                    float best = float.MaxValue;
                    for (int i = 0; i + 1 < w.line.Length; i++)
                    {
                        Vector2 a = w.line[i], b = w.line[i + 1], ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                        best = Mathf.Min(best, (new Vector2(x, z) - (a + ab * t)).magnitude);
                    }
                    if (best > w.halfWidth + 5f) continue;
                    float h = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(w.halfWidth, w.halfWidth + 5f, best))) * w.height;
                    foreach (var g in w.gaps) h *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(g.z, g.z + 5f, new Vector2(x - g.x, z - g.y).magnitude));
                    add = Mathf.Max(add, h);
                }
                return add;
            }

            /// <summary>The ground's height at a spot (local), with everything cut and levelled.</summary>
            public float HeightAt(float x, float z)
            {
                float y = Hills(x, z) + Rim(x, z);
                foreach (var p in pads)
                {
                    float d = new Vector2(x - p.x, z - p.y).magnitude;
                    float blend = Mathf.Max(12f, p.z);   // a big clearing eases back into the hills over a longer run
                    if (d > p.z + blend) continue;
                    y = Mathf.Lerp(Hills(p.x, p.y), y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.z, p.z + blend, d)));
                }
                y += WallsAt(x, z);
                foreach (var c in channels)
                {
                    float d = c.Distance(x, z, out _);
                    float half = c.width * 0.5f;
                    if (c.Wet)
                    {
                        // the land comes down to the water in a wide easy valley, then the bank, then the bed
                        float valley = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half + c.bank, half + c.bank + c.valley, d));
                        float shore = Mathf.Max(c.water + 0.5f, c.water + 0.9f + (y - baseY) * 0.2f);
                        y = Mathf.Lerp(y, shore, valley);
                        if (d < half + c.bank)
                        {
                            float bed = c.water - (c.AtFord(x, z) ? 0.35f : c.depth);
                            y = Mathf.Lerp(bed, y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half * 0.55f, half + c.bank, d)));
                        }
                    }
                    else if (d < half + c.bank)
                        y -= c.depth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half * 0.7f, half + c.bank, d)));
                }
                foreach (var p in ponds)
                {
                    float d = (new Vector2(x, z) - p.at).magnitude;
                    if (d > p.radius + 14f) continue;
                    y = Mathf.Lerp(p.water + 0.45f, y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.radius + 2f, p.radius + 14f, d)));   // a level shore
                    float wet = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.radius - 2.5f, p.radius + 1f, d));
                    if (p.island > 0f) wet *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.island - 1f, p.island + 3f, d));
                    y = Mathf.Lerp(y, p.water - p.depth, wet);
                    if (p.island > 0f && d < p.island) y = Mathf.Max(y, p.water + 0.5f + (1f - d / p.island) * 1.2f);
                }
                return Mathf.Max(0.5f, y);
            }

            /// <summary>How steep the ground is at a spot (degrees).</summary>
            public float Steepness(float x, float z)
            {
                float dx = HeightAt(x + 1f, z) - HeightAt(x - 1f, z), dz = HeightAt(x, z + 1f) - HeightAt(x, z - 1f);
                return Mathf.Atan(new Vector2(dx, dz).magnitude * 0.5f) * Mathf.Rad2Deg;
            }

            /// <summary>In a river's water (within its width).</summary>
            public Channel WaterAt(float x, float z)
            {
                foreach (var c in channels) if (c.Wet && c.Distance(x, z, out _) < c.width * 0.5f) return c;
                return null;
            }

            /// <summary>In a pool's or a mere's water.</summary>
            public Pond PondAt(float x, float z, float margin = 0f)
            {
                foreach (var p in ponds) { float d = (new Vector2(x, z) - p.at).magnitude; if (d < p.radius + margin && d > p.island - margin) return p; }
                return null;
            }

            /// <summary>In any channel, wet or dry, with a margin.</summary>
            public bool InChannel(float x, float z, float margin)
            {
                foreach (var c in channels) if (c.Distance(x, z, out _) < c.width * 0.5f + c.bank + margin) return true;
                return false;
            }

            public bool OnWall(float x, float z, float margin)
            {
                foreach (var w in walls)
                    for (int i = 0; i + 1 < w.line.Length; i++)
                    {
                        Vector2 a = w.line[i], b = w.line[i + 1], ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                        if ((new Vector2(x, z) - (a + ab * t)).magnitude < w.halfWidth + 5f + margin) return true;
                    }
                return false;
            }

            public Channel Find(string name) { foreach (var c in channels) if (c.name == name) return c; return null; }
            public void Path(float width, params Vector2[] line) { paths.Add(line); pathWidths.Add(width); }
            public void Pad(float x, float z, float r) => pads.Add(new Vector3(x, z, r));
        }

        static Shape[] shapes;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => shapes = null;

        /// <summary>The shape of region 1–4 (the hamlet, 5, is a cavern on a floor of its own: null).</summary>
        public static Shape Of(int region)
        {
            if (region < WildwoodStory.Road || region > WildwoodStory.OldForest) return null;
            if (shapes == null) shapes = new[] { Road(), Pines(), Fen(), OldWood() };
            return shapes[region - 1];
        }

        /// <summary>A region's shape made anew (the builder adds its places' level ground to its own copy).</summary>
        public static Shape Fresh(int region)
        {
            switch (region)
            {
                case WildwoodStory.Road: return Road();
                case WildwoodStory.Pines: return Pines();
                case WildwoodStory.Marsh: return Fen();
                case WildwoodStory.OldForest: return OldWood();
                default: return null;
            }
        }

        static Vector2 V(float x, float z) => new Vector2(x, z);

        // ----------------------------------------------------------------- 1: the river and the great road

        public const string Stream = "stream", Alder = "alder", Cleft = "cleft";
        /// <summary>Region 1's places: the ford where the deer cross, the raft's two banks, the bridge over the Cleft and
        /// the post at its south end, the hut with the rope.</summary>
        public static readonly Vector2 Ford = V(262f, -128f), RaftSouth = V(-205f, -186f), RaftNorth = V(-203f, -150f),
            Bridge = V(40f, 178f), BridgePost = V(38f, 158f), RopeHut = V(-262f, -238f), Crossroads = V(-62f, 70f);

        static Shape Road()
        {
            var s = new Shape { index = WildwoodStory.Road, baseY = 17f, roll = 8f, ridge = 4f, start = V(-40f, -308f), exit = V(60f, 338f) };
            // the stream they waded in the opening, along the south edge: shallow all the way
            s.channels.Add(new Channel { name = Stream, line = new[] { V(-560f, -331f), V(-150f, -327f), V(150f, -332f), V(560f, -328f) }, width = 7f, depth = 0.45f, bank = 3f, water = 13.2f, valley = 5f });
            // the Alder: deep and fast, but for the ford the deer use in the east
            s.channels.Add(new Channel
            {
                name = Alder, line = new[] { V(-560f, -150f), V(-380f, -160f), V(-250f, -170f), V(-60f, -135f), V(120f, -152f), V(262f, -128f), V(400f, -140f), V(560f, -130f) },
                width = 18f, depth = 2.8f, bank = 4f, water = 13.6f, barrier = true, fords = new[] { new Vector3(Ford.x, Ford.y, 15f) },
            });
            // the Cleft: a dry crack in the rock across the north; only the great road's bridge crosses it
            s.channels.Add(new Channel { name = Cleft, line = new[] { V(-560f, 195f), V(-330f, 186f), V(-200f, 170f), V(40f, 178f), V(260f, 166f), V(400f, 176f), V(560f, 188f) }, width = 6f, depth = 12f, bank = 2f, barrier = true, fords = new[] { new Vector3(Bridge.x, Bridge.y, 6f) } });
            // the great road: in from the west, north over the bridge, out to the east
            s.Path(6f, V(-350f, 22f), V(-200f, 40f), V(Crossroads.x, Crossroads.y), V(20f, 120f), V(BridgePost.x, BridgePost.y), V(Bridge.x, Bridge.y), V(46f, 200f), V(120f, 242f), V(350f, 270f));
            // the track from the crossroads down to the old ferry landing, and the trail north from the bridge
            s.Path(2.5f, V(Crossroads.x, Crossroads.y), V(-120f, -20f), V(-180f, -100f), V(RaftNorth.x, RaftNorth.y));
            s.Path(2.5f, V(46f, 200f), V(30f, 260f), V(60f, 338f));
            s.Path(2f, V(-40f, -308f), V(-90f, -270f), V(-180f, -230f), V(RopeHut.x + 8f, RopeHut.y));
            s.passes.Add(new Vector3(-Half, 22f, 9f)); s.passes.Add(new Vector3(Half, 270f, 9f));
            s.passes.Add(new Vector3(60f, Half, 7f)); s.passes.Add(new Vector3(-40f, -Half, 7f));
            s.Pad(s.start.x, s.start.y, 9f); s.Pad(RopeHut.x, RopeHut.y, 9f); s.Pad(BridgePost.x, BridgePost.y - 6f, 12f); s.Pad(Crossroads.x, Crossroads.y, 10f);
            s.Pad(RaftSouth.x, RaftSouth.y - 8f, 7f);
            return s;
        }

        // ----------------------------------------------------------------- 2: the pinewood

        public const string Splitrock = "splitrock";
        /// <summary>Region 2's places: the rope bridge over Splitrock, the camp with the planks and rope, the big camp
        /// before the barricade, the barricade in the gap between the ridges, the hives, the bear's den.</summary>
        public static readonly Vector2 RopeBridge = V(0f, -66f), PlankCamp = V(140f, -200f), BigCamp = V(4f, 150f), Barricade = V(0f, 202f),
            Hives = V(-232f, 62f), BearDen = V(250f, 40f);

        static Shape Pines()
        {
            var s = new Shape { index = WildwoodStory.Pines, baseY = 16f, roll = 13f, ridge = 8f, start = V(-20f, -318f), exit = V(0f, 338f) };
            s.channels.Add(new Channel { name = Splitrock, line = new[] { V(-560f, -58f), V(-330f, -70f), V(-150f, -86f), V(0f, -66f), V(180f, -82f), V(360f, -66f), V(560f, -60f) }, width = 8f, depth = 15f, bank = 2f, barrier = true, fords = new[] { new Vector3(RopeBridge.x, RopeBridge.y, 5f) } });
            // two ridges closing the valley to one gap: the woodcutters' barricade stands in it
            s.walls.Add(new Wall { line = new[] { V(-380f, 150f), V(-230f, 162f), V(-110f, 176f), V(-16f, 202f) }, height = 17f });
            s.walls.Add(new Wall { line = new[] { V(380f, 158f), V(240f, 166f), V(120f, 178f), V(16f, 202f) }, height = 17f });
            s.Path(2.5f, V(-20f, -318f), V(20f, -230f), V(-10f, -140f), V(RopeBridge.x, RopeBridge.y - 10f), V(RopeBridge.x, RopeBridge.y + 10f), V(-30f, 20f), V(BigCamp.x, BigCamp.y - 14f), V(Barricade.x, Barricade.y), V(0f, 260f), V(0f, 338f));
            s.Path(2f, V(20f, -230f), V(80f, -215f), V(PlankCamp.x - 8f, PlankCamp.y));
            s.Path(2f, V(-30f, 20f), V(-130f, 40f), V(Hives.x + 10f, Hives.y));
            s.passes.Add(new Vector3(0f, Half, 7f)); s.passes.Add(new Vector3(-20f, -Half, 7f));
            s.Pad(s.start.x, s.start.y, 9f); s.Pad(PlankCamp.x, PlankCamp.y, 12f); s.Pad(BigCamp.x, BigCamp.y, 16f); s.Pad(Hives.x, Hives.y, 12f); s.Pad(BearDen.x, BearDen.y, 9f);
            s.Pad(RopeBridge.x, RopeBridge.y - 12f, 7f); s.Pad(RopeBridge.x, RopeBridge.y + 12f, 7f); s.Pad(Barricade.x, Barricade.y, 9f);
            foreach (var at in PineSprings) Spring(s, at);
            return s;
        }

        // ----------------------------------------------------------------- 3: the fen

        public const string SnakeLake = "snakelake";
        /// <summary>Region 3's places: the eel-catcher's hut, the snake island in its mere, the night party's camp (the
        /// fen fire), and the bog's belt (from <see cref="BogSouth"/> to <see cref="BogNorth"/>) with the one safe path.</summary>
        public static readonly Vector2 EelHut = V(122f, -232f), SnakeIsland = V(-205f, -122f), FireCamp = V(0f, -144f);
        public const float BogSouth = -40f, BogNorth = 172f, MereRadius = 72f, IslandRadius = 20f, FenWater = 4.6f;
        public static readonly Vector2 FireBandMin = V(-60f, -150f), FireBandMax = V(60f, -74f);
        /// <summary>The fen fire burns this far to each side of the region's middle (m): right across.</summary>
        public const float FireHalfWidth = 300f;
        /// <summary>And this far north (local z): on past the band of real trees, to the bog's edge (it burns a bigger
        /// piece of the fen, and for longer: the user, 2026-11-14).</summary>
        public const float FireNorth = -50f;
        /// <summary>The fen's clean water (the user, 2026-11-14: "you can't drink from the bog: that region needs other,
        /// more sensible sources, some very small pond, a little spring"): three springs on firm ground, two south of
        /// the bog and one north of it. The fen's own pools and its mere can't be drunk from.</summary>
        public static readonly Vector2[] FenSprings = { V(80f, -290f), V(-110f, -205f), V(20f, 262f) };
        /// <summary>A region's springs (local x, z).</summary>
        public static Vector2[] Springs(int region)
            => region == WildwoodStory.Pines ? PineSprings : region == WildwoodStory.Marsh ? FenSprings : region == WildwoodStory.OldForest ? OldSprings : new Vector2[0];
        public static readonly Vector2[] SafePath = { V(10f, -40f), V(-60f, 6f), V(-150f, 40f), V(-112f, 100f), V(18f, 88f), V(92f, 130f), V(60f, 174f) };

        static Shape Fen()
        {
            var s = new Shape { index = WildwoodStory.Marsh, baseY = 5.3f, roll = 1.6f, ridge = 0f, flat = true, start = V(0f, -318f), exit = V(60f, 338f) };
            s.Path(2f, V(0f, -318f), V(40f, -270f), V(EelHut.x - 8f, EelHut.y));
            s.Path(2f, V(40f, -270f), V(10f, -200f), V(FireCamp.x, FireCamp.y), V(6f, -70f), V(SafePath[0].x, SafePath[0].y));
            s.Path(1.6f, SafePath);
            s.Path(2f, V(60f, 174f), V(70f, 250f), V(60f, 338f));
            s.passes.Add(new Vector3(60f, Half, 7f)); s.passes.Add(new Vector3(0f, -Half, 7f));
            s.Pad(s.start.x, s.start.y, 9f); s.Pad(EelHut.x, EelHut.y, 13f);   // (her house is 10 x 8 m inside since 2026-11-14)
            s.ponds.Add(new Pond { at = SnakeIsland, radius = MereRadius, island = IslandRadius, water = FenWater, depth = 0.7f });
            foreach (var at in FenSprings) Spring(s, at);   // (before the pools: they keep clear of them)
            // the fen's pools: scattered, wadeable (they break a trail); none on a path, in the fire's band or at the hut
            var rng = new System.Random(3300);
            for (int i = 0; i < 400 && s.ponds.Count < 27; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * (Half - 30f), z = (float)(rng.NextDouble() * 2 - 1) * (Half - 30f), r = 5f + (float)rng.NextDouble() * 6f;
                if (s.PathDistance(x, z) < r + 5f || (new Vector2(x, z) - EelHut).magnitude < r + 22f || (new Vector2(x, z) - s.start).magnitude < r + 20f) continue;
                if (x > FireBandMin.x - r - 4f && x < FireBandMax.x + r + 4f && z > FireBandMin.y - r - 4f && z < FireBandMax.y + r + 4f) continue;
                bool clash = false;
                foreach (var o in s.ponds) if ((o.at - new Vector2(x, z)).magnitude < o.radius + r + 16f) { clash = true; break; }
                if (clash) continue;
                s.ponds.Add(new Pond { at = new Vector2(x, z), radius = r, water = FenWater, depth = 0.55f });
            }
            return s;
        }

        /// <summary>In the bog's belt and off the safe path: the ground takes him (region 3).</summary>
        public static bool InBog(float x, float z)
        {
            if (z < BogSouth || z > BogNorth || Mathf.Abs(x) > Half) return false;
            return SafePathDistance(x, z) > 3.2f;
        }

        public static float SafePathDistance(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < SafePath.Length; i++)
            {
                Vector2 a = SafePath[i], b = SafePath[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, z) - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (new Vector2(x, z) - (a + ab * t)).magnitude);
            }
            return best;
        }

        // ----------------------------------------------------------------- 4: the old wood

        /// <summary>Region 4's places: the hill with the door, the clearing before it, the dell that leads there (Varek's
        /// bell lines across it), and where Nyx's four marks are carved.</summary>
        public static readonly Vector2 DoorHill = V(0f, 322f), VarekClearing = V(0f, 300f), DellSouth = V(0f, 226f);
        public static readonly float[] BellLines = { 247f, 255f, 263f };
        /// <summary>Varek's snares in the dell, before and between his bell lines (<see cref="Snare"/>).</summary>
        public static readonly Vector2[] Snares = { V(4f, 232f), V(7f, 239f), V(1f, 243.5f), V(-3.5f, 251f), V(5f, 259f), V(-2f, 266.5f) };
        public static readonly Vector2[] Marks = { V(-262f, -122f), V(242f, -204f), V(-204f, 138f), V(232f, 96f) };   // wolf, moon, raven, eye

        /// <summary>Where sweet water rises (the user, 2026-11-13: "it isn't clear where to find water: there should be
        /// one or two, a brook maybe, where I could fill up"): two springs in the pines, one on each side of Splitrock,
        /// and two in the old wood. Region 1 has the stream and the Alder; the fen its pools (foul unless boiled).
        /// Nyx's map shows them.</summary>
        /// <summary>The spring in the dell's mouth (the user, 2026-11-15: in the dell, his refuge, "there must be a water
        /// source too, and food: mushrooms, apples"), and where its food grows and Nyx's people's cache lies.</summary>
        public static readonly Vector2 DellSpring = V(-36f, 238f), DellCache = V(-22f, 232f);
        /// <summary>The hedge that screens the dell's mouth: its line (local z), how far it runs each way from the path
        /// (to the ridges), and half the gap the path goes through (m).</summary>
        public const float DellScreenZ = 219f, DellScreenHalf = 96f, DellScreenGap = 3.2f;
        public static readonly Vector2[] DellMushrooms = { V(30f, 236f), V(40f, 242f), V(-48f, 232f) }, DellBerries = { V(22f, 231f), V(46f, 236f) };
        public static readonly Vector2[] PineSprings = { V(-52f, -196f), V(62f, 96f) }, OldSprings = { V(60f, -170f), V(-60f, 150f), DellSpring,
                                                                                                            // (eight in the old wood: the user, 2026-11-16, "many little springs in the fourth region")
                                                                                                            V(-170f, -240f), V(200f, -70f), V(-190f, 20f), V(170f, 170f), V(46f, 30f) };

        /// <summary>A spring's pool, set into the ground as it lies there.</summary>
        static void Spring(Shape s, Vector2 at)
        {
            float ground = s.HeightAt(at.x, at.y);
            s.ponds.Add(new Pond { at = at, radius = 3.5f, water = ground - 0.5f, depth = 0.6f, spring = true });
        }

        static Shape OldWood()
        {
            var s = new Shape { index = WildwoodStory.OldForest, baseY = 18f, roll = 15f, ridge = 8f, start = V(0f, -318f), exit = V(DoorHill.x, DoorHill.y) };
            // the dell: two ridges running in to a neck 44 m wide, the only way to the hill
            s.walls.Add(new Wall { line = new[] { V(-380f, 222f), V(-200f, 226f), V(-80f, 232f), V(-30f, 252f), V(-34f, 345f) }, height = 18f, halfWidth = 6f });
            s.walls.Add(new Wall { line = new[] { V(380f, 222f), V(200f, 226f), V(80f, 232f), V(30f, 252f), V(34f, 345f) }, height = 18f, halfWidth = 6f });
            s.Path(2.2f, V(0f, -318f), V(-30f, -220f), V(20f, -110f), V(-20f, 10f), V(10f, 130f), V(DellSouth.x, DellSouth.y), V(0f, 280f));
            s.Path(1.6f, V(-30f, -220f), V(-150f, -170f), V(Marks[0].x + 8f, Marks[0].y));
            s.Path(1.6f, V(20f, -110f), V(140f, -170f), V(Marks[1].x - 8f, Marks[1].y));
            s.Path(1.6f, V(-20f, 10f), V(-120f, 80f), V(Marks[2].x + 8f, Marks[2].y));
            s.Path(1.6f, V(10f, 130f), V(130f, 120f), V(Marks[3].x - 8f, Marks[3].y));
            s.passes.Add(new Vector3(0f, -Half, 7f));
            s.Pad(s.start.x, s.start.y, 9f); s.Pad(VarekClearing.x, VarekClearing.y - 2f, 30f);
            foreach (var m in Marks) s.Pad(m.x, m.y, 7f);
            foreach (var at in OldSprings) Spring(s, at);
            return s;
        }
    }
}
