using UnityEngine;

namespace Ashvale.City
{
    /// <summary>Chapter V's duels as specs (ashvale-chapter5-story.md, "1v1 fights"). Ids and flags are permanent (saves).</summary>
    public static class Duels
    {
        public const string MiraWonFlag = "ch5_trial_won";

        /// <summary>The arena in the Guild Quarter (the city's own landmark).</summary>
        public static Vector3 ArenaCenter
        {
            get
            {
                foreach (var l in VellmarkMap.Landmarks) if (l.id == "arena") return new Vector3(l.at.x, 0f, l.at.y);
                return Vector3.zero;
            }
        }

        /// <summary>Act 1, "Prove It": the paid trial against the B-rank examiner. Win → rank C.</summary>
        public static DuelSpec MiraTrial() => new DuelSpec
        {
            id = "duel_mira_trial", opponentName = "Mira Vesk", rank = "B", title = "Prove It", place = "the Arena",
            hint = "A quick swordswoman who likes to make newcomers look foolish.\n" +
                   "• Feint: a short fake lunge, then the real one — wait for the second.\n" +
                   "• Hit and jump back: she strikes up close and leaps away.\n" +
                   "• Second Wind: below 40 % she backs off to heal (green glow) — hit her hard to break it.\n" +
                   "She sidesteps some spells, and more of the one you repeat.",
            definitionId = "enemy_duel_mira", skills = typeof(MiraSkills),
            healthVsHero = 3f, damageVsHero = 0.07f, dodgeChance = 0.2f,
            startLine = "Another hero from nowhere? Let's see what you've got.",
            yieldLine = "Enough! ...Enough. You'll do, newcomer. Rank C — don't make me regret it.",
            winLine = "Down already? Get up. Again.",
            winFlag = MiraWonFlag, center = ArenaCenter, startGap = 10f,
        };
    }
}
