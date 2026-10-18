using System;

namespace Ashvale.AI
{
    /// <summary>What the queen does next.</summary>
    public enum BossAction { None, Bite, Spit, WebBurst, Summon, Lunge, Drop, WebPatch, PoisonPool, WebBolt }

    /// <summary>
    /// The Giant Spider Queen's decision rules, separated from Unity so they can be unit-tested.
    /// Phase 1 HUNTER (100–60 %): bites, poison spit, lunges across the arena along a red telegraph line.
    /// Phase 2 NEST (60–30 %): up on the ceiling web and untouchable — drops onto marked circles, sends
    ///   spiderling waves, spins sticky web patches; when both egg sacs die she falls stunned and fights on the ground.
    /// Phase 3 COCOON (30–10 %): enraged — poison pools, web bolts that cocoon the hero, everything faster.
    /// At 10 % the finale (web blast + Blue Flame Rune) takes over; she can't be killed by damage.
    /// </summary>
    public class BossPhaseLogic
    {
        public const float FinaleRatio = 0.1f;

        public int Phase { get; private set; } = 1;
        float lastSummon = -100f, lastWeb = -100f, lastSpit = -100f, lastBite = -100f, lastLunge = -100f,
              lastDrop = -100f, lastPatch = -100f, lastPool = -100f, lastBolt = -100f;

        public event Action<int> PhaseChanged;

        public static int PhaseFor(float healthRatio) => healthRatio <= 0.3f ? 3 : healthRatio <= 0.6f ? 2 : 1;
        public static string PhaseName(int phase) => phase == 3 ? "Cocoon" : phase == 2 ? "Nest" : "Hunter";

        public float SummonInterval => Phase == 3 ? 12f : Phase == 2 ? 14f : 18f;
        public float NestSummonInterval => 11f;
        public float WebInterval => Phase == 3 ? 7f : 10f;
        public float SpitInterval => Phase == 3 ? 2.2f : 3.2f;
        public float BiteInterval => Phase == 3 ? 1.1f : 1.6f;
        public float LungeInterval => Phase == 3 ? 5f : 7f;
        public float DropInterval => 4.5f;
        public float PatchInterval => 6f;
        public float PoolInterval => 6f;
        public float BoltInterval => 9f;
        public float BiteDamageMultiplier => Phase == 3 ? 1.35f : 1f;
        public int SpiderlingsPerSummon => Phase == 3 ? 3 : 2;
        public float SpeedMultiplier => Phase == 3 ? 1.3f : 1f;
        public const float LungeMaxDistance = 14f;

        /// <summary>Update the phase from health; returns true if it changed.</summary>
        public bool UpdatePhase(float healthRatio)
        {
            int p = PhaseFor(healthRatio);
            if (p <= Phase) return false;   // never goes back
            Phase = p;
            PhaseChanged?.Invoke(p);
            return true;
        }

        /// <summary>
        /// Next action on the ground. Priority: summon (due, room left) &gt; web bolt (3) &gt; poison pool (3) &gt;
        /// web burst (2+, near) &gt; lunge (far but within reach of a charge) &gt; bite in reach &gt; spit at range.
        /// </summary>
        public BossAction Decide(float now, float distanceToHero, float biteReach, int livingSpiderlings, int maxSpiderlings)
        {
            if (now - lastSummon >= SummonInterval && livingSpiderlings < maxSpiderlings) return BossAction.Summon;
            if (Phase >= 3 && now - lastBolt >= BoltInterval) return BossAction.WebBolt;
            if (Phase >= 3 && now - lastPool >= PoolInterval && distanceToHero > biteReach) return BossAction.PoisonPool;
            if (Phase >= 2 && now - lastWeb >= WebInterval && distanceToHero <= biteReach * 3f) return BossAction.WebBurst;
            if (distanceToHero > biteReach * 1.6f && distanceToHero <= LungeMaxDistance && now - lastLunge >= LungeInterval) return BossAction.Lunge;
            if (distanceToHero <= biteReach) return now - lastBite >= BiteInterval ? BossAction.Bite : BossAction.None;
            return now - lastSpit >= SpitInterval ? BossAction.Spit : BossAction.None;
        }

        /// <summary>Next action while hanging in the nest (phase 2 before the egg sacs die): summon &gt; drop &gt; web patch.</summary>
        public BossAction DecideNest(float now, int livingSpiderlings, int maxSpiderlings)
        {
            if (now - lastSummon >= NestSummonInterval && livingSpiderlings < maxSpiderlings) return BossAction.Summon;
            if (now - lastDrop >= DropInterval) return BossAction.Drop;
            if (now - lastPatch >= PatchInterval) return BossAction.WebPatch;
            return BossAction.None;
        }

        public void Mark(BossAction a, float now)
        {
            switch (a)
            {
                case BossAction.Summon: lastSummon = now; break;
                case BossAction.WebBurst: lastWeb = now; break;
                case BossAction.Spit: lastSpit = now; break;
                case BossAction.Bite: lastBite = now; break;
                case BossAction.Lunge: lastLunge = now; break;
                case BossAction.Drop: lastDrop = now; break;
                case BossAction.WebPatch: lastPatch = now; break;
                case BossAction.PoisonPool: lastPool = now; break;
                case BossAction.WebBolt: lastBolt = now; break;
            }
        }
    }
}
