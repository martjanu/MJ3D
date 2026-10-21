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
        [Tooltip("With pitch-black nights: the dusk gloom before the black (dark, but shapes still show).")]
        [SerializeField] Color duskAmbient = new Color(0.15f, 0.17f, 0.24f);
        [SerializeField, Range(0f, 1f)] float duskMoon = 0.3f;
        static readonly Color Black = new Color(0.004f, 0.004f, 0.005f);   // not quite zero (some shaders misbehave at exactly 0)

        [Tooltip("Lamps light up when daylight falls below this.")]
        [SerializeField, Range(0f, 1f)] float lampsOnBelow = 0.4f;

        bool lampsOn = true;

        public Light Sun => sun;

        /// <summary>Hour to show when there is no game session (title screen background). -1 = off.</summary>
        public static float PreviewHour { get; set; } = -1f;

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
        static readonly Color MoonBlue = new Color(0.55f, 0.68f, 1f), MoonAmbient = new Color(0.16f, 0.22f, 0.38f), MoonSky = new Color(0.1f, 0.15f, 0.3f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { PreviewHour = -1f; OverrideHour = -1f; StormFog = 0f; Overcast = 0f; StormColor = new Color(0.72f, 0.56f, 0.36f); FullMoon = 0f; RainBlind = 0f; }

        void Update()
        {
            if (OverrideHour >= 0f) { Apply(OverrideHour, pitchBlackNights ? Coast.CoastTime.DayStart : 6f, pitchBlackNights ? Coast.CoastTime.DuskStart : 20f); return; }
            var s = GameSession.Current;
            if (s == null || s.Clock == null)
            {
                if (PreviewHour >= 0f) Apply(PreviewHour, 6f, 20f);
                return;
            }
            // Saltreach keeps its own day: the sun sets at 18:00 into a long dusk, then a short pitch-black night
            if (pitchBlackNights) Apply(s.Clock.Hour, Coast.CoastTime.DayStart, Coast.CoastTime.DuskStart);
            else Apply(s.Clock.Hour, s.Clock.DayStartHour, s.Clock.NightStartHour);
        }

        /// <summary>Daylight 0..1 for an hour (0 at night, rises quickly after sunrise).</summary>
        public static float Daylight(float hour, float sunrise, float sunset)
        {
            float t = (hour - sunrise) / (sunset - sunrise);
            if (t <= 0f || t >= 1f) return 0f;
            return Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 3f);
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
            else sun.transform.rotation = Quaternion.Euler(45f, sunYaw + 150f, 0f);   // moon

            var sunColor = Color.Lerp(lowSunColor, noonColor, Mathf.Clamp01(height * 1.6f));
            sun.color = Color.Lerp(moonColor, sunColor, day);
            float cloud = Mathf.Clamp01(Overcast);
            float black = pitchBlackNights ? Coast.CoastTime.Blackness(hour) : 0f;   // 0 in the dusk gloom, 1 in the dead of night
            float fm = Mathf.Clamp01(FullMoon) * (1f - day);
            black *= 1f - fm;   // a full moon: no black hours
            float moon = Mathf.Lerp(pitchBlackNights ? duskMoon : moonIntensity, 0.75f, fm);
            sun.intensity = Mathf.Lerp(Mathf.Max(0.001f, moon * (1f - black)), dayIntensity, day) * Mathf.Lerp(1f, 0.35f, cloud);
            if (cloud > 0f) sun.color = Color.Lerp(sun.color, new Color(0.75f, 0.8f, 0.85f) * sun.color.maxColorComponent, cloud * 0.7f);
            if (fm > 0f) sun.color = Color.Lerp(sun.color, MoonBlue, fm);
            float lit = day;
            var amb = Color.Lerp(Color.Lerp(Color.Lerp(pitchBlackNights ? duskAmbient : ambientNight, MoonAmbient, fm), Black, black), ambientDay, lit);
            if (pitchBlackNights) RenderSettings.reflectionIntensity = Mathf.Lerp(Mathf.Max(0.01f, 0.35f * (1f - black)), 1f, lit);   // no sky sheen in the black hours
            RenderSettings.ambientLight = cloud > 0f ? Color.Lerp(amb, new Color(0.5f, 0.54f, 0.6f) * Mathf.Lerp(0.15f * (1f - black), 0.85f, lit), cloud * 0.6f) : amb;

            var sky = Color.Lerp(Color.Lerp(Color.Lerp(skyNight, MoonSky, fm), Black, black), Color.Lerp(skyDusk, skyDay, Mathf.Clamp01(height * 2f)), lit);
            if (cloud > 0f) sky = Color.Lerp(sky, new Color(0.52f, 0.56f, 0.6f) * Mathf.Lerp(0.12f * (1f - black), 1f, lit), cloud * 0.75f);
            if (driveFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                float storm = Mathf.Clamp01(StormFog);
                var sand = StormColor * Mathf.Lerp(0.25f, 1f, day);
                float view = Mathf.Clamp(StormViewDistance, 8f, 60f);
                float blind = Mathf.Clamp01(RainBlind);
                RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(fogStart, view * 0.55f, storm), view * 0.62f, blind);
                RenderSettings.fogEndDistance = Mathf.Lerp(Mathf.Lerp(fogEnd, view + 14f, storm), view + 7f, blind);
                sky = Color.Lerp(sky, sand, storm);
                if (blind > 0f) sky = Color.Lerp(sky, sky * 0.55f, blind);
                RenderSettings.fogColor = sky;
            }
            if (RainBlind > 0f) { RenderSettings.ambientLight *= Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(RainBlind)); sun.intensity *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(RainBlind)); }
            var cam = Camera.main;
            if (cam != null && cam.clearFlags == CameraClearFlags.SolidColor) cam.backgroundColor = sky;

            bool on = day < lampsOnBelow;
            if (on != lampsOn && lamps != null)
            {
                lampsOn = on;
                foreach (var l in lamps) if (l != null) l.enabled = on;
            }
        }
    }
}
