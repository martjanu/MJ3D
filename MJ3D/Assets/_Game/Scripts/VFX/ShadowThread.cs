using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// Life Drain's look: a thick, writhing thread of black smoke between the victim and the caster with a dull
    /// blood-red vein inside, drawn with an alpha-blended (not additive) beam so it reads as darkness, not light.
    /// </summary>
    public class ShadowThread : MonoBehaviour
    {
        const int Points = 14;
        LineRenderer smoke, vein;
        Transform from, to;
        Vector3 a, b;
        float born, life;

        public static void Play(Transform victim, Transform caster, Vector3 a, Vector3 b, float seconds)
        {
            var go = new GameObject("Shadow Thread");
            var t = go.AddComponent<ShadowThread>();
            t.from = victim; t.to = caster; t.a = a; t.b = b; t.life = seconds; t.born = Time.time;
        }

        void Awake()
        {
            smoke = Line("Smoke", VfxAssets.Mat(VfxAssets.Beam, VfxBlend.Alpha, 1f), 1.6f, new Color(0.03f, 0.0f, 0.025f, 1f));
            vein = Line("Vein", VfxAssets.Mat(VfxAssets.Beam, VfxBlend.Additive, 1.6f), 0.16f, new Color(0.5f, 0.02f, 0.08f, 1f));
        }

        LineRenderer Line(string name, Material m, float width, Color c)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = m;
            l.positionCount = Points;
            l.widthMultiplier = width;
            l.widthCurve = new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0.45f));
            l.startColor = l.endColor = c;
            l.textureMode = LineTextureMode.Stretch;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            return l;
        }

        void Update()
        {
            float age = (Time.time - born) / Mathf.Max(0.05f, life);
            if (age >= 1f) { Destroy(gameObject); return; }
            if (from != null) a = from.position + Vector3.up * 1f;
            if (to != null) b = to.position + Vector3.up * 1.2f;
            float fade = age < 0.15f ? age / 0.15f : 1f - Mathf.InverseLerp(0.6f, 1f, age);
            Vector3 side = Vector3.Cross((b - a).normalized, Vector3.up);
            for (int i = 0; i < Points; i++)
            {
                float k = i / (float)(Points - 1);
                float env = Mathf.Sin(k * Mathf.PI);
                float w1 = Mathf.Sin(k * 9f - Time.time * 11f) * 0.35f * env;
                float w2 = Mathf.Sin(k * 5f + Time.time * 7f) * 0.25f * env;
                Vector3 p = Vector3.Lerp(a, b, k) + side * w1 + Vector3.up * w2;
                smoke.SetPosition(i, p);
                vein.SetPosition(i, p + side * w2 * 0.3f);
            }
            var sc = smoke.startColor; sc.a = fade; smoke.startColor = smoke.endColor = sc;
            var vc = vein.startColor; vc.a = fade; vein.startColor = vein.endColor = vc;
        }
    }
}
