using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The warmth aura (Chapter VIII, a spell the Emberfall mages teach): for a while the air round the hero is as warm
    /// as a campfire's — the cold stops biting and wet clothes dry (<see cref="MountainClimate.ByFire"/>). A soft
    /// amber glow and a few rising sparks show it. Added to the hero by the spell; removes itself when it runs out.
    /// </summary>
    public class WarmthAura : MonoBehaviour
    {
        public static bool Active => current != null && Time.time < current.until;
        static WarmthAura current;

        float until;
        Light glow;
        ParticleSystem sparks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public void Raise(float seconds, Color color)
        {
            current = this;
            until = Time.time + seconds;
            if (glow == null)
            {
                glow = new GameObject("Warmth Glow").AddComponent<Light>();
                glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * 1.1f;
                glow.type = LightType.Point; glow.range = 5f; glow.shadows = LightShadows.None;
                sparks = new GameObject("Warmth Sparks").AddComponent<ParticleSystem>();
                sparks.transform.SetParent(transform, false); sparks.transform.localPosition = Vector3.up * 0.2f;
                sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var m = sparks.main; m.loop = true; m.startLifetime = 1.6f; m.startSpeed = 0.6f; m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
                m.maxParticles = 80; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = -0.15f;
                var em = sparks.emission; em.rateOverTime = 18f;
                var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.9f; sh.rotation = new Vector3(-90f, 0f, 0f);
                var r = sparks.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = VFX.VfxAssets.Mat(VFX.VfxAssets.Glow, VFX.VfxBlend.Additive, 1.4f);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            glow.color = color;
            var mm = sparks.main; mm.startColor = color;
            sparks.Play();
            enabled = true;
        }

        void Update()
        {
            float left = until - Time.time;
            if (left <= 0f)
            {
                if (glow != null) glow.intensity = 0f;
                if (sparks != null) sparks.Stop();
                if (current == this) current = null;
                enabled = false;
                return;
            }
            // a gentle breathing glow that fades over the last few seconds
            if (glow != null) glow.intensity = (1.4f + Mathf.Sin(Time.time * 2.2f) * 0.25f) * Mathf.Clamp01(left / 4f);
        }

        void OnDestroy() { if (current == this) current = null; }
    }
}
