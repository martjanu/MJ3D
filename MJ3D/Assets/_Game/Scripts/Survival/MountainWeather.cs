using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>The snow falling right now in the mountains.</summary>
    public enum Snowfall { Clear, Light, Blizzard }

    /// <summary>
    /// Chapter VIII's weather as plain numbers (design: ashvale-chapter8-design.md, "The cold"; tested in EditMode):
    /// the outside temperature in °C from the altitude, the hour and the day; how that feels to the body (the desert's
    /// -1..1 scale, see <see cref="HeroDesertNeeds"/>); and wetness, which makes the cold bite harder.
    /// <list type="bullet">
    /// <item>Higher is colder (0.65 °C per 100 m). <b>The nights are very cold</b>; the days vary from day to day.</item>
    /// <item><b>It's warmer in a blizzard</b> (the user's rule), but you see less and walk slower (MountainClimate).</item>
    /// <item>While wet he always gets colder, and the wetter, the faster. A fire dries him fast.</item>
    /// </list>
    /// </summary>
    public static class MountainWeather
    {
        public const float SeaLevelCelsius = 12f, LapsePer100m = 0.65f;
        /// <summary>The day's swing: this much warmer at 2 pm, <see cref="NightDrop"/> colder at 3 am.</summary>
        public const float DayRise = 4f, NightDrop = 9f;
        public const float LightSnowWarmth = 1f, BlizzardWarmth = 3f;
        /// <summary>At or above this the body is fine; at <see cref="Freezing"/> it's the desert's -1 (the worst).</summary>
        public const float Comfortable = 8f, Freezing = -22f;

        /// <summary>The outside temperature (°C) at an altitude (m), an hour of the day (0..24) and a day (from 1).</summary>
        public static float Celsius(float altitude, float hour, int day, Snowfall snow)
        {
            float c = SeaLevelCelsius - altitude / 100f * LapsePer100m + DayOffset(day);
            // a day curve: warmest at 14:00, coldest at 03:00 (a skewed cosine: the night side is deeper)
            float phase = Mathf.Cos((hour - 14f) / 24f * Mathf.PI * 2f);   // +1 at 14:00, -1 at 02:00
            c += phase >= 0f ? phase * DayRise : phase * NightDrop;
            if (snow == Snowfall.Light) c += LightSnowWarmth;
            else if (snow == Snowfall.Blizzard) c += BlizzardWarmth;
            return c;
        }

        /// <summary>Some days are colder than others: -5..+3 °C, the same for a given day.</summary>
        public static float DayOffset(int day)
        {
            unchecked
            {
                int k = day * 374761393 + 668265263; k = (k ^ (k >> 13)) * 1274126177; k ^= k >> 16;
                float r = (k & 0x7fffffff) / (float)0x7fffffff;
                return Mathf.Lerp(-5f, 3f, r);
            }
        }

        /// <summary>How the air feels to the body, on the desert's scale (0 fine .. -1 the worst cold).</summary>
        public static float Ambient(float celsius) => -Mathf.Clamp01((Comfortable - celsius) / (Comfortable - Freezing));

        /// <summary>Where the body heads: the cold through his clothes, and colder still while wet.</summary>
        public static float ColdTarget(float ambient, float protection, float wetness)
        {
            float t = ambient * (1f - Mathf.Clamp01(protection)) - Mathf.Clamp01(wetness) * 0.35f;
            return Mathf.Clamp(t, -1f, 0f);
        }

        /// <summary>How much faster the cold works while wet (1 dry .. 3 soaked).</summary>
        public static float ColdRate(float wetness) => 1f + Mathf.Clamp01(wetness) * 2f;

        public const float SoakPerSecond = 0.5f, SnowWetPerSecond = 0.0025f, BlizzardWetPerSecond = 0.004f;
        public const float DryByFirePerSecond = 1f / 25f, DryIndoorsPerSecond = 1f / 120f, DryOutdoorsPerSecond = 1f / 400f;

        /// <summary>Wetness after dt seconds: water soaks him fast, falling snow slowly; a fire dries him quickly,
        /// shelter slowly, the open air very slowly (and not at all while snow falls on him).</summary>
        public static float WetStep(float wet, float dt, bool inWater, Snowfall snow, bool byFire, bool sheltered)
        {
            if (inWater) return Mathf.Clamp01(wet + SoakPerSecond * dt);
            if (byFire) return Mathf.Max(0f, wet - DryByFirePerSecond * dt);
            if (sheltered) return Mathf.Max(0f, wet - DryIndoorsPerSecond * dt);
            if (snow == Snowfall.Light) return Mathf.Clamp01(wet + SnowWetPerSecond * dt);
            if (snow == Snowfall.Blizzard) return Mathf.Clamp01(wet + BlizzardWetPerSecond * dt);
            return Mathf.Max(0f, wet - DryOutdoorsPerSecond * dt);
        }
    }
}
