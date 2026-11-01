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
    /// and the safe corner, and only the rooms you've walked yourself, and the chests you passed but haven't opened (nothing about what lives there). Previous / Next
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
            string[] keyIcons = { "map_stairs_up", "map_stairs_down", "map_safe_zone", "map_chest", "map_hero" };
            string[] keyText = { "where you came down", "the way on", "a safe corner", "an unopened chest", "you" };
            Color[] keyCol = { new Color(0.25f, 0.35f, 0.6f), new Color(0.2f, 0.45f, 0.25f), new Color(0.7f, 0.35f, 0.15f), new Color(0.62f, 0.42f, 0.1f), new Color(0.75f, 0.12f, 0.08f) };
            float kx = 24f, ky = 70f + MapH + 14f;
            for (int k = 0; k < keyIcons.Length; k++)
            {
                var ki = UIFactory.Image("Key Icon " + k, page, keyCol[k], false);
                ki.sprite = Resources.Load<Sprite>("Icons/" + keyIcons[k]); ki.preserveAspect = true;
                UIFactory.TopLeft(ki.rectTransform, kx, ky, 20f, 20f);
                var kt = Ink_(page, "Key " + k, 15, TextAnchor.MiddleLeft, MenuStyle.Body);
                kt.text = keyText[k];
                UIFactory.TopLeft(kt.rectTransform, kx + 26f, ky - 1f, 150f, 22f);
                kx += k == 0 ? 182f : k == 1 ? 118f : k == 2 ? 134f : 178f;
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
            shown = Nearest(pages, here);
            base.Open();
            if (Root != null) Root.SetAsLastSibling();
        }

        /// <summary>The page of the deck you're on; without one, the nearest deck the book has (the shallower on a tie).
        /// Up on the galleon's deck: the first page.</summary>
        static int Nearest(List<int> pages, int here)
        {
            if (pages.Count == 0) return 0;
            if (here < 1) return 0;
            int best = 0;
            for (int i = 1; i < pages.Count; i++)
                if (Mathf.Abs(pages[i] - here) < Mathf.Abs(pages[best] - here)) best = i;
            return best;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen) return;
            if (Time.unscaledTime >= nextRefresh && !turning) Refresh();
            ApplyRotation();
            if (!turning && map != null && map.enabled && MapWalk.RightClicked(out var click)) WalkTo(click);
        }

        /// <summary>Right-click on the page of the deck he's on: walk there (MapWalk). Another deck's page only says so.</summary>
        void WalkTo(Vector2 screen)
        {
            if (shown < 0 || shown >= pages.Count || !MapWalk.Local(null, map.rectTransform, screen, out var local)) return;
            var size = map.rectTransform.rect.size;
            float u = local.x / size.x + 0.5f, v = local.y / size.y + 0.5f;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return;
            var dm = DungeonManager.Current;
            int floor = pages[shown];
            if (dm == null || !dm.IsHold) { UIMessageEvent.Show("That's below decks. Go down first."); return; }
            if (floor != dm.CurrentFloor) { UIMessageEvent.Show("That's another deck. Find the way down or up."); return; }
            var L = Layout(floor);
            if (L != null) MapWalk.To(new Vector3(u * L.width * L.cellSize, 0f, v * L.height * L.cellSize));
        }

        /// <summary>The chart turns with the camera so up on the page is straight ahead on screen (world +Z is up at
        /// yaw 0); it shrinks to stay on the page, and its little drawings stay upright and full size.</summary>
        void ApplyRotation()
        {
            if (map == null) return;
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            float rad = yaw * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(rad)), sn = Mathf.Abs(Mathf.Sin(rad));
            var size = map.rectTransform.sizeDelta;
            float bw = size.x * c + size.y * sn, bh = size.x * sn + size.y * c;
            float k = Mathf.Min(1f, MapW / Mathf.Max(1f, bw), MapH / Mathf.Max(1f, bh));
            map.rectTransform.localRotation = Quaternion.Euler(0f, 0f, yaw);
            map.rectTransform.localScale = new Vector3(k, k, 1f);
            var upright = Quaternion.Euler(0f, 0f, -yaw);
            var inv = new Vector3(1f / k, 1f / k, 1f);
            foreach (var img in icons) { img.rectTransform.localRotation = upright; img.rectTransform.localScale = inv; }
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
            map.rectTransform.sizeDelta = aspect >= MapW / MapH ? new Vector2(MapW, MapW / aspect) : new Vector2(MapH * aspect, MapH);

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
            note.text = seen == 0 ? "Nothing drawn yet. Walk the deck: the rooms you pass fill in, and the stairs and chests you come close to." : "";

            // stairs, the safe corner and chests go in only once you've been close to them (chests: until opened)
            var st = live != null ? live.State : (World.GameSession.Current != null ? World.GameSession.Current.Hold : null);
            FloorDiff diff = null;
            if (st != null) st.Floors.TryGetValue(floor, out diff);
            foreach (var m in HoldChart.Landmarks(floor, L))
            {
                if (!HoldChart.Noticed(floor, m.slot)) continue;
                switch (m.kind)
                {
                    case HoldChart.Mark.StairsUp: Icon("map_stairs_up", L, m.cell, new Color(0.25f, 0.35f, 0.6f)); break;
                    case HoldChart.Mark.StairsDown: Icon("map_stairs_down", L, m.cell, new Color(0.2f, 0.45f, 0.25f)); break;
                    case HoldChart.Mark.Safe: Icon("map_safe_zone", L, m.cell, new Color(0.7f, 0.35f, 0.15f)); break;
                    case HoldChart.Mark.Chest:
                        if (diff != null && (diff.lootedChests.Contains(m.chestId) || diff.chestLeft.ContainsKey(m.chestId))) break;
                        Icon("map_chest", L, m.cell, new Color(0.62f, 0.42f, 0.1f), 18f);
                        break;
                }
            }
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
