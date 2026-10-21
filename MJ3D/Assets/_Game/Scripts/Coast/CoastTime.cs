using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// Saltreach's day: half of it is day (06:00–18:00, the sun up fast in the morning), almost a third is dusk
    /// (18:00–01:12: the light gone but shapes still showing in a grey-blue gloom), and the last fifth is true night
    /// (01:12–06:00: pitch black, nothing without a light). Lighting, the hero's lantern and the fishmen read it:
    /// fishmen begin crawling out through dusk, a few at a time, and in the black hours they are twice as strong.
    /// </summary>
    public static class CoastTime
    {
        public const float DayStart = 6f, DuskStart = 18f, BlackStart = 1.2f;
        /// <summary>Hours over which dusk thickens into black, and black thins before sunrise.</summary>
        const float FallIn = 1f, LiftOut = 0.5f;

        public enum Phase { Day, Dusk, Night }

        public static Phase At(float hour)
        {
            hour = Wrap(hour);
            if (hour >= DayStart && hour < DuskStart) return Phase.Day;
            if (hour >= DuskStart || hour < BlackStart) return Phase.Dusk;
            return Phase.Night;
        }

        /// <summary>Too dark to see well without a light (dusk or night).</summary>
        public static bool IsDark(float hour) => At(hour) != Phase.Day;

        /// <summary>0 = day or dusk gloom, 1 = pitch black. Eases in during the last hour of dusk, out just before sunrise.</summary>
        public static float Blackness(float hour)
        {
            hour = Wrap(hour);
            if (hour >= BlackStart - FallIn && hour < BlackStart) return Smooth((hour - (BlackStart - FallIn)) / FallIn);
            if (hour >= BlackStart && hour < DayStart - LiftOut) return 1f;
            if (hour >= DayStart - LiftOut && hour < DayStart) return Smooth((DayStart - hour) / LiftOut);
            return 0f;
        }

        /// <summary>How hard fishmen hit and how much they take: 1 by dusk, 2 in the black hours.</summary>
        public static float FishmanPower(float hour) => 1f + Blackness(hour);

        /// <summary>0..1 how many of the night's fishmen are out: none by day, more and more through dusk, all at night.</summary>
        public static float FishmanTide(float hour)
        {
            hour = Wrap(hour);
            switch (At(hour))
            {
                case Phase.Day: return 0f;
                case Phase.Night: return 1f;
                default:
                    float since = hour >= DuskStart ? hour - DuskStart : hour + 24f - DuskStart;
                    float duskLength = BlackStart + 24f - DuskStart;
                    return Mathf.Clamp01(since / duskLength);
            }
        }

        static float Wrap(float h) { h %= 24f; return h < 0f ? h + 24f : h; }
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
    }
}
