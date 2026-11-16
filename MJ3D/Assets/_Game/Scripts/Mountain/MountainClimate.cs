using Ashvale.Survival;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The Greyspine's weather in one place (Chapter VIII; the numbers are <see cref="MountainWeather"/>'s): the outside
    /// temperature where the hero stands (his altitude: the region's base height plus how high he has climbed), the
    /// snow (clear, light snow, a blizzard; rolled per three game hours, more and worse higher up), how it feels to his
    /// body, and the blizzard's look: snow driving past the camera, a white wall of fog, slower walking (goggles help).
    /// A fire nearby (<see cref="WarmthSource"/>) and shelter (<see cref="Sheltered"/>, a house) keep the cold out.
    /// Lives in each mountain scene; <see cref="HeroDesertNeeds"/> and <see cref="HeroWetness"/> read it.
    /// </summary>
    public class MountainClimate : MonoBehaviour
    {
        public static MountainClimate Current { get; private set; }

        [Tooltip("The altitude (m) of y = 0 in this region.")]
        public float baseAltitude = 600f;
        [Tooltip("Metres of real altitude per metre of scene height (the scene's mountains are smaller than real ones).")]
        public float altitudePerMeter = 10f;
        [Tooltip("Chance of light snow / a blizzard in a three-hour stretch, at the region's base and at its top.")]
        [Range(0f, 1f)] public float lightChance = 0.3f, blizzardChance = 0.08f, blizzardChanceHigh = 0.22f;
        [Tooltip("The scene height where the blizzard chance reaches its high value.")]
        public float highY = 100f;

        /// <summary>The hero is under a roof (a house sets it while he's inside): no cold, no snow, he dries.</summary>
        public static bool Sheltered { get; set; }
        /// <summary>Under a roof whose hearth is out (the guest house, the user, 2026-11-17: "in the house it is always
        /// warmer than outside"): <see cref="Sheltered"/> still (no snow, no wind), but the air is only
        /// <see cref="RoofCelsius"/> degrees warmer than the open, and the cold still builds in it.</summary>
        public static bool ColdRoof { get; set; }
        public const float RoofCelsius = 10f;
        /// <summary>Cutscenes and tests: force the snow. Null = the weather decides.</summary>
        public static Snowfall? Forced { get; set; }

        /// <summary>The outside temperature where the hero is (°C).</summary>
        public float Celsius { get; private set; } = 5f;
        public Snowfall Snow { get; private set; }
        /// <summary>0..1, eased: how hard it's snowing right now (the look and the slowing follow it).</summary>
        public float SnowStrength { get; private set; }
        /// <summary>The air on the body's scale (0 fine .. -1), with fire and shelter taken in.</summary>
        public float Ambient { get; private set; }
        /// <summary>A fire within reach (warms and dries).</summary>
        public bool ByFire { get; private set; }
        /// <summary>How much of a fire's heat reaches him, 0 (none) .. 1 (right by it): it falls with the distance.</summary>
        public float FireHeat { get; private set; }

        int rolledBlock = -1;
        ParticleSystem flakes;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Sheltered = false; ColdRoof = false; Forced = null; }

        void Awake() => Current = this;
        void OnDestroy()
        {
            if (Current != this) return;
            Current = null; Sheltered = false; ColdRoof = false;
            DayNightLighting.StormFog = 0f;
        }

        /// <summary>Movement multiplier from the snow (1 = none): a blizzard slows him, goggles help.</summary>
        public static float Slow
        {
            get
            {
                var c = Current;
                if (c == null) return 1f;
                float ice = IceSheet.HeroOnIce && !IceSheet.HasCrampons ? 0.5f : 1f;   // slipping on bare ice
                if (Sheltered || c.SnowStrength <= 0.01f) return ice;
                float worst = Desert.DesertClimate.HeroHasStormGear() ? 0.85f : 0.6f;
                return ice * Mathf.Lerp(1f, worst, Mathf.Clamp01((c.SnowStrength - 0.4f) / 0.6f));
            }
        }

        void Update()
        {
            var s = GameSession.Current;
            var hero = Player.Hero.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            int day = s != null && s.Clock != null ? s.Clock.Day : 1;
            float y = hero != null ? hero.transform.position.y - transform.position.y : 0f;
            RollSnow(s, day, hour, y);
            float target = Snow == Snowfall.Blizzard ? 1f : Snow == Snowfall.Light ? 0.4f : 0f;
            SnowStrength = Mathf.MoveTowards(SnowStrength, Sheltered ? 0f : target, Time.deltaTime * 0.08f);
            Celsius = MountainWeather.Celsius(baseAltitude + y * altitudePerMeter, hour, day, Snow) + (ColdRoof ? RoofCelsius : 0f);
            FireHeat = hero == null ? 0f : WarmthAura.Active ? 1f : WarmthSource.Heat(hero.transform.position);
            ByFire = FireHeat > 0f;
            Ambient = Sheltered && !ColdRoof || ByFire ? 0f : MountainWeather.Ambient(Celsius);
            Look();
        }

        /// <summary>Snow starts now and keeps on for the rest of this three-hour stretch (the first snow).</summary>
        public void BeginSnow(Snowfall snow)
        {
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            int day = s != null && s.Clock != null ? s.Clock.Day : 1;
            rolledBlock = day * 8 + Mathf.FloorToInt(hour / 3f);
            Snow = snow;
            SnowStrength = Mathf.Max(SnowStrength, snow == Snowfall.Blizzard ? 0.7f : 0.3f);
        }

        /// <summary>The snow for this three-hour stretch, rolled from the world seed (higher up, more blizzards).</summary>
        void RollSnow(GameSession s, int day, float hour, float y)
        {
            if (Forced.HasValue) { Snow = Forced.Value; return; }
            int block = day * 8 + Mathf.FloorToInt(hour / 3f);
            if (block == rolledBlock) return;
            rolledBlock = block;
            var rng = new System.Random((s != null ? s.WorldSeed : 7) * 41 + block * 7919);
            float bliz = Mathf.Lerp(blizzardChance, blizzardChanceHigh, Mathf.Clamp01(y / Mathf.Max(1f, highY)));
            double r = rng.NextDouble();
            var was = Snow;
            Snow = r < bliz ? Snowfall.Blizzard : r < bliz + lightChance ? Snowfall.Light : Snowfall.Clear;
            if (Snow == Snowfall.Blizzard && was != Snowfall.Blizzard && !Cinematics.Cutscene.Active)
                Core.UIMessageEvent.Warn("A blizzard sweeps down the mountain. You can barely see.");
        }

        /// <summary>The falling snow around the camera and the white wall of a blizzard.</summary>
        void Look()
        {
            float fog = Mathf.Clamp01((SnowStrength - 0.3f) / 0.7f);
            bool goggles = Desert.DesertClimate.HeroHasStormGear();
            DayNightLighting.StormColor = new Color(0.86f, 0.89f, 0.94f);
            DayNightLighting.StormFog = fog * (goggles ? 0.55f : 1f);
            var cam = Camera.main;
            var h = Player.Hero.Current;
            if (cam != null && h != null) DayNightLighting.StormViewDistance = Vector3.Distance(cam.transform.position, h.transform.position) + 4f;
            EnsureFlakes();
            var em = flakes.emission; em.rateOverTime = SnowStrength * 900f;
            var vel = flakes.velocityOverLifetime;
            vel.x = new ParticleSystem.MinMaxCurve(1f + SnowStrength * 9f, 2f + SnowStrength * 14f);   // a blizzard drives the snow sideways
            if (cam != null) flakes.transform.position = cam.transform.position + cam.transform.forward * 10f + Vector3.up * 6f;
        }

        void EnsureFlakes()
        {
            if (flakes != null) return;
            var go = new GameObject("Falling Snow");
            go.transform.SetParent(transform, false);
            flakes = go.AddComponent<ParticleSystem>();
            flakes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = flakes.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f); m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f); m.maxParticles = 5000; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new Color(1f, 1f, 1f, 0.9f);
            var sh = flakes.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(45f, 2f, 45f);
            var vel = flakes.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.y = new ParticleSystem.MinMaxCurve(-3.5f, -2.2f); vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var noise = flakes.noise; noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.4f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Alpha, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flakes.Play();
        }
    }
}
