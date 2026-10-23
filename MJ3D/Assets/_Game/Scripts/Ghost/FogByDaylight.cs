using UnityEngine;

namespace Ashvale.Ghost
{
    /// <summary>A particle mist that fades out with the light (the nights out here are black, fog and all).</summary>
    public class FogByDaylight : MonoBehaviour
    {
        public ParticleSystem system;
        Color day;
        void Start() { if (system != null) day = system.main.startColor.color; }
        void Update()
        {
            if (system == null) return;
            var s = World.GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            float k = Mathf.Clamp01(World.DayNightLighting.Daylight(hour, Coast.CoastTime.DayStart, Coast.CoastTime.DuskStart) * 1.6f);
            var m = system.main;
            m.startColor = new Color(day.r * k, day.g * k, day.b * k, day.a * k);
        }
    }
}
