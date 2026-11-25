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
    /// <item>Higher is colder (1.4 °C per 100 m). <b>The nights are very cold</b>; the days vary from day to day.</item>
    /// <item><b>It's warmer in a blizzard</b> (the user's rule), but you see less and walk slower (MountainClimate).</item>
    /// <item>While wet he always gets colder, and the wetter, the faster. A fire dries him fast. Only water wets him
    /// (wading, thin ice breaking): falling snow doesn't (the user, 2026-11-16).</item>
    /// </list>
    /// </summary>
    public static class MountainWeather
    {
        // (colder since 2026-11-16, the user: "I walked to the town without lighting a fire once": the lapse was 0.65 and
        // Freezing -22, so nothing below the high crossing's nights could harm him. Now the Snowfields by day are bitter
        // without warm clothes, and the high crossing kills without the furs)
        // (colder again the same night, the user: "yes, colder": at 1 °C per 100 m an average midday still let him reach
        // Emberfall with no fire. 1.4 °C per 100 m, pivoted on the foothills (which stay as they were): the high pass's top
        // is bitter by day, the Snowfields at Emberfall's height stand on the danger line at midday without warm clothes
        // and kill morning, evening and night; Gerd's wool keeps him under it by day, the furs everywhere)
        public const float SeaLevelCelsius = 15.5f, LapsePer100m = 1.4f;
        /// <summary>The day's swing: this much warmer at 2 pm, <see cref="NightDrop"/> colder at 3 am.</summary>
        public const float DayRise = 4f, NightDrop = 9f;
        // (the user, 2026-11-17: "when it snows it is warmer, and in a blizzard warmer still, as in the real world": it
        // was +1 and +3, too little to feel)
        public const float LightSnowWarmth = 3f, BlizzardWarmth = 6f;
        /// <summary>At or above this the body is fine; at <see cref="Freezing"/> it's the desert's -1 (the worst).</summary>
        public const float Comfortable = 8f, Freezing = -10f;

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

        /// <summary>How much faster the cold works while wet: 1 dry .. 4 soaked, rising evenly with the wetness (×4 the
        /// user's number, 2026-11-17; it was ×3).</summary>
        public static float ColdRate(float wetness) => 1f + Mathf.Clamp01(wetness) * 3f;

        // ---- how the body's cold builds (the user, 2026-11-17: "the cold must have no cap. The colder it is, the
        // faster the cold rises. Warm clothes only slow its rising"). Before, the body headed for a limit set by the air
        // and his clothes and stopped there: in the furs it never passed 36 %, however cold it was.

        /// <summary>Seconds from warm to frozen for a dry man with no warm clothes in air at <see cref="Freezing"/>.</summary>
        public const float SecondsToFreeze = 300f;
        /// <summary>How fast he warms again by a fire, and in air mild enough not to chill him.</summary>
        public const float WarmByFirePerSecond = 1f / 40f, WarmInMildAirPerSecond = 1f / 200f;
        /// <summary>The most warm clothes can be worth.</summary>
        public const float MaxProtection = 0.9f;
        /// <summary>The air down the old mine, on every level: out of the wind, a little above freezing. A fur hat and
        /// mittens are enough there (the user, 2026-11-17).</summary>
        public const float MineCelsius = 4.1f;   // (a shade over 4: a hat and mittens, 0.22, cover it exactly)
        /// <summary>The mine gets colder the deeper you go (the user, 2026-11-17; asked: 2 °C a level, then 4: 4, 0, -4, -8, -12): level 1 is
        /// <see cref="MineCelsius"/>, each level below 4 °C colder.</summary>
        public const float MineColderPerLevel = 4f;   // (4, 0, -4, -8, -12 °C: the user, 2026-11-17; first 2 a level)
        public static float MineCelsiusAt(int level) => MineCelsius - MineColderPerLevel * Mathf.Max(0, level - 1);
        /// <summary>The caves under the mine ("level 6"): -10 °C (the user, 2026-11-24: "make the cave -10"; it was 2 °C colder
        /// than the golem's level, -14), the same day and night (no sky down there).</summary>
        public const float CavesCelsius = -10f;

        /// <summary>How hard the air chills: 0 at <see cref="Comfortable"/> or warmer, 1 at <see cref="Freezing"/>, and on
        /// up without a ceiling as it gets colder still.</summary>
        public static float Severity(float celsius) => Mathf.Max(0f, (Comfortable - celsius) / (Comfortable - Freezing));

        /// <summary>
        /// The body's cold gained each second (of 0..1): colder air is faster, wet faster (and wet chills him a little even
        /// in mild air), and what he wears comes straight off the air's bite: every piece is worth its own share
        /// (<c>coldProtection</c>), and their sum is set against the <see cref="Severity"/>. So in mild cold enough clothes
        /// stop it altogether (the mine: a hat and mittens), and in hard cold they only slow it (the user, 2026-11-17:
        /// "you can choose which clothes, to make up about the warmth a place asks"; before, they scaled the speed and
        /// never brought it to nothing).
        /// </summary>
        public static float ColdPerSecond(float celsius, float protection, float wetness)
        {
            float wet = Mathf.Clamp01(wetness);
            return Mathf.Max(0f, Severity(celsius) + wet * 0.35f - Mathf.Clamp(protection, 0f, MaxProtection)) * ColdRate(wet) / SecondsToFreeze;
        }

        /// <summary>The warmth a place asks of his clothes to keep the cold off altogether while dry (their summed
        /// protection): 0 when it's mild, more than clothes can give when it's bitter.</summary>
        public static float WarmthNeeded(float celsius) => Severity(celsius);

        /// <summary>The body's cold (0 warm .. 1 frozen) after dt seconds out of doors: it only ever rises in chilling
        /// air, all the way to 1; a fire brings it down, and so (slowly) does air too mild to chill a dry man.</summary>
        public static float ColdStep(float cold, float dt, float celsius, float protection, float wetness, bool byFire)
            => ColdStep(cold, dt, celsius, protection, wetness, byFire ? 1f : 0f);

        /// <summary>The same, with a fire's heat felt only in part (<paramref name="fireHeat"/> 0..1, less the further he
        /// stands from it): that share of the fire warms him, and the rest of the cold still gets at him. At the edge of
        /// its light the two can balance, or the cold still win, slowly.</summary>
        public static float ColdStep(float cold, float dt, float celsius, float protection, float wetness, float fireHeat)
        {
            float heat = Mathf.Clamp01(fireHeat);
            float up = ColdPerSecond(celsius, protection, wetness) * (1f - heat);
            float warm = WarmFaster(protection);   // warm clothes hold the heat: he warms up quicker in them (dry only: below)
            // (a source stronger than a fire, the caves' blue crystal, warms him faster still: its heat over 1 counts)
            float next = heat <= 0f && up <= 0f ? Mathf.Max(0f, cold - WarmInMildAirPerSecond * warm * dt) : Mathf.Clamp01(cold + (up - WarmByFirePerSecond * warm * Mathf.Max(heat, fireHeat)) * dt);
            // wet through, he doesn't warm: the cold only starts to come off once he's dry, though it can still climb
            // (the user, 2026-11-17)
            return wetness > 0.001f ? Mathf.Max(cold, next) : next;
        }

        /// <summary>How much faster he warms up in his clothes (the user, 2026-11-23: "the warmer my clothes, the faster I should
        /// warm up: just a small multiplier, when I'm not wet"): x1 bare, up to x1.5 in the warmest gear.</summary>
        public static float WarmFaster(float protection) => 1f + 0.5f * Mathf.Clamp01(protection);

        // (soaked through after some 12 s of wading, the user 2026-11-23: "wetness mustn't rise so fast stepping into water"; it was 2 s)
        public const float SoakPerSecond = 1f / 12f;
        // (slower since 2026-11-17, the user: "wetness must not dry quickly": soaked to dry takes about two minutes right by a
        // fire (was 25 s), eight under a roof (was 2), half an hour in the cold open air or the mine (was under 7))
        // (by a fire three times faster than it was, 2026-11-23: dry from soaked in 40 s right by it)
        public const float DryByFirePerSecond = 1f / 40f, DryIndoorsPerSecond = 1f / 480f, DryOutdoorsPerSecond = 1f / 1800f;

        /// <summary>Wetness after dt seconds: water soaks him fast; a fire dries him quickly, shelter slowly, the open air
        /// very slowly. Falling snow neither wets nor dries him (<paramref name="snow"/> is kept for the callers).</summary>
        public static float WetStep(float wet, float dt, bool inWater, Snowfall snow, bool byFire, bool sheltered)
            => WetStep(wet, dt, inWater, snow, byFire ? 1f : 0f, sheltered);

        /// <summary>The same, drying by a fire as fast as its heat reaches him (<paramref name="fireHeat"/> 0..1: the nearer the
        /// faster, never slower than a quarter of its full drying).</summary>
        public static float WetStep(float wet, float dt, bool inWater, Snowfall snow, float fireHeat, bool sheltered)
        {
            if (inWater) return Mathf.Clamp01(wet + SoakPerSecond * dt);
            if (fireHeat > 0f) return Mathf.Max(0f, wet - DryByFirePerSecond * Mathf.Max(0.25f, fireHeat) * dt);   // (over 1: the crystal's aura)
            if (sheltered) return Mathf.Max(0f, wet - DryIndoorsPerSecond * dt);
            if (snow != Snowfall.Clear) return wet;
            return Mathf.Max(0f, wet - DryOutdoorsPerSecond * dt);
        }
    }
}
