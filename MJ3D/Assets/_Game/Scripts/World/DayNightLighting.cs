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
        [Tooltip("Lamps light up when daylight falls below this.")]
        [SerializeField, Range(0f, 1f)] float lampsOnBelow = 0.4f;

        bool lampsOn = true;

        public Light Sun => sun;

        /// <summary>Hour to show when there is no game session (title screen background). -1 = off.</summary>
        public static float PreviewHour { get; set; } = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => PreviewHour = -1f;

        void Update()
        {
            var s = GameSession.Current;
            if (s == null || s.Clock == null)
            {
                if (PreviewHour >= 0f) Apply(PreviewHour, 6f, 20f);
                return;
            }
            Apply(s.Clock.Hour, s.Clock.DayStartHour, s.Clock.NightStartHour);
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
            sun.intensity = Mathf.Lerp(moonIntensity, dayIntensity, day);
            RenderSettings.ambientLight = Color.Lerp(ambientNight, ambientDay, day);

            bool on = day < lampsOnBelow;
            if (on != lampsOn && lamps != null)
            {
                lampsOn = on;
                foreach (var l in lamps) if (l != null) l.enabled = on;
            }
        }
    }
}
