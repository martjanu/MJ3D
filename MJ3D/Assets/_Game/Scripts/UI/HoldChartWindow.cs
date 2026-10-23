using System.Collections;
using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Ghost;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Chapter IV: the Hold Chart, read like a book — one deck to a page. A page shows where you came down, the way on
    /// and the safe corner, and only the rooms you've walked yourself (nothing about what lives there). Previous / Next
    /// turn the page (the leaf flips) through the decks the book has pages for. Opens on the deck you're on.
    /// Tab below decks, or a click on the book in your bag.
    /// </summary>
    public class HoldChartWindow : GameWindow
    {
        const float W = 780f, H = 560f, PageW = 740f, PageH = 452f, MapW = 680f, MapH = 290f;
        static readonly Color Paper = new Color(0.86f, 0.78f, 0.6f), PaperDark = new Color(0.74f, 0.65f, 0.47f);
        static readonly Color Ink = new Color(0.22f, 0.15f, 0.09f), Room = new Color(0.96f, 0.91f, 0.78f), RoomShade = new Color(0.9f, 0.84f, 0.69f);

        static HoldChartWindow instance;
        static bool openWhenReady;

        RectTransform page;
        RawImage map;
        Texture2D tex;
        Text deckName, pageNo, note;
        Button prev, next;
        readonly List<Image> icons = new List<Image>();
        int iconsUsed;
        List<int> pages = new List<int>();
        int shown = -1;
        bool turning;
        float nextRefresh;
        readonly Dictionary<int, FloorLayout> layouts = new Dictionary<int, FloorLayout>();
        int layoutSeed;

        protected override string WindowTitle => "Hold Chart";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 10f);
        protected override Vector2 Size => new Vector2(W, H);

        /// <summary>Open (or close) the book — made on first use.</summary>
        public static void ToggleBook()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<HoldChartWindow>();
                openWhenReady = true;
                return;
            }
            instance.Toggle();
        }

        public static bool IsBookOpen => instance != null && instance.IsOpen;

        protected override void Start()
        {
            instance = this;
            base.Start();
            if (openWhenReady) { openWhenReady = false; Open(); }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (instance == this) instance = null;
            if (tex != null) Destroy(tex);
        }

        protected override void Build(RectTransform content)
        {
            // the open book: a leather board behind, the page on it
            var board = UIFactory.Image("Board", content, new Color(0.24f, 0.14f, 0.08f), false);
            UIFactory.TopLeft(board.rectTransform, 4f, 4f, PageW + 12f, PageH + 12f);
            var pg = UIFactory.Image("Page", content, Paper, false);
            page = pg.rectTransform;
            page.anchorMin = page.anchorMax = new Vector2(0f, 1f);
            page.pivot = new Vector2(0.5f, 0.5f);
            page.sizeDelta = new Vector2(PageW, PageH);
            page.anchoredPosition = new Vector2(10f + PageW / 2f, -(10f + PageH / 2f));
            var edge = UIFactory.Image("Edge", page, PaperDark, false);
            UIFactory.Fill(edge.rectTransform); edge.rectTransform.SetAsFirstSibling();
            var inner = UIFactory.Image("Inner", page, Paper, false);
            UIFactory.Fill(inner.rectTransform, 6f);

            deckName = Ink_(page, "Deck", 26, TextAnchor.MiddleCenter, MenuStyle.Display);
            UIFactory.TopLeft(deckName.rectTransform, 0f, 16f, PageW, 36f);
            var rule = UIFactory.Image("Rule", page, new Color(Ink.r, Ink.g, Ink.b, 0.5f), false);
            UIFactory.TopLeft(rule.rectTransform, 120f, 56f, PageW - 240f, 2f);

            var mapGo = new GameObject("Map", typeof(RectTransform));
            mapGo.transform.SetParent(page, false);
            map = mapGo.AddComponent<RawImage>();
            map.raycastTarget = false;
            var mr = map.rectTransform;
            mr.anchorMin = mr.anchorMax = new Vector2(0.5f, 1f);
            mr.pivot = new Vector2(0.5f, 0.5f);
            mr.anchoredPosition = new Vector2(0f, -(70f + MapH / 2f));
            mr.sizeDelta = new Vector2(MapW, MapH);

            note = Ink_(page, "Note", 17, TextAnchor.MiddleCenter, MenuStyle.BodyItalic);
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(note.rectTransform, 40f, 70f + MapH / 2f - 30f, PageW - 80f, 60f);

            // the key, drawn at the foot of the page
            string[] keyIcons = { "map_stairs_up", "map_stairs_down", "map_safe_zone", "map_hero" };
            string[] keyText = { "where you came down", "the way on", "a safe corner", "you" };
            Color[] keyCol = { new Color(0.25f, 0.35f, 0.6f), new Color(0.2f, 0.45f, 0.25f), new Color(0.7f, 0.35f, 0.15f), new Color(0.75f, 0.12f, 0.08f) };
            float kx = 70f, ky = 70f + MapH + 14f;
            for (int k = 0; k < keyIcons.Length; k++)
            {
                var ki = UIFactory.Image("Key Icon " + k, page, keyCol[k], false);
                ki.sprite = Resources.Load<Sprite>("Icons/" + keyIcons[k]); ki.preserveAspect = true;
                UIFactory.TopLeft(ki.rectTransform, kx, ky, 20f, 20f);
                var kt = Ink_(page, "Key " + k, 15, TextAnchor.MiddleLeft, MenuStyle.Body);
                kt.text = keyText[k];
                UIFactory.TopLeft(kt.rectTransform, kx + 26f, ky - 1f, 150f, 22f);
                kx += k == 0 ? 200f : k == 1 ? 140f : 160f;
            }

            pageNo = Ink_(page, "PageNo", 15, TextAnchor.MiddleCenter, MenuStyle.BodyItalic);
            UIFactory.TopLeft(pageNo.rectTransform, 0f, PageH - 40f, PageW, 24f);

            prev = UIFactory.Button("Prev", content, "< Previous deck", 15, () => Turn(-1));
            UIFactory.TopLeft((RectTransform)prev.transform, 10f, PageH + 26f, 220f, 34f);
            next = UIFactory.Button("Next", content, "Next deck >", 15, () => Turn(1));
            UIFactory.TopLeft((RectTransform)next.transform, W - 30f - 220f, PageH + 26f, 220f, 34f);
        }

        static Text Ink_(Transform parent, string name, int size, TextAnchor align, Font font)
        {
            var t = UIFactory.Text(name, parent, "", size, Ink, align);
            if (font != null) t.font = font;
            var sh = t.GetComponent<Shadow>(); if (sh != null) Destroy(sh);
            return t;
        }

        public override void Open()
        {
            var inv = Hero.Current != null ? Hero.Current.GetComponent<HeroInventory>() : null;
            if (!HoldChart.Owns(inv)) { UIMessageEvent.Show("You have no chart of the hold."); return; }
            pages = HoldChart.Covered();
            var dm = DungeonManager.Current;
            int here = dm != null && dm.IsHold ? dm.CurrentFloor : -1;
            shown = pages.Contains(here) ? pages.IndexOf(here) : (shown >= 0 && shown < pages.Count ? shown : 0);
            base.Open();
            if (Root != null) Root.SetAsLastSibling();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            if (Time.unscaledTime >= nextRefresh && !turning) Refresh();
        }

        void Turn(int dir)
        {
            if (turning || pages.Count == 0) return;
            int to = Mathf.Clamp(shown + dir, 0, pages.Count - 1);
            if (to == shown) return;
            StartCoroutine(Flip(to, dir));
        }

        /// <summary>The leaf turns: the page folds away to its spine edge, the next comes out of it.</summary>
        IEnumerator Flip(int to, int dir)
        {
            turning = true;
            Audio.AudioDirector.Play(Audio.SfxKind.UiOpen, 0.45f, 0.75f);
            page.pivot = new Vector2(dir > 0 ? 0f : 1f, 0.5f);
            page.anchoredPosition = new Vector2(10f + (dir > 0 ? 0f : PageW), -(10f + PageH / 2f));
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.14f) { page.localScale = new Vector3(1f - t, 1f, 1f); yield return null; }
            shown = to;
            Refresh();
            page.pivot = new Vector2(dir > 0 ? 1f : 0f, 0.5f);
            page.anchoredPosition = new Vector2(10f + (dir > 0 ? PageW : 0f), -(10f + PageH / 2f));
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.14f) { page.localScale = new Vector3(t, 1f, 1f); yield return null; }
            page.localScale = Vector3.one;
            page.pivot = new Vector2(0.5f, 0.5f);
            page.anchoredPosition = new Vector2(10f + PageW / 2f, -(10f + PageH / 2f));
            turning = false;
        }

        protected override void Refresh()
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            if (page == null) return;
            iconsUsed = 0;
            pages = HoldChart.Covered();
            if (pages.Count == 0) { deckName.text = ""; note.text = "The pages are blank."; map.enabled = false; HideIcons(); return; }
            shown = Mathf.Clamp(shown, 0, pages.Count - 1);
            int floor = pages[shown];
            var dm = DungeonManager.Current;
            int here = dm != null && dm.IsHold ? dm.CurrentFloor : -1;
            deckName.text = MenuStyle.Spaced(HoldFloors.Label(floor).ToUpperInvariant());
            pageNo.text = "Page " + (shown + 1) + " of " + pages.Count + (here > 0 && !HoldChart.Covers(here) ? "   ·   " + HoldFloors.Label(here) + " isn't in the chart yet — find its leaf" : "");
            prev.interactable = shown > 0;
            next.interactable = shown < pages.Count - 1;
            var L = Layout(floor);
            if (L == null) { map.enabled = false; note.text = "The ink has run; you can't make it out here."; HideIcons(); return; }
            Draw(floor, L, floor == here ? dm : null);
            HideIcons();
        }

        FloorLayout Layout(int floor)
        {
            int seed = HoldChart.MasterSeed();
            if (seed != layoutSeed) { layouts.Clear(); layoutSeed = seed; }
            if (layouts.TryGetValue(floor, out var L)) return L;
            var cfg = HoldChart.Config();
            if (cfg == null) return null;
            L = HoldFloors.BuildLayout(cfg, seed, floor);
            layouts[floor] = L;
            return L;
        }

        void Draw(int floor, FloorLayout L, DungeonManager live)
        {
            map.enabled = true;
            if (tex == null || tex.width != L.width || tex.height != L.height)
            {
                if (tex != null) Destroy(tex);
                tex = new Texture2D(L.width, L.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                map.texture = tex;
            }
            float aspect = (float)L.width / L.height;
            var size = aspect >= MapW / MapH ? new Vector2(MapW, MapW / aspect) : new Vector2(MapH * aspect, MapH);
            map.rectTransform.sizeDelta = size;

            var words = HoldChart.SeenWords(floor, L);
            HashSet<int> session = live != null && live.State != null ? live.State.Floor(floor).explored : null;
            var px = new Color32[L.width * L.height];
            int seen = 0;
            bool Known(int x, int y) => L.InBounds(x, y) && (HoldChart.Seen(words, L, x, y) || (session != null && session.Contains(y * L.width + x)));
            for (int y = 0; y < L.height; y++)
                for (int x = 0; x < L.width; x++)
                {
                    int i = y * L.width + x;
                    if (!Known(x, y)) { px[i] = new Color32(0, 0, 0, 0); continue; }
                    if (L.open[i]) { px[i] = (x + y) % 5 == 0 ? (Color32)RoomShade : (Color32)Room; seen++; }
                    else px[i] = NearOpen(L, x, y) ? (Color32)Ink : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            note.text = seen == 0 ? "Nothing drawn yet but the stairs. Walk the deck and the rooms you pass fill in." : "";

            // what the chart always shows: where you came down, the way on, the safe corner
            Icon("map_stairs_up", L, L.stairsUp, new Color(0.25f, 0.35f, 0.6f));
            var extra = HoldChart.ExtraStairs(floor);
            if (extra.Length > 0) foreach (var c in extra) Icon("map_stairs_down", L, c, new Color(0.2f, 0.45f, 0.25f));
            else if (HoldFloors.Down(floor) > 0 && L.stairsDown != L.stairsUp) Icon("map_stairs_down", L, L.stairsDown, new Color(0.2f, 0.45f, 0.25f));
            if (L.HasSafeZone) Icon("map_safe_zone", L, L.safeZoneCell, new Color(0.7f, 0.35f, 0.15f));
            if (live != null && Hero.Current != null)
            {
                var hp = Hero.Current.transform.position;
                Icon("map_hero", L, new Vector2Int(Mathf.FloorToInt(hp.x / L.cellSize), Mathf.FloorToInt(hp.z / L.cellSize)), new Color(0.75f, 0.12f, 0.08f), 26f);
            }
        }

        void Icon(string sprite, FloorLayout L, Vector2Int cell, Color color, float size = 22f)
        {
            if (!L.InBounds(cell.x, cell.y)) return;
            var sp = Resources.Load<Sprite>("Icons/" + sprite);
            if (sp == null) return;
            Image img;
            if (iconsUsed < icons.Count) img = icons[iconsUsed];
            else
            {
                img = UIFactory.Image("Chart Icon", map.transform, Color.white, false);
                img.preserveAspect = true;
                icons.Add(img);
            }
            iconsUsed++;
            img.gameObject.SetActive(true);
            img.sprite = sp; img.color = color;
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            var s = map.rectTransform.sizeDelta;
            r.anchoredPosition = new Vector2(((cell.x + 0.5f) / L.width - 0.5f) * s.x, ((cell.y + 0.5f) / L.height - 0.5f) * s.y);
        }

        void HideIcons() { for (int i = iconsUsed; i < icons.Count; i++) icons[i].gameObject.SetActive(false); }

        static bool NearOpen(FloorLayout L, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (L.IsOpen(x + dx, y + dy)) return true;
            return false;
        }
    }
}
