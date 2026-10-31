using System.Collections;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Vaelor's magic comes through his teleport (the user, 2026-10-30): every attack starts with a portal opening near
    /// him, and the attack flies out of it; his shield is a portal disc that swallows the hits. The portal's colour is
    /// the magic's: fire orange, water blue, the fold and the signals violet. One look, used wherever he fights.
    /// </summary>
    public static class PortalCast
    {
        public static readonly Color Fire = new Color(1f, 0.55f, 0.2f), Water = new Color(0.35f, 0.65f, 1f), Fold = new Color(0.7f, 0.45f, 1f);

        /// <summary>A portal at <paramref name="at"/>: a ring of light that opens, with sparks circling it and a light.
        /// It stays until <see cref="Close"/> (or <paramref name="seconds"/>, if given above 0).</summary>
        public static GameObject Open(Vector3 at, Vector3 facing, Color colour, float size, float seconds = 0f)
        {
            var go = new GameObject("Portal");
            go.transform.position = at;
            if (facing.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.LookRotation(facing);
            var ring = Particles(go.transform, "Ring", VfxAssets.Ring, 2.2f, 4);
            var p = new ParticleSystem.EmitParams { position = at, startSize = size * 1.4f, startLifetime = 60f, startColor = colour, velocity = Vector3.zero };
            ring.Emit(p, 1);
            p.startSize = size * 0.9f; p.startColor = new Color(colour.r, colour.g, colour.b, 0.6f);
            ring.Emit(p, 1);
            var sparks = Particles(go.transform, "Sparks", VfxAssets.Spark, 3f, 120);
            var host = go.AddComponent<PortalSpin>();
            host.Init(ring, sparks, colour, size, seconds);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = colour; l.range = 3f + size * 3f; l.intensity = 2.2f; l.shadows = LightShadows.None;
            Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 0.45f, 1.6f, at);
            return go;
        }

        public static void Close(GameObject portal) { if (portal != null && portal.TryGetComponent(out PortalSpin s)) s.Shut(); }

        /// <summary>A bolt of the portal's magic flying from <paramref name="from"/> to <paramref name="target"/> (it follows).</summary>
        public static IEnumerator Bolt(Vector3 from, Transform target, Color colour, float speed = 18f)
        {
            var head = new GameObject("Portal Bolt");
            head.transform.position = from;
            var trail = Particles(head.transform, "Trail", VfxAssets.Flame, 1.8f, 300);
            var l = head.AddComponent<Light>();
            l.type = LightType.Point; l.color = colour; l.range = 4f; l.intensity = 2f; l.shadows = LightShadows.None;
            Audio.AudioDirector.Play(Audio.SfxKind.Fire, 0.5f, 1.4f, from);
            Vector3 pos = from;
            for (float t = 0f; t < 3f && target != null; t += Time.deltaTime)
            {
                Vector3 to = target.position + Vector3.up * 1f;
                pos = Vector3.MoveTowards(pos, to, speed * Time.deltaTime);
                head.transform.position = pos;
                trail.Emit(new ParticleSystem.EmitParams { position = pos + Random.insideUnitSphere * 0.1f, startSize = Random.Range(0.35f, 0.6f), startLifetime = 0.35f, startColor = colour, velocity = Random.insideUnitSphere * 0.3f }, 2);
                if ((pos - to).sqrMagnitude < 0.09f) break;
                yield return null;
            }
            Audio.AudioDirector.Play(Audio.SfxKind.HitMagic, 0.6f, 1f, pos);
            for (int i = 0; i < 14; i++)
                trail.Emit(new ParticleSystem.EmitParams { position = pos, startSize = Random.Range(0.4f, 0.9f), startLifetime = 0.45f, startColor = colour, velocity = Random.insideUnitSphere * 3f }, 1);
            l.intensity = 0f;
            Object.Destroy(head, 0.6f);
        }

        static ParticleSystem Particles(Transform parent, string name, string tex, float intensity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(tex, VfxBlend.Additive, intensity);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }

    /// <summary>A portal's life: sparks circling its rim while open, then it shrinks away.</summary>
    public class PortalSpin : MonoBehaviour
    {
        ParticleSystem ring, sparks;
        Color colour;
        float size, closeAt = -1f, opened;
        bool shutting;

        public void Init(ParticleSystem r, ParticleSystem s, Color c, float sz, float seconds)
        {
            ring = r; sparks = s; colour = c; size = sz; opened = Time.time;
            if (seconds > 0f) closeAt = Time.time + seconds;
        }

        public void Shut() { if (shutting) return; shutting = true; StartCoroutine(Shrink()); }

        void Update()
        {
            if (closeAt > 0f && Time.time >= closeAt) Shut();
            if (shutting || sparks == null) return;
            float a = Time.time * 7f;
            Vector3 c = transform.position;
            for (int i = 0; i < 2; i++)
            {
                float k = a + i * Mathf.PI;
                Vector3 rim = c + (transform.right * Mathf.Cos(k) + transform.up * Mathf.Sin(k)) * size * 0.6f;
                sparks.Emit(new ParticleSystem.EmitParams { position = rim, startSize = 0.12f, startLifetime = 0.4f, startColor = colour, velocity = (rim - c) * 0.6f }, 1);
            }
        }

        IEnumerator Shrink()
        {
            var l = GetComponent<Light>();
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                float k = 1f - t / 0.3f;
                transform.localScale = Vector3.one * k;
                if (l != null) l.intensity = 2.2f * k;
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
