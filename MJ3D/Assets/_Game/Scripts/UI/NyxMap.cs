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
        RectTransform panel, mapRect, guessMark, zoneMark;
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

        /// <summary>Half a region's side: the hills of 2026-11-10 are 700 m across; the old flat regions were 240 m.</summary>
        static float Half
        {
            get { var wm = WildwoodManager.Current; return wm == null || (wm.ActiveRegion != null && wm.ActiveRegion.terrain == null && wm.Region < WildwoodStory.Village) ? 120f : WildwoodMap.Half; }
        }

        /// <summary>Where a spot of region <paramref name="region"/> (its local x, z: ±120 m) lies on the sheet, in sheet units
        /// (0..1 across, 0..1 up): the four regions are four bands from the bottom, the hamlet the top tip.</summary>
        public static Vector2 OnSheet(int region, Vector3 local)
        {
            float half = Half;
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

            // her notes: hints, never the answer (the tasks have no arrows: the user, 2026-11-10)
            Note("the stream — we crossed it here", At(1, -40f, -343f));
            Note("the Alder. Too deep to wade.\nThe deer know where to cross.", At(1, 130f, -205f));
            Note("an old ferry landing. No ferry now.", At(1, -215f, -110f));
            Note("the great road. Its bridge is the only way\nover the Cleft — and the watch holds it.", At(1, -110f, 128f));
            Note("Splitrock. There was a rope bridge.", At(2, 150f, -30f));
            Note("a ferryman's hut. He kept good rope.", At(1, WildwoodMap.RopeHut.x + 40f, WildwoodMap.RopeHut.y + 26f));
            Note("the cutters' sawpit. Planks, rope, carts:\nthey sleep sound after dark.", At(2, WildwoodMap.PlankCamp.x, WildwoodMap.PlankCamp.y - 34f));   // (right under its tent)
            Note("wild bees in the west meadow.\nBears walk a long way for honey.", At(2, WildwoodMap.Hives.x + 30f, WildwoodMap.Hives.y - 34f));
            Note("an island in the mere. Adders,\nand a grey herb that grows nowhere else.", At(3, WildwoodMap.SnakeIsland.x + 20f, WildwoodMap.SnakeIsland.y - 60f));
            Note("pines — woodcutters, and their camps.\nThey've shut the valley, I hear.", At(2, -150f, 240f));
            Note("the fen. Wade the water:\nthe dogs lose you in it.", At(3, -150f, -250f));
            Note("the bog takes men whole.\nNot a step without her rags to walk by.", At(3, 150f, 40f));
            Note("the eel-catcher's hut.\nShe knows the way over the bog. She owes me.", At(3, WildwoodMap.EelHut.x + 10f, WildwoodMap.EelHut.y - 34f));
            Note("the old wood. Quiet. Too quiet.", At(4, 150f, -290f));
            Note("my four marks are cut in the wood:\nwolf · moon · raven · eye. Find them all.", At(4, 0f, 60f));
            foreach (var sp in WildwoodMap.PineSprings) Note("a spring. Sweet water.", At(2, sp.x, sp.y - 26f));
            foreach (var sp in WildwoodMap.FenSprings) Note("a spring: the only water\nin the fen fit to drink", At(3, sp.x, sp.y - 30f));
            foreach (var sp in WildwoodMap.OldSprings) Note("a spring", At(4, sp.x, sp.y - 26f));
            Note("my people", new Vector2(0.5f, 0.985f));
            // the way on out of each part of the wood (the user, 2026-11-15: "mark on the map where the crossings to
            // the next region are"): a red arrow where he leaves it, and her word for it
            for (int r = WildwoodStory.Road; r <= WildwoodStory.OldForest; r++)
            {
                var shape = WildwoodMap.Of(r);
                if (shape != null) Note(r == WildwoodStory.OldForest ? "the way on, to my people" : "the way on, north", At(r, shape.exit.x + 62f, shape.exit.y - 8f));
            }

            // where the hunt believes he is (WildwoodManager.ZoneCentre): a dark ring, wide at one star, closing with every star
            zoneMark = UIFactory.Rect("Hunt's Guess", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 40f);
            var zi = zoneMark.gameObject.AddComponent<RawImage>(); zi.texture = Ring(); zi.color = new Color(0.12f, 0.07f, 0.04f, 0.9f); zi.raycastTarget = false;
            zoneMark.gameObject.SetActive(false);
            guessMark = UIFactory.Rect("Guess", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 40f);
            var gi = guessMark.gameObject.AddComponent<RawImage>(); gi.texture = Ring(); gi.color = new Color(0.75f, 0.12f, 0.1f, 0.85f);
            var hint = UIFactory.Text("Hint", panel, "Red: where you are, at a guess.   Dark ring: where the hunt thinks you are.   Tab · close", 14, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(600f, 24f);
            panel.gameObject.SetActive(false);
        }

        /// <summary>A region's spot (local x, z on the new hills) on the sheet.</summary>
        static Vector2 At(int region, float x, float z)
        {
            float u = Mathf.Clamp01((x + WildwoodMap.Half) / (WildwoodMap.Half * 2f)), v = ((region - 1) + Mathf.Clamp01((z + WildwoodMap.Half) / (WildwoodMap.Half * 2f))) / 4f;
            return new Vector2(0.08f + u * 0.84f, 0.03f + v * 0.88f);
        }

        readonly List<RectTransform> hideMarks = new List<RectTransform>();

        /// <summary>The hiding places Nyx knows of, as small marks on the sheet (a used one greyed and struck through):
        /// laid out again each time the map is opened.</summary>
        void MarkHidingPlaces()
        {
            foreach (var m in hideMarks) if (m != null) { upright.Remove(m); Destroy(m.gameObject); }
            hideMarks.Clear();
            foreach (var hp in FindObjectsByType<HidingPlace>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                // (a pooled cover that is no thick bush just now carries a hiding place switched off: not on the map)
                if (hp.kind == HidingPlace.Kind.ThickBush && (!hp.enabled || !hp.gameObject.activeInHierarchy)) continue;
                var region = hp.GetComponentInParent<WildwoodRegion>(true);
                if (region == null || region.index >= WildwoodStory.Village) continue;
                Vector3 local = region.transform.InverseTransformPoint(hp.transform.position);
                var r = UIFactory.Rect("Hiding Mark", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(OnSheet(region.index, local)), Vector2.one * 20f);
                var img = r.gameObject.AddComponent<RawImage>();
                img.texture = HidingMark.Tex(hp.Used);
                img.color = hp.Used ? new Color(0.45f, 0.4f, 0.35f, 0.75f) : new Color(0.25f, 0.5f, 0.3f, 1f);
                img.raycastTarget = false;
                r.SetSiblingIndex(guessMark.GetSiblingIndex());
                hideMarks.Add(r); upright.Add(r);
            }
        }

        readonly List<RectTransform> pathDots = new List<RectTransform>();

        /// <summary>The safe way over the bog, dotted in on the sheet once Ysbet has told him (the user, 2026-11-16: "the
        /// eel-catcher draws the way on the map after the quest"): laid out again each time the map is opened.</summary>
        void MarkBogPath()
        {
            foreach (var d in pathDots) if (d != null) Destroy(d.gameObject);
            pathDots.Clear();
            if (!WildTasks.Has(WildTasks.PathKnown)) return;
            var path = WildwoodMap.SafePath;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float len = (path[i + 1] - path[i]).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 9f));
                for (int k = 0; k <= n; k++)
                {
                    if (k == n && i + 2 < path.Length) continue;   // (the next leg begins with this corner)
                    Vector2 q = Vector2.Lerp(path[i], path[i + 1], k / (float)n);
                    var r = UIFactory.Rect("Bog Path", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(OnSheet(WildwoodStory.Marsh, new Vector3(q.x, 0f, q.y))), Vector2.one * 5f);
                    var img = r.gameObject.AddComponent<RawImage>();
                    img.texture = Texture2D.whiteTexture; img.color = new Color(0.62f, 0.1f, 0.07f, 0.95f); img.raycastTarget = false;
                    r.SetSiblingIndex(guessMark.GetSiblingIndex());
                    pathDots.Add(r);
                }
            }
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
            MarkHidingPlaces();
            MarkBogPath();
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
            float wide = Half / 120f;   // the hills are bigger: the guess is as loose on the sheet as it was
            if (Time.unscaledTime >= nextDrift) { nextDrift = Time.unscaledTime + 6f; driftTo = Random.insideUnitCircle * Guess * wide; }
            drift = Vector2.MoveTowards(drift, driftTo, Time.unscaledDeltaTime * 3f * wide);
            if (hero != null)
            {
                Vector3 local = wm.ActiveRegion.transform.InverseTransformPoint(hero.transform.position) + new Vector3(drift.x, 0f, drift.y);
                guessMark.anchoredPosition = ToMap(OnSheet(wm.Region, local));
                float px = CircleMetres * wide * 2f / (Half * 2f) * 0.84f * W;
                guessMark.sizeDelta = Vector2.one * px;
            }
            bool zone = wm.ZoneOn && wm.Region < WildwoodStory.Village;
            if (zoneMark.gameObject.activeSelf != zone) zoneMark.gameObject.SetActive(zone);
            if (zone)
            {
                zoneMark.anchoredPosition = ToMap(OnSheet(wm.Region, wm.ActiveRegion.transform.InverseTransformPoint(wm.ZoneCentre)));
                zoneMark.sizeDelta = Vector2.one * Mathf.Max(14f, wm.ZoneRadius * 2f / (Half * 2f) * 0.84f * W);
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
            float half = Half;
            float u = Mathf.Clamp01((sheet.x - 0.08f) / 0.84f);
            float bands = (sheet.y - 0.03f) / 0.88f * 4f;
            int cur = Mathf.Clamp(wm.Region, 1, 4);
            float v = Mathf.Clamp(bands - (cur - 1), 0f, 1f);   // another band: this one's top or bottom edge
            return WildwoodGround.Snap(wm.ActiveRegion.transform.TransformPoint(new Vector3(u * half * 2f - half, 0f, v * half * 2f - half)));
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
            // each part of the wood as Nyx knows it: its waters (two wavy lines), its clefts (a hard jagged line), its
            // roads and trails (dashes; the great road heavier), the fen's mere
            for (int band = WildwoodStory.Road; band <= WildwoodStory.OldForest; band++)
            {
                var shape = WildwoodMap.Of(band);
                if (shape == null) continue;
                foreach (var c in shape.channels)
                {
                    var line = System.Array.ConvertAll(c.line, q => new Vector3(Mathf.Clamp(q.x, -WildwoodMap.Half, WildwoodMap.Half), 0f, q.y));
                    if (c.Wet) { Path(px, ink, band, line, c.width > 10f ? 1.5f : 1f, false, 0f, 3f); if (c.width > 10f) Path(px, ink, band, line, 1.5f, false, 5f, 3f); }
                    else Path(px, ink, band, line, 2.2f, false, 0f, 0f, true);
                }
                for (int i = 0; i < shape.paths.Count; i++)
                    Path(px, ink, band, System.Array.ConvertAll(shape.paths[i], q => new Vector3(q.x, 0f, q.y)), shape.pathWidths[i] > 4f ? 2.6f : 1.2f, true);
                foreach (var pond in shape.ponds)
                {
                    if (pond.island <= 0f) continue;
                    var c0 = OnSheet(band, new Vector3(pond.at.x, 0f, pond.at.y));
                    float rr = pond.radius / (WildwoodMap.Half * 2f) * 0.84f * TexW;
                    for (float a = 0f; a < Mathf.PI * 2f; a += 0.04f) Dot(px, c0.x * TexW + Mathf.Cos(a) * rr, c0.y * TexH + Mathf.Sin(a) * rr * 0.9f, 1.1f, ink);
                    Crown(px, c0.x * TexW, c0.y * TexH, 4f, ink);
                }
            }
            // the eel-catcher's hut at the fen's southern edge: a little house (the one person who knows the way over the bog)
            {
                var c0 = OnSheet(WildwoodStory.Marsh, new Vector3(WildwoodMap.EelHut.x, 0f, WildwoodMap.EelHut.y));
                float hx = c0.x * TexW, hy = c0.y * TexH, s2 = 11f;
                for (float k = 0f; k <= 1f; k += 0.03f)
                {
                    Dot(px, hx - s2 + 2f * s2 * k, hy - s2 * 0.7f, 1.8f, ink);                       // the floor
                    Dot(px, hx - s2, hy - s2 * 0.7f + s2 * 1.1f * k, 1.8f, ink);                     // the walls
                    Dot(px, hx + s2, hy - s2 * 0.7f + s2 * 1.1f * k, 1.8f, ink);
                    Dot(px, hx - s2 * 1.3f + s2 * 1.3f * k, hy + s2 * 0.4f + s2 * 0.9f * k, 2f, ink);   // the roof
                    Dot(px, hx + s2 * 1.3f - s2 * 1.3f * k, hy + s2 * 0.4f + s2 * 0.9f * k, 2f, ink);
                }
            }
            // the springs: a ring with a drop of water in it
            for (int band = WildwoodStory.Pines; band <= WildwoodStory.OldForest; band++)
                foreach (var sp in WildwoodMap.Springs(band))
                {
                    var c0 = OnSheet(band, new Vector3(sp.x, 0f, sp.y));
                    for (float a = 0f; a < Mathf.PI * 2f; a += 0.08f) Dot(px, c0.x * TexW + Mathf.Cos(a) * 9f, c0.y * TexH + Mathf.Sin(a) * 9f, 1.5f, ink);
                    for (float k = 0f; k <= 1f; k += 0.1f) Dot(px, c0.x * TexW, c0.y * TexH - 3f + 6f * k, 2.4f - 1.6f * k, ink);
                }
            // the woodcutters' camps in the pines, each a little tent (the user, 2026-11-13: "make the camp show on the
            // map": he was sent to the cutters' camp for planks and rope and had only her note to find it by)
            foreach (var camp in Camps)
            {
                var c0 = OnSheet(WildwoodStory.Pines, new Vector3(camp.x, 0f, camp.y));
                Tent(px, c0.x * TexW, c0.y * TexH, 17f, ink);   // twice a pine's mark: it must not be taken for one
            }
            // the way on out of each region: a red arrow pointing north, where he walks out of it
            for (int r = WildwoodStory.Road; r <= WildwoodStory.OldForest; r++)
            {
                var shape = WildwoodMap.Of(r);
                if (shape == null) continue;
                var e0 = OnSheet(r, new Vector3(shape.exit.x, 0f, shape.exit.y));
                WayOn(px, e0.x * TexW, e0.y * TexH, 20f, new Color(0.55f, 0.08f, 0.06f));
            }
            // trees: round crowns by the road, pines above, sparse marsh trees with water dashes, big old trees at the top
            for (int band = 1; band <= 4; band++)
                for (int i = 0; i < (band == 3 ? 18 : 34); i++)
                {
                    var p = OnSheet(band, new Vector3((float)(rng.NextDouble() * 2 - 1) * (WildwoodMap.Half - 14f), 0f, (float)(rng.NextDouble() * 2 - 1) * (WildwoodMap.Half - 14f)));
                    float x = p.x * TexW, y = p.y * TexH;
                    if (Inked(px, x, y, 14f)) continue;   // not over a road or a river
                    if (band == 2) Pine(px, x, y, 9f, ink);
                    else if (band == 4) Crown(px, x, y, 10f, ink);
                    else Crown(px, x, y, 6f, ink);
                }
            for (int i = 0; i < 40; i++)
            {
                var p = OnSheet(WildwoodStory.Marsh, new Vector3((float)(rng.NextDouble() * 2 - 1) * (WildwoodMap.Half - 14f), 0f, (float)(rng.NextDouble() * 2 - 1) * (WildwoodMap.Half - 14f)));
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

        /// <summary>A line through a region's points: dashed (a road), shifted up by <paramref name="lift"/> pixels (a
        /// river's second bank), wavy (water) or jagged with ticks (a cleft).</summary>
        static void Path(Color32[] px, Color ink, int region, Vector3[] pts, float w, bool dashed, float lift = 0f, float wave = 0f, bool jagged = false)
        {
            int run = 0;
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                Vector2 a = OnSheet(region, pts[i]), b = OnSheet(region, pts[i + 1]);
                int steps = Mathf.CeilToInt(Vector2.Distance(new Vector2(a.x * TexW, a.y * TexH), new Vector2(b.x * TexW, b.y * TexH)));
                for (int s = 0; s <= steps; s++, run++)
                {
                    if (dashed && (run / 6) % 2 == 1) continue;
                    var p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                    float y = p.y * TexH + lift + (wave > 0f ? Mathf.Sin(run * 0.16f) * wave : 0f) + (jagged ? ((run / 5) % 2 == 0 ? 1.5f : -1.5f) : 0f);
                    Dot(px, p.x * TexW, y, w, ink);
                    if (jagged && run % 14 == 0) for (int k = 2; k <= 6; k++) Dot(px, p.x * TexW + ((run / 14) % 2 == 0 ? 1.2f : -1.2f), y - k, 0.8f, ink);
                }
            }
        }

        /// <summary>The camps her map shows (region 2, local x, z): the cutters' southern camp with the sawpit, and the
        /// big camp north of Splitrock.</summary>
        public static readonly Vector2[] Camps = { WildwoodMap.PlankCamp, WildwoodMap.BigCamp };

        /// <summary>A tent: two heavy sloping sides crossing at the peak (the poles stick out), the ground under it, its
        /// door a dark wedge.</summary>
        /// <summary>The way on: an arrow pointing up the sheet (north), its foot at the spot.</summary>
        static void WayOn(Color32[] px, float cx, float cy, float s, Color ink)
        {
            for (float k = 0f; k <= 1f; k += 0.02f)
            {
                Dot(px, cx, cy - s * 0.6f + s * 1.4f * k, 2.6f, ink);                       // the shaft
                Dot(px, cx - s * 0.55f * k, cy + s * 0.8f - s * 0.6f * k, 2.6f, ink);      // the head, left
                Dot(px, cx + s * 0.55f * k, cy + s * 0.8f - s * 0.6f * k, 2.6f, ink);      // and right
            }
        }

        static void Tent(Color32[] px, float cx, float cy, float s, Color ink)
        {
            float ground = cy - s * 0.6f;
            for (float k = 0f; k <= 1.12f; k += 0.02f)
            {
                Dot(px, cx - s + s * k, ground + s * 1.5f * k, 2.2f, ink);
                Dot(px, cx + s - s * k, ground + s * 1.5f * k, 2.2f, ink);
            }
            for (float k = 0f; k <= 1f; k += 0.02f)
            {
                Dot(px, cx - s * 1.35f + s * 2.7f * k, ground, 1.6f, ink);
                // the door: a wedge filled in, widest at the ground
                float h = s * 0.85f * k, half = s * 0.3f * (1f - k);
                for (float x = -half; x <= half; x += 1f) Dot(px, cx + x, ground + h, 1.2f, ink);
            }
        }

        /// <summary>Something is already drawn within <paramref name="r"/> pixels (a tree isn't drawn over a road).</summary>
        static bool Inked(Color32[] px, float cx, float cy, float r)
        {
            for (int y = Mathf.Max(0, (int)(cy - r)); y <= Mathf.Min(TexH - 1, (int)(cy + r)); y += 2)
                for (int x = Mathf.Max(0, (int)(cx - r)); x <= Mathf.Min(TexW - 1, (int)(cx + r)); x += 2)
                    if (px[y * TexW + x].r < 110) return true;
            return false;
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
