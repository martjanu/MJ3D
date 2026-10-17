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
            (inventory.WeaponDamageType == DamageType.Physical ? hero.Stats.Formulas.PhysicalMultiplier(hero.Stats.Get(Stat.Strength)) : 1f);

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
            if (d != null && d.IsAlive && !d.IsPlayer) target = d;
            else ClearTarget();   // clicked a corpse/chest/NPC: stop attacking
        }

        void HandleGroundClicked(Vector3 _) => ClearTarget();

        public void ClearTarget() { target = null; CancelSwing(); }

        void CancelSwing() => winding = false;

        void Update()
        {
            if (!hero.IsAlive || target == null) return;
            if (!target.IsAlive) { target = null; winding = false; return; }
            if (hero.Status.IsStunned) { winding = false; return; }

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
            }
        }

        void Strike()
        {
            var cfg = hero.Config;
            var info = DamageInfo.Simple(AttackDamage, inventory.WeaponDamageType, gameObject);
            info.critChance = hero.Stats.Get(Stat.CritChance);
            info.critMultiplier = cfg.critMultiplier;
            info.knockback = cfg.attackKnockback;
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
