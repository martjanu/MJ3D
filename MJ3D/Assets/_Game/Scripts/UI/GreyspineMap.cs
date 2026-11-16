using System.Collections.Generic;
using Ashvale.Mountain;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Maren's map of the Greyspine (Chapter VIII; Tab, or left-click it in the bag; the user, 2026-11-16: "I got the map
    /// but Tab doesn't work"): one tall sheet in ink, the four regions as four bands from the foothills (bottom) to the
    /// high crossing (top), the way winding up through them, peaks either side. What stands in the mountains is marked
    /// from the scene each time it's opened: Emberfall, the old mine, the springs, the frozen ponds, the climbs, the far
    /// edge. A red ring shows where he is. It turns with the camera like the other maps, the sheet slides so the ring
    /// stays in the middle, and a right-click walks him there (<see cref="MapWalk"/>) within the region he's in.
    /// </summary>
    public class GreyspineMap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => Items.ItemUse.Register(ItemId, (inv, i) => Toggle());

        /// <summary>Maren's map, given at Chapter VII's end.</summary>
        public const string ItemId = "item_greyspine_map";
        const int TexW = 600, TexH = 1200;
        const float W = 520f, H = 1040f;
        const float Half = GreyspineWay.RegionHalf;
        static readonly Color Ink = new Color(0.2f, 0.12f, 0.07f, 1f), Red = new Color(0.62f, 0.1f, 0.07f, 1f);

        static GreyspineMap instance;
        RectTransform panel, mapRect, hereMark;
        readonly List<RectTransform> upright = new List<RectTransform>();
        readonly List<RectTransform> marks = new List<RectTransform>();

        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("Greyspine Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GreyspineMap>();
                instance.Build();
                GameWindow.RegisterPanel(() => IsOpen, () => { if (instance != null) instance.Close(); });
            }
            if (IsOpen) instance.Close();
            else instance.Open();
        }

        public static bool HeroHasMap()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.id == ItemId) return true;
            return false;
        }

        /// <summary>Where a spot of a region (its local x, z: ±160 m) lies on the sheet (0..1 across, 0..1 up): four bands
        /// from the bottom.</summary>
        public static Vector2 OnSheet(int region, Vector3 local)
        {
            float u = Mathf.Clamp01((local.x + Half) / (Half * 2f));
            float v = ((region - 1) + Mathf.Clamp01((local.z + Half) / (Half * 2f))) / 4f;
            return new Vector2(0.08f + u * 0.84f, 0.03f + v * 0.92f);
        }

        /// <summary>The region-local spot (y = 0) for a point of the sheet, kept inside <paramref name="region"/>'s band.</summary>
        public static Vector3 FromSheet(int region, Vector2 sheet)
        {
            float u = Mathf.Clamp01((sheet.x - 0.08f) / 0.84f);
            float v = Mathf.Clamp((sheet.y - 0.03f) / 0.92f * 4f - (region - 1), 0f, 1f);
            return new Vector3(u * Half * 2f - Half, 0f, v * Half * 2f - Half);
        }

        Vector2 ToMap(Vector2 sheet) => new Vector2((sheet.x - 0.5f) * W, (sheet.y - 0.5f) * H);

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            const float viewW = 760f, viewH = 860f;
            panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(viewW + 50f, viewH + 110f));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            var title = UIFactory.Text("Title", panel, MenuStyle.Spaced("THE GREYSPINE"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, viewW + 50f, 40f);
            var view = UIFactory.Rect("View", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(viewW, viewH));
            view.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.13f, 0.1f);
            view.gameObject.AddComponent<RectMask2D>();
            mapRect = UIFactory.Rect("Sheet", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            mapRect.gameObject.AddComponent<RawImage>().texture = Draw();
            // each part's name, in her hand, off to the side of the way
            for (int r = GreyspineStory.Foothills; r <= GreyspineStory.Crossing; r++)
            {
                float z = -Half + 30f, x = GreyspineWay.X(r, z) > 0f ? -95f : 95f;
                Note(GreyspineStory.RegionName(r), OnSheet(r, new Vector3(x, 0f, z)), 17, FontStyle.BoldAndItalic);
            }
            Note("the road goes round, west.\nThey watch the road.", OnSheet(GreyspineStory.Foothills, new Vector3(-118f, 0f, -70f)));
            Note("snow from here up", OnSheet(GreyspineStory.HighPass, new Vector3(GreyspineWay.X(GreyspineStory.HighPass, -20f) > 0f ? -90f : 90f, 0f, -20f)));
            Note("nobody I know has crossed\nabove the village and come back", OnSheet(GreyspineStory.Crossing, new Vector3(GreyspineWay.X(GreyspineStory.Crossing, 40f) > 0f ? -85f : 85f, 0f, 40f)));

            hereMark = UIFactory.Rect("Here", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 26f);
            var hi = hereMark.gameObject.AddComponent<RawImage>(); hi.texture = Ring(); hi.color = new Color(0.75f, 0.12f, 0.1f, 0.95f); hi.raycastTarget = false;
            var hint = UIFactory.Text("Hint", panel, "Red ring: where you are.   Right-click: walk there.   Tab · close", 14, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(600f, 24f);
            panel.gameObject.SetActive(false);
        }

        RectTransform Note(string text, Vector2 sheet, int size = 15, FontStyle style = FontStyle.Italic)
        {
            var r = UIFactory.Rect("Note", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(sheet), new Vector2(320f, 44f));
            var t = UIFactory.Text("Ink", r, text, size, new Color(0.15f, 0.09f, 0.05f, 1f));
            t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            UIFactory.Fill(t.rectTransform);
            upright.Add(r);
            return r;
        }

        /// <summary>A small inked sign on the sheet with a word under it (a place found in the scene).</summary>
        void Mark(int region, Vector3 local, Texture2D sign, Color tint, float size, string word)
        {
            Vector2 at = OnSheet(region, local);
            var r = UIFactory.Rect("Mark", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(at), Vector2.one * size);
            var img = r.gameObject.AddComponent<RawImage>(); img.texture = sign; img.color = tint; img.raycastTarget = false;
            r.SetSiblingIndex(hereMark.GetSiblingIndex());
            marks.Add(r); upright.Add(r);
            if (!string.IsNullOrEmpty(word))
            {
                var n = Note(word, at + new Vector2(0f, -(size * 0.5f + 9f) / H));
                n.SetSiblingIndex(hereMark.GetSiblingIndex());
                marks.Add(n);
            }
        }

        /// <summary>What stands in the mountains, read from the scene (every region, the sleeping ones too).</summary>
        void MarkPlaces()
        {
            foreach (var m in marks) if (m != null) { upright.Remove(m); Destroy(m.gameObject); }
            marks.Clear();
            var gm = GreyspineManager.Current;
            if (gm == null) return;
            foreach (var region in gm.GetComponentsInChildren<GreyspineRegion>(true))
            {
                Vector3 L(Component c) => region.transform.InverseTransformPoint(c.transform.position);
                foreach (var s in region.GetComponentsInChildren<MountainSpring>(true)) Mark(region.index, L(s), Sign(SignKind.Spring), Ink, 18f, "a spring");
                foreach (var p in region.GetComponentsInChildren<IceSheet>(true)) Mark(region.index, L(p), Sign(SignKind.Pond), Ink, 26f, "a frozen pond");
                foreach (var m in region.GetComponentsInChildren<MineEntrance>(true)) Mark(region.index, L(m), Sign(SignKind.Mine), Ink, 26f, "the old mine");
                foreach (var f in region.GetComponentsInChildren<FinalDescent>(true)) Mark(region.index, L(f), Sign(SignKind.Cross), Red, 24f, "the far edge");
                foreach (var w in region.GetComponentsInChildren<World.ServicePoint>(true))
                    if (w.serviceId == World.ServicePoint.Fountain) Mark(region.index, L(w), Sign(SignKind.Village), Ink, 40f, "Emberfall");
                // a climb is two ends: marked once each, at its lower end (a rope climb below the village, the ice walls above)
                foreach (var c in region.GetComponentsInChildren<ClimbPoint>(true))
                    if (c.name.Contains("(below)")) Mark(region.index, L(c), Sign(SignKind.Wall), Ink, 22f, region.index == GreyspineStory.Crossing ? "an ice wall" : "a rope climb");
            }
        }

        void Open()
        {
            if (!HeroHasMap()) { Core.UIMessageEvent.Show("You have no map of the Greyspine."); return; }
            panel.gameObject.SetActive(true);
            MarkPlaces();
        }

        void Close() { panel.gameObject.SetActive(false); }

        void Update()
        {
            if (panel == null || !panel.gameObject.activeSelf) return;
            var gm = GreyspineManager.Current;
            var hero = Hero.Current;
            if (gm == null || gm.ActiveRegion == null) { Close(); return; }
            if (hero != null) hereMark.anchoredPosition = ToMap(OnSheet(gm.Region, gm.ActiveRegion.transform.InverseTransformPoint(hero.transform.position)));
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            mapRect.localRotation = Quaternion.Euler(0f, 0f, yaw);
            // the sheet is taller than the window: it slides so the ring stays in the middle
            Vector2 c = hereMark.anchoredPosition;
            mapRect.anchoredPosition = -(Vector2)(mapRect.localRotation * new Vector3(c.x, c.y, 0f));
            var up = Quaternion.Euler(0f, 0f, -yaw);
            foreach (var r in upright) if (r != null) r.localRotation = up;
            // right-click a spot: walk there, or to this region's edge toward a part of the mountains further on or behind
            if (MapWalk.RightClicked(out var click) && MapWalk.Local((RectTransform)mapRect.parent, mapRect, click, out var onSheet))
                MapWalk.To(gm.ActiveRegion.transform.TransformPoint(FromSheet(gm.Region, new Vector2(onSheet.x / W + 0.5f, onSheet.y / H + 0.5f))));
            GameWindow.HandleEsc();
        }

        // ------------------------------------------------------------------ the drawing

        static Texture2D Draw()
        {
            var t = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[TexW * TexH];
            // old paper: warm, uneven, darker at the edges
            for (int y = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.02f + 9f, y * 0.02f) * 0.5f + Mathf.PerlinNoise(x * 0.11f + 70f, y * 0.11f) * 0.15f;
                    float ex = Mathf.Min(x, TexW - 1 - x) / (float)TexW, ey = Mathf.Min(y, TexH - 1 - y) / (float)TexH;
                    float edge = Mathf.Clamp01(Mathf.Min(ex * 9f, ey * 18f));
                    float k = (0.78f + n * 0.18f) * Mathf.Lerp(0.72f, 1f, edge);
                    px[y * TexW + x] = new Color(0.9f * k, 0.85f * k, 0.72f * k, 1f);
                }
            for (int r = GreyspineStory.Foothills; r <= GreyspineStory.Crossing; r++)
            {
                // the way: dashes, from the region's south end to its north
                int run = 0; Vector2 last = OnSheet(r, new Vector3(GreyspineWay.X(r, -Half), 0f, -Half));
                for (float z = -Half; z <= Half; z += 0.5f)
                {
                    Vector2 p = OnSheet(r, new Vector3(GreyspineWay.X(r, z), 0f, z));
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(new Vector2(last.x * TexW, last.y * TexH), new Vector2(p.x * TexW, p.y * TexH))));
                    for (int s = 0; s < steps; s++, run++)
                    {
                        if ((run / 7) % 2 == 1) continue;
                        Vector2 q = Vector2.Lerp(last, p, s / (float)steps);
                        Dot(px, q.x * TexW, q.y * TexH, 1.9f, Ink);
                    }
                    last = p;
                }
                // where one part ends and the next begins: a faint line across, and a red arrow on the way up
                if (r < GreyspineStory.Crossing)
                {
                    float yLine = OnSheet(r, new Vector3(0f, 0f, Half)).y * TexH;
                    for (int x = 30; x < TexW - 30; x += 9) Dot(px, x, yLine, 0.8f, new Color(Ink.r, Ink.g, Ink.b, 0.6f));
                    Vector2 e = OnSheet(r, new Vector3(GreyspineWay.X(r, Half - 26f), 0f, Half - 26f));
                    WayOn(px, e.x * TexW + 16f, e.y * TexH, 12f, Red);
                }
            }
            // peaks either side of the way, bigger and closer together the higher the sheet goes
            var rng = new System.Random(2088);
            for (int r = GreyspineStory.Foothills; r <= GreyspineStory.Crossing; r++)
                for (int i = 0; i < 26 + r * 6; i++)
                {
                    float x = (float)(rng.NextDouble() * 2 - 1) * (Half - 8f), z = (float)(rng.NextDouble() * 2 - 1) * (Half - 6f);
                    if (Mathf.Abs(x - GreyspineWay.X(r, z)) < 30f) continue;
                    Vector2 p = OnSheet(r, new Vector3(x, 0f, z));
                    if (Inked(px, p.x * TexW, p.y * TexH, 13f)) continue;
                    Peak(px, p.x * TexW, p.y * TexH, 7f + r * 1.6f + (float)rng.NextDouble() * 4f, r >= GreyspineStory.HighPass, Ink);
                }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>A mountain: two slopes meeting at the peak, hatching down its shaded side, a snow line when it has snow.</summary>
        static void Peak(Color32[] px, float cx, float cy, float s, bool snow, Color ink)
        {
            for (float k = 0f; k <= 1f; k += 0.03f)
            {
                Dot(px, cx - s + s * k, cy + s * 1.2f * k, 1.1f, ink);
                Dot(px, cx + s - s * k, cy + s * 1.2f * k, 1.1f, ink);
            }
            // its shaded side: two short strokes hanging from the right-hand slope, the way the left one runs
            for (int h = 1; h <= 2; h++)
            {
                float f = h * 0.3f, hx = cx + s * f, hy = cy + s * 1.2f * (1f - f);
                for (float k = 0f; k <= 1f; k += 0.1f) Dot(px, hx - s * 0.3f * k, hy - s * 0.36f * k, 0.6f, ink);
            }
            if (snow) for (float k = -1f; k <= 1f; k += 0.1f) Dot(px, cx + k * s * 0.3f, cy + s * 0.84f + Mathf.Abs(Mathf.Sin(k * 5f)) * 1.6f, 0.6f, ink);
        }

        /// <summary>The way on: an arrow pointing up the sheet (north), its foot at the spot.</summary>
        static void WayOn(Color32[] px, float cx, float cy, float s, Color ink)
        {
            for (float k = 0f; k <= 1f; k += 0.03f)
            {
                Dot(px, cx, cy - s * 0.6f + s * 1.4f * k, 1.8f, ink);
                Dot(px, cx - s * 0.55f * k, cy + s * 0.8f - s * 0.6f * k, 1.8f, ink);
                Dot(px, cx + s * 0.55f * k, cy + s * 0.8f - s * 0.6f * k, 1.8f, ink);
            }
        }

        static bool Inked(Color32[] px, float cx, float cy, float r)
        {
            for (int y = Mathf.Max(0, (int)(cy - r)); y <= Mathf.Min(TexH - 1, (int)(cy + r)); y += 2)
                for (int x = Mathf.Max(0, (int)(cx - r)); x <= Mathf.Min(TexW - 1, (int)(cx + r)); x += 2)
                    if (px[y * TexW + x].r < 110) return true;
            return false;
        }

        static void Dot(Color32[] px, float cx, float cy, float r, Color ink) => Dot(px, TexW, TexH, cx, cy, r, ink);

        static void Dot(Color32[] px, int w, int h, float cx, float cy, float r, Color ink)
        {
            int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1), y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(h - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(w - 1, x1); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01(r + 0.5f - d) * ink.a;
                    if (a <= 0f) continue;
                    int i = y * w + x;
                    var c = (Color32)new Color(ink.r, ink.g, ink.b, 1f);
                    px[i] = new Color32((byte)Mathf.Lerp(px[i].r, c.r, a), (byte)Mathf.Lerp(px[i].g, c.g, a), (byte)Mathf.Lerp(px[i].b, c.b, a), (byte)Mathf.Max(px[i].a, a * 255f));
                }
        }

        // ------------------------------------------------------------------ the signs (white on clear; tinted where used)

        enum SignKind { Spring, Pond, Mine, Cross, Village, Wall }
        static readonly Dictionary<SignKind, Texture2D> signs = new Dictionary<SignKind, Texture2D>();

        static Texture2D Sign(SignKind kind)
        {
            if (signs.TryGetValue(kind, out var have) && have != null) return have;
            const int n = 64; const float m = n * 0.5f;
            var px = new Color32[n * n];
            var white = Color.white;
            void D(float x, float y, float r) => Dot(px, n, n, x, y, r, white);
            switch (kind)
            {
                case SignKind.Spring:   // a ring with a drop in it
                    for (float a = 0f; a < Mathf.PI * 2f; a += 0.05f) D(m + Mathf.Cos(a) * 24f, m + Mathf.Sin(a) * 24f, 3f);
                    for (float k = 0f; k <= 1f; k += 0.05f) D(m, m - 9f + 20f * k, 7f - 5.5f * k);
                    break;
                case SignKind.Pond:     // an oval, a few strokes of ice across it
                    for (float a = 0f; a < Mathf.PI * 2f; a += 0.04f) D(m + Mathf.Cos(a) * 28f, m + Mathf.Sin(a) * 17f, 2.4f);
                    for (int i = -1; i <= 1; i++) for (float k = -1f; k <= 1f; k += 0.08f) D(m + k * 12f + i * 4f, m + i * 7f + k * 2f, 1.6f);
                    break;
                case SignKind.Mine:     // a timbered mouth: two posts, a lintel, the dark inside
                    for (float k = 0f; k <= 1f; k += 0.03f) { D(m - 18f, 10f + 38f * k, 3.4f); D(m + 18f, 10f + 38f * k, 3.4f); D(m - 24f + 48f * k, 50f, 3.6f); }
                    for (float y = 12f; y < 44f; y += 3f) for (float x = -11f; x <= 11f; x += 3f) D(m + x, y, 2.2f);
                    break;
                case SignKind.Cross:    // an X
                    for (float k = -1f; k <= 1f; k += 0.03f) { D(m + k * 22f, m + k * 22f, 3.6f); D(m + k * 22f, m - k * 22f, 3.6f); }
                    break;
                case SignKind.Village:  // three little houses
                    foreach (var (hx, hy, s) in new[] { (-17f, 14f, 11f), (15f, 12f, 12f), (0f, 34f, 10f) })
                        for (float k = 0f; k <= 1f; k += 0.04f)
                        {
                            D(m + hx - s + 2f * s * k, hy, 2f); D(m + hx - s, hy + s * 1.1f * k, 2f); D(m + hx + s, hy + s * 1.1f * k, 2f);
                            D(m + hx - s * 1.3f + s * 1.3f * k, hy + s * 1.1f + s * 0.9f * k, 2.2f); D(m + hx + s * 1.3f - s * 1.3f * k, hy + s * 1.1f + s * 0.9f * k, 2.2f);
                        }
                    break;
                default:                // an ice wall: a hard line with ticks dropping from it
                    for (float k = -1f; k <= 1f; k += 0.03f) D(m + k * 26f, m + 8f, 3f);
                    for (int i = -3; i <= 3; i++) for (float k = 0f; k <= 1f; k += 0.1f) D(m + i * 8f, m + 6f - 16f * k, 1.8f);
                    break;
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply();
            signs[kind] = t;
            return t;
        }

        static Texture2D Ring()
        {
            const int n = 96;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) * 9f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }
    }
}
