using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The mark over a hiding place (the user, 2026-11-10: "an icon over hiding places, so it's understood", always
    /// visible): a small round badge floating above it, drawn over the trees and turned to the camera: a closed eye
    /// (nobody sees you here). A place already used shows it grey and struck through. It keeps its size on the screen
    /// from near and far, and fades out past <see cref="ShowWithin"/>.
    /// </summary>
    public class HidingMark : MonoBehaviour
    {
        /// <summary>(1000 m, a region from corner to corner: with the camera drawn back he sees every hiding place of the part of the wood he is in. It was
        /// 140 m: the user, 2026-11-14, "always, so that zoomed out I see from far off where to go to hide".)</summary>
        public const float ShowWithin = 1000f, Height = 3.4f;
        static readonly Color Fresh = new Color(0.72f, 1f, 0.78f, 0.95f), Spent = new Color(0.62f, 0.62f, 0.62f, 0.7f);
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static Texture2D freshTex, spentTex;
        static Mesh quad;
        static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { freshTex = spentTex = null; quad = null; material = null; Bushes.Clear(); }

        /// <summary>Thick bushes grow in thickets: one mark stands for all the bushes within this of it (m) (the user,
        /// 2026-11-15, with some twenty marks over one thicket: "there must be one icon").</summary>
        public const float OneMarkWithin = 22f;
        static readonly System.Collections.Generic.List<HidingMark> Bushes = new System.Collections.Generic.List<HidingMark>();
        /// <summary>Does this bush's mark give way to another's (plain rule, for the tests)? To a mark already standing
        /// within <see cref="OneMarkWithin"/>.</summary>
        public static bool GivesWay(float toStandingMark) => toStandingMark < OneMarkWithin;
        bool bush, standing = true;
        float nextThicket;

        void OnEnable() { if (bush && !Bushes.Contains(this)) Bushes.Add(this); standing = false; nextThicket = 0f; }
        void OnDisable() { Bushes.Remove(this); standing = false; }

        /// <summary>Is this the thicket's one mark? The first of its bushes to ask stands; the others give way to it.</summary>
        bool Stands()
        {
            if (!bush) return true;
            if (Time.time < nextThicket) return standing;
            nextThicket = Time.time + 0.5f + (GetInstanceID() & 7) * 0.05f;
            foreach (var o in Bushes)
                if (o != this && o != null && o.standing && GivesWay(Vector3.Distance(o.transform.position, transform.position))) { standing = false; return false; }
            standing = true;
            return true;
        }

        HidingPlace place;
        MeshRenderer mr;
        MaterialPropertyBlock block;
        bool spent;

        public static HidingMark Attach(HidingPlace place)
        {
            var go = new GameObject("Hiding Mark");
            go.transform.SetParent(place.transform, false);
            go.transform.localPosition = Vector3.up * Height;
            var m = go.AddComponent<HidingMark>();
            m.place = place;
            m.bush = place.kind == HidingPlace.Kind.ThickBush;
            if (m.bush) { Bushes.Add(m); m.standing = false; }
            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            m.mr = go.AddComponent<MeshRenderer>();
            m.mr.sharedMaterial = Mat();
            m.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m.mr.receiveShadows = false;
            m.block = new MaterialPropertyBlock();
            m.Show(place.Used);
            return m;
        }

        void Show(bool used)
        {
            spent = used;
            block.SetTexture("_BaseMap", used ? Tex(true) : Tex(false));
            block.SetColor(BaseColorId, used ? Spent : Fresh);
            mr.SetPropertyBlock(block);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || place == null) return;
            if (place.Used != spent) Show(place.Used);
            float d = Vector3.Distance(cam.transform.position, transform.position);
            bool show = d < ShowWithin && !Cinematics.Cutscene.Active && Stands();
            if (mr.enabled != show) mr.enabled = show;
            if (!show) return;
            transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            // the same size on the screen from anywhere (about 1.5 m across at the game camera's distance), a little smaller when used
            float size = Mathf.Clamp(d / 15f, 1f, 70f) * (spent ? 0.8f : 1f);
            var ps = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(size / Mathf.Max(0.01f, ps.x), size / Mathf.Max(0.01f, ps.y), size / Mathf.Max(0.01f, ps.z));
            var c = spent ? Spent : Fresh;
            c.a *= Mathf.Clamp01((ShowWithin - d) / 30f);
            block.SetColor(BaseColorId, c);
            mr.SetPropertyBlock(block);
        }

        static Material Mat()
        {
            if (material != null) return material;
            // (the material is an asset, so a build keeps its shader: Materials/Resources/Materials/HidingMark.mat)
            material = Resources.Load<Material>("Materials/HidingMark");
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { name = "Hiding Mark", hideFlags = HideFlags.HideAndDontSave };
            return material;
        }

        static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Mark Quad", hideFlags = HideFlags.HideAndDontSave };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            return quad;
        }

        /// <summary>The badge: a dark disc with a pale rim, a closed eye on it (an arc, lashes below); used: a stroke across.</summary>
        public static Texture2D Tex(bool used)
        {
            if (!used && freshTex != null) return freshTex;
            if (used && spentTex != null) return spentTex;
            const int n = 96;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = used ? "Hiding Mark (used)" : "Hiding Mark", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float disc = Mathf.Clamp01((0.94f - r) * 40f);
                    float rim = Mathf.Clamp01((0.07f - Mathf.Abs(r - 0.86f)) * 40f);
                    // the closed lid: a downward arc; three lashes under it
                    float lid = -0.02f - (1f - Mathf.Clamp01(Mathf.Abs(u) / 0.56f) * Mathf.Clamp01(Mathf.Abs(u) / 0.56f)) * 0.24f + 0.12f;
                    float ink = Mathf.Abs(u) < 0.58f ? Mathf.Clamp01((0.06f - Mathf.Abs(v - lid)) * 34f) : 0f;
                    foreach (float lx in new[] { -0.34f, 0f, 0.34f })
                    {
                        float ly = -0.02f - (1f - (lx / 0.56f) * (lx / 0.56f)) * 0.24f + 0.12f;
                        float dx = u - (lx + (ly - v) * lx * 0.5f);
                        if (v < ly && v > ly - 0.26f) ink = Mathf.Max(ink, Mathf.Clamp01((0.045f - Mathf.Abs(dx)) * 34f));
                    }
                    if (used) ink = Mathf.Max(ink, Mathf.Abs(u) < 0.62f ? Mathf.Clamp01((0.05f - Mathf.Abs(v - u * 0.9f) * 0.74f) * 34f) : 0f);
                    float light = Mathf.Max(rim, ink);
                    float a = Mathf.Max(disc * 0.62f, light);
                    float g = Mathf.Lerp(0.07f, 1f, light);
                    px[y * n + x] = new Color(g, g, g, a);
                }
            t.SetPixels32(px);
            t.Apply(true);
            if (used) spentTex = t; else freshTex = t;
            return t;
        }
    }
}
