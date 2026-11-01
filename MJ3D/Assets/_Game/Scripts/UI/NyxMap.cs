using System.Collections.Generic;
using Ashvale.Player;
using Ashvale.Wildwood;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Nyx's map of the Wildwood (Chapter VII; Tab, or left-click it in the bag): one tall sheet drawn in ink by her hand,
    /// the whole way from the river (bottom) through the road, the pines and the fen to the old wood and an X where her
    /// people are (top), with her notes in the margins. No hunters on it, and where you are is only a guess: a red pencil
    /// circle that drifts around your real place (design: "your position is only approximate"). It turns with the camera
    /// like the other maps, and the sheet slides so the circle stays in the middle of the window.
    /// </summary>
    public class NyxMap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => Items.ItemUse.Register(ItemId, (inv, i) => Toggle());

        public const string ItemId = "item_nyx_map";
        const int TexW = 600, TexH = 1200;
        const float W = 520f, H = 1040f;
        /// <summary>How far (m) the circle may sit from where he really is, and its radius.</summary>
        public const float Guess = 14f, CircleMetres = 22f;

        static NyxMap instance;
        RectTransform panel, mapRect, guessMark;
        readonly List<RectTransform> upright = new List<RectTransform>();
        Vector2 drift, driftTo;
        float nextDrift;

        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("Nyx Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<NyxMap>();
                instance.Build();
                GameWindow.RegisterPanel(() => IsOpen, () => { if (instance != null) instance.Close(); });
            }
            if (IsOpen) instance.Close();
            else instance.Open();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static bool HeroHasMap()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.id == ItemId) return true;
            return false;
        }

        /// <summary>Where a spot of region <paramref name="region"/> (its local x, z: ±120 m) lies on the sheet, in sheet units
        /// (0..1 across, 0..1 up): the four regions are four bands from the bottom, the hamlet the top tip.</summary>
        public static Vector2 OnSheet(int region, Vector3 local)
        {
            const float half = 120f;
            if (region >= WildwoodStory.Village) return new Vector2(0.5f, 0.95f);
            float u = Mathf.Clamp01((local.x + half) / (half * 2f));
            float v = ((region - 1) + Mathf.Clamp01((local.z + half) / (half * 2f))) / 4f;
            return new Vector2(0.08f + u * 0.84f, 0.03f + v * 0.88f);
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
            var title = UIFactory.Text("Title", panel, MenuStyle.Spaced("NYX'S MAP"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, viewW + 50f, 40f);
            var view = UIFactory.Rect("View", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(viewW, viewH));
            view.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.13f, 0.1f);
            view.gameObject.AddComponent<RectMask2D>();
            mapRect = UIFactory.Rect("Sheet", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            var img = mapRect.gameObject.AddComponent<RawImage>();
            img.texture = Draw();

            Note("the river — we crossed it here", new Vector2(0.5f, 0.015f));
            Note("the great road. Cross it at night,\nor in the culvert under it. Not by day.", new Vector2(0.3f, 0.18f));
            Note("pines — woodcutters, and their camps.\nThe adventurers hunt here.", new Vector2(0.62f, 0.36f));
            Note("the fen. Wade the water:\nthe dogs lose you in it.", new Vector2(0.35f, 0.58f));
            Note("the old wood. Quiet. Too quiet.", new Vector2(0.62f, 0.78f));
            Note("my people", new Vector2(0.5f, 0.985f));
            Note("the marks: wolf · moon · raven · eye", new Vector2(0.5f, 0.885f));

            guessMark = UIFactory.Rect("Guess", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 40f);
            var gi = guessMark.gameObject.AddComponent<RawImage>(); gi.texture = Ring(); gi.color = new Color(0.75f, 0.12f, 0.1f, 0.85f);
            var hint = UIFactory.Text("Hint", panel, "Where you are is only a guess.   Tab · close", 14, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(600f, 24f);
            panel.gameObject.SetActive(false);
        }

        void Note(string text, Vector2 sheet)
        {
            var r = UIFactory.Rect("Note", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(sheet), new Vector2(360f, 44f));
            var t = UIFactory.Text("Ink", r, text, 15, new Color(0.17f, 0.1f, 0.06f, 0.92f));
            t.fontStyle = FontStyle.Italic; t.alignment = TextAnchor.MiddleCenter;
            UIFactory.Fill(t.rectTransform);
            upright.Add(r);
        }

        void Open()
        {
            if (!HeroHasMap()) { Core.UIMessageEvent.Show("You have no map of the Wildwood."); return; }
            panel.gameObject.SetActive(true);
            nextDrift = 0f;
        }

        void Close() { panel.gameObject.SetActive(false); }

        void Update()
        {
            if (panel == null || !panel.gameObject.activeSelf) return;
            var wm = WildwoodManager.Current;
            var hero = Hero.Current;
            if (wm == null || wm.ActiveRegion == null) { Close(); return; }
            // her map can't say exactly where you are: the circle wanders a little around the truth
            if (Time.unscaledTime >= nextDrift) { nextDrift = Time.unscaledTime + 6f; driftTo = Random.insideUnitCircle * Guess; }
            drift = Vector2.MoveTowards(drift, driftTo, Time.unscaledDeltaTime * 3f);
            if (hero != null)
            {
                Vector3 local = wm.ActiveRegion.transform.InverseTransformPoint(hero.transform.position) + new Vector3(drift.x, 0f, drift.y);
                guessMark.anchoredPosition = ToMap(OnSheet(wm.Region, local));
                float px = CircleMetres * 2f / 240f * 0.84f * W;
                guessMark.sizeDelta = Vector2.one * px;
            }
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            mapRect.localRotation = Quaternion.Euler(0f, 0f, yaw);
            // the sheet is taller than the window: it slides so your circle stays in the middle
            Vector2 c = guessMark.anchoredPosition;
            mapRect.anchoredPosition = -(Vector2)(mapRect.localRotation * new Vector3(c.x, c.y, 0f));
            var up = Quaternion.Euler(0f, 0f, -yaw);
            foreach (var r in upright) if (r != null) r.localRotation = up;
            // right-click a spot: walk there (MapWalk) — or, in a part of the wood further on or behind, to this part's edge that way
            if (MapWalk.RightClicked(out var click) && MapWalk.Local((RectTransform)mapRect.parent, mapRect, click, out var onSheet))
            {
                if (wm.Region >= WildwoodStory.Village) Core.UIMessageEvent.Show("Her map ends at the X. You're already there.");   // the hamlet is only a mark on it
                else MapWalk.To(FromSheet(wm, new Vector2(onSheet.x / W + 0.5f, onSheet.y / H + 0.5f)));
            }
            GameWindow.HandleEsc();
        }

        /// <summary>The world spot for a point on the sheet (the inverse of <see cref="OnSheet"/>), kept to the part of the wood the hero is in.</summary>
        static Vector3 FromSheet(WildwoodManager wm, Vector2 sheet)
        {
            const float half = 120f;
            float u = Mathf.Clamp01((sheet.x - 0.08f) / 0.84f);
            float bands = (sheet.y - 0.03f) / 0.88f * 4f;
            int cur = Mathf.Clamp(wm.Region, 1, 4);
            float v = Mathf.Clamp(bands - (cur - 1), 0f, 1f);   // another band: this one's top or bottom edge
            return wm.ActiveRegion.transform.TransformPoint(new Vector3(u * half * 2f - half, 0f, v * half * 2f - half));
        }

        // ------------------------------------------------------------------ the drawing

        Texture2D Draw()
        {
            var t = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[TexW * TexH];
            var rng = new System.Random(1777);
            // old paper: warm, uneven, darker at the edges
            for (int y = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.02f, y * 0.02f) * 0.5f + Mathf.PerlinNoise(x * 0.11f + 40f, y * 0.11f) * 0.15f;
                    float ex = Mathf.Min(x, TexW - 1 - x) / (float)TexW, ey = Mathf.Min(y, TexH - 1 - y) / (float)TexH;
                    float edge = Mathf.Clamp01(Mathf.Min(ex * 9f, ey * 18f));
                    float k = (0.78f + n * 0.18f) * Mathf.Lerp(0.72f, 1f, edge);
                    px[y * TexW + x] = new Color(0.93f * k, 0.84f * k, 0.66f * k, 1f);
                }
            var ink = new Color(0.2f, 0.12f, 0.07f, 1f);
            // the river along the bottom: two wavy lines
            for (int x = 10; x < TexW - 10; x++)
            {
                float y0 = 34f + Mathf.Sin(x * 0.03f) * 6f;
                Dot(px, x, y0, 1.6f, ink); Dot(px, x, y0 + 16f, 1.6f, ink);
            }
            // the great road across region 1 (the builder's path, drawn in dashes)
            Path(px, ink, WildwoodStory.Road, new[] { new Vector3(-120f, 0f, 4f), new Vector3(-40f, 0f, 10f), new Vector3(20f, 0f, -2f), new Vector3(120f, 0f, 6f) }, 3f, true);
            // the trail through the pines
            Path(px, ink, WildwoodStory.Pines, new[] { new Vector3(-20f, 0f, -120f), new Vector3(10f, 0f, -30f), new Vector3(-15f, 0f, 40f), new Vector3(20f, 0f, 120f) }, 1.6f, true);
            // trees: round crowns by the road, pines above, sparse marsh trees with water dashes, big old trees at the top
            for (int band = 1; band <= 4; band++)
                for (int i = 0; i < (band == 3 ? 18 : 34); i++)
                {
                    var p = OnSheet(band, new Vector3((float)(rng.NextDouble() * 2 - 1) * 110f, 0f, (float)(rng.NextDouble() * 2 - 1) * 110f));
                    float x = p.x * TexW, y = p.y * TexH;
                    if (band == 1 && Mathf.Abs(y - OnSheet(1, new Vector3(0f, 0f, 4f)).y * TexH) < 22f) continue;   // off the road
                    if (band == 2) Pine(px, x, y, 9f, ink);
                    else if (band == 4) Crown(px, x, y, 10f, ink);
                    else Crown(px, x, y, 6f, ink);
                }
            for (int i = 0; i < 40; i++)
            {
                var p = OnSheet(WildwoodStory.Marsh, new Vector3((float)(rng.NextDouble() * 2 - 1) * 110f, 0f, (float)(rng.NextDouble() * 2 - 1) * 110f));
                for (int d = -7; d <= 7; d++) Dot(px, p.x * TexW + d, p.y * TexH, 1f, ink);
            }
            // the way north, dotted, and the X
            for (float v = 0.06f; v < 0.93f; v += 0.012f) Dot(px, TexW * (0.5f + Mathf.Sin(v * 9f) * 0.05f), v * TexH, 1.4f, ink);
            var xAt = OnSheet(WildwoodStory.Village, Vector3.zero);
            for (int d = -16; d <= 16; d++) { Dot(px, xAt.x * TexW + d, xAt.y * TexH - 30f + d, 2.6f, new Color(0.55f, 0.08f, 0.06f)); Dot(px, xAt.x * TexW + d, xAt.y * TexH - 30f - d, 2.6f, new Color(0.55f, 0.08f, 0.06f)); }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static void Path(Color32[] px, Color ink, int region, Vector3[] pts, float w, bool dashed)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = OnSheet(region, pts[i]), b = OnSheet(region, pts[i + 1]);
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * TexH);
                for (int s = 0; s <= steps; s++)
                {
                    if (dashed && (s / 6) % 2 == 1) continue;
                    var p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                    Dot(px, p.x * TexW, p.y * TexH, w, ink);
                }
            }
        }

        static void Pine(Color32[] px, float x, float y, float h, Color ink)
        {
            for (float k = 0f; k <= h; k += 0.5f) { Dot(px, x - k * 0.45f, y + h - k, 0.9f, ink); Dot(px, x + k * 0.45f, y + h - k, 0.9f, ink); }
            for (float k = -h * 0.45f; k <= h * 0.45f; k += 0.5f) Dot(px, x + k, y, 0.9f, ink);
            Dot(px, x, y - 2f, 1f, ink);
        }

        static void Crown(Color32[] px, float x, float y, float r, Color ink)
        {
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.6f / r) Dot(px, x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, 0.9f, ink);
            for (float k = 0f; k < r * 0.8f; k += 0.5f) Dot(px, x, y - r - k, 0.9f, ink);
        }

        static void Dot(Color32[] px, float cx, float cy, float r, Color ink)
        {
            int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1), y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(TexH - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(TexW - 1, x1); x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float a = Mathf.Clamp01(r + 0.5f - d) * 0.85f;
                    if (a <= 0f) continue;
                    int i = y * TexW + x;
                    px[i] = Color32.Lerp(px[i], (Color32)ink, a);
                }
        }

        static Texture2D Ring()
        {
            const int n = 96;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    float wob = 0.86f + Mathf.PerlinNoise(Mathf.Atan2(y - n * 0.5f, x - n * 0.5f) * 2f, 3f) * 0.08f;
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - wob) * 22f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }
    }
}
