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
        public Stat WeaponStat => Gear.Weapon != null ? Gear.Weapon.Definition.RoleStat : Stat.Strength;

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

        // ---------- quick slots (keys 1 / 2) ----------

        public const int QuickSlotCount = 2;
        /// <summary>What a new hero (or an old save) has in the quick slots: a health and a mana potion.</summary>
        public static readonly string[] QuickDefaults = { "item_minor_health_potion", "item_minor_mana_potion" };
        readonly string[] quick = (string[])QuickDefaults.Clone();
        /// <summary>The quick slots hold their potions themselves (one stack each, out of the bag). Empty, a slot keeps
        /// its kind, and what you pick up of that kind goes into it first.</summary>
        readonly ItemInstance[] quickStacks = new ItemInstance[QuickSlotCount];

        /// <summary>The item kind linked to a quick slot ("" = empty).</summary>
        public string QuickId(int q) => q >= 0 && q < QuickSlotCount ? quick[q] ?? "" : "";

        public ItemDefinition QuickItem(int q)
        {
            var id = QuickId(q);
            return id.Length > 0 && Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;
        }

        /// <summary>The stack the slot holds (null when it's run out).</summary>
        public ItemInstance QuickStack(int q) => q >= 0 && q < QuickSlotCount ? quickStacks[q] : null;
        public int QuickCount(int q)
        {
            var s = QuickStack(q);
            if (s != null) return s.Count;
            var d = QuickItem(q);
            if (d == null || Holdable(d)) return 0;
            int n = 0;   // a linked kind (waterskin, oil): how many are in the bags
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) n += Bag[i].Count;
            return n;
        }

        /// <summary>How many of this item kind the hero carries (bags and quick slots).</summary>
        public int CountOf(ItemDefinition d)
        {
            if (d == null) return 0;
            int n = 0;
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) n += Bag[i].Count;
            for (int q = 0; q < QuickSlotCount; q++) if (quickStacks[q] != null && quickStacks[q].Definition == d) n += quickStacks[q].Count;
            return n;
        }

        /// <summary>Anything you use up or drink from can go on a quick key.</summary>
        static bool QuickAllowed(ItemDefinition d) => d != null && (d.IsConsumable || d.id == Ghost.HolyBomb.ItemId);   // (a holy bomb: the key sets one down)
        /// <summary>Plain stacks (potions, food, tea) move into the slot itself. Things with charges or wear (a waterskin,
        /// lamp oil) stay in the bag: the slot just points at them.</summary>
        static bool Holdable(ItemDefinition d) => QuickAllowed(d) && d.refuelLight <= 0f && !d.refillable && !d.Breakable;

        /// <summary>Drag a bag stack onto a quick slot: it moves into the slot (the slot's old stack goes back to the bag).</summary>
        public bool SetQuickFromBag(int q, int bagIndex)
        {
            if (q < 0 || q >= QuickSlotCount) return false;
            var it = bagIndex >= 0 && bagIndex < Bag.Capacity ? Bag[bagIndex] : null;
            if (it == null) return false;
            var d = it.Definition;
            if (!QuickAllowed(d)) { UIMessageEvent.Show("Only things you can use up — potions, food, drink — go in a quick slot."); return false; }
            var cur = quickStacks[q];
            if (!Holdable(d))
            {
                // linked, not held: what was in the slot goes back to the bag, the item itself stays where it is
                if (cur != null && cur.Count > 0)
                {
                    if (Bag.SpaceFor(cur) < cur.Count) { UIMessageEvent.Warn("No room in your bags for what's in the slot."); return false; }
                    Bag.Add(cur);
                }
                for (int o = 0; o < QuickSlotCount; o++) if (o != q && quick[o] == d.id) { quick[o] = ""; }
                quick[q] = d.id;
                quickStacks[q] = null;
                OnContentsChanged();
                return true;
            }
            if (cur != null && cur.Definition == d)
            {
                int move = Mathf.Min(d.maxStack - cur.Count, it.Count);
                if (move <= 0) { UIMessageEvent.Show("That quick slot is full."); return false; }
                cur.Count += move;
                Bag.RemoveAt(bagIndex, move);
                OnContentsChanged();
                return true;
            }
            // the other slot holds this kind already: the two swap kinds
            for (int o = 0; o < QuickSlotCount; o++)
                if (o != q && quick[o] == d.id) { var t = quickStacks[o]; quickStacks[o] = quickStacks[q]; quickStacks[q] = t; quick[o] = quick[q]; quick[q] = d.id; return SetQuickFromBag(q, bagIndex); }
            var taken = Bag.TakeAt(bagIndex);
            if (cur != null && cur.Count > 0)
            {
                if (Bag.SpaceFor(cur) < cur.Count) { Bag.Add(taken); UIMessageEvent.Warn("No room in your bags for what's in the slot."); OnContentsChanged(); return false; }
                Bag.Add(cur);
            }
            quick[q] = d.id;
            quickStacks[q] = taken;
            OnContentsChanged();
            return true;
        }

        /// <summary>Right-click a quick slot: its potions go back into the bag and the slot is cleared.</summary>
        public bool ClearQuick(int q)
        {
            if (q < 0 || q >= QuickSlotCount) return false;
            var cur = quickStacks[q];
            if (cur != null && cur.Count > 0)
            {
                if (Bag.SpaceFor(cur) < cur.Count) { UIMessageEvent.Warn("No room in your bags."); return false; }
                Bag.Add(cur);
            }
            quickStacks[q] = null;
            quick[q] = "";
            OnContentsChanged();
            return true;
        }

        /// <summary>Kept for old callers: link a kind (null clears and returns the stack to the bag).</summary>
        public bool SetQuick(int q, ItemDefinition d)
        {
            if (d == null) return ClearQuick(q);
            for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) return SetQuickFromBag(q, i);
            return false;
        }

        /// <summary>Use one from the quick slot (key 1 / 2); run out, it reaches into the bags for the same kind.</summary>
        public bool UseQuick(int q)
        {
            if (!hero.IsAlive) return false;
            var d = QuickItem(q);
            if (d == null) { UIMessageEvent.Show("Quick slot " + (q + 1) + " is empty. Drag a potion, food or drink onto it in the inventory."); return false; }
            var st = quickStacks[q];
            if (d.id == Ghost.HolyBomb.ItemId)
            {
                // the key sets a bomb down where you stand, like right-clicking one in the bag
                if (st != null && st.Count > 0)
                {
                    if (!Ghost.HolyBomb.Place(d, transform.position + transform.forward * 0.6f)) { UIMessageEvent.Warn("No floor to set it on here."); return false; }
                    st.Count--; if (st.Count <= 0) quickStacks[q] = null;
                    OnContentsChanged();
                    UIMessageEvent.Show("You set the holy bomb down, wick up, and step back.", new Color(0.85f, 1f, 0.95f));
                    Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.5f, 0.7f);
                    return true;
                }
                for (int i = 0; i < Bag.Capacity; i++) if (Bag[i] != null && Bag[i].Definition == d) return DropAt(i);
                UIMessageEvent.Warn("No holy bombs left.");
                return false;
            }
            if (st != null && st.Count > 0)
                return ConsumeCore(st, () =>
                {
                    st.Count--;
                    if (st.Count <= 0) quickStacks[q] = null;
                    OnContentsChanged();
                    return true;
                });
            for (int i = 0; i < Bag.Capacity; i++)
                if (Bag[i] != null && Bag[i].Definition == d) return Consume(i);
            UIMessageEvent.Warn("No " + d.displayName + " left.");
            return false;
        }

        public string[] QuickIds() => (string[])quick.Clone();
        public int[] QuickCounts() { var c = new int[QuickSlotCount]; for (int q = 0; q < QuickSlotCount; q++) c[q] = QuickCount(q); return c; }

        /// <summary>From a save. Old saves (no counts): the slots only named a kind — that kind's potions move out of
        /// the bag into the slot (one stack's worth), so nothing is lost and the bag gets the room back.</summary>
        public void RestoreQuick(string[] ids, int[] counts = null)
        {
            for (int q = 0; q < QuickSlotCount; q++)
            {
                quick[q] = ids != null && ids.Length == QuickSlotCount ? ids[q] ?? "" : QuickDefaults[q];
                quickStacks[q] = null;
            }
            for (int q = 0; q < QuickSlotCount; q++)
            {
                var d = QuickItem(q);
                if (d == null) continue;
                if (counts != null && counts.Length == QuickSlotCount)
                {
                    if (counts[q] > 0) quickStacks[q] = new ItemInstance(d, counts[q]);
                    continue;
                }
                if (!Holdable(d)) continue;
                int want = d.maxStack, got = 0;
                for (int i = 0; i < Bag.Capacity && got < want; i++)
                {
                    var it = Bag[i];
                    if (it == null || it.Definition != d) continue;
                    int n = Mathf.Min(want - got, it.Count);
                    Bag.RemoveAt(i, n);
                    got += n;
                }
                if (got > 0) quickStacks[q] = new ItemInstance(d, got);
            }
            OnContentsChanged();
        }

        /// <summary>Picked-up potions of a quick slot's kind go into the slot first.</summary>
        int TopUpQuick(ItemInstance item)
        {
            var d = item.Definition;
            if (!Holdable(d)) return 0;
            int moved = 0;
            for (int q = 0; q < QuickSlotCount && item.Count > 0; q++)
            {
                if (quick[q] != d.id) continue;
                var st = quickStacks[q];
                int room = d.maxStack - (st != null ? st.Count : 0);
                int n = Mathf.Min(room, item.Count);
                if (n <= 0) continue;
                if (st == null) quickStacks[q] = new ItemInstance(d, n); else st.Count += n;
                item.Count -= n; moved += n;
            }
            return moved;
        }

        void Update()
        {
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
            // Chapter IV, on the galleon's deck: the scroll takes you straight down to the Chained Hall (once you've found it)
            if (session != null && Ghost.GhostShipManager.Current != null && Dungeon.DungeonManager.Current == null)
            {
                if (!session.Flags.Has(Ghost.Seals.HallSeenFlag)) { UIMessageEvent.Show("The scroll's light flickers and dies down: it knows no place below to take you. Not yet."); return false; }
                if (!Bag.RemoveAt(index, 1)) return false;
                UIMessageEvent.Show("The scroll crumbles to light... and the deck drops away beneath you.", new Color(0.75f, 0.85f, 1f));
                session.Travel(World.GameSession.HoldScene, World.GameSession.ArriveHoldHall);
                return true;
            }
            if (Dungeon.DungeonManager.Current == null || session == null) { UIMessageEvent.Show("The scroll only works in the dungeon."); return false; }
            bool safe = false;
            foreach (var z in FindObjectsByType<Dungeon.SafeZone>(FindObjectsSortMode.None)) if (z.HeroResting) safe = true;
            if (!safe) { UIMessageEvent.Warn("Read it by a safe-zone campfire, with no enemies near."); return false; }
            if (!Ghost.EzraEscort.Near(transform.position)) { UIMessageEvent.Warn("Ezra is too far away — the scroll would leave him behind. Bring him close first."); return false; }
            if (!Bag.RemoveAt(index, 1)) return false;
            UIMessageEvent.Show("The scroll crumbles to light...", new Color(0.75f, 0.85f, 1f));
            // the scroll takes you to the nearest town of your own chapter: Ashvale from the Hollow, Sunwell from the temple and canyon
            if (Dungeon.DungeonManager.Current.IsHold) session.Travel(World.GameSession.GhostShipScene, World.GameSession.ArriveScrollDeck);   // up to the tent on the galleon's deck
            else if (!Dungeon.DungeonManager.Current.IsHollow) session.Travel(World.GameSession.DesertScene, World.GameSession.ArriveScrollSunwell);
            else session.Travel(World.GameSession.TownScene, World.GameSession.ArriveFromDungeon);
            return true;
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

        /// <summary>Remove <paramref name="count"/> items whose id matches a pattern ("item_fish_*_raw"), any kinds mixed.</summary>
        public bool RemoveMatching(string pattern, int count)
        {
            for (int i = 0; i < Bag.Capacity && count > 0; i++)
            {
                var it = Bag[i];
                if (it == null || !ItemDefinition.IdMatches(pattern, it.Definition.id)) continue;
                int n = Mathf.Min(count, it.Count);
                Bag.RemoveAt(i, n);
                count -= n;
            }
            OnContentsChanged();
            return count == 0;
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
            yield return new WaitForSeconds(1.5f);   // the hero has been placed by then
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
            if (it == null || !hero.IsAlive) return;
            if (it.Definition.IsBag) EquipBag(index);
            else if (it.Definition.IsEquippable) Equip(index);
            else if (it.Definition.teachesSkill != null) ReadBook(index);
            else if (it.Definition.teleportsToTown) ReadTeleportScroll(index);
            else if (it.Definition.IsConsumable) Consume(index);
            else if (it.Definition.revealsMap) UIMessageEvent.Show("Press Tab to study the map.");
            else if (it.Definition.id == UI.SketchMap.ItemId) UI.SketchMap.Toggle();
            else if (it.Definition.id == UI.WorldMap.ItemId) UI.WorldMap.Toggle();
            else if (it.Definition.id == Desert.CampTent.KitItemId) { if (Desert.CampTent.Pitch(hero)) { Bag.TakeAt(index); OnContentsChanged(); } }
            else if (it.Definition.id == ShipsKeyId) Interaction.Corpse.UseKeyNearby(hero, it.Definition);
            else if (it.Definition.id == "item_horse_whistle") Homestead.HomesteadManager.Whistle(hero);
            else if (it.Definition.id == Ghost.HoldChart.ItemId) UI.HoldChartWindow.ToggleBook();
            else if (Ghost.HoldChart.LeafFloor(it.Definition.id) > 0) UIMessageEvent.Show("Your crewmate on deck can copy this leaf into the Hold Chart (ask what he can make).");
        }

        /// <summary>The hold's chest key (Chapter IV): click it in the bag beside a locked chest; right-click drops it.</summary>
        public const string ShipsKeyId = "item_ships_key";

        /// <summary>Wear a bag from the inventory in the first free bag slot.</summary>
        public bool EquipBag(int index)
        {
            var it = Bag[index];
            if (it == null || !it.Definition.IsBag) return false;
            if (GearLocked()) return false;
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
            if (gone && it.Definition.IsOilLamp)
            {
                // a lantern doesn't burn away: it just goes out until it gets oil
                UIMessageEvent.Warn("Your " + it.Definition.displayName + " is out of oil.");
                OnContentsChanged();
                return true;
            }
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
            if (d.refuelLight > 0f) return Refuel(index);
            if (d.refillable)
            {
                var dn = GetComponent<Survival.HeroDesertNeeds>();
                if (it.Durability < 0.999f) { UIMessageEvent.Show("Your " + d.displayName + " is empty — fill it at a fountain or well."); return false; }
                if (dn == null || !dn.Active || dn.Water >= 0.995f) { UIMessageEvent.Show("You're not thirsty"); return false; }
                it.Wear(1f);
                dn.Drink(d.restoreWater);
                Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.6f, 1.3f);
                UIMessageEvent.Show("You drink from the " + d.displayName + " (" + Mathf.RoundToInt(it.Durability) + " left).", new Color(0.6f, 0.85f, 1f));
                OnContentsChanged();
                return true;
            }
            return ConsumeCore(it, () => Bag.RemoveAt(index, 1));
        }

        /// <summary>Eat or drink one of this stack (taken by <paramref name="takeOne"/>) if it would do anything.</summary>
        bool ConsumeCore(ItemInstance it, System.Func<bool> takeOne)
        {
            var d = it.Definition;
            bool useful = (d.restoreHealth > 0f && hero.Damageable.Health.Ratio < 1f) ||
                          (d.restoreMana > 0f && hero.Mana.Ratio < 1f) ||
                          (d.restoreStamina > 0f && hero.Stamina.Ratio < 1f) || d.overSeconds > 0f;
            var survival = GetComponent<Survival.HeroSurvival>();
            bool food = d.restoreHunger > 0f && survival != null;
            if (food && survival.Needs.Satiety < 0.995f) useful = true;
            var desert = GetComponent<Survival.HeroDesertNeeds>();
            bool drink = desert != null && (d.restoreWater > 0f || Mathf.Abs(d.bodyTemperature) > 0.001f);
            if (drink && (d.restoreWater > 0f && desert.Water < 0.995f || Mathf.Abs(d.bodyTemperature) > 0.001f)) useful = true;
            var sanity = GetComponent<Survival.HeroSanity>();
            float calm = sanity != null && Survival.HeroSanity.Active ? Survival.HeroSanity.Calming(d) : 0f;
            if (calm > 0f && d.restoreSanity > 0f && sanity.Value < Survival.HeroSanity.Max - 0.5f) useful = true;
            if (!useful) { UIMessageEvent.Show(food ? "You're not hungry" : drink ? "You're not thirsty" : d.restoreSanity > 0f ? "Your mind is clear enough" : "Already full"); return false; }
            if (!takeOne()) return false;
            if (calm > 0f) sanity.Calm(calm, d.restoreSanity > 0f);
            if (food) survival.Eat(d.restoreHunger);
            if (drink) { if (d.restoreWater > 0f) desert.Drink(d.restoreWater); if (Mathf.Abs(d.bodyTemperature) > 0.001f) desert.ChangeTemperature(d.bodyTemperature); }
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

        /// <summary>Lantern oil (left-click): one flask into the held lantern (or the emptiest one in the bag) — a minute of
        /// light per click; click again for more.</summary>
        bool Refuel(int index)
        {
            var oil = Bag[index];
            ItemInstance target = null;
            var held = CarriedLight;
            if (held != null && held.Definition.IsOilLamp && held.Durability01 < 0.999f) target = held;
            if (target == null)
                for (int i = 0; i < Bag.Capacity; i++)
                {
                    var b = Bag[i];
                    if (b == null || !b.Definition.IsOilLamp || b.Durability01 >= 0.999f) continue;
                    if (target == null || b.Durability01 < target.Durability01) target = b;
                }
            if (target == null) { UIMessageEvent.Show(held != null && held.Definition.IsOilLamp ? "Your lantern is full." : "No lantern that needs oil."); return false; }
            float perFlask = target.MaxDurability * ItemDefinition.OilSeconds / target.Definition.burnSeconds;
            float room = target.MaxDurability - target.Durability;
            const int flasks = 1;   // one at a time, never the whole stack
            if (!Bag.RemoveAt(index, flasks)) return false;
            target.Refill(perFlask * flasks);
            warnedLow.Remove(target);
            Audio.AudioDirector.Play(Audio.SfxKind.Pickup, 0.6f, 0.7f);
            float minutes = target.Durability / target.MaxDurability * target.Definition.burnSeconds / 60f;
            UIMessageEvent.Show("You pour a flask of oil into the " + target.Definition.displayName + " (" + Mathf.RoundToInt(minutes) + " min of light" + (room <= perFlask ? ", full" : "") + ").", new Color(1f, 0.85f, 0.5f));
            OnContentsChanged();
            return true;
        }

        /// <summary>Take the held lantern off to set it on the ground (any scene). Null if not holding an oil lamp.</summary>
        public ItemInstance TakeHeldLantern()
        {
            var it = CarriedLight;
            if (it == null || !it.Definition.IsOilLamp) return null;
            Gear.Remove(it);
            hero.Stats.RemoveModifiersFrom(it);
            OnContentsChanged();
            return it;
        }

        /// <summary>Pick a lantern straight back into the off-hand (whatever was there goes to the bag). False if no room.</summary>
        public bool HoldLantern(ItemInstance it)
        {
            if (it == null) return false;
            var off = Gear[WornSlot.OffHand];
            if (off != null && Bag.FreeSlotsFor(off) < 1) { UIMessageEvent.Warn("Inventory full"); return false; }
            EquipDirect(it);   // whatever was in the off-hand goes back to the bag
            OnContentsChanged();
            return true;
        }

        /// <summary>Refill every refillable drink the hero carries (fountains, wells). Returns how many were topped up.</summary>
        public int RefillDrinks()
        {
            int n = 0;
            foreach (var it in AllItems())
                if (it.Definition.refillable && it.Durability01 < 0.999f) { it.Repair(); n++; }
            if (n > 0) OnContentsChanged();
            return n;
        }

        /// <summary>The rod is in the hero's hands (fishing needs it equipped).</summary>
        public bool HoldingFishingRod => Gear != null && Gear.Weapon != null && Gear.Weapon.Definition.fishingRod;

        public bool HasFishingRod()
        {
            foreach (var it in AllItems()) if (it.Definition.fishingRod) return true;
            return false;
        }

        public bool HasRainHat() { for (int i = 0; i < Equipment.SlotCount; i++) { var g = Gear[(WornSlot)i]; if (g != null && g.Definition.rainHat) return true; } return false; }
        public bool HasRainCoat() { for (int i = 0; i < Equipment.SlotCount; i++) { var g = Gear[(WornSlot)i]; if (g != null && g.Definition.rainCoat) return true; } return false; }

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
        public static bool GearIsLocked => Desert.VillageSiege.Active;

        bool GearLocked()
        {
            if (!GearIsLocked) return false;
            UIMessageEvent.Warn("No time to change clothes now — the worms are coming! Only food, water and potions.");
            return true;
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

        public bool Unequip(WornSlot slot)
        {
            var it = Gear[slot];
            if (it == null) return false;
            if (GearLocked()) return false;
            if (Bag.FreeSlotsFor(it) == 0) { UIMessageEvent.Warn("Inventory full"); return false; }
            Gear.Unequip(slot);
            ReturnToBag(it, -1);
            return true;
        }

        // ---------- wear ----------

        /// <summary>Called by the basic attack when it lands.</summary>
        public void OnWeaponHit() { if (Gear.Weapon != null) Wear(Gear.Weapon, cfg.weaponWearPerHit); }

        /// <summary>
        /// Magic gear (anything made for mages or giving spell power, mana, mana regen or Intelligence — robes, hats,
        /// staffs, amulets, rings) wears from the magic run through it: every spell costs each worn magic piece
        /// MaxDurability × power / <see cref="HeroConfig.magicWearCasts"/>, more for a dear spell, and the stronger the
        /// piece's magic the faster it burns out.
        /// </summary>
        public void OnManaSpent(float mana)
        {
            if (mana <= 0f || cfg.magicWearCasts <= 0f) return;
            float cost = Mathf.Clamp(mana / 40f, 0.5f, 2f);
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it != null && IsMagicGear(it.Definition) && it.Definition.Breakable && !it.Definition.IsLight)
                    Wear(it, it.MaxDurability * MagicPower(it) * cost / cfg.magicWearCasts);
            }
        }

        static bool MagicStat(Stat s) => s == Stat.SpellPower || s == Stat.MaxMana || s == Stat.ManaRegen || s == Stat.Intelligence;

        /// <summary>Gear made for mages, or carrying magic (spell power, mana, mana regen, Intelligence): wears by spells.</summary>
        public static bool IsMagicGear(ItemDefinition d)
        {
            if (d == null || d.slot == EquipSlot.None || d.IsLight) return false;
            if (d.role == GearRole.Mage) return true;
            if (d.bonuses != null) foreach (var b in d.bonuses) if (MagicStat(b.stat) && (b.flat > 0f || b.percent > 0f)) return true;
            return false;
        }

        /// <summary>How hard spells wear this piece: ~1 for a modest mage piece, up to 3 for a strong one.</summary>
        public static float MagicPower(ItemInstance it)
        {
            float p = 0f;
            foreach (var b in it.AllBonuses())
            {
                switch (b.stat)
                {
                    case Stat.SpellPower: p += b.percent * 10f + b.flat * 0.2f; break;
                    case Stat.ManaRegen: p += b.flat * 2f + b.percent * 5f; break;
                    case Stat.MaxMana: p += b.flat * 0.1f + b.percent * 5f; break;
                    case Stat.Intelligence: p += b.flat * 0.5f; break;
                }
            }
            p += it.Upgrade * 0.3f + ((int)it.Rarity) * 0.2f;
            return Mathf.Clamp(0.5f + 0.35f * p, 0.5f, 3f);
        }

        /// <summary>Soft clothing: hats, coats, wraps, soft boots — no real armour, or made against sun / cold / rain.</summary>
        public static bool IsCloth(ItemInstance it)
        {
            var d = it.Definition;
            if (IsMagicGear(d) || d.slot == EquipSlot.Weapon || d.slot == EquipSlot.OffHand || d.slot == EquipSlot.Ring) return false;
            if (d.heatProtection > 0f || d.coldProtection > 0f || d.stormProtection || d.rainHat || d.rainCoat) return true;
            if (d.slot == EquipSlot.Amulet) return false;
            return it.Armor <= 1.5f;
        }

        static bool IsJewel(ItemDefinition d) => d.slot == EquipSlot.Ring || d.slot == EquipSlot.Amulet;

        // ---- wear over time: clothes most, then jewellery, armour and magic gear ----
        double lastWearMinutes = -1;

        void LateUpdate()
        {
            var s = World.GameSession.Current;
            if (s == null || s.Clock == null || World.TitleScene.Active || Gear == null) return;
            double now = s.Clock.TotalMinutes;
            if (lastWearMinutes < 0 || now < lastWearMinutes) { lastWearMinutes = now; return; }
            double dm = now - lastWearMinutes;
            if (dm < 6.0) return;   // every few game minutes (and once after a sleep)
            lastWearMinutes = now;
            float hours = (float)System.Math.Min(dm / 60.0, 24.0);
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it == null || !it.Definition.Breakable || it.Definition.IsLight || it.Definition.refillable || i == (int)WornSlot.Weapon && !IsMagicGear(it.Definition)) continue;
                float life = IsCloth(it) ? cfg.clothLifeHours : IsMagicGear(it.Definition) ? cfg.magicLifeHours : IsJewel(it.Definition) ? cfg.jewelLifeHours : cfg.armorLifeHours;
                if (life > 0f) Wear(it, it.MaxDurability * hours / life);
                if (Gear == null) return;
            }
        }

        void OnHeroDamaged(DamageResult r, DamageInfo info)
        {
            if (r.immune || r.final <= 0f) return;
            bool physical = info.type == DamageType.Physical;
            // Every piece of clothing takes a physical blow hard: it tears.
            if (physical && cfg.clothHitWear > 0f)
                for (int i = 0; i < Equipment.SlotCount; i++)
                {
                    var it = Gear[(WornSlot)i];
                    if (it == null || !it.Definition.Breakable || it.Definition.IsLight || !IsCloth(it)) continue;
                    Wear(it, cfg.clothHitWear * (1f + r.final / 40f));
                }
            if (cfg.armorWearPerHit <= 0f) return;
            // One random worn piece of armour takes the wear (magic gear wears from spells, clothes above).
            int count = 0;
            ItemInstance pick = null;
            for (int i = 0; i < Equipment.SlotCount; i++)
            {
                var it = Gear[(WornSlot)i];
                if (it == null || i == (int)WornSlot.Weapon) continue;
                var d = it.Definition;
                if (!d.Breakable || d.IsLight || IsMagicGear(d) || IsCloth(it) || IsJewel(d)) continue;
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
                UIMessageEvent.Warn(IsMagicGear(it.Definition) ? $"The magic burns through your {it.Definition.displayName}: it crumbles to nothing!"
                                    : it.Armor <= 0f ? $"Your {it.Definition.displayName} falls apart in shreds!" : $"Your {it.Definition.displayName} broke apart and is gone!");
            }
            else if (it.Durability01 <= 0.2f && warnedLow.Add(it))
                UIMessageEvent.Warn($"{it.Definition.displayName} is almost worn through. It can't be mended.");
            Changed?.Invoke();
        }
    }
}
