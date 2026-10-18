using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// One pooled, layered effect: several child particle systems (each one job: core, sparks, smoke...)
    /// plus an optional animated point light. Built once by <see cref="SpellVfx"/> recipes, replayed with
    /// a size scale and optional tint. Can follow a transform (projectile trails) and detach gracefully,
    /// letting its particles finish instead of vanishing.
    /// </summary>
    public class VfxEffect : MonoBehaviour
    {
        public class Layer
        {
            public ParticleSystem ps;
            public float baseSize, baseSpeed, baseShapeRadius;
            public float tintStrength;          // 0 = keep built colour, 1 = fully take the play tint
            public Color baseColor;
            public ParticleSystem.MinMaxGradient baseGradient;
            public bool scaleCount;             // burst counts grow with area
            public short[] baseBurstMin, baseBurstMax;
        }

        public readonly List<Layer> layers = new List<Layer>();
        public Light fxLight;
        public float lightPeak, lightRange, lightDuration, lightFlicker;
        public Color lightColor = Color.white;
        public float lifetime = 2f;             // seconds until the effect returns to its pool
        public string key;

        // set by the effect library while playing
        internal float endTime, lightStart, lightScale = 1f;
        float basePeak = -1f, baseDuration = -1f;
        internal Transform follow;
        internal Vector3 followOffset;
        internal bool detached;
        internal System.Action<VfxEffect, float> onUpdate; // optional per-frame animation (age)
        internal float startTime;
        internal float autoDetachAt;            // > 0: stop emitting at this time (cast charge)

        public bool Following => follow != null && !detached;

        public Layer AddLayer(ParticleSystem ps, float tintStrength = 0f, bool scaleCount = false)
        {
            var main = ps.main;
            var shape = ps.shape;
            var l = new Layer
            {
                ps = ps,
                baseSize = main.startSizeMultiplier,
                baseSpeed = main.startSpeedMultiplier,
                baseShapeRadius = shape.enabled ? shape.radius : 0f,
                tintStrength = tintStrength,
                baseColor = main.startColor.mode == ParticleSystemGradientMode.TwoColors ? main.startColor.colorMax : main.startColor.color,
                baseGradient = main.startColor,
                scaleCount = scaleCount
            };
            var em = ps.emission;
            int n = em.burstCount;
            l.baseBurstMin = new short[n]; l.baseBurstMax = new short[n];
            for (int i = 0; i < n; i++)
            {
                var b = em.GetBurst(i);
                l.baseBurstMin[i] = (short)b.count.constantMin;
                l.baseBurstMax[i] = (short)b.count.constantMax;
            }
            layers.Add(l);
            return l;
        }

        /// <summary>Restart every layer. scale multiplies size, speed and emitter radius (an explosion of radius 2 vs 4).</summary>
        public void Play(Vector3 pos, Quaternion rot, float scale, Color tint, bool useTint)
        {
            transform.SetPositionAndRotation(pos, rot);
            startTime = Time.time;
            for (int i = 0; i < layers.Count; i++)
            {
                var l = layers[i];
                var ps = l.ps;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.startSizeMultiplier = l.baseSize * scale;
                main.startSpeedMultiplier = l.baseSpeed * scale;
                if (l.baseShapeRadius > 0f) { var sh = ps.shape; sh.radius = l.baseShapeRadius * scale; }
                if (useTint && l.tintStrength > 0f)
                {
                    var c = Color.Lerp(l.baseColor, new Color(tint.r, tint.g, tint.b, l.baseColor.a), l.tintStrength);
                    main.startColor = c;
                }
                else main.startColor = l.baseGradient;
                if (l.scaleCount && l.baseBurstMin.Length > 0)
                {
                    var em = ps.emission;
                    float k = Mathf.Clamp(scale * scale, 0.5f, 4f);
                    for (int b = 0; b < l.baseBurstMin.Length; b++)
                    {
                        var burst = em.GetBurst(b);
                        burst.count = new ParticleSystem.MinMaxCurve(Mathf.Round(l.baseBurstMin[b] * k), Mathf.Round(l.baseBurstMax[b] * k));
                        em.SetBurst(b, burst);
                    }
                }
                ps.Play(false);
            }
            if (basePeak < 0f) { basePeak = lightPeak; baseDuration = lightDuration; }
            else { lightPeak = basePeak; lightDuration = baseDuration; }
            autoDetachAt = 0f;
            if (fxLight != null)
            {
                fxLight.color = useTint ? tint : lightColor;
                fxLight.range = lightRange * Mathf.Max(0.6f, scale);
                fxLight.intensity = 0f;
                fxLight.enabled = true;
                lightStart = Time.time;
                lightScale = 1f;
            }
            endTime = Time.time + lifetime;
            detached = false;
        }

        /// <summary>Stop emitting (trail finished); live particles finish their life, then the effect is pooled.</summary>
        public void Detach(float linger)
        {
            if (detached) return;
            detached = true;
            follow = null;
            for (int i = 0; i < layers.Count; i++) layers[i].ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            endTime = Time.time + linger;
            if (fxLight != null) { lightStart = Time.time; lightDuration = Mathf.Min(lightDuration, 0.25f); lightPeak = fxLight.intensity; }
        }

        /// <summary>Returns false once the effect is finished.</summary>
        public bool Tick(float now)
        {
            if (follow != null && !detached)
            {
                if (!follow.gameObject.activeInHierarchy) Detach(1.2f);
                else transform.position = follow.position + followOffset;
            }
            if (autoDetachAt > 0f && now >= autoDetachAt && !detached) { autoDetachAt = 0f; Detach(0.5f); }
            float age = now - startTime;
            if (onUpdate != null) onUpdate(this, age);
            if (fxLight != null && fxLight.enabled)
            {
                float t = now - lightStart;
                float k;
                if (Following) k = 1f;                                     // trails hold their light
                else if (lightDuration <= 0f) k = 0f;
                else
                {
                    float x = t / lightDuration;
                    k = x < 0.08f ? x / 0.08f : 1f - Mathf.SmoothStep(0f, 1f, (x - 0.08f) / 0.92f);
                }
                if (lightFlicker > 0f) k *= 1f - lightFlicker + lightFlicker * Mathf.PerlinNoise(now * 9f, GetInstanceID() * 0.01f) * 2f;
                fxLight.intensity = Mathf.Max(0f, lightPeak * k * lightScale);
                if (!Following && t > lightDuration) fxLight.enabled = false;
            }
            return Following || now < endTime;
        }

        public void StopAll()
        {
            for (int i = 0; i < layers.Count; i++) layers[i].ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (fxLight != null) fxLight.enabled = false;
            follow = null;
            onUpdate = null;
            autoDetachAt = 0f;
        }
    }
}
