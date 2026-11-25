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
        /// <summary>The air's temperature set from outside (the caves under the mine), or null for the mountain's own.</summary>
        public static float? ForcedCelsius { get; set; }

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

        // ---- the blizzard: a storm of its own, as Chapter II's sandstorm is (the user, 2026-11-17: "a strong blizzard
        // where it snows harder still and you can see very little, like the sandstorms of Chapter II; then the player is
        // slow"; how often, how long, how it comes: "like the sandstorm") ----
        /// <summary>The chance, each day, that a blizzard comes (the sandstorm's own).</summary>
        public const float StormChancePerDay = 0.3f;
        /// <summary>How slow he walks in the thick of it without goggles (the sandstorm's own), and with them.</summary>
        public const float BlizzardSlow = 0.5f, BlizzardSlowGoggles = 0.85f;
        /// <summary>How much of a blizzard's slowing and blinding reaches him inside Emberfall's palisade (the user,
        /// 2026-11-18: "in the village in a blizzard the snow falls thick, but the debuff is smaller than outside"). The
        /// falling snow itself is as thick as anywhere.</summary>
        public const float VillageShare = 0.4f;
        float stormStart = -1f, stormEnd = -1f;
        int rolledDay = -1;
        bool storming;

        /// <summary>
        /// This day's blizzard, from the world seed: none (false), or the hour it starts (6:00 to 20:00 of that day, in
        /// hours since the first day) and ends (six hours to two days later). The same rule as the Sunscar's sandstorm.
        /// </summary>
        public static bool RollStorm(int worldSeed, int day, float chance, out float start, out float end)
        {
            start = end = -1f;
            var rng = new System.Random(worldSeed * 43 + day * 1009);
            if (day <= 1 || rng.NextDouble() >= chance) return false;
            start = (day - 1) * 24f + 6f + (float)rng.NextDouble() * 14f;
            end = start + 6f + (float)rng.NextDouble() * 42f;
            return true;
        }

        /// <summary>Plain snow never slows him (the user, 2026-11-17: "when it just snows, the player doesn't slow
        /// down"); a blizzard does, as much as it has closed in.</summary>
        public static float SnowSlow(Snowfall snow, float strength, bool goggles)
        {
            if (snow != Snowfall.Blizzard) return 1f;
            return Mathf.Lerp(1f, goggles ? BlizzardSlowGoggles : BlizzardSlow, Mathf.Clamp01((strength - 0.4f) / 0.6f));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Sheltered = false; ColdRoof = false; Forced = null; ForcedCelsius = null; }

        void Awake() => Current = this;
        void OnDestroy()
        {
            World.DayNightLighting.Overcast = 0f;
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
                float slow = SnowSlow(c.Snow, c.SnowStrength, Desert.DesertClimate.HeroHasStormGear());
                if (GreyspineManager.InsideEmberfall) slow = Mathf.Lerp(1f, slow, VillageShare);   // (between the houses the wind is broken)
                return ice * slow;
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
            SnowStrength = Mathf.MoveTowards(SnowStrength, Sheltered ? 0f : target, Time.deltaTime * (Snow == Snowfall.Blizzard || SnowStrength > 0.45f ? 0.25f : 0.08f));   // (a blizzard closes in, and lifts, as fast as a sandstorm)
            // a grey sky while it snows (the user, 2026-11-19: "when it snows it must be overcast"): the sun dims and the sky
            // greys over as the snow comes in, the more the heavier, and clears as it stops (indoors too: it's the weather)
            cloud = Mathf.MoveTowards(cloud, OvercastFor(Snow), Time.deltaTime * 0.12f);
            World.DayNightLighting.Overcast = cloud;
            Celsius = (ForcedCelsius ?? MountainWeather.Celsius(baseAltitude + y * altitudePerMeter, hour, day, Snow)) + (ColdRoof ? RoofCelsius : 0f);
            FireHeat = hero == null ? 0f : WarmthAura.Active ? 1f : WarmthSource.Heat(hero.transform.position);
            ByFire = FireHeat > 0f;
            Ambient = Sheltered && !ColdRoof || ByFire ? 0f : MountainWeather.Ambient(Celsius);
            Look();
        }

        float cloud;
        /// <summary>How grey the sky is for this snow (0 clear .. 1 a blizzard's).</summary>
        public static float OvercastFor(Snowfall snow) => snow == Snowfall.Blizzard ? 1f : snow == Snowfall.Light ? 0.6f : 0f;

        /// <summary>Snow starts now and keeps on for the rest of this three-hour stretch (the first snow).</summary>
        public void BeginSnow(Snowfall snow)
        {
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            int day = s != null && s.Clock != null ? s.Clock.Day : 1;
            rolledBlock = day * 8 + Mathf.FloorToInt(hour / 3f);
            if (snow == Snowfall.Blizzard) { stormStart = (day - 1) * 24f + hour; stormEnd = stormStart + 3f; storming = true; }
            Snow = snow;
            SnowStrength = Mathf.Max(SnowStrength, snow == Snowfall.Blizzard ? 0.7f : 0.3f);
        }

        /// <summary>The weather now. A blizzard is a storm of its own (<see cref="RollStorm"/>: three days in ten, six
        /// hours to two days long, said as it comes and as it goes); between blizzards each three-hour stretch is clear
        /// or has plain snow, rolled from the world seed. A region with no blizzard chance (the foothills, the caves)
        /// has none.</summary>
        void RollSnow(GameSession s, int day, float hour, float y)
        {
            if (Forced.HasValue) { Snow = Forced.Value; return; }
            int seed = s != null ? s.WorldSeed : 7;
            float now = (day - 1) * 24f + hour;
            if (day != rolledDay && now > stormEnd)
            {
                rolledDay = day;
                bool here = blizzardChance > 0f || blizzardChanceHigh > 0.1f;
                if (!here || !RollStorm(seed, day, StormChancePerDay, out stormStart, out stormEnd)) { stormStart = stormEnd = -1f; }
            }
            bool storm = now >= stormStart && now < stormEnd;
            if (storm != storming)
            {
                storming = storm;
                if (!Cinematics.Cutscene.Active)
                    Core.UIMessageEvent.Warn(storm ? "A blizzard rolls down off the peaks! You can barely see your own hands." : "The blizzard blows itself out.");
            }
            if (storm) { Snow = Snowfall.Blizzard; return; }
            int block = day * 8 + Mathf.FloorToInt(hour / 3f);
            if (block == rolledBlock && Snow != Snowfall.Blizzard) return;
            rolledBlock = block;
            var rng = new System.Random(seed * 41 + block * 7919);
            Snow = rng.NextDouble() < lightChance ? Snowfall.Light : Snowfall.Clear;
        }

        /// <summary>The falling snow around the camera and the white wall of a blizzard.</summary>
        void Look()
        {
            // plain snow leaves him his sight; a blizzard takes it, as a sandstorm does (goggles give most of it back)
            float fog = Mathf.Clamp01((SnowStrength - 0.45f) / 0.55f);
            bool goggles = Desert.DesertClimate.HeroHasStormGear();
            DayNightLighting.StormColor = new Color(0.86f, 0.89f, 0.94f);
            DayNightLighting.StormFog = fog * (goggles ? 0.3f : 1f) * (GreyspineManager.InsideEmberfall ? VillageShare : 1f);
            var cam = Camera.main;
            var h = Player.Hero.Current;
            if (cam != null && h != null) DayNightLighting.StormViewDistance = Vector3.Distance(cam.transform.position, h.transform.position) + Mathf.Lerp(4f, 0f, fog);
            EnsureFlakes();
            var em = flakes.emission; em.rateOverTime = SnowStrength * 900f + fog * 2600f * (goggles ? 0.5f : 1f);   // a blizzard: far thicker still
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
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f); m.maxParticles = 16000; m.simulationSpace = ParticleSystemSimulationSpace.World;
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
