using UnityEngine;

namespace Ashvale.Survival
{
    /// <summary>
    /// Hunger and fatigue as plain numbers (unit-tested).
    /// Satiety 1 = full, 0 = starved (death). Fatigue 0 = rested, 1 = collapse.
    /// Rates come from <see cref="SurvivalConfig"/>; a rate multiplier covers Vitality and overweight.
    /// </summary>
    public class SurvivalNeeds
    {
        readonly SurvivalConfig cfg;

        public float Satiety { get; private set; } = 1f;
        public float Fatigue { get; private set; }

        public bool Starved => Satiety <= 0f;
        public bool Exhausted => Fatigue >= 1f;
        public bool Hungry => Satiety < cfg.hungerPenaltyBelow;
        public bool Tired => Fatigue > cfg.fatiguePenaltyAbove;

        public SurvivalNeeds(SurvivalConfig config) { cfg = config; }

        /// <summary>Cheat (Ctrl+Shift+F): hunger never drops and the bar stays full.</summary>
        public static bool CheatNoHunger;
        /// <summary>Chapter XI's night of the assault: hunger, thirst and fatigue stand still (the user, 2026-10-30).</summary>
        public static bool Paused;

        /// <summary>
        /// Advance by real seconds. <paramref name="hungerRate"/> / <paramref name="fatigueRate"/> multiply the
        /// base speed (1 = normal; Vitality lowers it, carrying too much raises fatigue).
        /// </summary>
        public void Tick(float realSeconds, float hungerRate = 1f, float fatigueRate = 1f)
        {
            if (realSeconds <= 0f) return;
            Satiety = SatietyAfter(Satiety, realSeconds, hungerRate);
            Fatigue = Mathf.Clamp01(Fatigue + realSeconds * fatigueRate / cfg.secondsRestedToCollapse);
        }

        /// <summary>What <paramref name="satiety"/> becomes after this many real seconds at <paramref name="hungerRate"/>
        /// (nothing changes: the bed asks this before a night's sleep).</summary>
        public float SatietyAfter(float satiety, float realSeconds, float hungerRate = 1f)
            => CheatNoHunger ? 1f : Mathf.Clamp01(satiety - Mathf.Max(0f, realSeconds) * hungerRate / cfg.secondsFullToStarved);

        /// <summary>Waking with no more food than this counts as starving in your sleep.</summary>
        public const float SleepFoodMargin = 0.01f;

        /// <summary>A sleep of this many real seconds, starting at <paramref name="satiety"/>, would empty the food bar.</summary>
        public bool StarvesInSleep(float satiety, float realSeconds, float sleepHungerRate)
            => SatietyAfter(satiety, realSeconds, sleepHungerRate) <= SleepFoodMargin;

        /// <summary>Food restores satiety (0.35 = 35% of the bar). Returns the amount actually restored.</summary>
        public float Eat(float amount)
        {
            float before = Satiety;
            Satiety = Mathf.Clamp01(Satiety + Mathf.Max(0f, amount));
            return Satiety - before;
        }

        /// <summary>Rest lowers fatigue (sleeping sets it to a target).</summary>
        public void SetFatigue(float value) => Fatigue = Mathf.Clamp01(value);
        public void SetSatiety(float value) => Satiety = Mathf.Clamp01(value);

        /// <summary>Vitality above the starting value makes both meters move slower (never below the floor).</summary>
        public static float VitalityRate(SurvivalConfig cfg, float vitality, float startingVitality)
            => Mathf.Max(cfg.minRateFromVitality, 1f / (1f + cfg.vitalityResistPerPoint * Mathf.Max(0f, vitality - startingVitality)));
    }
}
