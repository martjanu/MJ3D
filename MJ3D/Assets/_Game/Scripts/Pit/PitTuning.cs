using System;

namespace Ashvale.Pit
{
    /// <summary>
    /// Chapter VI's numbers (Docs/Ashvale/ashvale-chapter6-design.md). A plain class so the simulation and its tests
    /// need no assets; a config asset can hold one later.
    /// </summary>
    [Serializable]
    public class PitTuning
    {
        public int floors = 80;
        public int prisonersPerFloor = 4;
        public int moveEveryDays = 3;
        /// <summary>Where the gas wakes the hero, in order, then again from the start (he arrives on floor 1, which the
        /// order never comes back to). 2026-11-06, the user: 1 → 60 → 30 → 73 → 6, then 60 → 30 → 73 → 6 again
        /// (was 6, 24, 13, 60, 78, 1, 40).</summary>
        /// <summary>Where the gas wakes him, in order; after the last, a random floor every time (backlog 64, 2026-11-08).</summary>
        public int[] heroOrder = { 60, 30, 73, 6, 78 };
        /// <summary>Seconds the platform waits at a floor where someone is alive.</summary>
        public float stopSeconds = 30f;
        /// <summary>Seconds it waits at each floor while he rides it (2026-11-06, the user: a ride from the top took ~42 real
        /// minutes, nearly the whole time between gassings; now ~13). The Bottom keeps the full wait, to step off.</summary>
        public float riderStopSeconds = 30f;   // (no longer read: riding stops are PitManager.RiderStopSeconds / AttackedStopSeconds / CalmStopSeconds, backlog 63)
        /// <summary>The chance a day's load carries one weapon (2026-11-06, the user: a rare find; the floors above may take
        /// it first, and the one who took it drops it when killed).</summary>
        public float weaponChance = 0.2f;
        /// <summary>Portions loaded each morning (the dishes change, the amount doesn't), ± <see cref="dailyFoodSpread"/>.</summary>
        public float dailyFood = 205f;
        public float dailyFoodSpread = 0.1f;
        /// <summary>Stomach filled by one portion, and lost per day.</summary>
        public float portionSatiety = 0.5f, satietyPerDay = 0.5f;
        /// <summary>How much more a cruel prisoner grabs than they need (they hoard).</summary>
        public float cruelGreed = 1.6f;
        /// <summary>Health lost per day at an empty stomach, and poison shed per sleep (one a day off-screen).</summary>
        public float starveDamagePerDay = 0.12f, poisonShedPerSleep = 0.05f;
        /// <summary>A day's chance that a cruel prisoner kills a weak floor-mate (satiety under 0.25).</summary>
        public float murderChance = 0.12f;
        /// <summary>Share of prisoners cruel for fun (by temper: friendly, neutral, cruel), and a night's chance one of them
        /// hurts a floor-mate (and how much health that costs).</summary>
        public float[] sadistShare = { 0f, 0.1f, 0.5f };
        public float tormentChance = 0.3f, tormentDamage = 0.12f;
        /// <summary>A body's meat (portions) and the poison in each portion; eaten only by the starving.</summary>
        public float corpsePortions = 6f, corpsePoison = 0.12f;
        /// <summary>A tap's mouthful (2026-11-06, the user): as much water as a jug's, and this much poison with it.</summary>
        public float tapPoison = 0.08f;
        /// <summary>What a healing potion gives back (share of max health) and an antidote takes off (poison).</summary>
        public float potionHeal = 0.5f, antidoteCure = 0.4f;
        /// <summary>A day's chance that a prisoner with a free off-hand grabs an item off the platform: friendly, neutral, cruel.</summary>
        public float[] grabChance = { 0.25f, 0.55f, 0.9f };
        /// <summary>Zones' last floors: the Ledge, the Drip, the Rot; the Hungry runs to the last floor.</summary>
        public int ledgeEnd = 12, dripEnd = 32, rotEnd = 56;
        /// <summary>Stronger prisoners by depth (backlog 59, the Balancing session's numbers, user-approved 2026-11-08):
        /// a step per zone (Ledge, Drip, Rot, Hungry; the Bottom as the Hungry), on top of <see cref="PitWorld.Toughness"/>.
        /// Health takes the top of the range and blows the bottom: deep fights last longer without one-shots.</summary>
        public float[] zoneHealth = { 1.25f, 1.40f, 1.60f, 2.00f };
        public float[] zoneDamage = { 1.25f, 1.35f, 1.50f, 1.75f };
    }
}
