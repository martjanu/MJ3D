using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// The hero's bag, gold and worn gear. Keeps gear bonuses applied as stat modifiers, slows the hero
    /// when over the weight limit, wears gear down and runs potions. Every action validates first and
    /// only then changes state, and reports failures through <see cref="UIMessageEvent"/>.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class HeroInventory : MonoBehaviour
    {
        public Inventory Bag { get; private set; }
        public Equipment Gear { get; private set; }
        public event System.Action Changed;

        Hero hero;
        HeroConfig cfg;
        readonly HashSet<ItemInstance> warnedLow = new HashSet<ItemInstance>();

        struct OverTime { public float hp, mana, stamina, secondsLeft; }
        readonly List<OverTime> overTime = new List<OverTime>();

        public float WeightLimit => hero.Stats.Get(Stat.CarryWeight);
        public float CarriedWeight
        {
            get
            {
                float w = Bag.TotalWeight;
                for (int i = 0; i < Equipment.SlotCount; i++) { var it = Gear[(WornSlot)i]; if (it != null) w += it.TotalWeight; }
                return w;
            }
        }
        public bool IsOverweight => CarriedWeight > WeightLimit;

        // ---------- basic attack numbers (weapon or fists) ----------
        public float WeaponDamage => Gear.Weapon != null ? Gear.Weapon.Damage : cfg.unarmedDamage;
        public float WeaponInterval => Gear.Weapon != null ? Gear.Weapon.Definition.attackInterval : cfg.unarmedInterval;
        public float WeaponRange => Gear.Weapon != null ? Gear.Weapon.Definition.range : cfg.unarmedRange;
        public DamageType WeaponDamageType => Gear.Weapon != null ? Gear.Weapon.Definition.damageType : DamageType.Physical;

        void Awake()
        {
            hero = GetComponent<Hero>();
            cfg = hero.Config;
            Bag = new Inventory(cfg.inventorySlots);
            Gear = new Equipment();
            Bag.Changed += OnContentsChanged;
            Gear.Changed += OnContentsChanged;
            hero.Stats.Changed += OnContentsChanged;   // Strength changes the weight limit
        }

        void OnDestroy() { if (hero != null && hero.Stats != null) hero.Stats.Changed -= OnContentsChanged; }

        void OnEnable() => hero.Damageable.Damaged += OnHeroDamaged;
        void OnDisable() => hero.Damageable.Damaged -= OnHeroDamaged;

        void Start()
        {
            Bag.AddGold(cfg.startingGold);
            if (cfg.startingItems == null) return;
            foreach (var s in cfg.startingItems)
            {
                if (s.item == null) continue;
                var inst = new ItemInstance(s.item, s.count);
                if (s.equipped && s.item.IsEquippable) EquipDirect(inst);
                else Bag.Add(inst);
            }
            // Gear bonuses can raise max HP/mana: start full.
            hero.RestoreAll();
        }

        void OnContentsChanged()
        {
            float limit = WeightLimit, w = CarriedWeight;
            hero.OverweightMultiplier = w <= limit ? 1f : Mathf.Max(cfg.minOverweightSpeed, 1f - (w - limit) / Mathf.Max(1f, limit));
            Changed?.Invoke();
        }

        void Update()
        {
            if (overTime.Count == 0) return;
            float dt = Time.deltaTime;
            for (int i = overTime.Count - 1; i >= 0; i--)
            {
                var o = overTime[i];
                float step = Mathf.Min(dt, o.secondsLeft);
                float k = step / o.secondsLeft;
                float hp = o.hp * k, mana = o.mana * k, st = o.stamina * k;
                if (hp > 0f) hero.Damageable.Health.Restore(hp);   // no floating number every frame
                if (mana > 0f) hero.Mana.Restore(mana);
                if (st > 0f) hero.Stamina.Restore(st);
                o.hp -= hp; o.mana -= mana; o.stamina -= st; o.secondsLeft -= step;
                if (o.secondsLeft <= 0.0001f || !hero.IsAlive) overTime.RemoveAt(i); else overTime[i] = o;
            }
        }

        // ---------- adding ----------

        /// <summary>Put an item into the bag. Returns how many were added (see <see cref="Inventory.Add"/>).</summary>
        public int Add(ItemInstance item)
        {
            var def = item.Definition;
            int added = Bag.Add(item);
            if (added > 0) EventBus.Publish(new ItemPickedUpEvent { itemId = def.id, count = added });
            if (added == 0) UIMessageEvent.Warn("Inventory full");
            return added;
        }

        // ---------- using and equipping ----------

        /// <summary>Left click on a bag slot: equip gear, drink potions.</summary>
        public void UseOrEquip(int index)
        {
            var it = Bag[index];
            if (it == null || !hero.IsAlive) return;
            if (it.Definition.IsEquippable) Equip(index);
            else if (it.Definition.IsConsumable) Consume(index);
        }

        public bool Consume(int index)
        {
            var it = Bag[index];
            if (it == null || !it.Definition.IsConsumable || !hero.IsAlive) return false;
            var d = it.Definition;
            bool useful = (d.restoreHealth > 0f && hero.Damageable.Health.Ratio < 1f) ||
                          (d.restoreMana > 0f && hero.Mana.Ratio < 1f) ||
                          (d.restoreStamina > 0f && hero.Stamina.Ratio < 1f) || d.overSeconds > 0f;
            if (!useful) { UIMessageEvent.Show("Already full"); return false; }
            if (!Bag.RemoveAt(index, 1)) return false;
            if (d.overSeconds > 0f)
                overTime.Add(new OverTime { hp = d.restoreHealth, mana = d.restoreMana, stamina = d.restoreStamina, secondsLeft = d.overSeconds });
            else
            {
                if (d.restoreHealth > 0f) hero.Damageable.Heal(d.restoreHealth);
                if (d.restoreMana > 0f) hero.Mana.Restore(d.restoreMana);
                if (d.restoreStamina > 0f) hero.Stamina.Restore(d.restoreStamina);
            }
            return true;
        }

        /// <summary>First unmet requirement, or null if the hero can wear it.</summary>
        public StatRequirement? MissingRequirement(ItemDefinition def)
        {
            if (def.requirements == null) return null;
            foreach (var r in def.requirements) if (!hero.Stats.Meets(r)) return r;
            return null;
        }

        public bool Equip(int index)
        {
            var it = Bag[index];
            if (it == null || !it.Definition.IsEquippable) return false;
            var miss = MissingRequirement(it.Definition);
            if (miss.HasValue) { UIMessageEvent.Warn($"Requires {miss.Value.minimum} {miss.Value.stat}"); return false; }
            // The item leaves its slot, so one displaced piece always fits; a second needs a free slot.
            if (Gear.DisplacedCount(it.Definition) > Bag.FreeSlots + 1) { UIMessageEvent.Warn("Inventory full"); return false; }

            Bag.TakeAt(index);
            EquipDirect(it, index);
            return true;
        }

        /// <summary>Wear without checks (starting kit, loading a save). Displaced gear goes to the bag.</summary>
        void EquipDirect(ItemInstance it, int preferredIndex = -1)
        {
            Gear.Equip(it, out var a, out var b);
            hero.Stats.AddModifiers(it.AllBonuses(), it);
            ReturnToBag(a, preferredIndex);
            ReturnToBag(b, -1);
        }

        void ReturnToBag(ItemInstance it, int preferredIndex)
        {
            if (it == null) return;
            hero.Stats.RemoveModifiersFrom(it);
            if (preferredIndex < 0 || !Bag.PlaceAt(preferredIndex, it)) Bag.Add(it);
        }

        public bool Unequip(WornSlot slot)
        {
            var it = Gear[slot];
            if (it == null) return false;
            if (Bag.FreeSlots == 0) { UIMessageEvent.Warn("Inventory full"); return false; }
            Gear.Unequip(slot);
            ReturnToBag(it, -1);
            return true;
        }

        // ---------- wear ----------

        /// <summary>Called by the basic attack when it lands.</summary>
        public void OnWeaponHit() { if (Gear.Weapon != null) Wear(Gear.Weapon, cfg.weaponWearPerHit); }

        void OnHeroDamaged(DamageResult r, DamageInfo info)
        {
            if (r.immune || r.final <= 0f || cfg.armorWearPerHit <= 0f) return;
            // One random worn armor piece absorbs the wear.
            int count = 0;
            ItemInstance pick = null;
            for (int i = (int)WornSlot.OffHand; i <= (int)WornSlot.Boots; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it == null || !it.Definition.Breakable || it.Armor <= 0f) continue;
                count++;
                if (Random.Range(0, count) == 0) pick = it;   // reservoir pick, no allocation
            }
            if (pick != null) Wear(pick, cfg.armorWearPerHit);
        }

        void Wear(ItemInstance it, float amount)
        {
            if (!it.Definition.Breakable) return;
            bool broke = it.Wear(amount);
            if (broke)
            {
                Gear.Remove(it);
                hero.Stats.RemoveModifiersFrom(it);
                warnedLow.Remove(it);
                UIMessageEvent.Warn($"Your {it.Definition.displayName} broke!");
            }
            else if (it.Durability01 <= 0.2f && warnedLow.Add(it))
                UIMessageEvent.Warn($"{it.Definition.displayName} is almost broken");
            Changed?.Invoke();
        }
    }
}
