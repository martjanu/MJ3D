using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// The storm season seen from Sunwell: a ring of huge, slowly rolling billows of sand around the village walls,
    /// so from inside the village the horizon is gone in every direction (the air between the houses stays clear).
    /// </summary>
    public class StormWall : MonoBehaviour
    {
        ParticleSystem ps;
        float shown = -1f, rate = 30f;

        public static StormWall Create(Transform parent, Vector3 center, float radius, bool close = false)
        {
            var go = new GameObject("Storm Wall");
            go.transform.SetParent(parent, false);
            go.transform.position = center + Vector3.up * 6f;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // circle shape lies flat
            var w = go.AddComponent<StormWall>();
            w.Build(radius);
            if (close)
            {
                // just past the village wall: lower, denser, faster-churning billows that swallow the view
                go.transform.position = center + Vector3.up * 4f;
                var m = w.ps.main;
                m.startSize = new ParticleSystem.MinMaxCurve(16f, 28f);
                m.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
                m.maxParticles = 600;
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.62f, 0.4f, 0.85f), new Color(0.66f, 0.5f, 0.3f, 0.95f));
                var sh = w.ps.shape; sh.radiusThickness = 0.12f;   // a band just outside the wall (radius 47), never inside the village
                var vel = w.ps.velocityOverLifetime; vel.orbitalZ = new ParticleSystem.MinMaxCurve(0.08f, 0.16f); vel.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
                SameMode(ref vel);
                var rot = w.ps.rotationOverLifetime; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
                w.rate = 75f;
            }
            return w;
        }

        /// <summary>Unity needs the three velocity curves (and the three orbital ones) in one mode: only Z is a range
        /// here, so X and Y become zero ranges too ("Particle Velocity curves must all be in the same mode").</summary>
        static void SameMode(ref ParticleSystem.VelocityOverLifetimeModule vel)
        {
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        void Build(float radius)
        {
            ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.loop = true; m.playOnAwake = false;
            m.startLifetime = new ParticleSystem.MinMaxCurve(9f, 14f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
            m.startSize = new ParticleSystem.MinMaxCurve(26f, 44f);
            m.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.6f, 0.38f, 0.7f), new Color(0.62f, 0.46f, 0.28f, 0.85f));
            m.maxParticles = 320;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radius; sh.radiusThickness = 0.15f; sh.arc = 360f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
            vel.orbitalZ = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);   // the wall slowly turns around the village
            vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            SameMode(ref vel);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Smoke, VFX.VfxBlend.Alpha, 1f);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.maxParticleSize = 3f;
            r.sortingFudge = 50f;
            var ts = ps.textureSheetAnimation; ts.enabled = true; ts.mode = ParticleSystemAnimationMode.Grid; ts.numTilesX = 4; ts.numTilesY = 4;
            ts.frameOverTime = new ParticleSystem.MinMaxCurve(0f); ts.startFrame = new ParticleSystem.MinMaxCurve(0f, 15f);
        }

        /// <summary>0 = gone .. 1 = a solid wall of sand.</summary>
        public void Show(float strength)
        {
            if (ps == null) return;
            if (Mathf.Abs(strength - shown) < 0.02f) return;
            shown = strength;
            var em = ps.emission; em.rateOverTime = rate * Mathf.Clamp01(strength);
            if (strength > 0.02f && !ps.isPlaying) { ps.Play(); ps.Simulate(10f, true, false); ps.Play(); }   // start already full
            else if (strength <= 0.02f && ps.isPlaying) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
