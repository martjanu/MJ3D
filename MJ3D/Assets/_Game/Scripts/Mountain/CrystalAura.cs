using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The caves' blue crystal gives off warmth (the user, 2026-11-24: "the blue crystals give off an aura that warms more
    /// than a campfire"; "once it's mined the aura is gone"): a <see cref="WarmthSource"/> of <see cref="Power"/> times a
    /// fire's heat over <see cref="Radius"/> m, pale motes drifting up round it, a soft glow on the ground over the warm circle and rings of light swelling out to
    /// its edge, so the warmth can be seen. Dug out
    /// (<see cref="OreVein"/>), it goes out.
    /// </summary>
    [RequireComponent(typeof(WarmthSource))]
    public class CrystalAura : MonoBehaviour
    {
        public const float Power = 1.6f, Radius = 5f;

        ParticleSystem motes, rings, disc;
        bool gone;

        void Awake()
        {
            var w = GetComponent<WarmthSource>();
            w.radius = Radius; w.power = Power; w.isFire = false;
        }

        void Start()
        {
            if (gone) return;
            var go = new GameObject("Warm Aura"); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.3f;
            motes = go.AddComponent<ParticleSystem>();
            motes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = motes.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.5f); m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f); m.maxParticles = 60; m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.8f, 1f, 0.8f), new Color(1f, 0.85f, 0.6f, 0.7f));   // blue light, warm to the skin
            m.gravityModifier = -0.04f;
            var em = motes.emission; em.rateOverTime = 14f;
            var sh = motes.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = Radius * 0.55f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = motes.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var noise = motes.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.6f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 2.2f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            motes.Play();
            // seen on the ground too (the user, 2026-11-24: "the aura should be visible"): a soft glow over the warm circle,
            // and rings of light swelling out to its edge, slowly, over and over
            disc = Flat("Warm Glow", VFX.VfxAssets.Glow, 2f, 0f, Radius * 2.1f, Radius * 2.1f, new Color(0.5f, 0.72f, 1f, 0.4f), 4f, 0.5f);
            rings = Flat("Warm Rings", VFX.VfxAssets.Ring, 3f, 0.6f, 1.2f, Radius * 2f, new Color(0.65f, 0.85f, 1f, 0.85f), 2.8f, 1f / 1.4f);
        }

        ParticleSystem Flat(string name, string tex, float glow, float rotSpeed, float size0, float size1, Color c, float life, float rate)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.12f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.startLifetime = life; m.startSpeed = 0f; m.startSize = 1f; m.maxParticles = 8;
            m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startColor = c; m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.enabled = false;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, size0, 1f, size1));
            var rot = ps.rotationOverLifetime; rot.enabled = rotSpeed > 0f; rot.z = rotSpeed;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.sharedMaterial = VFX.VfxAssets.Mat(tex, VFX.VfxBlend.Additive, glow);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        /// <summary>Dug out: no more warmth, the motes fade.</summary>
        public void GoOut()
        {
            gone = true;
            var w = GetComponent<WarmthSource>(); if (w != null) w.enabled = false;
            foreach (var ps in new[] { motes, rings, disc }) if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
