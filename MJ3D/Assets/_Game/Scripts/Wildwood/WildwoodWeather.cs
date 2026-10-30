using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The Wildwood's weather (design: "night, rain and fog are the time to travel"):
    /// <list type="bullet">
    /// <item>Rain comes in spells, rolled from the world seed for every six-hour block (<see cref="RainAt"/>): the same
    /// game gets the same showers. The first block of the chapter is dry.</item>
    /// <item>Rain shortens the hunters' sight and covers his footsteps (<see cref="WildwoodManager.Rain"/>), greys the sky
    /// and closes the fog in a little; it falls around the hero, and you hear it.</item>
    /// <item>The marsh is always in fog.</item>
    /// </list>
    /// </summary>
    public class WildwoodWeather : MonoBehaviour
    {
        public const float BlockHours = 6f, RainChance = 0.3f;

        public float RainStrength { get; private set; }
        public bool Raining => RainStrength > 0.2f;
        ParticleSystem rain, splash;
        bool wasRaining, announced;
        float fog, smoke;

        static readonly Color FenFog = new Color(0.5f, 0.56f, 0.52f), RainGrey = new Color(0.42f, 0.47f, 0.5f), Smoke = new Color(0.3f, 0.26f, 0.22f);

        /// <summary>Is it raining at this hour of the game (hours since day 1's midnight)? Plain and seeded (tests).</summary>
        public static bool RainAt(int seed, float absHour, float startAbsHour)
        {
            if (absHour < startAbsHour + BlockHours) return false;   // the chapter opens dry
            int block = Mathf.FloorToInt(absHour / BlockHours);
            var rng = new System.Random(seed * 131 + block * 7919 + 77);
            if (rng.NextDouble() >= RainChance) return false;
            float from = block * BlockHours + (float)rng.NextDouble() * 2.5f;
            float to = from + 2f + (float)rng.NextDouble() * 3.5f;
            return absHour >= from && absHour < to;
        }

        public const string StartHourKey = "ch7_start_hour";

        static float AbsHour(GameSession s) => s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : 12f;

        void OnDestroy()
        {
            DayNightLighting.StormFog = 0f;
            DayNightLighting.Overcast = 0f;
            DayNightLighting.RainBlind = 0f;
            DayNightLighting.StormColor = new Color(0.72f, 0.56f, 0.36f);
        }

        void Update()
        {
            var s = GameSession.Current;
            var wm = WildwoodManager.Current;
            float now = AbsHour(s);
            if (s != null && !s.Flags.HasNumber(StartHourKey)) s.Flags.SetNumber(StartHourKey, Mathf.FloorToInt(now));
            float start = s != null ? s.Flags.Number(StartHourKey) : 0f;
            bool under = wm != null && !WildwoodStory.Ch9 && wm.Region >= WildwoodStory.Village;   // the hamlet is under the hill
            bool raining = !Cinematics.Cutscene.Active && !under && RainAt(s != null ? s.WorldSeed : 7, now, start);
            RainStrength = Mathf.MoveTowards(RainStrength, raining ? 1f : 0f, Time.deltaTime * 0.12f);
            if (wm != null) wm.Rain = RainStrength;
            FoliageWind.Set(RainStrength);   // the trees toss in the rain

            bool r = Raining;
            if (r != wasRaining)
            {
                if (announced && !Cinematics.Cutscene.Active)
                    UIMessageEvent.Show(r ? "Rain. It drums on the leaves and hides your steps — a good time to move." : "The rain eases off. The wood goes quiet again.", new Color(0.7f, 0.8f, 0.9f));
                wasRaining = r;
            }
            announced = true;

            bool fen = wm != null && wm.ActiveRegion != null && wm.ActiveRegion.fog;
            fog = Mathf.MoveTowards(fog, fen ? 1f : 0f, Time.deltaTime * 0.5f);
            // the fen fire's smoke closes in round the hero, brown-grey
            smoke = Mathf.MoveTowards(smoke, FenFire.Current != null ? FenFire.Current.SmokeAtHero : 0f, Time.deltaTime * 0.8f);
            DayNightLighting.Overcast = Mathf.Max(Mathf.Max(RainStrength, fog * 0.5f), smoke * 0.6f);
            DayNightLighting.StormColor = Color.Lerp(Color.Lerp(RainGrey, FenFog, fog), Smoke, smoke);
            DayNightLighting.StormFog = Mathf.Max(Mathf.Max(RainStrength * 0.55f, fog * 0.75f), smoke * 0.95f);
            DayNightLighting.RainBlind = 0f;
            var hero = Hero.Current;
            var cam = Camera.main;
            if (cam != null && hero != null) DayNightLighting.StormViewDistance = Vector3.Distance(cam.transform.position, hero.transform.position);

            if (rain == null) VFX.RainParticles.Build(transform, out rain, out splash);
            if (hero != null) VFX.RainParticles.Drive(rain, splash, RainStrength, hero.transform.position);
        }
    }
}
