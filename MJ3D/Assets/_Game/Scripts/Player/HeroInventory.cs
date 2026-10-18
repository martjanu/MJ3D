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

        /// <summary>Skill book: learn the skill, the book is used up.</summary>
        public bool ReadBook(int index)
        {
            var it = Bag[index];
            var skill = it != null ? it.Definition.teachesSkill : null;
            if (skill == null || !TryGetComponent(out Skills.SkillCaster caster)) return false;
            if (caster.Knows(skill)) { UIMessageEvent.Show("You already know " + skill.displayName + "."); return false; }
            if (!Bag.RemoveAt(index, 1)) return false;
            caster.Learn(skill);
            // straight onto the first free key, if there is one
            int free = -1;
            for (int s = 0; s < Skills.SkillCaster.SlotCount; s++) if (caster.GetSlot(s) == null) { free = s; break; }
            if (free >= 0 && caster.Assign(free, skill))
                UIMessageEvent.Show("You learned " + skill.displayName + "! It is on " + Core.KeyBindings.Label((Core.GameAction)((int)Core.GameAction.Skill1 + free)) + ".", new Color(0.75f, 0.85f, 1f));
            else
                UIMessageEvent.Show("You learned " + skill.displayName + "! Put it on Q/W/E/R in the spellbook (K) while in town.", new Color(0.75f, 0.85f, 1f));
            return true;
        }

        /// <summary>Scroll of Teleportation: back to town, only by a safe-zone campfire with no enemies near.</summary>
        public bool ReadTeleportScroll(int index)
        {
            var session = World.GameSession.Current;
            if (Dungeon.DungeonManager.Current == null || session == null) { UIMessageEvent.Show("The scroll only works in the dungeon."); return false; }
            bool safe = false;
            foreach (var z in FindObjectsByType<Dungeon.SafeZone>(FindObjectsSortMode.None)) if (z.HeroResting) safe = true;
            if (!safe) { UIMessageEvent.Warn("Read it by a safe-zone campfire, with no enemies near."); return false; }
            if (!Bag.RemoveAt(index, 1)) return false;
            UIMessageEvent.Show("The scroll crumbles to light...", new Color(0.75f, 0.85f, 1f));
            session.Travel(World.GameSession.TownScene, World.GameSession.ArriveFromDungeon);
            return true;
        }

        /// <summary>Gear and bag contents changed outside the usual calls (repairs).</summary>
        public void NotifyChanged() => OnContentsChanged();

        /// <summary>Every item the hero has: worn gear first, then the bag.</summary>
        public IEnumerable<ItemInstance> AllItems()
        {
            for (int i = 0; i < Equipment.SlotCount; i++) { var it = Gear[(WornSlot)i]; if (it != null) yield return it; }
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null) yield return Bag[i];
        }

        /// <summary>Remove <paramref name="count"/> of a definition across stacks. False (nothing removed) if there aren't enough.</summary>
        public bool RemoveItems(ItemDefinition def, int count)
        {
            if (Bag.CountOf(def) < count) return false;
            for (int i = 0; i < Bag.Capacity && count > 0; i++)
            {
                var it = Bag[i];
                if (it == null || it.Definition != def) continue;
                int n = Mathf.Min(count, it.Count);
                Bag.RemoveAt(i, n);
                count -= n;
            }
            return true;
        }

        /// <summary>An item's numbers changed (upgrade): if it is worn, re-apply its stat bonuses.</summary>
        public void RefreshWornBonuses(ItemInstance it)
        {
            for (int i = 0; i < Equipment.SlotCount; i++)
                if (ReferenceEquals(Gear[(WornSlot)i], it))
                {
                    hero.Stats.RemoveModifiersFrom(it);
                    hero.Stats.AddModifiers(it.AllBonuses(), it);
                }
            OnContentsChanged();
        }

        /// <summary>Replace bag, gold and worn gear with saved contents (loading / death reset).</summary>
        public void RestoreContents(int gold, List<KeyValuePair<int, ItemInstance>> bag, List<ItemInstance> worn, int capacity = 0)
        {
            if (capacity > Bag.Capacity) Bag.Grow(capacity - Bag.Capacity);
            overTime.Clear();
            warnedLow.Clear();
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it == null) continue;
                Gear.Remove(it);
                hero.Stats.RemoveModifiersFrom(it);
            }
            Bag.Clear();
            Bag.AddGold(gold);
            foreach (var kv in bag) if (!Bag.PlaceAt(kv.Key, kv.Value)) Bag.Add(kv.Value);
            foreach (var it in worn) EquipDirect(it);
            OnContentsChanged();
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
            else if (it.Definition.teachesSkill != null) ReadBook(index);
            else if (it.Definition.teleportsToTown) ReadTeleportScroll(index);
            else if (it.Definition.IsConsumable) Consume(index);
            else if (it.Definition.bagSlots > 0) UseBag(index);
            else if (it.Definition.revealsMap) UIMessageEvent.Show("Press Tab to study the map.");
        }

        /// <summary>Bags are consumed for permanent slots.</summary>
        public bool UseBag(int index)
        {
            var it = Bag[index];
            if (it == null || it.Definition.bagSlots <= 0) return false;
            if (Bag.Capacity >= Inventory.MaxCapacity) { UIMessageEvent.Warn("You can't carry any more bags."); return false; }
            Bag.RemoveAt(index, 1);
            int added = Bag.Grow(it.Definition.bagSlots);
            UIMessageEvent.Show("Your pack grows by " + added + " slots.", new Color(0.9f, 0.86f, 0.7f));
            OnContentsChanged();
            return true;
        }

        /// <summary>The light carried in the off-hand, if any.</summary>
        /// <summary>Drop the whole stack in a bag slot on the ground beside the hero (a sack you can loot back).</summary>
        public bool DropAt(int index)
        {
            var it = Bag[index];
            if (it == null) return false;
            if (it.Definition.category == ItemCategory.Quest) { UIMessageEvent.Warn("You can't drop " + it.Name + "."); return false; }
            it = Bag.TakeAt(index);
            if (it == null) return false;
            Interaction.DroppedPile.Drop(transform.position, transform.forward, it);
            UIMessageEvent.Show("Dropped " + it.Name + (it.Count > 1 ? " x" + it.Count : ""), new Color(0.85f, 0.8f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.8f);
            NotifyChanged();
            return true;
        }

        public ItemInstance CarriedLight => Gear != null && Gear[WornSlot.OffHand] != null && Gear[WornSlot.OffHand].Definition.IsLight ? Gear[WornSlot.OffHand] : null;

        /// <summary>Burn fuel on the carried light. Returns true when it just burnt out.</summary>
        public bool BurnLight(float amount)
        {
            var it = CarriedLight;
            if (it == null || !it.Definition.Breakable) return false;
            bool gone = it.Wear(amount);
            if (gone)
            {
                Gear.Remove(it);
                hero.Stats.RemoveModifiersFrom(it);
                warnedLow.Remove(it);
                UIMessageEvent.Warn("Your " + it.Definition.displayName + " burns out.");
                OnContentsChanged();
            }
            else if (it.Durability01 <= 0.2f && warnedLow.Add(it)) UIMessageEvent.Warn(it.Definition.displayName + " is almost spent");
            return gone;
        }

        /// <summary>Take the carried placeable light off (for setting it down). Null if none.</summary>
        public ItemInstance TakeCarriedLight()
        {
            var it = CarriedLight;
            if (it == null || !it.Definition.placeable) return null;
            Gear.Remove(it);
            hero.Stats.RemoveModifiersFrom(it);
            OnContentsChanged();
            return it;
        }

        public bool Consume(int index)
        {
            var it = Bag[index];
            if (it == null || !it.Definition.IsConsumable || !hero.IsAlive) return false;
            var d = it.Definition;
            bool useful = (d.restoreHealth > 0f && hero.Damageable.Health.Ratio < 1f) ||
                          (d.restoreMana > 0f && hero.Mana.Ratio < 1f) ||
                          (d.restoreStamina > 0f && hero.Stamina.Ratio < 1f) || d.overSeconds > 0f;
            var survival = GetComponent<Survival.HeroSurvival>();
            bool food = d.restoreHunger > 0f && survival != null;
            if (food && survival.Needs.Satiety < 0.995f) useful = true;
            if (!useful) { UIMessageEvent.Show(food ? "You're not hungry" : "Already full"); return false; }
            if (!Bag.RemoveAt(index, 1)) return false;
            if (food) survival.Eat(d.restoreHunger);
            Audio.AudioDirector.Play(food ? Audio.SfxKind.Eat : Audio.SfxKind.Pickup, 0.7f, food ? 1f : 0.8f);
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
