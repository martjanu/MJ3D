using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Coast
{
    public enum CoastSky { Clear, Overcast, Rain }

    /// <summary>
    /// Saltreach weather, rolled for every day and every night from the world seed (like the desert storms):
    /// clear, overcast, or heavy rain driving in from the sea. Rain can come by day or by night and may last the
    /// whole night. A downpour closes the fog in (a rain hat keeps your sight) and slows you (a raincoat doesn't);
    /// the fishmen are much stronger in it (<see cref="Downpour"/>).
    /// </summary>
    public class CoastWeather : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float rainChance = 0.28f;
        [SerializeField, Range(0f, 1f)] float overcastChance = 0.3f;

        public static CoastWeather Current { get; private set; }
        /// <summary>Cutscenes force a sky (null = the rolled weather).</summary>
        public static CoastSky? Forced;
        /// <summary>The story wants rain now (Tobias's long walk to your camp): it pours, whatever was rolled.</summary>
        public static bool StoryRain;

        public CoastSky Sky { get; private set; }
        /// <summary>0..1 how hard it is raining right now.</summary>
        public float RainStrength { get; private set; }
        public float Cloud { get; private set; }
        public bool Raining => RainStrength > 0.2f;

        /// <summary>Heavy rain right now: the fishmen are much stronger (later steps).</summary>
        public static bool Downpour => Current != null && Current.RainStrength > 0.6f;
        /// <summary>Movement multiplier from the rain (1 = none). A raincoat or a roof cancels it.</summary>
        public static float RainSlow { get; private set; } = 1f;

        int rolledSegment = int.MinValue;
        float rainFrom, rainTo;   // absolute hours
        bool overcastSeg;
        ParticleSystem rain, splash;
        bool announced;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; Forced = null; RainSlow = 1f; StoryRain = false; }

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            RainSlow = 1f;
            DayNightLighting.StormFog = 0f;
            DayNightLighting.RainBlind = 0f;
            DayNightLighting.Overcast = 0f;
            DayNightLighting.StormColor = new Color(0.72f, 0.56f, 0.36f);
        }

        /// <summary>No rain until the keeper's second job (thirty fish) is done; from then on the storms come in.</summary>
        public static bool RainUnlocked(GameSession s) =>
            s != null && s.Quests.StateOf(CoastManager.FishQuest) == Quests.QuestState.TurnedIn;

        /// <summary>The day (clock Day number) whose dawn brings the first rain: the morning after Thirty Fish is handed in.</summary>
        public const string FirstRainKey = "ch3_first_rain_day";
        /// <summary>The first rain starts at dawn and lasts long, well into the dusk.</summary>
        const float FirstRainHours = 15f;

        /// <summary>Remember when the first rain comes (called when the fish are handed in).</summary>
        public static void ScheduleFirstRain(GameSession s)
        {
            if (s == null || s.Clock == null || s.Flags.HasNumber(FirstRainKey)) return;
            s.Flags.SetNumber(FirstRainKey, s.Clock.Hour >= 6f ? s.Clock.Day + 1 : s.Clock.Day);
        }

        static bool FirstRainWindow(GameSession s, float abs, out bool before)
        {
            before = true;
            if (s == null || !s.Flags.HasNumber(FirstRainKey)) return false;
            float from = (s.Flags.Number(FirstRainKey) - 1) * 24f + 6f;
            before = abs < from;
            return abs >= from && abs < from + FirstRainHours;
        }

        static float AbsHour(GameSession s) => s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : 12f;

        /// <summary>Day segment 6..20, night segment 20..6 (next morning). Index counts them from day 1's dawn.</summary>
        static int SegmentOf(float abs, out float start, out float end)
        {
            float t = abs - 6f;
            int day = Mathf.FloorToInt(t / 24f);
            float inDay = t - day * 24f;
            bool night = inDay >= 14f;
            start = day * 24f + 6f + (night ? 14f : 0f);
            end = start + (night ? 10f : 14f);
            return day * 2 + (night ? 1 : 0);
        }

        void Roll(GameSession s, int seg, float start, float end)
        {
            rolledSegment = seg;
            var rng = new System.Random((s != null ? s.WorldSeed : 7) * 71 + seg * 2311 + 5);
            double r = rng.NextDouble();
            rainFrom = rainTo = -1f;
            overcastSeg = false;
            if (seg <= 0) return;   // the arrival day is always fine
            float len = end - start;
            if (r < rainChance)
            {
                bool night = (seg & 1) == 1;
                float startAt = (float)rng.NextDouble() * len * 0.5f;
                float lasts = night && rng.NextDouble() < 0.45 ? len - startAt : len * (0.3f + (float)rng.NextDouble() * 0.45f);   // a night of rain, or half a day
                rainFrom = start + startAt; rainTo = Mathf.Min(end, rainFrom + lasts);
                overcastSeg = true;
            }
            else if (r < rainChance + overcastChance) overcastSeg = true;
        }

        void Update()
        {
            var s = GameSession.Current;
            float now = AbsHour(s);
            int seg = SegmentOf(now, out float a, out float b);
            if (seg != rolledSegment) Roll(s, seg, a, b);

            // the first rain is set (the morning after the fish); before it none, after it the rolled weather
            bool first = FirstRainWindow(s, now, out bool beforeFirst);
            bool rainy = StoryRain || (RainUnlocked(s) && (first || (!beforeFirst && now >= rainFrom && now < rainTo)));
            if (RainUnlocked(s) && beforeFirst && !first && s != null && !s.Flags.HasNumber(FirstRainKey)) ScheduleFirstRain(s);   // older saves
            CoastSky sky = Forced ?? (rainy ? CoastSky.Rain : overcastSeg ? CoastSky.Overcast : CoastSky.Clear);
            if (sky != Sky)
            {
                bool wasRain = Sky == CoastSky.Rain;
                Sky = sky;
                if (!Forced.HasValue && !Cinematics.Cutscene.Active && announced)
                {
                    if (sky == CoastSky.Rain) UIMessageEvent.Warn("Rain comes driving in off the sea. Something stirs in the water...");
                    else if (wasRain) UIMessageEvent.Show("The rain eases off.", new Color(0.7f, 0.8f, 0.9f));
                }
            }
            announced = true;
            float targetRain = sky == CoastSky.Rain ? 1f : 0f;
            float targetCloud = sky == CoastSky.Clear ? 0f : sky == CoastSky.Overcast ? 0.6f : 1f;
            float k = Forced.HasValue ? 3f : 0.12f;
            RainStrength = Mathf.MoveTowards(RainStrength, targetRain, Time.deltaTime * k);
            Cloud = Mathf.MoveTowards(Cloud, Mathf.Max(targetCloud, RainStrength), Time.deltaTime * k);

            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            bool roof = HeroUnderRoof();
            bool hat = inv != null && inv.HasRainHat(), coat = inv != null && inv.HasRainCoat();
            float wet = RainStrength * (roof ? 0.35f : 1f);

            DayNightLighting.Overcast = Cloud;
            DayNightLighting.StormColor = new Color(0.42f, 0.47f, 0.52f);
            DayNightLighting.StormFog = wet * (hat ? 0.3f : 0.92f);
            // a downpour without a rain hat: you can barely see past the end of your arm
            DayNightLighting.RainBlind = wet * (hat ? 0.25f : 1f);
            var cam = Camera.main;
            if (cam != null && hero != null) DayNightLighting.StormViewDistance = Vector3.Distance(cam.transform.position, hero.transform.position);
            RainSlow = roof || coat || Cinematics.Cutscene.Active ? 1f : Mathf.Lerp(1f, 0.55f, RainStrength);

            EnsureParticles();
            var em = rain.emission; em.rateOverTime = 2600f * RainStrength * (roof ? 0f : 1f);
            var em2 = splash.emission; em2.rateOverTime = 160f * RainStrength * (roof ? 0f : 1f);
            if (cam != null || hero != null)
            {
                // the rain falls around the hero (never right in front of the lens)
                Vector3 g = hero != null ? hero.transform.position : cam.transform.position + cam.transform.forward * 12f;
                rain.transform.position = g + Vector3.up * 14f;
                splash.transform.position = new Vector3(g.x, g.y + 0.05f, g.z);
            }
        }

        static bool HeroUnderRoof()
        {
            foreach (var b in BuildingInterior.All) if (b != null && b.HeroInside) return true;
            return TowerLevels.HeroInside;   // the lighthouse
        }

        void EnsureParticles()
        {
            if (rain != null) return;
            // falling streaks, slanted by the sea wind
            var go = new GameObject("Rain");
            go.transform.SetParent(transform, false);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = rain.main; m.loop = true; m.startLifetime = 0.85f; m.startSpeed = 0f;
            m.startSize3D = true; m.startSizeX = 0.04f; m.startSizeY = 0.7f; m.startSizeZ = 0.04f;
            m.startColor = new Color(0.75f, 0.82f, 0.9f, 0.45f); m.maxParticles = 3000; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = rain.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(44f, 1f, 44f);
            var vel = rain.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-3.5f, -2.5f); vel.y = new ParticleSystem.MinMaxCurve(-22f, -18f); vel.z = new ParticleSystem.MinMaxCurve(-5f, -3.5f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1.5f;
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Spark, VFX.VfxBlend.Alpha, 1f);
            rain.Play();

            // little splash rings around the hero
            var sgo = new GameObject("Rain Splashes");
            sgo.transform.SetParent(transform, false);
            splash = sgo.AddComponent<ParticleSystem>();
            splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = splash.main; sm.loop = true; sm.startLifetime = 0.35f; sm.startSpeed = 0f; sm.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            sm.startColor = new Color(0.8f, 0.86f, 0.92f, 0.35f); sm.maxParticles = 400; sm.simulationSpace = ParticleSystemSimulationSpace.World;
            var ss = splash.shape; ss.shapeType = ParticleSystemShapeType.Circle; ss.radius = 14f; ss.rotation = new Vector3(90f, 0f, 0f);
            var sz = splash.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.3f, 1f, 1.2f));
            var col = splash.colorOverLifetime; col.enabled = true;
            var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = gr;
            var sr = sgo.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            sr.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Ring, VFX.VfxBlend.Alpha, 1f);
            splash.Play();
        }
    }
}
