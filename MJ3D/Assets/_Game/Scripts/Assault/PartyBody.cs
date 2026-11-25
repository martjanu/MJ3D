using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Assault
{
    /// <summary>
    /// One of the four in the wardens' fight while the player isn't playing them (design §8): wears that one's model,
    /// keeps their health, goes for their best match (Ezra the knight, Nyx the archer, Vaelor the mage; the hero whichever
    /// is nearest) and fights on its own. The Three go down and get up again a few seconds later; the hero going down
    /// loses the fight (<see cref="WardensFight"/>). Switching swaps who wears this body and who wears the hero's.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable))]
    public class PartyBody : MonoBehaviour
    {
        public PartyMember identity;
        public const float DownSeconds = 8f;

        NavMeshAgent agent;
        Damageable body;
        GameObject look;
        float next, upAt = -1f;

        public Damageable Body => body != null ? body : (body = GetComponent<Damageable>());
        public bool Down => upAt > 0f;
        public float Health01 { get => Body.Health.Ratio; set => Body.Health.SetCurrent(Mathf.Max(1f, value * Body.Health.Max)); }
        public EnemyAI Target { get; set; }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = 4.2f; agent.stoppingDistance = 1.8f; agent.radius = 0.4f;
            Body.Configure(9000f, 0f, 40f, null, CreatureTag.None);
            Body.Friendly = true;
            Body.HealthFloor = 1f;
        }

        /// <summary>Wear <paramref name="m"/>'s model (the hero's own body for the hero).</summary>
        public void Dress(PartyMember m)
        {
            identity = m;
            if (look != null) Destroy(look);
            var src = m == PartyMember.Hero ? CharacterVisuals.Hero : Resources.Load<GameObject>("Visuals/" + PartyKit.Visual(m));
            if (src == null) return;
            look = Instantiate(src, transform);
            look.transform.localPosition = Vector3.zero;
            if (m == PartyMember.Hero) HeroLooks.Apply(look, HeroLooks.Current);
            foreach (var c in look.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var ca = GetComponent<CharacterAnimator>();
            var a = look.GetComponentInChildren<Animator>();
            if (ca != null && a != null) ca.Bind(a);
            name = "Party Body (" + m + ")";
        }

        public void Warp(Vector3 at)
        {
            if (NavMesh.SamplePosition(at, out var hit, 3f, NavMesh.AllAreas)) at = hit.position;
            transform.position = at;
            if (agent.enabled && agent.isOnNavMesh) agent.Warp(at);
        }

        void Update()
        {
            if (Cinematics.Cutscene.Active || !agent.enabled || !agent.isOnNavMesh) return;
            if (Down)
            {
                if (Time.time < upAt) return;
                upAt = -1f;
                Health01 = 0.5f;
                var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Revive");
                return;
            }
            if (Body.Health.Current <= Body.HealthFloor + 0.5f) { GoDown(); return; }
            var t = Target != null && !Target.IsDead ? Target : Nearest();
            if (t == null) { agent.ResetPath(); return; }
            float reach = identity == PartyMember.Vaelor ? 11f : identity == PartyMember.Nyx ? 2.2f : 2.6f;
            Vector3 to = t.transform.position - transform.position; to.y = 0f;
            if (to.magnitude > reach) { agent.SetDestination(t.transform.position); return; }
            agent.ResetPath();
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 0.4f);
            if (Time.time < next) return;
            next = Time.time + (identity == PartyMember.Ezra ? 1.6f : identity == PartyMember.Nyx ? 0.8f : identity == PartyMember.Vaelor ? 1.8f : 1.2f);
            var anim = GetComponentInChildren<Animator>(); if (anim != null) anim.SetTrigger("Attack");
            float dmg = WardensFight.BodyHit(identity);
            var info = DamageInfo.Simple(dmg, identity == PartyMember.Vaelor ? DamageType.Fire : DamageType.Physical, gameObject);
            if (identity == PartyMember.Vaelor) StartCoroutine(Bolt(t, info));
            else { t.Damageable.ApplyDamage(info); Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.5f, identity == PartyMember.Ezra ? 0.8f : 1.2f, transform.position); }
        }

        System.Collections.IEnumerator Bolt(EnemyAI t, DamageInfo info)
        {
            Vector3 at = transform.position + transform.right * 0.8f + Vector3.up * 1.6f;
            var portal = PortalCast.Open(at, transform.forward, PortalCast.Fire, 0.9f);
            yield return new WaitForSeconds(0.35f);
            if (t != null) yield return PortalCast.Bolt(at, t.transform, PortalCast.Fire);
            if (t != null && !t.IsDead) t.Damageable.ApplyDamage(info);
            PortalCast.Close(portal);
        }

        EnemyAI Nearest()
        {
            EnemyAI best = null; float bd = float.MaxValue;
            foreach (var e in EnemyAI.All) { if (e == null || e.IsDead) continue; float d = (e.transform.position - transform.position).sqrMagnitude; if (d < bd) { bd = d; best = e; } }
            return best;
        }

        public void GoDown()
        {
            if (Down) return;
            upAt = Time.time + DownSeconds;
            agent.ResetPath();
            var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Die");
            WardensFight.Current?.BodyDown(this);
        }

        public void StandUp() { upAt = -1f; var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Revive"); }
    }
}
