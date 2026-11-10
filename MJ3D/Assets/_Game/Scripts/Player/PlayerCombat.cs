using Ashvale.Combat;
using Ashvale.Stats;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>
    /// Basic attack: right-click an enemy, the hero walks into range and attacks on a timer.
    /// Numbers come from the equipped weapon (or fists) scaled by stats: Strength raises damage,
    /// Dexterity raises attack speed and crit. Each swing has a short wind-up (cancelled by stun),
    /// costs stamina and wears the weapon. Right-clicking the ground cancels the target.
    /// </summary>
    [RequireComponent(typeof(Hero), typeof(HeroInventory))]
    public class PlayerCombat : MonoBehaviour
    {
        [Tooltip("Seconds between path refreshes while chasing a target.")]
        [SerializeField, Range(0.05f, 0.5f)] float chaseRepath = 0.15f;
        [SerializeField, Range(90f, 2000f)] float turnSpeed = 900f;

        Hero hero;
        HeroInventory inventory;
        Damageable target;
        bool winding;
        float windupEnd, nextAttack, nextRepath;

        public Damageable Target => target;
        public bool IsAttacking => winding;
        /// <summary>Raised when a swing starts (for the animator / sounds).</summary>
        public event System.Action Swung;

        /// <summary>Damage of one basic hit before variance, crit and the target's defenses.</summary>
        public float AttackDamage =>
            (inventory.WeaponDamage + hero.Stats.Get(Stat.AttackDamage)) *
            // a role weapon scales with its role's attribute: maces/spears Strength, blades Dexterity, staffs Intelligence
            hero.Stats.Formulas.PhysicalMultiplier(hero.Stats.Get(inventory.WeaponStat));

        /// <summary>Crit chance of a basic hit: base + Rogue blades add more per Dexterity.</summary>
        public float CritChance
        {
            get
            {
                float c = hero.Stats.Get(Stat.CritChance);
                if (inventory.WeaponRole == Items.GearRole.Rogue)
                    c += hero.Stats.Formulas.bladeCritPerDexterity * Mathf.Max(0f, hero.Stats.Get(Stat.Dexterity) - 5f);
                return Mathf.Clamp(c, 0f, 0.75f);
            }
        }

        /// <summary>Seconds between swings after attack speed.</summary>
        public float AttackInterval => inventory.WeaponInterval / hero.Stats.Get(Stat.AttackSpeed);

        void Awake()
        {
            hero = GetComponent<Hero>();
            inventory = GetComponent<HeroInventory>();
        }

        void OnEnable()
        {
            hero.Movement.OnTargetClicked += HandleTargetClicked;
            hero.Movement.OnGroundClicked += HandleGroundClicked;
            hero.Status.Interrupted += CancelSwing;
        }

        void OnDisable()
        {
            hero.Movement.OnTargetClicked -= HandleTargetClicked;
            hero.Movement.OnGroundClicked -= HandleGroundClicked;
            hero.Status.Interrupted -= CancelSwing;
        }

        void HandleTargetClicked(Collider c)
        {
            var d = c.GetComponentInParent<Damageable>();
            // someone alive who can be searched (a man knocked out cold, Chapter VII): the click goes through his pockets;
            // it's a blow only once there's nothing left on him
            if (d != null && d.IsAlive && d.TryGetComponent(out Interaction.Corpse pockets) && !pockets.IsEmpty) { ClearTarget(); return; }
            if (d != null && d.IsAlive && !d.IsPlayer && !d.Friendly) target = d;
            else ClearTarget();   // clicked a corpse/chest/NPC: stop attacking
        }

        void HandleGroundClicked(Vector3 _) => ClearTarget();

        public void ClearTarget() { target = null; CancelSwing(); }

        void CancelSwing() => winding = false;

        void Update()
        {
            if (!hero.IsAlive || target == null) return;
            if (!target.IsAlive) { target = null; winding = false; return; }
            if (hero.Status.CantAct) { winding = false; return; }

            var cfg = hero.Config;
            Vector3 to = target.transform.position - transform.position; to.y = 0f;
            float reach = inventory.WeaponRange + target.Radius + hero.Movement.Agent.radius;
            float dist = to.magnitude;

            if (winding)
            {
                Face(to);
                if (Time.time >= windupEnd)
                {
                    winding = false;
                    nextAttack = Time.time + AttackInterval;
                    if (dist <= reach + 0.5f) Strike();
                }
                return;
            }

            if (dist > reach)
            {
                if (Time.time >= nextRepath)
                {
                    nextRepath = Time.time + chaseRepath;
                    hero.Movement.MoveTo(target.transform.position);
                }
                return;
            }

            if (hero.Movement.Agent.hasPath) hero.Movement.Stop();
            Face(to);
            if (Time.time >= nextAttack && hero.Stamina.Spend(cfg.attackStaminaCost))
            {
                winding = true;
                windupEnd = Time.time + cfg.attackWindup / Mathf.Max(0.5f, hero.Stats.Get(Stat.AttackSpeed));
                Swung?.Invoke();
                Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.5f, Random.Range(0.92f, 1.08f), transform.position);
            }
        }

        void Strike()
        {
            var cfg = hero.Config;
            var info = DamageInfo.Simple(AttackDamage, inventory.WeaponDamageType, gameObject);
            info.critChance = CritChance;
            info.critMultiplier = cfg.critMultiplier;
            info.knockback = cfg.attackKnockback;
            // a blade that opens wounds (Chapter VI's glass knife): now and then the blow bleeds
            var wd = inventory.Gear != null && inventory.Gear.Weapon != null ? inventory.Gear.Weapon.Definition : null;
            if (wd != null && wd.bleedChance > 0f && Random.value < wd.bleedChance) { info.poisonPerSecond = wd.bleedPerSecond; info.poisonSeconds = wd.bleedSeconds; }
            var r = target.ApplyDamage(info);
            if (!r.immune) inventory.OnWeaponHit();
            if (r.crit && CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.15f);
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            var want = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
        }
    }
}
