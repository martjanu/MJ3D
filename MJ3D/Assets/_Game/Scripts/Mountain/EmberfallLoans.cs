using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Bram Coldwater lends from the village's chest (Chapter VIII; the user, 2026-11-17: "an NPC who lends money, up to
    /// 250, chosen 50 at a time; borrow 50 and you give him back 60, at most 300; nobody crafts anything while you don't
    /// pay your debts"; asked: Bram; paid back 60 at a time; every Emberfall crafter refuses). The debt is counted in
    /// loans of <see cref="Loan"/> g, each owed back as <see cref="Repay"/> g; it is a number flag
    /// (<see cref="DebtKey"/>), so it saves, and a death that turns the chapter back turns the debt back with it.
    /// </summary>
    public static class EmberfallLoans
    {
        public const string Service = "c8_lender";
        public const string DebtKey = "ch8_debt_loans";
        public const int Loan = 50, Repay = 60, MaxLoans = 5;

        static GameSession S => GameSession.Current;

        /// <summary>How many loans he owes for (0..<see cref="MaxLoans"/>).</summary>
        public static int Loans => S != null ? Mathf.Clamp(S.Flags.Number(DebtKey, 0), 0, MaxLoans) : 0;
        public static int Owed => Owes(Loans);
        public static bool InDebt => Loans > 0;

        /// <summary>What <paramref name="loans"/> loans cost to pay back.</summary>
        public static int Owes(int loans) => Mathf.Max(0, loans) * Repay;
        /// <summary>How many more loans he can take on top of <paramref name="loans"/>.</summary>
        public static int CanBorrow(int loans) => Mathf.Clamp(MaxLoans - loans, 0, MaxLoans);

        /// <summary>Take <paramref name="count"/> loans: the gold into his purse, the debt on the village's slate.</summary>
        public static bool Borrow(Hero hero, int count)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || S == null || count < 1 || count > CanBorrow(Loans)) return false;
            S.Flags.SetNumber(DebtKey, Loans + count);
            inv.Bag.AddGold(count * Loan, false);
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.8f, 0.9f);
            Core.UIMessageEvent.Show("Bram counts out " + count * Loan + " g from the village's chest. \"" + Owes(count) + " back, mind. Until then nobody here makes you so much as a peg.\"", new Color(1f, 0.85f, 0.45f));
            return true;
        }

        /// <summary>Pay back <paramref name="count"/> loans (60 g each).</summary>
        public static bool PayBack(Hero hero, int count)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || S == null || count < 1 || count > Loans) return false;
            int cost = Owes(count);
            if (inv.Bag.Gold < cost) { Core.UIMessageEvent.Warn("You need " + cost + " g."); return false; }
            inv.Bag.SpendGold(cost);
            S.Flags.SetNumber(DebtKey, Loans - count);
            inv.NotifyChanged();
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.8f, 1.1f);
            Core.UIMessageEvent.Show(InDebt ? "Bram takes " + cost + " g and scratches a line off the slate. " + Owed + " g still owing."
                                            : "Bram takes the last of it and wipes the slate clean. \"Square. Good.\"", new Color(1f, 0.85f, 0.45f));
            return true;
        }

        /// <summary>
        /// Short of gold in the Greyspine (the user, 2026-11-18: "if you can't afford something, a message always says you
        /// can borrow"): the line added to every "not enough gold", while Bram would still lend. Empty elsewhere.
        /// </summary>
        public static string Hint()
        {
            bool here = GreyspineManager.Current != null || (Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsMine);
            if (!here || CanBorrow(Loans) <= 0) return "";
            return " Bram Coldwater lends from the village's chest, " + Loan + " g at a time: ask him.";
        }
        public static string WithHint(string message) => message + Hint();

        /// <summary>What a crafter says while he owes the village.</summary>
        public const string Refusal = "\"You owe Bram " + "{0}" + " g. Nobody here makes you anything till that's paid.\"";
    }
}
