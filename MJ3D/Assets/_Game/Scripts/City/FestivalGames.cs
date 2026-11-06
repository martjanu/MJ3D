using Ashvale.Core;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Ruler's Day's side games (Day 1 on, the user's choice: timing mini-games, gold prizes only, a small taxed fee):
    /// the archery butts (<see cref="UI.ArcheryGameWindow"/>), the arm-wrestling table (<see cref="UI.StrengthGameWindow"/>) and
    /// Nimble Nell's cups (<see cref="UI.ShellGameWindow"/>, 2026-11-06).
    /// The booth keepers' dialogue runs <see cref="ArcheryAction"/> / <see cref="StrengthAction"/>; the betting booth
    /// at the arena runs <see cref="BettingAction"/>. Prize money is paid less the city's tenth.
    /// </summary>
    public static class FestivalGames
    {
        public const string ArcheryAction = "vm_archery", StrengthAction = "vm_strength", BettingAction = "vm_betting", ShellAction = "vm_shell";
        public const int Fee = 5, FeeTax = 2;

        public static void Register()
        {
            Dialogue.DialogueActions.Register(ArcheryAction, () => { if (Open() && Pay()) UI.ArcheryGameWindow.Show(); });
            Dialogue.DialogueActions.Register(StrengthAction, () => { if (Open() && Pay()) UI.StrengthGameWindow.Show(); });
            Dialogue.DialogueActions.Register(BettingAction, () => UI.BettingWindow.Show());
            Dialogue.DialogueActions.Register(ShellAction, () => { if (Open() && Pay()) UI.ShellGameWindow.Show(); });
        }

        public static void Unregister()
        {
            Dialogue.DialogueActions.Unregister(ArcheryAction);
            Dialogue.DialogueActions.Unregister(StrengthAction);
            Dialogue.DialogueActions.Unregister(BettingAction);
            Dialogue.DialogueActions.Unregister(ShellAction);
        }

        static bool Open()
        {
            if (RulersDay.Stage >= 3) return true;
            UIMessageEvent.Show("\"Come back on Ruler's Day! We open with the festival.\"", new Color(1f, 0.85f, 0.6f));
            return false;
        }

        static bool Pay()
        {
            var hero = Player.Hero.Current;
            if (hero == null || !hero.TryGetComponent(out Player.HeroInventory inv) || !inv.Bag.SpendGold(Fee + FeeTax))
            {
                UIMessageEvent.Warn("A go costs " + Economy.CityTax.FeeLabel(Fee, FeeTax, Economy.CityTax.AmusementTax) + ".");
                return false;
            }
            return true;
        }

        /// <summary>Archery: the prize for a number of hits in the time.</summary>
        public static int ArcheryPrize(int hits) => hits >= 14 ? 40 : hits >= 10 ? 20 : hits >= 6 ? 8 : 0;

        /// <summary>
        /// The result, said so you can't miss it (the user, 2026-11-06: "you can't tell whether you won"): a big line for
        /// the game's window, the crowd's sound (a cheer and coins, or a groan), and the prize paid.
        /// </summary>
        public static string Result(int gold, string what, string toWin)
        {
            if (gold > 0)
            {
                Audio.AudioDirector.Play(Audio.SfxKind.Victory, 0.8f);
                Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.8f);
                Prize(gold, what);
                return "<size=34><color=#FFD75A><b>YOU WIN!</b></color></size>\n" + what + "\n<b>Prize: " + (gold - Mathf.Max(1, gold / 10)) + " gold</b> (" + gold + " less the city's tenth)";
            }
            Audio.AudioDirector.Play(Audio.SfxKind.UiClose, 0.8f, 0.7f);
            Prize(0, what);
            return "<size=34><color=#E0796A><b>NO PRIZE</b></color></size>\n" + what + "\n" + toWin;
        }

        /// <summary>Pay a prize, less the city's tenth.</summary>
        public static void Prize(int gold, string what)
        {
            if (gold <= 0) { UIMessageEvent.Show(what + " No prize this time.", new Color(0.9f, 0.8f, 0.65f)); return; }
            int tax = Mathf.Max(1, gold / 10);
            GuildJobs.GiveGold(gold - tax);
            UIMessageEvent.Show(what + " Prize: " + gold + " gold, less " + tax + " for the city.", new Color(1f, 0.85f, 0.35f));
        }
    }
}
