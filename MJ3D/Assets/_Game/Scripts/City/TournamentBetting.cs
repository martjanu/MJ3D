using Ashvale.Core;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// The betting booth at the arena (Ruler's Day, Day 2, between the hero's rounds: the user's choice). One bet at a
    /// time, on one of the other bouts of the round the hero fights next; the bouts are decided when the hero wins that
    /// round, and a winning slip is paid at the booth, less the city's tenth. Saved as numbers (ids are permanent):
    /// <see cref="RoundKey"/> (the round bet on, -1 none), <see cref="PickKey"/>, <see cref="OtherKey"/>, <see cref="StakeKey"/>.
    /// </summary>
    public static class TournamentBetting
    {
        public const string RoundKey = "ch5_bet_round", PickKey = "ch5_bet_pick", OtherKey = "ch5_bet_other", StakeKey = "ch5_bet_stake", SeedKey = "ch5_bracket_seed";
        public static readonly int[] Stakes = { 10, 25, 50, 100 };

        static GameSession S => GameSession.Current;

        /// <summary>The save's own bracket seed (made once, so the unnamed bouts always come out the same).</summary>
        public static int Seed
        {
            get
            {
                var s = S; if (s == null) return 1;
                if (!s.Flags.HasNumber(SeedKey)) s.Flags.SetNumber(SeedKey, Mathf.Abs(System.Environment.TickCount % 100000) + 1);
                return s.Flags.Number(SeedKey);
            }
        }

        /// <summary>The round the hero fights next (0..2), when the booth takes bets on it; -1 when it's closed.</summary>
        public static int OpenRound
        {
            get
            {
                if (S == null || !RulersDay.Entered || RulersDay.Current != RulersDay.Phase.Day2) return -1;
                for (int r = 0; r < 3; r++) if (!S.Flags.Has(RulersDay.RoundFlags[r])) return r;
                return -1;
            }
        }

        public static bool HasBet => S != null && S.Flags.HasNumber(RoundKey) && S.Flags.Number(RoundKey) >= 0;
        public static int BetRound => HasBet ? S.Flags.Number(RoundKey) : -1;
        public static int BetPick => S != null ? S.Flags.Number(PickKey) : 0;
        public static int BetOther => S != null ? S.Flags.Number(OtherKey) : 0;
        public static int BetStake => S != null ? S.Flags.Number(StakeKey) : 0;

        /// <summary>Has the round the slip is on been fought (the hero won it)?</summary>
        public static bool BetDecided => HasBet && S.Flags.Has(RulersDay.RoundFlags[BetRound]);

        public static string Place(int pick, int other, int stake)
        {
            var s = S; var hero = Player.Hero.Current;
            if (s == null || hero == null) return "";
            if (HasBet) return "One slip at a time. Collect the one you have first.";
            if (OpenRound < 0) return "The booth is closed.";
            if (!hero.TryGetComponent(out Player.HeroInventory inv) || !inv.Bag.SpendGold(stake)) return "Not enough gold.";
            s.Flags.SetNumber(RoundKey, OpenRound); s.Flags.SetNumber(PickKey, pick); s.Flags.SetNumber(OtherKey, other); s.Flags.SetNumber(StakeKey, stake);
            UIMessageEvent.Show(stake + " gold on " + TournamentBracket.Names[pick] + " at " + TournamentBracket.Odds(pick, other).ToString("0.0") + " to 1.", new Color(0.95f, 0.85f, 0.55f));
            return null;
        }

        /// <summary>Hand in a decided slip: paid if it won (less the tenth), torn up if it lost. Returns the gold paid.</summary>
        public static int Collect()
        {
            var s = S; if (s == null || !BetDecided) return 0;
            int round = BetRound, pick = BetPick, other = BetOther, stake = BetStake;
            s.Flags.SetNumber(RoundKey, -1);
            bool won = TournamentBracket.Winner(pick, other, Seed, round) == pick;
            if (!won) { UIMessageEvent.Show(TournamentBracket.Names[pick] + " lost. The bookmaker tears your slip in half.", new Color(0.9f, 0.75f, 0.6f)); return 0; }
            int gross = Mathf.RoundToInt(stake * TournamentBracket.Odds(pick, other));
            int tax = Mathf.Max(1, gross / 10);
            GuildJobs.GiveGold(gross - tax);
            UIMessageEvent.Show(TournamentBracket.Names[pick] + " won! " + gross + " gold, less " + tax + " for the city.", new Color(1f, 0.85f, 0.35f));
            return gross - tax;
        }
    }
}
