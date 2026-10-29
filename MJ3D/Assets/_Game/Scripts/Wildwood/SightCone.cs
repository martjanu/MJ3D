using Ashvale.Player;
using Ashvale.VFX;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// A hunter's sight drawn on the ground (the design: "hunters have a sight cone (visible)"): a pale fan as far as he
    /// sees right now, turning amber as he grows suspicious and red once he sees the hero. Shown only within
    /// <see cref="ShowWithin"/> of the hero; gone while he's down.
    /// </summary>
    public class SightCone : MonoBehaviour
    {
        public const float ShowWithin = 40f;
        const int Segments = 18;
        static Mesh fan;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Calm = new Color(1f, 0.95f, 0.75f, 0.55f), Wary = new Color(1f, 0.6f, 0.15f, 0.75f), Seen = new Color(1f, 0.15f, 0.1f, 0.85f);

        HunterSenses senses;
        MeshRenderer mr;
        MaterialPropertyBlock block;

        /// <summary>Puts a cone under <paramref name="senses"/>' hunter.</summary>
        public static SightCone Attach(HunterSenses senses)
        {
            var go = new GameObject("Sight Cone");
            go.transform.SetParent(senses.transform, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var c = go.AddComponent<SightCone>();
            c.senses = senses;
            go.AddComponent<MeshFilter>().sharedMesh = Fan();
            c.mr = go.AddComponent<MeshRenderer>();
            c.mr.sharedMaterial = VfxAssets.Mat("vfx_plain", VfxBlend.Alpha, 1f);
            c.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            c.mr.receiveShadows = false;
            c.block = new MaterialPropertyBlock();
            return c;
        }

        void LateUpdate()
        {
            if (senses == null) { Destroy(gameObject); return; }
            var hero = Hero.Current;
            bool show = hero != null && !senses.IsBody && senses.CurrentSight > 0.5f &&
                        (hero.transform.position - senses.transform.position).sqrMagnitude <= ShowWithin * ShowWithin;
            if (mr.enabled != show) mr.enabled = show;
            if (!show) return;
            float r = senses.CurrentSight;
            transform.localScale = new Vector3(r / Mathf.Max(0.01f, senses.transform.lossyScale.x), 1f, r / Mathf.Max(0.01f, senses.transform.lossyScale.z));
            transform.rotation = Quaternion.Euler(0f, senses.transform.eulerAngles.y, 0f);
            Color c = senses.SeesHero || senses.Ai.IsAggro ? Seen : Color.Lerp(Calm, Wary, Mathf.Clamp01(senses.Awareness / 0.6f));
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
        }

        /// <summary>A unit fan (radius 1, the field of view wide): bright at the hunter, fading out to its edge.</summary>
        static Mesh Fan()
        {
            if (fan != null) return fan;
            var v = new Vector3[Segments + 2];
            var col = new Color[Segments + 2];
            var tri = new int[Segments * 3];
            v[0] = Vector3.zero; col[0] = new Color(1f, 1f, 1f, 0.4f);
            float half = Stealth.FieldOfView * 0.5f;
            for (int i = 0; i <= Segments; i++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(-half, half, i / (float)Segments);
                v[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                col[i + 1] = new Color(1f, 1f, 1f, 0.05f);
            }
            for (int i = 0; i < Segments; i++) { tri[i * 3] = 0; tri[i * 3 + 1] = i + 1; tri[i * 3 + 2] = i + 2; }
            fan = new Mesh { name = "Sight Fan", vertices = v, colors = col, triangles = tri };
            fan.RecalculateNormals();
            fan.RecalculateBounds();
            return fan;
        }
    }
}
