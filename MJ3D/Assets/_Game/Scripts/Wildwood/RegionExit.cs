using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The way on out of a region: walking into its box takes the hero to the next one, for good. The box is the
    /// collider's bounds, checked a few times a second (the hero has no Rigidbody, so trigger events never come). Not
    /// while a hunter is chasing him close by (<see cref="HunterSenses.HeroChased"/>), and in Chapter VII not while he
    /// has any star (<see cref="StarsRefuse"/>); in Chapter IX the same on the two roads to Ashvale, not in the flight.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class RegionExit : MonoBehaviour
    {
        BoxCollider box;
        float next, nextWarn;
        /// <summary>A hunter chasing within this far keeps the way shut.</summary>
        public const float ChasedWithin = 45f;

        /// <summary>The way on stays shut for the stars (plain rule, for the tests): in Chapter VII, with any star at all.</summary>
        public static bool StarsRefuse(int stars, bool chapterSeven) => chapterSeven && stars > 0;
        /// <summary>The same in Chapter IX, on the roads to Ashvale only (the user, 2026-11-25): the flight's five stars
        /// never fall, so there only a chase keeps the way shut.</summary>
        public static bool StarsRefuse(int stars, bool chapterSeven, bool ninthRoad) => (chapterSeven || ninthRoad) && stars > 0;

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
            // Chapter VII: not with a single star on him (the user, 2026-11-10: "you can't go on to the next region while you
            // have stars"): he hides and waits until nobody is looking for him, then goes on
            bool ninthRoad = WildwoodStory.Ch9 && wm.Region < Homecoming.HomecomingStory.Woods;
            if (StarsRefuse(wm.Search != null ? wm.Search.Stars : 0, StarTiers.On, ninthRoad))
            {
                if (Time.time >= nextWarn)
                {
                    nextWarn = Time.time + 6f;
                    UIMessageEvent.Show(ninthRoad ? "You can't go on while they're searching for you (the stars). Lie low until the search dies down, then go on."
                                                  : "Not with the wood still looking for you. Lie low until the search dies down, then go on.", new Color(1f, 0.75f, 0.55f));
                }
                return;
            }
            wm.LeaveRegion(GetComponentInParent<WildwoodRegion>());
        }
    }
}
