using Ashvale.Desert;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Sunscar world map (Tab in the desert, needs the map Pell always sells in the village): a painted overview
    /// of the dunes with every place marked — bright once you've been there, faded with a "?" until then — and a red
    /// marker for you. It turns with the camera: up on the map is up on screen (the gold N shows north).
    /// Builds its own overlay canvas in the Gilded Dusk style.
    /// </summary>
    public class DesertMap : MonoBehaviour
    {
        public const string MapItemId = "item_sunscar_map";
        public const float WorldHalfSize = 320f;
        const float Size = 760f;

        static DesertMap instance;
        RectTransform panel, mapRect, heroMark;
        RawImage image;
        Text title, hint;
        readonly System.Collections.Generic.List<GameObject> markers = new System.Collections.Generic.List<GameObject>();
        public static bool IsOpen => instance != null && instance.panel != null && instance.panel.gameObject.activeSelf;

        public static void Toggle()
        {
            if (instance == null)
            {
                var go = new GameObject("Desert Map");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<DesertMap>();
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
            foreach (var it in inv.AllItems()) if (it.Definition.id == MapItemId) return true;
            return false;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size + 60f, Size + 120f));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            title = UIFactory.Text("Title", panel, MenuStyle.Spaced("THE SUNSCAR"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 10f, Size + 60f, 40f);
            // a square window onto the map; the map itself turns inside it with the camera
            var view = UIFactory.Rect("View", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(Size, Size));
            var viewBg = view.gameObject.AddComponent<Image>(); viewBg.color = new Color(0.72f, 0.58f, 0.38f);
            view.gameObject.AddComponent<RectMask2D>();
            mapRect = UIFactory.Rect("Map", view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size, Size));
            image = mapRect.gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Maps/Sunscar");
            image.color = image.texture != null ? Color.white : new Color(0.75f, 0.6f, 0.4f);
            heroMark = UIFactory.Rect("Hero", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
            var hi = heroMark.gameObject.AddComponent<Image>();
            hi.sprite = Resources.Load<Sprite>("Icons/map_hero"); hi.color = new Color(1f, 0.25f, 0.2f);
            hint = UIFactory.Text("Hint", panel, "Tab · close", 14, new Color(0.85f, 0.8f, 0.7f, 0.8f));
            var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 12f); hr.sizeDelta = new Vector2(400f, 24f);
            panel.gameObject.SetActive(false);
        }

        void Open()
        {
            if (!HeroHasMap()) { Core.UIMessageEvent.Show("You don't have a map of the Sunscar. Someone in the village might sell one."); return; }
            panel.gameObject.SetActive(true);
            Refresh();
        }

        void Close() { panel.gameObject.SetActive(false); }

        Vector2 ToMap(Vector3 world) => new Vector2(world.x / (WorldHalfSize * 2f) * Size, world.z / (WorldHalfSize * 2f) * Size);

        void Refresh()
        {
            foreach (var m in markers) if (m != null) Destroy(m);
            markers.Clear();
            var dm = DesertManager.Current;
            if (dm != null)
                foreach (var p in dm.Pois)
                {
                    if (p == null) continue;
                    // Pell's map shows every place; the ones you've seen yourself are bright, the rest faded ("?")
                    bool seen = p.Discovered;
                    var r = UIFactory.Rect("Poi " + p.id, mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(p.transform.position), new Vector2(30f, 30f));
                    var im = r.gameObject.AddComponent<Image>(); im.sprite = Resources.Load<Sprite>("Icons/" + p.icon);
                    im.color = seen ? new Color(1f, 0.92f, 0.75f) : new Color(0.45f, 0.36f, 0.26f, 0.75f);
                    var t = UIFactory.Text("Name", r, seen ? p.displayName : p.displayName + " ?", 15, seen ? new Color(0.2f, 0.12f, 0.06f) : new Color(0.3f, 0.2f, 0.12f, 0.7f));
                    var tr = t.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 1f);
                    tr.anchoredPosition = new Vector2(0f, -2f); tr.sizeDelta = new Vector2(200f, 22f);
                    t.fontStyle = FontStyle.Bold;
                    markers.Add(r.gameObject);
                }
            var n = UIFactory.Rect("North", mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, Size * 0.5f - 24f), new Vector2(40f, 40f));
            var nt = UIFactory.Text("N", n, "N", 26, MenuStyle.Gold); nt.fontStyle = FontStyle.Bold;
            UIFactory.Fill(nt.rectTransform);
            nt.gameObject.AddComponent<Outline>().effectColor = new Color(0.15f, 0.08f, 0.03f, 0.9f);
            markers.Add(n.gameObject);
            heroMark.SetAsLastSibling();
        }

        /// <summary>Up on the map = up on screen: turn the map by the camera's yaw, keep icons and names upright.</summary>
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
            if (DesertManager.Current == null) { Close(); return; }
            var hero = Hero.Current;
            if (hero != null) heroMark.anchoredPosition = ToMap(hero.transform.position);
            ApplyRotation();
            // right-click a spot: walk there (MapWalk)
            if (MapWalk.RightClicked(out var click) && MapWalk.Local((RectTransform)mapRect.parent, mapRect, click, out var local))
                MapWalk.To(new Vector3(local.x / Size * WorldHalfSize * 2f, 0f, local.y / Size * WorldHalfSize * 2f));
            GameWindow.HandleEsc();
        }
    }
}
