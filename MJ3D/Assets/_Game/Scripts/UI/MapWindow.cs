using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Hollow map (Tab), Gilded Dusk style: all five floors side by side as parchment drawings.
    /// Every cell the hero has been near is drawn (saved per floor); carrying the Hollow map item also
    /// sketches the unexplored rest of each floor faintly. The current floor shows the hero.
    /// Landmark icons appear only once the hero has been near them. Each floor drawing turns with the
    /// camera (Z / X) so up on the map is always the direction the camera looks.
    /// </summary>
    public class MapWindow : MonoBehaviour
    {
        const float W = 1120f, H = 500f, Panel = 196f, Gap = 18f, Top = 110f;
        /// <summary>The miner's chart: one big drawing of the level he's on (the mine's levels are big), the others as a row of labels.</summary>
        const float MineH = 700f, Big = 470f;
        const int FloorCount = 5;

        static readonly Color Parchment = new Color(0.83f, 0.75f, 0.58f);
        static readonly Color ParchmentDark = new Color(0.66f, 0.57f, 0.42f);
        static readonly Color InkLine = new Color(0.26f, 0.19f, 0.12f);
        static readonly Color Unknown = new Color(0f, 0f, 0f, 0f);

        RectTransform root;
        Text title, subtitle, noMap;
        /// <summary>Showing the miner's chart of the old mine (Chapter VIII) instead of the Hollow.</summary>
        bool mine;
        readonly RawImage[] images = new RawImage[FloorCount];
        readonly RectTransform[] pivots = new RectTransform[FloorCount];   // rotates with the camera
        float mapAngle;
        readonly Text[] labels = new Text[FloorCount];
        readonly Image[] frames = new Image[FloorCount], backs = new Image[FloorCount];
        readonly Texture2D[] textures = new Texture2D[FloorCount];
        readonly FloorLayout[] layouts = new FloorLayout[FloorCount];
        int layoutSeed;
        float nextRefresh;

        public static bool IsOpen { get; private set; }

        void Start()
        {
            GameWindow.RegisterPanel(() => this != null && IsOpen, () => { if (this != null) Close(); });
            var canvas = MenuStyle.CreateCanvas("Map Canvas", 26, transform);
            var win = UIFactory.Image("Hollow Map", canvas.transform, MenuStyle.InkSolid, true);
            root = win.rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(W, H);
            root.anchoredPosition = new Vector2(0f, 10f);
            MenuStyle.Frame(root, 0.55f, 7f);

            title = MenuStyle.Label("Title", root, MenuStyle.Spaced("MOSSFANG HOLLOW"), MenuStyle.Display, 24, MenuStyle.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            MenuStyle.At(title, 0f, 22f, W, 36f);
            var close = UIFactory.Button("Close", root, "X", 16, Close);
            MenuStyle.At(close, W - 48f, 22f, 30f, 30f);
            subtitle = MenuStyle.Label("Subtitle", root, "", MenuStyle.BodyItalic, 17, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(subtitle, 0f, 58f, W, 24f);
            MenuStyle.Ornament(root, 40f, 90f, W - 80f, MenuStyle.GoldLine);

            float x0 = (W - (FloorCount * Panel + (FloorCount - 1) * Gap)) / 2f;
            for (int i = 0; i < FloorCount; i++)
            {
                float x = x0 + i * (Panel + Gap);
                frames[i] = UIFactory.Image("Frame " + (i + 1), root, new Color(0.79f, 0.64f, 0.36f, 0.35f));
                MenuStyle.At(frames[i], x - 3f, Top - 3f, Panel + 6f, Panel + 6f);
                var back = backs[i] = UIFactory.Image("Back " + (i + 1), root, new Color(0.02f, 0.02f, 0.035f, 1f));
                MenuStyle.At(back, x, Top, Panel, Panel);
                var pg = new GameObject("Floor Pivot " + (i + 1), typeof(RectTransform));
                pg.transform.SetParent(root, false);
                pivots[i] = (RectTransform)pg.transform;
                pivots[i].anchorMin = pivots[i].anchorMax = new Vector2(0f, 1f);
                pivots[i].pivot = new Vector2(0.5f, 0.5f);
                pivots[i].sizeDelta = new Vector2(Panel, Panel);
                pivots[i].anchoredPosition = new Vector2(x + Panel / 2f, -(Top + Panel / 2f));
                var go = new GameObject("Floor " + (i + 1), typeof(RectTransform));
                go.transform.SetParent(pivots[i], false);
                images[i] = go.AddComponent<RawImage>();
                images[i].raycastTarget = false;
                var irt = images[i].rectTransform;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(Panel, Panel);
                irt.anchoredPosition = Vector2.zero;
                labels[i] = MenuStyle.Label("Label " + (i + 1), root, "", MenuStyle.Display, 14, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
                MenuStyle.At(labels[i], x, Top + Panel + 8f, Panel, 22f);
            }

            noMap = MenuStyle.Label("NoMap", root, "Only the places you have walked are drawn. The trader in Ashvale sells a map of the whole Hollow.", MenuStyle.BodyItalic, 17, MenuStyle.TextMuted, TextAnchor.MiddleCenter);
            MenuStyle.At(noMap, 0f, Top + Panel + 40f, W, 30f);

            var hint = MenuStyle.KeyHint(root, "TAB", "CLOSE");
            hint.anchorMin = hint.anchorMax = new Vector2(1f, 0f);
            hint.pivot = new Vector2(1f, 0f);
            hint.anchoredPosition = new Vector2(-24f, 18f);

            root.gameObject.SetActive(false);
        }

        void Update()
        {
            if (root == null) return;
            if (GameInput.MapPressed)
            {
                if (IsOpen) Close();
                else if (DungeonManager.Current != null && DungeonManager.Current.IsMine)
                {
                    if (Mountain.MineChart.Carried(Hero.Current)) Open();
                    else UIMessageEvent.Show("Nobody ever mapped these tunnels for the likes of you. Sefa, the gear-maker in Emberfall, can make you a miner's chart to draw on.");
                }
                else if ((DungeonManager.Current != null && DungeonManager.Current.IsHold) || Ghost.GhostShipManager.Current != null) HoldChartWindow.ToggleBook();   // Chapter IV: the Hold Chart
                else if (DungeonManager.Current != null && !DungeonManager.Current.IsHollow) UIMessageEvent.Show("No map was ever drawn of " + DungeonManager.Current.regionName + ". Keep your wits about you.");
                else if (DungeonManager.Current != null) Open();
                else if (Desert.DesertManager.Current != null) DesertMap.Toggle();
                else if (Coast.CoastManager.Current != null) SketchMap.Toggle();
                else if (Wildwood.WildwoodManager.Current != null) NyxMap.Toggle();
                else if (Voyage.VoyageManager.Current != null) WorldMap.Toggle();
                else if (City.VellmarkManager.Current != null) VellmarkMapWindow.Toggle();   // the Map of Vellmark (2026-10-31)
                else if (Mountain.GreyspineManager.Current != null) GreyspineMap.Toggle();   // Maren's map of the Greyspine (2026-11-16)
                else if (Canopy.CanopyManager.Current != null) KipMap.Toggle();   // Kip's map of the canopy (2026-11-27)
                else if (Mountain.CavesManager.Current != null) UIMessageEvent.Show("Nobody has ever been down here to draw a map. Follow the water.");
                else UIMessageEvent.Show("The map only makes sense underground.");
            }
            else if (IsOpen) GameWindow.HandleEsc();
            if (IsOpen && Time.unscaledTime >= nextRefresh) Refresh();
            if (IsOpen) ApplyRotation();
            if (IsOpen && DungeonManager.Current == null) Close();
            if (IsOpen && MapWalk.RightClicked(out var click)) WalkTo(click);
        }

        /// <summary>Right-click on the floor he's on: walk there (MapWalk). Another floor's drawing only says so.</summary>
        void WalkTo(Vector2 screen)
        {
            int cur = DungeonManager.Current.CurrentFloor - 1;
            for (int i = 0; i < FloorCount; i++)
            {
                var img = images[i];
                if (img == null || !img.gameObject.activeInHierarchy || layouts[i] == null) continue;
                if (!MapWalk.Local(backs[i] != null ? backs[i].rectTransform : null, img.rectTransform, screen, out var local)) continue;
                var size = img.rectTransform.rect.size;
                float u = local.x / size.x + 0.5f, v = local.y / size.y + 0.5f;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                if (i != cur) { UIMessageEvent.Show("That's another floor. Find the stairs."); return; }
                var L = layouts[i];
                MapWalk.To(new Vector3(u * L.width * L.cellSize, 0f, v * L.height * L.cellSize));
                return;
            }
        }

        public void Open()
        {
            IsOpen = true;
            mine = DungeonManager.Current != null && DungeonManager.Current.IsMine;
            title.text = MenuStyle.Spaced(mine ? "THE OLD MINE" : "MOSSFANG HOLLOW");
            Arrange();
            root.gameObject.SetActive(true);
            Refresh();
            ApplyRotation();
        }

        /// <summary>The Hollow: five panels side by side. The chart: the current level big in the middle, the rest only labels.</summary>
        void Arrange()
        {
            int cur = DungeonManager.Current != null ? DungeonManager.Current.CurrentFloor - 1 : 0;
            root.sizeDelta = new Vector2(W, mine ? MineH : H);
            float x0 = (W - (FloorCount * Panel + (FloorCount - 1) * Gap)) / 2f;
            for (int i = 0; i < FloorCount; i++)
            {
                float x = x0 + i * (Panel + Gap);
                bool show = !mine || i == cur;
                float size = PanelOf(i), px = mine ? (W - Big) / 2f : x;
                frames[i].gameObject.SetActive(show); backs[i].gameObject.SetActive(show); pivots[i].gameObject.SetActive(show);
                if (!show) { MenuStyle.At(labels[i], x, Top + Big + 14f, Panel, 22f); continue; }
                MenuStyle.At(frames[i], px - 3f, Top - 3f, size + 6f, size + 6f);
                MenuStyle.At(backs[i], px, Top, size, size);
                pivots[i].sizeDelta = new Vector2(size, size);
                pivots[i].anchoredPosition = new Vector2(px + size / 2f, -(Top + size / 2f));
                MenuStyle.At(labels[i], x, Top + size + (mine ? 14f : 8f), Panel, 22f);
            }
            MenuStyle.At(noMap, 0f, Top + Panel + 40f, W, 30f);
        }

        float PanelOf(int i) => mine && DungeonManager.Current != null && i == DungeonManager.Current.CurrentFloor - 1 ? Big : Panel;

        public void Close()
        {
            IsOpen = false;
            root.gameObject.SetActive(false);
        }

        void Refresh()
        {
            nextRefresh = Time.unscaledTime + 0.5f;
            var dm = DungeonManager.Current;
            var s = GameSession.Current;
            if (dm == null || s == null || dm.Layout == null) return;
            var state = mine ? dm.State : s.Dungeon;
            if (state == null) return;
            bool hasMap = !mine && DungeonManager.HeroHasMap(Hero.Current);   // the chart has only what he drew
            noMap.gameObject.SetActive(!mine && !hasMap);
            EnsureLayouts(dm, state);

            int totalSeen = 0, totalOpen = 0;
            iconsUsed = 0; heroIndex = -1;
            for (int i = 0; i < FloorCount; i++)
            {
                var L = layouts[i];
                var diff = mine ? Mountain.MineChart.Of(s, state.MasterSeed).Floor(i + 1) : s.Dungeon.Floor(i + 1);
                bool current = dm.CurrentFloor == i + 1;
                int seen = Draw(i, L, diff, current ? Hero.Current : null, hasMap);
                int open = L.OpenCount;
                totalSeen += seen; totalOpen += open;
                int pct = open > 0 ? Mathf.RoundToInt(100f * seen / open) : 0;
                labels[i].text = MenuStyle.Spaced((mine ? "LEVEL " : "FLOOR ") + (i + 1)) + "  ·  " + pct + "%";
                labels[i].color = current ? MenuStyle.Gold : MenuStyle.TextSoft;
                frames[i].color = current ? new Color(0.91f, 0.79f, 0.54f, 0.9f) : new Color(0.79f, 0.64f, 0.36f, 0.3f);
            }
            HideUnusedIcons();
            PlaceHeroIcon();
            subtitle.text = (mine ? "Level " : "Floor ") + dm.CurrentFloor + "  ·  " + Mathf.RoundToInt(100f * totalSeen / Mathf.Max(1, totalOpen))
                          + (mine ? "% of the old mine drawn on your chart" : "% of the Hollow explored");
        }

        void EnsureLayouts(DungeonManager dm, DungeonState state)
        {
            if (layoutSeed != state.MasterSeed || layouts[0] == null) Generate(dm, state);
            for (int f = 1; f <= FloorCount; f++)
            {
                var L = layouts[f - 1];
                // keep the aspect: letterbox inside the square panel (the chart's current level is drawn big)
                float aspect = (float)L.width / L.height;
                var rt = images[f - 1].rectTransform;
                float pan = PanelOf(f - 1);
                rt.sizeDelta = aspect >= 1f ? new Vector2(pan, pan / aspect) : new Vector2(pan * aspect, pan);
                rt.anchoredPosition = Vector2.zero;
            }
        }

        void Generate(DungeonManager dm, DungeonState state)
        {
            layoutSeed = state.MasterSeed;
            for (int f = 1; f <= FloorCount; f++)
            {
                layouts[f - 1] = mine ? dm.GeneratedLayout(f)
                    : f == DungeonManager.BossFloorNumber
                    ? BossFloor.Build(dm.Config)
                    : CaveGenerator.Generate(dm.Config, state.MasterSeed, f, state.SafeZoneFloors.Contains(f));
                var L = layouts[f - 1];
                if (textures[f - 1] != null) Destroy(textures[f - 1]);
                textures[f - 1] = new Texture2D(L.width, L.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                images[f - 1].texture = textures[f - 1];
            }
        }

        /// <summary>Paint one floor; returns how many open cells are explored.</summary>
        int Draw(int index, FloorLayout L, FloorDiff diff, Hero hero, bool hasMap)
        {
            var tex = textures[index];
            var px = new Color32[L.width * L.height];
            int seen = 0;
            {
                for (int y = 0; y < L.height; y++)
                    for (int x = 0; x < L.width; x++)
                    {
                        int i = y * L.width + x;
                        if (!diff.explored.Contains(i))
                        {
                            // the bought map sketches the rest of the floor faintly
                            px[i] = hasMap && L.open[i] ? new Color(0.83f, 0.75f, 0.58f, 0.22f) : Unknown;
                            continue;
                        }
                        if (L.open[i]) { px[i] = (x + y) % 7 == 0 ? ParchmentDark : Parchment; seen++; }
                        else px[i] = NearOpen(L, x, y) ? InkLine : Unknown;
                    }
                PlaceIcons(index, L, diff, hasMap);
            }
            if (hero != null)
            {
                var c = new Vector2Int(Mathf.FloorToInt(hero.transform.position.x / L.cellSize), Mathf.FloorToInt(hero.transform.position.z / L.cellSize));
                heroIndex = index; heroCell = c;   // drawn as an icon on top of everything after the floors
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            return seen;
        }

        // ---------------- icons: portal, stairs, doors, safe zones ----------------

        const float IconSize = 18f;
        readonly List<Image> iconPool = new List<Image>();
        int iconsUsed;
        static Sprite sStairsUp, sStairsDown, sDoor, sSafe, sPortal, sKey, sHero, sChest;
        int heroIndex = -1; Vector2Int heroCell;
        Image heroIcon;

        static Sprite Icon(ref Sprite cache, string name) => cache != null ? cache : (cache = Resources.Load<Sprite>("Icons/" + name));

        void PlaceIcons(int index, FloorLayout L, FloorDiff diff, bool hasMap)
        {
            // a landmark is marked once the hero has been near it (its cell is in the explored set)
            bool Known(Vector2Int c) => L.InBounds(c.x, c.y) && diff.explored.Contains(c.y * L.width + c.x);
            int floor = index + 1;
            // the stairs are marked where you use them: in front of a stairway set into the wall, or on loose stairs
            var up = L.UpStand; var dn = L.DownStand;
            // once he has set foot on a level, where he came in is on the map; the way on only once he has been to it
            // (the user, 2026-11-19)
            bool been = diff.explored.Count > 0;
            if (L.InBounds(up.x, up.y) && (been || Known(up)))
            {
                if (floor == 1) AddIcon(index, L, up, Icon(ref sPortal, "map_portal"), new Color(0.78f, 0.62f, 1f));   // the way out to Ashvale
                else AddIcon(index, L, up, Icon(ref sStairsUp, "map_stairs_up"), new Color(0.55f, 0.75f, 1f));
            }
            if (floor < FloorCount && L.InBounds(dn.x, dn.y) && L.stairsDown != L.stairsUp && Known(dn))   // (the way on only once he's reached it: the user, 2026-11-19)
                AddIcon(index, L, dn, Icon(ref sStairsDown, "map_stairs_down"), new Color(0.5f, 0.95f, 0.6f));
            if (mine) return;   // the chart: only the way up and down (what was in the chests changes every trip)
            foreach (var d in L.doors)
                if (!diff.openedDoors.Contains(d.id) && Known(d.cell))
                    AddIcon(index, L, d.cell, Icon(ref sDoor, "map_door"), new Color(1f, 0.8f, 0.4f));
            foreach (var k in L.keys)
                if (!diff.takenKeys.Contains(k.id) && Known(k.cell))
                    AddIcon(index, L, k.cell, Icon(ref sKey, "item_dungeon_key"), new Color(1f, 0.9f, 0.35f));
            // chests the hero has been near and hasn't opened yet
            foreach (var c in L.chests)
                if (Known(c.cell) && !diff.lootedChests.Contains(c.id) && !diff.chestLeft.ContainsKey(c.id))
                    AddIcon(index, L, c.cell, Icon(ref sChest, "map_chest"), new Color(0.95f, 0.7f, 0.3f));
            if (L.HasSafeZone && Known(L.safeZoneCell))
                AddIcon(index, L, L.safeZoneCell, Icon(ref sSafe, "map_safe_zone"), new Color(1f, 0.6f, 0.3f));
        }

        void AddIcon(int index, FloorLayout L, Vector2Int cell, Sprite sprite, Color color)
        {
            if (sprite == null) return;
            Image img;
            if (iconsUsed < iconPool.Count) img = iconPool[iconsUsed];
            else
            {
                img = UIFactory.Image("Map Icon", root, Color.white);
                img.raycastTarget = false; img.preserveAspect = true;
                var r0 = img.rectTransform;
                r0.anchorMin = r0.anchorMax = new Vector2(0f, 1f); r0.pivot = new Vector2(0.5f, 0.5f);
                r0.sizeDelta = new Vector2(IconSize, IconSize);
                iconPool.Add(img);
            }
            iconsUsed++;
            img.gameObject.SetActive(true);
            img.sprite = sprite; img.color = color;
            if (img.transform.parent != pivots[index]) img.transform.SetParent(pivots[index], false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = CellToLocal(index, L, cell);
            img.transform.SetAsLastSibling();
        }

        void PlaceHeroIcon()
        {
            if (heroIcon == null)
            {
                heroIcon = UIFactory.Image("You Are Here", root, Color.white);
                heroIcon.raycastTarget = false; heroIcon.preserveAspect = true;
                var r0 = heroIcon.rectTransform;
                r0.pivot = new Vector2(0.5f, 0.15f);
                r0.sizeDelta = new Vector2(24f, 24f);
            }
            bool show = heroIndex >= 0 && layouts[heroIndex] != null && Icon(ref sHero, "map_hero") != null;
            heroIcon.gameObject.SetActive(show);
            if (!show) return;
            var L = layouts[heroIndex];
            heroIcon.sprite = sHero;
            heroIcon.color = new Color(1f, 0.35f, 0.25f);
            if (heroIcon.transform.parent != pivots[heroIndex]) heroIcon.transform.SetParent(pivots[heroIndex], false);
            heroIcon.rectTransform.anchorMin = heroIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            heroIcon.rectTransform.anchoredPosition = CellToLocal(heroIndex, L, heroCell);
            heroIcon.transform.SetAsLastSibling();
        }

        /// <summary>Cell centre in the floor pivot's local space (texture row 0 is the bottom).</summary>
        Vector2 CellToLocal(int index, FloorLayout L, Vector2Int cell)
        {
            var size = images[index].rectTransform.sizeDelta;
            float u = (cell.x + 0.5f) / L.width, v = (cell.y + 0.5f) / L.height;
            return new Vector2((u - 0.5f) * size.x, (v - 0.5f) * size.y);
        }

        /// <summary>
        /// Turn every floor drawing so the camera's forward points up (world +Z is up at yaw 0), shrink it so
        /// the turned drawing still fits its square panel, and keep icons upright and full size.
        /// </summary>
        void ApplyRotation()
        {
            var rig = CameraSystem.IsoCameraRig.Main;
            mapAngle = rig != null ? rig.Yaw : 0f;
            float rad = mapAngle * Mathf.Deg2Rad, c = Mathf.Abs(Mathf.Cos(rad)), s = Mathf.Abs(Mathf.Sin(rad));
            for (int i = 0; i < FloorCount; i++)
            {
                if (pivots[i] == null) continue;
                var size = images[i].rectTransform.sizeDelta;
                float bw = size.x * c + size.y * s, bh = size.x * s + size.y * c;
                float pan = PanelOf(i);
                float k = Mathf.Min(1f, pan / Mathf.Max(1f, bw), pan / Mathf.Max(1f, bh));
                pivots[i].localRotation = Quaternion.Euler(0f, 0f, mapAngle);
                pivots[i].localScale = new Vector3(k, k, 1f);
                var upright = Quaternion.Euler(0f, 0f, -mapAngle);
                var inv = new Vector3(1f / k, 1f / k, 1f);
                foreach (Transform child in pivots[i])
                {
                    if (child == images[i].transform) continue;
                    child.localRotation = upright;
                    child.localScale = inv;
                }
            }
        }

        void HideUnusedIcons()
        {
            for (int i = iconsUsed; i < iconPool.Count; i++) iconPool[i].gameObject.SetActive(false);
        }

        static bool NearOpen(FloorLayout L, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (L.IsOpen(x + dx, y + dy)) return true;
            return false;
        }

        static void Mark(Color32[] px, FloorLayout L, Vector2Int c, Color color, int r)
        {
            for (int y = c.y - r; y <= c.y + r; y++)
                for (int x = c.x - r; x <= c.x + r; x++)
                    if (L.InBounds(x, y)) px[y * L.width + x] = color;
        }

        void OnDestroy() { foreach (var t in textures) if (t != null) Destroy(t); }
    }
}
