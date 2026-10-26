using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ashvale
{
    /// <summary>
    /// See-through walls: anything on the Wall layer between the camera and the hero fades to a ghost
    /// (runtime transparent copies of its materials), and fades back once the line of sight is clear.
    /// </summary>
    public class OcclusionFader : MonoBehaviour
    {
        /// <summary>When set (Vellmark), only things marked <see cref="OcclusionFadeAlways"/> (trees) fade; buildings stay solid.</summary>
        public static bool OnlyMarked { get; set; }

        [SerializeField, Range(0.05f, 0.8f)] float fadedAlpha = 0.22f;
        [SerializeField, Range(1f, 30f)] float fadeSpeed = 8f;
        [SerializeField, Range(0.1f, 2f)] float probeRadius = 0.6f;

        class Entry
        {
            public Renderer renderer;
            public Material[] original;
            public Material[] ghost;
            public float alpha = 1f;
            public bool wanted, ghosted;
        }

        readonly Dictionary<Renderer, Entry> entries = new Dictionary<Renderer, Entry>();
        readonly List<Renderer> toRemove = new List<Renderer>();
        RaycastHit[] hits = new RaycastHit[32];
        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            var hero = Hero.Current;
            if (cam == null || hero == null) return;
            foreach (var e in entries.Values) e.wanted = false;

            Vector3 target = hero.transform.position + Vector3.up * 1.2f;
            Vector3 origin = cam.transform.position;
            Vector3 dir = target - origin;
            float dist = dir.magnitude;
            if (dist > 0.01f)
            {
                int n = Physics.SphereCastNonAlloc(origin, probeRadius, dir / dist, hits, dist - 1.0f, Layers.WallMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    // in a city the player turns the camera (Z / X) to see round buildings: only trees ghost there
                    if (OnlyMarked && hits[i].collider.GetComponentInParent<OcclusionFadeAlways>() == null) continue;
                    var group = hits[i].collider.GetComponentInParent<OcclusionGroup>();
                    if (group != null) { foreach (var gr in group.Renderers) Want(gr); }
                    else Want(hits[i].collider.GetComponent<Renderer>());
                }
            }

            float dt = Time.unscaledDeltaTime * fadeSpeed;
            toRemove.Clear();
            foreach (var e in entries.Values)
            {
                if (e.renderer == null) { DestroyGhosts(e); toRemove.Add(e.renderer); continue; }
                float goal = e.wanted ? fadedAlpha : 1f;
                e.alpha = Mathf.MoveTowards(e.alpha, goal, dt);
                if (!e.wanted && e.alpha >= 0.999f)
                {
                    e.renderer.sharedMaterials = e.original;
                    DestroyGhosts(e);
                    toRemove.Add(e.renderer);
                    continue;
                }
                if (!e.ghosted) { e.renderer.sharedMaterials = e.ghost; e.ghosted = true; }
                for (int m = 0; m < e.ghost.Length; m++)
                {
                    var g = e.ghost[m];
                    if (g == null) continue;
                    var c = g.GetColor(BaseColorId);
                    c.a = e.alpha;
                    g.SetColor(BaseColorId, c);
                }
            }
            foreach (var r in toRemove) if (r != null) entries.Remove(r); 
            if (toRemove.Count > 0) PruneNulls();
        }

        void Want(Renderer r)
        {
            if (r == null || !r.enabled) return;
            if (!entries.TryGetValue(r, out var e))
            {
                e = new Entry { renderer = r, original = r.sharedMaterials, ghost = new Material[r.sharedMaterials.Length] };
                for (int m = 0; m < e.original.Length; m++) e.ghost[m] = Ghost(e.original[m]);
                entries[r] = e;
            }
            e.wanted = true;
        }

        void PruneNulls()
        {
            toRemove.Clear();
            foreach (var kv in entries) if (kv.Key == null) toRemove.Add(kv.Key);
            foreach (var r in toRemove) entries.Remove(r);
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        /// <summary>Transparent copy of a URP Lit/Unlit material. One per faded renderer (not shared): two walls with the
        /// same material fade in and out on their own.</summary>
        static Material Ghost(Material src)
        {
            if (src == null) return null;
            var g = new Material(src) { name = src.name + " (ghost)" };
            g.SetFloat("_Surface", 1f);
            g.SetFloat("_Blend", 0f);
            g.SetOverrideTag("RenderType", "Transparent");
            g.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            g.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            g.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            g.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            g.SetFloat("_ZWrite", 0f);
            g.SetFloat("_AlphaClip", 0f);
            g.DisableKeyword("_ALPHATEST_ON");
            g.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            g.SetShaderPassEnabled("ShadowCaster", false);
            g.renderQueue = (int)RenderQueue.Transparent;
            if (!g.HasProperty(BaseColorId) && g.HasProperty(ColorId)) g.SetColor(BaseColorId, g.GetColor(ColorId));
            return g;
        }

        static void DestroyGhosts(Entry e)
        {
            foreach (var g in e.ghost) if (g != null) Destroy(g);
        }

        void OnDestroy()
        {
            foreach (var e in entries.Values)
            {
                if (e.renderer != null) e.renderer.sharedMaterials = e.original;
                DestroyGhosts(e);
            }
        }
    }
}
