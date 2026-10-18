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
        Renderer[] renderers;
        public Renderer[] Renderers => renderers != null ? renderers : (renderers = GetComponentsInChildren<Renderer>());
    }
}
