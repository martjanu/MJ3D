using System.Collections.Generic;
using Ashvale.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Taken at the end of Chapter V (the user, 2026-11-01): before the Watch strips the hero, he hides up to five
    /// things — worn gear too — which wait for him after the Pit (<see cref="World.WorldStash.PitCache"/>). A list to
    /// tick, a count, "Keep these". Builds its own overlay canvas; Esc doesn't close it (the choice must be made).
    /// </summary>
    public class KeepFiveWindow : MonoBehaviour
    {
        const float W = 620f, H = 640f, RowH = 34f;

        System.Action<ICollection<ItemInstance>> done;
        readonly List<ItemInstance> items = new List<ItemInstance>();
        readonly HashSet<int> picked = new HashSet<int>();
        readonly List<Text> rows = new List<Text>();
        Text count;

        public static void Show(List<ItemInstance> candidates, System.Action<ICollection<ItemInstance>> onDone)
        {
            var go = new GameObject("Keep Five");
            var w = go.AddComponent<KeepFiveWindow>();
            w.items.AddRange(candidates);
            w.done = onDone;
            w.Build();
            if (Player.Hero.Current != null) Player.Hero.Current.Movement.AcceptInput = false;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 950;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            var panel = UIFactory.Rect("Panel", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H));
            var bg = UIFactory.Image("Background", panel, UIFactory.PanelColor, true); UIFactory.Fill(bg.rectTransform);
            MenuStyle.Frame(panel, 0.55f, 6f);
            var title = UIFactory.Text("Title", panel, MenuStyle.Spaced("THEY'RE TAKING EVERYTHING"), 22, MenuStyle.Gold);
            title.font = MenuStyle.Display != null ? MenuStyle.Display : title.font;
            UIFactory.TopLeft(title.rectTransform, 0f, 14f, W, 36f);
            var info = UIFactory.Text("Info", panel, "Hide up to " + World.WorldStash.PitCacheSize + " things before they search you. If you ever get out, they'll be waiting for you.", 16, MenuStyle.TextSoft);
            info.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(info.rectTransform, 30f, 54f, W - 60f, 44f);
            var view = UIScroll.Create(panel, 30f, 104f, W - 60f + UIScroll.BarW, H - 190f);
            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                var b = UIFactory.Button("Item " + i, view, "", 16, () => Toggle(idx));
                UIFactory.TopLeft((RectTransform)b.transform, 0f, i * (RowH + 4f), W - 64f, RowH);
                var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.supportRichText = true;
                rows.Add(t);
            }
            UIScroll.SetHeight(view, Mathf.Max(10f, items.Count * (RowH + 4f)));
            count = UIFactory.Text("Count", panel, "", 16, MenuStyle.Gold);
            UIFactory.TopLeft(count.rectTransform, 30f, H - 72f, 240f, 40f);
            var keep = UIFactory.Button("Keep", panel, "Keep these", 18, Finish);
            UIFactory.TopLeft((RectTransform)keep.transform, W - 250f, H - 74f, 220f, 44f);
            Refresh();
        }

        void Toggle(int i)
        {
            if (picked.Contains(i)) picked.Remove(i);
            else if (picked.Count < World.WorldStash.PitCacheSize) picked.Add(i);
            else { Audio.AudioDirector.Play(Audio.SfxKind.Refuse, 0.6f); return; }
            Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.6f);
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var it = items[i];
                bool on = picked.Contains(i);
                rows[i].text = (on ? "<color=#FFD040>◉</color>  " : "○  ") + it.Name + (it.Count > 1 ? "  x" + it.Count : "");
            }
            count.text = "Hidden: " + picked.Count + " / " + World.WorldStash.PitCacheSize;
        }

        void Finish()
        {
            var kept = new List<ItemInstance>();
            foreach (int i in picked) kept.Add(items[i]);
            var cb = done; done = null;
            Destroy(gameObject);
            cb?.Invoke(kept);
        }
    }
}
