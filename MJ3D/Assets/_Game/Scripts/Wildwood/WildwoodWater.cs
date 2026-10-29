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
            if (box) return Mathf.Abs(x) <= halfSize.x && Mathf.Abs(z) <= halfSize.y;
            float nx = x / Mathf.Max(0.01f, halfSize.x), nz = z / Mathf.Max(0.01f, halfSize.y);
            return nx * nx + nz * nz <= 1f;
        }
    }
}
