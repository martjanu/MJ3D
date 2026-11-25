using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>A fire that warms and dries whoever stands within <see cref="radius"/> (a campfire he lit, a hearth): the
    /// nearer he stands the more of its heat he gets (<see cref="Heat"/>; the user, 2026-11-17: "the closer you are to the
    /// fire the warmer; walking away, it warms less and less").</summary>
    public class WarmthSource : MonoBehaviour
    {
        public float radius = 3.5f;
        /// <summary>How strong its heat is: 1 a fire; the caves' blue crystal more (<see cref="CrystalAura"/>).</summary>
        public float power = 1f;
        /// <summary>A real fire (one can't be lit beside it); the crystal's aura is not.</summary>
        public bool isFire = true;

        static readonly List<WarmthSource> All = new List<WarmthSource>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>The share of a fire's heat felt this far from it: all of it within <see cref="FullShare"/> of its
        /// radius, falling evenly to nothing at the radius.</summary>
        public static float HeatAt(float distance, float radius)
        {
            if (radius <= 0f) return 0f;
            float t = distance / radius;
            return t <= FullShare ? 1f : t >= 1f ? 0f : 1f - (t - FullShare) / (1f - FullShare);
        }
        public const float FullShare = 0.3f;

        /// <summary>The heat felt at this point: the most any one source gives it (0..1 from a fire; up to its
        /// <see cref="power"/> from a stronger one).</summary>
        public static float Heat(Vector3 p)
        {
            float best = 0f;
            foreach (var w in All)
            {
                Vector3 d = w.transform.position - p; d.y *= 0.5f;
                float h = HeatAt(d.magnitude, w.radius) * w.power;
                if (h > best) best = h;
            }
            return best;
        }

        /// <summary>Is a lit fire within reach of this point?</summary>
        public static bool Near(Vector3 p)
        {
            foreach (var w in All)
            {
                if (!w.isFire) continue;
                Vector3 d = w.transform.position - p; d.y *= 0.5f;
                if (d.sqrMagnitude <= w.radius * w.radius) return true;
            }
            return false;
        }
    }
}
