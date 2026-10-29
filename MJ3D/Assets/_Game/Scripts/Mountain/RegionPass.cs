using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A way out of a Greyspine region: walking into its box takes the hero to <see cref="toRegion"/>, arriving at that
    /// region's entry <see cref="toEntry"/> (0 from below, 1 from above). Both ways (the chapter can be walked back and
    /// forth). The box is the collider's bounds, checked a few times a second (the hero has no Rigidbody).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RegionPass : MonoBehaviour
    {
        [Range(1, 4)] public int toRegion = 2;
        [Range(0, 1)] public int toEntry;

        BoxCollider box;
        float next;

        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.2f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) return;
            Vector3 local = transform.InverseTransformPoint(hero.transform.position) - box.center;
            Vector3 half = box.size * 0.5f;
            if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.z) > half.z || Mathf.Abs(local.y) > half.y + 1f) return;
            var gm = GreyspineManager.Current;
            if (gm != null) gm.GoTo(toRegion, toEntry);
        }
    }
}
