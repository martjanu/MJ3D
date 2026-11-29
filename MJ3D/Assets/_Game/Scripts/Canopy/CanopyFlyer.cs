using System.Collections;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Canopy
{
    /// <summary>
    /// A giant bird of the canopy (Chapter X; the user, 2026-11-27: "the giant birds needn't be on the NavMesh, they can fly
    /// in from anywhere; if one dies over the NavMesh I can take the loot, if not it falls"). It takes the creature off its
    /// NavMesh agent and flies: it wanders from tree to tree high over the branches, swoops on the hero when it sees him,
    /// strikes and hangs there a moment (the hero's window to hit back), then climbs away and comes round again. Killed
    /// over a deck or a branch it drops onto it, a corpse with its loot; killed over a gap it tumbles into the depths and
    /// the loot is lost.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class CanopyFlyer : MonoBehaviour
    {
        enum Mode { Roam, Dive, Hover, Climb, Falling }

        /// <summary>How far round the camp it roams, and between which heights.</summary>
        const float RoamRadius = 75f, LowY = CanopyMap.MidY + 10f, HighY = CanopyMap.DeckY + 20f;
        const float CruiseSpeed = 9f, DiveSpeed = 15f, ClimbSpeed = 11f, SightRange = 32f, LeaveRange = 70f;
        const float HoverSeconds = 1.3f, ClimbSeconds = 2.6f, StrikeReach = 2.6f;
        /// <summary>The longest drop onto something walkable that still keeps the body (and its loot).</summary>
        const float Landing = 6f;

        EnemyAI ai;
        Damageable body;
        Mode mode = Mode.Roam;
        Vector3 goal, velocity;
        float modeEnd, nextStrike;
        bool struck;

        /// <summary>Make <paramref name="e"/> a flyer, starting from a point high over the camp's edge.</summary>
        public static CanopyFlyer Take(EnemyAI e)
        {
            var f = e.GetComponent<CanopyFlyer>() ?? e.gameObject.AddComponent<CanopyFlyer>();
            float a = Random.Range(0f, Mathf.PI * 2f);
            e.transform.position = new Vector3(Mathf.Sin(a) * RoamRadius, Random.Range(CanopyMap.DeckY + 8f, HighY), Mathf.Cos(a) * RoamRadius);
            return f;
        }

        void Awake()
        {
            ai = GetComponent<EnemyAI>();
            body = GetComponent<Damageable>();
            if (TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
            ai.SkillBusy = true;   // its own walking AI stands aside (it stays in EnemyAI.All, so it can be targeted);
                                   // its death, loot and XP still run through EnemyAI's own handlers
            body.Died += OnDied;
            body.Damaged += OnDamaged;
            PickRoamGoal();
        }

        void OnDestroy()
        {
            if (body == null) return;
            body.Died -= OnDied;
            body.Damaged -= OnDamaged;
        }

        void PickRoamGoal()
        {
            Vector2 c = Random.insideUnitCircle * RoamRadius;
            goal = new Vector3(c.x, Random.Range(LowY, HighY), c.y);
        }

        void OnDamaged(DamageResult r, DamageInfo info)
        {
            if (mode == Mode.Roam && body.IsAlive) { mode = Mode.Dive; struck = false; }   // hit from afar: it comes for him
        }

        void Update()
        {
            if (mode == Mode.Falling || !body.IsAlive) return;
            var hero = Hero.Current;
            bool held = Cinematics.Cutscene.Active || FireNight.Running || hero == null || !hero.IsAlive;
            Vector3 target = hero != null ? hero.transform.position + Vector3.up * 1.1f : goal;
            float toHero = hero != null ? Vector3.Distance(transform.position, target) : float.MaxValue;
            if (held && mode != Mode.Roam) mode = Mode.Roam;

            switch (mode)
            {
                case Mode.Roam:
                    Steer(goal, CruiseSpeed, 1.6f);
                    if ((goal - transform.position).sqrMagnitude < 16f) PickRoamGoal();
                    if (!held && toHero < SightRange && Time.time >= nextStrike) { mode = Mode.Dive; struck = false; }
                    break;
                case Mode.Dive:
                    if (toHero > LeaveRange) { mode = Mode.Roam; PickRoamGoal(); break; }
                    Steer(target, DiveSpeed, 4f);
                    if (toHero < StrikeReach) { mode = Mode.Hover; modeEnd = Time.time + HoverSeconds; velocity = Vector3.zero; }
                    break;
                case Mode.Hover:
                    // it beats its wings in his face: one strike half-way through, then it lifts off
                    Face(target - transform.position);
                    transform.position += (target + Vector3.up * 0.6f - transform.position) * Mathf.Min(1f, Time.deltaTime * 3f);
                    if (!struck && Time.time >= modeEnd - HoverSeconds * 0.5f) { struck = true; Strike(hero); }
                    if (Time.time >= modeEnd)
                    {
                        mode = Mode.Climb; modeEnd = Time.time + ClimbSeconds;
                        nextStrike = Time.time + ai.Definition.attackCooldown + ClimbSeconds;
                        Vector3 away = transform.position - target; away.y = 0f;
                        if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                        away.y = 0f;
                        goal = transform.position + away.normalized * 22f + Vector3.up * 14f;
                    }
                    break;
                case Mode.Climb:
                    Steer(goal, ClimbSpeed, 2.5f);
                    if (Time.time >= modeEnd) mode = toHero < SightRange && Time.time >= nextStrike ? Mode.Dive : Mode.Roam;
                    break;
            }
        }

        void Steer(Vector3 to, float speed, float turn)
        {
            Vector3 want = (to - transform.position).normalized * speed;
            velocity = Vector3.Lerp(velocity, want, Mathf.Min(1f, Time.deltaTime * turn));
            transform.position += velocity * Time.deltaTime;
            Face(velocity);
        }

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 360f * Time.deltaTime);
        }

        void Strike(Hero hero)
        {
            if (hero == null || !hero.IsAlive) return;
            var def = ai.Definition;
            if (Vector3.Distance(transform.position, hero.transform.position) > StrikeReach + 1.5f) return;
            var info = DamageInfo.Simple(def.attackDamage * EnemyAI.GlobalDamageMultiplier * ai.DamageShare, def.attackType, gameObject);
            info.knockback = def.knockback;
            hero.Damageable.ApplyDamage(info);
        }

        void OnDied()
        {
            mode = Mode.Falling;
            StartCoroutine(Fall());
        }

        /// <summary>Onto the deck or branch below it, with its loot; or, over a gap, down into the depths and gone.</summary>
        IEnumerator Fall()
        {
            Vector3 from = transform.position;
            NavMeshHit nav = default;
            bool landed = Physics.Raycast(from + Vector3.up * 0.5f, Vector3.down, out var hit, Landing + 0.5f, Layers.GroundMask, QueryTriggerInteraction.Ignore)
                          && NavMesh.SamplePosition(hit.point, out nav, 1.2f, NavMesh.AllAreas);
            Vector3 land = landed ? nav.position : from + Vector3.down * 400f;
            if (!landed) UIMessageEvent.Show("The " + ai.Definition.displayName.ToLowerInvariant() + " tumbles into the depths, and whatever it carried with it.", new Color(0.85f, 0.85f, 0.75f));
            float v = 0f, t = 0f;
            while (transform.position.y > land.y + 0.01f && t < 6f)
            {
                t += Time.deltaTime; v += 20f * Time.deltaTime;
                transform.position = Vector3.MoveTowards(transform.position, land, v * Time.deltaTime);
                yield return null;
            }
            if (!landed) Destroy(gameObject);   // else it lies where it fell: the corpse (and its loot) is there to take
        }
    }
}
