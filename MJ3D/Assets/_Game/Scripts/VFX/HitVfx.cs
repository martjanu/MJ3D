using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// Procedural hit feedback: pooled particle bursts coloured by damage type on every DamageEvent,
    /// a dust puff + ring on kills, and a soft point-light flash. Self-spawning, no prefabs or textures needed.
    /// </summary>
    public class HitVfx : MonoBehaviour
    {
        public static HitVfx Current { get; private set; }

        const int PoolSize = 16;
        readonly List<ParticleSystem> sparks = new List<ParticleSystem>();
        readonly List<ParticleSystem> puffs = new List<ParticleSystem>();
        readonly List<Light> flashes = new List<Light>();
        int sparkIdx, puffIdx, flashIdx;
        Material sparkMat, puffMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            if (Current != null) return;
            var go = new GameObject("Hit VFX");
            DontDestroyOnLoad(go);
            Current = go.AddComponent<HitVfx>();
        }

        void Awake()
        {
            Current = this;
            sparkMat = MakeMaterial(true);
            puffMat = MakeMaterial(false);
            for (int i = 0; i < PoolSize; i++) sparks.Add(MakeSparks(i));
            for (int i = 0; i < 6; i++) puffs.Add(MakePuff(i));
            for (int i = 0; i < 6; i++) flashes.Add(MakeFlash(i));
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<EnemyKilledEvent>(OnKill);
            EventBus.Subscribe<HealEvent>(OnHeal);
        }

        void OnDestroy()
        {
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<EnemyKilledEvent>(OnKill);
            EventBus.Unsubscribe<HealEvent>(OnHeal);
            if (Current == this) Current = null;
        }

        static Material MakeMaterial(bool additive)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            var m = new Material(sh);
            if (additive)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);          // transparent, additive
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            }
            else
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);          // alpha
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            }
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.mainTexture = SoftDot();
            m.SetTexture("_BaseMap", m.mainTexture);
            return m;
        }

        static Texture2D dot;
        static Texture2D SoftDot()
        {
            if (dot != null) return dot;
            const int n = 32;
            dot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Clamp01(1f - d); a = a * a;
                    dot.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            dot.Apply();
            return dot;
        }

        ParticleSystem MakeSparks(int i)
        {
            var go = new GameObject("Sparks " + i);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.gravityModifier = 1.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14, 22) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = sparkMat; r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2.5f; r.velocityScale = 0.08f;
            return ps;
        }

        ParticleSystem MakePuff(int i)
        {
            var go = new GameObject("Puff " + i);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 0.8f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 30;
            var em = ps.emission; em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, 10, 14) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.3f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = puffMat; r.renderMode = ParticleSystemRenderMode.Billboard;
            return ps;
        }

        Light MakeFlash(int i)
        {
            var go = new GameObject("Flash " + i);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 4f; l.intensity = 0f; l.shadows = LightShadows.None; l.enabled = false;
            return l;
        }

        static Color TypeColor(DamageType t)
        {
            switch (t)
            {
                case DamageType.Fire: return new Color(1f, 0.55f, 0.15f);
                case DamageType.Water: return new Color(0.35f, 0.7f, 1f);
                case DamageType.Ice: return new Color(0.7f, 0.92f, 1f);
                case DamageType.Lightning: return new Color(1f, 0.95f, 0.5f);
                case DamageType.Necrotic: return new Color(0.55f, 0.95f, 0.45f);
                case DamageType.Spirit: return new Color(0.75f, 0.6f, 1f);
                case DamageType.Holy: return new Color(1f, 0.95f, 0.8f);
                default: return new Color(1f, 0.85f, 0.6f);
            }
        }

        void OnDamage(DamageEvent e)
        {
            if (e.immune || e.amount <= 0f) return;
            var pos = e.position + Vector3.down * 1.1f;                       // event position is 2 m up; hit point ~ chest
            var c = e.targetIsPlayer ? new Color(1f, 0.25f, 0.2f) : TypeColor(e.type);
            float power = e.crit ? 1.6f : 1f;
            Burst(sparks, ref sparkIdx, pos, c, power);
            Flash(pos, c, e.crit ? 2.4f : 1.2f);
        }

        void OnKill(EnemyKilledEvent e)
        {
            var pos = e.position + Vector3.up * 0.4f;
            Burst(puffs, ref puffIdx, pos, new Color(0.45f, 0.4f, 0.35f), 1f);
            Burst(sparks, ref sparkIdx, pos + Vector3.up * 0.6f, new Color(1f, 0.8f, 0.5f), 1.4f);
            Flash(pos, new Color(1f, 0.75f, 0.4f), 2.5f);
        }

        void OnHeal(HealEvent e)
        {
            Burst(sparks, ref sparkIdx, e.position + Vector3.down * 0.8f, new Color(0.5f, 1f, 0.6f), 0.7f);
        }

        void Burst(List<ParticleSystem> pool, ref int idx, Vector3 pos, Color c, float power)
        {
            if (pool.Count == 0) return;
            var ps = pool[idx]; idx = (idx + 1) % pool.Count;
            ps.transform.position = pos;
            var main = ps.main; main.startColor = c;
            var em = ps.emission;
            var b = em.GetBurst(0); b.minCount = (short)Mathf.RoundToInt(b.minCount >= 10 ? 10 * power : 10 * power); b.maxCount = (short)Mathf.RoundToInt(20 * power);
            em.SetBurst(0, b);
            ps.transform.localScale = Vector3.one * Mathf.Sqrt(power);
            ps.Play(true);
        }

        void Flash(Vector3 pos, Color c, float intensity)
        {
            var l = flashes[flashIdx]; flashIdx = (flashIdx + 1) % flashes.Count;
            l.transform.position = pos + Vector3.up * 0.5f; l.color = c; l.intensity = intensity; l.enabled = true;
        }

        void Update()
        {
            float decay = Time.deltaTime * 14f;
            for (int i = 0; i < flashes.Count; i++)
            {
                var l = flashes[i]; if (!l.enabled) continue;
                l.intensity -= decay;
                if (l.intensity <= 0f) { l.intensity = 0f; l.enabled = false; }
            }
        }
    }
}
