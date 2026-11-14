using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The small mark over something to eat (the user, 2026-11-12: "make it clear how to get water and food"): the
    /// thing's own picture (its item icon) floating over a berry bush or a clump of mushrooms that is ready to pick,
    /// shown once he is near enough to have noticed it himself (<see cref="ShowWithin"/>), gone while it is picked
    /// clean. It stands in the world over the plant, a hand's breadth across, and a tree in front of it hides it (the
    /// user, the same day: "not in the foreground like that, it looks stupid: a little mark over the mushroom, not on
    /// the screen"); the hiding places' marks are the ones seen through everything. Added at run time by
    /// <see cref="ForageSpot"/>; never saved in a scene.
    /// </summary>
    public class ForageMark : MonoBehaviour
    {
        public const float ShowWithin = 26f, Height = 1.15f, Size = 0.5f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static Mesh quad;
        static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { quad = null; material = null; }

        ForageSpot spot;
        MeshRenderer mr;
        MaterialPropertyBlock block;
        Color tint;
        float nextCheck, bobAt, nextLook;
        bool ready = true;

        public static ForageMark Attach(ForageSpot spot)
        {
            if (spot == null || spot.item == null || spot.item.icon == null) return null;
            var go = new GameObject("Forage Mark");
            go.transform.SetParent(spot.transform, false);
            go.transform.localPosition = Vector3.up * Height;
            var m = go.AddComponent<ForageMark>();
            m.spot = spot;
            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            m.mr = go.AddComponent<MeshRenderer>();
            m.mr.sharedMaterial = Mat();
            m.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m.mr.receiveShadows = false;
            m.block = new MaterialPropertyBlock();
            m.block.SetTexture("_BaseMap", spot.item.icon.texture);
            // the pale caps look like the good mushrooms on purpose: the same mark, a shade greyer for a sharp eye
            m.tint = spot.item.id == ForageSpot.PaleCapsId ? new Color(0.86f, 0.9f, 0.86f, 0.9f) : spot.item.id == ForageSpot.BerriesId ? new Color(1f, 0.62f, 0.6f, 0.95f) : new Color(1f, 0.86f, 0.62f, 0.95f);
            m.mr.enabled = false;
            m.bobAt = (spot.transform.position.x + spot.transform.position.z) * 0.37f;
            return m;
        }

        /// <summary>How strongly the mark shows at a distance (plain rule, for the tests): nothing beyond
        /// <see cref="ShowWithin"/>, fading in over the last few metres.</summary>
        public static float Strength(float distance) => Mathf.Clamp01((ShowWithin - distance) / 6f);

        void LateUpdate()
        {
            // (some 170 of these in a region: a mark far from him looks again only now and then, and none of them all in
            // the same frame; every one of them every frame, with the camera looked up each time, was 2 ms a frame and
            // 30 ms when their checks fell together: measured 2026-11-14)
            if (Time.time < nextLook) return;
            var hero = Player.Hero.Current;
            if (hero == null || spot == null) return;
            float d = Vector3.Distance(hero.transform.position, spot.transform.position);
            if (d > ShowWithin + 12f)
            {
                nextLook = Time.time + (d > 90f ? 2.2f : 0.5f) * Random.Range(0.8f, 1.2f);
                if (mr.enabled) mr.enabled = false;
                return;
            }
            var cam = Camera.main;
            if (cam == null) return;
            if (Time.time >= nextCheck) { nextCheck = Time.time + Random.Range(0.8f, 1.3f); ready = spot.Ready; }
            float k = ready && !Cinematics.Cutscene.Active ? Strength(d) : 0f;
            bool show = k > 0.01f;
            if (mr.enabled != show) mr.enabled = show;
            if (!show) return;
            transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            transform.localPosition = Vector3.up * (Height + Mathf.Sin(Time.time * 1.6f + bobAt) * 0.05f);   // it hangs there, bobbing a little
            float size = Size;   // its own size in the world: small far off, like the plant under it
            var ps = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(size / Mathf.Max(0.01f, ps.x), size / Mathf.Max(0.01f, ps.y), size / Mathf.Max(0.01f, ps.z));
            var c = tint; c.a *= k;
            block.SetColor(BaseColorId, c);
            mr.SetPropertyBlock(block);
        }

        static Material Mat()
        {
            if (material != null) return material;
            material = Resources.Load<Material>("Materials/ForageMark");   // (Ashvale/World Mark: hidden by what stands in front of it)
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { name = "Forage Mark", hideFlags = HideFlags.HideAndDontSave };
            return material;
        }

        static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Forage Mark Quad", hideFlags = HideFlags.HideAndDontSave };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            return quad;
        }
    }
}
