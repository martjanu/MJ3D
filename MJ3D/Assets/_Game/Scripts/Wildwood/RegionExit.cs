using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The way on out of a region: walking into its box takes the hero to the next one, for good. The box is the
    /// collider's bounds, checked a few times a second (the hero has no Rigidbody, so trigger events never come). Not
    /// while a hunter is chasing him close by (<see cref="HunterSenses.HeroChased"/>).
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RegionExit : MonoBehaviour
    {
        BoxCollider box;
        float next, nextWarn;
        /// <summary>A hunter chasing within this far keeps the way shut.</summary>
        public const float ChasedWithin = 45f;

        void Awake() { box = GetComponent<BoxCollider>(); box.isTrigger = true; }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.2f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            Vector3 local = transform.InverseTransformPoint(hero.transform.position) - box.center;
            Vector3 half = box.size * 0.5f;
            if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.z) > half.z || Mathf.Abs(local.y) > half.y + 1f) return;
            var wm = WildwoodManager.Current;
            if (wm == null) return;
            // with them on his heels he can't lose them over open ground: shake them off first (balance, 2026-10-29)
            if (HunterSenses.HeroChased(hero.transform.position, ChasedWithin))
            {
                if (Time.time >= nextWarn)
                {
                    nextWarn = Time.time + 5f;
                    UIMessageEvent.Show("They're right behind you. You'll never lose them out in the open — shake them off first.", new Color(1f, 0.75f, 0.55f));
                }
                return;
            }
            wm.LeaveRegion(GetComponentInParent<WildwoodRegion>());
        }
    }
}
