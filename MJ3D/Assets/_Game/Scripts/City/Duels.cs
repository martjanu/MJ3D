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
            crowdCheers = new[] { "Laughter from the stands.", "\"Two coppers says {he} doesn't last a minute!\"", "\"Go on, Mira — teach the newcomer!\"", "\"Rank E! Rank E!\"" },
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
    


        // ---------------------------------------------------------------- Ruler's Day (Act 3): the tournament

        /// <summary>Round 1, Day 2 morning: Sir Otto Grell, the High Ward's shield knight.</summary>
        public static DuelSpec OttoRound() => new DuelSpec
        {
            id = "duel_rd_otto", opponentName = "Sir Otto Grell", rank = "A", title = "Ruler's Day · Round One", place = "the Arena, morning",
            hint = "A shield knight of the High Ward. His shield turns aside most blows from the front.\n" +
                   "• Go round him, or use spells: the shield only covers his front.\n" +
                   "• Shield bash: a blue ring in front of him, a stun, then a heavy blow in a red circle.\n" +
                   "• Charge: a long blue strip — step off it, then punish him while he recovers.\n" +
                   "• Bulwark: below 40 % his shield blazes gold for a few seconds. Back off and wait it out.",
            definitionId = "enemy_duel_otto", skills = typeof(OttoSkills),
            healthVsHero = 3.4f, damageVsHero = 0.075f, dodgeChance = 0f,
            startLine = "Sir Otto Grell, of the High Ward. I shall try not to hurt you overmuch.",
            yieldLine = "...I yield. A fair bout. The High Ward will remember your name.",
            winLine = "Stay down, friend. There is no shame in it.",
            center = ArenaCenter, startGap = 12f, intro = true, introTitle = "Rank A · the Wall of the High Ward", introBeat = "shield", introLine = "Sir Otto Grell, of the High Ward. May the better shield win — and it will be mine.",
            crowdFavourite = "Sir Otto Grell",
            crowdCheers = new[] { "\"The Wall of the High Ward!\"", "\"Otto! Otto!\"", "\"Break {him}, Sir Otto!\"", "Polite applause from the noble seats." },
            crowdGasps = new[] { "\"Round the shield — {he} went round the shield!\"", "A murmur in the stands.", "\"Who IS that?\"", "Someone cheers for you." },
        };

        /// <summary>The quarter-final, Day 2 noon: Old Mordecai Venn, the ice mage.</summary>
        public static DuelSpec MordecaiRound() => new DuelSpec
        {
            id = "duel_rd_mordecai", opponentName = "Old Mordecai Venn", rank = "A", title = "Ruler's Day · Quarter-final", place = "the Arena, noon",
            hint = "An ancient ice mage. He keeps far away and makes you slow.\n" +
                   "• Come close and he blinks away, leaving frost that slows you.\n" +
                   "• Icefall: a pale ring under you, then ice roots you — and the Ice Lance follows down a line from him.\n" +
                   "• Frost Floor: a wide ring that slows.\n" +
                   "• Ice Armour: below 40 % frost covers his robe; it soaks up blows and slows whoever hits him.\n" +
                   "He sidesteps many spells, and more of the one you repeat.",
            definitionId = "enemy_duel_mordecai", skills = typeof(MordecaiSkills),
            healthVsHero = 2.6f, damageVsHero = 0.08f, dodgeChance = 0.4f,
            startLine = "Another young one in a hurry. Sit a while. The cold is patient.",
            yieldLine = "Enough. Enough... My old bones yield. Go on, then — go and lose to the Draven boy.",
            winLine = "There. Now you are still. Think about it.",
            center = ArenaCenter, startGap = 14f, intro = true, introTitle = "Rank A · forty Ruler's Days", introBeat = "runes", introLine = "Forty years I have walked out onto this sand. Let us see if you are the one who sends me home early.",
            crowdFavourite = "Old Mordecai Venn",
            crowdCheers = new[] { "\"Freeze {him}, old man!\"", "\"Mordecai! Mordecai!\"", "The front rows pull their cloaks tight.", "\"Forty years and never out in the first round!\"" },
            crowdGasps = new[] { "\"The old man's bleeding!\"", "A gasp from the stands.", "\"Hit him again!\"", "Steam rises off the sand." },
        };

        /// <summary>The semi-final, Day 2 evening: Kael Draven again, out for revenge.</summary>
        public static DuelSpec KaelRematch() => new DuelSpec
        {
            id = "duel_rd_kael", opponentName = "Kael Draven", rank = "A", title = "Ruler's Day · Semi-final", place = "the Arena, evening",
            hint = "Kael again — stronger, with new tricks, and he wants it back.\n" +
                   "• All his old moves: smoke and backstab, the poisoned dagger fan, the dash, Smoke Veil.\n" +
                   "• Decoys: two copies dart out of the smoke. They're harmless and melt at a touch — find the real one.\n" +
                   "• Caltrops: green rings scattered on the sand slow and poison you.\n" +
                   "• Once, when he's badly hurt, he backs off to drink something green — hit him to break it.",
            definitionId = "enemy_duel_kael", skills = typeof(KaelRematchSkills),
            healthVsHero = 3.4f, damageVsHero = 0.08f, dodgeChance = 0.55f,
            startLine = "There you are. Smile for them, rookie — this time they're watching ME win.",
            yieldLine = "...No. No, no — fine! I yield! Go on, take your final. You'll need more than luck against Hale.",
            winLine = "Back where you belong. On the sand.",
            center = ArenaCenter, startGap = 12f, intro = true, introTitle = "Rank A · the Unbeaten (once)", introBeat = "wave", introLine = "You took something from me, rookie. Tonight they watch me take it back.",
            crowdFavourite = "Kael Draven",
            crowdCheers = new[] { "KAEL! KAEL! KAEL!", "\"Revenge, Kael!\"", "\"Unbeaten! ...Well. Nearly.\"", "\"Finish the rookie!\"" },
            crowdGasps = new[] { "\"Not again —\"", "A groan from the stands.", "Half the arena is on its feet.", "Someone starts chanting your name." },
        };

        /// <summary>The final, Day 3: Rennick Hale. Fought for real until he's at half health — then Act 4 begins.</summary>
        public static DuelSpec RennickFinal() => new DuelSpec
        {
            id = "duel_rd_rennick", opponentName = "Rennick Hale", rank = "champion", title = "Ruler's Day · The Final", place = "the Arena, before the Governor's box",
            hint = "The city's champion, Corwin Hale's son, with his father's sword.\n" +
                   "• War cry: a roar and a red glow; for a while he's quicker and hits harder.\n" +
                   "• Leap slam: a red ring where you stand — he lands in it and stuns. Move.\n" +
                   "• Spinning cut: a ring round him, two turns of the blade.\n" +
                   "• Rally: below half health a war cry heals him and staggers you if you're close.\n" +
                   "He rolls out of many spells.",
            definitionId = "enemy_duel_rennick", skills = typeof(RennickSkills),
            healthVsHero = 4f, damageVsHero = 0.085f, dodgeChance = 0.45f,
            startLine = "For my father. And for them. Let's give Vellmark a final it'll remember.",
            yieldLine = "Ha — you're good. You're really good. Again —",
            winLine = "Get up. I won't win a final against someone on their knees.",
            center = ArenaCenter, startGap = 12f, stopAtRatio = 0.5f, intro = true, introTitle = "The city's champion · son of Corwin Hale", introBeat = "sword", introLine = "My father would have liked you, I think. That won't stop me.",
            crowdFavourite = "Rennick Hale",
            crowdCheers = new[] { "HALE! HALE! HALE!", "\"The champion!\"", "\"For Corwin!\"", "The Governor rises in her box to watch." },
            crowdGasps = new[] { "The whole arena gasps.", "\"He's hurt — the champion's hurt!\"", "\"Who IS this?\"", "A roar for you, from the cheap seats." },
        };
    }
}
