using Ashvale.Core;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// "Bones", the Rookery's dice den (ashvale-chapter5-story.md, "Dice den"; backlog 54, the user's go-ahead
    /// 2026-11-08): a cellar off a Rookery lane with a doorman, open from dusk to the dawn bells. One game: you and the
    /// house each throw two dice, the higher total wins and a tie goes to the house. The gambler throws first, sees the
    /// total, then raises (doubles the stake), stays, or folds (loses half); then the house throws. Stakes 1–500 gold at
    /// someone else's table. Or pay the boss for a table of your own and be the house: your pot covers the winners,
    /// gamblers sit down one by one, and ties are yours. At dawn the Cathedral's bells ring; anyone still in the cellar
    /// when the Watch comes down loses every coin they carry and owes the city a fine. No city tax: it's illegal.
    /// The townsfolk talk about it, and "Try Your Luck" sends you there.
    /// </summary>
    public static class BonesGame
    {
        public const string Room = "bones", Quest = "q_ch5_try_your_luck";
        public const string VisitedFlag = "ch5_bones_visited", PlayedFlag = "ch5_bones_played", OwnTableFlag = "ch5_bones_own_table";
        public const string RumourAction = "vm_bones_rumour", OwnTableAction = "vm_bones_own_table";
        public const float Opens = 20f, Closes = 6f, BellsAt = 6f, RaidAt = 6.25f;
        public const int MinStake = 1, MaxStake = 500, OwnTableFee = 150, RaidFine = 50;

        static GameSession S => GameSession.Current;

        /// <summary>From dusk till the dawn bells.</summary>
        public static bool IsOpen(float hour) => hour >= Opens || hour < Closes;

        /// <summary>Who wins: the gambler only with the higher total (a tie is the house's).</summary>
        public static bool GamblerWins(int gambler, int house) => gambler > house;

        /// <summary>What the gambler wins or loses (+/-) on a round, after raising or folding.</summary>
        public static int Payout(int stake, bool raised, bool folded, bool gamblerWins)
        {
            if (folded) return -Mathf.CeilToInt(stake / 2f);
            int s = raised ? stake * 2 : stake;
            return gamblerWins ? s : -s;
        }

        public static int Die(System.Random rng) => rng.Next(1, 7);

        public static void Register()
        {
            Dialogue.DialogueActions.Register(RumourAction, Rumour);
            Dialogue.DialogueActions.Register(OwnTableAction, BuyTable);
        }

        public static void Unregister()
        {
            Dialogue.DialogueActions.Unregister(RumourAction);
            Dialogue.DialogueActions.Unregister(OwnTableAction);
        }

        /// <summary>Someone told you about the den: "Try Your Luck" starts (once).</summary>
        public static void Rumour()
        {
            var s = S; if (s == null) return;
            if (s.Quests.StateOf(Quest) == Quests.QuestState.Unavailable) s.StartQuest(Quest);
        }

        /// <summary>Pay the boss for a table of your own (once).</summary>
        static void BuyTable()
        {
            var s = S; if (s == null) return;
            if (s.Flags.Has(OwnTableFlag)) { UIMessageEvent.Show("Vesper Kine: \"The corner table's yours. Sit down and deal.\"", new Color(0.9f, 0.8f, 0.6f)); return; }
            var hero = Player.Hero.Current;
            if (hero == null || !hero.TryGetComponent(out Player.HeroInventory inv) || !inv.Bag.SpendGold(OwnTableFee))
            {
                UIMessageEvent.Warn("Vesper Kine: \"" + OwnTableFee + " gold, up front. Come back when you have it.\"");
                return;
            }
            s.Flags.Set(OwnTableFlag, true);
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.8f);
            UIMessageEvent.Show("Vesper Kine: \"The corner table's yours. Bring your own pot — when it's dry, you're done for the night.\"", new Color(0.95f, 0.85f, 0.55f));
        }

        /// <summary>A round was played: the quest's last step.</summary>
        public static void Played()
        {
            var s = S; if (s == null) return;
            if (!s.Flags.Has(PlayedFlag)) VellmarkStory.Mark(PlayedFlag);
            if (s.Quests.StateOf(Quest) == Quests.QuestState.Complete) s.CompleteQuest(Quest);   // nobody to hand it to: done at the table
        }

        // ---------------------------------------------------------------- the dawn

        static int bellsRungDay = -1, raidDay = -1;

        /// <summary>Called while the den's room is the one you're in: the bells at six, the raid a quarter after.</summary>
        public static void Tick()
        {
            var s = S; if (s == null) return;
            if (!s.Flags.Has(VisitedFlag)) { Rumour(); VellmarkStory.Mark(VisitedFlag); }   // down the steps: "Try Your Luck"'s first step (found it without the rumour: the quest starts here)
            float h = s.Clock.Hour; int day = s.Clock.Day;
            if (h >= BellsAt && h < RaidAt && bellsRungDay != day)
            {
                bellsRungDay = day;
                for (int i = 0; i < 3; i++) Audio.AudioDirector.Play(Audio.SfxKind.Bell, 0.9f, 0.85f + i * 0.05f);
                UIMessageEvent.Warn("The Cathedral bells. Dawn — the Watch comes down at a quarter past. Get out!");
            }
            if (h >= RaidAt && h < Closes + 2f && raidDay != day)
            {
                raidDay = day;
                Raid();
            }
        }

        static void Raid()
        {
            var hero = Player.Hero.Current;
            if (hero == null || !hero.TryGetComponent(out Player.HeroInventory inv)) return;
            if (UI.BonesTableWindow.IsOpen) UI.BonesTableWindow.CloseNow();
            int took = inv.Bag.Gold;
            if (took > 0) inv.Bag.SpendGold(took);
            GuildJobs.AddDebt(RaidFine);
            Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 1f, 0.8f);
            UIMessageEvent.Warn("The Watch! Boots on the stairs — they turn out every pocket: " + took + " gold gone, and a fine of " + RaidFine + " gold on your name (pay Vesna Crane).");
            if (VellmarkInteriors.Current != null) GameSession.Current.Travel(GameSession.VellmarkScene, VellmarkInteriors.OutArrival(Room));
        }
    }
}
