using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Dungeon
{
    /// <summary>A barred passage. Right-click with the matching key in the bag to open it (the key is used up).</summary>
    public class LockedDoor : MonoBehaviour, IInteractable
    {
        public string keyId;
        public int doorId;
        public System.Action<LockedDoor> Opened;
        NavMeshObstacle obstacle;

        public float InteractRange => 2.6f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        void Awake()
        {
            obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }

        /// <summary>Bag slot holding this door's key, or -1.</summary>
        int KeySlot(HeroInventory inv)
        {
            if (inv == null) return -1;
            for (int i = 0; i < inv.Bag.Capacity; i++)
            {
                var it = inv.Bag[i];
                if (it != null && it.Definition.category == ItemCategory.Quest && it.Tag == keyId) return i;
            }
            return -1;
        }

        /// <summary>True when the hero carries this door's key (the cursor shows a padlock otherwise).</summary>
        public bool HeroHasKey(Hero hero) => hero != null && KeySlot(hero.GetComponent<HeroInventory>()) >= 0;

        public void Interact(Hero hero)
        {
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return;
            int slot = KeySlot(inv);
            if (slot < 0)
            {
                int fl = DungeonManager.Current != null ? DungeonManager.Current.CurrentFloor : 0;
                UIMessageEvent.Warn("Locked. Its key lies somewhere on this floor" + (fl > 0 ? " (floor " + fl + ")" : "") + ". Look for a golden glow; once seen it is marked on the map (Tab).");
                return;
            }
            inv.Bag.RemoveAt(slot, 1);
            Open(true);
        }

        public void Open(bool announce)
        {
            if (announce) { UIMessageEvent.Show("The lock gives way. The passage is open.", new Color(0.95f, 0.85f, 0.55f)); Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 1f, 1f, transform.position); }
            Opened?.Invoke(this);
            Destroy(gameObject);
        }
    }

    /// <summary>A key on the ground. Right-click to pick it up.</summary>
    public class KeyPickup : MonoBehaviour, IInteractable
    {
        public string keyId;
        public int keyIndex;
        public ItemDefinition keyItem;
        public System.Action<KeyPickup> Taken;

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || keyItem == null) return;
            var it = new ItemInstance(keyItem, 1) { Tag = keyId };
            if (inv.Add(it) <= 0) return;
            UIMessageEvent.Show("Found a key: " + it.Name, new Color(0.95f, 0.85f, 0.55f));
            Audio.AudioDirector.Play(Audio.SfxKind.Coin, 0.8f, 1.2f);
            Taken?.Invoke(this);
            Destroy(gameObject);
        }

        void Update() => transform.Rotate(0f, 90f * Time.deltaTime, 0f);
    }

    /// <summary>
    /// Floor trap: spikes hit whoever steps on it, gas poisons. Hurts enemies too, so monsters can be
    /// lured into it. Re-arms after a while. Shows a faint plate so an attentive player can spot it.
    /// </summary>
    public class Trap : MonoBehaviour
    {
        public TrapKind kind;
        public float radius = 1.1f;
        public float damage = 18f, poisonPerSecond = 3f, poisonSeconds = 6f, rearm = 6f;
        float armedAt;
        Renderer plate;
        bool spotted;

        void Awake() { plate = GetComponentInChildren<Renderer>(); }

        void Update()
        {
            if (Time.time < armedAt) return;
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && PlayerInteraction.Distance(hero.transform.position, transform.position) <= radius) { Fire(hero.Damageable); return; }
            foreach (var e in EnemyAI.All)
                if (e != null && !e.IsDead && PlayerInteraction.Distance(e.transform.position, transform.position) <= radius) { Fire(e.Damageable); return; }
            if (!spotted && hero != null && PlayerInteraction.Distance(hero.transform.position, transform.position) <= 4f)
            {
                spotted = true;
                UIMessageEvent.Show(kind == TrapKind.Gas ? "You notice a seam in the floor: a gas vent." : "You notice a pressure plate: spikes.", new Color(0.9f, 0.86f, 0.7f));
            }
        }

        void Fire(Damageable target)
        {
            Audio.AudioDirector.Play(kind == TrapKind.Gas ? Audio.SfxKind.TrapGas : Audio.SfxKind.TrapSpikes, 1f, 1f, transform.position);
            armedAt = Time.time + rearm;
            if (kind == TrapKind.Spikes)
            {
                var info = DamageInfo.Simple(damage, DamageType.Physical, gameObject);
                info.knockback = 0.5f;
                target.ApplyDamage(info);
                CombatFx.Burst(transform.position + Vector3.up * 0.3f, 1.4f, new Color(0.8f, 0.8f, 0.85f), 0.35f);
            }
            else
            {
                var info = DamageInfo.Simple(1f, DamageType.Necrotic, gameObject);
                info.poisonPerSecond = poisonPerSecond; info.poisonSeconds = poisonSeconds;
                target.ApplyDamage(info);
                CombatFx.Burst(transform.position + Vector3.up * 0.6f, 2.2f, new Color(0.5f, 0.85f, 0.35f), 0.9f);
            }
        }
    }

    /// <summary>Ore vein, herb patch or crystal cluster. Right-click to gather (takes a moment).</summary>
    public class ResourceNode : MonoBehaviour, IInteractable
    {
        public NodeKind kind;
        public int nodeId;
        public ItemDefinition item;
        public int min = 1, max = 3;
        public System.Random rng;
        public System.Action<ResourceNode> Gathered;

        public float InteractRange => 2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null || item == null) return;
            int n = rng != null ? rng.Next(min, max + 1) : min;
            var it = new ItemInstance(item, n);
            if (inv.Add(it) <= 0) return;
            UIMessageEvent.Show("Gathered " + n + " " + item.displayName, new Color(0.8f, 0.9f, 0.7f));
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.9f, 1f, transform.position);
            Gathered?.Invoke(this);
            Destroy(gameObject);
        }
    }

    /// <summary>A false wall that slides away when its lever is pulled.</summary>
    public class SecretWall : MonoBehaviour
    {
        public int secretId;
        public System.Action<SecretWall> Revealed;
        NavMeshObstacle obstacle;

        void Awake()
        {
            obstacle = GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }

        public void Reveal(bool announce)
        {
            if (announce)
            {
                UIMessageEvent.Show("Stone grinds on stone: a hidden passage opens!", new Color(0.95f, 0.85f, 0.55f));
            Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 1f, 0.7f, transform.position);
                CombatFx.Burst(transform.position + Vector3.up, 2.5f, new Color(0.7f, 0.65f, 0.55f), 0.8f);
            }
            Revealed?.Invoke(this);
            Destroy(gameObject);
        }
    }

    /// <summary>Lever on a wall. Right-click to pull.</summary>
    public class Lever : MonoBehaviour, IInteractable
    {
        public SecretWall target;
        bool pulled;

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !pulled;

        public void Interact(Hero hero)
        {
            pulled = true;
            var handle = transform.Find("Handle");
            if (handle != null) handle.localRotation = Quaternion.Euler(-50f, 0f, 0f);
            if (target != null) target.Reveal(true);
            else UIMessageEvent.Show("The lever moves, but nothing seems to happen.");
            Audio.AudioDirector.Play(Audio.SfxKind.Lever, 1f, 1f, transform.position);
        }
    }
}
