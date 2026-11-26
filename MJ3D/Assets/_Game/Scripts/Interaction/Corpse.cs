using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Interaction
{
    /// <summary>Anything the hero can walk up to and use with a right click (corpses, chests, NPCs, levers).</summary>
    public interface IInteractable
    {
        /// <summary>How close (from the hero's centre) the hero must be to use it.</summary>
        float InteractRange { get; }
        Vector3 InteractPoint { get; }
        bool CanInteract { get; }
        void Interact(Hero hero);
    }

    /// <summary>Asks the UI to show a loot window for this container.</summary>
    public struct OpenLootEvent { public Corpse corpse; }

    /// <summary>
    /// Loot left by a dead enemy. Rolled once at death from the enemy's <see cref="LootTable"/>;
    /// right-click opens the loot window. Goes darker when emptied.
    /// </summary>
    public class Corpse : MonoBehaviour, IInteractable
    {
        /// <summary>The hold's chest key used from the bag: opens a locked chest nearby.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void RegisterUse() => ItemUse.Register(HeroInventory.ShipsKeyId, (inv, i) => UseKeyNearby(inv.Owner, inv.Bag[i].Definition));

        readonly List<ItemInstance> items = new List<ItemInstance>();

        public IReadOnlyList<ItemInstance> Items => items;
        public int Gold { get; private set; }
        public string Title { get; private set; } = "Corpse";
        public bool IsEmpty => Gold <= 0 && items.Count == 0;
        public event System.Action Changed;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        bool emptied;

        public void SetTitle(string title) => Title = title;
        /// <summary>A searched container (a chest, a cupboard): looted on its own, never grouped with bodies.</summary>
        public bool IsContainer { get; set; }
        /// <summary>Coins in a container (searched houses).</summary>
        public void SetGold(int gold) { Gold = Mathf.Max(0, gold); emptied = false; Changed?.Invoke(); }

        /// <summary>Roll loot. Called once when the enemy dies.</summary>
        public void Fill(LootTable table, string ownerName, System.Random rng = null)
        {
            Title = ownerName;
            items.Clear(); Gold = 0; emptied = false;
            if (table == null) { MarkEmptyIfDone(); return; }
            rng = rng ?? new System.Random(Random.Range(int.MinValue, int.MaxValue));
            Services.TryGet(out GameDatabase db);
            Gold = table.RollGold(rng);
            items.AddRange(table.RollItems(rng, db != null ? db.lootSettings : null));
            MarkEmptyIfDone();
        }

        /// <summary>One more roll of a table on top of what it holds (a vault's chests are filled twice).</summary>
        public void AddRoll(LootTable table, System.Random rng)
        {
            if (table == null || rng == null) return;
            Services.TryGet(out GameDatabase db);
            Gold += table.RollGold(rng);
            items.AddRange(table.RollItems(rng, db != null ? db.lootSettings : null));
            emptied = false;
        }

        /// <summary>Put back exactly what was left in it last time (a chest remembered between visits).</summary>
        public void Restore(IEnumerable<ItemInstance> left, int gold)
        {
            items.Clear(); items.AddRange(left); Gold = Mathf.Max(0, gold); emptied = false;
            MarkEmptyIfDone();
        }

        /// <summary>Drop one more item into the corpse (stolen goods, quest items).</summary>
        public void AddItem(ItemInstance it)
        {
            if (it == null) return;
            items.Add(it); emptied = false;
            Changed?.Invoke();
        }

        /// <summary>A locked chest (the galleon's hold): opening it takes one key of this item id from the bag.</summary>
        public string lockedWithKey;
        /// <summary>Story flag that remembers it was unlocked (so a key isn't spent twice).</summary>
        public string unlockFlag;
        public GameObject padlock;
        /// <summary>A ghost chest (trap): opening it runs this once (fear, monsters come out) instead of showing loot.</summary>
        public System.Action<Corpse, Hero> sprung;
        public bool Locked => !string.IsNullOrEmpty(lockedWithKey) && !(World.GameSession.Current != null && !string.IsNullOrEmpty(unlockFlag) && World.GameSession.Current.Flags.Has(unlockFlag));

        public void Interact(Hero hero)
        {
            if (Locked)
            {
                var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
                ItemDefinition key = null;
                if (inv != null && Services.TryGet(out GameDatabase db)) key = db.FindItem(lockedWithKey);
                if (key == null || inv.CountOf(key) <= 0) { UIMessageEvent.Show("Locked. A heavy iron lock — a ship's key would open it.", new Color(0.85f, 0.85f, 0.8f)); return; }
                inv.RemoveItems(key, 1);
                if (World.GameSession.Current != null && !string.IsNullOrEmpty(unlockFlag)) World.GameSession.Current.Flags.Set(unlockFlag, true);
                lockedWithKey = null;
                if (padlock != null) Destroy(padlock);
                Audio.AudioDirector.Play(Audio.SfxKind.Lever, 0.8f, 1.2f, transform.position);
                UIMessageEvent.Show("The key grinds round in the rusted lock, and snaps off in it. The lid comes up.", new Color(0.95f, 0.88f, 0.7f));
            }
            if (sprung != null) { var s = sprung; sprung = null; s(this, hero); Notify(); return; }
            // Chapter IX: the fallen aren't searched while the rest are still coming (the user, 2026-11-26)
            if (hero != null && TryGetComponent(out AI.EnemyAI _) && Homecoming.HomecomingStory.LootWaits(hero.transform.position)) return;
            EventBus.Publish(new OpenLootEvent { corpse = this });
        }

        /// <summary>Using a key item from the bag: the nearest locked chest within reach takes it.</summary>
        public static bool UseKeyNearby(Hero hero, ItemDefinition key)
        {
            if (hero == null || key == null) return false;
            Corpse best = null; float bestD = 3.2f * 3.2f;
            foreach (var c in FindObjectsByType<Corpse>(FindObjectsSortMode.None))
            {
                if (c == null || !c.Locked || c.lockedWithKey != key.id) continue;
                float d = (c.transform.position - hero.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = c; }
            }
            if (best == null) { UIMessageEvent.Show("There's no locked chest close enough. Walk up to one and use the key — or just open the chest.", new Color(0.85f, 0.85f, 0.8f)); return false; }
            best.Interact(hero);
            return true;
        }

        /// <summary>Move one entry into the hero's bag (as much of the stack as fits).</summary>
        public bool TakeItem(int index, HeroInventory inv)
        {
            if (index < 0 || index >= items.Count) return false;
            var it = items[index];
            int before = it.Count;
            int added = inv.Add(it);
            if (added <= 0) return false;
            if (added >= before) items.RemoveAt(index);   // whole stack now belongs to the bag
            Notify();
            return true;
        }

        public void TakeGold(HeroInventory inv)
        {
            if (Gold <= 0) return;
            inv.Bag.AddGold(Gold);
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.8f);
            UIMessageEvent.Show($"+{Gold} gold", new Color(1f, 0.85f, 0.3f));
            Gold = 0;
            Notify();
        }

        /// <summary>Take gold and everything that fits. Returns true if the corpse is now empty.</summary>
        public bool TakeAll(HeroInventory inv)
        {
            TakeGold(inv);
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var it = items[i];
                int before = it.Count;
                int added = inv.Bag.SpaceFor(it) > 0 ? inv.Add(it) : 0;
                if (added >= before) items.RemoveAt(i);
            }
            if (items.Count > 0) UIMessageEvent.Warn("Inventory full");
            Notify();
            return IsEmpty;
        }

        void Notify() { MarkEmptyIfDone(); Changed?.Invoke(); }

        void MarkEmptyIfDone()
        {
            if (emptied || !IsEmpty) return;
            emptied = true;
            if (TryGetComponent(out Damageable d)) d.SetTint(new Color(0.55f, 0.55f, 0.55f));
        }
    }
}
