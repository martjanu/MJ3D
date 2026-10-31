using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Economy
{
    /// <summary>
    /// Vellmark's taxes (2026-10-31): every price in the city carries a named tax on top, and every sale pays one off the
    /// top, always written out ("30 g + 4 g Food Duty"; "12 g − 4 g Trade Levy"). Only while <see cref="Active"/> (the
    /// city is loaded); everywhere else prices are as before. Pure: unit-tested.
    /// </summary>
    public static class CityTax
    {
        /// <summary>Set by the city's manager while Vellmark is the scene.</summary>
        public static bool Active { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = false;

        public struct Tax
        {
            public string name;
            public float rate;
            public Tax(string name, float rate) { this.name = name; this.rate = rate; }
            public bool None => rate <= 0f;
        }

        public static readonly Tax FoodDuty = new Tax("Food Duty", 0.08f);
        public static readonly Tax PhysicDuty = new Tax("Physic Duty", 0.10f);
        public static readonly Tax ArmsLevy = new Tax("Arms Levy", 0.18f);
        public static readonly Tax BookExcise = new Tax("Book Excise", 0.25f);
        public static readonly Tax MarketToll = new Tax("Market Toll", 0.12f);
        public static readonly Tax WorksTax = new Tax("Works Tax", 0.10f);
        /// <summary>Off the top of everything you sell to a trader in the city.</summary>
        public static readonly Tax TradeLevy = new Tax("Trade Levy", 0.30f);

        /// <summary>The flat city taxes on fees (their amounts stay with the fees; these are only their names).</summary>
        public const string LodgingTax = "Lodging Tax", HarbourDues = "Harbour Dues", ArenaLevy = "Arena Levy", AmusementTax = "Amusement Tax", TrialLevy = "Trial Levy";

        /// <summary>The tax on buying this kind of thing.</summary>
        public static Tax OnBuy(ItemDefinition d)
        {
            if (d == null) return default;
            switch (d.category)
            {
                case ItemCategory.Consumable: return d.restoreHunger > 0f || d.restoreWater > 0f ? FoodDuty : PhysicDuty;
                case ItemCategory.Weapon: case ItemCategory.Armor: case ItemCategory.Accessory: return ArmsLevy;
                case ItemCategory.SkillBook: return BookExcise;
                case ItemCategory.Quest: return default;
                default: return MarketToll;
            }
        }

        /// <summary>Gold of tax on a price (rounded up: the city never rounds in your favour; 0 when the city isn't loaded).</summary>
        public static int Amount(int price, Tax t, bool active) => !active || t.None || price <= 0 ? 0 : Mathf.Max(1, Mathf.CeilToInt(price * t.rate));
        public static int Amount(int price, Tax t) => Amount(price, t, Active);

        /// <summary>"34 g (30 g + 4 g Food Duty)" — or "30 g" outside the city.</summary>
        public static string BuyLabel(int basePrice, Tax t)
        {
            int tax = Amount(basePrice, t);
            return tax <= 0 ? basePrice + " g" : (basePrice + tax) + " g (" + basePrice + " g + " + tax + " g " + t.name + ")";
        }

        /// <summary>"8 g (12 g − 4 g Trade Levy)" — or "12 g" outside the city.</summary>
        public static string SellLabel(int basePrice)
        {
            int tax = Mathf.Min(basePrice, Amount(basePrice, TradeLevy));
            return tax <= 0 ? basePrice + " g" : (basePrice - tax) + " g (" + basePrice + " g − " + tax + " g " + TradeLevy.name + " " + Mathf.RoundToInt(TradeLevy.rate * 100f) + "%)";
        }

        /// <summary>"15 g (10 g + 5 g Harbour Dues)": a fee with its flat city tax.</summary>
        public static string FeeLabel(int fee, int tax, string taxName) => tax <= 0 ? fee + " g" : (fee + tax) + " g (" + fee + " g + " + tax + " g " + taxName + ")";
    }
}
