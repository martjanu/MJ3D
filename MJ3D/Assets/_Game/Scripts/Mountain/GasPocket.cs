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
        // 400 a second (the user, 2026-11-18: "the gas must take 400 damage a second"): bad air kills; the mask, or keep out
        public float poisonPerSecond = PoisonPerSecond;
        public const float PoisonPerSecond = 400f, LingerSeconds = 1f;

        static readonly Color Haze = new Color(0.62f, 0.66f, 0.38f, 0.32f);
        float nextHiss, nextTick;
        bool warned;

        AI.EnemyAI owner;

        void Start()
        {
            owner = GetComponentInParent<AI.EnemyAI>();
            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            m.startSize = new ParticleSystem.MinMaxCurve(2f, 3.6f); m.startColor = Haze; m.maxParticles = 120; m.prewarm = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 14f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius * 0.55f;   // (the haze kept inside the drift: it showed in the rock, 2026-11-19) sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.12f);
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Smoke, VFX.VfxBlend.Alpha, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            nextHiss = Time.time + Random.Range(0f, 4f);
        }

        /// <summary>The gas mask on his face (the user, 2026-11-19: "worn on the face"; it used to work from the pack).</summary>
        public static bool MaskOn(Hero hero)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var face = inv != null && inv.Gear != null ? inv.Gear[Items.WornSlot.Face] : null;
            return face != null && face.Definition != null && face.Definition.id == EmberfallCrafts.GasMask;
        }

        void Update()
        {
            // the golem's own breath goes with it: none once it has fallen
            if (owner != null && owner.IsDead) { Destroy(gameObject); return; }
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
            bool masked = MaskOn(hero);
            if (!warned)
            {
                warned = true;
                if (masked) UIMessageEvent.Show("Your mask hisses and the filter warms. The air here would kill you without it.", new Color(0.75f, 0.8f, 0.55f));
                else UIMessageEvent.Warn("The air tastes of metal and your head swims. Gas! Get out of it.");
            }
            if (masked) return;
            if (hero.TryGetComponent(out Combat.StatusEffects fx)) fx.ApplyPoison(PoisonPerSecond, LingerSeconds, gameObject);   // (the scene's value is old: the constant rules; it stops a second after he's out)
        }
    }
}
