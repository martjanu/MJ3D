using System.Collections.Generic;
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
            // (a hound has no cone: it finds him by nose and ear, not by eye. The user, 2026-11-16)
            bool show = hero != null && !senses.IsBody && senses.Kind != HunterKind.Hound && senses.CurrentSight > 0.5f &&
                        (hero.transform.position - senses.transform.position).sqrMagnitude <= ShowWithin * ShowWithin;
            if (mr.enabled != show) mr.enabled = show;
            if (!show) return;
            float r = senses.CurrentSight;
            if (WildwoodGround.Shape != null) Drape(r);
            else
            {
                transform.localScale = new Vector3(r / Mathf.Max(0.01f, senses.transform.lossyScale.x), 1f, r / Mathf.Max(0.01f, senses.transform.lossyScale.z));
                transform.rotation = Quaternion.Euler(0f, senses.transform.eulerAngles.y, 0f);
            }
            Color c = senses.SeesHero || senses.Ai.IsAggro ? Seen : Color.Lerp(Calm, Wary, Mathf.Clamp01(senses.Awareness / 0.6f));
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
        }

        // on the hills (2026-11-10) the fan lies on the ground: its own mesh, in rings, each point at the ground's height
        const int Rings = 4;
        Mesh draped;
        Vector3[] drapedV;
        float nextDrape;

        void Drape(float r)
        {
            if (draped == null)
            {
                int n = 1 + Rings * (Segments + 1);
                drapedV = new Vector3[n];
                var col = new Color[n];
                var tri = new List<int>();
                col[0] = new Color(1f, 1f, 1f, 0.4f);
                for (int ring = 0; ring < Rings; ring++)
                    for (int i = 0; i <= Segments; i++)
                    {
                        col[1 + ring * (Segments + 1) + i] = new Color(1f, 1f, 1f, Mathf.Lerp(0.4f, 0.05f, (ring + 1f) / Rings));
                        if (i == Segments) continue;
                        int a = 1 + ring * (Segments + 1) + i, b = a + 1;
                        if (ring == 0) { tri.Add(0); tri.Add(a); tri.Add(b); }
                        else { int c = a - (Segments + 1), d = c + 1; tri.Add(c); tri.Add(a); tri.Add(b); tri.Add(c); tri.Add(b); tri.Add(d); }
                    }
                draped = new Mesh { name = "Sight Fan (draped)" };
                draped.MarkDynamic();
                draped.vertices = drapedV; draped.colors = col; draped.triangles = tri.ToArray();
                Core.RuntimeAssetOwner.Own(gameObject, draped);
                GetComponent<MeshFilter>().sharedMesh = draped;
                transform.localScale = Vector3.one;
            }
            transform.rotation = Quaternion.identity;
            var st = senses.transform.lossyScale;
            transform.localScale = new Vector3(1f / Mathf.Max(0.01f, st.x), 1f / Mathf.Max(0.01f, st.y), 1f / Mathf.Max(0.01f, st.z));
            if (Time.time < nextDrape) return;
            nextDrape = Time.time + 0.08f;
            Vector3 o = transform.position;
            float yaw = senses.transform.eulerAngles.y, half = Stealth.FieldOfView * 0.5f;
            drapedV[0] = new Vector3(0f, WildwoodGround.Y(o) + 0.1f - o.y, 0f);
            for (int ring = 0; ring < Rings; ring++)
                for (int i = 0; i <= Segments; i++)
                {
                    float a = Mathf.Deg2Rad * (yaw + Mathf.Lerp(-half, half, i / (float)Segments)), d = r * (ring + 1f) / Rings;
                    Vector3 w = o + new Vector3(Mathf.Sin(a) * d, 0f, Mathf.Cos(a) * d);
                    drapedV[1 + ring * (Segments + 1) + i] = new Vector3(w.x - o.x, WildwoodGround.Y(w) + 0.1f - o.y, w.z - o.z);
                }
            draped.vertices = drapedV;
            draped.RecalculateBounds();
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
