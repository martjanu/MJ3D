using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The Iron Gate's ward (Chapter XI): its veil and runes (AK_WardVeil) breathe — the glow swells and fades, the veil
    /// thickens and thins, a slow ripple running up it. Per-renderer property blocks; the shared materials stay untouched.
    /// </summary>
    public class WardPulse : MonoBehaviour
    {
        public float speed = 1.6f, depth = 0.45f;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), BaseColor = Shader.PropertyToID("_BaseColor");
        Renderer[] renderers;
        Color[][] glow, tint;
        MaterialPropertyBlock block;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            glow = new Color[renderers.Length][]; tint = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                var mats = renderers[i].sharedMaterials;
                glow[i] = new Color[mats.Length]; tint[i] = new Color[mats.Length];
                for (int k = 0; k < mats.Length; k++)
                {
                    var m = mats[k];
                    glow[i][k] = m != null && m.HasProperty(Emission) ? m.GetColor(Emission) : Color.black;
                    tint[i][k] = m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
                }
            }
        }

        void Update()
        {
            float t = Time.time * speed;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.isVisible) continue;
                for (int k = 0; k < glow[i].Length; k++)
                {
                    float wave = 1f + depth * Mathf.Sin(t + k * 1.3f + r.transform.position.y * 0.4f);
                    r.GetPropertyBlock(block, k);
                    block.SetColor(Emission, glow[i][k] * wave);
                    var c = tint[i][k]; c.a = Mathf.Clamp01(c.a * (0.85f + 0.3f * (wave - 1f) / Mathf.Max(0.01f, depth)));
                    block.SetColor(BaseColor, c);
                    r.SetPropertyBlock(block, k);
                }
            }
        }
    }
}
