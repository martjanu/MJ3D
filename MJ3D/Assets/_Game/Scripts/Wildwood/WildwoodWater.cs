using System.Collections.Generic;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Water the hero can wade (the river's shallows, a fen pool): standing in it breaks his trail, so the dogs lose it.
    /// The area is an ellipse (or a box) of <see cref="halfSize"/> in the object's own space.
    /// </summary>
    public class WildwoodWater : MonoBehaviour
    {
        public Vector2 halfSize = new Vector2(4f, 4f);
        public bool box;
        /// <summary>Dry land in its middle (a mere's island): this radius, in metres (0 = none).</summary>
        public float hole;
        /// <summary>What the drinking window calls it ("the river", "the pool").</summary>
        public string label = "the water";
        /// <summary>The fen's standing water: it sickens unless boiled (<see cref="WaterEdge"/>).</summary>
        public bool foul;

        /// <summary>Every water area that's switched on.</summary>
        public static IReadOnlyList<WildwoodWater> Everything => All;

        /// <summary>The point of this water nearest a world spot (the spot itself if it's in the water), at the water's level.</summary>
        public Vector3 Nearest(Vector3 world)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            float sx = Mathf.Max(0.0001f, transform.lossyScale.x), sz = Mathf.Max(0.0001f, transform.lossyScale.z);
            float x = l.x * sx, z = l.z * sz;
            if (box) { x = Mathf.Clamp(x, -halfSize.x, halfSize.x); z = Mathf.Clamp(z, -halfSize.y, halfSize.y); }
            else
            {
                float nx = x / Mathf.Max(0.01f, halfSize.x), nz = z / Mathf.Max(0.01f, halfSize.y), n = Mathf.Sqrt(nx * nx + nz * nz);
                if (n > 1f) { x /= n; z /= n; }
                float d = Mathf.Sqrt(x * x + z * z);
                if (hole > 0f && d < hole + 0.5f) { float k = (hole + 0.5f) / Mathf.Max(0.01f, d); x *= k; z *= k; }
            }
            return transform.TransformPoint(new Vector3(x / sx, 0f, z / sz));
        }

        static readonly List<WildwoodWater> All = new List<WildwoodWater>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); frame = -1; }
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        static int frame = -1;
        static bool heroIn;

        /// <summary>The hero stands in water this frame.</summary>
        public static bool HeroIn
        {
            get
            {
                if (frame == Time.frameCount) return heroIn;
                frame = Time.frameCount; heroIn = false;
                var hero = Hero.Current;
                if (hero == null) return false;
                foreach (var w in All) if (w.Contains(hero.transform.position)) { heroIn = true; break; }
                return heroIn;
            }
        }

        public bool Contains(Vector3 world)
        {
            Vector3 l = transform.InverseTransformPoint(world);
            float x = l.x * transform.lossyScale.x, z = l.z * transform.lossyScale.z;   // back to metres
            if (hole > 0f && x * x + z * z < hole * hole) return false;
            if (box) return Mathf.Abs(x) <= halfSize.x && Mathf.Abs(z) <= halfSize.y;
            float nx = x / Mathf.Max(0.01f, halfSize.x), nz = z / Mathf.Max(0.01f, halfSize.y);
            return nx * nx + nz * nz <= 1f;
        }
    }
}
