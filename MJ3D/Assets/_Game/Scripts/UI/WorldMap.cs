using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Captain Holt's chart of the known world (the reward for her job aboard the Kittiwake): the old kingdom round
    /// Ashvale in the north-west, the Sunscar desert south of it, the coast and Saltreach on the east shore, the Pale
    /// Sea, and Port Vell on the far side with the Kittiwake's course drawn across — and where she is on it now.
    /// A first draft of the world: places and names are placeholders until the story fixes them. Tab or the item opens it.
    /// </summary>
    public class WorldMap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => Items.ItemUse.Register(ItemId, (inv, i) => Toggle());

        public const string ItemId = "item_world_chart";
        const int W = 1100, H = 660;

        static WorldMap instance;
        RectTransform panel, ship;
        RawImage image;
        Texture2D tex;

        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        public static bool HeroHasMap()
        {
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (inv == null) return false;
            foreach (var it in inv.AllItems()) if (it.Definition.id == ItemId) return true;
            return false;
        }

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("World Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<WorldMap>();
                instance.Build();
                GameWindow.RegisterPanel(() => IsOpen, () => { if (instance != null) instance.panel.gameObject.SetActive(false); });
            }
            if (IsOpen) { instance.panel.gameObject.SetActive(false); return; }
            if (!HeroHasMap()) { Core.UIMessageEvent.Show("You have no chart of the world. The captain keeps hers locked away."); return; }
            instance.panel.gameObject.SetActive(true);
            instance.Place();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        // the places, in map units (0..1 across, 0..1 up)
        static readonly Vector2 Ashvale = new Vector2(0.2f, 0.66f), Hollow = new Vector2(0.27f, 0.74f), Sunwell = new Vector2(0.3f, 0.24f),
            Saltreach = new Vector2(0.53f, 0.5f), PortVell = new Vector2(0.86f, 0.62f);

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W + 50f, H + 110f));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            var title = UIFactory.Text("Title", panel, MenuStyle.Spaced("CAPTAIN HOLT'S CHART OF THE KNOWN WORLD"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, W + 50f, 40f);
            var map = UIFactory.Rect("Map", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(W, H));
            image = map.gameObject.AddComponent<RawImage>();
            Draw();
            image.texture = tex;
            Label(map, "THE OLD KINGDOM", new Vector2(0.16f, 0.82f), 17, true);
            Label(map, "Ashvale", Ashvale + new Vector2(0f, -0.04f), 15, false);
            Label(map, "Mossfang Hollow", Hollow + new Vector2(0.02f, 0.035f), 12, false);
            Label(map, "THE SUNSCAR", new Vector2(0.24f, 0.13f), 17, true);
            Label(map, "Sunwell", Sunwell + new Vector2(0f, -0.04f), 14, false);
            Label(map, "Saltreach", Saltreach + new Vector2(-0.055f, -0.035f), 15, false);
            Label(map, "THE PALE SEA", new Vector2(0.69f, 0.36f), 20, true);
            Label(map, "Port Vell", PortVell + new Vector2(0.01f, 0.045f), 16, false);
            Label(map, "THE VELLMARK", new Vector2(0.9f, 0.8f), 15, true);
            Label(map, "here be monsters", new Vector2(0.72f, 0.16f), 12, true);
            var hint = UIFactory.Text("Hint", panel, "Tab / Esc · close        the dotted line: the Kittiwake's course, five days        the ship: where we are", 14, new Color(0.85f, 0.8f, 0.7f, 0.85f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(1060f, 24f);
            ship = UIFactory.Rect("Ship", map, new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
            var si = ship.gameObject.AddComponent<Image>(); si.color = new Color(0.7f, 0.12f, 0.08f); si.raycastTarget = false;
            si.sprite = Resources.Load<Sprite>("Icons/map_hero");
            ship.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.95f, 0.85f, 0.9f);
            panel.gameObject.SetActive(false);
        }

        void Label(RectTransform map, string text, Vector2 at, int size, bool caps)
        {
            var t = UIFactory.Text(text, map, text, size, new Color(0.24f, 0.16f, 0.09f));
            if (caps) t.fontStyle = FontStyle.Italic;
            var r = t.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0f, 0f); r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(at.x * W, at.y * H); r.sizeDelta = new Vector2(240f, 30f);
            t.raycastTarget = false;
        }

        /// <summary>The ship on the dotted course: how far across by the day of the voyage.</summary>
        void Place()
        {
            float k = 0f;
            if (Voyage.VoyageManager.Current != null) k = Mathf.Clamp01((Voyage.VoyageManager.VoyageDay + (Game() / 24f)) / 5f);
            Vector2 p = Course(k);
            ship.anchoredPosition = new Vector2(p.x * W, p.y * H);
            Vector2 n = Course(Mathf.Min(1f, k + 0.02f)) - p;
            ship.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg - 90f);
        }

        static float Game() => World.GameSession.Current != null && World.GameSession.Current.Clock != null ? World.GameSession.Current.Clock.Hour : 12f;

        static Vector2 Course(float t)
        {
            // Saltreach → out past the headland → a long curve east-north-east → Port Vell
            Vector2 a = Saltreach + new Vector2(0.02f, 0f), b = new Vector2(0.66f, 0.42f), c = new Vector2(0.78f, 0.66f), d = PortVell + new Vector2(-0.02f, 0f);
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }

        void Update()
        {
            if (!IsOpen) return;
            GameWindow.HandleEsc();
        }

        // ---------------- drawing ----------------

        static float Land(float x, float y)
        {
            // the western continent and the Vellmark across the sea, with ragged coasts
            float n = Mathf.PerlinNoise(x * 7f, y * 7f) * 0.09f + Mathf.PerlinNoise(x * 19f + 3f, y * 19f) * 0.035f;
            float west = Blob(x, y, 0.22f, 0.58f, 0.34f, 0.36f) + Blob(x, y, 0.32f, 0.26f, 0.28f, 0.22f) + Blob(x, y, 0.44f, 0.5f, 0.12f, 0.2f) + Blob(x, y, 0.1f, 0.85f, 0.2f, 0.18f);
            float east = Blob(x, y, 0.98f, 0.66f, 0.16f, 0.34f) + Blob(x, y, 0.9f, 0.92f, 0.2f, 0.14f);
            return Mathf.Max(west, east) + n;
        }

        static float Blob(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return Mathf.Max(0f, 1f - (dx * dx + dy * dy));
        }

        void Draw()
        {
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            var paperDark = new Color(0.6f, 0.48f, 0.32f); var paper = new Color(0.9f, 0.83f, 0.66f);
            var sea = new Color(0.58f, 0.63f, 0.6f); var green = new Color(0.62f, 0.66f, 0.45f); var sand = new Color(0.86f, 0.74f, 0.5f);
            var ink = new Color(0.24f, 0.16f, 0.09f); var hill = new Color(0.5f, 0.4f, 0.28f);
            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    float x = i / (float)W, y = j / (float)H;
                    float n = Mathf.PerlinNoise(i * 0.012f, j * 0.012f) * 0.6f + Mathf.PerlinNoise(i * 0.05f + 7f, j * 0.05f) * 0.4f;
                    float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(x, 1f - x), Mathf.Min(y, 1f - y)) * 9f);
                    Color c = Color.Lerp(paperDark, paper, Mathf.Lerp(0.35f, 1f, edge) * (0.82f + 0.18f * n));
                    float l = Land(x, y);
                    if (l > 0.5f)
                    {
                        // the desert in the south of the western land, the old kingdom's green in the north, hills between
                        bool west = x < 0.62f;
                        Color land = west ? (y < 0.38f + 0.04f * Mathf.Sin(x * 20f) ? sand : green) : green;
                        float hills = west ? Mathf.Abs(y - (0.42f + 0.03f * Mathf.Sin(x * 17f))) : 1f;
                        if (hills < 0.035f) land = Color.Lerp(land, hill, 0.6f);
                        c = Color.Lerp(c, land, 0.45f);
                        if (l < 0.53f) c = Color.Lerp(c, ink, 0.75f);   // the coastline
                    }
                    else
                    {
                        c = Color.Lerp(c, sea, 0.35f);
                        // little coastal hatching out from the shore
                        if (l > 0.42f && ((i + j) % 6 == 0)) c = Color.Lerp(c, ink, 0.25f);
                        // wave marks out in the open sea
                        if (Mathf.Sin(i * 0.09f + Mathf.Sin(j * 0.05f) * 3f) > 0.985f && (j % 37) < 2) c = Color.Lerp(c, ink, 0.35f);
                    }
                    px[j * W + i] = c;
                }
            // the course: a dotted line
            for (float t = 0f; t <= 1f; t += 0.004f)
            {
                if ((int)(t * 250f) % 3 == 0) continue;
                var p = Course(t);
                Dot(px, (int)(p.x * W), (int)(p.y * H), 2, new Color(0.62f, 0.12f, 0.08f));
            }
            // the places: inked circles
            foreach (var p in new[] { Ashvale, Hollow, Sunwell, Saltreach, PortVell }) Ring(px, (int)(p.x * W), (int)(p.y * H), 6, ink);
            // a compass rose
            int cx = (int)(0.08f * W), cy = (int)(0.16f * H);
            for (int k = -34; k <= 34; k++) { Dot(px, cx + k, cy, 1, ink); Dot(px, cx, cy + k, 1, ink); }
            for (int k = -14; k <= 14; k++) { Dot(px, cx + k, cy + k, 1, ink); Dot(px, cx + k, cy - k, 1, ink); }
            Ring(px, cx, cy, 12, ink);
            tex.SetPixels32(px); tex.Apply();
        }

        static void Dot(Color32[] px, int x, int y, int r, Color c)
        {
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                {
                    int X = x + i, Y = y + j;
                    if (X < 0 || Y < 0 || X >= W || Y >= H || i * i + j * j > r * r) continue;
                    px[Y * W + X] = c;
                }
        }

        static void Ring(Color32[] px, int x, int y, int r, Color c)
        {
            for (float a = 0f; a < Mathf.PI * 2f; a += 0.02f)
            {
                Dot(px, x + Mathf.RoundToInt(Mathf.Cos(a) * r), y + Mathf.RoundToInt(Mathf.Sin(a) * r), 1, c);
            }
        }
    }
}
