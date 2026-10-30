using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// The dark storeroom by the lift's foot (Chapter X, Vaelor's Ember test): inside, no daylight at all. With Vaelor's
    /// book learnt, keeping Ember lit in here for three seconds passes the test.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DarkRoom : MonoBehaviour
    {
        public const float TestSeconds = 3f;
        /// <summary>The hero stands inside (the manager keeps the room black while he does).</summary>
        public static bool HeroInside { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => HeroInside = false;

        float litFor;

        Collider box;

        void Awake() => box = GetComponent<Collider>();
        void OnDisable() => HeroInside = false;

        void Update()
        {
            // (the hero has no rigidbody, so no trigger events: a plain bounds check)
            var h = Hero.Current;
            bool inside = h != null && box != null && box.bounds.Contains(h.transform.position + Vector3.up * 0.8f);
            if (!inside && HeroInside) litFor = 0f;
            HeroInside = inside;
            if (!HeroInside || CanopyStory.Has(CanopyStory.EmberTested) || !CanopyStory.Has(CanopyStory.EmberGiven)) return;
            if (!Skills.HeroEmber.IsLit(Hero.Current)) { litFor = 0f; return; }
            litFor += Time.deltaTime;
            if (litFor < TestSeconds) return;
            CanopyStory.Mark(CanopyStory.EmberTested);
            UIMessageEvent.Show("The flame fills the storeroom: sacks, rope, the boats' oars stacked to the roof. It works. Go and tell Vaelor.", new Color(1f, 0.8f, 0.5f));
        }
    }
}
