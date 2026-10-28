using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// One of Chapter V's 1v1 fights (design: ashvale-chapter5-story.md, "1v1 fights" and "Duel AI"): who, where, how
    /// strong, which skill set drives them, and what winning sets. Strength is relative to the hero (their max health),
    /// so a duel is the same fight at level 30 or 45 — it's about the skills on Q/W/E/R.
    /// </summary>
    public class DuelSpec
    {
        public string id, opponentName, rank, title, place;
        /// <summary>Shown in the preparation stage: their style, their combos, their support skill.</summary>
        public string hint;
        /// <summary>The enemy definition (Data/Enemies) for the body: visual, speed, attack timing.</summary>
        public string definitionId;
        /// <summary>Opponent health and per-hit damage as multiples of the hero's max health.</summary>
        public float healthVsHero = 3f, damageVsHero = 0.07f;
        /// <summary>The <see cref="AI.EnemySkillSet"/> that gives them their tactics.</summary>
        public System.Type skills;
        /// <summary>Chance to sidestep a projectile (before it learns the hero's habits).</summary>
        public float dodgeChance = 0.2f;
        public string startLine, yieldLine, winLine;
        /// <summary>The flag set when the hero wins (never cleared: the duel is done).</summary>
        public string winFlag;
        /// <summary>Where it's fought: the centre of the ground and how far apart the two start.</summary>
        public Vector3 center;
        public float startGap = 12f;
        /// <summary>A crowd in the arena's stands for the fight (<see cref="ArenaCrowd"/>); null = empty stands.</summary>
        public string crowdFavourite;
        /// <summary>The crowd's chants and gasps: who they're for (the opponent's name when <see cref="crowdFavourite"/> is set).</summary>
        public string[] crowdCheers, crowdGasps;
        /// <summary>Above 0: the fight stops when the opponent's health falls to this share (Ruler's Day's final is cut
        /// short at half health) and counts as reached, not won: the opponent doesn't yield.</summary>
        public float stopAtRatio;
        /// <summary>Ruler's Day: before the first try the herald calls them in (<see cref="Cinematics.OpponentIntroCutscene"/>):
        /// the subtitle on their name card, what they do as they walk in, and their line to the hero.</summary>
        public bool intro;
        public string introTitle, introBeat, introLine;
    }
}
