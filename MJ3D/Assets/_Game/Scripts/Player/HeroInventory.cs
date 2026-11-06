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
    public partial class HeroInventory : MonoBehaviour
    {
        public Inventory Bag { get; private set; }
        /// <summary>The hero carrying this inventory.</summary>
        public Hero Owner => hero;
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
                for (int b = 0; b < BagSlotCount; b++) if (bags[b] != null) w += bags[b].TotalWeight;
                for (int i = 0; i < Equipment.SlotCount; i++) { var it = Gear[(WornSlot)i]; if (it != null) w += it.TotalWeight; }
                for (int q = 0; q < QuickSlotCount; q++) if (quickStacks[q] != null) w += quickStacks[q].TotalWeight;
                return w;
            }
        }
        public bool IsOverweight => CarriedWeight > WeightLimit;

        // ---------- basic attack numbers (weapon or fists) ----------
        public float WeaponDamage => Gear.Weapon != null ? Gear.Weapon.Damage : cfg.unarmedDamage;
        public float WeaponInterval => Gear.Weapon != null ? Gear.Weapon.Definition.attackInterval : cfg.unarmedInterval;
        public float WeaponRange => Gear.Weapon != null ? Gear.Weapon.Definition.range : cfg.unarmedRange;
        public DamageType WeaponDamageType => Gear.Weapon != null ? Gear.Weapon.Definition.damageType : DamageType.Physical;
        /// <summary>Role of the equipped weapon (Any when unarmed).</summary>
        public GearRole WeaponRole => Gear.Weapon != null ? Gear.Weapon.Definition.role : GearRole.Any;
        /// <summary>Attribute that scales the equipped weapon's damage.</summary>
        public Stat WeaponStat => Gear.Weapon == null ? Stat.Strength : Gear.Weapon.Definition.bestAttribute ? BestAttribute() : Gear.Weapon.Definition.RoleStat;

        /// <summary>The highest of the hero's three role attributes (a weapon that answers to whoever holds it).</summary>
        Stat BestAttribute()
        {
            var st = TryGetComponent(out Hero h) ? h.Stats : null;
            if (st == null) return Stat.Strength;
            float s = st.Get(Stat.Strength), d = st.Get(Stat.Dexterity), i = st.Get(Stat.Intelligence);
            return i > s && i > d ? Stat.Intelligence : d > s ? Stat.Dexterity : Stat.Strength;
        }

        // ---------- bags (two bag slots; each worn bag adds its own section of slots) ----------
        public const int BagSlotCount = 2;
        readonly ItemInstance[] bags = new ItemInstance[BagSlotCount];
        /// <summary>The bag worn in bag slot <paramref name="b"/> (null = empty).</summary>
        public ItemInstance WornBag(int b) => b >= 0 && b < BagSlotCount ? bags[b] : null;
        /// <summary>Slots the hero has without any bag.</summary>
        public int BaseSlots => cfg.inventorySlots;
        /// <summary>First inventory slot index of bag <paramref name="b"/>'s section.</summary>
        public int SectionStart(int b)
        {
            int s = BaseSlots;
            for (int j = 0; j < b; j++) if (bags[j] != null) s += bags[j].Definition.bagSlots;
            return s;
        }
        public int SectionSize(int b) => bags[b] != null ? bags[b].Definition.bagSlots : 0;
        /// <summary>Which bag an inventory slot belongs to (-1 = the hero's own pack).</summary>
        public int SectionOf(int slot)
        {
            for (int b = 0; b < BagSlotCount; b++)
            {
                int st = SectionStart(b), n = SectionSize(b);
                if (n > 0 && slot >= st && slot < st + n) return b;
            }
            return -1;
        }
        List<ItemInstance> loadOverflow;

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
            Bag.AddGold(cfg.startingGold, false);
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
            Bag.PreferFrom = BaseSlots;
            float limit = WeightLimit, w = CarriedWeight;
            hero.OverweightMultiplier = w <= limit ? 1f : Mathf.Max(cfg.minOverweightSpeed, 1f - (w - limit) / Mathf.Max(1f, limit));
            Changed?.Invoke();
        }

        void Update()
        {
            if (UI.HandsOverride.Current == null)   // in the Pit keys 1 / 2 are the pockets (PitHandsHud)
                for (int q = 0; q < QuickSlotCount; q++) if (GameInput.QuickUsePressed(q)) UseQuick(q);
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

        /// <summary>Gear and bag contents changed outside the usual calls (repairs).</summary>
        public void NotifyChanged() => OnContentsChanged();

        /// <summary>Remove every item matching from the bag (and its bag sections) and the worn slots. Returns how many stacks went.</summary>
        public int RemoveWhere(System.Func<ItemDefinition, bool> match)
        {
            int n = 0;
            for (int i = 0; i < Bag.Capacity; i++)
            {
                var it = Bag[i];
                if (it != null && match(it.Definition)) { Bag.TakeAt(i); n++; }
            }
            if (Gear != null)
                for (int i = 0; i < Equipment.SlotCount; i++)
                {
                    var it = Gear[(WornSlot)i];
                    if (it == null || !match(it.Definition)) continue;
                    Gear.Remove(it);
                    hero.Stats.RemoveModifiersFrom(it);
                    n++;
                }
            if (n > 0) OnContentsChanged();
            return n;
        }

        /// <summary>
        /// Drag and drop in the bag: same stackable item → merge as much as fits; otherwise the two slots swap
        /// (an empty target is just a move). Refused if a magic bag section can't hold gear.
        /// </summary>
        public bool MoveSlot(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= Bag.Capacity || to >= Bag.Capacity) return false;
            var a = Bag[from]; var b = Bag[to];
            if (a == null) return false;
            if (b != null && b.CanStackWith(a) && b.Count < b.Definition.maxStack)
            {
                int move = Mathf.Min(a.Count, b.Definition.maxStack - b.Count);
                b.Count += move;
                if (move >= a.Count) Bag.TakeAt(from); else a.Count -= move;
                OnContentsChanged();
                return true;
            }
            if (!Bag.Swap(from, to)) { UIMessageEvent.Warn("That bag can't hold weapons or armour."); return false; }
            return true;
        }

        /// <summary>Every item the hero has: worn gear first, then the bag.</summary>
        public IEnumerable<ItemInstance> AllItems()
        {
            for (int i = 0; i < Equipment.SlotCount; i++) { var it = Gear[(WornSlot)i]; if (it != null) yield return it; }
            for (int b = 0; b < BagSlotCount; b++) if (bags[b] != null) yield return bags[b];
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null) yield return Bag[i];
            for (int q = 0; q < QuickSlotCount; q++) if (quickStacks[q] != null) yield return quickStacks[q];
        }

        /// <summary>Remove <paramref name="count"/> of a definition across stacks. False (nothing removed) if there aren't enough.</summary>
        public bool RemoveItems(ItemDefinition def, int count)
        {
            if (CountOf(def) < count) return false;
            for (int i = 0; i < Bag.Capacity && count > 0; i++)
            {
                var it = Bag[i];
                if (it == null || it.Definition != def) continue;
                int n = Mathf.Min(count, it.Count);
                Bag.RemoveAt(i, n);
                count -= n;
            }
            for (int q = 0; q < QuickSlotCount && count > 0; q++)
            {
                var st = quickStacks[q];
                if (st == null || st.Definition != def) continue;
                int n = Mathf.Min(count, st.Count);
                st.Count -= n; count -= n;
                if (st.Count <= 0) quickStacks[q] = null;
            }
            OnContentsChanged();
            return true;
        }

        /// <summary>How many items whose id matches a pattern ("item_fish_*_raw") the hero carries (bags and quick slots).</summary>
        public int CountMatching(string pattern)
        {
            int n = 0;
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && ItemDefinition.IdMatches(pattern, Bag[i].Definition.id)) n += Bag[i].Count;
            for (int q = 0; q < QuickSlotCount; q++) if (quickStacks[q] != null && ItemDefinition.IdMatches(pattern, quickStacks[q].Definition.id)) n += quickStacks[q].Count;
            return n;
        }

        /// <summary>Remove <paramref name="count"/> items whose id matches a pattern ("item_fish_*_raw"), any kinds mixed.
        /// False (nothing removed) if there aren't enough.</summary>
        public bool RemoveMatching(string pattern, int count)
        {
            if (CountMatching(pattern) < count) return false;
            for (int i = 0; i < Bag.Capacity && count > 0; i++)
            {
                var it = Bag[i];
                if (it == null || !ItemDefinition.IdMatches(pattern, it.Definition.id)) continue;
                int n = Mathf.Min(count, it.Count);
                Bag.RemoveAt(i, n);
                count -= n;
            }
            for (int q = 0; q < QuickSlotCount && count > 0; q++)
            {
                var st = quickStacks[q];
                if (st == null || !ItemDefinition.IdMatches(pattern, st.Definition.id)) continue;
                int n = Mathf.Min(count, st.Count);
                st.Count -= n; count -= n;
                if (st.Count <= 0) quickStacks[q] = null;
            }
            OnContentsChanged();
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
        public void RestoreContents(int gold, List<KeyValuePair<int, ItemInstance>> bag, List<ItemInstance> worn, int capacity = 0, List<KeyValuePair<int, ItemInstance>> wornBags = null)
        {
            // back to the bare pack, then wear the saved bags so their sections exist before items are placed
            for (int b = BagSlotCount - 1; b >= 0; b--)
            {
                if (bags[b] == null) continue;
                Bag.RemoveSlots(SectionStart(b), SectionSize(b));
                hero.Stats.RemoveModifiersFrom(bags[b]);
                bags[b] = null;
            }
            if (Bag.Capacity > BaseSlots) Bag.RemoveSlots(BaseSlots, Bag.Capacity - BaseSlots);
            else if (Bag.Capacity < BaseSlots) Bag.Grow(BaseSlots - Bag.Capacity);
            if (wornBags != null)
                foreach (var kv in wornBags)
                    if (kv.Value != null && kv.Value.Definition.IsBag && kv.Key >= 0 && kv.Key < BagSlotCount && bags[kv.Key] == null) WearBag(kv.Key, kv.Value);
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
            Bag.AddGold(gold, false);
            var overflow = new List<ItemInstance>();
            foreach (var kv in bag)
            {
                if (Bag.PlaceAt(kv.Key, kv.Value)) continue;
                int want = kv.Value.Count;
                if (Bag.Add(kv.Value) < want) overflow.Add(kv.Value);
            }
            foreach (var it in worn) EquipDirect(it);
            OnContentsChanged();
            if (overflow.Count > 0) { loadOverflow = overflow; StartCoroutine(DropOverflowSoon()); }
        }

        /// <summary>An old save had more slots than the new 12-slot pack: the rest waits in a sack beside the hero.</summary>
        System.Collections.IEnumerator DropOverflowSoon()
        {
            // a load travels to the saved scene: drop the sack there, once the hero stands in it (not after a fixed
            // delay — a slow load left it in the scene being unloaded and the items were gone)
            yield return null;
            for (float waited = 0f; waited < 60f; waited += Time.unscaledDeltaTime)
            {
                var s = World.GameSession.Current;
                if ((s == null || !s.IsTraveling) && !UI.LoadingScreen.IsShowing) break;
                yield return null;
            }
            yield return new WaitForSeconds(0.5f);
            if (loadOverflow == null) yield break;
            Interaction.DroppedPile.DropMany(transform.position, "Your old pack", loadOverflow);
            UIMessageEvent.Warn("Your pack is smaller now: " + loadOverflow.Count + " item" + (loadOverflow.Count == 1 ? "" : "s") + " wait in a sack beside you. Buy a bag at the shops.");
            loadOverflow = null;
        }

        // ---------- adding ----------

        /// <summary>Put an item into the bag. Returns how many were added (see <see cref="Inventory.Add"/>).</summary>
        public int Add(ItemInstance item)
        {
            var def = item.Definition;
            int start = item.Count;
            int toQuick = TopUpQuick(item);
            int added = toQuick + (item.Count > 0 ? Bag.Add(item) : 0);
            if (toQuick > 0) OnContentsChanged();
            if (added > start) added = start;
            if (added > 0) EventBus.Publish(new ItemPickedUpEvent { itemId = def.id, count = added });
            if (added == 0) UIMessageEvent.Warn("Inventory full");
            return added;
        }

        // ---------- using and equipping ----------

        /// <summary>Left click on a bag slot: equip gear, drink potions.</summary>
        public void UseOrEquip(int index)
        {
            var it = Bag[index];
            if (it == null || !hero.IsAlive || RefuseLocked()) return;
            if (it.Definition.IsBag) EquipBag(index);
            else if (it.Definition.IsEquippable) Equip(index);
            else if (it.Definition.teachesSkill != null) ReadBook(index);
            else if (it.Definition.teleportsToTown) ReadTeleportScroll(index);
            else if (it.Definition.IsConsumable) Consume(index);
            else if (it.Definition.revealsMap) UIMessageEvent.Show("Press Tab to study the map.");
            else ItemUse.TryUse(this, index, it.Definition);   // maps, tent kit, keys, whistle, chart: their features register these
        }

        /// <summary>The hold's chest key (Chapter IV): click it in the bag beside a locked chest; right-click drops it.</summary>
        public const string ShipsKeyId = "item_ships_key";

        /// <summary>Wear a bag from the inventory in the first free bag slot.</summary>
        public bool EquipBag(int index)
        {
            var it = Bag[index];
            if (it == null || !it.Definition.IsBag) return false;
            if (GearLocked()) return false;
            var stuck = Gear.StuckFor(it.Definition);
            if (stuck != null) { UIMessageEvent.Warn("You can't take off the " + stuck.Definition.displayName.ToLowerInvariant() + "."); return false; }
            var miss = MissingRequirement(it.Definition);
            if (miss.HasValue) { UIMessageEvent.Warn($"Requires {miss.Value.minimum} {miss.Value.stat}"); return false; }
            int b = bags[0] == null ? 0 : bags[1] == null ? 1 : -1;
            if (b < 0) { UIMessageEvent.Warn("Both bag slots are full. Take a bag off first."); return false; }
            Bag.TakeAt(index);
            WearBag(b, it);
            UIMessageEvent.Show("You put on the " + it.Name + ": +" + it.Definition.bagSlots + " slots.", new Color(0.9f, 0.86f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.9f);
            return true;
        }

        /// <summary>Put a new bag straight on in a free bag slot (a gift: Maren's pack). False when both are taken.</summary>
        public bool WearBagNow(ItemDefinition d)
        {
            if (d == null || !d.IsBag) return false;
            int b = bags[0] == null ? 0 : bags[1] == null ? 1 : -1;
            if (b < 0) return false;
            WearBag(b, new ItemInstance(d, 1));
            return true;
        }

        void WearBag(int b, ItemInstance it)
        {
            bags[b] = it;
            var d = it.Definition;
            Bag.InsertSlots(SectionStart(b), d.bagSlots, d.bagWeightFactor, d.bagNoGear);
            hero.Stats.AddModifiers(it.AllBonuses(), it);
            OnContentsChanged();
        }

        /// <summary>Take a bag off into the pack. Only an empty bag can be taken off.</summary>
        public bool UnequipBag(int b)
        {
            var it = WornBag(b);
            if (it == null) return false;
            if (GearLocked()) return false;
            int st = SectionStart(b), n = SectionSize(b);
            for (int i = st; i < st + n; i++) if (Bag[i] != null) { UIMessageEvent.Warn("Empty the " + it.Definition.displayName + " first, or right-click it to drop it with everything inside."); return false; }
            int freeOutside = 0;
            for (int i = 0; i < Bag.Capacity; i++) if ((i < st || i >= st + n) && Bag[i] == null) freeOutside++;
            if (freeOutside == 0) { UIMessageEvent.Warn("Inventory full"); return false; }
            Bag.RemoveSlots(st, n);
            bags[b] = null;
            hero.Stats.RemoveModifiersFrom(it);
            Bag.Add(it);
            OnContentsChanged();
            return true;
        }

        /// <summary>Drop a worn bag on the ground together with everything inside it.</summary>
        public bool DropBag(int b)
        {
            var it = WornBag(b);
            if (it == null) return false;
            if (GearLocked()) return false;
            foreach (var c in BagContents(b)) if (c.Definition.IsBoundQuestItem) { UIMessageEvent.Warn("Take the quest items out of the bag first."); return false; }
            var contents = Bag.RemoveSlots(SectionStart(b), SectionSize(b));
            bags[b] = null;
            hero.Stats.RemoveModifiersFrom(it);
            Interaction.DroppedPile.DropBag(transform.position, transform.forward, it, contents);
            UIMessageEvent.Show("Dropped the " + it.Name + (contents.Count > 0 ? " with " + contents.Count + " item" + (contents.Count == 1 ? "" : "s") + " inside" : ""), new Color(0.85f, 0.8f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.7f);
            OnContentsChanged();
            return true;
        }

        /// <summary>Ctrl+click: move an item to the next section (pack → bag 1 → bag 2 → pack) that has room for it.</summary>
        public bool MoveToNextSection(int index)
        {
            var it = Bag[index];
            if (it == null) return false;
            int sec = SectionOf(index);
            for (int step = 1; step <= BagSlotCount + 1; step++)
            {
                int target = (sec + 1 + step) % (BagSlotCount + 1) - 1;   // -1 = pack, 0/1 = bags
                if (target == sec || (target >= 0 && bags[target] == null)) continue;
                int st = target < 0 ? 0 : SectionStart(target), n = target < 0 ? BaseSlots : SectionSize(target);
                for (int i = st; i < st + n; i++)
                    if (Bag[i] == null && Bag.Accepts(i, it)) { Bag.Swap(index, i); OnContentsChanged(); return true; }
            }
            UIMessageEvent.Show(Inventory.IsGear(it.Definition) ? "No room for it in another section (magic bags refuse weapons and armour)." : "No room in another section.");
            return false;
        }

        public IEnumerable<ItemInstance> BagContents(int b)
        {
            int st = SectionStart(b), n = SectionSize(b);
            for (int i = st; i < st + n; i++) if (Bag[i] != null) yield return Bag[i];
        }

        /// <summary>The light carried in the off-hand, if any.</summary>
        /// <summary>Drop the whole stack in a bag slot on the ground beside the hero (a sack you can loot back).</summary>
        public const string PlankItemId = "item_ship_plank";

        public bool DropAt(int index)
        {
            var it = Bag[index];
            if (it == null) return false;
            if (it.Definition.IsBoundQuestItem) { UIMessageEvent.Warn("You can't drop " + it.Name + "."); return false; }
            if (it.Definition.id == Desert.CampTent.KitItemId)
            {
                // the camp kit is never thrown away: right-click pitches it where you stand (if you may camp here)
                if (Desert.CampTent.Pitch(hero)) { Bag.TakeAt(index); OnContentsChanged(); return true; }
                return false;
            }
            if (it.Definition.id == Ghost.HolyBomb.ItemId)
            {
                // a holy bomb is set down as a mine, one at a time, where you stand
                if (!Ghost.HolyBomb.Place(it.Definition, transform.position + transform.forward * 0.6f)) { UIMessageEvent.Warn("No floor to set it on here."); return false; }
                Bag.RemoveAt(index, 1); OnContentsChanged();
                UIMessageEvent.Show("You set the holy bomb down, wick up, and step back.", new Color(0.85f, 1f, 0.95f));
                Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.5f, 0.7f);
                return true;
            }
            // the galleon's planks don't go down in the hold: lost in the dark there (the user, 2026-11-01)
            if (it.Definition.id == PlankItemId && Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsHold)
            { UIMessageEvent.Warn("Not down here — a plank set down in this dark is a plank you'll never find again. Carry them up to the deck."); return false; }
            it = Bag.TakeAt(index);
            if (it == null) return false;
            Interaction.DroppedPile.Drop(transform.position, transform.forward, it);
            UIMessageEvent.Show("Dropped " + it.Name + (it.Count > 1 ? " x" + it.Count : ""), new Color(0.85f, 0.8f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.8f);
            NotifyChanged();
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
            if (GearLocked()) return false;
            var stuck = Gear.StuckFor(it.Definition);
            if (stuck != null) { UIMessageEvent.Warn("You can't take off the " + stuck.Definition.displayName.ToLowerInvariant() + "."); return false; }
            var miss = MissingRequirement(it.Definition);
            if (miss.HasValue) { UIMessageEvent.Warn($"Requires {miss.Value.minimum} {miss.Value.stat}"); return false; }
            // The item leaves its slot, so one displaced piece always fits; a second needs a free slot.
            if (Gear.DisplacedCount(it.Definition) > Bag.FreeSlotsFor(it) + 1) { UIMessageEvent.Warn("Inventory full"); return false; }

            Bag.TakeAt(index);
            EquipDirect(it, index);
            return true;
        }

        /// <summary>Wear without checks (starting kit, loading a save). Displaced gear goes to the bag.</summary>
        /// <summary>While the worms attack Sunwell there's no time to change: clothes, weapons and bags stay as they
        /// are (the stand needs the desert outfit on). Food, water and potions still work.</summary>
        public static bool GearIsLocked => Desert.VillageSiege.Active || ItemsLocked;
        /// <summary>A duel is on (Chapter V): no potions, no food, no swapping gear — skills only.</summary>
        public static bool ItemsLocked { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLock() => ItemsLocked = false;
        static bool RefuseLocked() { if (!ItemsLocked) return false; UIMessageEvent.Warn("Not in a duel — skills only."); return true; }

        bool GearLocked()
        {
            if (!GearIsLocked) return false;
            UIMessageEvent.Warn("No time to change clothes now — the worms are coming! Only food, water and potions.");
            return true;
        }

        /// <summary>Take a worn piece off and away, not into the bag (the Pit's hands: a weapon put down or dropped).</summary>
        public ItemInstance TakeOffNow(WornSlot slot)
        {
            var it = Gear.Unequip(slot);
            if (it == null) return null;
            hero.Stats.RemoveModifiersFrom(it);
            OnContentsChanged();
            return it;
        }

        /// <summary>Put an item straight on (test scenes): no bag round-trip, no lock.</summary>
        public void WearNow(ItemDefinition d)
        {
            if (d == null || !d.IsEquippable) return;
            EquipDirect(new ItemInstance(d, 1));
            OnContentsChanged();
        }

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

        /// <summary>Everything the hero has, taken away (Chapter V's capture): worn gear, worn bags and what's in them,
        /// the bag, the quick slots and the gold. Returns the items; <paramref name="gold"/> gets the gold.</summary>
        public System.Collections.Generic.List<ItemInstance> TakeEverything(out int gold)
        {
            var list = new System.Collections.Generic.List<ItemInstance>();
            for (int b = BagSlotCount - 1; b >= 0; b--)
            {
                var worn = bags[b]; if (worn == null) continue;
                foreach (var c in Bag.RemoveSlots(SectionStart(b), SectionSize(b))) if (c != null) list.Add(c);
                bags[b] = null;
                hero.Stats.RemoveModifiersFrom(worn);
                list.Add(worn);
            }
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null) list.Add(Bag[i]);
            gold = Bag.Gold;
            Bag.Clear();
            for (int q = 0; q < QuickSlotCount; q++) if (quickStacks[q] != null) { list.Add(quickStacks[q]); quickStacks[q] = null; }
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear.Unequip((WornSlot)i);
                if (it == null) continue;
                hero.Stats.RemoveModifiersFrom(it);
                list.Add(it);
            }
            OnContentsChanged();
            return list;
        }

        public bool Unequip(WornSlot slot)
        {
            var it = Gear[slot];
            if (it == null) return false;
            if (it.Definition.StuckOn) { UIMessageEvent.Warn("You can't take off the " + it.Definition.displayName.ToLowerInvariant() + "."); return false; }
            if (GearLocked()) return false;
            if (Bag.FreeSlotsFor(it) == 0) { UIMessageEvent.Warn("Inventory full"); return false; }
            Gear.Unequip(slot);
            ReturnToBag(it, -1);
            return true;
        }
    }
}
