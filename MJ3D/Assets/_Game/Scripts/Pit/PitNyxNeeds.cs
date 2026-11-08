using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Pit
{
    /// <summary>
    /// Nyx's needs at the top of the screen, as Chapter IV shows the survivor's and Ezra's (2026-11-07, the user): her
    /// name and three round gauges — food, poison, health — live, so what he gives her shows at once. Up while he's by her
    /// at the Bottom (or her window is open), until she's on her feet.
    /// </summary>
    public class PitNyxNeeds : MonoBehaviour
    {
        static readonly Color FoodColor = new Color(0.78f, 0.5f, 0.2f), PoisonColor = new Color(0.45f, 0.72f, 0.25f),
            HealthColor = new Color(0.8f, 0.2f, 0.18f), WaterColor = new Color(0.3f, 0.6f, 0.95f), Danger = new Color(0.9f, 0.15f, 0.1f);
        RectTransform root;
        RoundGauge food, water, poison, health;
        Text title, note;

        void Build()
        {
            var hud = FindFirstObjectByType<HUD>();
            if (hud == null) return;
            root = UIFactory.Rect("Nyx Needs", hud.Canvas.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(380f, 150f));   // below the messages
            title = UIFactory.Text("Name", root, "Nyx", 18, new Color(0.85f, 0.75f, 1f), TextAnchor.MiddleCenter);
            var tr = title.rectTransform; tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0.5f, 1f);
            tr.anchoredPosition = Vector2.zero; tr.sizeDelta = new Vector2(80f, 24f);
            food = new RoundGauge("Food", root, new Vector2(4f, 22f), FoodColor, "hud_food");
            water = new RoundGauge("Water", root, new Vector2(104f, 22f), WaterColor, "hud_water");
            poison = new RoundGauge("Poison", root, new Vector2(204f, 22f), PoisonColor, "hud_poison");
            health = new RoundGauge("Health", root, new Vector2(304f, 22f), HealthColor, "hud_health");
            note = UIFactory.Text("Note", root, "", 14, new Color(0.85f, 0.85f, 0.8f), TextAnchor.MiddleCenter);
            var nr = note.rectTransform; nr.anchorMin = new Vector2(0f, 0f); nr.anchorMax = new Vector2(1f, 0f); nr.pivot = new Vector2(0.5f, 0f);
            nr.anchoredPosition = new Vector2(0f, -4f); nr.sizeDelta = new Vector2(80f, 22f);
        }

        void Update()
        {
            var m = PitManager.Current; var hero = Hero.Current;
            bool show = m != null && m.World != null && hero != null && m.Nyx != null && !Cinematics.Cutscene.Active
                        && PitStory.Has(PitStory.NyxMet) && !PitStory.Has(PitStory.NyxUp) && m.HeroFloor >= m.World.Bottom
                        && (PitNyxPanel.Current != null || DialogueWindow.IsOpen || (hero.transform.position - m.Nyx.transform.position).magnitude < 4f);
            if (show && root == null) Build();
            if (root == null) return;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            int f = PitStory.NyxFood, w = PitStory.NyxWater, p = PitStory.NyxPoison, h = PitStory.NyxHealth;
            food.Set(f / 100f, f + "%");
            water.Set(w / 100f, w + "%");
            water.FillImage.color = w < PitStory.NyxFedEnough ? Color.Lerp(WaterColor, Danger, pulse) : WaterColor;
            poison.Set(p / 100f, p + "%");
            health.Set(h / 100f, h + "%");
            food.FillImage.color = f < PitStory.NyxFedEnough ? Color.Lerp(FoodColor, Danger, pulse) : FoodColor;
            poison.FillImage.color = p > 0 ? Color.Lerp(PoisonColor, Danger, pulse * 0.5f) : PoisonColor;
            health.FillImage.color = h < 30 ? Color.Lerp(HealthColor, Danger, pulse) : HealthColor;
            note.text = p > 0 ? "poisoned — an antidote" : f < PitStory.NyxFedEnough ? "starving — food" : w < PitStory.NyxFedEnough ? "thirsty — water" : h < 100 ? "mending in the dark" : "whole";
        }

        void OnDestroy() { if (root != null) Destroy(root.gameObject); }
    }
}
