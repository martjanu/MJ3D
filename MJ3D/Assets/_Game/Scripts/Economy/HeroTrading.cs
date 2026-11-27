using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Economy
{
    /// <summary>
    /// Buying, selling, repairing and upgrading for the hero. Every operation validates first (gold,
    /// bag space, materials, what the shop buys) and only then changes anything.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroTrading : MonoBehaviour
    {
        [SerializeField] EconomyConfig config;

        Hero hero;
        HeroInventory inventory;

        public EconomyConfig Config => config;
        public HeroInventory Inventory => inventory;

        void Awake()
        {
            hero = GetComponent<Hero>();
            inventory = GetComponent<HeroInventory>();
        }

        /// <summary>Luck price multiplier for buying, repairs, upgrades and fees (selling divides by it).</summary>
        public float PriceFactor => Pricing.LuckFactor(config, hero.Stats.Get(Stat.Luck), hero.Config.startingAttribute);

        /// <summary>What you pay: the trader's price plus, in Vellmark, the city's tax on it (<see cref="CityTax"/>).</summary>
        public int BuyPrice(ItemInstance it) { int b = BuyBase(it); return b + CityTax.Amount(b, CityTax.OnBuy(it.Definition)); }
        /// <summary>What you get: the trader's price less, in Vellmark, the Trade Levy.</summary>
        public int SellPrice(ItemInstance it) { int b = SellBase(it); return b - Mathf.Min(b, CityTax.Amount(b, CityTax.TradeLevy)); }
        public int RepairCost(ItemInstance it) { int b = RepairBase(it); return b + CityTax.Amount(b, CityTax.WorksTax); }
        /// <summary>The trader's own prices, before any tax.</summary>
        public int BuyBase(ItemInstance it) => Pricing.BuyPrice(config, it, PriceFactor * ShopMarkup);
        /// <summary>The open shop's <see cref="ShopDefinition.buyMarkup"/> (1 when none is open): set by the shop window.</summary>
        public static float ShopMarkup { get; set; } = 1f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ShopMarkup = 1f; }
        public int SellBase(ItemInstance it) => Pricing.SellPrice(config, it, PriceFactor);
        public int RepairBase(ItemInstance it) => Pricing.RepairCost(config, it, PriceFactor);
        /// <summary>"Buy for 34 g (30 g + 4 g Food Duty)" — the tax always written out in the city.</summary>
        public string BuyLabel(ItemInstance it) => CityTax.BuyLabel(BuyBase(it), CityTax.OnBuy(it.Definition));
        public string SellLabel(ItemInstance it) => CityTax.SellLabel(SellBase(it));

        // ---------------- buy / sell ----------------

        /// <summary>The rarer things on a trader's shelf are always gone before you get there (beyond your Luck): drop them.</summary>
        public static void SnappedUp(ShopState shop)
        {
            if (shop == null) return;
            shop.Items.RemoveAll(Luck.BeyondReach);
        }

        /// <summary>A fee or price that isn't an item's (an inn room, a meal, the guild's deposit, a bribe...), after Luck.</summary>
        public int Fee(int amount) => amount <= 0 ? amount : Mathf.Max(1, Mathf.RoundToInt(amount * PriceFactor));

        /// <summary><see cref="Fee"/> for the current hero (the plain amount when there's no hero or trading on it).</summary>
        public static int FeeFor(int amount)
        {
            var h = Hero.Current;
            var t = h != null ? h.GetComponent<HeroTrading>() : null;
            return t != null && t.config != null ? t.Fee(amount) : amount;
        }

        /// <summary>Buy one unit of the stock entry at <paramref name="index"/>.</summary>
        public bool Buy(ShopState shop, int index)
        {
            if (shop == null || index < 0 || index >= shop.Items.Count) return false;
            var s = shop.Items[index];
            int price = BuyPrice(s);
            var unit = s.Count > 1 ? new ItemInstance(s.Definition, 1, s.Rarity, null, s.Durability, s.Upgrade) : s;
            if (inventory.Bag.Gold < price) { UIMessageEvent.Warn(Mountain.EmberfallLoans.WithHint("Not enough gold.")); return false; }
            if (!inventory.Bag.CanAddAll(unit)) { UIMessageEvent.Warn("Inventory full"); return false; }
            inventory.Bag.SpendGold(price);
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.9f);
            if (s.Count > 1) s.Count--; else shop.Items.RemoveAt(index);
            inventory.Add(unit);
            return true;
        }

        /// <summary>Sell one unit from bag slot <paramref name="bagIndex"/> to <paramref name="def"/>'s shop.</summary>
        public bool Sell(ShopDefinition def, ShopState shop, int bagIndex)
        {
            var it = inventory.Bag[bagIndex];
            if (it == null) return false;
            if (!def.Buys(it.Definition)) { UIMessageEvent.Warn(def.keeper + " doesn't buy that."); return false; }
            int price = SellPrice(it);
            ItemInstance unit;
            if (it.Count > 1)
            {
                unit = new ItemInstance(it.Definition, 1, it.Rarity, new System.Collections.Generic.List<StatBonus>(it.Affixes), it.Durability, it.Upgrade);
                inventory.Bag.RemoveAt(bagIndex, 1);
            }
            else unit = inventory.Bag.TakeAt(bagIndex);
            inventory.Bag.AddGold(price);
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.9f, 1.1f);
            // too rare for your luck: someone snaps it up off the shelf before you could buy it back
            if (!Luck.BeyondReach(unit)) shop.Receive(unit, config.maxShopStock);
            return true;
        }

        // ---------------- blacksmith ----------------

        public bool Repair(ItemInstance it)
        {
            int cost = RepairCost(it);
            if (cost <= 0) return false;
            if (!inventory.Bag.SpendGold(cost)) { UIMessageEvent.Warn(Mountain.EmberfallLoans.WithHint("Not enough gold.")); return false; }
            it.Repair();
            inventory.NotifyChanged();
            return true;
        }

        /// <summary>Repair every damaged item (worn and in the bag) that the gold covers, cheapest first order of slots.</summary>
        public int RepairAllCost()
        {
            int total = 0;
            foreach (var it in inventory.AllItems()) total += RepairCost(it);
            return total;
        }

        public bool RepairAll()
        {
            int total = RepairAllCost();
            if (total <= 0) { UIMessageEvent.Show("Nothing needs repairing."); return false; }
            if (inventory.Bag.Gold < total) { UIMessageEvent.Warn(Mountain.EmberfallLoans.WithHint("Not enough gold to repair everything.")); return false; }
            inventory.Bag.SpendGold(total);
            foreach (var it in inventory.AllItems()) if (RepairCost(it) > 0) it.Repair();
            inventory.NotifyChanged();
            return true;
        }

        /// <summary>Why the next upgrade isn't possible (null = it is).</summary>
        public string UpgradeBlocked(ItemInstance it, out UpgradeTier tier, out int gold)
        {
            if (!Pricing.NextUpgrade(config, it, out tier, out gold, PriceFactor))
                return Pricing.CanUpgrade(it) ? "Already at the highest upgrade." : "This can't be upgraded.";
            gold += CityTax.Amount(gold, CityTax.WorksTax);   // the city's cut of the smith's work
            if (inventory.Bag.Gold < gold) return Mountain.EmberfallLoans.WithHint("Not enough gold.");
            if (tier.materials != null)
                foreach (var m in tier.materials)
                    if (m.item != null && inventory.CountOf(m.item) < m.count) return "Needs " + m.count + " " + m.item.displayName + ".";
            return null;
        }

        public bool UpgradeItem(ItemInstance it)
        {
            string why = UpgradeBlocked(it, out var tier, out int gold);
            if (why != null) { UIMessageEvent.Warn(why); return false; }
            inventory.Bag.SpendGold(gold);
            if (tier.materials != null)
                foreach (var m in tier.materials) if (m.item != null) inventory.RemoveItems(m.item, m.count);
            it.AddUpgrade();
            inventory.RefreshWornBonuses(it);
            UIMessageEvent.Show(it.Name + "!");
            return true;
        }
    }
}
