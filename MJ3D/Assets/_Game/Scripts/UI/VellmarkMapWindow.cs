using Ashvale.City;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Map of Vellmark (Tab in the city, once you've bought it at Hob Pennywort's stall): the painted chart
    /// (<see cref="VellmarkChart"/>) with every landmark and district named, a red marker for you, and the places the
    /// townsfolk marked for you (<see cref="TownTalk"/>) as red pins. It turns with the camera like the Sunscar map.
    /// Builds its own overlay canvas in the Gilded Dusk style.
    /// </summary>
    public class VellmarkMapWindow : MonoBehaviour
    {
        const float ViewW = 1100f, ViewH = 760f;

        static VellmarkMapWindow instance;
        RectTransform panel, mapRect, heroMark;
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
            heroMark = UIFactory.Rect("Hero", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
            var hi = heroMark.gameObject.AddComponent<Image>();
            hi.sprite = Resources.Load<Sprite>("Icons/map_hero"); hi.color = new Color(1f, 0.25f, 0.2f); hi.raycastTarget = false;
            var hint = UIFactory.Text("Hint", panel, "Tab · close        red pins: places people marked for you", 14, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(700f, 24f);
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

        void Label(string text, Vector2 at, int size, Color color, bool bold, float dot)
        {
            var r = UIFactory.Rect("Label " + text, mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(at), new Vector2(10f, 10f));
            if (dot > 0f)
            {
                var d = UIFactory.Image("Dot", r, color); d.raycastTarget = false;
                d.sprite = Resources.Load<Sprite>("Icons/map_hero");
                var dr = d.rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f); dr.sizeDelta = new Vector2(dot, dot); dr.anchoredPosition = Vector2.zero;
            }
            var t = UIFactory.Text("Name", r, text, size, color);
            var tr = t.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0.5f); tr.pivot = new Vector2(0.5f, dot > 0f ? 1f : 0.5f);
            tr.anchoredPosition = new Vector2(0f, dot > 0f ? -dot * 0.5f : 0f); tr.sizeDelta = new Vector2(260f, 22f);
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Italic; t.raycastTarget = false;
            markers.Add(r.gameObject);
        }

        void Refresh()
        {
            foreach (var m in markers) if (m != null) Destroy(m);
            markers.Clear();
            var ink = new Color(0.22f, 0.13f, 0.06f);
            foreach (VellmarkMap.District d in System.Enum.GetValues(typeof(VellmarkMap.District)))
            {
                if (d == VellmarkMap.District.None || !VellmarkMap.Districts.TryGetValue(d, out var poly)) continue;
                Vector2 c = Vector2.zero; foreach (var p in poly) c += p; c /= poly.Length;
                Label(VellmarkMap.DistrictName(d).ToUpperInvariant(), c, 15, new Color(0.35f, 0.24f, 0.14f, 0.75f), false, 0f);
            }
            foreach (var l in VellmarkMap.Landmarks) Label(l.name, l.at, 13, ink, true, 8f);
            Label("Market Square", VellmarkMap.MarketSquare[0] * 0.5f + VellmarkMap.Statue * 0.5f, 13, ink, true, 0f);
            Label("Harbour", VellmarkMap.Quay + new Vector2(-30f, 22f), 14, ink, true, 0f);
            foreach (var g in VellmarkMap.Gates) Label(char.ToUpperInvariant(g.id[0]) + g.id.Substring(1) + " Gate", g.at, 12, ink, true, 6f);
            // the places townsfolk marked for you
            var s = GameSession.Current;
            if (s != null)
                foreach (var key in new[] { TownTalk.Inn, "guild", TownTalk.QuestPlace, TownTalk.Market, "arena", "smithy", TownTalk.Harbour, "cathedral", "magistracy" })
                {
                    if (!s.Flags.Has(TownTalk.PinPrefix + key)) continue;
                    var at = new Vector2(s.Flags.Number(TownTalk.PinPrefix + key + "_x", 0), s.Flags.Number(TownTalk.PinPrefix + key + "_z", 0));
                    Label(key == TownTalk.QuestPlace ? "Your errand" : "", at, 14, new Color(0.85f, 0.12f, 0.08f), true, 22f);
                }
            var n = UIFactory.Rect("North", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, VellmarkChart.Height * scale * 0.5f - 24f), new Vector2(40f, 40f));
            var nt = UIFactory.Text("N", n, "N", 26, MenuStyle.Gold); nt.fontStyle = FontStyle.Bold;
            UIFactory.Fill(nt.rectTransform);
            nt.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.08f, 0.03f, 0.9f);
            markers.Add(n.gameObject);
            heroMark.SetAsLastSibling();
        }

        /// <summary>Up on the map = up on screen: turn the map by the camera's yaw, keep names upright.</summary>
        void ApplyRotation()
        {
            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            mapRect.localRotation = Quaternion.Euler(0f, 0f, yaw);
            var upright = Quaternion.Euler(0f, 0f, -yaw);
            foreach (var m in markers) if (m != null) m.transform.localRotation = upright;
            heroMark.localRotation = upright;
        }

        void Update()
        {
            if (panel == null || !panel.gameObject.activeSelf) return;
            if (VellmarkManager.Current == null) { Close(); return; }
            var hero = Hero.Current;
            if (hero != null) heroMark.anchoredPosition = ToMap(new Vector2(hero.transform.position.x, hero.transform.position.z));
            ApplyRotation();
            GameWindow.HandleEsc();
        }
    }
}
