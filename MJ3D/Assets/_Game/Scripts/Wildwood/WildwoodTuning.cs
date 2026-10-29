using System;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Chapter VII's numbers (Docs/Ashvale/ashvale-chapter7-design.md). A plain class, like the Pit's, so the rules and
    /// their tests need no assets.
    /// </summary>
    [Serializable]
    public class WildwoodTuning
    {
        /// <summary>The search level's top (five stars).</summary>
        public const float MaxStars = 5f;

        /// <summary>Spotted: the level jumps up to the next whole star, then climbs this much a second while still seen.</summary>
        public float seenRisePerSecond = 0.22f;
        /// <summary>A body found raises it this much; a peaceful person killed, this much (at once).</summary>
        public float bodyFound = 1f, peacefulKilled = 2f;
        /// <summary>Unseen this long before it starts to fall.</summary>
        public float calmDelay = 20f;
        /// <summary>Falling, per second: on the move, lying low (standing still), in cover (a bush, tall grass, the dark).</summary>
        public float fallMoving = 0.006f, fallStill = 0.016f, fallInCover = 0.024f;
        /// <summary>Asleep (a campfire, an empty hut, a thick bush): stars lost per game hour.</summary>
        public float fallPerSleptHour = 0.6f;
        /// <summary>Crawling into a hiding place takes this many stars off (each place once).</summary>
        public float hidingPlaceDrop = 3f;
        /// <summary>A region change keeps this share (4 stars → 2).</summary>
        public float regionKeep = 0.5f;
        /// <summary>The campfires save only at this or below.</summary>
        public float campfireMaxStars = 1f;
        /// <summary>Searchers sent after the hero by whole stars (index 0..5); the edge cases cap the total at 8.</summary>
        public int[] searchers = { 0, 2, 3, 5, 6, 8 };
        public int maxSearchers = 8;
        /// <summary>Three deaths at the same place make the searchers fewer and weaker by these shares.</summary>
        public int easeAfterDeaths = 3;
        public float easedCount = 0.75f, easedStrength = 0.85f;
        /// <summary>A hunter on the chase runs this much faster than he walks (3.8–4.1 m/s → about 6.5): faster than the
        /// hero walking, slower than him running, so only running gets away, and running costs stamina (balance, 2026-10-29).
        /// The hounds don't (they're fast already).</summary>
        public float chaseSpeed = 1.6f;
        /// <summary>A knocked-out hunter wakes after this many real seconds (5–6 minutes).</summary>
        public float knockoutSeconds = 330f;
        /// <summary>Waking, he adds this many stars if the hero is still within <see cref="wakeShoutRange"/>.</summary>
        public float wakeShout = 1f, wakeShoutRange = 30f;
    }
}
