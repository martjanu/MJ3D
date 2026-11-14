using UnityEngine;

namespace Ashvale
{
    /// <summary>
    /// Marks a group of renderers that fade together when any Wall-layer collider under it blocks the
    /// camera's view of the hero (e.g. a wall section with its battlements, a tower with its roof).
    /// </summary>
    [DisallowMultipleComponent]
    public class OcclusionGroup : MonoBehaviour
    {
        /// <summary>When set, only these fade (a house's shell: its furniture, under the same parent, stays solid).</summary>
        [SerializeField] Renderer[] only;
        Renderer[] renderers;
        static readonly Renderer[] None = new Renderer[0];
        /// <summary>Set while the group must stay solid whatever it hides (a house he has not gone into: its inside is
        /// seen only from inside).</summary>
        public bool Solid { get; set; }
        public Renderer[] Renderers => Solid ? None : renderers != null ? renderers : (renderers = only != null && only.Length > 0 ? only : GetComponentsInChildren<Renderer>());

        /// <summary>Name the renderers that fade (the builders call this before anything else is put under the group).</summary>
        public void Only(Renderer[] these) { only = these; renderers = null; }
    }
}
