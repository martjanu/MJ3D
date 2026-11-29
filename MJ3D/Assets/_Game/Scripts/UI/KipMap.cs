using System.Collections.Generic;
using Ashvale.Canopy;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Kip's map of the canopy (Chapter X; Tab, or left-click it in the bag; the user, 2026-11-27: "someone has to sell a
    /// map"). Three sheets, one for each band: the camp's decks, the middle branches, the deep branches round the Dark
    /// Hollow. Each sheet is inked from the scene itself the first time it's opened (everything walkable in that band, seen
    /// from above, the trunks as dark rings), so it can't disagree with the branches. The trees are named in his hand;
    /// the water, the beds, the things to take and the creatures' haunts are marked. A red ring shows where you are on the
    /// sheet of your band; it turns with the camera like the other maps, and a right-click walks you there.
    /// </summary>
    public class KipMap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => Items.ItemUse.Register(ItemId, (inv, i) => Toggle());

        /// <summary>Kip's map, bought from him in the camp.</summary>
        public const string ItemId = "item_c10_kip_map";

        /// <summary>The ground the sheets cover (world x and z) and their texture size (about half a metre a pixel).</summary>
        const float MinX = -100f, MaxX = 100f, MinZ = -100f, MaxZ = 70f;
        const int TexW = 400, TexH = 340;
        /// <summary>The sheet on screen: bigger than the window, so turned with the camera it still fills it; it slides to
        /// keep the red ring in the middle.</summary>
        const float W = 1400f, H = 1190f;
        static readonly Color Ink = new Color(0.2f, 0.12f, 0.07f, 1f), Red = new Color(0.62f, 0.1f, 0.07f, 1f);

        /// <summary>The three bands: a name, the height a sheet is drawn at, and how far above and below it reaches.</summary>
        static readonly (string name, float y, float up, float down)[] Bands =
        {
            ("The Camp", CanopyMap.DeckY, 8f, 4f),
            ("The Middle Branches", CanopyMap.MidY, 12f, 14f),
            ("The Deep Branches", CanopyMap.DeepY, 8f, 8f),
        };

        static KipMap instance;
        static readonly Texture2D[] sheets = new Texture2D[3];
        RectTransform panel, mapRect, hereMark;
        RawImage sheetImage;
        Text title;
        readonly Button[] tabs = new Button[3];
        readonly List<RectTransform> upright = new List<RectTransform>();
        readonly List<RectTransform> marks = new List<RectTransform>();
        int shown = -1;

        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; for (int i = 0; i < sheets.Length; i++) sheets[i] = null; }

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("Kip's Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<KipMap>();
                instance.Build();
                GameWindow.RegisterPanel(() => IsOpen, () => { if (instance != null) instance.Close(); });
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { for (int i = 0; i < sheets.Length; i++) sheets[i] = null; };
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

        /// <summary>The band a height belongs to (0 the camp, 1 the middle branches, 2 the deep ones).</summary>
        public static int BandOf(float y)
        {
            if (y > (CanopyMap.DeckY + CanopyMap.MidY) / 2f) return 0;
            return y > (CanopyMap.MidY + CanopyMap.DeepY) / 2f ? 1 : 2;
        }

        /// <summary>Where a world spot lies on a sheet (0..1 across, 0..1 up; north is up).</summary>
        public static Vector2 OnSheet(Vector3 p) => new Vector2(Mathf.InverseLerp(MinX, MaxX, p.x), Mathf.InverseLerp(MinZ, MaxZ, p.z));

        static Vector3 FromSheet(Vector2 s, float y) => new Vector3(Mathf.Lerp(MinX, MaxX, s.x), y, Mathf.Lerp(MinZ, MaxZ, s.y));

        Vector2 ToMap(Vector2 sheet) => new Vector2((sheet.x - 0.5f) * W, (sheet.y - 0.5f) * H);

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            const float viewW = 760f, viewH = 700f;
            panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(viewW + 50f, viewH + 150f));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            title = UIFactory.Text("Title", panel, "", 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, viewW + 50f, 40f);
            for (int i = 0; i < Bands.Length; i++)
            {
                int band = i;
                tabs[i] = UIFactory.Button("Band " + i, panel, Bands[i].name, 15, () => Show(band));
                UIFactory.TopLeft((RectTransform)tabs[i].transform, 25f + i * 255f, 52f, 250f, 28f);
            }
            var view = UIFactory.Rect("View", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(viewW, viewH));
            view.gameObject.AddComponent<Image>().color = new Color(0.16f, 0.13f, 0.1f);
            view.gameObject.AddComponent<RectMask2D>();
            mapRect = UIFactory.Rect("Sheet", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            sheetImage = mapRect.gameObject.AddComponent<RawImage>();
            hereMark = UIFactory.Rect("Here", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 26f);
            var hi = hereMark.gameObject.AddComponent<RawImage>(); hi.texture = Ring(); hi.color = new Color(0.75f, 0.12f, 0.1f, 0.95f); hi.raycastTarget = false;
            var hint = UIFactory.Text("Hint", panel, "Red ring: where you are.   Right-click: walk there.   Tab · close", 14, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(600f, 24f);
            panel.gameObject.SetActive(false);
        }

        void Open()
        {
            if (!HeroHasMap()) { Core.UIMessageEvent.Show("You have no map of the branches. Kip, the camp's runner, draws them."); return; }
            if (CanopyManager.Current == null) return;
            panel.gameObject.SetActive(true);
            var hero = Hero.Current;
            Show(hero != null ? BandOf(hero.transform.position.y) : 0);
        }

        void Close() { panel.gameObject.SetActive(false); }

        void Show(int band)
        {
            shown = band;
            if (sheets[band] == null) sheets[band] = Draw(band);
            sheetImage.texture = sheets[band];
            title.text = MenuStyle.Spaced(Bands[band].name.ToUpperInvariant());
            for (int i = 0; i < tabs.Length; i++) tabs[i].interactable = i != band;
            MarkPlaces(band);
        }

        RectTransform Note(string text, Vector2 sheet, int size = 14, FontStyle style = FontStyle.Italic)
        {
            var r = UIFactory.Rect("Note", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(sheet), new Vector2(220f, 40f));
            var t = UIFactory.Text("Ink", r, text, size, new Color(0.15f, 0.09f, 0.05f, 1f));
            t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            UIFactory.Fill(t.rectTransform);
            r.SetSiblingIndex(hereMark.GetSiblingIndex());
            upright.Add(r); marks.Add(r);
            return r;
        }

        /// <summary>A small inked dot with a word beside it.</summary>
        void Mark(Vector3 world, Color tint, float size, string word)
        {
            Vector2 at = OnSheet(world);
            var r = UIFactory.Rect("Mark", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(at), Vector2.one * size * 1.4f);
            var img = r.gameObject.AddComponent<RawImage>(); img.texture = Spot(); img.color = tint; img.raycastTarget = false;
            r.SetSiblingIndex(hereMark.GetSiblingIndex());
            marks.Add(r); upright.Add(r);
            if (!string.IsNullOrEmpty(word)) Note(word, at + new Vector2(0f, -(size * 0.7f + 12f) / H), 17, FontStyle.BoldAndItalic);
        }

        /// <summary>The names and the marks of one band, read from the scene.</summary>
        void MarkPlaces(int band)
        {
            foreach (var m in marks) if (m != null) { upright.Remove(m); Destroy(m.gameObject); }
            marks.Clear();
            var b = Bands[band];
            bool In(Vector3 p) => p.y <= b.y + b.up && p.y >= b.y - b.down;
            // the trees, in his hand
            var trees = new List<CanopyMap.Tree>();
            if (band == 0) trees.AddRange(CanopyMap.Camp);
            else if (band == 1) trees.AddRange(new[] { CanopyMap.Kitchen, CanopyMap.Command, CanopyMap.Armoury, CanopyMap.Mess, CanopyMap.ApeTree, CanopyMap.BoarTree, CanopyMap.BatTree, CanopyMap.Hollow });
            else trees.AddRange(new[] { CanopyMap.Hollow, CanopyMap.GlowRoots, CanopyMap.WebbedFork });
            foreach (var t in trees) Note(t.name, OnSheet(new Vector3(t.at.x, 0f, t.at.y + (t.deck > 0f ? t.deck : 7f) + 3f)), 18, FontStyle.BoldAndItalic);
            if (band == 0) Note("the lift goes down\nfrom here", OnSheet(CanopyMap.LiftTop + new Vector3(4f, 0f, -6f)), 15);
            if (band == 1) Note("the storeroom\n(dark!)", OnSheet(CanopyMap.Storeroom + Vector3.back * 7f), 15);
            if (band == 2) Note("bring a light", OnSheet(new Vector3(CanopyMap.Hollow.at.x, 0f, CanopyMap.Hollow.at.y + 16f)), 15);
            // water, beds, things to take
            foreach (var sp in FindObjectsByType<World.ServicePoint>(FindObjectsSortMode.None))
            {
                if (!In(sp.transform.position)) continue;
                if (sp.serviceId == World.ServicePoint.Fountain) Mark(sp.transform.position, new Color(0.15f, 0.3f, 0.55f), 12f, "water");
                else if (sp.serviceId == CanopyStory.HammockService) Mark(sp.transform.position, Ink, 12f, "your hammock");
                else if (sp.serviceId == World.ServicePoint.Hearth) Mark(sp.transform.position, Ink, 12f, "Dora's fire");
            }
            foreach (var p in FindObjectsByType<CanopyPickup>(FindObjectsSortMode.None))
                if (In(p.transform.position)) Mark(p.transform.position, new Color(0.2f, 0.45f, 0.2f), 11f, null);
            // where the creatures keep (not the birds: they're anywhere)
            var dens = FindFirstObjectByType<CanopyCreatures>();
            if (dens != null)
                foreach (var d in dens.Dens)
                    if (!d.flies && In(d.at)) Mark(d.at, Red, 13f, d.id.Split('_')[0] + (d.nightOnly ? " (night)" : ""));
            if (band == 0) Note("watch the sky:\ngiant birds", OnSheet(new Vector3(40f, 0f, 45f)), 15);
        }

        void Update()
        {
            if (panel == null || !panel.gameObject.activeSelf) return;
            var hero = Hero.Current;
            if (CanopyManager.Current == null) { Close(); return; }
            bool here = hero != null && BandOf(hero.transform.position.y) == shown;
            hereMark.gameObject.SetActive(here);
            if (here) hereMark.anchoredPosition = ToMap(OnSheet(hero.transform.position));
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            mapRect.localRotation = Quaternion.Euler(0f, 0f, yaw);
            // the sheet slides so the ring (or, on another band's sheet, the camp's middle) stays in the window's middle
            Vector2 c = here ? hereMark.anchoredPosition : ToMap(OnSheet(Vector3.zero));
            mapRect.anchoredPosition = -(Vector2)(mapRect.localRotation * new Vector3(c.x, c.y, 0f));
            var up = Quaternion.Euler(0f, 0f, -yaw);
            foreach (var r in upright) if (r != null) r.localRotation = up;
            // right-click a spot on your own band's sheet: walk there
            if (here && MapWalk.RightClicked(out var click) && MapWalk.Local((RectTransform)mapRect.parent, mapRect, click, out var onSheet))
                MapWalk.To(FromSheet(new Vector2(onSheet.x / W + 0.5f, onSheet.y / H + 0.5f), hero.transform.position.y));
            GameWindow.HandleEsc();
        }

        // ------------------------------------------------------------------ the drawing

        /// <summary>One band's sheet: old paper; looked at from above, whatever can be walked on in the band is washed in and
        /// outlined, the trunks inked dark.</summary>
        static Texture2D Draw(int band)
        {
            var b = Bands[band];
            var walk = new bool[TexW * TexH];
            var trunk = new bool[TexW * TexH];
            float top = b.y + b.up, depth = b.up + b.down;
            for (int y = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++)
                {
                    var p = FromSheet(new Vector2((x + 0.5f) / TexW, (y + 0.5f) / TexH), top);
                    walk[y * TexW + x] = Physics.Raycast(p, Vector3.down, depth, Core.Layers.GroundMask, QueryTriggerInteraction.Ignore);
                }
            foreach (var tr in CanopyMap.AllTrees)
            {
                Vector2 c = OnSheet(new Vector3(tr.at.x, 0f, tr.at.y));
                float r = tr.trunk / (MaxX - MinX) * TexW;
                for (int y = Mathf.Max(0, (int)(c.y * TexH - r - 1)); y <= Mathf.Min(TexH - 1, (int)(c.y * TexH + r + 1)); y++)
                    for (int x = Mathf.Max(0, (int)(c.x * TexW - r - 1)); x <= Mathf.Min(TexW - 1, (int)(c.x * TexW + r + 1)); x++)
                        if (new Vector2(x + 0.5f - c.x * TexW, y + 0.5f - c.y * TexH).sqrMagnitude <= r * r) trunk[y * TexW + x] = true;
            }
            var px = new Color32[TexW * TexH];
            for (int y = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.03f + 9f + band * 31f, y * 0.03f) * 0.5f + Mathf.PerlinNoise(x * 0.13f + 70f, y * 0.13f) * 0.15f;
                    float ex = Mathf.Min(x, TexW - 1 - x) / (float)TexW, ey = Mathf.Min(y, TexH - 1 - y) / (float)TexH;
                    float edge = Mathf.Clamp01(Mathf.Min(ex, ey) * 12f);
                    float k = (0.78f + n * 0.18f) * Mathf.Lerp(0.72f, 1f, edge);
                    var c = new Color(0.9f * k, 0.85f * k, 0.72f * k, 1f);
                    int i = y * TexW + x;
                    if (trunk[i]) c = Color.Lerp(c, Ink, 0.85f);
                    else if (walk[i])
                    {
                        // a wash of brown, its edge inked, a little hatching across it
                        bool rim = !Get(walk, x - 1, y) || !Get(walk, x + 1, y) || !Get(walk, x, y - 1) || !Get(walk, x, y + 1);
                        c = rim ? Color.Lerp(c, Ink, 0.9f) : Color.Lerp(c, new Color(0.62f, 0.46f, 0.3f), (x + y) % 6 == 0 ? 0.55f : 0.3f);
                    }
                    px[i] = c;
                }
            var t = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        static bool Get(bool[] a, int x, int y) => x < 0 || y < 0 || x >= TexW || y >= TexH || a[y * TexW + x];

        static Texture2D spot, ring;

        static Texture2D Spot()
        {
            if (spot != null) return spot;
            const int n = 32;
            spot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    spot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 6f)));
                }
            spot.Apply();
            return spot;
        }

        static Texture2D Ring()
        {
            if (ring != null) return ring;
            const int n = 96;
            ring = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) / (n * 0.5f);
                    ring.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) * 9f)));
                }
            ring.Apply();
            return ring;
        }
    }
}
