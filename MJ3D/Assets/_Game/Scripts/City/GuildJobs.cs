using Ashvale.Core;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Chapter V, Act 2 (ashvale-chapter5-story.md "From C to A"): the guild's district jobs, taken and paid at the job
    /// board in the Guild yard. Each tier is a pool of four; any three raise your rank (C → B; B → A, where the Kael Draven
    /// duel must be one of the three). The guild
    /// takes a cut of every pay. Vesna Crane's adventurer levy falls due every few days; unpaid it is debt, and in debt the
    /// board gives you no new jobs (nothing else is blocked — the player can never get stuck). Pay already earned can
    /// always be collected; the levy owed comes out of it first.
    /// Ids are permanent (saves): quest ids, flags, and the numbers "ch5_levy_debt" / "ch5_levy_day".
    /// </summary>
    public static class GuildJobs
    {
        public struct Job
        {
            public string quest, title, district, blurb;
            /// <summary>The pay before the guild's cut; the quest's gold reward is what's left.</summary>
            public int pay, cut;
            public int Net => pay - cut;
        }

        public const int TierSize = 3;
        public const string RankBFlag = "ch5_rank_b", RankAFlag = "ch5_rank_a";
        /// <summary>B → A: the Kael Draven duel is always one of the three (he wants his revenge in the tournament).</summary>
        public const string RequiredB = "q_ch5_job_unbeaten";
        public const string DebtKey = "ch5_levy_debt", LevyDayKey = "ch5_levy_day";
        /// <summary>The adventurer levy: this much every <see cref="LevyEveryDays"/> days, from the day you make rank C.</summary>
        public const int Levy = 25, LevyEveryDays = 3;

        /// <summary>C → B: the four district jobs (the quest assets are built by VellmarkAct2).</summary>
        public static readonly Job[] TierC =
        {
            new Job { quest = "q_ch5_job_fog_runners", title = "Fog Runners", district = "The Harbour", pay = 120, cut = 30,
                      blurb = "Smugglers slip in at the sea gate on foggy nights. The Harbour Watch wants names, cargo, and an end to it." },
            new Job { quest = "q_ch5_job_bell_tower", title = "The Bell Tower", district = "Old Town", pay = 140, cut = 35,
                      blurb = "Something has nested in the cathedral's bell tower. Stone-skinned, winged, and it took the bell-ringer's dog." },
            new Job { quest = "q_ch5_job_below_graves", title = "Below the Graves", district = "Lowtown", pay = 130, cut = 32,
                      blurb = "Ghouls in the catacombs under the graveyard. The gravediggers won't go down any more. Clear them out." },
            new Job { quest = "q_ch5_job_river", title = "What the River Brings", district = "Lantern Gardens", pay = 110, cut = 28,
                      blurb = "Dead fish on the river, and something in the water that bites. Find out what's killing it, and where it comes from." },
        };

        /// <summary>B → A: the four district jobs (the quest assets are built by VellmarkAct2B). The Unbeaten is required.</summary>
        public static readonly Job[] TierB =
        {
            new Job { quest = "q_ch5_job_ledger", title = "The Ledger", district = "Crown Hill (the High Ward)", pay = 170, cut = 42,
                      blurb = "Lord Edric Varne's tax ledger was stolen from the Magistracy. He wants it back, unread, and quietly." },
            new Job { quest = "q_ch5_job_missing", title = "The Missing", district = "The Rookery", pay = 90, cut = 22,
                      blurb = "People vanish from the Rookery at night. A mother has pinned her coins to the board: find her son." },
            new Job { quest = "q_ch5_job_grey_wagons", title = "Grey Wagons", district = "The North Road", pay = 180, cut = 45,
                      blurb = "Garrison wagons are attacked outside the north gate. Ride with the next one and see it through." },
            new Job { quest = RequiredB, title = "The Unbeaten", district = "The Arena", pay = 200, cut = 50,
                      blurb = "Kael Draven, rank A, the crowd's darling, has never lost a duel. Beat him in the arena, at night, and the A is yours. Required." },
        };

        static GameSession S => GameSession.Current;

        /// <summary>The tier on the board now: C → B until rank B is earned, then B → A.</summary>
        public static Job[] CurrentTier => S != null && S.Flags.Has(RankBFlag) ? TierB : TierC;

        /// <summary>A C-tier job still in hand (in progress, or done and not paid) once the board shows B → A: the board
        /// keeps a row for it so it can still be finished and collected. Null when there is none.</summary>
        public static Job? Leftover()
        {
            if (CurrentTier != TierB) return null;
            foreach (var j in TierC) { var st = State(j); if (st == QuestState.Complete) return j; }
            foreach (var j in TierC) { var st = State(j); if (st == QuestState.Active) return j; }
            return null;
        }
        static bool InTierB(Job j) { foreach (var b in TierB) if (b.quest == j.quest) return true; return false; }

        /// <summary>Three jobs of the tier — and for B → A the Unbeaten has to be one of them.</summary>
        public static bool TierDone(Job[] tier)
        {
            if (Done(tier) < TierSize) return false;
            if (tier == TierB && (S == null || S.Quests.StateOf(RequiredB) != QuestState.TurnedIn)) return false;
            return true;
        }

        public static bool Open => S != null && S.Flags.Has(Duels.MiraWonFlag);
        public static int Debt => S != null ? S.Flags.Number(DebtKey) : 0;
        public static QuestState State(Job j) => S != null ? S.Quests.StateOf(j.quest) : QuestState.Unavailable;
        public static int Done(Job[] tier) { int n = 0; foreach (var j in tier) if (State(j) == QuestState.TurnedIn) n++; return n; }

        /// <summary>Why the board won't give you this job now (null = it will).</summary>
        /// <summary>Something on the board for you right now: a job you can take, one in hand, or pay waiting.</summary>
        public static bool AnyToDo()
        {
            foreach (var j in CurrentTier)
            {
                var st = State(j);
                if (st == QuestState.Complete || st == QuestState.Active || (st == QuestState.Unavailable && CantTake(j) == null)) return true;
            }
            return Leftover().HasValue;
        }

        public static string CantTake(Job j)
        {
            if (!Open) return "Rank C and up only.";
            if (State(j) != QuestState.Unavailable) return null;
            if (InTierB(j) && !S.Flags.Has(RankBFlag)) return "Rank B and up only.";
            if (Debt > 0) return "Vesna Crane: \"Settle your levy first. " + Debt + " gold.\"";
            return null;
        }

        public static bool Take(Job j)
        {
            var s = S; if (s == null || CantTake(j) != null || State(j) != QuestState.Unavailable) return false;
            s.StartQuest(j.quest);
            return s.Quests.StateOf(j.quest) == QuestState.Active;
        }

        /// <summary>Collect a finished job's pay: the levy owed comes out of it, and the third job of a tier raises the rank.</summary>
        /// <summary>Odile Sparrow pays every finished job when you speak to her (the user, 2026-11-01: the reward comes from
        /// the guild's person, not the board). Returns how many were paid.</summary>
        public static int CollectAll()
        {
            int n = 0;
            foreach (var tier in new[] { TierC, TierB }) foreach (var j in tier) if (State(j) == QuestState.Complete && Collect(j)) n++;
            return n;
        }

        public static bool Collect(Job j)
        {
            var s = S; if (s == null || State(j) != QuestState.Complete) return false;
            s.CompleteQuest(j.quest);
            if (s.Quests.StateOf(j.quest) != QuestState.TurnedIn) return false;
            UIMessageEvent.Show(j.title + ": " + j.pay + " gold, less the guild's " + j.cut + ".", new Color(1f, 0.85f, 0.35f));
            PayDebtFromPurse();
            if (TierDone(TierC) && !s.Flags.Has(RankBFlag))
            {
                s.Flags.Set(RankBFlag, true);
                s.Quests.RaiseRankTo(Rank.B);
            }
            else if (s.Flags.Has(RankBFlag) && TierDone(TierB) && !s.Flags.Has(RankAFlag))
            {
                s.Flags.Set(RankAFlag, true);
                s.Quests.RaiseRankTo(Rank.A);
                UIMessageEvent.Show("Rank A. Odile stamps your card twice, to be sure. The tournament will have you now.", new Color(0.95f, 0.85f, 0.55f));
                RulersDay.Announce();
            }
            return true;
        }

        /// <summary>Pay what you can of the levy owed (Vesna, or straight out of collected pay).</summary>
        public static int PayDebtFromPurse()
        {
            var s = S; var hero = Player.Hero.Current;
            if (s == null || hero == null || !hero.TryGetComponent(out Player.HeroInventory inv)) return 0;
            int pay = Mathf.Min(Debt, inv.Bag.Gold);
            if (pay <= 0 || !inv.Bag.SpendGold(pay)) return 0;
            s.Flags.SetNumber(DebtKey, Debt - pay);
            UIMessageEvent.Show("Levy paid: " + pay + " gold" + (Debt > 0 ? " (" + Debt + " still owed)." : "."), new Color(0.9f, 0.8f, 0.6f));
            return pay;
        }

        public static void GiveGold(int amount)
        {
            var hero = Player.Hero.Current;
            if (amount > 0 && hero != null && hero.TryGetComponent(out Player.HeroInventory inv)) inv.Bag.AddGold(amount, true);
        }

        /// <summary>Money owed to the city (the levy; a harbour fee you couldn't pay).</summary>
        public static void AddDebt(int amount)
        {
            var s = S; if (s == null || amount <= 0) return;
            s.Flags.SetNumber(DebtKey, Debt + amount);
        }

        /// <summary>Called now and then while in Vellmark: the levy falls due every few days once you're rank C.</summary>
        public static void Tick()
        {
            var s = S; if (s == null || s.Clock == null || !Open) return;
            int today = s.Clock.Day;
            if (!s.Flags.HasNumber(LevyDayKey)) { s.Flags.SetNumber(LevyDayKey, today); return; }   // the first is due a few days after rank C
            if (today < s.Flags.Number(LevyDayKey) + LevyEveryDays) return;
            s.Flags.SetNumber(LevyDayKey, today);
            AddDebt(Levy);
            UIMessageEvent.Show("The adventurer levy is due: " + Levy + " gold to Vesna Crane at the Guild (" + Debt + " owed).", new Color(0.95f, 0.75f, 0.5f));
        }
    }
}
