using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// The canopy's weather (the user: rain that can come very, very hard; strong wind that sways the trees and the
    /// bridges; no fog and no snow). Six-hour blocks, decided by the save's seed and the block's number, so a load sees
    /// the same sky. Mostly look and sound: the rain, its drumming, a grey sky; the bridges swing harder in the wind
    /// (<see cref="BridgeSway"/>). The fire night forces a storm that dies down (<see cref="ForceStorm"/>).
    /// </summary>
    public class CanopyWeather : MonoBehaviour
    {
        public const float BlockHours = 6f;
        /// <summary>Absolute hour until which the sky stays dry (the arrival's evening).</summary>
        public const string DryUntilKey = "ch10_dry_until";

        /// <summary>0 calm … 1 a gale.</summary>
        public static float Wind { get; private set; }
        /// <summary>0 dry … 1 the hardest rain.</summary>
        public static float Rain { get; private set; }
        /// <summary>0..1 a storm forced by the story (the fire night); −1 = the sky's own weather.</summary>
        public static float ForceStorm { get; set; } = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Wind = 0f; Rain = 0f; ForceStorm = -1f; }

        ParticleSystem rain, splash;
        float rainNow, windNow;

        /// <summary>The block's weather: rain (0 for none, else 0.35 … 1) and wind (0.1 … 1), the same for a seed and block.</summary>
        public static void Of(int seed, int block, out float rainAmount, out float windAmount)
        {
            var r = new System.Random(seed * 7919 + block * 104729);
            double roll = r.NextDouble();
            rainAmount = roll < 0.55 ? 0f : roll < 0.8 ? 0.35f + (float)r.NextDouble() * 0.3f : 0.75f + (float)r.NextDouble() * 0.25f;
            windAmount = 0.1f + (float)r.NextDouble() * 0.5f + rainAmount * 0.4f;
            windAmount = Mathf.Clamp01(windAmount);
        }

        void Start()
        {
            VFX.RainParticles.Build(transform, out rain, out splash);
        }

        void OnDestroy()
        {
            DayNightLighting.Overcast = 0f;
            Wildwood.FoliageWind.Set(0f);
            ForceStorm = -1f;
            Wind = 0f; Rain = 0f;
        }

        void Update()
        {
            var s = GameSession.Current;
            float targetRain = 0f, targetWind = 0.2f;
            if (ForceStorm >= 0f) { targetRain = ForceStorm; targetWind = Mathf.Max(0.3f, ForceStorm); }
            else if (s != null && s.Clock != null)
            {
                float abs = (s.Clock.Day - 1) * 24f + s.Clock.Hour;
                int block = Mathf.FloorToInt(abs / BlockHours);
                Of(s.WorldSeed, block, out targetRain, out targetWind);
                if (abs < s.Flags.Number(DryUntilKey)) { targetRain = 0f; targetWind = Mathf.Min(targetWind, 0.35f); }
            }
            rainNow = Mathf.MoveTowards(rainNow, targetRain, Time.deltaTime * 0.05f);
            windNow = Mathf.MoveTowards(windNow, targetWind, Time.deltaTime * 0.05f);
            Rain = rainNow; Wind = windNow;
            DayNightLighting.Overcast = Mathf.Clamp01(rainNow * 0.85f + windNow * 0.1f);
            var h = Hero.Current;
            if (h != null && rain != null) VFX.RainParticles.Drive(rain, splash, rainNow, h.transform.position);
            Wildwood.FoliageWind.Set(windNow);
        }
    }
}
