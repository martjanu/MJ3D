using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// While you talk to the survivor (or stand over him when he's collapsed): his name and two round gauges at the
    /// top of the screen — his food and his energy, like your own — and how many fish he has to spare.
    /// The same for Ezra up on deck (2026-10-31): talking to him, or by him when he's collapsed — his name and his food.
    /// </summary>
    public class BuddyNeedsPanel : MonoBehaviour
    {
        static readonly Color FoodColor = new Color(0.78f, 0.5f, 0.2f), EnergyColor = new Color(0.55f, 0.5f, 0.78f), Danger = new Color(0.9f, 0.15f, 0.1f);
        RectTransform root;
        RoundGauge food, energy;
        Text title, note;

        void Build()
        {
            var hud = FindFirstObjectByType<HUD>();
            if (hud == null) return;
            root = UIFactory.Rect("Survivor Needs", hud.Canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(180f, 150f));
            title = UIFactory.Text("Name", root, "", 18, new Color(1f, 0.92f, 0.75f), TextAnchor.MiddleCenter);
            var tr = title.rectTransform; tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = new Vector2(0f, 0f); tr.sizeDelta = new Vector2(80f, 24f);
            food = new RoundGauge("Food", root, new Vector2(4f, 22f), FoodColor, "hud_food");
            energy = new RoundGauge("Energy", root, new Vector2(104f, 22f), EnergyColor, "hud_energy");
            note = UIFactory.Text("Note", root, "", 14, new Color(0.85f, 0.85f, 0.8f), TextAnchor.MiddleCenter);
            var nr = note.rectTransform; nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 0f); nr.pivot = new Vector2(0.5f, 0f);
            nr.anchoredPosition = new Vector2(0f, -4f); nr.sizeDelta = new Vector2(120f, 22f);
        }

        void Update()
        {
            var m = GhostShipManager.Current;
            var hero = Hero.Current;
            bool show = false;
            bool ezra = false;
            if (m != null && m.Ezra != null && hero != null && !EzraLife.Dead && m.Ezra.gameObject.activeInHierarchy && !Cinematics.Cutscene.Active)
            {
                float d = (hero.transform.position - m.Ezra.transform.position).magnitude;
                ezra = m.Ezra.Talking || (EzraLife.Down && d < 6f) || (DialogueWindow.IsOpen && d < 4f);
            }
            if (!ezra && m != null && m.Buddy != null && m.Life != null && hero != null && !m.Life.Dead && m.Buddy.gameObject.activeInHierarchy && !Cinematics.Cutscene.Active)
            {
                float d = (hero.transform.position - m.Buddy.transform.position).magnitude;
                show = m.Buddy.Talking || (m.Life.Down && d < 6f) || (DialogueWindow.IsOpen && d < 4f);
            }
            show |= ezra;
            if (show && root == null) Build();
            if (root == null) return;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            energy.SetVisible(!ezra);
            if (ezra)
            {
                // his food alone, in the middle
                title.text = "Ezra";
                food.MoveTo(new Vector2(54f, 22f));
                float f = EzraLife.Food;
                bool down = EzraLife.Down;
                food.Set(f, down ? "0%" : Mathf.RoundToInt(f * 100f) + "%");
                food.FillImage.color = down || f < 0.3f ? Color.Lerp(FoodColor, Danger, pulse) : FoodColor;
                int left = EzraLife.MinutesLeft;
                note.text = down ? "collapsed — feed him! (" + (left >= 60 ? left / 60 + " h " + left % 60 + " min" : left + " min") + ")" : f < 0.3f ? "hungry" : "fed";
                return;
            }
            food.MoveTo(new Vector2(4f, 22f));
            var life = m.Life;
            title.text = m.BuddyName;
            food.Set(life.Food, Mathf.RoundToInt(life.Food * 100f) + "%");
            energy.Set(life.Energy, Mathf.RoundToInt(life.Energy * 100f) + "%");
            food.FillImage.color = life.Food < 0.2f ? Color.Lerp(FoodColor, Danger, pulse) : FoodColor;
            energy.FillImage.color = life.Energy < 0.15f ? Color.Lerp(EnergyColor, Danger, pulse) : EnergyColor;
            note.text = life.Down ? (life.Fed ? "eating — up within the hour" : "collapsed — feed him!") : life.Basket > 0 ? life.Basket + " fish caught" : "nothing caught yet";
        }

        void OnDestroy() { if (root != null) Destroy(root.gameObject); }
    }
}
