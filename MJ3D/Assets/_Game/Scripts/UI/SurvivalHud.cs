using Ashvale.Player;
using Ashvale.Survival;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Food and fatigue bars above the HP/MP/SP bars (pulse red past the penalty threshold) and the
    /// in-game day and time in the top-right corner under the location.
    /// </summary>
    public class SurvivalHud : MonoBehaviour
    {
        static readonly Color FoodColor = new Color(0.78f, 0.5f, 0.2f);
        static readonly Color FatigueColor = new Color(0.55f, 0.5f, 0.78f);
        static readonly Color DangerColor = new Color(0.9f, 0.15f, 0.1f);

        UIBar food, fatigue, water, temp;
        HeroDesertNeeds desert;
        static readonly Color WaterColor = new Color(0.3f, 0.6f, 0.95f);
        static readonly Color HotColor = new Color(0.95f, 0.45f, 0.15f), ColdColor = new Color(0.45f, 0.75f, 1f), FineColor = new Color(0.55f, 0.8f, 0.5f);
        Text clock;
        HeroSurvival survival;
        int shownMinute = -1;

        void Start()
        {
            var hud = FindFirstObjectByType<HUD>();
            var root = hud.Canvas.transform;
            var bl = new Vector2(0f, 0f);
            food = new UIBar("Food", root, bl, bl, new Vector2(28, 124), new Vector2(185, 20), FoodColor, "Food", 13);
            fatigue = new UIBar("Energy", root, bl, bl, new Vector2(223, 124), new Vector2(185, 20), FatigueColor, "Energy", 13);
            water = new UIBar("Water", root, bl, bl, new Vector2(418, 124), new Vector2(185, 20), WaterColor, "Water", 13);
            temp = new UIBar("Body", root, bl, bl, new Vector2(613, 124), new Vector2(185, 20), FineColor, "Body", 13);
            water.SetVisible(false); temp.SetVisible(false);

            clock = UIFactory.Text("Clock", root, "", 18, new Color(1f, 0.92f, 0.75f), TextAnchor.UpperRight);
            var cr = clock.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(1f, 1f);
            cr.anchoredPosition = new Vector2(-24f, -74f); cr.sizeDelta = new Vector2(420f, 28f);
        }

        void Update()
        {
            if (food == null) return;
            if (survival == null)
            {
                var hero = Hero.Current;
                if (hero == null || !hero.TryGetComponent(out survival)) return;
            }
            var n = survival.Needs;
            food.Set(n.Satiety * 100f, 100f);
            fatigue.Set((1f - n.Fatigue) * 100f, 100f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            food.FillImage.color = n.Hungry ? Color.Lerp(FoodColor, DangerColor, pulse) : FoodColor;
            fatigue.FillImage.color = n.Tired ? Color.Lerp(FatigueColor, DangerColor, pulse) : FatigueColor;

            if (desert == null && Hero.Current != null) Hero.Current.TryGetComponent(out desert);
            bool show = desert != null && desert.Active;
            water.SetVisible(show); temp.SetVisible(show);
            if (show)
            {
                water.Set(desert.Water * 100f, 100f);
                water.FillImage.color = desert.Water < 0.2f ? Color.Lerp(WaterColor, DangerColor, pulse) : WaterColor;
                float b = desert.BodyTemp;
                temp.Set(Mathf.Abs(b) * 100f, 100f);
                var c = b > 0.15f ? HotColor : b < -0.15f ? ColdColor : FineColor;
                temp.FillImage.color = Mathf.Abs(b) >= HeroDesertNeeds.Danger ? Color.Lerp(c, DangerColor, pulse) : c;
                temp.SetLabel(b > 0.15f ? "Heat" : b < -0.15f ? "Cold" : "Body");
            }

            var s = GameSession.Current;
            if (s == null || s.Clock == null) return;
            int minute = (int)s.Clock.TotalMinutes;
            if (minute == shownMinute) return;   // text changes once per game minute
            shownMinute = minute;
            clock.text = "Day " + s.Clock.Day + "  ·  " + s.Clock.TimeLabel() + "  " + s.Clock.PeriodLabel();
        }
    }
}
