using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Wading (the user, 2026-11-19: "when I'm in water there must be a sound as I go through it, and the water must cover
    /// the hero, not only the texture"). In a wadeable water (<see cref="Wildwood.WildwoodWater"/>) his body sinks to the
    /// knees and thighs (<see cref="Depth"/>), a splash as he steps in and out, and rings spreading round him while he
    /// moves (the steps' own splashes are <see cref="Audio.Footsteps"/>'). Added to every hero by <see cref="Hero"/>.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroWading : MonoBehaviour
    {
        /// <summary>How deep he stands in it (m): the visual body is lowered this much, so the water hides his legs.</summary>
        public const float Depth = 0.45f;
        const float SinkSpeed = 1.6f;

        Hero hero;
        Transform visual;
        float sunk, applied, nextRing;
        bool was;
        ParticleSystem rings;

        void Awake() => hero = GetComponent<Hero>();

        /// <summary>How far down the body goes for being in water or not (eases toward it).</summary>
        public static float Step(float sunk, bool inWater, float dt) => Mathf.MoveTowards(sunk, inWater ? Depth : 0f, SinkSpeed * dt);

        void LateUpdate()
        {
            if (visual == null)
            {
                var anim = GetComponentInChildren<Animator>(true);
                visual = anim != null ? (anim.transform.parent != null && anim.transform.parent != transform ? anim.transform.parent : anim.transform) : null;
                if (visual == null) return;
            }
            bool water = hero.IsAlive && !Cinematics.Cutscene.Active && Wildwood.WildwoodWater.HeroIn;
            if (water != was)
            {
                was = water;
                Audio.AudioDirector.Play(Audio.SfxKind.Splash, water ? 0.65f : 0.4f, Random.Range(0.9f, 1.05f), transform.position);
            }
            sunk = Step(sunk, water, Time.deltaTime);
            // (by the change only: whatever else moves the body up or down still does)
            if (!Mathf.Approximately(applied, sunk)) { var p = visual.localPosition; p.y += applied - sunk; visual.localPosition = p; applied = sunk; }
            // rings spreading on the water round him as he goes
            bool moving = hero.Movement != null && hero.Movement.Agent != null && hero.Movement.Agent.velocity.sqrMagnitude > 0.3f;
            if (water && moving && Time.time >= nextRing)
            {
                nextRing = Time.time + 0.35f;
                Ring().Emit(new ParticleSystem.EmitParams { position = transform.position + Vector3.up * 0.06f, applyShapeToPosition = false }, 1);
            }
        }

        ParticleSystem Ring()
        {
            if (rings != null) return rings;
            var go = new GameObject("Wading Rings");
            rings = go.AddComponent<ParticleSystem>();
            rings.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = rings.main; m.loop = false; m.playOnAwake = false; m.startLifetime = 1.1f; m.startSpeed = 0f; m.maxParticles = 40;
            m.startSize = 0.5f; m.startColor = new Color(0.85f, 0.92f, 1f, 0.55f); m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startRotation3D = false;
            var em = rings.emission; em.enabled = false;
            var sz = rings.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 3f));
            var col = rings.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Ring, VFX.VfxBlend.Alpha, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return rings;
        }

        void OnDestroy() { if (rings != null) Destroy(rings.gameObject); }
    }
}
