using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// The Sunscar's weather in one place: the ambient temperature the hero's body drifts toward (scorching at
    /// midday, mild at dawn and dusk, cold at night; the village and its pool are always comfortable), and the
    /// sandstorms (rolled per day from the world seed, lasting up to two days): thick sand fog, blowing dust,
    /// very slow walking unless the hero carries goggles. Lives in the desert scene.
    /// </summary>
    public class DesertClimate : MonoBehaviour
    {
        public static DesertClimate Current { get; private set; }

        [Tooltip("Inside this radius of the village centre it's always comfortable (shade, the pool, wind-breaks).")]
        public float villageRadius = 58f;
        public Vector3 villageCenter = Vector3.zero;
        [Range(0f, 1f)] public float stormChancePerDay = 0.3f;

        /// <summary>-1 freezing .. 0 comfortable .. +1 scorching.</summary>
        public float Ambient { get; private set; }
        public bool InVillage { get; private set; }
        /// <summary>A strong storm (or, in the storm season, a gust): slow walking without goggles, more monsters.</summary>
        public bool Storm { get; private set; }
        public float StormStrength { get; private set; }
        /// <summary>
        /// Chapter II, from "The Lay of the Land" on: the Sunscar never stops blowing. A haze of sand always hangs
        /// over the dunes (from Sunwell you can't see the horizon), now and then a hard gust tears through, and on a
        /// rare calm day it all settles.
        /// </summary>
        public bool StormSeason => Chapter2Story.StormSeason;
        /// <summary>Cutscenes: force a clear sky (the port) or a full storm. Null = the weather decides.</summary>
        public static float? CinematicStorm;
        /// <summary>Village cutscenes (the storm rolling in, the quakes): a churning wall of sand just past
        /// Sunwell's walls, so a few metres beyond them everything is lost in the storm.</summary>
        public static bool CinematicWall;
        float gustUntil = -1f, nextGust = -1f;
        StormWall wall, closeWall;
        public string ZoneName => InVillage ? "Village" : "Open desert";

        ParticleSystem dust;
        float stormStartHour = -1f, stormEndHour = -1f;
        int rolledDay = -1;

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; DayNightLighting.StormFog = 0f; }

        /// <summary>Ambient temperature for an hour of the day in the open desert.</summary>
        public static float AmbientForHour(float h)
        {
            h = Mathf.Repeat(h, 24f);
            const float night = -0.8f, edge = -0.05f;
            if (h >= 6f && h <= 20f)
            {
                float v = Mathf.Sin((h - 6f) / 14f * Mathf.PI);   // 0 at 6 and 20, 1 at 13
                return Mathf.Lerp(edge, 1f, Mathf.Pow(Mathf.Clamp01(v), 1.6f));
            }
            if (h > 20f && h < 22.5f) return Mathf.Lerp(edge, night, (h - 20f) / 2.5f);
            if (h > 4f && h < 6f) return Mathf.Lerp(night, edge, (h - 4f) / 2f);
            return night;
        }

        void Update()
        {
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            var hero = Player.Hero.Current;
            InVillage = hero != null && Flat(hero.transform.position - villageCenter) <= villageRadius;
            Ambient = InVillage ? 0f : AmbientForHour(hour);
            UpdateStorm(s, hour);
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        // ---------------- sandstorms ----------------

        float AbsHour(GameSession s) => s != null && s.Clock != null ? (s.Clock.Day - 1) * 24f + s.Clock.Hour : 12f;

        void UpdateStorm(GameSession s, float hour)
        {
            if (StormSeason || CinematicStorm.HasValue) { UpdateSeason(s); return; }
            if (wall != null) wall.Show(0f);
            if (closeWall != null) closeWall.Show(0f);
            float now = AbsHour(s);
            int day = s != null && s.Clock != null ? s.Clock.Day : 1;
            if (day != rolledDay && now > stormEndHour)
            {
                rolledDay = day;
                var rng = new System.Random((s != null ? s.WorldSeed : 7) * 31 + day * 977);
                if (day > 1 && rng.NextDouble() < stormChancePerDay)
                {
                    stormStartHour = (day - 1) * 24f + 6f + (float)rng.NextDouble() * 14f;
                    stormEndHour = stormStartHour + 6f + (float)rng.NextDouble() * 42f;   // up to two days
                }
            }
            bool storm = now >= stormStartHour && now < stormEndHour;
            if (storm != Storm)
            {
                Storm = storm;
                Core.UIMessageEvent.Warn(storm ? "A sandstorm rolls in over the dunes!" : "The sandstorm dies down.");
            }
            StormStrength = Mathf.MoveTowards(StormStrength, Storm ? 1f : 0f, Time.deltaTime * 0.25f);
            bool goggles = HeroHasStormGear();
            DayNightLighting.StormFog = StormStrength * (goggles ? 0.3f : 1f);
            EnsureDust();
            var em = dust.emission; em.rateOverTime = 180f * StormStrength * (goggles ? 0.25f : 1f);   // goggles: the sand stops stinging your eyes
            var cam = Camera.main;
            var h = Player.Hero.Current;
            if (cam != null && h != null) DayNightLighting.StormViewDistance = Vector3.Distance(cam.transform.position, h.transform.position);
            if (cam != null) dust.transform.position = cam.transform.position + cam.transform.forward * 8f;
        }

        /// <summary>The storm season: haze all the time, gusts every few minutes, a rare calm day.</summary>
        void UpdateSeason(GameSession s)
        {
            int day = s != null && s.Clock != null ? s.Clock.Day : 1;
            var rng = new System.Random((s != null ? s.WorldSeed : 7) * 53 + day * 1291);
            bool calm = rng.NextDouble() < Chapter2Story.CalmDayChance;
            float t = Time.time;
            if (nextGust < 0f) nextGust = t + Random.Range(60f, 150f);
            if (!calm && gustUntil < t && t >= nextGust) { gustUntil = t + Random.Range(45f, 90f); nextGust = gustUntil + Random.Range(150f, 330f); }
            bool gust = !calm && t < gustUntil;
            if (CinematicStorm.HasValue) { calm = CinematicStorm.Value <= 0.01f; gust = CinematicStorm.Value > 0.8f; }
            if (gust != Storm)
            {
                Storm = gust;
                if (!InVillage && !Cinematics.Cutscene.Active)
                    Core.UIMessageEvent.Warn(gust ? "A gust tears across the dunes. Cover your eyes!" : "The gust passes. The haze hangs on.");
            }
            float target = CinematicStorm.HasValue ? CinematicStorm.Value : calm ? 0f : gust ? 1f : Chapter2Story.Haze;
            StormStrength = Mathf.MoveTowards(StormStrength, target, Time.deltaTime * (CinematicStorm.HasValue ? 2f : 0.2f));
            bool goggles = HeroHasStormGear();
            // in Sunwell the air is clear between the houses, but past the walls there is only the storm
            float fog = InVillage && !CinematicStorm.HasValue ? StormStrength * 0.42f : StormStrength * (goggles ? 0.45f : 1f);
            DayNightLighting.StormFog = fog;
            EnsureDust();
            var em = dust.emission; em.rateOverTime = InVillage ? 0f : 180f * StormStrength * (goggles ? 0.3f : 1f);
            var cam = Camera.main;
            var h = Player.Hero.Current;
            if (CinematicStorm.HasValue) DayNightLighting.StormViewDistance = 12f;   // a cutscene: the storm closes in around the shot
            else if (cam != null && h != null) DayNightLighting.StormViewDistance = Vector3.Distance(cam.transform.position, h.transform.position);
            if (cam != null) dust.transform.position = cam.transform.position + cam.transform.forward * 8f;
            if (wall == null) wall = StormWall.Create(transform, villageCenter, villageRadius + 34f);
            wall.Show(CinematicStorm.HasValue ? 0f : StormStrength);
            if (CinematicWall && CinematicStorm.HasValue && closeWall == null) closeWall = StormWall.Create(transform, villageCenter, 60f, true);
            if (closeWall != null) closeWall.Show(CinematicWall && CinematicStorm.HasValue ? Mathf.Clamp01(StormStrength * 1.3f) : 0f);
            // a gust stings: without goggles, sand in the eyes
            if (gust && !goggles && !InVillage && h != null && h.IsAlive && !Cinematics.Cutscene.Active && t >= nextSting)
            {
                nextSting = t + 3f;
                var info = Combat.DamageInfo.Simple(2f, Combat.DamageType.Physical, gameObject);
                h.Damageable.ApplyDamage(info);
            }
        }
        float nextSting;

        /// <summary>Movement multiplier from the storm (1 = none). Goggles and a veil let you walk normally.</summary>
        public float StormSlow => StormStrength <= 0.01f || InVillage || HeroHasStormGear() || (StormSeason && !Storm) ? 1f : Mathf.Lerp(1f, 0.5f, StormStrength);

        public static bool HeroHasStormGear()
        {
            var hero = Player.Hero.Current;
            var inv = hero != null ? hero.GetComponent<Player.HeroInventory>() : null;
            if (inv == null) return false;
            // goggles only help on the face (Face slot), not in the bag
            for (int i = 0; i < Items.Equipment.SlotCount; i++) { var g = inv.Gear[(Items.WornSlot)i]; if (g != null && g.Definition.stormProtection) return true; }
            return false;
        }

        void EnsureDust()
        {
            if (dust != null) return;
            var go = new GameObject("Sandstorm Dust");
            go.transform.SetParent(transform, false);
            dust = go.AddComponent<ParticleSystem>();
            dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = dust.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(8f, 16f); m.startSize = new ParticleSystem.MinMaxCurve(2f, 6f);
            m.startColor = new Color(0.82f, 0.66f, 0.42f, 0.35f); m.maxParticles = 600; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(40f, 10f, 40f);
            sh.rotation = new Vector3(0f, 90f, 0f);
            var vel = dust.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(10f, 18f); vel.y = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); vel.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var col = dust.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Smoke, VFX.VfxBlend.Alpha, 1f);
            var ts = dust.textureSheetAnimation; ts.enabled = true; ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = 4; ts.numTilesY = 4;
            ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
            dust.Play();
        }
    }
}
