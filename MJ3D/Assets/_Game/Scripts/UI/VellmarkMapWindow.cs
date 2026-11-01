using Ashvale.City;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Map of Vellmark (Tab in the city, once you've bought it at Hob Pennywort's stall): the painted chart
    /// (<see cref="VellmarkChart"/>) with every landmark outlined, a red marker for you, the places the townsfolk marked
    /// for you (<see cref="TownTalk"/>) as red pins and the quests you track (J) as gold ones. No names on the paper
    /// (the user, 2026-11-01): point at a building, gate, pin or district and a small sign names it. It turns with the
    /// camera like the Sunscar map.
    /// Builds its own overlay canvas in the Gilded Dusk style.
    /// </summary>
    public class VellmarkMapWindow : MonoBehaviour
    {
        const float ViewW = 1100f, ViewH = 760f;

        static VellmarkMapWindow instance;
        RectTransform panel, mapRect, heroMark;
        Image heroDot;
        RectTransform tip; Text tipText;
        // what the mouse can name: the landmarks' outlines (their edges, to light up), and named points
        readonly System.Collections.Generic.List<Image[]> outlineEdges = new System.Collections.Generic.List<Image[]>();
        readonly System.Collections.Generic.List<(Vector2 at, float radius, string name)> spots = new System.Collections.Generic.List<(Vector2, float, string)>();
        int lit = -1;
        float scale;
        readonly System.Collections.Generic.List<GameObject> markers = new System.Collections.Generic.List<GameObject>();
        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("Vellmark Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<VellmarkMapWindow>();
                instance.Build();
                GameWindow.RegisterPanel(() => IsOpen, () => { if (instance != null) instance.Close(); });
            }
            if (IsOpen) instance.Close();
            else instance.Open();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ViewW + 60f, ViewH + 120f));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            var title = UIFactory.Text("Title", panel, MenuStyle.Spaced("VELLMARK"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, ViewW + 60f, 40f);
            var view = UIFactory.Rect("View", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(ViewW, ViewH));
            var viewBg = view.gameObject.AddComponent<Image>(); viewBg.color = new Color(0.72f, 0.58f, 0.38f);
            view.gameObject.AddComponent<RectMask2D>();
            // the whole chart fits the window when the camera looks north; turned, its corners slip out of view
            scale = Mathf.Min(ViewW / VellmarkChart.Width, ViewH / VellmarkChart.Height);
            mapRect = UIFactory.Rect("Map", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(VellmarkChart.Width * scale, VellmarkChart.Height * scale));
            var image = mapRect.gameObject.AddComponent<RawImage>();
            image.texture = VellmarkChart.Texture;
            image.raycastTarget = false;
            // you: big, white-ringed, pulsing, named (on the parchment a small red mark got lost, the user 2026-11-01)
            heroMark = UIFactory.Rect("Hero", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 52f));
            var ring = UIFactory.Image("Ring", heroMark, Color.white); ring.raycastTarget = false;
            ring.sprite = Resources.Load<Sprite>("Icons/map_hero");
            var rr = ring.rectTransform; rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f); rr.sizeDelta = new Vector2(52f, 52f); rr.anchoredPosition = Vector2.zero;
            heroDot = UIFactory.Image("Dot", heroMark, new Color(0.95f, 0.15f, 0.1f)); heroDot.raycastTarget = false;
            heroDot.sprite = Resources.Load<Sprite>("Icons/map_hero");
            var dr = heroDot.rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f); dr.sizeDelta = new Vector2(38f, 38f); dr.anchoredPosition = Vector2.zero;
            var you = UIFactory.Text("You", heroMark, "You", 22, new Color(0.95f, 0.15f, 0.1f));
            you.fontStyle = FontStyle.Bold; you.raycastTarget = false;
            you.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.97f, 0.88f, 0.95f);
            var yr = you.rectTransform; yr.anchorMin = yr.anchorMax = new Vector2(0.5f, 0.5f); yr.pivot = new Vector2(0.5f, 1f); yr.anchoredPosition = new Vector2(0f, -28f); yr.sizeDelta = new Vector2(80f, 28f);
            var hint = UIFactory.Text("Hint", panel, "Tab · close        point at a building to read its name        red: places people marked for you        gold: quests you track (J)", 18, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(1100f, 24f);
            // the sign under the mouse (the item tooltip's look)
            var tipBg = UIFactory.Image("Sign", panel, new Color(0.05f, 0.04f, 0.03f, 0.96f)); tipBg.raycastTarget = false;
            tip = tipBg.rectTransform; tip.anchorMin = tip.anchorMax = new Vector2(0.5f, 0.5f); tip.pivot = new Vector2(0f, 1f);
            tipBg.gameObject.AddComponent<Outline>().effectColor = new Color(0.55f, 0.42f, 0.25f, 0.9f);
            tipText = UIFactory.Text("Text", tip, "", 18, Color.white, TextAnchor.MiddleLeft);
            tipText.supportRichText = true; tipText.raycastTarget = false; tipText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var tt = tipText.rectTransform; tt.anchorMin = Vector2.zero; tt.anchorMax = Vector2.one; tt.offsetMin = new Vector2(12f, 6f); tt.offsetMax = new Vector2(-12f, -6f);
            tip.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
        }

        void Open()
        {
            if (!VellmarkChart.HeroHasMap()) { Core.UIMessageEvent.Show("You don't have a map of Vellmark. Hob Pennywort sells them at his stall in the market square — or ask somebody the way."); return; }
            panel.gameObject.SetActive(true);
            Refresh();
        }

        void Close() { panel.gameObject.SetActive(false); }

        Vector2 ToMap(Vector2 world) => (world - VellmarkChart.Centre) * scale;

        /// <summary>A coloured mark (no words on the paper): named only when the mouse points at it.</summary>
        void Mark(Vector2 at, float size, Color color, string name)
        {
            var r = UIFactory.Rect("Mark", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(at), new Vector2(size, size));
            var d = UIFactory.Image("Dot", r, color); d.raycastTarget = false;
            d.sprite = Resources.Load<Sprite>("Icons/map_hero");
            UIFactory.Fill(d.rectTransform);
            d.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.97f, 0.88f, 0.9f);
            markers.Add(r.gameObject);
            spots.Add((at, size * 0.5f / scale + 2f, name));
        }

        static readonly Color EdgeColor = new Color(0.42f, 0.25f, 0.07f, 0.95f), EdgeLit = new Color(1f, 0.82f, 0.3f, 1f);

        /// <summary>A landmark's footprint, outlined on the chart (drawn the way the chart paints it: turned by its yaw).</summary>
        void OutlineLandmark(VellmarkMap.Landmark l)
        {
            var r = UIFactory.Rect("Outline " + l.id, mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(l.at), (l.size + new Vector2(3f, 3f)) * scale);
            r.localRotation = Quaternion.Euler(0f, 0f, l.yaw);
            var edges = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var e = UIFactory.Image("Edge", r, EdgeColor); e.raycastTarget = false;
                var er = e.rectTransform;
                bool side = i >= 2;   // 0 top, 1 bottom, 2 left, 3 right
                er.anchorMin = side ? new Vector2(i == 2 ? 0f : 1f, 0f) : new Vector2(0f, i == 0 ? 1f : 0f);
                er.anchorMax = side ? new Vector2(i == 2 ? 0f : 1f, 1f) : new Vector2(1f, i == 0 ? 1f : 0f);
                er.sizeDelta = side ? new Vector2(3f, 3f) : new Vector2(3f, 3f);
                er.anchoredPosition = Vector2.zero;
                edges[i] = e;
            }
            outlineEdges.Add(edges);
        }

        void Refresh()
        {
            foreach (var m in markers) if (m != null) Destroy(m);
            markers.Clear(); spots.Clear();
            foreach (var edges in outlineEdges) if (edges[0] != null) Destroy(edges[0].transform.parent.gameObject);
            outlineEdges.Clear(); lit = -1;
            // the districts keep their names on the paper (the user, 2026-11-01); everything else is named by pointing
            foreach (VellmarkMap.District d in System.Enum.GetValues(typeof(VellmarkMap.District)))
            {
                if (d == VellmarkMap.District.None || !VellmarkMap.Districts.TryGetValue(d, out var poly)) continue;
                Vector2 c = Vector2.zero; foreach (var p in poly) c += p; c /= poly.Length;
                var r = UIFactory.Rect("District " + d, mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(c), new Vector2(360f, 30f));
                var t = UIFactory.Text("Name", r, MenuStyle.Spaced(VellmarkMap.DistrictName(d).ToUpperInvariant()), 18, new Color(0.33f, 0.21f, 0.1f, 0.85f));
                t.font = MenuStyle.Display != null ? MenuStyle.Display : t.font; t.raycastTarget = false;
                UIFactory.Fill(t.rectTransform);
                t.gameObject.AddComponent<Outline>().effectColor = new Color(0.98f, 0.93f, 0.8f, 0.6f);
                markers.Add(r.gameObject);
            }
            foreach (var l in VellmarkMap.Landmarks) OutlineLandmark(l);
            // the places townsfolk marked for you
            var s = GameSession.Current;
            if (s != null)
                foreach (var key in new[] { TownTalk.Inn, "guild", TownTalk.QuestPlace, TownTalk.Market, "arena", "smithy", TownTalk.Harbour, "cathedral", "magistracy" })
                {
                    if (!s.Flags.Has(TownTalk.PinPrefix + key)) continue;
                    var at = new Vector2(s.Flags.Number(TownTalk.PinPrefix + key + "_x", 0), s.Flags.Number(TownTalk.PinPrefix + key + "_z", 0));
                    Mark(at, 24f, new Color(0.85f, 0.12f, 0.08f), key == TownTalk.QuestPlace ? "Your errand" : "Marked for you: the " + key);
                }
            // the quests you track in the log (J): a gold mark where each one sends you
            foreach (var q in QuestWaypoint.TrackedHere())
                if (QuestWaypoint.Where(q, out var qat, out var who))
                    Mark(new Vector2(qat.x, qat.z), 28f, new Color(1f, 0.72f, 0.1f), "<color=#FFD040>" + q.Def.title + "</color>" + (string.IsNullOrEmpty(who) ? "" : "\n" + who));
            var n = UIFactory.Rect("North", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, VellmarkChart.Height * scale * 0.5f - 24f), new Vector2(40f, 40f));
            var nt = UIFactory.Text("N", n, "N", 26, MenuStyle.Gold); nt.fontStyle = FontStyle.Bold;
            UIFactory.Fill(nt.rectTransform);
            nt.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.08f, 0.03f, 0.9f);
            markers.Add(n.gameObject);
            heroMark.SetAsLastSibling();
        }

        /// <summary>Up on the map = up on screen: turn the map by the camera's yaw, keep the marks upright.</summary>
        void ApplyRotation()
        {
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            mapRect.localRotation = Quaternion.Euler(0f, 0f, yaw);
            var upright = Quaternion.Euler(0f, 0f, -yaw);
            foreach (var m in markers) if (m != null) m.transform.localRotation = upright;
            heroMark.localRotation = upright;
        }

        /// <summary>The sign under the mouse: what's there, by the chart's own plan (marks first, then buildings, gates, places, districts).</summary>
        void Hover()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            HoverAt(mouse != null ? mouse.position.ReadValue() : (Vector2?)null);
        }

        void HoverAt(Vector2? at)
        {
            string name = null; int hit = -1;
            if (at.HasValue)
            {
                Vector2 screen = at.Value;
                var view = (RectTransform)mapRect.parent;
                if (RectTransformUtility.RectangleContainsScreenPoint(view, screen, null)
                    && RectTransformUtility.ScreenPointToLocalPointInRectangle(mapRect, screen, null, out var local))
                {
                    Vector2 w = local / scale + VellmarkChart.Centre;
                    var hero = Hero.Current;
                    for (int i = spots.Count - 1; i >= 0 && name == null; i--) if (Vector2.Distance(w, spots[i].at) <= spots[i].radius) name = spots[i].name;
                    if (name == null && hero != null && Vector2.Distance(w, new Vector2(hero.transform.position.x, hero.transform.position.z)) <= 26f / scale) name = "<color=#FF6050>You</color>";
                    if (name == null)
                        for (int i = 0; i < VellmarkMap.Landmarks.Length; i++)
                        {
                            var l = VellmarkMap.Landmarks[i];
                            float rad = l.yaw * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                            Vector2 d = w - l.at;
                            float lx = d.x * cs + d.y * sn, ly = -d.x * sn + d.y * cs;   // as VellmarkChart paints it
                            if (Mathf.Abs(lx) <= l.size.x * 0.5f + 2f && Mathf.Abs(ly) <= l.size.y * 0.5f + 2f)
                            {
                                name = "<color=#E8C870>" + l.name + "</color>\n<size=15><color=#B8AC94>" + VellmarkMap.DistrictName(l.district) + "</color></size>";
                                hit = i; break;
                            }
                        }
                    if (name == null)
                        foreach (var g in VellmarkMap.Gates)
                            if (Vector2.Distance(w, g.at) <= 14f) { name = char.ToUpperInvariant(g.id[0]) + g.id.Substring(1) + " Gate"; break; }
                    if (name == null && VellmarkMap.Inside(VellmarkMap.MarketSquare, w)) name = "Market Square";
                    if (name == null && (VellmarkMap.Inside(VellmarkMap.Bay, w) || Vector2.Distance(w, VellmarkMap.Quay) < 25f)) name = "Harbour";
                    if (name == null && VellmarkMap.InWater(w) && !VellmarkMap.Inside(VellmarkMap.Bay, w) && w.x >= VellmarkMap.ShoreX) name = "The river";
                    if (name == null) { var dist = VellmarkMap.DistrictAt(w); if (dist != VellmarkMap.District.None) name = "<color=#B8AC94>" + VellmarkMap.DistrictName(dist) + "</color>"; }
                }
                if (name != null)
                {
                    tip.gameObject.SetActive(true);
                    tipText.text = name;
                    tip.sizeDelta = new Vector2(tipText.preferredWidth + 24f, tipText.preferredHeight + 12f);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(panel, screen, null, out var p);
                    Vector2 half = panel.rect.size * 0.5f;
                    p += new Vector2(18f, -18f);
                    p.x = Mathf.Min(p.x, half.x - tip.sizeDelta.x - 6f); p.y = Mathf.Max(p.y, -half.y + tip.sizeDelta.y + 6f);
                    tip.anchoredPosition = p;
                    tip.SetAsLastSibling();
                }
            }
            if (name == null) tip.gameObject.SetActive(false);
            if (hit != lit)
            {
                if (lit >= 0 && lit < outlineEdges.Count) foreach (var e in outlineEdges[lit]) if (e != null) e.color = EdgeColor;
                if (hit >= 0 && hit < outlineEdges.Count) foreach (var e in outlineEdges[hit]) if (e != null) e.color = EdgeLit;
                lit = hit;
            }
        }

        void Update()
        {
            if (panel == null || !panel.gameObject.activeSelf) return;
            if (VellmarkManager.Current == null) { Close(); return; }
            var hero = Hero.Current;
            if (hero != null) heroMark.anchoredPosition = ToMap(new Vector2(hero.transform.position.x, hero.transform.position.z));
            heroDot.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f));   // a slow pulse
            ApplyRotation();
            Hover();
            // right-click a spot: walk there (MapWalk)
            if (MapWalk.RightClicked(out var click) && MapWalk.Local((RectTransform)mapRect.parent, mapRect, click, out var local))
            {
                Vector2 w = local / scale + VellmarkChart.Centre;
                MapWalk.To(new Vector3(w.x, 0f, w.y));
            }
            GameWindow.HandleEsc();
        }
    }
}
