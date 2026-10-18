using Ashvale.Desert;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Sunscar world map (Tab in the desert, needs the map bought in the village): a painted overview of the
    /// dunes with the places you have discovered marked and named, and a red marker for you. North is up.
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
            mapRect = UIFactory.Rect("Map", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(Size, Size));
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
                    if (p == null || !p.Discovered) continue;
                    var r = UIFactory.Rect("Poi " + p.id, mapRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToMap(p.transform.position), new Vector2(30f, 30f));
                    var im = r.gameObject.AddComponent<Image>(); im.sprite = Resources.Load<Sprite>("Icons/" + p.icon); im.color = new Color(1f, 0.92f, 0.75f);
                    var t = UIFactory.Text("Name", r, p.displayName, 15, new Color(0.2f, 0.12f, 0.06f));
                    var tr = t.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 1f);
                    tr.anchoredPosition = new Vector2(0f, -2f); tr.sizeDelta = new Vector2(200f, 22f);
                    t.fontStyle = FontStyle.Bold;
                    markers.Add(r.gameObject);
                }
            heroMark.SetAsLastSibling();
        }

        void Update()
        {
            if (panel == null || !panel.gameObject.activeSelf) return;
            if (DesertManager.Current == null) { Close(); return; }
            var hero = Hero.Current;
            if (hero != null) heroMark.anchoredPosition = ToMap(hero.transform.position);
            if (Core.GameInput.PausePressed && !GameWindow.EscConsumedThisFrame) { GameWindow.ConsumeEsc(); Close(); }
        }
    }
}
