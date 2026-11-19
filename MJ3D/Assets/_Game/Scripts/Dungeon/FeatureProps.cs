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

        float nextCheck;

        // walking up to the door with its key in the bag unlocks it (no need to find the click spot in the dark)
        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.3f;
            var hero = Hero.Current;
            if (hero == null || !hero.IsAlive) return;
            Vector3 d = hero.transform.position - transform.position; d.y = 0f;
            if (d.magnitude > 2.8f) return;
            var inv = hero.GetComponent<HeroInventory>();
            int slot = KeySlot(inv);
            if (slot < 0) return;
            inv.Bag.RemoveAt(slot, 1);
            Open(true);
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
                if (DungeonManager.Current != null && DungeonManager.Current.leverDoors) { UIMessageEvent.Warn("A slab of carved stone. No keyhole... a lever or pressure plate somewhere on this floor must move it."); return; }
                if (keyId != null && keyId.StartsWith("vault:")) { UIMessageEvent.Warn("An old vault door, heavy and rusted shut. Its key isn't on this floor: someone carried it deeper."); return; }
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
            UIMessageEvent.Show(keyId != null && keyId.StartsWith("vault:") ? "Found an old vault key. It fits no lock down here: " + it.Name + "." : "Found a key: " + it.Name, new Color(0.95f, 0.85f, 0.55f));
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
        [Tooltip("Hidden traps (temple, canyon) show nothing until triggered, then warn for a moment so a quick player can dodge.")]
        public bool hidden;
        public const float Warning = 0.55f;
        /// <summary>The old mine's traps (the user, 2026-11-18: "a trap lasts some 5 s; you must get off it within 2 s or it
        /// catches you"): the warning lasts <see cref="warnSeconds"/>, then the trap holds for <see cref="lingerSeconds"/>,
        /// catching anyone who stands in it (once each).</summary>
        // (1 s to get off it, then it holds 4 s more: the user, 2026-11-19, "it activates after 1 s: that's how it should be"; it was 2 + 3)
        public const float MineWarning = 1f, MineLinger = 4f;
        public float warnSeconds = -1f, lingerSeconds;
        float armedAt;
        bool spotted, firing;

        void Update()
        {
            if (firing || Time.time < armedAt) return;
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && PlayerInteraction.Distance(hero.transform.position, transform.position) <= radius) { Trigger(hero.Damageable); return; }
            if (!hidden)
                foreach (var e in EnemyAI.All)
                    if (e != null && !e.IsDead && PlayerInteraction.Distance(e.transform.position, transform.position) <= radius) { Trigger(e.Damageable); return; }
            if (!hidden && !spotted && hero != null && PlayerInteraction.Distance(hero.transform.position, transform.position) <= 4f)
            {
                spotted = true;
                UIMessageEvent.Show(kind == TrapKind.Gas ? "You notice a seam in the floor: a gas vent." : "You notice a pressure plate: spikes.", new Color(0.9f, 0.86f, 0.7f));
            }
        }

        void Trigger(Damageable target)
        {
            if (!hidden) { Fire(target, transform.position); return; }
            StartCoroutine(Telegraphed());
        }

        /// <summary>A click under the foot, a short warning, then the trap resolves where you stood: move and it misses.</summary>
        System.Collections.IEnumerator Telegraphed()
        {
            firing = true;
            Vector3 at = transform.position;
            var hero = Hero.Current;
            if (hero != null) at = hero.transform.position;
            Audio.AudioDirector.Play(Audio.SfxKind.Lever, 0.9f, 1.4f, at);
            Color c; string warn;
            float r = 1.6f;
            switch (kind)
            {
                case TrapKind.Arrows: c = new Color(1f, 0.55f, 0.2f); warn = "Click... arrow slits in the wall!"; r = 1.3f; break;
                case TrapKind.Statue: c = new Color(1f, 0.75f, 0.35f); warn = "A statue groans and topples!"; r = 2.2f; break;
                case TrapKind.Rockfall: c = new Color(0.85f, 0.7f, 0.5f); warn = "Rocks crack loose above you!"; r = 2.4f; break;
                case TrapKind.Flood: c = new Color(0.4f, 0.75f, 1f); warn = "Water hisses behind the rock!"; r = 2.2f; break;
                default: c = new Color(1f, 0.4f, 0.3f); warn = "Click! Spikes!"; r = 1.4f; break;
            }
            UIMessageEvent.Warn(warn);
            float wait = warnSeconds > 0f ? warnSeconds : kind == TrapKind.Spikes || kind == TrapKind.Arrows ? Warning : Warning + 0.25f;
            AI.BossTelegraphs.Circle(at, r, wait, c);
            yield return new WaitForSeconds(wait);
            Resolve(at, r);
            // it holds a while (the mine's): whoever walks into it before it's spent is caught too
            if (lingerSeconds > 0f)
            {
                bool heroCaught = Hero.Current != null && PlayerInteraction.Distance(Hero.Current.transform.position, at) <= r;
                float until = Time.time + lingerSeconds;
                AI.BossTelegraphs.Circle(at, r, lingerSeconds, c);
                while (Time.time < until)
                {
                    var h = Hero.Current;
                    if (!heroCaught && h != null && h.IsAlive && PlayerInteraction.Distance(h.transform.position, at) <= r) { heroCaught = true; Fire(h.Damageable, at); Douse(h); }
                    yield return null;
                }
            }
            armedAt = Time.time + rearm;
            firing = false;
        }

        void Resolve(Vector3 at, float r)
        {
            switch (kind)
            {
                case TrapKind.Arrows:
                    Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 1f, 1.3f, at);
                    for (int i = -1; i <= 1; i++) CombatFx.StraightLine(at + new Vector3(-4f, 1.1f, i * 0.4f), at + new Vector3(4f, 1.1f, i * 0.4f), new Color(0.7f, 0.55f, 0.35f), 0.25f);
                    break;
                case TrapKind.Statue:
                    Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.5f, 0.6f, at);
                    CombatFx.Burst(at, r, new Color(0.85f, 0.72f, 0.5f), 0.7f);
                    Debris(at, new Color(0.78f, 0.64f, 0.45f), 6);
                    break;
                case TrapKind.Rockfall:
                    Audio.AudioDirector.Play(Audio.SfxKind.BossRoar, 0.5f, 0.5f, at);
                    CombatFx.Burst(at, r, new Color(0.6f, 0.55f, 0.5f), 0.8f);
                    Debris(at, new Color(0.45f, 0.42f, 0.4f), 8);
                    break;
                case TrapKind.Flood:
                    Audio.AudioDirector.Play(Audio.SfxKind.TrapGas, 1f, 0.7f, at);
                    CombatFx.SphereBurst(at + Vector3.up * 0.5f, r, new Color(0.45f, 0.75f, 1f, 0.7f), 0.8f);
                    break;
                default:
                    Audio.AudioDirector.Play(Audio.SfxKind.TrapSpikes, 1f, 1f, at);
                    CombatFx.Burst(at + Vector3.up * 0.3f, 1.4f, new Color(0.8f, 0.8f, 0.85f), 0.35f);
                    break;
            }
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && PlayerInteraction.Distance(hero.transform.position, at) <= r) { Fire(hero.Damageable, at); Douse(hero); }
            foreach (var e in EnemyAI.All)
                if (e != null && !e.IsDead && PlayerInteraction.Distance(e.transform.position, at) <= r) Fire(e.Damageable, at);
        }

        /// <summary>
        /// The old mine's traps let the water out of the rock as well (the user, 2026-11-17: "the traps douse you with
        /// water and soak you"; asked: every trap in the mine): ice-cold water pours down over him and wets him by
        /// 20 to 70 %, on top of what he was; the wetter, the harder the cold bites until he dries by a fire.
        /// </summary>
        public const float SoakMin = 0.2f, SoakMax = 0.7f;

        static void Douse(Hero hero)
        {
            var dm = DungeonManager.Current;
            if (dm == null || !dm.IsMine || hero == null || !hero.IsAlive) return;
            // (each trap wets him by a share of its own, 20 to 70 %: the user, 2026-11-17)
            if (hero.TryGetComponent(out Survival.HeroWetness wet)) wet.Soak(Random.Range(SoakMin, SoakMax));
            Audio.WaterPour.At(hero.transform.position);   // the splash, then the water running off him (2026-11-17)
            CombatFx.SphereBurst(hero.transform.position + Vector3.up * 1.8f, 1.2f, new Color(0.5f, 0.75f, 1f, 0.75f), 0.6f);
            Core.UIMessageEvent.Warn("Ice-cold water bursts out of the rock over you!");
        }

        static void Debris(Vector3 at, Color color, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var go = PropFactory.Primitive(PrimitiveType.Cube, "Debris", null, at + new Vector3(Random.Range(-1.5f, 1.5f), 0.15f, Random.Range(-1.5f, 1.5f)),
                    Vector3.one * Random.Range(0.2f, 0.5f), color);
                go.transform.rotation = Random.rotation;
                Object.Destroy(go, 6f);
            }
        }

        void Fire(Damageable target, Vector3 at)
        {
            if (!hidden) { Audio.AudioDirector.Play(kind == TrapKind.Gas ? Audio.SfxKind.TrapGas : Audio.SfxKind.TrapSpikes, 1f, 1f, transform.position); armedAt = Time.time + rearm; }
            DamageInfo info;
            switch (kind)
            {
                case TrapKind.Gas:
                    info = DamageInfo.Simple(1f, DamageType.Necrotic, gameObject);
                    info.poisonPerSecond = poisonPerSecond; info.poisonSeconds = poisonSeconds;
                    target.ApplyDamage(info);
                    CombatFx.Burst(transform.position + Vector3.up * 0.6f, 2.2f, new Color(0.5f, 0.85f, 0.35f), 0.9f);
                    return;
                case TrapKind.Arrows: info = DamageInfo.Simple(damage * 1.1f, DamageType.Physical, gameObject); info.knockback = 0.6f; break;
                case TrapKind.Statue: info = DamageInfo.Simple(damage * 1.6f, DamageType.Physical, gameObject); info.stunSeconds = 0.8f; info.knockback = 1f; break;
                case TrapKind.Rockfall: info = DamageInfo.Simple(damage * 1.5f, DamageType.Physical, gameObject); info.stunSeconds = 0.6f; break;
                case TrapKind.Flood:
                    info = DamageInfo.Simple(damage * 0.8f, DamageType.Ice, gameObject);
                    info.knockback = 3.5f; info.slowFactor = 0.5f; info.slowSeconds = 3f;
                    if (target.TryGetComponent(out Survival.HeroDesertNeeds dn)) { dn.ChangeTemperature(-0.25f); UIMessageEvent.Warn("Icy water knocks you off your feet. You're soaked and freezing!"); }
                    break;
                default:
                    info = DamageInfo.Simple(damage, DamageType.Physical, gameObject); info.knockback = 0.5f;
                    if (!hidden) CombatFx.Burst(transform.position + Vector3.up * 0.3f, 1.4f, new Color(0.8f, 0.8f, 0.85f), 0.35f);
                    break;
            }
            info.hitPoint = at;
            target.ApplyDamage(info);
        }
    }

    /// <summary>
    /// Temple lever or pressure plate: opens every locked door on the floor that waits for it, from afar,
    /// with the grinding of stone sliding into the wall.
    /// </summary>
    public class DoorLever : MonoBehaviour, IInteractable
    {
        public string keyId;
        public bool plate;
        public System.Action Used;
        bool used;

        public float InteractRange => 2.2f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !used;

        void Update()
        {
            if (used || !plate) return;
            var hero = Hero.Current;
            if (hero != null && PlayerInteraction.Distance(hero.transform.position, transform.position) <= 0.9f) Pull();
        }

        public void Interact(Hero hero) => Pull();

        void Pull()
        {
            if (used) return;
            used = true;
            Audio.AudioDirector.Play(Audio.SfxKind.Lever, 1f, plate ? 0.8f : 1f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 1f, 0.55f, transform.position);
            int opened = 0;
            foreach (var d in FindObjectsByType<LockedDoor>(FindObjectsSortMode.None))
                if (d != null && d.keyId == keyId) { d.Open(false); opened++; }
            UIMessageEvent.Show(plate ? "The plate sinks with a click. Somewhere, stone grinds as a wall slides open."
                                      : "You pull the lever. Somewhere, stone grinds as a wall slides open.", new Color(0.95f, 0.85f, 0.55f));
            var h = transform.Find("Handle");
            if (h != null) h.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            var p = transform.Find("Plate");
            if (p != null) p.localPosition += Vector3.down * 0.06f;
            Used?.Invoke();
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

    /// <summary>Lever on a wall (right-click to pull), or a pressure plate in the floor (step on it): opens a secret wall.</summary>
    public class Lever : MonoBehaviour, IInteractable
    {
        public SecretWall target;
        /// <summary>A plate: works when stepped on, and the wall it opens is somewhere further off.</summary>
        public bool plate;
        bool pulled;

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => !pulled;

        void Update()
        {
            if (!plate || pulled) return;
            var hero = Hero.Current;
            if (hero != null && hero.IsAlive && PlayerInteraction.Distance(hero.transform.position, transform.position) <= 0.8f) Interact(hero);
        }

        public void Interact(Hero hero)
        {
            if (pulled) return;
            pulled = true;
            var handle = transform.Find("Handle");
            if (handle != null) handle.localRotation = Quaternion.Euler(-50f, 0f, 0f);
            var p = transform.Find("Plate");
            if (p != null) p.localPosition += Vector3.down * 0.06f;
            Audio.AudioDirector.Play(Audio.SfxKind.Lever, 1f, plate ? 0.8f : 1f, transform.position);
            if (plate)
            {
                // the wall is out of sight: the grinding comes from over there
                UIMessageEvent.Show("The plate sinks with a click. Somewhere, stone grinds as a wall slides open.", new Color(0.95f, 0.85f, 0.55f));
                if (target != null) { Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 1f, 0.55f, target.transform.position); target.Reveal(false); }
                return;
            }
            if (target != null) target.Reveal(true);
            else UIMessageEvent.Show("The lever moves, but nothing seems to happen.");
        }
    }
}
