using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.VFX;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The fire in the eel-catcher's hearth (the user, 2026-11-14: "at dusk or by night there has to be some light
    /// burning inside"). Ysbet lights it as the day goes and lets it die in the morning: flames on the hearth's logs,
    /// a warm glow that fills the room, and the crackle. By day the hearth is cold.
    /// </summary>
    public class HearthFire : MonoBehaviour
    {
        /// <summary>The hours it burns between (lit at dusk, out after sunrise).</summary>
        public const float LitFrom = 18f, LitUntil = 7f;
        /// <summary>How bright the room's glow is, and how far it reaches (m).</summary>
        public const float Glow = 2.4f, Reach = 9f;

        /// <summary>Is the hearth lit at this hour (plain rule, for the tests)?</summary>
        public static bool Lit(float hour) { hour = Mathf.Repeat(hour, 24f); return hour >= LitFrom || hour < LitUntil; }

        ParticleSystem flames, embers;
        Light glow;
        AudioSource crackle;
        bool lit;
        float level, nextLook, seed;

        void Awake()
        {
            seed = Random.value * 10f;
            flames = Particles("Flames", VfxAssets.Flame, 1.6f, new Vector2(0.4f, 0.7f), 22f, 0.8f);
            var sheet = flames.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 4;
            embers = Particles("Embers", VfxAssets.Spark, 2.5f, new Vector2(0.03f, 0.07f), 5f, 1.6f);
            var lightGo = new GameObject("Glow"); lightGo.transform.SetParent(transform, false); lightGo.transform.localPosition = new Vector3(0f, 0.9f, 0.5f);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = Reach; glow.color = new Color(1f, 0.6f, 0.28f); glow.intensity = 0f; glow.shadows = LightShadows.None;
            glow.enabled = false;
            crackle = gameObject.AddComponent<AudioSource>();
            crackle.clip = RecordedClips.Sfx(SfxKind.FireCrackle) ?? SynthClips.Sfx(SfxKind.FireCrackle);
            crackle.loop = true; crackle.playOnAwake = false; crackle.spatialBlend = 1f; crackle.rolloffMode = AudioRolloffMode.Linear; crackle.minDistance = 1.5f; crackle.maxDistance = 14f;
            crackle.volume = 0f;
        }

        ParticleSystem Particles(string name, string tex, float intensity, Vector2 size, float rate, float speed)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false); go.transform.localPosition = Vector3.up * 0.12f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = true; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y); m.maxParticles = 120; m.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.2f; sh.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.5f, 0.15f), 0.5f), new GradientColorKey(new Color(0.7f, 0.15f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = VfxAssets.Mat(tex, VfxBlend.Additive, intensity);
            return ps;
        }

        void Update()
        {
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 1f;
                var s = GameSession.Current;
                float hour = DayNightLighting.OverrideHour >= 0f ? DayNightLighting.OverrideHour : s != null && s.Clock != null ? s.Clock.Hour : 12f;
                bool want = Lit(hour);
                if (want != lit)
                {
                    lit = want;
                    if (lit) { flames.Play(); embers.Play(); if (!crackle.isPlaying) crackle.Play(); }
                    else { flames.Stop(true, ParticleSystemStopBehavior.StopEmitting); embers.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
                }
            }
            level = Mathf.MoveTowards(level, lit ? 1f : 0f, Time.deltaTime * 0.8f);
            bool on = level > 0.001f;
            if (glow.enabled != on) glow.enabled = on;
            if (!on) { if (crackle.isPlaying) crackle.Stop(); return; }
            // the glow breathes as a fire's does
            glow.intensity = Glow * level * (0.88f + 0.12f * Mathf.PerlinNoise(seed, Time.time * 3.1f));
            crackle.volume = 0.5f * level * GameSettings.MasterVolume * GameSettings.EffectsVolume;
        }
    }
}
