using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Short messages at the top centre (level up, inventory full, item broke). Newest on top, fade out.
    /// Repeats of the same text refresh the existing line instead of stacking.
    /// </summary>
    public class Toasts : MonoBehaviour
    {
        [SerializeField, Range(1f, 8f)] float lifetime = 3f;
        [SerializeField, Range(1, 8)] int maxLines = 5;

        class Line { public Text text; public float start; }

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
            for (int i = 0; i < lines.Count; i++)
                if (lines[i].text.text == e.text) { lines[i].start = Time.time; Layout(); return; }

            if (lines.Count >= maxLines) Recycle(lines.Count - 1);
            var t = pool.Count > 0 ? pool.Pop() : UIFactory.Text("Toast", root, "", 26, Color.white);
            t.gameObject.SetActive(true);
            t.text = e.text;
            t.color = e.color;
            lines.Insert(0, new Line { text = t, start = Time.time });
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
            for (int i = 0; i < lines.Count; i++)
            {
                var rt = lines[i].text.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.sizeDelta = new Vector2(900f, 34f);
                rt.anchoredPosition = new Vector2(0f, -i * 36f);
            }
        }

        void Update()
        {
            bool changed = false;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                float age = Time.time - lines[i].start;
                if (age >= lifetime) { Recycle(i); changed = true; continue; }
                var c = lines[i].text.color;
                c.a = age < lifetime - 0.6f ? 1f : (lifetime - age) / 0.6f;
                lines[i].text.color = c;
            }
            if (changed) Layout();
        }
    }
}
