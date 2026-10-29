using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>A fire that warms and dries whoever stands within <see cref="radius"/> (a campfire he lit, a hearth).</summary>
    public class WarmthSource : MonoBehaviour
    {
        public float radius = 3.5f;

        static readonly List<WarmthSource> All = new List<WarmthSource>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Is a lit fire within reach of this point?</summary>
        public static bool Near(Vector3 p)
        {
            foreach (var w in All)
            {
                Vector3 d = w.transform.position - p; d.y *= 0.5f;
                if (d.sqrMagnitude <= w.radius * w.radius) return true;
            }
            return false;
        }
    }
}
