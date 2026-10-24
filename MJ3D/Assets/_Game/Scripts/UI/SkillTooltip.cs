using System.Text;
using Ashvale.Player;
using Ashvale.Skills;
using UnityEngine;

namespace Ashvale.UI
{
    /// <summary>
    /// The card that pops up over a skill (skill bar, spellbook, assign panel): what it costs, what it does per target,
    /// how far it reaches, and the rest of its numbers, worked out for the hero as he is now (spell power applied).
    /// </summary>
    public static class SkillTooltip
    {
        static readonly StringBuilder sb = new StringBuilder(512);

        public static string Describe(SkillDefinition s, Hero hero)
        {
            if (s == null) return "";
            float sp = hero != null ? hero.SpellPower : 1f;
            sb.Clear();
            sb.Append("<b><size=19>").Append(s.displayName).Append("</size></b>\n");
            sb.Append("<color=#A8A29A>").Append(Kind(s)).Append(" · ").Append(s.element).Append("</color>\n");
            if (!string.IsNullOrEmpty(s.description)) sb.Append("<color=#C9BFA8>").Append(s.description).Append("</color>\n");
            sb.Append('\n');
            Row("Mana", s.manaCost.ToString("0"));
            if (s.baseDamage > 0f)
            {
                float dmg = s.baseDamage * sp;
                string per = s.kind == SkillKind.Chain ? "per target (first; " + Mathf.RoundToInt(s.chainFalloff * 100f) + "% less each jump)" : s.radius > 0f || s.kind == SkillKind.Nova || s.kind == SkillKind.Lance ? "per target in the area" : "per target";
                Row("Damage", dmg.ToString("0") + "  <color=#A8A29A>" + per + "</color>");
                if (s.critChance > 0f) Row("Crit", Mathf.RoundToInt(s.critChance * 100f) + "%");
            }
            if (s.healAmount > 0f) Row("Heals", (s.healAmount * sp).ToString("0"));
            if (s.kind == SkillKind.Drain && s.drainShare > 0f) Row("Drains", Mathf.RoundToInt(s.drainShare * 100f) + "% of damage as health");
            if (s.kind != SkillKind.Nova && s.kind != SkillKind.HolyLight && s.range > 0f) Row("Range", s.range.ToString("0.#") + " m");
            if (s.radius > 0f) Row("Area", s.radius.ToString("0.#") + " m radius");
            if (s.kind == SkillKind.Chain && s.chainJumps > 0) Row("Chains", s.chainJumps + " jump" + (s.chainJumps == 1 ? "" : "s") + ", " + s.chainRange.ToString("0.#") + " m apart");
            Row("Cooldown", s.cooldown.ToString("0.#") + " s");
            if (s.castTime > 0.05f) Row("Cast time", s.castTime.ToString("0.##") + " s");
            if (s.kind == SkillKind.Meteor && s.delay > 0f) Row("Falls after", s.delay.ToString("0.#") + " s");
            if (s.stunSeconds > 0f) Row("Stun", s.stunSeconds.ToString("0.#") + " s");
            if (s.rootSeconds > 0f) Row("Root", s.rootSeconds.ToString("0.#") + " s");
            if (s.slowSeconds > 0f && s.slowFactor < 1f) Row("Slow", Mathf.RoundToInt((1f - s.slowFactor) * 100f) + "% for " + s.slowSeconds.ToString("0.#") + " s");
            if (s.knockback > 0f) Row("Knockback", s.knockback.ToString("0.#"));
            if (s.kind == SkillKind.HolyLight) Row("Hurts", s.damagesTags.ToString().Replace(",", " and").ToLowerInvariant() + " only");
            return sb.ToString().TrimEnd('\n');
        }

        static void Row(string k, string v) => sb.Append("<color=#D8C89A>").Append(k).Append(":</color>  ").Append(v).Append('\n');

        static string Kind(SkillDefinition s)
        {
            switch (s.kind)
            {
                case SkillKind.Projectile: return s.radius > 0f ? "Bolt, bursts on impact" : "Bolt";
                case SkillKind.Nova: return "Burst around you";
                case SkillKind.Chain: return "Chain";
                case SkillKind.Blink: return "Blink";
                case SkillKind.HolyLight: return "Holy light";
                case SkillKind.Meteor: return "Meteor";
                case SkillKind.Drain: return "Drain";
                default: return s.kind.ToString();
            }
        }
    }
}
