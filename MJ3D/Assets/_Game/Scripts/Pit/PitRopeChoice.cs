using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// At the hole's edge with his rope (2026-11-07, the user): two arrows over his head, up and down, and a cross to let
    /// it be. The arrow he clicks is where the rope goes; it's hooked and he climbs (<see cref="PitManager.RopeChosen"/>).
    /// An arrow that can't be taken (no floor 0 for a rope, nothing below the Bottom) isn't shown.
    /// </summary>
    public class PitRopeChoice : MonoBehaviour
    {
        PitManager manager;
        RectTransform rect;
        Button up, down, cancel;

        public static PitRopeChoice Show(PitManager m, bool canUp, bool canDown)
        {
            var hud = FindFirstObjectByType<HUD>();
            if (hud == null) return null;
            var c = new GameObject("Rope Choice", typeof(RectTransform)).AddComponent<PitRopeChoice>();
            c.transform.SetParent(hud.Canvas.transform, false);
            c.manager = m;
            c.rect = (RectTransform)c.transform;
            c.rect.sizeDelta = new Vector2(150f, 150f);
            c.up = Arrow(c, "Up", "▲", new Vector2(0f, 32f), () => m.RopeChosen(1));
            c.down = Arrow(c, "Down", "▼", new Vector2(0f, -32f), () => m.RopeChosen(-1));
            c.cancel = Arrow(c, "Cancel", "✕", new Vector2(64f, 0f), () => m.RopeChosen(0), 34f, 20);
            c.up.gameObject.SetActive(canUp);
            c.down.gameObject.SetActive(canDown);
            c.Place();
            return c;
        }

        static Button Arrow(PitRopeChoice c, string name, string label, Vector2 at, System.Action click, float size = 52f, int font = 28)
        {
            var b = UIFactory.Button(name, c.transform, label, font, click);
            var r = (RectTransform)b.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = at; r.sizeDelta = new Vector2(size, size);
            return b;
        }

        void LateUpdate() => Place();

        /// <summary>Above his head (clear of him), where he stands.</summary>
        void Place()
        {
            var hero = Hero.Current; var cam = Camera.main;
            if (hero == null || cam == null || rect == null) return;
            var canvas = GetComponentInParent<Canvas>();
            Vector3 sp = cam.WorldToScreenPoint(hero.transform.position + Vector3.up * 3.2f);
            var parent = (RectTransform)rect.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, sp, canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null, out var local))
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = local;
            }
        }
    }
}
