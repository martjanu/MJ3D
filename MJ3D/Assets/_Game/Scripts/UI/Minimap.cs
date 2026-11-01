using Ashvale.Dungeon;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// A round minimap in the bottom-right corner while the hero holds a map in the off hand (the Map of the
    /// Sunscar, the Hollow map). It turns with the camera (up on the minimap = up on screen) and keeps the hero
    /// in the middle: the painted Sunscar with its places in the desert, the explored cells underground.
    /// Tab still opens the full map.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        const float Diameter = 220f, Margin = 26f;
        const float DesertPixelsPerMetre = 1.25f;   // ~90 m around the hero
        const float CellPixels = 6.5f;              // ~17 cells around the hero underground

        static Minimap instance;
        RectTransform root, spin, desertMap, cave, cityMap;
        const float CityPixelsPerMetre = 1.6f;   // ~70 m around the hero in Vellmark
        RawImage desertImage, caveImage;
        Image heroArrow;
        Text northMark;
        Texture2D caveTex;
        FloorLayout caveLayout;
        int caveFloor = -1;
        float nextCave;
        readonly System.Collections.Generic.List<RectTransform> poiMarks = new System.Collections.Generic.List<RectTransform>();
        bool poisBuilt;
        float nextPoiRefresh;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        /// <summary>On screen now (the compass sits above it then).</summary>
        public static bool Showing => instance != null && instance.root != null && instance.root.gameObject.activeSelf;
        public const float TopEdge = Margin + Diameter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (instance != null) return;
            var go = new GameObject("Minimap");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Minimap>();
        }

        /// <summary>The map item held in the off hand, if any.</summary>
        public static ItemDefinition HeldMap()
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var off = inv != null ? inv.Gear[WornSlot.OffHand] : null;
            if (off == null || off.Definition == null) return null;
            var d = off.Definition;
            return d.revealsMap || d.id == DesertMap.MapItemId || d.id == City.VellmarkChart.MapItemId ? d : null;
        }

        void Awake()
        {
            var canvas = MenuStyle.CreateCanvas("Minimap Canvas", 12, transform);
            root = UIFactory.Rect("Minimap", canvas.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-Margin - Diameter / 2f, Margin + Diameter / 2f), new Vector2(Diameter, Diameter));
            var circle = CircleSprite();
            // gold rim and a dark disc behind everything
            var rim = new GameObject("Rim", typeof(RectTransform)).AddComponent<Image>();
            rim.transform.SetParent(root, false); rim.sprite = circle; rim.color = MenuStyle.GoldLine; rim.raycastTarget = false;
            Stretch(rim.rectTransform, 5f);
            var mask = new GameObject("Mask", typeof(RectTransform)).AddComponent<Image>();
            mask.transform.SetParent(root, false); mask.sprite = circle; mask.color = new Color(0.05f, 0.045f, 0.06f, 1f);
            mask.raycastTarget = true;   // the disc takes the clicks (a right-click on it walks there, not to the ground under it)
            mask.alphaHitTestMinimumThreshold = 0.5f;   // only the round part
            Stretch(mask.rectTransform, 0f);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            spin = UIFactory.Rect("Spin", mask.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Diameter, Diameter));

            desertMap = UIFactory.Rect("Sunscar", spin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * DesertMap.WorldHalfSize * 2f * DesertPixelsPerMetre);
            desertImage = desertMap.gameObject.AddComponent<RawImage>();
            desertImage.texture = Resources.Load<Texture2D>("Maps/Sunscar");
            desertImage.color = desertImage.texture != null ? Color.white : new Color(0.75f, 0.6f, 0.4f);
            desertImage.raycastTarget = false;

            cityMap = UIFactory.Rect("Vellmark", spin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(City.VellmarkChart.Width, City.VellmarkChart.Height) * CityPixelsPerMetre);
            var cityImage = cityMap.gameObject.AddComponent<RawImage>();
            cityImage.raycastTarget = false;
            cityMap.gameObject.SetActive(false);

            cave = UIFactory.Rect("Cave", spin, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            caveImage = cave.gameObject.AddComponent<RawImage>();
            caveImage.raycastTarget = false;

            northMark = UIFactory.Text("N", spin, "N", 18, MenuStyle.Gold);
            northMark.fontStyle = FontStyle.Bold;
            northMark.rectTransform.sizeDelta = new Vector2(24f, 24f);

            heroArrow = new GameObject("Hero", typeof(RectTransform)).AddComponent<Image>();
            heroArrow.transform.SetParent(root, false);
            heroArrow.sprite = Resources.Load<Sprite>("Icons/map_hero");
            heroArrow.color = new Color(1f, 0.3f, 0.22f); heroArrow.raycastTarget = false; heroArrow.preserveAspect = true;
            var hr = heroArrow.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f); hr.sizeDelta = new Vector2(22f, 22f); hr.anchoredPosition = Vector2.zero;

            var hint = UIFactory.Text("Hint", root, "TAB · MAP", 11, new Color(0.9f, 0.82f, 0.62f, 0.8f));
            var tr = hint.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(0.5f, 0f); tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, -6f); tr.sizeDelta = new Vector2(160f, 16f);
            root.gameObject.SetActive(false);
        }

        static void Stretch(RectTransform r, float grow)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(-grow, -grow); r.offsetMax = new Vector2(grow, grow);
        }

        static Sprite CircleSprite()
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = x + 0.5f - N / 2f, dy = y + 0.5f - N / 2f;
                    float a = Mathf.Clamp01(N / 2f - Mathf.Sqrt(dx * dx + dy * dy));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }

        void LateUpdate()
        {
            var hero = Hero.Current;
            bool desert = Desert.DesertManager.Current != null;
            var dm = DungeonManager.Current;
            var held = HeldMap();
            // Vellmark: only the city's own map (2026-10-31)
            bool city = City.VellmarkManager.Current != null && held != null && held.id == City.VellmarkChart.MapItemId;
            bool show = hero != null && held != null && (city || (held.id != City.VellmarkChart.MapItemId && (desert || (dm != null && dm.Layout != null))))
                        && !World.TitleScene.Active && !Cinematics.Cutscene.Active && !DesertMap.IsOpen && !MapWindow.IsOpen && !VellmarkMapWindow.IsOpen
                        && !(World.GameSession.Current != null && World.GameSession.Current.IsTraveling);
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;

            var rig = CameraSystem.IsoCameraRig.Main;
            float yaw = rig != null ? rig.Yaw : 0f;
            spin.localRotation = Quaternion.Euler(0f, 0f, yaw);
            var upright = Quaternion.Euler(0f, 0f, -yaw);
            // the hero arrow points where the hero faces, relative to the camera
            heroArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, yaw - hero.transform.eulerAngles.y);

            desertMap.gameObject.SetActive(desert && !city);
            cave.gameObject.SetActive(!desert && !city);
            cityMap.gameObject.SetActive(city);
            Vector3 p = hero.transform.position;
            if (city)
            {
                var img = cityMap.GetComponent<RawImage>();
                if (img.texture == null) img.texture = City.VellmarkChart.Texture;
                cityMap.anchoredPosition = -(new Vector2(p.x, p.z) - City.VellmarkChart.Centre) * CityPixelsPerMetre;
                northMark.rectTransform.anchoredPosition = Vector2.up * (Diameter * 0.5f - 14f);
            }
            else if (desert)
            {
                Vector2 at = new Vector2(p.x, p.z) * DesertPixelsPerMetre;
                desertMap.anchoredPosition = -at;
                BuildPois();
                foreach (var m in poiMarks) if (m != null) m.localRotation = upright;
                // keep the N at the rim, in the map's north direction
                northMark.rectTransform.anchoredPosition = Vector2.up * (Diameter * 0.5f - 14f);
            }
            else
            {
                DrawCave(dm);
                if (caveLayout != null)
                {
                    float cx = p.x / caveLayout.cellSize, cy = p.z / caveLayout.cellSize;
                    cave.anchoredPosition = new Vector2(-cx * CellPixels, -cy * CellPixels);   // pivot at the floor's corner
                }
                northMark.rectTransform.anchoredPosition = Vector2.up * (Diameter * 0.5f - 14f);
            }
            northMark.rectTransform.localRotation = upright;
            // right-click a spot on the disc: walk there (MapWalk); the disc is centred on the hero
            if (MapWalk.RightClicked(out var click) && MapWalk.Local(root, spin, click, out var local) && local.magnitude <= Diameter * 0.5f)
            {
                float metresPerPixel = city ? 1f / CityPixelsPerMetre : desert ? 1f / DesertPixelsPerMetre : caveLayout != null ? caveLayout.cellSize / CellPixels : 0f;
                if (metresPerPixel > 0f) MapWalk.To(p + new Vector3(local.x, 0f, local.y) * metresPerPixel);
            }
        }

        void BuildPois()
        {
            var dm = Desert.DesertManager.Current;
            if (Time.unscaledTime >= nextPoiRefresh) { poisBuilt = false; nextPoiRefresh = Time.unscaledTime + 5f; }   // newly found places brighten
            if (poisBuilt && poiMarks.Count > 0 && poiMarks[0] != null) return;
            foreach (var m in poiMarks) if (m != null) Destroy(m.gameObject);
            poiMarks.Clear();
            poisBuilt = true;
            if (dm == null) return;
            foreach (var poi in dm.Pois)
            {
                if (poi == null) continue;
                var r = UIFactory.Rect("Poi " + poi.id, desertMap, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(poi.transform.position.x, poi.transform.position.z) * DesertPixelsPerMetre, new Vector2(20f, 20f));
                var im = r.gameObject.AddComponent<Image>();
                im.sprite = Resources.Load<Sprite>("Icons/" + poi.icon); im.raycastTarget = false;
                im.color = poi.Discovered ? new Color(1f, 0.92f, 0.75f) : new Color(0.45f, 0.36f, 0.26f, 0.8f);
                poiMarks.Add(r);
            }
        }

        void OnLevelChange() { poisBuilt = false; caveFloor = -1; caveLayout = null; }

        void OnEnable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += SceneLoaded;
        void OnDisable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded -= SceneLoaded;
        void SceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => OnLevelChange();

        /// <summary>Paint the current floor: explored cells as parchment, the rest faint if the map reveals it.</summary>
        void DrawCave(DungeonManager dm)
        {
            if (dm == null || dm.Layout == null || dm.State == null) return;
            var L = dm.Layout;
            if (caveLayout != L || caveFloor != dm.CurrentFloor || caveTex == null || caveTex.width != L.width || caveTex.height != L.height)
            {
                caveLayout = L; caveFloor = dm.CurrentFloor;
                if (caveTex != null) Destroy(caveTex);
                caveTex = new Texture2D(L.width, L.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                caveImage.texture = caveTex;
                cave.pivot = Vector2.zero;
                cave.sizeDelta = new Vector2(L.width * CellPixels, L.height * CellPixels);
                nextCave = 0f;
            }
            if (Time.unscaledTime < nextCave) return;
            nextCave = Time.unscaledTime + 0.4f;
            var diff = dm.State.Floor(dm.CurrentFloor);
            bool reveals = DungeonManager.HeroHasMap(Hero.Current) && dm.IsHollow;
            var px = new Color32[L.width * L.height];
            Color32 parch = new Color(0.83f, 0.75f, 0.58f), parchDark = new Color(0.66f, 0.57f, 0.42f), ink = new Color(0.26f, 0.19f, 0.12f), faint = new Color(0.83f, 0.75f, 0.58f, 0.22f), none = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < L.height; y++)
                for (int x = 0; x < L.width; x++)
                {
                    int i = y * L.width + x;
                    bool open = L.open[i];
                    if (!diff.explored.Contains(i)) { px[i] = reveals && open ? faint : none; continue; }
                    if (open) px[i] = (x + y) % 7 == 0 ? parchDark : parch;
                    else px[i] = NearOpen(L, x, y) ? ink : none;
                }
            caveTex.SetPixels32(px);
            caveTex.Apply(false);
        }

        static bool NearOpen(FloorLayout L, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= L.width || ny >= L.height) continue;
                    if (L.open[ny * L.width + nx]) return true;
                }
            return false;
        }

        void OnDestroy() { if (caveTex != null) Destroy(caveTex); }
    }
}
