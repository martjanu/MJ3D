using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Screen-space health bars ("300 / 300") above enemies near the hero that are after the hero (and can be seen).
    /// Widgets are pooled and only re-texted when the numbers change.
    /// </summary>
    public class EnemyHealthBars : MonoBehaviour
    {
        [SerializeField] HUD hud;
        [SerializeField, Range(5f, 60f)] float showDistance = 28f;
        [SerializeField] Vector2 barSize = new Vector2(120f, 16f);

        readonly List<Widget> widgets = new List<Widget>();
        Camera cam;
        RectTransform root;

        class Widget
        {
            public UIBar bar;
            public Text name;
            public Image warn;
            public EnemyAI shownFor;
        }

        void Start()
        {
            if (hud == null) hud = FindFirstObjectByType<HUD>();
            cam = Camera.main;
            root = UIFactory.Rect("Enemy Bars", hud.Canvas.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);
            UIFactory.Fill(root);
            root.SetAsFirstSibling();
        }

        void LateUpdate()
        {
            if (cam == null || root == null) return;
            var hero = Hero.Current;
            Vector3 heroPos = hero != null ? hero.transform.position : Vector3.zero;
            float maxSq = showDistance * showDistance;
            int used = 0;

            var all = EnemyAI.All;
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e.IsDead) continue;
                var hp = e.Damageable.Health;
                // only those coming for the hero: no names drifting about behind walls, or over a fight with someone else
                bool relevant = e.IsAggro && e.AltTarget == null && e.Visible;
                if (!relevant || (e.transform.position - heroPos).sqrMagnitude > maxSq) continue;
                if (!World.NightNames.Visible(e.transform.position)) continue;   // at night: only what your light reaches

                float height = 2.1f * e.Definition.scale + 0.3f;
                Vector3 screen = cam.WorldToScreenPoint(e.transform.position + Vector3.up * height);
                if (screen.z <= 0f) continue;

                var w = used < widgets.Count ? widgets[used] : CreateWidget();
                used++;
                if (w.shownFor != e) { w.shownFor = e; w.name.text = e.Definition.displayName; }
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out var local);
                w.bar.Root.anchoredPosition = local;   // root pivot and bar anchor are both bottom-left
                w.bar.Set(hp.Current, hp.Max);
                w.warn.enabled = e.IsWindingUp;
                w.bar.SetVisible(true);
            }
            for (int i = used; i < widgets.Count; i++) { widgets[i].bar.SetVisible(false); widgets[i].shownFor = null; }
        }

        Widget CreateWidget()
        {
            var w = new Widget();
            w.bar = new UIBar("EnemyBar", root, Vector2.zero, new Vector2(0.5f, 0f), Vector2.zero, barSize, new Color(0.8f, 0.1f, 0.1f), "", 12);
            w.name = UIFactory.Text("Name", w.bar.Root, "", 13, new Color(1f, 0.92f, 0.8f));
            var nrt = w.name.rectTransform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f); nrt.pivot = new Vector2(0.5f, 0f); nrt.anchoredPosition = new Vector2(0f, 2f);
            w.warn = UIFactory.Image("Windup", w.bar.Root, new Color(1f, 0.85f, 0.2f, 0.95f));
            var wrt = w.warn.rectTransform;
            wrt.anchorMin = wrt.anchorMax = new Vector2(1f, 0.5f); wrt.pivot = new Vector2(0f, 0.5f);
            wrt.anchoredPosition = new Vector2(4f, 0f); wrt.sizeDelta = new Vector2(10f, 10f);
            widgets.Add(w);
            return w;
        }
    }
}
