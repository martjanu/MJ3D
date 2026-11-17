using System.Collections.Generic;
using Ashvale.Combat;
using Ashvale.Items;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Player
{
    /// <summary>
    /// Drives a character's Animator from the NavMeshAgent (or, without one, from how fast it moves) and the owner's
    /// events. Works for the hero, townsfolk, cutscene actors and humanoid enemies.
    /// - Walk below <see cref="RunFrom"/> m/s, run above it, each clip played as fast as the body moves (MoveScale), so
    ///   the feet stay planted.
    /// - Attacks use the clip the weapon calls for (AttackKind: a blade, a dagger, a two-hander, a spear, a staff, a bow).
    /// - A flinch when hurt; casting, using an item and picking up for the hero; getting up off the ground on Revive.
    /// Controllers without a parameter (the Chapter IV rigs, the Kenney mini-figures) are simply left out of it.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        /// <summary>Speeds (m/s) where the controller starts walking and starts running (KayKitAnimations reads them).</summary>
        public const float WalkFrom = 0.15f, RunFrom = 1.8f;
        // the KayKit clips' own ground speed for a body of world scale 1 (measured: 0.62 and 3.10 m/s at 0.87)
        const float WalkClipSpeed = 0.713f, RunClipSpeed = 3.56f;

        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int MoveScaleId = Animator.StringToHash("MoveScale");
        static readonly int AttackKindId = Animator.StringToHash("AttackKind");
        static readonly int AttackId = Animator.StringToHash("Attack");
        static readonly int DieId = Animator.StringToHash("Die");
        static readonly int ReviveId = Animator.StringToHash("Revive");
        static readonly int StandId = Animator.StringToHash("Stand");
        static readonly int InteractId = Animator.StringToHash("Interact");
        static readonly int HitId = Animator.StringToHash("Hit");
        static readonly int CastId = Animator.StringToHash("Cast");
        static readonly int CastLongId = Animator.StringToHash("CastLong");
        static readonly int UseItemId = Animator.StringToHash("UseItem");
        static readonly int PickUpId = Animator.StringToHash("PickUp");

        Animator animator;
        NavMeshAgent agent;
        Hero hero;
        PlayerCombat combat;
        AI.EnemyAI enemy;
        Damageable damageable;
        HeroInventory inv;
        Skills.SkillCaster caster;
        bool wasDead;
        Vector3 prevPosition;
        Transform prevParent;
        float moveScale = 1f, nextFlinch;
        int staleRevive, staleStand;
        RuntimeAnimatorController knownController;
        readonly HashSet<int> has = new HashSet<int>();

        public Animator Animator => animator;

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            agent = GetComponent<NavMeshAgent>();
            hero = GetComponent<Hero>();
            combat = GetComponent<PlayerCombat>();
            enemy = GetComponent<AI.EnemyAI>();
            inv = GetComponent<HeroInventory>();
            caster = GetComponent<Skills.SkillCaster>();
            prevParent = transform.parent;
            prevPosition = prevParent != null ? prevParent.InverseTransformPoint(transform.position) : transform.position;
        }

        void OnEnable()
        {
            if (hero != null) { hero.Died += OnDied; hero.Revived += OnRevived; }
            if (combat != null) combat.Swung += OnSwung;
            if (enemy != null) { enemy.Damageable.Died += OnDied; enemy.WindUpStarted += OnSwung; }
            damageable = hero != null ? hero.Damageable : enemy != null ? enemy.Damageable : GetComponent<Damageable>();
            if (damageable != null) damageable.Damaged += OnDamaged;
            if (inv != null) { inv.Changed += OnGearChanged; inv.Consumed += OnConsumed; }
            if (caster != null) caster.Casting += OnCasting;
        }

        void OnDisable()
        {
            if (hero != null) { hero.Died -= OnDied; hero.Revived -= OnRevived; }
            if (combat != null) combat.Swung -= OnSwung;
            if (enemy != null) { enemy.Damageable.Died -= OnDied; enemy.WindUpStarted -= OnSwung; }
            if (damageable != null) damageable.Damaged -= OnDamaged;
            if (inv != null) { inv.Changed -= OnGearChanged; inv.Consumed -= OnConsumed; }
            if (caster != null) caster.Casting -= OnCasting;
        }

        void Start() => OnGearChanged();

        public void Bind(Animator a) { animator = a; knownController = null; }

        bool Has(int id)
        {
            if (animator == null) return false;
            if (animator.runtimeAnimatorController != knownController)
            {
                knownController = animator.runtimeAnimatorController;
                has.Clear();
                if (knownController != null) foreach (var p in animator.parameters) has.Add(p.nameHash);
            }
            return has.Contains(id);
        }

        void Fire(int id) { if (Has(id)) animator.SetTrigger(id); }

        void Update()
        {
            if (animator == null) return;
            float speed;
            if (agent != null && agent.enabled && agent.isOnNavMesh) { speed = agent.velocity.magnitude; prevParent = transform.parent; prevPosition = prevParent != null ? prevParent.InverseTransformPoint(transform.position) : transform.position; }
            else
            {
                // measured against whatever carries it (an actor standing on a ship that sails on is standing still)
                var par = transform.parent;
                Vector3 now = par != null ? par.InverseTransformPoint(transform.position) : transform.position;
                if (par != prevParent) { prevParent = par; prevPosition = now; }
                Vector3 moved = now - prevPosition;
                if (par != null) moved = par.TransformVector(moved);
                moved.y = 0f;
                speed = moved.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
                prevPosition = now;
            }
            animator.SetFloat(SpeedId, speed);
            if (Has(MoveScaleId))
            {
                // the clip at the pace the body moves, so a foot on the ground stays where it is
                float body = Mathf.Max(0.05f, animator.transform.lossyScale.y);
                float target = speed < RunFrom ? Mathf.Clamp(speed / (WalkClipSpeed * body), 0.6f, 2.4f)
                                               : Mathf.Clamp(speed / (RunClipSpeed * body), 0.7f, 1.7f);
                if (speed < WalkFrom) target = 1f;
                moveScale = Mathf.MoveTowards(moveScale, target, Time.deltaTime * 6f);
                animator.SetFloat(MoveScaleId, moveScale);
            }
            ClearStale();
        }

        /// <summary>A Revive or Stand nobody could use (set while standing) would fire the next time he goes down or sits.</summary>
        void ClearStale()
        {
            if (animator.IsInTransition(0)) return;
            var st = animator.GetCurrentAnimatorStateInfo(0);
            bool down = st.IsName("Die") || st.IsName("DieB") || st.IsName("LieDown") || st.IsName("Lie");
            bool seated = st.IsName("Sit") || st.IsName("SitDown") || st.IsName("SitFloor") || st.IsName("FloorDown");
            if (Has(ReviveId)) { staleRevive = animator.GetBool(ReviveId) && !down ? staleRevive + 1 : 0; if (staleRevive > 10) { animator.ResetTrigger(ReviveId); staleRevive = 0; } }
            if (Has(StandId)) { staleStand = animator.GetBool(StandId) && !seated ? staleStand + 1 : 0; if (staleStand > 10) { animator.ResetTrigger(StandId); staleStand = 0; } }
        }

        void OnSwung() { if (animator != null) animator.SetTrigger(AttackId); }
        /// <summary>A blow outside a fight with what's in his hands, bare fists too (smashing the mine's woodwork, 2026-11-18).</summary>
        public void Strike() => OnSwung();
        public void Interact() => Fire(InteractId);
        /// <summary>One stroke of a tool, outside a fight (an axe into a tree or a log, a pick into a vein): the rig's own
        /// "Chop" move (KayKit's overhead chop, about a second, the blow landing near <see cref="ChopLands"/>), or an
        /// attack swing on a body without it.</summary>
        public void Swing() { if (animator == null) return; if (Has(ChopId)) animator.SetTrigger(ChopId); else if (Has(AttackId)) animator.SetTrigger(AttackId); }
        static readonly int ChopId = Animator.StringToHash("Chop");
        /// <summary>Seconds from <see cref="Swing"/> to the blow, and the whole stroke.</summary>
        public const float ChopLands = 0.45f, ChopSeconds = 1.0f;
        /// <summary>Knocked out (Chapter VII): down as if dead, still alive; <see cref="GetUp"/> brings him back up.</summary>
        public void KnockDown() { if (animator != null) { animator.ResetTrigger(ReviveId); animator.SetTrigger(DieId); } }
        public void GetUp() { if (animator != null) { animator.ResetTrigger(DieId); animator.SetTrigger(ReviveId); } }

        /// <summary>The hero uses something he walked up to: bends down for what lies on the ground, reaches out for the rest,
        /// and does nothing for people, doors and stairs.</summary>
        public void UseThing(object thing)
        {
            if (thing == null) return;
            string kind = thing.GetType().Name;
            if (NoMove.Contains(kind)) return;
            Fire(Low.Contains(kind) ? PickUpId : InteractId);
        }

        static readonly HashSet<string> NoMove = new HashSet<string>
        {
            "NpcBrain", "SmallTalk", "Doorway", "Stairs", "StairWay", "FogStairs", "ClimbPoint", "SealedEntrance", "MineEntrance",
            "WaterfallExit", "FinalDescent", "ServicePoint", "HidingPlace", "PlankCrossing", "SquareGate", "KeepPoint", "FoldPoint",
            "JungleCamp", "WildwoodCover", "RoadCart", "FishingSpot", "FellableTree", "ChoppingBlock", "OreVein", "MountainSpring",
        };
        static readonly HashSet<string> Low = new HashSet<string>
        {
            "Corpse", "CanopyPickup", "KeyPickup", "GlassPickup", "FoundItem", "PitFloorItem", "StickPile", "JungleFind", "PitBody",
            "HollowTrace", "TrackTrail", "PitFish", "GroundLantern", "PlacedLight", "MadeCampfire", "WildwoodCampfire", "LogPickup", "VillageBrazier",
        };

        void OnDamaged(DamageResult r, DamageInfo info)
        {
            if (animator == null || r.killed || r.immune || r.final <= 0f || Time.time < nextFlinch || !Has(HitId)) return;
            if (animator.IsInTransition(0)) return;
            var st = animator.GetCurrentAnimatorStateInfo(0);
            if (!(st.IsName("Idle") || st.IsName("Walk") || st.IsName("Run"))) return;   // not in the middle of a swing, a cast or a fall
            nextFlinch = Time.time + 0.9f;
            animator.SetTrigger(HitId);
        }

        void OnCasting(Skills.SkillDefinition s)
        {
            if (s == null) return;
            if (s.castTime >= 0.9f && Has(CastLongId)) animator.SetTrigger(CastLongId); else Fire(CastId);
        }

        void OnConsumed(ItemDefinition d) => Fire(UseItemId);

        void OnGearChanged()
        {
            if (inv == null || animator == null || !Has(AttackKindId)) return;
            var w = inv.Gear != null && inv.Gear.Weapon != null ? inv.Gear.Weapon.Definition : null;
            animator.SetInteger(AttackKindId, (int)AttackKindFor(w));
        }

        /// <summary>The attack a weapon calls for; matches the controller's Attack1…Attack7 states (0 = the character's own).</summary>
        public enum AttackKind { Own = 0, Blade = 1, Dagger = 2, TwoHanded = 3, Spear = 4, Staff = 5, Bow = 6, DualBlades = 7 }

        public static AttackKind AttackKindFor(ItemDefinition w)
        {
            if (w == null || w.category != ItemCategory.Weapon) return AttackKind.Own;
            string id = w.id ?? "";
            if (w.fishingRod) return AttackKind.Own;
            if (id.Contains("bow") || id.Contains("sling")) return AttackKind.Bow;
            if (id.Contains("staff") || id.Contains("wand") || id.Contains("sceptre")) return AttackKind.Staff;
            if (id.Contains("spear") || id.Contains("harpoon") || id.Contains("boathook") || id.Contains("pike") || id.Contains("trident") || id.Contains("halberd")) return AttackKind.Spear;
            if (w.twoHanded || id.Contains("warhammer") || id.Contains("maul") || id.Contains("greatsword") || id.Contains("greataxe")) return AttackKind.TwoHanded;
            if (id.Contains("dagger") || id.Contains("knife") || id.Contains("rondel") || id.Contains("stiletto")) return AttackKind.Dagger;
            return AttackKind.Blade;
        }

        void OnDied()
        {
            if (animator == null) return;
            wasDead = true;
            animator.SetTrigger(DieId);
        }

        void OnRevived()
        {
            if (animator == null || !wasDead) return;
            wasDead = false;
            animator.SetTrigger(ReviveId);
        }
    }
}
