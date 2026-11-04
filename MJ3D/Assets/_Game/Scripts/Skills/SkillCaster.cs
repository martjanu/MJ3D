using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Skills
{
    /// <summary>
    /// The hero's 4 skill slots (Q, W, E, R). Checks mana and cooldowns, aims at the mouse cursor,
    /// runs the cast time (interrupted by stun) and then fires the effect.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class SkillCaster : MonoBehaviour
    {
        public const int SlotCount = 4;

        [SerializeField] SkillDefinition[] slots = new SkillDefinition[SlotCount];
        [SerializeField] Camera cam;
        [SerializeField, Range(90f, 3000f)] float turnSpeed = 1500f;

        readonly float[] cooldownUntil = new float[SlotCount];
        readonly System.Collections.Generic.List<SkillDefinition> learned = new System.Collections.Generic.List<SkillDefinition>();
        Hero hero;
        int castingSlot = -1;
        float castEnd;
        Vector3 castPoint;

        public bool IsCasting => castingSlot >= 0;
        public int CastingSlot => castingSlot;
        public float CastProgress01 => IsCasting && slots[castingSlot].castTime > 0f
            ? 1f - Mathf.Clamp01((castEnd - Time.time) / slots[castingSlot].castTime) : 0f;

        /// <summary>Raised with (slot, reason) when a cast is refused: "mana", "cooldown".</summary>
        public event System.Action<int, string> CastFailed;
        /// <summary>A skill was cast (mana spent): the body's cast move (<see cref="Player.CharacterAnimator"/>).</summary>
        public event System.Action<SkillDefinition> Casting;

        void Awake()
        {
            hero = GetComponent<Hero>();
            if (cam == null) cam = Camera.main;
            if (slots == null || slots.Length != SlotCount) System.Array.Resize(ref slots, SlotCount);
            foreach (var s in slots) Learn(s);   // the starting spells count as known
        }

        void OnEnable() => hero.Status.Interrupted += Interrupt;
        void OnDisable() => hero.Status.Interrupted -= Interrupt;

        public SkillDefinition GetSlot(int i) => slots[i];

        /// <summary>Every spell the hero knows (from skill books and the start), in learning order.</summary>
        public System.Collections.Generic.IReadOnlyList<SkillDefinition> Learned => learned;
        public bool Knows(SkillDefinition s) => s != null && learned.Contains(s);
        public void Learn(SkillDefinition s) { if (s != null && !learned.Contains(s)) learned.Add(s); }

        /// <summary>Chapter 0 starts him knowing nothing: the slots and the book of known spells emptied.</summary>
        public void ForgetAll()
        {
            learned.Clear();
            for (int i = 0; i < SlotCount; i++) SetSlot(i, null);
        }

        /// <summary>Loading a save: the known spells (slotted ones are always known).</summary>
        public void RestoreLearned(System.Collections.Generic.IEnumerable<SkillDefinition> skills)
        {
            learned.Clear();
            if (skills != null) foreach (var s in skills) Learn(s);
            foreach (var s in slots) Learn(s);
        }

        /// <summary>Spellbook: put a known spell on a slot (moves it if it sits on another slot). Null clears the slot.</summary>
        public bool Assign(int slot, SkillDefinition s)
        {
            if (slot < 0 || slot >= SlotCount || (s != null && !Knows(s)) || IsCasting) return false;
            if (s != null) for (int i = 0; i < SlotCount; i++) if (i != slot && slots[i] == s) SetSlot(i, null);
            SetSlot(slot, s);
            return true;
        }

        /// <summary>Equip a skill (only allowed in town by the spellbook screen later).</summary>
        public void SetSlot(int i, SkillDefinition skill) { slots[i] = skill; cooldownUntil[i] = 0f; }

        public float CooldownRemaining(int i) => Mathf.Max(0f, cooldownUntil[i] - Time.time);

        public float Cooldown01(int i)
        {
            var s = slots[i];
            if (s == null || s.cooldown <= 0f) return 0f;
            return Mathf.Clamp01(CooldownRemaining(i) / s.cooldown);
        }

        void Interrupt() => castingSlot = -1;

        void Update()
        {
            if (!hero.IsAlive) { castingSlot = -1; return; }

            if (castingSlot >= 0)
            {
                if (hero.Status.CantAct) { castingSlot = -1; return; }
                Face(castPoint - transform.position);
                if (Time.time >= castEnd)
                {
                    var s = slots[castingSlot];
                    castingSlot = -1;
                    SkillEffects.Execute(s, hero, castPoint);
                }
                return;
            }

            for (int i = 0; i < SlotCount; i++)
                if (GameInput.SkillPressed(i)) { TryCast(i); break; }
        }

        /// <summary>When set, no skill can be cast and this is why (Chapter V's chase: run, don't fight). Null = free.</summary>
        public static string LockedReason { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetLock() => LockedReason = null;

        public bool TryCast(int i) => TryCast(i, AimPoint());

        /// <summary>Cast slot <paramref name="i"/> at a world point (also used by tests).</summary>
        public bool TryCast(int i, Vector3 aim)
        {
            if (!string.IsNullOrEmpty(LockedReason)) { Core.UIMessageEvent.Warn(LockedReason); return false; }
            var s = slots[i];
            if (s == null || castingSlot >= 0 || hero.Status.CantAct) return false;
            if (Time.time < cooldownUntil[i]) { CastFailed?.Invoke(i, "cooldown"); return false; }
            string why = SkillEffects.CantCast(s, hero, aim);
            if (why != null) { Core.UIMessageEvent.Warn(why); return false; }
            if (!hero.Mana.Spend(s.manaCost)) { CastFailed?.Invoke(i, "mana"); return false; }
            var inv = hero.GetComponent<HeroInventory>();
            if (inv != null) inv.OnManaSpent(s.manaCost);

            cooldownUntil[i] = Time.time + Mathf.Max(s.cooldown, 0.5f);   // nothing casts faster than twice a second
            castPoint = aim;
            hero.Movement.Stop();
            if (TryGetComponent(out PlayerCombat combat)) combat.ClearTarget();
            Casting?.Invoke(s);

            if (s.castTime > 0f)
            {
                castingSlot = i; castEnd = Time.time + s.castTime;
                VFX.SpellVfx.CastCharge(transform, s.element, s.castTime);
            }
            else SkillEffects.Execute(s, hero, aim);
            return true;
        }

        Vector3 AimPoint()
        {
            if (cam == null) return transform.position + transform.forward * 5f;
            var ray = GameInput.MouseRay(cam);
            if (Physics.Raycast(ray, out var hit, 200f, Layers.GroundMask | Layers.EnemyMask, QueryTriggerInteraction.Ignore))
                return hit.point;
            var plane = new Plane(Vector3.up, transform.position);
            return plane.Raycast(ray, out float enter) ? ray.GetPoint(enter) : transform.position + transform.forward * 5f;
        }

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }
    }
}
