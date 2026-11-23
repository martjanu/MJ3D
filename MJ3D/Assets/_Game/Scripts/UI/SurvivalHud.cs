using Ashvale.Player;
using Ashvale.Survival;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Round gauges above the HP/MP/SP bars — food, energy, and in the desert water and heat / cold — each with
    /// its percentage underneath (pulsing red past the danger line), and the in-game day and time in the
    /// top-right corner under the location.
    /// </summary>
    public class SurvivalHud : MonoBehaviour
    {
        static readonly Color FoodColor = new Color(0.78f, 0.5f, 0.2f);
        static readonly Color FatigueColor = new Color(0.55f, 0.5f, 0.78f);
        static readonly Color DangerColor = new Color(0.9f, 0.15f, 0.1f);

        RoundGauge food, fatigue, water, temp, sanity, poison, search, thermo, wet;
        /// <summary>Chapter IV: Ezra's food, from the moment you free him (2026-10-31: you couldn't see him starve), with his name over it.</summary>
        RoundGauge ezra;
        Text ezraName;
        /// <summary>Chapter VIII: the outside temperature (°C) and how wet he is, after the body gauge.</summary>
        static readonly Color ThermoColor = new Color(0.62f, 0.8f, 0.95f), ThermoColdColor = new Color(0.35f, 0.5f, 1f), WetColor = new Color(0.4f, 0.7f, 0.85f);
        int shownCelsius = int.MinValue;
        /// <summary>Chapter VII: the search level (stars), in the heat gauge's place (no heat or cold in the forest).</summary>
        static readonly Color SearchColor = new Color(0.95f, 0.78f, 0.3f), SearchHotColor = new Color(0.95f, 0.35f, 0.2f);
        int shownStars = -1;
        HeroPoison venom;
        static readonly Color PoisonColor = new Color(0.45f, 0.72f, 0.25f);
        HeroSanity mind;
        static readonly Color SanityColor = new Color(0.62f, 0.78f, 0.74f);
        HeroDesertNeeds desert;
        static readonly Color WaterColor = new Color(0.3f, 0.6f, 0.95f);
        static readonly Color HotColor = new Color(0.95f, 0.45f, 0.15f), ColdColor = new Color(0.45f, 0.75f, 1f), FineColor = new Color(0.55f, 0.8f, 0.5f);
        Text clock, gasLine;
        HeroSurvival survival;
        int shownMinute = -1;
        bool showingCold;
        static string Pct(float v) => UIFormat.Percent(v);

        void Start()
        {
            var hud = FindFirstObjectByType<HUD>();
            var root = hud.Canvas.transform;
            var bl = new Vector2(0f, 0f);
            const float y = 122f, step = 84f;
            food = new RoundGauge("Food", root, new Vector2(28f, y), FoodColor, "hud_food");
            fatigue = new RoundGauge("Energy", root, new Vector2(28f + step, y), FatigueColor, "hud_energy");
            water = new RoundGauge("Water", root, new Vector2(28f + step * 2f, y), WaterColor, "hud_water");
            temp = new RoundGauge("Body", root, new Vector2(28f + step * 3f, y), FineColor, "hud_heat");
            // Chapter IV: in the temperature gauge's place (no heat or cold out on the galleon)
            sanity = new RoundGauge("Sanity", root, new Vector2(28f + step * 3f, y), SanityColor, "hud_sanity");
            // Chapter VI: in the same place (no sanity in the Pit)
            poison = new RoundGauge("Poison", root, new Vector2(28f + step * 3f, y), PoisonColor, "hud_poison");
            // Chapter VII: in the same place (the forest has neither)
            search = new RoundGauge("Search", root, new Vector2(28f + step * 3f, y), SearchColor, "hud_search");
            thermo = new RoundGauge("Outside", root, new Vector2(28f + step * 4f, y), ThermoColor, "hud_thermo");
            wet = new RoundGauge("Wet", root, new Vector2(28f + step * 5f, y), WetColor, "hud_wet");
            water.SetVisible(false); temp.SetVisible(false); sanity.SetVisible(false); poison.SetVisible(false); search.SetVisible(false);
            thermo.SetVisible(false); wet.SetVisible(false);
            ezra = new RoundGauge("Ezra Food", root, new Vector2(28f + step * 4f, y), FoodColor, "hud_food");
            ezraName = UIFactory.Text("Ezra Name", root, "Ezra", 15, new Color(0.78f, 0.85f, 0.95f), TextAnchor.LowerCenter);
            var en = ezraName.rectTransform;
            en.anchorMin = en.anchorMax = Vector2.zero; en.pivot = new Vector2(0.5f, 0f);
            en.anchoredPosition = new Vector2(28f + step * 4f + RoundGauge.Size * 0.5f, y + RoundGauge.Size + 24f); en.sizeDelta = new Vector2(90f, 20f);
            ezra.SetVisible(false); ezraName.gameObject.SetActive(false);

            clock = UIFactory.Text("Clock", root, "", 18, new Color(1f, 0.92f, 0.75f), TextAnchor.UpperRight);
            var cr = clock.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 1f); cr.pivot = new Vector2(1f, 1f);
            cr.anchoredPosition = new Vector2(-24f, -74f); cr.sizeDelta = new Vector2(420f, 28f);
            // Chapter VI, once he has been gassed: when the next gassing comes (2026-11-07, the user)
            gasLine = UIFactory.Text("Next Gas", root, "", 15, new Color(0.72f, 0.85f, 0.62f), TextAnchor.UpperRight);
            var gr = gasLine.rectTransform;
            gr.anchorMin = gr.anchorMax = new Vector2(1f, 1f); gr.pivot = new Vector2(1f, 1f);
            gr.anchoredPosition = new Vector2(-24f, -100f); gr.sizeDelta = new Vector2(420f, 24f);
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
            food.Set(n.Satiety, Pct(n.Satiety));
            fatigue.Set(1f - n.Fatigue, Pct(1f - n.Fatigue));
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            food.FillImage.color = n.Hungry ? Color.Lerp(FoodColor, DangerColor, pulse) : FoodColor;
            fatigue.FillImage.color = n.Tired ? Color.Lerp(FatigueColor, DangerColor, pulse) : FatigueColor;

            if (desert == null && Hero.Current != null) Hero.Current.TryGetComponent(out desert);
            bool show = desert != null && desert.Active;
            water.SetVisible(show); temp.SetVisible(show && desert.TemperatureMatters);
            if (show)
            {
                water.Set(desert.Water, Pct(desert.Water));
                water.FillImage.color = desert.Water < 0.2f ? Color.Lerp(WaterColor, DangerColor, pulse) : WaterColor;
                float b = desert.BodyTemp;
                // "OK" only at nothing at all; 1 % is already a number (the user, 2026-11-19: "up to 10 % it says OK")
                bool off = Mathf.RoundToInt(Mathf.Abs(b) * 100f) > 0;
                temp.Set(Mathf.Abs(b) >= 0.995f ? 1f : Mathf.Abs(b), off ? Pct(Mathf.Abs(b)) : "OK");   // (full to the end at 100 %)
                var c = off && b > 0f ? HotColor : off ? ColdColor : FineColor;
                temp.FillImage.color = Mathf.Abs(b) >= HeroDesertNeeds.Danger ? Color.Lerp(c, DangerColor, pulse) : c;
                bool cold = off && b < 0f;
                if (cold != showingCold) { showingCold = cold; temp.SetIcon(cold ? "hud_cold" : "hud_heat"); }
            }

            var mc = Mountain.MountainClimate.Current;
            // the old mine shows its own air too, colder level by level (the user, 2026-11-17: "the temperature icon must stay in the dungeon")
            var mineDm = Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsMine ? Dungeon.DungeonManager.Current : null;
            bool air = mc != null || mineDm != null;
            thermo.SetVisible(air);
            if (air)
            {
                float celsius = mc != null ? mc.Celsius : MountainWeather.MineCelsiusAt(mineDm.CurrentFloor);
                int c = Mathf.RoundToInt(celsius);
                if (c != shownCelsius) { shownCelsius = c; thermo.Set(Mathf.InverseLerp(12f, -28f, celsius), c + "°C"); }
                thermo.FillImage.color = Color.Lerp(ThermoColor, ThermoColdColor, Mathf.InverseLerp(0f, -20f, celsius));
            }
            HeroWetness wetness = null;
            if ((air || HeroWetness.Active) && Hero.Current != null) Hero.Current.TryGetComponent(out wetness);   // (the caves under the mine too: 2026-11-19)
            bool showWet = wetness != null && wetness.Value > 0.02f;
            wet.SetVisible(showWet);
            if (showWet)
            {
                wet.Set(wetness.Value, Pct(wetness.Value));
                wet.FillImage.color = wetness.Value >= 0.7f ? Color.Lerp(WetColor, DangerColor, pulse) : WetColor;
            }

            if (mind == null && Hero.Current != null) Hero.Current.TryGetComponent(out mind);
            bool showMind = mind != null && HeroSanity.Active && !(show && desert.TemperatureMatters);
            sanity.SetVisible(showMind);
            if (showMind)
            {
                sanity.Set(mind.Ratio, Mathf.RoundToInt(mind.Value).ToString());
                bool low = mind.Value < HeroSanity.Narrow;
                // pulses while something is frightening you (an aura) or the dark is eating at you
                bool draining = mind.AuraNow > 0.01f || !mind.InLight;
                float p2 = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (draining ? 4f : 6f));
                sanity.FillImage.color = low ? Color.Lerp(SanityColor, DangerColor, pulse) : draining ? Color.Lerp(SanityColor, new Color(0.35f, 0.42f, 0.5f), p2) : SanityColor;
            }

            if (venom == null && Hero.Current != null) Hero.Current.TryGetComponent(out venom);
            bool showPoison = venom != null && HeroPoison.Active;
            poison.SetVisible(showPoison);
            if (showPoison)
            {
                poison.Set(venom.Value, Pct(venom.Value));
                poison.FillImage.color = venom.Value >= 0.6f ? Color.Lerp(PoisonColor, DangerColor, pulse) : PoisonColor;
            }

            var wm = Wildwood.WildwoodManager.Current;
            bool showSearch = wm != null && wm.Search != null;
            search.SetVisible(showSearch);
            if (showSearch)
            {
                var lvl = wm.Search;
                int stars = lvl.Stars;
                if (stars != shownStars) { shownStars = stars; search.Set(lvl.Value / Wildwood.WildwoodTuning.MaxStars, stars + "/5"); }
                else search.FillImage.fillAmount = lvl.Value / Wildwood.WildwoodTuning.MaxStars;
                var c = Color.Lerp(SearchColor, SearchHotColor, Mathf.Clamp01((lvl.Value - 1f) / 3f));
                search.FillImage.color = wm.SeenNow ? Color.Lerp(c, DangerColor, pulse) : c;
            }

            var gs = GameSession.Current;   // from the moment his last chain falls until you're off the ship, always
            bool showEzra = gs != null && gs.Flags.Has(Ghost.Escape.FreeFlag) && !gs.Flags.Has(Ghost.Escape.EscapedFlag) && !Ghost.EzraLife.Dead;
            ezra.SetVisible(showEzra);
            if (ezraName.gameObject.activeSelf != showEzra) ezraName.gameObject.SetActive(showEzra);
            if (showEzra)
            {
                float f = Ghost.EzraLife.Food;
                bool down = Ghost.EzraLife.Down;
                ezra.Set(f, down ? "DOWN" : Pct(f));
                ezra.FillImage.color = down || f <= 0.3f ? Color.Lerp(FoodColor, DangerColor, pulse) : FoodColor;
            }

            var s = GameSession.Current;
            if (s == null || s.Clock == null) return;
            int minute = (int)s.Clock.TotalMinutes;
            if (minute == shownMinute) return;   // text changes once per game minute
            shownMinute = minute;
            clock.text = "Day " + s.Clock.Day + "  ·  " + s.Clock.TimeLabel() + "  " + s.Clock.PeriodLabel();
            string gas = Pit.PitManager.NextGasLine(s.Clock);
            gasLine.text = gas ?? "";
            gasLine.gameObject.SetActive(gas != null);
        }
    }
}
