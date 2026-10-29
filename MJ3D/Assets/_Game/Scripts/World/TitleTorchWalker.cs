using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Chapter VII's title backdrop: a hunter far off among the trees, walking his round with a torch held up
    /// (design: "hunters' torches moving far off"). Only scenery: his look comes from Resources/Visuals at load, he walks
    /// the <see cref="points"/> loop at <see cref="speed"/>, and his torch flickers. Nothing here sees or hunts.
    /// </summary>
    public class TitleTorchWalker : MonoBehaviour
    {
        public string visual = "V5_ww_guard";
        public Vector3[] points;
        public float speed = 1.1f;
        public float startAt;

        Light torch;
        int next;
        float seed;

        void Start()
        {
            var prefab = Resources.Load<GameObject>("Visuals/" + visual);
            if (prefab != null)
            {
                var v = Instantiate(prefab, transform);
                v.transform.localPosition = Vector3.zero; v.transform.localRotation = Quaternion.identity;
                KayKitRig.Ensure(v);
                var anim = gameObject.AddComponent<CharacterAnimator>();
                anim.Bind(v.GetComponentInChildren<Animator>());
            }
            var go = new GameObject("Torch");
            go.transform.SetParent(transform, false); go.transform.localPosition = new Vector3(0.35f, 1.9f, 0.2f);
            torch = go.AddComponent<Light>();
            torch.type = LightType.Point; torch.range = 14f; torch.color = new Color(1f, 0.62f, 0.3f); torch.shadows = LightShadows.None;
            seed = Random.value * 10f;
            if (points == null || points.Length < 2) return;
            // start part-way round, so the walkers don't move in step
            float along = startAt;
            for (int i = 0; i < points.Length * 4; i++)
            {
                Vector3 a = points[i % points.Length], b = points[(i + 1) % points.Length];
                float len = Vector3.Distance(a, b);
                if (along <= len) { transform.position = Vector3.Lerp(a, b, len > 0f ? along / len : 0f); next = (i + 1) % points.Length; break; }
                along -= len;
            }
        }

        void Update()
        {
            if (torch != null) torch.intensity = 4.5f * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 6f, seed));
            if (points == null || points.Length < 2) return;
            Vector3 to = points[next];
            Vector3 d = to - transform.position; d.y = 0f;
            if (d.magnitude < 0.2f) { next = (next + 1) % points.Length; return; }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 120f * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, new Vector3(to.x, transform.position.y, to.z), speed * Time.deltaTime);
        }
    }
}
