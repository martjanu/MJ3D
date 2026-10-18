using UnityEngine;

namespace Ashvale.VFX
{
    /// <summary>
    /// A jagged electric arc: a thin white-hot core line over a wide coloured glow line, re-jittered
    /// ~30 times a second, with branching forks and a light that flickers along it. Pooled by SpellVfx.
    /// </summary>
    public class LightningBolt : MonoBehaviour
    {
        const int Points = 14;
        const float Life = 0.32f;

        LineRenderer core, glow, fork;
        Light flash;
        Vector3 a, b;
        float start, nextJitter;
        readonly Vector3[] pts = new Vector3[Points];
        readonly Vector3[] forkPts = new Vector3[5];
        Color tint;

        public static LightningBolt Create(Transform parent)
        {
            var go = new GameObject("Lightning Bolt");
            go.transform.SetParent(parent, false);
            var bolt = go.AddComponent<LightningBolt>();
            bolt.core = bolt.Line("Core", VfxAssets.Mat(VfxAssets.Beam, VfxBlend.Additive, 6f), 0.12f);
            bolt.glow = bolt.Line("Glow", VfxAssets.Mat(VfxAssets.Beam, VfxBlend.Additive, 3.2f), 0.7f);
            bolt.fork = bolt.Line("Fork", VfxAssets.Mat(VfxAssets.Beam, VfxBlend.Additive, 3f), 0.08f);
            var lgo = new GameObject("Light");
            lgo.transform.SetParent(go.transform, false);
            bolt.flash = lgo.AddComponent<Light>();
            bolt.flash.type = LightType.Point; bolt.flash.shadows = LightShadows.None; bolt.flash.enabled = false;
            return bolt;
        }

        LineRenderer Line(string name, Material m, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<LineRenderer>();
            l.sharedMaterial = m;
            l.useWorldSpace = true;
            l.positionCount = Points;
            l.widthMultiplier = width;
            l.textureMode = LineTextureMode.Stretch;
            l.numCapVertices = 2;
            l.alignment = LineAlignment.View;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            return l;
        }

        public void Play(Vector3 from, Vector3 to, Color color)
        {
            a = from; b = to; tint = color;
            start = Time.time; nextJitter = 0f;
            float len = Vector3.Distance(a, b);
            flash.transform.position = (a + b) * 0.5f;
            flash.range = Mathf.Clamp(len * 0.8f + 4f, 5f, 14f);
            flash.color = Color.Lerp(color, new Color(0.55f, 0.78f, 1f), 0.75f);
            flash.enabled = true;
            Jitter();
            Tick(Time.time);
        }

        void Jitter()
        {
            Vector3 dir = b - a;
            float len = dir.magnitude;
            Vector3 side = Vector3.Cross(dir.normalized, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            Vector3 up = Vector3.Cross(side, dir.normalized);
            float amp = Mathf.Clamp(len * 0.07f, 0.15f, 0.55f);
            for (int i = 0; i < Points; i++)
            {
                float t = i / (float)(Points - 1);
                float env = Mathf.Sin(t * Mathf.PI);                 // pinned at both ends
                Vector3 off = (side * Random.Range(-1f, 1f) + up * Random.Range(-0.6f, 0.6f)) * amp * env;
                pts[i] = Vector3.Lerp(a, b, t) + off;
            }
            core.SetPositions(pts);
            glow.SetPositions(pts);
            // one fork branching off a random joint
            int j = Random.Range(3, Points - 4);
            Vector3 fdir = (dir.normalized + side * Random.Range(-1.2f, 1.2f) + Vector3.down * 0.3f).normalized;
            float flen = len * Random.Range(0.12f, 0.25f);
            forkPts[0] = pts[j];
            for (int i = 1; i < forkPts.Length; i++)
            {
                float t = i / (float)(forkPts.Length - 1);
                forkPts[i] = pts[j] + fdir * flen * t + (side * Random.Range(-1f, 1f)) * amp * 0.5f * t;
            }
            fork.positionCount = forkPts.Length;
            fork.SetPositions(forkPts);
        }

        /// <summary>Returns false when finished.</summary>
        public bool Tick(float now)
        {
            float t = (now - start) / Life;
            if (t >= 1f) { flash.enabled = false; return false; }
            if (now >= nextJitter) { Jitter(); nextJitter = now + 0.035f; }
            // bright strike, then a flickering fade
            float flicker = 0.7f + 0.3f * Mathf.PerlinNoise(now * 40f, 0.3f);
            float k = (t < 0.15f ? 1f : 1f - (t - 0.15f) / 0.85f) * flicker;
            var cw = new Color(1f, 1f, 1f, k);
            var cg = new Color(Mathf.Lerp(tint.r, 0.45f, 0.75f), Mathf.Lerp(tint.g, 0.72f, 0.75f), Mathf.Lerp(tint.b, 1f, 0.75f), k * 0.9f);
            core.startColor = core.endColor = cw;
            glow.startColor = glow.endColor = cg;
            fork.startColor = cg; fork.endColor = new Color(cg.r, cg.g, cg.b, 0f);
            core.widthMultiplier = Mathf.Lerp(0.2f, 0.07f, t);
            glow.widthMultiplier = Mathf.Lerp(0.9f, 0.35f, t);
            flash.intensity = 6f * k;
            return true;
        }
    }
}
