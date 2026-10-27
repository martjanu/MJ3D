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
            // the guild's adventurers came to watch the newcomer get thrown out
            crowdFavourite = "Mira Vesk",
            crowdCheers = new[] { "Laughter from the stands.", "\"Two coppers says he doesn't last a minute!\"", "\"Go on, Mira — teach the newcomer!\"", "\"Rank E! Rank E!\"" },
            crowdGasps = new[] { "The laughing stops.", "\"Did the newcomer just hit Mira?\"", "Someone in the stands whistles.", "\"Huh. Not bad.\"" },
        };

        public const string KaelWonFlag = "ch5_kael_beaten";

        /// <summary>Act 2, "The Unbeaten": Kael Draven, rank A, at night in front of a crowd that's all his. Win → the
        /// job is done (rank A needs it).</summary>
        public static DuelSpec KaelDuel() => new DuelSpec
        {
            id = "duel_kael_unbeaten", opponentName = "Kael Draven", rank = "A", title = "The Unbeaten", place = "the Arena, by night",
            hint = "A rogue who has never lost, and the crowd's darling. He circles and waits for an opening.\n" +
                   "• Smoke: a grey puff and he's gone — he comes out behind you and stabs. Move when the smoke bursts.\n" +
                   "• Dagger fan: a green glint, then five poisoned knives. While you're poisoned he dashes in.\n" +
                   "• Smoke Veil: hurt, he vanishes and comes back from far away to start over.\n" +
                   "He dodges half your spells, and more of the one you repeat.",
            definitionId = "enemy_duel_kael", skills = typeof(KaelSkills),
            healthVsHero = 3f, damageVsHero = 0.075f, dodgeChance = 0.5f,
            startLine = "They came to watch me win. Let's not keep them waiting.",
            yieldLine = "...Alright! Alright. I yield. Enjoy it — next time they'll be cheering when I take it back.",
            winLine = "Stay down. The crowd paid for a show, not a funeral.",
            winFlag = KaelWonFlag, center = ArenaCenter, startGap = 12f,
            crowdFavourite = "Kael Draven",
            crowdCheers = new[] { "KAEL! KAEL! KAEL!", "Gut the newcomer, Kael!", "Unbeaten! Unbeaten!", "Show-off! ...We love you, Kael!" },
            crowdGasps = new[] { "The crowd gasps.", "A hush over the stands.", "Boos — for you. Then, here and there, someone claps.", "\"He's bleeding! Kael's bleeding!\"" },
        };
    }
}
