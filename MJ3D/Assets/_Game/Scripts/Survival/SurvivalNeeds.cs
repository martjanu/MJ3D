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

        /// <summary>
        /// Advance by real seconds. <paramref name="hungerRate"/> / <paramref name="fatigueRate"/> multiply the
        /// base speed (1 = normal; Vitality lowers it, carrying too much raises fatigue).
        /// </summary>
        public void Tick(float realSeconds, float hungerRate = 1f, float fatigueRate = 1f)
        {
            if (realSeconds <= 0f) return;
            Satiety = CheatNoHunger ? 1f : Mathf.Clamp01(Satiety - realSeconds * hungerRate / cfg.secondsFullToStarved);
            Fatigue = Mathf.Clamp01(Fatigue + realSeconds * fatigueRate / cfg.secondsRestedToCollapse);
        }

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
