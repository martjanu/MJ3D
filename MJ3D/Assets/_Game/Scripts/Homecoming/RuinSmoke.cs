using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>A thin grey smoke still rising from a burnt-out house (Chapter IX's Ashvale): a slow looping column,
    /// leaning with the wind. Built at runtime (the particle material comes from <see cref="VfxAssets"/>).</summary>
    public class RuinSmoke : MonoBehaviour
    {
        [Range(0.3f, 3f)] public float size = 1f;

        void Start()
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f * size, 9f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f * size, 2.4f * size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startColor = new Color(0.32f, 0.31f, 0.3f, 0.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var em = ps.emission; em.rateOverTime = 3.5f * size;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.8f * size; sh.rotation = new Vector3(-90f, 0f, 0f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); vel.y = new ParticleSystem.MinMaxCurve(0.3f, 0.6f); vel.z = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.4f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(VfxAssets.Smoke, VfxBlend.Alpha, 1f);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
        }
    }
}
