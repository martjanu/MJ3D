using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The lantern by the eel-catcher's door (the user, 2026-11-14: "a lamp or a torch by the entrance door, lit only
    /// by night"). Ysbet lights it with her hearth (<see cref="HearthFire.Lit"/>): a small flame behind the horn panes
    /// and a warm pool of light on the doorstep, so the house can be found in the dark. Out by day.
    /// </summary>
    public class DoorLantern : MonoBehaviour
    {
        /// <summary>Where the flame sits under the lantern's mount (local).</summary>
        public Vector3 flameAt = new Vector3(0f, -0.3f, 0.36f);
        /// <summary>How bright its light is, and how far it reaches (m).</summary>
        public const float Glow = 1.7f, Reach = 8f;

        ParticleSystem flame;
        Light glow;
        bool lit;
        float level, nextLook, seed;

        void Awake()
        {
            seed = Random.value * 10f;
            var go = new GameObject("Flame"); go.transform.SetParent(transform, false); go.transform.localPosition = flameAt;
            flame = go.AddComponent<ParticleSystem>();
            flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = flame.main; m.loop = true; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.2f); m.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.13f);
            m.maxParticles = 24; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = flame.emission; em.rateOverTime = 22f;
            var sh = flame.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.015f;
            var col = flame.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.18f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sheet = flame.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 4;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = VfxAssets.Mat(VfxAssets.Flame, VfxBlend.Additive, 2.2f);
            var lightGo = new GameObject("Glow"); lightGo.transform.SetParent(transform, false); lightGo.transform.localPosition = flameAt + new Vector3(0f, 0f, 0.25f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = Reach; glow.color = new Color(1f, 0.68f, 0.34f); glow.intensity = 0f; glow.shadows = LightShadows.None;
            glow.enabled = false;
        }

        void Update()
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 1f;
                var s = GameSession.Current;
                float hour = DayNightLighting.OverrideHour >= 0f ? DayNightLighting.OverrideHour : s != null && s.Clock != null ? s.Clock.Hour : 12f;
                bool want = HearthFire.Lit(hour);
                if (want != lit) { lit = want; if (lit) flame.Play(); else flame.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            }
            level = Mathf.MoveTowards(level, lit ? 1f : 0f, Time.deltaTime * 1.2f);
            bool on = level > 0.001f;
            if (glow.enabled != on) glow.enabled = on;
            if (on) glow.intensity = Glow * level * (0.9f + 0.1f * Mathf.PerlinNoise(seed, Time.time * 4.3f));
        }
    }
}
