using Ashvale.Player;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// The Map of Vellmark (sold at Hob Pennywort's stall in the market square, 2026-10-31): a parchment drawing of the
    /// city painted once from the same plan the builder used (<see cref="VellmarkMap"/>) — the sea and the harbour, the
    /// river, the districts, the main streets and lanes, the wall and its gates, every landmark. The map window (Tab) and
    /// the minimap (the map held in the off hand) both show it.
    /// </summary>
    public static class VellmarkChart
    {
        public const string MapItemId = "item_vellmark_map";
        /// <summary>World rectangle the chart covers (metres, x east, z north) and its resolution.</summary>
        public const float MinX = -210f, MaxX = 215f, MinZ = -150f, MaxZ = 145f, PixelsPerMetre = 2f;
        public static float Width => MaxX - MinX;
        public static float Height => MaxZ - MinZ;
        public static Vector2 Centre => new Vector2((MinX + MaxX) * 0.5f, (MinZ + MaxZ) * 0.5f);

        static Texture2D texture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => texture = null;

        public static bool HeroHasMap()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition != null && it.Definition.id == MapItemId) return true;
            return false;
        }

        static readonly Color Parchment = new Color(0.86f, 0.76f, 0.57f), Sea = new Color(0.52f, 0.62f, 0.6f), Ink = new Color(0.28f, 0.18f, 0.1f),
                              Street = new Color(0.97f, 0.9f, 0.74f), Lane = new Color(0.92f, 0.84f, 0.66f), Square = new Color(0.95f, 0.87f, 0.68f),
                              Building = new Color(0.48f, 0.34f, 0.22f), Green = new Color(0.7f, 0.74f, 0.52f), Outside = new Color(0.8f, 0.72f, 0.54f);

        /// <summary>The painted chart (made once, kept).</summary>
        public static Texture2D Texture
        {
            get
            {
                if (texture != null) return texture;
                // baked once by the editor (Ashvale/Chapter 5/Build the market stalls): no hitch the first time it's opened
                texture = Resources.Load<Texture2D>(BakedPath);
                if (texture == null) texture = Paint();
                return texture;
            }
        }

        /// <summary>Where the editor bakes the chart (a Resources path).</summary>
        public const string BakedPath = "Maps/Vellmark";

        /// <summary>Paint the chart from the plan (the editor bakes it; the game paints it only if the bake is missing).</summary>
        public static Texture2D Paint()
        {
            {
                int w = Mathf.RoundToInt(Width * PixelsPerMetre), h = Mathf.RoundToInt(Height * PixelsPerMetre);
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var p = World(x, y);
                        Color c;
                        bool inside = VellmarkMap.Inside(VellmarkMap.Wall, p);
                        if (VellmarkMap.InWater(p)) c = Sea;
                        else if (!inside) c = Outside;
                        else
                        {
                            var d = VellmarkMap.DistrictAt(p);
                            c = d == VellmarkMap.District.LanternGardens ? Green : Tint(Parchment, (int)d);
                            if (VellmarkMap.Inside(VellmarkMap.MarketSquare, p)) c = Square;
                        }
                        // a faint paper grain
                        float grain = (Mathf.PerlinNoise(x * 0.07f, y * 0.07f) - 0.5f) * 0.06f + (Mathf.PerlinNoise(x * 0.5f, y * 0.5f) - 0.5f) * 0.03f;
                        px[y * w + x] = new Color(c.r + grain, c.g + grain, c.b + grain * 0.8f, 1f);
                    }
                foreach (var lane in VellmarkMap.Lanes) Line(px, w, h, lane, 1.6f, Lane);
                foreach (var st in VellmarkMap.MainStreets) Line(px, w, h, st, 3.2f, Street);
                foreach (var b in VellmarkMap.Bridges) Disc(px, w, h, b, 5f, Street);
                foreach (var l in VellmarkMap.Landmarks) Box(px, w, h, l.at, l.size, l.yaw, Building);
                Line(px, w, h, VellmarkMap.BreakwaterN, 2.4f, Ink);
                Line(px, w, h, VellmarkMap.BreakwaterS, 2.4f, Ink);
                float quayX = VellmarkMap.Bay[2].x - 0.5f;   // the piers run 34 m west off the quay into the basin
                foreach (var pier in VellmarkMap.Piers) Line(px, w, h, new[] { new Vector2(quayX, pier.y), new Vector2(quayX - 34f, pier.y) }, 3f, Building);
                var wall = new Vector2[VellmarkMap.Wall.Length + 1];
                for (int i = 0; i < VellmarkMap.Wall.Length; i++) wall[i] = VellmarkMap.Wall[i];
                wall[wall.Length - 1] = VellmarkMap.Wall[0];
                Line(px, w, h, wall, 2.6f, Ink);
                foreach (var g in VellmarkMap.Gates) Disc(px, w, h, g.at, 5f, Street);
                Disc(px, w, h, VellmarkMap.Statue, 2.5f, Ink);
                Disc(px, w, h, VellmarkMap.Lighthouse, 3f, Ink);
                // a darker edge, like old paper
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float e = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                        if (e < 24f) px[y * w + x] *= Mathf.Lerp(0.72f, 1f, e / 24f);
                        px[y * w + x].a = 1f;
                    }
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Vellmark Chart" };
                tex.SetPixels(px);
                tex.Apply(false);
                return tex;
            }
        }

        static Color Tint(Color c, int i) { float k = ((i * 37) % 7 - 3) * 0.012f; return new Color(c.r + k, c.g + k * 0.6f, c.b - k * 0.4f); }

        static Vector2 World(int x, int y) => new Vector2(MinX + (x + 0.5f) / PixelsPerMetre, MinZ + (y + 0.5f) / PixelsPerMetre);
        static Vector2 Pixel(Vector2 p) => new Vector2((p.x - MinX) * PixelsPerMetre, (p.y - MinZ) * PixelsPerMetre);

        static void Line(Color[] px, int w, int h, Vector2[] pts, float widthM, Color c)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = Pixel(pts[i]), b = Pixel(pts[i + 1]);
                float len = Vector2.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(len));
                for (int s = 0; s <= steps; s++) Stamp(px, w, h, Vector2.Lerp(a, b, s / (float)steps), widthM * PixelsPerMetre * 0.5f, c);
            }
        }

        static void Disc(Color[] px, int w, int h, Vector2 at, float radiusM, Color c) => Stamp(px, w, h, Pixel(at), radiusM * PixelsPerMetre, c);

        static void Stamp(Color[] px, int w, int h, Vector2 at, float r, Color c)
        {
            int x0 = Mathf.FloorToInt(at.x - r), x1 = Mathf.CeilToInt(at.x + r), y0 = Mathf.FloorToInt(at.y - r), y1 = Mathf.CeilToInt(at.y + r);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                    if ((new Vector2(x, y) - at).sqrMagnitude <= r * r) px[y * w + x] = c;
        }

        static void Box(Color[] px, int w, int h, Vector2 at, Vector2 size, float yaw, Color c)
        {
            float rad = yaw * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
            Vector2 centre = Pixel(at), half = size * 0.5f * PixelsPerMetre;
            float reach = half.magnitude;
            for (int y = Mathf.Max(0, Mathf.FloorToInt(centre.y - reach)); y <= Mathf.Min(h - 1, Mathf.CeilToInt(centre.y + reach)); y++)
                for (int x = Mathf.Max(0, Mathf.FloorToInt(centre.x - reach)); x <= Mathf.Min(w - 1, Mathf.CeilToInt(centre.x + reach)); x++)
                {
                    Vector2 d = new Vector2(x, y) - centre;
                    float lx = d.x * cs + d.y * sn, ly = -d.x * sn + d.y * cs;
                    if (Mathf.Abs(lx) <= half.x && Mathf.Abs(ly) <= half.y) px[y * w + x] = c;
                }
        }
    }
}
