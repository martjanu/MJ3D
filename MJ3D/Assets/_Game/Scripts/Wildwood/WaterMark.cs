using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The drop of water that hangs over every spring, seen from anywhere in its part of the wood and through the trees,
    /// like the hiding places' marks (the user, 2026-11-14: "the water marks and the hiding marks must always be
    /// visible"). It was only the one mark at the water's edge, and only within a few steps of it: he had to know
    /// where a spring was to find it. Close by, <see cref="WaterEdge"/>'s own mark (the one he clicks to drink) takes
    /// over, and this one steps aside. Added at run time; never saved in a scene.
    /// </summary>
    public class WaterMark : MonoBehaviour
    {
        public const float ShowWithin = 1000f, Height = 3.2f, StepsAsideWithin = 7f;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color Blue = new Color(0.6f, 0.86f, 1f, 0.95f);
        static Mesh quad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { quad = null; }

        MeshRenderer mr;
        MaterialPropertyBlock block;

        /// <summary>A mark for every spring that has none yet (the manager's call, whenever a part of the wood begins).</summary>
        public static void AttachAll()
        {
            foreach (var w in Object.FindObjectsByType<WildwoodWater>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (IsSpring(w.label, w.foul) && w.GetComponentInChildren<WaterMark>(true) == null) Attach(w);
        }

        /// <summary>Which waters carry a standing mark (plain rule, for the tests): the springs, never the fen's foul pools.</summary>
        public static bool IsSpring(string label, bool foul) => !foul && label == "the spring";

        static void Attach(WildwoodWater water)
        {
            var mat = Resources.Load<Material>("Materials/HidingMark");
            if (mat == null) return;
            var go = new GameObject("Water Mark");
            go.transform.SetParent(water.transform, false);
            go.transform.localPosition = Vector3.up * Height;
            var m = go.AddComponent<WaterMark>();
            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            m.mr = go.AddComponent<MeshRenderer>();
            m.mr.sharedMaterial = mat;
            m.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m.mr.receiveShadows = false;
            m.block = new MaterialPropertyBlock();
            m.block.SetTexture("_BaseMap", WaterEdge.DropTexture);
            m.block.SetColor(BaseColorId, Blue);
            m.mr.SetPropertyBlock(m.block);
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || mr == null) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            var hero = Player.Hero.Current;
            bool near = hero != null && (hero.transform.position - transform.parent.position).sqrMagnitude < StepsAsideWithin * StepsAsideWithin;
            bool show = d < ShowWithin && !near && !Cinematics.Cutscene.Active;
            if (mr.enabled != show) mr.enabled = show;
            if (!show) return;
            transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            float size = Mathf.Clamp(d / 15f, 1f, 70f);   // the same size on the screen from anywhere
            var ps = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(size / Mathf.Max(0.01f, ps.x), size / Mathf.Max(0.01f, ps.y), size / Mathf.Max(0.01f, ps.z));
        }

        static Mesh Quad()
        {
            if (quad != null) return quad;
            quad = new Mesh { name = "Water Mark Quad", hideFlags = HideFlags.HideAndDontSave };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            quad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            quad.RecalculateBounds();
            return quad;
        }
    }
}
