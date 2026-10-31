using Ashvale.Core;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Ruler's Day's side games (Day 1 on, the user's choice: timing mini-games, gold prizes only, a small taxed fee):
    /// the archery butts (<see cref="UI.ArcheryGameWindow"/>) and the arm-wrestling table (<see cref="UI.StrengthGameWindow"/>).
    /// The booth keepers' dialogue runs <see cref="ArcheryAction"/> / <see cref="StrengthAction"/>; the betting booth
    /// at the arena runs <see cref="BettingAction"/>. Prize money is paid less the city's tenth.
    /// </summary>
    public static class FestivalGames
    {
        public const string ArcheryAction = "vm_archery", StrengthAction = "vm_strength", BettingAction = "vm_betting";
        public const int Fee = 5, FeeTax = 2;

        public static void Register()
        {
            Dialogue.DialogueActions.Register(ArcheryAction, () => { if (Open() && Pay()) UI.ArcheryGameWindow.Show(); });
            Dialogue.DialogueActions.Register(StrengthAction, () => { if (Open() && Pay()) UI.StrengthGameWindow.Show(); });
            Dialogue.DialogueActions.Register(BettingAction, () => UI.BettingWindow.Show());
        }

        public static void Unregister()
        {
            Dialogue.DialogueActions.Unregister(ArcheryAction);
            Dialogue.DialogueActions.Unregister(StrengthAction);
            Dialogue.DialogueActions.Unregister(BettingAction);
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
