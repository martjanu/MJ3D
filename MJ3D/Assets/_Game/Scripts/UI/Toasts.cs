using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Short messages at the top centre (level up, inventory full, item broke). Newest on top, fade out.
    /// Repeats of the same text refresh the existing line instead of stacking. A long one wraps onto as many lines as
    /// it needs and stays up longer (the user, 2026-11-13: "sometimes a message is so long it doesn't fit the screen":
    /// each was one line 900 wide, running off both edges).
    /// </summary>
    public class Toasts : MonoBehaviour
    {
        [SerializeField, Range(1f, 8f)] float lifetime = 3f;
        [SerializeField, Range(1, 8)] int maxLines = 5;

        class Line { public Text text; public float start, life; }

        /// <summary>The widest a message's line is (canvas units), and how long a message of this many letters stays
        /// (plain rule, for the tests): the usual time, and more for what takes longer to read.</summary>
        public const float Width = 1000f;
        public static float Lifetime(float usual, int letters) => usual + Mathf.Clamp((letters - 60) * 0.045f, 0f, 6f);

        readonly List<Line> lines = new List<Line>();
        readonly Stack<Text> pool = new Stack<Text>();
        RectTransform root;

        void Start()
        {
            var hud = FindFirstObjectByType<HUD>();
            root = UIFactory.Rect("Toasts", hud.Canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 300f));
        }

        void OnEnable() => EventBus.Subscribe<UIMessageEvent>(OnMessage);
        void OnDisable() => EventBus.Unsubscribe<UIMessageEvent>(OnMessage);

        void OnMessage(UIMessageEvent e)
        {
            if (root == null) return;
            e.text = World.HeroPronouns.Fill(e.text);   // the hero's {he}/{his}... tokens (a hero can be a woman)
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].text.text == e.text) { lines[i].start = Time.time; Layout(); return; }
            int letters = e.text != null ? e.text.Length : 0;

            if (lines.Count >= maxLines) Recycle(lines.Count - 1);
            var t = pool.Count > 0 ? pool.Pop() : UIFactory.Text("Toast", root, "", 26, Color.white);
            t.gameObject.SetActive(true);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.alignment = TextAnchor.UpperCenter;
            t.rectTransform.sizeDelta = new Vector2(Width, 34f);
            t.text = e.text;
            t.color = e.color;
            lines.Insert(0, new Line { text = t, start = Time.time, life = Lifetime(lifetime, letters) });
            Layout();
        }

        void Recycle(int i)
        {
            lines[i].text.gameObject.SetActive(false);
            pool.Push(lines[i].text);
            lines.RemoveAt(i);
        }

        void Layout()
        {
            float y = 0f;
            for (int i = 0; i < lines.Count; i++)
            {
                var rt = lines[i].text.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(Width, 34f);
                float h = Mathf.Max(34f, lines[i].text.preferredHeight);   // (wrapped: as tall as its lines)
                rt.sizeDelta = new Vector2(Width, h);
                rt.anchoredPosition = new Vector2(0f, -y);
                y += h + 2f;
            }
        }

        void Update()
        {
            bool changed = false;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                float age = Time.time - lines[i].start;
                float life = lines[i].life > 0f ? lines[i].life : lifetime;
                if (age >= life) { Recycle(i); changed = true; continue; }
                var c = lines[i].text.color;
                c.a = age < life - 0.6f ? 1f : (life - age) / 0.6f;
                lines[i].text.color = c;
            }
            if (changed) Layout();
        }
    }
}
