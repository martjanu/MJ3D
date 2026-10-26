using Ashvale.Core;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Chapter V, Act 2 (ashvale-chapter5-story.md "From C to A"): the guild's district jobs, taken and paid at the job
    /// board in the Guild yard. Each tier is a pool of four; any three raise your rank (C → B now, B → A later). The guild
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
        public const string RankBFlag = "ch5_rank_b";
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

        static GameSession S => GameSession.Current;

        public static bool Open => S != null && S.Flags.Has(Duels.MiraWonFlag);
        public static int Debt => S != null ? S.Flags.Number(DebtKey) : 0;
        public static QuestState State(Job j) => S != null ? S.Quests.StateOf(j.quest) : QuestState.Unavailable;
        public static int Done(Job[] tier) { int n = 0; foreach (var j in tier) if (State(j) == QuestState.TurnedIn) n++; return n; }

        /// <summary>Why the board won't give you this job now (null = it will).</summary>
        public static string CantTake(Job j)
        {
            if (!Open) return "Rank C and up only.";
            if (State(j) != QuestState.Unavailable) return null;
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
        public static bool Collect(Job j)
        {
            var s = S; if (s == null || State(j) != QuestState.Complete) return false;
            s.CompleteQuest(j.quest);
            if (s.Quests.StateOf(j.quest) != QuestState.TurnedIn) return false;
            UIMessageEvent.Show(j.title + ": " + j.pay + " gold, less the guild's " + j.cut + ".", new Color(1f, 0.85f, 0.35f));
            PayDebtFromPurse();
            if (Done(TierC) >= TierSize && !s.Flags.Has(RankBFlag))
            {
                s.Flags.Set(RankBFlag, true);
                s.Quests.RaiseRankTo(Rank.B);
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
