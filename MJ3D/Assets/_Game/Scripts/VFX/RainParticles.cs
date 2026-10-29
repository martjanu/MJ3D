using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// The falling rain and the splash rings around the hero (Saltreach's storms, the Wildwood's showers): built once
    /// under a parent, driven by <see cref="Drive"/> each frame.
    /// </summary>
    public static class RainParticles
    {
        /// <summary>Falling streaks slanted by the wind, and little splash rings on the ground.</summary>
        public static void Build(Transform parent, out ParticleSystem rain, out ParticleSystem splash)
        {
            var go = new GameObject("Rain");
            go.transform.SetParent(parent, false);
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
            r.sharedMaterial = VfxAssets.Mat(VfxAssets.Spark, VfxBlend.Alpha, 1f);
            rain.Play();

            var sgo = new GameObject("Rain Splashes");
            sgo.transform.SetParent(parent, false);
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
            sr.sharedMaterial = VfxAssets.Mat(VfxAssets.Ring, VfxBlend.Alpha, 1f);
            splash.Play();
        }

        /// <summary>This frame's rain (0..1, 0 under a roof) falling around <paramref name="around"/> (never right in front of the lens).</summary>
        public static void Drive(ParticleSystem rain, ParticleSystem splash, float strength, Vector3 around)
        {
            var em = rain.emission; em.rateOverTime = 2600f * strength;
            var em2 = splash.emission; em2.rateOverTime = 160f * strength;
            rain.transform.position = around + Vector3.up * 14f;
            splash.transform.position = new Vector3(around.x, around.y + 0.05f, around.z);
        }
    }
}
