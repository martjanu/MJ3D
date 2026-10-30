using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// A fire burning in one place (Chapter X: the camp on the fire night, the falling tree's branches and crowns, the
    /// burning canopy over the river, a torch in a sconce): flames licking up from a patch of <see cref="radius"/>,
    /// embers, smoke drifting off on the wind, a flickering light and the crackle. The same particles as the Wildwood's
    /// fen fire. <see cref="size"/> scales it from a torch (0.2) to a burning crown (4).
    /// </summary>
    public class CanopyFire : MonoBehaviour
    {
        public float radius = 1f, size = 1f;
        public bool smoke = true, sound = true;

        ParticleSystem flames, smokePs, embers;
        Light glow;
        float baseIntensity;

        /// <summary>A fire at <paramref name="at"/> under <paramref name="parent"/>.</summary>
        public static CanopyFire Add(Transform parent, Vector3 at, float radius, float size, bool withSmoke = true, bool withSound = true)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false); go.transform.position = at;
            var f = go.AddComponent<CanopyFire>();
            f.radius = radius; f.size = size; f.smoke = withSmoke; f.sound = withSound;
            return f;
        }

        void Start()
        {
            flames = Particles("Flames", VfxAssets.Flame, VfxBlend.Additive, 1.6f, 800);
            embers = Particles("Embers", VfxAssets.Spark, VfxBlend.Additive, 3f, 200);
            if (smoke) smokePs = Particles("Smoke", VfxAssets.Smoke, VfxBlend.Alpha, 1f, 300);
            glow = new GameObject("Fire Light").AddComponent<Light>();
            glow.transform.SetParent(transform, false); glow.transform.localPosition = Vector3.up * (0.6f + size * 0.6f);
            glow.type = LightType.Point; glow.color = new Color(1f, 0.55f, 0.2f); glow.shadows = LightShadows.None;
            glow.range = 4f + size * 5f; baseIntensity = 1.2f + size * 0.6f;
            if (sound && size >= 0.5f) Audio.FireSound.Add(gameObject, size >= 2f ? Audio.FireSound.Size.Hearth : Audio.FireSound.Size.Brazier);
        }

        ParticleSystem Particles(string name, string tex, VfxBlend blend, float intensity, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = false; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = max;
            main.startLifetime = 1f; main.startSpeed = 0f;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = VfxAssets.Mat(tex, blend, intensity);
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        float acc;

        void Update()
        {
            if (flames == null) return;
            float dt = Time.deltaTime;
            if (glow != null) glow.intensity = baseIntensity * (0.85f + Mathf.PerlinNoise(Time.time * 6f, transform.position.x) * 0.3f);
            acc += dt * Mathf.Min(60f, (10f + radius * 6f) * Mathf.Max(0.4f, Mathf.Sqrt(size)));   // (capped: additive flames stacked too thick burn out to white)
            var ep = new ParticleSystem.EmitParams();
            Vector3 c = transform.position;
            while (acc >= 1f)
            {
                acc -= 1f;
                Vector2 d = Random.insideUnitCircle * radius;
                ep.position = c + new Vector3(d.x, Random.Range(0f, 0.3f) * size, d.y);
                ep.velocity = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(1.2f, 2.4f) * Mathf.Sqrt(size), Random.Range(-0.2f, 0.2f));
                ep.startSize = Random.Range(0.8f, 1.6f) * size;
                ep.startLifetime = Random.Range(0.5f, 0.9f);
                ep.rotation = Random.Range(0f, 360f);
                ep.startColor = new Color(1f, 0.62f, 0.32f, 0.75f);
                flames.Emit(ep, 1);
                if (Random.value < 0.15f)
                {
                    ep.position = c + new Vector3(d.x, 0.4f * size, d.y);
                    ep.velocity = new Vector3(Random.Range(-1f, 1f), Random.Range(2f, 4.5f), Random.Range(-1f, 1f));
                    ep.startSize = Random.Range(0.06f, 0.14f); ep.startLifetime = Random.Range(1f, 2f); ep.startColor = new Color(1f, 0.6f, 0.2f);
                    embers.Emit(ep, 1);
                }
                if (smokePs != null && Random.value < 0.04f)
                {
                    ep.position = c + new Vector3(d.x, 1.5f * size, d.y);
                    ep.velocity = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(1.2f, 2f), Random.Range(0.6f, 1.4f));
                    ep.startSize = Random.Range(1f, 2f) * size; ep.startLifetime = Random.Range(3f, 5f);
                    ep.startColor = new Color(0.22f, 0.2f, 0.19f, 0.45f);   // dark, thin smoke
                    smokePs.Emit(ep, 1);
                }
            }
        }
    }
}
