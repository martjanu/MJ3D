using UnityEngine;

namespace Ashvale.Combat
{
    /// <summary>
    /// Pure damage math (no Unity scene access, fully testable).
    /// Order: base -> variance (+-10%) -> crit -> element multiplier -> armor (physical only) -> round.
    /// </summary>
    public static class DamageCalculator
    {
        /// <summary>Armor constant for ratio mitigation: armor / (armor + K). 50 armor = 50% less physical damage.</summary>
        public const float ArmorK = 50f;
        public const float Variance = 0.1f;

        public static float ArmorMitigation(float armor) => armor <= 0f ? 0f : armor / (armor + ArmorK);

        public static float ElementMultiplier(DamageType type, Resistance[] resistances)
        {
            if (resistances == null) return 1f;
            for (int i = 0; i < resistances.Length; i++)
                if (resistances[i].type == type) return resistances[i].multiplier;
            return 1f;
        }

        /// <param name="varianceRoll01">Random value 0..1 for the +-10% spread (0.5 = no change).</param>
        /// <param name="critRoll01">Random value 0..1; a crit happens when it is below critChance.</param>
        public static DamageResult Compute(in DamageInfo info, float armor, Resistance[] resistances,
                                           float varianceRoll01, float critRoll01)
        {
            var result = new DamageResult();
            float element = ElementMultiplier(info.type, resistances);
            if (element <= 0f) { result.immune = true; return result; }

            float dmg = info.amount * (1f - Variance + 2f * Variance * Mathf.Clamp01(varianceRoll01));
            if (info.critChance > 0f && critRoll01 < info.critChance)
            {
                result.crit = true;
                dmg *= info.critMultiplier > 1f ? info.critMultiplier : 1.5f;
            }
            dmg *= element;
            if (info.type == DamageType.Physical) dmg *= 1f - ArmorMitigation(armor);

            result.final = Mathf.Max(1f, Mathf.Round(dmg));
            return result;
        }
    }
}
