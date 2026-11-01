using System.Collections;
using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Tobias's sketch map of Saltreach (given with "Mending the Light"): the town drawn in pencil on old paper from what
    /// is really there — the coast and the quay, the piers, the square, the breakwater and the lighthouse, every house —
    /// with the five houses where the lamp's parts went circled in red ink. A circle is crossed out once that find has
    /// been searched. A red dot shows where you stand. Tab in Saltreach (or left-click the map in the bag) opens it.
    /// </summary>
    public class SketchMap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => Items.ItemUse.Register(ItemId, (inv, i) => Toggle());

        public const string ItemId = "item_saltreach_sketch";
        const float X0 = -215f, X1 = 165f, Z0 = -95f, Z1 = 120f;
        const int W = 1140, H = 645;

        static SketchMap instance;
        RectTransform panel, mapRect, heroMark, turn, ring;
        readonly List<RectTransform> upright = new List<RectTransform>();
        RawImage image;
        Texture2D tex;
        Color32[] px;
        readonly List<GameObject> labels = new List<GameObject>();
        Font hand;

        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("Sketch Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SketchMap>();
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

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            hand = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W + 50f, H + 110f));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            var title = UIFactory.Text("Title", panel, MenuStyle.Spaced("TOBIAS'S SKETCH OF SALTREACH"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, W + 50f, 40f);
            // a window onto the sketch: the paper turns with the camera (Z / X) around you, who stay in the middle
            var view = UIFactory.Rect("View", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(W, H));
            var viewBg = view.gameObject.AddComponent<Image>(); viewBg.color = new Color(0.55f, 0.45f, 0.3f);
            view.gameObject.AddComponent<RectMask2D>();
            turn = UIFactory.Rect("Turn", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            mapRect = UIFactory.Rect("Map", turn, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            image = mapRect.gameObject.AddComponent<RawImage>();
            // you: a red arrow (pointing the way you face) in a pulsing ring, always at the centre
            ring = UIFactory.Rect("Ring", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f));
            var ri = ring.gameObject.AddComponent<Image>(); ri.sprite = Resources.Load<Sprite>("Icons/map_ring"); ri.color = new Color(0.85f, 0.12f, 0.08f, 0.5f); ri.raycastTarget = false;
            if (ri.sprite == null) ri.color = new Color(0.85f, 0.12f, 0.08f, 0.22f);
            heroMark = UIFactory.Rect("You", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
            var hi = heroMark.gameObject.AddComponent<Image>(); hi.color = new Color(0.85f, 0.12f, 0.08f); hi.raycastTarget = false; hi.preserveAspect = true;
            hi.sprite = Resources.Load<Sprite>("Icons/map_hero");
            heroMark.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.95f, 0.85f, 0.9f);
            var hint = UIFactory.Text("Hint", panel, "Tab / Esc · close      Z / X · turn      the red circles: where the lamp's parts should be      the red arrow: you", 14, new Color(0.85f, 0.8f, 0.7f, 0.85f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(1100f, 24f);
            panel.gameObject.SetActive(false);
        }

        void Open()
        {
            if (!HeroHasMap()) { Core.UIMessageEvent.Show("You haven't got a map of the town. Tobias might draw you one."); return; }
            if (CoastManager.Current == null) return;
            panel.gameObject.SetActive(true);
            if (building != null) { StopCoroutine(building); building = null; baseReady = false; }   // wanted now: finish it at once
            Draw();
        }

        /// <summary>Draw the unchanging part of the sketch a few rows a frame, before it's first opened (no hitch then).</summary>
        public static void Prewarm()
        {
            if (instance == null)
            {
                var go = new GameObject("Sketch Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<SketchMap>();
                instance.Build();
                GameWindow.RegisterPanel(() => IsOpen, () => { if (instance != null) instance.Close(); });
            }
            if (instance.baseReady || instance.building != null || CoastManager.Current == null) return;
            instance.building = instance.StartCoroutine(instance.BuildBase(true));
        }

        // the paper, the sea, the streets and houses never change: drawn once, then only the red circles on top
        Color32[] basePx;
        bool baseReady;
        Coroutine building;
        string drawnFor;

        void Close() { if (panel != null) panel.gameObject.SetActive(false); }

        void Update()
        {
            if (!IsOpen) return;
            if (CoastManager.Current == null) { Close(); return; }
            var hero = Hero.Current;
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            // the sketch slides so you're in the middle, and turns with the camera: up on the map is up on screen
            if (hero != null) mapRect.anchoredPosition = -ToUi(hero.transform.position);
            turn.localRotation = Quaternion.Euler(0f, 0f, yaw);
            var up = Quaternion.Euler(0f, 0f, -yaw);
            foreach (var l in upright) if (l != null) l.localRotation = up;
            if (hero != null) heroMark.localRotation = Quaternion.Euler(0f, 0f, yaw - hero.transform.eulerAngles.y);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.12f;
            ring.localScale = Vector3.one * pulse;
            // right-click a spot: walk there (MapWalk)
            if (MapWalk.RightClicked(out var click) && MapWalk.Local((RectTransform)turn.parent, mapRect, click, out var local))
                MapWalk.To(new Vector3(X0 + (local.x + W * 0.5f) / W * (X1 - X0), 0f, Z0 + (local.y + H * 0.5f) / H * (Z1 - Z0)));
            GameWindow.HandleEsc();
        }

        // ---------------- mapping ----------------

        static Vector2 ToPx(Vector3 w) => new Vector2((w.x - X0) / (X1 - X0) * W, (w.z - Z0) / (Z1 - Z0) * H);
        static Vector2 ToUi(Vector3 w) { var p = ToPx(w); return new Vector2(p.x - W * 0.5f, p.y - H * 0.5f); }

        // ---------------- drawing ----------------

        static readonly Color Ink = new Color(0.22f, 0.15f, 0.09f), Pencil = new Color(0.33f, 0.28f, 0.22f), RedInk = new Color(0.68f, 0.1f, 0.06f), SeaWash = new Color(0.42f, 0.5f, 0.55f);

        void Draw()
        {
            if (tex == null) { tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; px = new Color32[W * H]; }
            var stashes = new List<SaltStash>();
            var sig = new System.Text.StringBuilder();
            foreach (var st in Object.FindObjectsByType<SaltStash>(FindObjectsSortMode.None))
                if (st != null && st.id.StartsWith("lamp_")) { stashes.Add(st); sig.Append(st.id).Append(st.Searched ? '+' : '-'); }
            stashes.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            if (baseReady && drawnFor == sig.ToString() && image.texture == tex) return;   // nothing new since it was last drawn
            if (!baseReady) { var it = BuildBase(false); while (it.MoveNext()) { } }
            System.Array.Copy(basePx, px, px.Length);
            DrawOverlay(stashes);
            drawnFor = sig.ToString();
            tex.SetPixels32(px); tex.Apply();
            image.texture = tex;
        }

        readonly Dictionary<HouseLevels, Bounds> boxes = new Dictionary<HouseLevels, Bounds>();

        IEnumerator BuildBase(bool spread)
        {
            if (px == null) px = new Color32[W * H];
            // old paper: warm, blotchy, darker at the edges
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.012f, y * 0.012f) * 0.6f + Mathf.PerlinNoise(x * 0.05f + 7f, y * 0.05f) * 0.4f;
                    float ex = Mathf.Min(x, W - 1 - x) / (float)W, ey = Mathf.Min(y, H - 1 - y) / (float)H;
                    float edge = Mathf.Clamp01(Mathf.Min(ex, ey) * 9f);
                    var c = Color.Lerp(new Color(0.62f, 0.5f, 0.33f), new Color(0.9f, 0.83f, 0.66f), Mathf.Lerp(0.35f, 1f, edge) * (0.82f + 0.18f * n));
                    px[y * W + x] = c;
                    if (x == W - 1 && spread && y % 24 == 23) yield return null;
                }
            // the sea: a grey-blue wash above the quay line, with little wave strokes
            float quayY = ToPx(new Vector3(0f, 0f, SaltreachMap.QuayZ)).y;
            for (int y = (int)quayY; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Vector3 wpt = new Vector3(X0 + x / (float)W * (X1 - X0), 0f, 0f);
                    if (wpt.x < -150f) { float beach = 56f + (-150f - wpt.x) * 0.08f; if (Z0 + y / (float)H * (Z1 - Z0) < beach) continue; }
                    Blend(x, y, SeaWash, 0.28f + 0.06f * Mathf.PerlinNoise(x * 0.03f, y * 0.03f));
                    if (x == W - 1 && spread && y % 24 == 23) yield return null;
                }
            var rng = new System.Random(7);
            for (int i = 0; i < 70; i++)
            {
                float wx = X0 + (float)rng.NextDouble() * (X1 - X0), wz = SaltreachMap.QuayZ + 8f + (float)rng.NextDouble() * (Z1 - SaltreachMap.QuayZ - 12f);
                var a = ToPx(new Vector3(wx, 0f, wz));
                Stroke(a, a + new Vector2(7f, 3f), 1.2f, SeaWash * 0.7f, 0.55f, i);
                Stroke(a + new Vector2(7f, 3f), a + new Vector2(14f, 0f), 1.2f, SeaWash * 0.7f, 0.55f, i + 99);
            }
            // the quay edge and the west beach
            Line(new Vector3(-150f, 0f, SaltreachMap.QuayZ), new Vector3(132f, 0f, SaltreachMap.QuayZ), 3f, Ink, 0.9f);
            Line(new Vector3(-150f, 0f, SaltreachMap.QuayZ), new Vector3(-215f, 0f, 61f), 2.2f, Ink, 0.8f);
            // the piers
            foreach (float x in SaltreachMap.PierX)
            {
                Line(new Vector3(x - 1.6f, 0f, SaltreachMap.QuayZ), new Vector3(x - 1.6f, 0f, SaltreachMap.PierEndZ), 1.6f, Ink, 0.85f);
                Line(new Vector3(x + 1.6f, 0f, SaltreachMap.QuayZ), new Vector3(x + 1.6f, 0f, SaltreachMap.PierEndZ), 1.6f, Ink, 0.85f);
                Line(new Vector3(x - 1.6f, 0f, SaltreachMap.PierEndZ), new Vector3(x + 1.6f, 0f, SaltreachMap.PierEndZ), 1.6f, Ink, 0.85f);
            }
            // the breakwater and the lighthouse
            Line(new Vector3(131f, 0f, 46f), new Vector3(135f, 0f, 96f), 1.8f, Ink, 0.85f);
            Line(new Vector3(137f, 0f, 46f), new Vector3(141f, 0f, 96f), 1.8f, Ink, 0.85f);
            Ellipse(ToPx(SaltreachMap.Lighthouse), 6f * Sx, 6f * Sy, 2.2f, Ink, 0.95f, 1.05f, 11);
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                var c0 = ToPx(SaltreachMap.Lighthouse);
                Stroke(c0 + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 22f, c0 + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 32f, 1.2f, Pencil, 0.7f, k);
            }
            // the square (double line), the town hall, the fountain
            RectLine(SaltreachMap.SquareCenter, SaltreachMap.SquareHalf, 2.2f, Ink, 0.9f, 21);
            RectLine(SaltreachMap.SquareCenter, SaltreachMap.SquareHalf + new Vector2(1.2f, 1.2f), 1.2f, Ink, 0.6f, 22);
            RectLine(SaltreachMap.TownHall, SaltreachMap.TownHallHalf, 1.8f, Ink, 0.85f, 23);
            Ellipse(ToPx(SaltreachMap.Fountain), 2.2f * Sx, 2.2f * Sy, 1.6f, Ink, 0.85f, 1f, 24);
            // the chapel: a little cross
            var ch = ToPx(SaltreachMap.Chapel);
            Stroke(ch + new Vector2(0f, -9f), ch + new Vector2(0f, 9f), 2f, Ink, 0.9f, 31);
            Stroke(ch + new Vector2(-6f, 3f), ch + new Vector2(6f, 3f), 2f, Ink, 0.9f, 32);
            // every house, pencilled, lightly hatched
            var houses = Object.FindObjectsByType<HouseLevels>(FindObjectsSortMode.None);
            boxes.Clear();
            int seed = 40;
            foreach (var h in houses)
            {
                var b = HouseBounds(h);
                if (b.size.x < 1f) continue;
                boxes[h] = b;
                var c = new Vector3(b.center.x, 0f, b.center.z);
                var half = new Vector2(b.extents.x, b.extents.z);
                RectLine(c, half, 1.3f, Pencil, 0.75f, seed++);
                Hatch(c, half, Pencil, 0.18f);
            }
            basePx = (Color32[])px.Clone();
            baseReady = true;
            building = null;
        }

        void DrawOverlay(List<SaltStash> stashes)
        {
            int seed = 400;
            bool stale = boxes.Count == 0;
            foreach (var k in boxes.Keys) if (k == null) { stale = true; break; }
            if (stale)   // a new load of the scene: the same houses, new objects
            {
                boxes.Clear();
                foreach (var h in Object.FindObjectsByType<HouseLevels>(FindObjectsSortMode.None)) { var hb = HouseBounds(h); if (hb.size.x >= 1f) boxes[h] = hb; }
            }
            // the five finds: red circles; crossed out once searched
            foreach (var l in labels) if (l != null) Destroy(l);
            labels.Clear(); placed.Clear(); upright.Clear();
            foreach (var st in stashes)
            {
                var h = st.GetComponentInParent<HouseLevels>();
                Bounds b = h != null && boxes.TryGetValue(h, out var hb) ? hb : new Bounds(st.transform.position, new Vector3(10f, 4f, 10f));
                var c = ToPx(new Vector3(b.center.x, 0f, b.center.z));
                float rx = (b.extents.x + 4f) * Sx, ry = (b.extents.z + 4f) * Sy;
                Ellipse(c, rx, ry, 2.6f, RedInk, 0.9f, 1.12f, seed++);
                if (st.Searched)
                {
                    Stroke(c + new Vector2(-rx * 0.8f, -ry * 0.8f), c + new Vector2(rx * 0.8f, ry * 0.8f), 2.6f, RedInk, 0.85f, seed++);
                    Stroke(c + new Vector2(-rx * 0.8f, ry * 0.8f), c + new Vector2(rx * 0.8f, -ry * 0.8f), 2.6f, RedInk, 0.85f, seed++);
                }
                Label(Name(st.id) + (st.Searched ? " (got it)" : ""), new Vector3(b.center.x, 0f, b.min.z - 5f), 14, RedInk, true);
            }
            Label("the square", SaltreachMap.SquareCenter + new Vector3(0f, 0f, -SaltreachMap.SquareHalf.y - 5f), 14, Ink, false);
            Label("my light", SaltreachMap.Lighthouse + new Vector3(0f, 0f, -12f), 15, Ink, true);
            Label("chapel", SaltreachMap.Chapel + new Vector3(0f, 0f, -9f), 13, Ink, false);
            Label("the harbour", new Vector3(-20f, 0f, 96f), 17, Ink * 0.9f, true);
            var north = Label("N ↑", new Vector3(X1 - 12f, 0f, Z1 - 10f), 18, Ink, true);
            upright.Remove(north);   // the north arrow turns with the paper
            Label("— T.W.", new Vector3(X1 - 30f, 0f, Z0 + 8f), 15, Ink, true);
        }

        static float Sx => W / (X1 - X0);
        static float Sy => H / (Z1 - Z0);

        static string Name(string id)
        {
            switch (id)
            {
                case "lamp_prism": return "the old captain's — the prism";
                case "lamp_burner": return "smokehouse — the burner";
                case "lamp_chimney": return "chandlery — chimney glass";
                case "lamp_reflector": return "harbour office — reflector";
                case "lamp_clockwork": return "warehouse — the clockwork";
            }
            return id;
        }

        static Bounds HouseBounds(HouseLevels h)
        {
            bool any = false; var b = new Bounds(h.transform.position, Vector3.zero);
            foreach (var r in h.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (any && (b.size.x > 40f || b.size.z > 40f)) b = new Bounds(h.transform.position, new Vector3(Mathf.Min(b.size.x, 20f), 4f, Mathf.Min(b.size.z, 16f)));
            return b;
        }

        readonly List<Rect> placed = new List<Rect>();

        RectTransform Label(string text, Vector3 at, int size, Color color, bool italic)
        {
            // keep labels from writing over each other: nudge down (then up) until there is room
            Vector2 p = ToUi(at);
            float w = Mathf.Min(300f, text.Length * size * 0.52f + 10f), h = size + 6f;
            Vector2 best = p;
            for (int k = 0; k < 12; k++)
            {
                float dy = (k % 2 == 0 ? -1f : 1f) * ((k + 1) / 2) * (h + 2f);
                var cand = new Vector2(p.x, p.y + dy);
                var rr = new Rect(cand.x - w / 2f, cand.y - h / 2f, w, h);
                bool hit = false;
                foreach (var o in placed) if (o.Overlaps(rr)) { hit = true; break; }
                if (!hit) { best = cand; break; }
            }
            placed.Add(new Rect(best.x - w / 2f, best.y - h / 2f, w, h));
            var r = UIFactory.Rect("Label", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), best, new Vector2(w + 20f, h + 4f));
            var t = r.gameObject.AddComponent<Text>();
            t.font = hand; t.text = text; t.fontSize = size; t.color = color; t.alignment = TextAnchor.MiddleCenter;
            t.fontStyle = italic ? FontStyle.BoldAndItalic : FontStyle.Italic; t.raycastTarget = false;
            labels.Add(r.gameObject);
            upright.Add(r);
            return r;
        }

        void Blend(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = y * W + x;
            Color b = px[i];
            px[i] = Color.Lerp(b, c, Mathf.Clamp01(a));
        }

        /// <summary>A hand line: wobbles a little along its length, soft-edged.</summary>
        void Stroke(Vector2 a, Vector2 b, float width, Color c, float alpha, int seed)
        {
            Vector2 d = b - a; float len = d.magnitude;
            if (len < 0.01f) return;
            Vector2 n = new Vector2(-d.y, d.x) / len;
            int steps = Mathf.CeilToInt(len * 2f);
            float r = width * 0.5f;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                float wob = (Mathf.PerlinNoise(seed * 3.1f, t * len * 0.04f) - 0.5f) * 2.4f;
                Vector2 p = a + d * t + n * wob;
                int x0 = Mathf.FloorToInt(p.x - r - 1), x1 = Mathf.CeilToInt(p.x + r + 1), y0 = Mathf.FloorToInt(p.y - r - 1), y1 = Mathf.CeilToInt(p.y + r + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), p);
                        float k = Mathf.Clamp01(r + 0.5f - dist);
                        if (k > 0f) Blend(x, y, c, alpha * k * 0.5f);
                    }
            }
        }

        void Line(Vector3 a, Vector3 b, float width, Color c, float alpha) => Stroke(ToPx(a), ToPx(b), width, c, alpha, Mathf.RoundToInt(a.x * 3f + b.z));

        void RectLine(Vector3 center, Vector2 half, float width, Color c, float alpha, int seed)
        {
            var p0 = ToPx(center + new Vector3(-half.x, 0f, -half.y)); var p1 = ToPx(center + new Vector3(half.x, 0f, -half.y));
            var p2 = ToPx(center + new Vector3(half.x, 0f, half.y)); var p3 = ToPx(center + new Vector3(-half.x, 0f, half.y));
            Stroke(p0, p1, width, c, alpha, seed); Stroke(p1, p2, width, c, alpha, seed + 1);
            Stroke(p2, p3, width, c, alpha, seed + 2); Stroke(p3, p0, width, c, alpha, seed + 3);
        }

        void Hatch(Vector3 center, Vector2 half, Color c, float alpha)
        {
            var lo = ToPx(center + new Vector3(-half.x, 0f, -half.y)); var hi = ToPx(center + new Vector3(half.x, 0f, half.y));
            for (float k = lo.x - (hi.y - lo.y); k < hi.x; k += 5f)
                for (float y = lo.y; y <= hi.y; y += 0.5f)
                {
                    float x = k + (y - lo.y);
                    if (x >= lo.x && x <= hi.x) Blend(Mathf.RoundToInt(x), Mathf.RoundToInt(y), c, alpha);
                }
        }

        /// <summary>A red ring drawn in one go: it overshoots its start a little, like a pen does.</summary>
        void Ellipse(Vector2 c, float rx, float ry, float width, Color col, float alpha, float turns, int seed)
        {
            int seg = 64;
            float start = seed * 0.7f;
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= Mathf.CeilToInt(seg * turns); i++)
            {
                float a = start + i / (float)seg * Mathf.PI * 2f;
                float grow = 1f + 0.05f * (i / (float)seg);
                var p = c + new Vector2(Mathf.Cos(a) * rx * grow, Mathf.Sin(a) * ry * grow);
                if (i > 0) Stroke(prev, p, width, col, alpha, seed + i);
                prev = p;
            }
        }
    }
}
