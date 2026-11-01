using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Chapter V, Act 1 — Arrival (ashvale-chapter5-story.md): "Salt and Coin" (harbour fee + city tax at the arrival
    /// pier, a first night at the Drowned Gull), "Rank E" (register at the Adventurers' Guild: rank E whatever your
    /// level; the guild verifies what you did abroad) and "Prove It" (pay the trial fee, 1v1 against Mira Vesk in the
    /// arena: win → rank C). The talk is in the NPCs' dialogue graphs (built by VellmarkBuilder); this holds the ids,
    /// the prices and the scripted actions the dialogue calls. Taxes are flavour: you notice them, they never block you.
    /// </summary>
    public static class VellmarkStory
    {
        public const string SaltQuest = "q_ch5_salt_and_coin", RankQuest = "q_ch5_rank_e", TrialQuest = "q_ch5_prove_it";
        public const string HarbourPaid = "ch5_harbour_paid", InnNight = "ch5_inn_night", Registered = "ch5_registered", TrialPaid = "ch5_trial_paid";
        // the guiding quests (the user, 2026-11-01: it must always be clear where the next quest is): turned down the
        // trial → "talk to Odile about it"; after the trial → read the job board; a note on the board → see who's next
        public const string TalkTrialQuest = "q_ch5_talk_trial", BoardQuest = "q_ch5_job_board", SeeClerkQuest = "q_ch5_see_clerk", SeeVesnaQuest = "q_ch5_see_vesna";
        public const string BoardSeen = "ch5_board_seen", TrialLaterAction = "vm_trial_later", TrialHeardAction = "vm_trial_heard";
        public const string Vesna = "npc_c5_vesna_crane";
        public const string HarbourMaster = "npc_c5_harbourmaster", Innkeeper = "npc_c5_innkeeper", Clerk = "npc_c5_guild_clerk", Mira = "npc_c5_mira";
        /// <summary>The Drowned Gull's counter (the innkeeper's service).</summary>
        public const string InnService = "vm_inn";
        public const int HarbourFee = 10, HarbourTax = 5, InnTax = 5, TrialFee = 30, TrialTax = 10;
        /// <summary>Dialogue actions (DialogueEffect Custom keys).</summary>
        public const string RegisterAction = "vm_register", TrialAction = "vm_trial", HarbourAction = "vm_harbour_paid", HarbourOwedAction = "vm_harbour_owed", PayLevyAction = "vm_pay_levy";

        static GameSession S => GameSession.Current;

        /// <summary>Set a story flag and let Flag objectives see it.</summary>
        public static void Mark(string flag)
        {
            var s = S; if (s == null || string.IsNullOrEmpty(flag)) return;
            s.Flags.Set(flag, true);
            s.Quests.OnKeyEvent(ObjectiveKind.Flag, flag);
            // "Salt and Coin" hands itself in: fee paid and a night slept, nobody to walk back to — and the hero knows what's
            // next: signing on at the Guild ("Rank E" starts by itself)
            if (s.Quests.StateOf(SaltQuest) == QuestState.Complete)
            {
                s.CompleteQuest(SaltQuest);
                if (s.Quests.StateOf(RankQuest) == QuestState.Unavailable)
                {
                    s.StartQuest(RankQuest);
                    UIMessageEvent.Show("A dry bed and a night's sleep. Time to sign on at the Adventurers' Guild — Odile Sparrow keeps its gate.", new Color(0.95f, 0.85f, 0.55f));
                }
            }
            if (s.Quests.StateOf(BoardQuest) == QuestState.Complete) s.CompleteQuest(BoardQuest);
        }

        /// <summary>Called by VellmarkManager while the city is loaded.</summary>
        public static void Register()
        {
            DialogueActions.Register(RegisterAction, RegisterAtGuild);
            DialogueActions.Register(TrialAction, StartTrial);
            DialogueActions.Register(HarbourAction, () => Mark(HarbourPaid));
            DialogueActions.Register(PayLevyAction, () => { if (GuildJobs.Debt <= 0) UIMessageEvent.Show("Vesna Crane: \"You owe nothing. Today.\"", new Color(0.9f, 0.8f, 0.6f)); else if (GuildJobs.PayDebtFromPurse() == 0) UIMessageEvent.Show("Vesna Crane: \"Empty purse. The board will wait for you.\"", new Color(0.95f, 0.75f, 0.5f)); });
            DialogueActions.Register(HarbourOwedAction, () => { GuildJobs.AddDebt(HarbourFee + HarbourTax); Mark(HarbourPaid); });   // let off — on the city's books
            DialogueActions.Register(TrialLaterAction, () => Restart(TalkTrialQuest));   // "not now": the trial waits in the log
            DialogueActions.Register(TrialHeardAction, () => { });                        // (the talk quest closes itself as she speaks)
            EventBus.Unsubscribe<QuestUpdatedEvent>(OnQuest); EventBus.Subscribe<QuestUpdatedEvent>(OnQuest);
            EventBus.Unsubscribe<Npc.TalkRequestedEvent>(OnTalk); EventBus.Subscribe<Npc.TalkRequestedEvent>(OnTalk);
        }

        /// <summary>Speak to Odile and she pays what the guild owes you for finished jobs, before anything else.</summary>
        static void OnTalk(Npc.TalkRequestedEvent e)
        {
            if (e.npc == null || e.npc.Definition == null || e.npc.Definition.id != Clerk) return;
            int n = GuildJobs.CollectAll();
            if (n > 0) UIMessageEvent.Show("Odile counts out your pay" + (n > 1 ? " for " + n + " jobs" : "") + ", less the guild's cut.", new Color(1f, 0.85f, 0.35f));
        }

        /// <summary>The "talk to ..." quests hand themselves in as soon as they're done (talking to that person was the point).</summary>
        static void OnQuest(QuestUpdatedEvent e)
        {
            var s = S; var q = e.quest;
            if (s == null || q == null || q.Def == null || q.State != QuestState.Complete) return;
            string id = q.Def.id;
            if (id == TalkTrialQuest || id == SeeClerkQuest || id == SeeVesnaQuest || id == BoardQuest) s.CompleteQuest(id);
        }

        /// <summary>Start a guiding quest again, fresh (turned down twice: it's back in the log).</summary>
        public static void Restart(string questId)
        {
            var s = S; if (s == null) return;
            s.Quests.RemoveWhere(id => id == questId);
            s.StartQuest(questId);
        }

        /// <summary>A note pinned on the job board when there's no job you can take: whoever opens the next step.</summary>
        public static void PinBoardNote()
        {
            var s = S; if (s == null) return;
            string q = GuildJobs.Debt > 0 ? SeeVesnaQuest : SeeClerkQuest;
            if (s.Quests.StateOf(q) == QuestState.Active) return;
            Restart(q);
            UIMessageEvent.Show(q == SeeVesnaQuest ? "A note on the board, in red ink: \"Levy owing? See Vesna Crane at the Guild gate.\""
                                                   : "A note pinned for you: \"Nothing here for you yet — see Odile Sparrow in the Guild's hall.\"", new Color(0.95f, 0.85f, 0.55f));
        }

        public static void Unregister()
        {
            DialogueActions.Unregister(RegisterAction);
            DialogueActions.Unregister(TrialAction);
            DialogueActions.Unregister(HarbourAction);
            DialogueActions.Unregister(HarbourOwedAction);
            DialogueActions.Unregister(PayLevyAction);
            DialogueActions.Unregister(TrialLaterAction);
            DialogueActions.Unregister(TrialHeardAction);
            EventBus.Unsubscribe<QuestUpdatedEvent>(OnQuest);
            EventBus.Unsubscribe<Npc.TalkRequestedEvent>(OnTalk);
        }

        /// <summary>Walking off the boat: the harbour's first demand is the first quest (once).</summary>
        public static void OnArrived()
        {
            var s = S; if (s == null) return;
            if (s.Quests.StateOf(SaltQuest) == QuestState.Unavailable) s.StartQuest(SaltQuest);
            CatchUp();
        }

        /// <summary>A game that slept at the Drowned Gull before the chain existed (2026-11-01) still gets "Rank E".</summary>
        public static void CatchUp()
        {
            var s = S; if (s == null) return;
            if (s.Quests.StateOf(SaltQuest) == QuestState.TurnedIn && s.Quests.StateOf(RankQuest) == QuestState.Unavailable && !s.Flags.Has(Registered))
                s.StartQuest(RankQuest);
        }

        /// <summary>With nothing on: who gives the next piece of work (the user, 2026-11-01: always make clear where the next
        /// quest is). The harbour first, then the Guild's clerk, who keeps the jobs and the trial.</summary>
        public static string NextLead(out string why)
        {
            var s = S;
            if (s != null && !s.Flags.Has(HarbourPaid)) { why = "Harbourmaster Quint on the arrival pier wants his fee"; return HarbourMaster; }
            why = "Odile Sparrow, at her desk in the Adventurers' Guild hall, hands out the work";
            return Clerk;
        }

        /// <summary>A night at the Drowned Gull (paid or worked for).</summary>
        public static void SleptAtInn() { if (S != null && !S.Flags.Has(InnNight)) Mark(InnNight); }

        /// <summary>The clerk writes you down: rank E, whoever you are. Vellmark recognises no other guild's papers, so
        /// what you earned before (Ashvale, the Sunscar) doesn't count here; banked points stay untouched in the save.
        /// Then the ledger: he signs his epithet (once, for good), with the talk held until he has.</summary>
        static void RegisterAtGuild()
        {
            var s = S; if (s == null || s.Flags.Has(Registered)) return;
            s.Quests.SetRank(Rank.E);
            Mark(Registered);
            if (!HeroEpithet.Chosen) UI.EpithetWindow.Show();
        }

        /// <summary>Mira at the arena gate: the duel. She stands aside while it's fought (her duel body takes her place).</summary>
        static void StartTrial()
        {
            var s = S; if (s == null || s.Flags.Has(Duels.MiraWonFlag) || DuelController.Active) return;
            var npc = FindNpc(Mira);
            if (npc != null) npc.gameObject.SetActive(false);
            DuelController.Begin(Duels.MiraTrial(), won =>
            {
                if (npc != null) npc.gameObject.SetActive(true);
                if (!won || S == null) return;
                Mark(Duels.MiraWonFlag);
                S.Quests.RaiseRankTo(Rank.C);
                UIMessageEvent.Show("The adventurers in the stands go quiet. Then someone starts to clap.", new Color(0.95f, 0.85f, 0.55f));
            });
        }

        static Npc.NpcBrain FindNpc(string id)
        {
            foreach (var n in Npc.NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == id) return n;
            return null;
        }
    }
}
