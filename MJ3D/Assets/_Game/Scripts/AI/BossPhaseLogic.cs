using System;

namespace Ashvale.AI
{
    /// <summary>What the queen does next.</summary>
    public enum BossAction { None, Bite, Spit, WebBurst, Summon }

    /// <summary>
    /// The Giant Spider Queen's decision rules, separated from Unity so they can be unit-tested.
    /// Phase 1 (above 60% HP): bite, spit when the hero is far, summons every 18 s.
    /// Phase 2 (60–30%): web bursts join the rotation, summons every 14 s.
    /// Phase 3 (below 30%, enraged): everything faster, summons every 10 s, bites hit harder.
    /// </summary>
    public class BossPhaseLogic
    {
        public int Phase { get; private set; } = 1;
        public float LastSummon { get; private set; } = -100f;
        public float LastWeb { get; private set; } = -100f;
        public float LastSpit { get; private set; } = -100f;
        public float LastBite { get; private set; } = -100f;

        public event Action<int> PhaseChanged;

        public static int PhaseFor(float healthRatio) => healthRatio <= 0.3f ? 3 : healthRatio <= 0.6f ? 2 : 1;

        public float SummonInterval => Phase == 3 ? 10f : Phase == 2 ? 14f : 18f;
        public float WebInterval => Phase == 3 ? 7f : 10f;
        public float SpitInterval => Phase == 3 ? 2.2f : 3.2f;
        public float BiteInterval => Phase == 3 ? 1.1f : 1.6f;
        public float BiteDamageMultiplier => Phase == 3 ? 1.35f : 1f;
        public int SpiderlingsPerSummon => Phase == 3 ? 3 : 2;
        public float SpeedMultiplier => Phase == 3 ? 1.3f : 1f;

        /// <summary>Update the phase from health; returns true if it changed.</summary>
        public bool UpdatePhase(float healthRatio)
        {
            int p = PhaseFor(healthRatio);
            if (p <= Phase) return false;   // never goes back
            Phase = p;
            PhaseChanged?.Invoke(p);
            return true;
        }

        /// <summary>Pick the next action. Priority: summon (if due and few spiderlings) > web (phase 2+) > bite in reach > spit at range.</summary>
        public BossAction Decide(float now, float distanceToHero, float biteReach, int livingSpiderlings, int maxSpiderlings)
        {
            if (now - LastSummon >= SummonInterval && livingSpiderlings < maxSpiderlings) return BossAction.Summon;
            if (Phase >= 2 && now - LastWeb >= WebInterval && distanceToHero <= biteReach * 3f) return BossAction.WebBurst;
            if (distanceToHero <= biteReach) return now - LastBite >= BiteInterval ? BossAction.Bite : BossAction.None;
            return now - LastSpit >= SpitInterval ? BossAction.Spit : BossAction.None;
        }

        public void Mark(BossAction a, float now)
        {
            switch (a)
            {
                case BossAction.Summon: LastSummon = now; break;
                case BossAction.WebBurst: LastWeb = now; break;
                case BossAction.Spit: LastSpit = now; break;
                case BossAction.Bite: LastBite = now; break;
            }
        }
    }
}
