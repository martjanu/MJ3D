using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A pocket of bad air in the old mine (Chapter VIII: "the mine breathes poison in places"): a low, yellow-grey haze
    /// that hisses out of a crack. Breathing it poisons; the gas mask Sefa makes (carried) keeps it out. Put in by
    /// <see cref="MineFeatures"/> on the deeper levels.
    /// </summary>
    public class GasPocket : MonoBehaviour
    {
        public float radius = 4f;
        public float poisonPerSecond = 13f;

        static readonly Color Haze = new Color(0.62f, 0.66f, 0.38f, 0.32f);
        float nextHiss, nextTick;
        bool warned;

        void Start()
        {
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            m.startSize = new ParticleSystem.MinMaxCurve(2f, 3.6f); m.startColor = Haze; m.maxParticles = 120; m.prewarm = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius * 0.8f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Smoke, VFX.VfxBlend.Alpha, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            nextHiss = Time.time + Random.Range(0f, 4f);
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null) return;
            float d = Vector3.Distance(hero.transform.position, transform.position);
            if (Time.time >= nextHiss && d < radius + 12f)
            {
                nextHiss = Time.time + Random.Range(5f, 9f);
                Audio.AudioDirector.Play(Audio.SfxKind.TrapGas, 0.35f, Random.Range(0.6f, 0.75f), transform.position);   // gas hissing out of the rock
            }
            if (d > radius || !hero.IsAlive || Time.time < nextTick) return;
            nextTick = Time.time + 0.5f;
            bool masked = GreyspineManager.HasAll(new[] { EmberfallCrafts.GasMask });
            if (!warned)
            {
                warned = true;
                if (masked) UIMessageEvent.Show("Your mask hisses and the filter warms. The air here would kill you without it.", new Color(0.75f, 0.8f, 0.55f));
                else UIMessageEvent.Warn("The air tastes of metal and your head swims. Gas! Get out of it.");
            }
            if (masked) return;
            if (hero.TryGetComponent(out Combat.StatusEffects fx)) fx.ApplyPoison(poisonPerSecond, 2.5f, gameObject);
        }
    }
}
