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
    /// Only cells seen while carrying the map item are drawn; the current floor shows the hero.
    /// </summary>
    public class MapWindow : MonoBehaviour
    {
        const float W = 1120f, H = 500f, Panel = 196f, Gap = 18f, Top = 110f;
        const int FloorCount = 5;

        static readonly Color Parchment = new Color(0.83f, 0.75f, 0.58f);
        static readonly Color ParchmentDark = new Color(0.66f, 0.57f, 0.42f);
        static readonly Color InkLine = new Color(0.26f, 0.19f, 0.12f);
        static readonly Color Unknown = new Color(0f, 0f, 0f, 0f);

        RectTransform root;
        Text subtitle, noMap;
        readonly RawImage[] images = new RawImage[FloorCount];
        readonly Text[] labels = new Text[FloorCount];
        readonly Image[] frames = new Image[FloorCount];
        readonly Texture2D[] textures = new Texture2D[FloorCount];
        readonly FloorLayout[] layouts = new FloorLayout[FloorCount];
        int layoutSeed;
        float nextRefresh;

        public static bool IsOpen { get; private set; }

        void Start()
        {
            var canvas = MenuStyle.CreateCanvas("Map Canvas", 26, transform);
            var win = UIFactory.Image("Hollow Map", canvas.transform, MenuStyle.InkSolid, true);
            root = win.rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(W, H);
            root.anchoredPosition = new Vector2(0f, 10f);
            MenuStyle.Frame(root, 0.55f, 7f);

            var title = MenuStyle.Label("Title", root, MenuStyle.Spaced("MOSSFANG HOLLOW"), MenuStyle.Display, 24, MenuStyle.Gold, TextAnchor.MiddleCenter);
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
                var back = UIFactory.Image("Back " + (i + 1), root, new Color(0.02f, 0.02f, 0.035f, 1f));
                MenuStyle.At(back, x, Top, Panel, Panel);
                var go = new GameObject("Floor " + (i + 1), typeof(RectTransform));
                go.transform.SetParent(root, false);
                images[i] = go.AddComponent<RawImage>();
                images[i].raycastTarget = false;
                MenuStyle.At(images[i], x, Top, Panel, Panel);
                labels[i] = MenuStyle.Label("Label " + (i + 1), root, "", MenuStyle.Display, 14, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
                MenuStyle.At(labels[i], x, Top + Panel + 8f, Panel, 22f);
            }

            noMap = MenuStyle.Label("NoMap", root, "You carry no map of the Hollow. The trader in Ashvale sells one.", MenuStyle.BodyItalic, 20, MenuStyle.TextMuted, TextAnchor.MiddleCenter);
            MenuStyle.At(noMap, 0f, Top + Panel / 2f - 20f, W, 40f);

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
                else if (DungeonManager.Current != null) Open();
                else UIMessageEvent.Show("The map only makes sense underground.");
            }
            else if (IsOpen && GameInput.PausePressed && !GameWindow.EscConsumedThisFrame) { GameWindow.ConsumeEsc(); Close(); }
            if (IsOpen && Time.unscaledTime >= nextRefresh) Refresh();
            if (IsOpen && DungeonManager.Current == null) Close();
        }

        public void Open()
        {
            IsOpen = true;
            root.gameObject.SetActive(true);
            Refresh();
        }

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
            if (dm == null || s == null || s.Dungeon == null || dm.Layout == null) return;
            bool hasMap = DungeonManager.HeroHasMap(Hero.Current);
            noMap.gameObject.SetActive(!hasMap);
            EnsureLayouts(dm, s.Dungeon);

            int totalSeen = 0, totalOpen = 0;
            for (int i = 0; i < FloorCount; i++)
            {
                var L = layouts[i];
                var diff = s.Dungeon.Floor(i + 1);
                bool current = dm.CurrentFloor == i + 1;
                int seen = Draw(i, L, diff, current ? Hero.Current : null, hasMap);
                int open = L.OpenCount;
                totalSeen += seen; totalOpen += open;
                int pct = open > 0 ? Mathf.RoundToInt(100f * seen / open) : 0;
                labels[i].text = MenuStyle.Spaced("FLOOR " + (i + 1)) + (hasMap ? "  ·  " + pct + "%" : "");
                labels[i].color = current ? MenuStyle.Gold : MenuStyle.TextSoft;
                frames[i].color = current ? new Color(0.91f, 0.79f, 0.54f, 0.9f) : new Color(0.79f, 0.64f, 0.36f, 0.3f);
            }
            subtitle.text = hasMap
                ? "Floor " + dm.CurrentFloor + "  ·  " + Mathf.RoundToInt(100f * totalSeen / Mathf.Max(1, totalOpen)) + "% of the Hollow charted"
                : "Floor " + dm.CurrentFloor;
        }

        void EnsureLayouts(DungeonManager dm, DungeonState state)
        {
            if (layoutSeed == state.MasterSeed && layouts[0] != null) return;
            layoutSeed = state.MasterSeed;
            for (int f = 1; f <= FloorCount; f++)
            {
                layouts[f - 1] = f == DungeonManager.BossFloorNumber
                    ? BossFloor.Build(dm.Config)
                    : CaveGenerator.Generate(dm.Config, state.MasterSeed, f, state.SafeZoneFloors.Contains(f));
                var L = layouts[f - 1];
                if (textures[f - 1] != null) Destroy(textures[f - 1]);
                textures[f - 1] = new Texture2D(L.width, L.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                images[f - 1].texture = textures[f - 1];
                // keep the aspect: letterbox inside the square panel
                float aspect = (float)L.width / L.height;
                var rt = images[f - 1].rectTransform;
                var size = aspect >= 1f ? new Vector2(Panel, Panel / aspect) : new Vector2(Panel * aspect, Panel);
                var baseRt = frames[f - 1].rectTransform;
                rt.sizeDelta = size;
                rt.anchoredPosition = new Vector2(baseRt.anchoredPosition.x + 3f + (Panel - size.x) / 2f, baseRt.anchoredPosition.y - 3f - (Panel - size.y) / 2f);
            }
        }

        /// <summary>Paint one floor; returns how many open cells are explored.</summary>
        int Draw(int index, FloorLayout L, FloorDiff diff, Hero hero, bool hasMap)
        {
            var tex = textures[index];
            var px = new Color32[L.width * L.height];
            int seen = 0;
            if (hasMap)
            {
                for (int y = 0; y < L.height; y++)
                    for (int x = 0; x < L.width; x++)
                    {
                        int i = y * L.width + x;
                        if (!diff.explored.Contains(i)) { px[i] = Unknown; continue; }
                        if (L.open[i]) { px[i] = (x + y) % 7 == 0 ? ParchmentDark : Parchment; seen++; }
                        else px[i] = NearOpen(L, x, y) ? InkLine : Unknown;
                    }
                foreach (var d in L.doors)
                    if (!diff.openedDoors.Contains(d.id) && diff.explored.Contains(d.cell.y * L.width + d.cell.x))
                        Mark(px, L, d.cell, new Color(0.85f, 0.7f, 0.3f), 1);
                if (diff.explored.Contains(L.stairsUp.y * L.width + L.stairsUp.x)) Mark(px, L, L.stairsUp, new Color(0.45f, 0.6f, 1f), 1);
                if (diff.explored.Contains(L.stairsDown.y * L.width + L.stairsDown.x)) Mark(px, L, L.stairsDown, new Color(0.4f, 0.85f, 0.5f), 1);
                if (L.HasSafeZone && diff.explored.Contains(L.safeZoneCell.y * L.width + L.safeZoneCell.x)) Mark(px, L, L.safeZoneCell, new Color(1f, 0.55f, 0.25f), 1);
            }
            if (hero != null)
            {
                var c = new Vector2Int(Mathf.FloorToInt(hero.transform.position.x / L.cellSize), Mathf.FloorToInt(hero.transform.position.z / L.cellSize));
                Mark(px, L, c, new Color(1f, 0.92f, 0.6f), 1);
                Mark(px, L, c, new Color(0.95f, 0.3f, 0.2f), 0);
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            return seen;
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
