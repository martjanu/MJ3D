using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Drives the town's sun, moonlight, ambient light and street lamps from the game clock.
    /// Sunrise at the clock's day start, sunset at night start; dark blue moonlight at night.
    /// </summary>
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Light[] lamps;

        [Header("Sun")]
        [SerializeField] float sunYaw = -35f;
        [SerializeField, Range(10f, 80f)] float maxElevation = 60f;
        [SerializeField] Color noonColor = new Color(1f, 0.96f, 0.88f);
        [SerializeField] Color lowSunColor = new Color(1f, 0.62f, 0.38f);
        [SerializeField, Range(0f, 3f)] float dayIntensity = 1.3f;

        [Header("Night")]
        [SerializeField] Color moonColor = new Color(0.55f, 0.65f, 1f);
        [SerializeField, Range(0f, 1f)] float moonIntensity = 0.18f;
        [SerializeField] Color ambientDay = new Color(0.42f, 0.44f, 0.48f);
        [SerializeField] Color ambientNight = new Color(0.07f, 0.09f, 0.15f);
        [Header("Sky and fog (the horizon beyond the town wall)")]
        [SerializeField] Color skyDay = new Color(0.62f, 0.72f, 0.82f);
        [SerializeField] Color skyDusk = new Color(0.78f, 0.55f, 0.42f);
        [SerializeField] Color skyNight = new Color(0.03f, 0.04f, 0.08f);
        [SerializeField] bool driveFog = true;
        [SerializeField] float fogStart = 45f, fogEnd = 140f;

        [Tooltip("Nights with no moon, no sky glow, no ambient light: only carried lights and lamps show anything (Saltreach).")]
        public bool pitchBlackNights;
        [Tooltip("Nights that fall and lift by degrees: the light at dusk and at first light is the night's brightest, it sinks to " +
                 "the deep of the night and rises again toward dawn, and the night light comes low from where the sun set or will rise, " +
                 "never a full moon (the Greyspine, 2026-11-17).")]
        public bool gradualNights;
        [Tooltip("With gradual nights: the deep of the night's light as a share of the dusk's, and the hours it takes to fall to it after sunset (and to rise from it before sunrise).")]
        [SerializeField, Range(0f, 1f)] float deepNight = 0.3f;
        [SerializeField] float nightFallHours = 2.5f;

        /// <summary>Gradual nights: 1 at sunset and at sunrise, 0 in the deep of the night, easing between.</summary>
        public static float NightGlow(float hour, float sunrise, float sunset, float fallHours)
        {
            float after = Mathf.Repeat(hour - sunset, 24f), before = Mathf.Repeat(sunrise - hour, 24f);
            float night = Mathf.Repeat(sunrise - sunset, 24f);
            if (after > night) return 1f;   // (daytime)
            float k = Mathf.Min(after, before) / Mathf.Max(0.1f, fallHours);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
        }
        [Tooltip("With pitch-black nights: the dusk gloom before the black (dark, but shapes still show).")]
        [SerializeField] Color duskAmbient = new Color(0.15f, 0.17f, 0.24f);
        [SerializeField, Range(0f, 1f)] float duskMoon = 0.3f;
        [Tooltip("With pitch-black nights: the hour the black sets in and the hour it has lifted (below 0: Saltreach's own hours, from after one in the morning).")]
        [SerializeField] float blackFrom = -1f;
        [SerializeField] float blackUntil = 5.5f;
        /// <summary>0 by day and in the dusk gloom, 1 in the black hours: thickening over the hour before
        /// <paramref name="from"/>, thinning over the three quarters of an hour before <paramref name="until"/>.</summary>
        public static float OwnBlackness(float hour, float from, float until)
        {
            hour = Mathf.Repeat(hour, 24f);
            float sinceDusk = Mathf.Repeat(hour - (from - 1f), 24f);          // 0 at the start of the fall-in
            float night = Mathf.Repeat(until - (from - 1f), 24f);             // how long from there to the end
            if (sinceDusk >= night) return 0f;
            if (sinceDusk < 1f) return Mathf.SmoothStep(0f, 1f, sinceDusk);
            if (sinceDusk > night - 0.75f) return Mathf.SmoothStep(0f, 1f, (night - sinceDusk) / 0.75f);
            return 1f;
        }
        static readonly Color Black = new Color(0.004f, 0.004f, 0.005f);   // not quite zero (some shaders misbehave at exactly 0)

        [Tooltip("Lamps light up when daylight falls below this.")]
        [SerializeField, Range(0f, 1f)] float lampsOnBelow = 0.4f;

        bool lampsOn = true;

        public Light Sun => sun;

        /// <summary>Hour to show when there is no game session (title screen background). -1 = off.</summary>
        public static float PreviewHour { get; set; } = -1f;
        /// <summary>Whether the street lamps are lit right now (windows and such follow it).</summary>
        public static bool LampsOn { get; private set; } = true;

        /// <summary>Hour forced by a cutscene (dawn establishing shot, dusk memory). -1 = follow the clock.</summary>
        public static float OverrideHour { get; set; } = -1f;

        /// <summary>0..1 sandstorm thickness (desert): fog closes in and turns the colour of sand.</summary>
        public static float StormFog { get; set; }
        /// <summary>Camera-to-hero distance: a storm thickens beyond the hero, never hides them.</summary>
        public static float StormViewDistance { get; set; } = 20f;
        /// <summary>Colour the storm fog turns (sand in the desert; grey sea rain on the coast).</summary>
        public static Color StormColor { get; set; } = new Color(0.72f, 0.56f, 0.36f);
        /// <summary>0..1 cloud cover (the coast): a dimmer, greyer sun and sky.</summary>
        public static float Overcast { get; set; }
        /// <summary>0..1 a hard downpour with nothing on your head: the fog closes in to just past the hero, and it all goes dim.</summary>
        public static float RainBlind { get; set; }
        /// <summary>0..1 a full moon: the black hours become a bright, cold blue night instead.</summary>
        public static float FullMoon { get; set; }
        /// <summary>How bright a full moon is (1 = as usual): a cutscene that must read clearly at night turns it up.</summary>
        public static float MoonBright { get; set; } = 1f;
        /// <summary>0..1: pushes the scene's own fog far out (the galleon's fog lifting as the seals break).</summary>
        public static float ClearAir { get; set; }
        /// <summary>A cutscene that must see far (the ridge over the Crown Mere): no fog at all while it's on. Cutscene.End clears it.</summary>
        public static bool FogOff { get; set; }
        /// <summary>0..1: the hero is underground (a cellar, a cave with no daylight) — the sun and the ambient fade out to nothing.</summary>
        public static float Underground { get; set; }
        static readonly Color MoonBlue = new Color(0.55f, 0.68f, 1f), MoonAmbient = new Color(0.16f, 0.22f, 0.38f), MoonSky = new Color(0.1f, 0.15f, 0.3f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Underground = 0f; PreviewHour = -1f; OverrideHour = -1f; StormFog = 0f; Overcast = 0f; StormColor = new Color(0.72f, 0.56f, 0.36f); FullMoon = 0f; MoonBright = 1f; RainBlind = 0f; ClearAir = 0f; }

        void Update()
        {
            if (OverrideHour >= 0f) { Apply(OverrideHour, pitchBlackNights ? Coast.CoastTime.DayStart : 6f, pitchBlackNights ? Coast.CoastTime.DuskStart : 20f); return; }
            var s = GameSession.Current;
            if (s == null || s.Clock == null)
            {
                if (PreviewHour >= 0f) Apply(PreviewHour, 6f, 20f);
                return;
            }
            float hour = ShownHour(s.Clock.Hour, Time.unscaledDeltaTime);
            // Saltreach keeps its own day: the sun sets at 18:00 into a long dusk, then a short pitch-black night
            if (pitchBlackNights) Apply(hour, Coast.CoastTime.DayStart, Coast.CoastTime.DuskStart);
            else Apply(hour, s.Clock.DayStartHour, s.Clock.NightStartHour);
        }

        /// <summary>The hour the light shows. When the clock leaps forward (a night slept, an hour waited) the light
        /// follows over a couple of seconds instead of switching (the user, 2026-11-27: "at dawn the light doesn't fade,
        /// it just turns on", waking after sleep). Ordinary time and anything backwards (a load) are shown as they are.</summary>
        float shownHour = -1f;
        float ShownHour(float clockHour, float dt)
        {
            if (shownHour < 0f) { shownHour = clockHour; return clockHour; }
            shownHour = Follow(shownHour, clockHour, dt);
            return shownHour;
        }

        /// <summary>How long a leap of the clock takes to show (s), and the smallest leap that is eased (hours).</summary>
        public const float LeapSeconds = 2.5f, LeapHours = 0.02f;   // (a frame of ordinary time is far less)

        /// <summary>The shown hour one frame on (plain rule, for the tests): straight to the clock for small steps and
        /// for steps back; eased toward it, the short way round midnight, for a leap forward.</summary>
        public static float Follow(float shown, float clock, float dt)
        {
            float ahead = Mathf.Repeat(clock - shown, 24f);
            if (ahead <= LeapHours || ahead >= 18f) return clock;   // ordinary time; or behind (a load, a cutscene's hour)
            float step = Mathf.Max(ahead * Mathf.Clamp01(dt * 3f / LeapSeconds), dt * 0.5f);
            return step >= ahead ? clock : Mathf.Repeat(shown + step, 24f);
        }

        /// <summary>Daylight 0..1 for an hour (0 at night, rises quickly after sunrise).</summary>
        public static float Daylight(float hour, float sunrise, float sunset)
        {
            float t = (hour - sunrise) / (sunset - sunrise);
            if (t <= 0f || t >= 1f) return 0f;
            return Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 3f);
        }

        static readonly Color SunGold = new Color(1f, 0.8f, 0.45f), SunOrange = new Color(1f, 0.55f, 0.24f), SunRed = new Color(0.98f, 0.32f, 0.2f);
        static readonly Color SkyGold = new Color(0.95f, 0.75f, 0.5f), SkyOrange = new Color(0.95f, 0.52f, 0.3f), SkyRed = new Color(0.62f, 0.24f, 0.24f);
        static Color Mul(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

        /// <summary>
        /// How much sunset there is (0..1) and its colours: it begins when 80% of the daylight has gone, deepens from
        /// gold through orange to red at sundown, and lingers as an afterglow for the first part of the dusk.
        /// </summary>
        public static float Sunset(float hour, float sunrise, float sunset, out Color sun, out Color sky)
        {
            float t = (hour - sunrise) / (sunset - sunrise);
            float after = hour - sunset;   // hours since sundown
            float amount, k;   // k: 0 gold .. 1 orange .. 2 red
            if (t >= 0.8f && t < 1f) { k = (t - 0.8f) / 0.2f * 2f; amount = Mathf.SmoothStep(0f, 1f, (t - 0.8f) / 0.06f); }
            else if (after >= 0f && after < 0.9f) { k = 2f; amount = 1f - Mathf.SmoothStep(0f, 1f, after / 0.9f); }
            else { sun = sky = Color.white; return 0f; }
            sun = k < 1f ? Color.Lerp(SunGold, SunOrange, k) : Color.Lerp(SunOrange, SunRed, k - 1f);
            sky = k < 1f ? Color.Lerp(SkyGold, SkyOrange, k) : Color.Lerp(SkyOrange, SkyRed, k - 1f);
            return amount;
        }

        public void Apply(float hour, float sunrise, float sunset)
        {
            if (sun == null) return;
            float t = Mathf.Clamp01((hour - sunrise) / (sunset - sunrise));
            float day = Daylight(hour, sunrise, sunset);
            float height = Mathf.Sin(t * Mathf.PI);   // 0 at the horizon, 1 at noon

            if (day > 0.001f)
            {
                float elevation = Mathf.Max(8f, height * maxElevation);
                sun.transform.rotation = Quaternion.Euler(elevation, sunYaw + (t - 0.5f) * 160f, 0f);
            }
            else if (gradualNights)
            {
                // the night light stays low where the sun went down, or where it will come up (no jump at sunrise)
                bool evening = Mathf.Repeat(hour - sunset, 24f) < Mathf.Repeat(sunrise - hour, 24f);
                sun.transform.rotation = Quaternion.Euler(8f, sunYaw + (evening ? 80f : -80f), 0f);
            }
            else sun.transform.rotation = Quaternion.Euler(45f, sunYaw + 150f, 0f);   // moon

            var sunColor = Color.Lerp(lowSunColor, noonColor, Mathf.Clamp01(height * 1.6f));
            sun.color = Color.Lerp(moonColor, sunColor, day);
            float cloud = Mathf.Clamp01(Overcast);
            float black = !pitchBlackNights ? 0f : blackFrom >= 0f ? OwnBlackness(hour, blackFrom, blackUntil) : Coast.CoastTime.Blackness(hour);   // 0 in the dusk gloom, 1 in the dead of night
            float fm = gradualNights && OverrideHour < 0f ? 0f : Mathf.Clamp01(FullMoon) * (1f - day);   // (no full moon over the mountains)
            // gradual nights: the night's light sinks after dusk and climbs again before dawn
            float glowN = gradualNights ? Mathf.Lerp(deepNight, 1f, NightGlow(hour, sunrise, sunset, nightFallHours)) : 1f;
            black *= 1f - fm;   // a full moon: no black hours
            float moon = Mathf.Lerp(pitchBlackNights ? duskMoon : moonIntensity, 0.75f * MoonBright, fm) * glowN;
            sun.intensity = Mathf.Lerp(Mathf.Max(0.001f, moon * (1f - black)), dayIntensity, day) * Mathf.Lerp(1f, 0.35f, cloud);
            if (cloud > 0f) sun.color = Color.Lerp(sun.color, new Color(0.75f, 0.8f, 0.85f) * sun.color.maxColorComponent, cloud * 0.7f);
            if (fm > 0f) sun.color = Color.Lerp(sun.color, MoonBlue, fm);
            float lit = day;
            var amb = Color.Lerp(Color.Lerp(Color.Lerp((pitchBlackNights ? duskAmbient : ambientNight) * glowN, MoonAmbient * MoonBright, fm), Black, black), ambientDay, lit);
            if (pitchBlackNights) RenderSettings.reflectionIntensity = Mathf.Lerp(Mathf.Max(0.01f, 0.35f * (1f - black)), 1f, lit);   // no sky sheen in the black hours
            RenderSettings.ambientLight = cloud > 0f ? Color.Lerp(amb, new Color(0.5f, 0.54f, 0.6f) * Mathf.Lerp(0.15f * (1f - black), 0.85f, lit), cloud * 0.6f) : amb;

            var sky = Color.Lerp(Color.Lerp(Color.Lerp(skyNight * glowN, MoonSky, fm), Black, black), Color.Lerp(skyDusk, skyDay, Mathf.Clamp01(height * 2f)), lit);
            if (cloud > 0f) sky = Color.Lerp(sky, new Color(0.52f, 0.56f, 0.6f) * Mathf.Lerp(0.12f * (1f - black), 1f, lit), cloud * 0.75f);
            // sunset: the last fifth of the day goes gold, then orange, then red (a clear sky only)
            float glow = Sunset(hour, sunrise, sunset, out var glowSun, out var glowSky) * (1f - cloud) * (1f - Mathf.Clamp01(RainBlind)) * (1f - fm);
            if (glow > 0f)
            {
                sun.color = Color.Lerp(sun.color, glowSun, glow);
                // the low sun stays strong right down to the horizon (no brown murk before the dusk)
                sun.intensity = Mathf.Max(sun.intensity * Mathf.Lerp(1f, 1.15f, glow), dayIntensity * 0.5f * glow * (1f - cloud));
                RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, Mul(RenderSettings.ambientLight, new Color(1.25f, 0.82f, 0.62f)), glow);
                sky = Color.Lerp(sky, glowSky * Mathf.Lerp(0.35f, 1f, Mathf.Max(lit, 0.4f)), glow * 0.85f);
            }
            if (Underground > 0f)
            {
                float u = Mathf.Clamp01(Underground);
                sun.intensity = Mathf.Lerp(sun.intensity, 0f, u);
                RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, new Color(0.012f, 0.012f, 0.015f), u);
            }
            if (driveFog && FogOff) RenderSettings.fog = false;
            else if (driveFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                float storm = Mathf.Clamp01(StormFog);
                var sand = StormColor * Mathf.Lerp(0.25f, 1f, day);
                float view = Mathf.Clamp(StormViewDistance, 8f, 200f);   // the galleon behind the title menu asks for a far wall
                float blind = Mathf.Clamp01(RainBlind);
                RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(fogStart, view * 0.55f, storm), view * 0.62f, blind);
                RenderSettings.fogEndDistance = Mathf.Lerp(Mathf.Lerp(fogEnd, view + 14f, storm), view + 7f, blind);
                if (ClearAir > 0f)
                {
                    // a scene's own close fog lifting (the galleon once the seals are broken): out to a far sea haze
                    float k = Mathf.Clamp01(ClearAir);
                    RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, 180f, k);
                    RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, 700f, k);
                }
                sky = Color.Lerp(sky, sand, storm);
                if (blind > 0f) sky = Color.Lerp(sky, sky * 0.55f, blind);
                RenderSettings.fogColor = sky;
            }
            if (RainBlind > 0f) { RenderSettings.ambientLight *= Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(RainBlind)); sun.intensity *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(RainBlind)); }
            var cam = Camera.main;
            if (cam != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = sky;
            SkyDome.Apply(hour, day, height, glow, cloud, black, Mathf.Max(Mathf.Clamp01(StormFog), Mathf.Clamp01(RainBlind)));   // the HDRI sky over it all

            bool on = day < lampsOnBelow;
            if (on != lampsOn && lamps != null)
            {
                lampsOn = on; LampsOn = on;
                foreach (var l in lamps) if (l != null) l.enabled = on;
            }
        }
    }
}
