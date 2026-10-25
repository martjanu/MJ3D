using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Stats
{
    /// <summary>
    /// The hero's attributes, level, XP and live modifiers. Base attributes are the only stored truth;
    /// every other number is recomputed: (formula base + sum of flats) x (1 + sum of percents).
    /// Plain C# so it is unit-testable and easy to save (store base attributes, level, xp, points).
    /// </summary>
    public class CharacterStats
    {
        readonly StatFormulas formulas;
        readonly XpCurve curve;
        readonly int pointsPerLevel;
        readonly float[] attributes = new float[StatInfo.AttributeCount];
        readonly List<StatModifier> modifiers = new List<StatModifier>(32);
        readonly float[] cache, flat, pct;
        Func<Stat, float> attr;
        bool dirty = true;

        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        public int UnspentPoints { get; private set; }
        public int XpToNext => curve.ToNext(Level);
        public StatFormulas Formulas => formulas;

        /// <summary>Raised whenever any value may have changed (modifiers, points, level).</summary>
        public event Action Changed;
        /// <summary>New level reached (raised once per level gained).</summary>
        public event Action<int> LeveledUp;

        public CharacterStats(StatFormulas formulas, XpCurve curve, int pointsPerLevel, float startingAttribute = 5f)
        {
            this.formulas = formulas ?? new StatFormulas();
            this.curve = curve ?? new XpCurve();
            this.pointsPerLevel = pointsPerLevel;
            for (int i = 0; i < attributes.Length; i++) attributes[i] = startingAttribute;
            cache = new float[StatInfo.Count];
            flat = new float[StatInfo.Count];
            pct = new float[StatInfo.Count];
        }

        /// <summary>Spent attribute value without gear (what the player put in).</summary>
        public float BaseAttribute(Stat s) => StatInfo.IsAttribute(s) ? attributes[(int)s] : 0f;

        public float Get(Stat s)
        {
            if (dirty) Recompute();
            return cache[(int)s];
        }

        public int GetInt(Stat s) => Mathf.FloorToInt(Get(s) + 0.0001f);

        public bool Meets(StatRequirement r) => GetInt(r.stat) >= r.minimum;

        // ---------- modifiers ----------

        public void AddModifier(StatModifier m) { modifiers.Add(m); MarkDirty(); }

        public void AddModifiers(IEnumerable<StatBonus> bonuses, object source)
        {
            foreach (var b in bonuses) modifiers.Add(new StatModifier(b, source));
            MarkDirty();
        }

        /// <summary>Remove every modifier pushed by <paramref name="source"/>. Returns how many were removed.</summary>
        public int RemoveModifiersFrom(object source)
        {
            int n = modifiers.RemoveAll(m => ReferenceEquals(m.source, source));
            if (n > 0) MarkDirty();
            return n;
        }

        // ---------- points and XP ----------

        /// <summary>No attribute may be raised past this by spending points (0 = no cap). Chapter 0 caps at 5: the
        /// tutorial's points bring every attribute exactly to where Chapter I starts.</summary>
        public int AttributeCap { get; set; }

        public bool CanSpendOn(Stat attribute) => StatInfo.IsAttribute(attribute) && UnspentPoints > 0 && (AttributeCap <= 0 || attributes[(int)attribute] < AttributeCap);

        public bool SpendPoint(Stat attribute)
        {
            if (!CanSpendOn(attribute)) return false;
            UnspentPoints--;
            attributes[(int)attribute] += 1f;
            MarkDirty();
            return true;
        }

        /// <summary>Add XP; returns how many levels were gained.</summary>
        public int AddXp(int amount)
        {
            if (amount <= 0) return 0;
            Xp += amount;
            int gained = 0;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                UnspentPoints += pointsPerLevel;
                gained++;
                MarkDirty();   // listeners update max HP/mana before the level-up refill
                LeveledUp?.Invoke(Level);
            }
            Changed?.Invoke();
            return gained;
        }

        /// <summary>Restore saved progress (step 5 save system / death reset).</summary>
        public void SetState(int level, int xp, int unspentPoints, float[] baseAttributes)
        {
            Level = Mathf.Max(1, level); Xp = Mathf.Max(0, xp); UnspentPoints = Mathf.Max(0, unspentPoints);
            if (baseAttributes != null)
                for (int i = 0; i < attributes.Length && i < baseAttributes.Length; i++) attributes[i] = baseAttributes[i];
            MarkDirty();
        }

        public float[] CopyBaseAttributes() => (float[])attributes.Clone();

        // ---------- internals ----------

        void MarkDirty() { dirty = true; Changed?.Invoke(); }

        void Recompute()
        {
            dirty = false;
            int n = StatInfo.Count;
            Array.Clear(flat, 0, n);
            Array.Clear(pct, 0, n);
            for (int i = 0; i < modifiers.Count; i++)
            {
                var m = modifiers[i];
                flat[(int)m.stat] += m.flat;
                pct[(int)m.stat] += m.percent;
            }
            // Attributes first: derived formulas read the final (gear-adjusted) attributes.
            for (int i = 0; i < StatInfo.AttributeCount; i++)
                cache[i] = Mathf.Max(0f, (attributes[i] + flat[i]) * (1f + pct[i]));
            if (attr == null) attr = s => cache[(int)s];
            for (int i = StatInfo.AttributeCount; i < n; i++)
            {
                var s = (Stat)i;
                float v = (formulas.Base(s, attr, Level) + flat[i]) * (1f + pct[i]);
                cache[i] = Mathf.Max(0f, v);
            }
            cache[(int)Stat.CritChance] = Mathf.Clamp(cache[(int)Stat.CritChance], 0f, 0.75f);
            // regeneration has a ceiling: a big Intelligence buys a deep pool, not endless casting
            cache[(int)Stat.ManaRegen] = Mathf.Min(cache[(int)Stat.ManaRegen], formulas.maxManaRegen);
            cache[(int)Stat.HealthRegen] = Mathf.Min(cache[(int)Stat.HealthRegen], formulas.maxHealthRegen);
            cache[(int)Stat.StaminaRegen] = Mathf.Min(cache[(int)Stat.StaminaRegen], formulas.maxStaminaRegen);
            cache[(int)Stat.MoveSpeed] = Mathf.Max(0.2f, cache[(int)Stat.MoveSpeed]);
            cache[(int)Stat.AttackSpeed] = Mathf.Max(0.2f, cache[(int)Stat.AttackSpeed]);
        }
    }
}
