using Ashvale.AI;
using Ashvale.Assault;
using Ashvale.Combat;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Throne
{
    /// <summary>
    /// Ezra or Nyx fighting beside the hero in Chapter XII (the gardens, the Great Hall, the Throne Hall; design: "The
    /// Three must be clever: they dodge attacks and they attack"). The player controls only the hero. Each one picks a
    /// target (the one aimed at it, else the nearest), steps out of any telegraph on the ground before it lands, and hits
    /// for a share of the target's health (so the same two read right against a guard and a shadow boss). They go down
    /// and get up again a few seconds later; they never die. Ezra: heavy, slow blows; Nyx: quick cuts, and she steps
    /// round behind what she fights. Between fights they follow the hero.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Damageable))]
    public class KeepAlly : MonoBehaviour
    {
        public PartyMember identity;
        public const float DownSeconds = 9f;
        /// <summary>A blow, as a share of the target's maximum health (Ezra's slow and heavy, Nyx's quick and light).</summary>
        public static float HitShare(PartyMember m) => m == PartyMember.Ezra ? 0.011f : 0.0065f;
        public static float HitEvery(PartyMember m) => m == PartyMember.Ezra ? 1.6f : 0.8f;

        public static readonly System.Collections.Generic.List<KeepAlly> All = new System.Collections.Generic.List<KeepAlly>();

        NavMeshAgent agent;
        Damageable body;
        float next, upAt = -1f, dodgeUntil, nextLook;
        GameObject look;

        public Damageable Body => body != null ? body : (body = GetComponent<Damageable>());
        public bool Down => upAt > 0f;
        /// <summary>Who it goes for (set by the fight; null: the nearest enemy).</summary>
        public EnemyAI Target { get; set; }
        /// <summary>Hold still (a cutscene's hand on it, or the floors where they fight their own duels off screen).</summary>
        public bool Held { get; set; }

        public static KeepAlly Spawn(PartyMember who, Vector3 at, Transform parent)
        {
            var go = new GameObject(who == PartyMember.Ezra ? "Ezra" : "Nyx");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f; agent.height = 1.8f;
            go.AddComponent<Damageable>();
            go.AddComponent<CharacterAnimator>();
            var col = go.AddComponent<CapsuleCollider>(); col.height = 1.8f; col.radius = 0.4f; col.center = Vector3.up * 0.9f;
            var a = go.AddComponent<KeepAlly>();
            a.identity = who;
            a.Dress(who == PartyMember.Ezra ? ThroneLooks.Ezra : ThroneLooks.Nyx);
            a.Warp(at);
            return a;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = 4.4f; agent.acceleration = 14f; agent.stoppingDistance = 1.6f;
            Body.Configure(12000f, 0f, 40f, null, CreatureTag.None);
            Body.Friendly = true;
            Body.HealthFloor = 1f;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>Wear a model by name from Resources/Visuals (Nyx's scarred face after "The Opening").</summary>
        public void Dress(string visual)
        {
            if (look != null) Destroy(look);
            var src = Resources.Load<GameObject>("Visuals/" + visual);
            if (src == null) return;
            look = Instantiate(src, transform);
            look.transform.localPosition = Vector3.zero; look.transform.localRotation = Quaternion.identity;
            foreach (var c in look.GetComponentsInChildren<Collider>(true)) Destroy(c);
            KayKitRig.Ensure(look);
            var ca = GetComponent<CharacterAnimator>();
            var an = look.GetComponentInChildren<Animator>();
            if (ca != null && an != null) ca.Bind(an);
        }

        public void Warp(Vector3 at)
        {
            if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
            transform.position = at;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(at);
        }

        public void Heal() { upAt = -1f; Body.Health.SetCurrent(Body.Health.Max); var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Revive"); }

        void Update()
        {
            if (Cinematics.Cutscene.Active || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (Held) { if (agent.hasPath) agent.ResetPath(); return; }
            if (Down)
            {
                if (Time.time < upAt) return;
                upAt = -1f;
                Body.Health.SetCurrent(Body.Health.Max * 0.5f);
                var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Revive");
                return;
            }
            if (Body.Health.Current <= Body.HealthFloor + 0.5f) { GoDown(); return; }

            // clever: step out of whatever is marked on the ground under them
            if (Time.time < dodgeUntil) return;
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.15f;
                foreach (var t in TelegraphAnim.Live)
                {
                    if (t == null || !t.Covers(transform.position, 0.6f)) continue;
                    var outAt = t.WayOut(transform.position, 1.6f);
                    if (NavMesh.SamplePosition(outAt, out var hit, 3f, NavMesh.AllAreas))
                    {
                        agent.speed = 7f;
                        agent.SetDestination(hit.position);
                        dodgeUntil = Time.time + 0.7f;
                        Invoke(nameof(Walk), 0.7f);
                        return;
                    }
                }
            }

            var target = Target != null && !Target.IsDead ? Target : Nearest(18f);
            if (target == null) { Follow(); return; }
            float reach = identity == PartyMember.Ezra ? 2.6f : 2.1f;
            Vector3 where = target.transform.position;
            float size = Mathf.Max(1f, target.transform.localScale.x);
            reach += 0.6f * (size - 1f);
            if (identity == PartyMember.Nyx) where -= target.transform.forward * (reach * 0.8f);   // round behind it
            Vector3 to = target.transform.position - transform.position; to.y = 0f;
            if (to.magnitude > reach + 0.3f) { agent.SetDestination(where); return; }
            agent.ResetPath();
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), 0.4f);
            if (Time.time < next) return;
            next = Time.time + HitEvery(identity) * Random.Range(0.9f, 1.15f);
            var anim = GetComponentInChildren<Animator>(); if (anim != null) anim.SetTrigger("Attack");
            float dmg = Mathf.Max(30f, target.Damageable.Health.Max * HitShare(identity));
            target.Damageable.ApplyDamage(DamageInfo.Simple(dmg, DamageType.Physical, gameObject));
            Audio.AudioDirector.Play(Audio.SfxKind.Swing, 0.5f, identity == PartyMember.Ezra ? 0.8f : 1.25f, transform.position);
            Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.45f, identity == PartyMember.Ezra ? 0.75f : 1.15f, target.transform.position);
        }

        void Walk() { if (agent != null) agent.speed = 4.4f; }

        void Follow()
        {
            var h = Hero.Current;
            if (h == null) return;
            Vector3 side = identity == PartyMember.Ezra ? -h.transform.right : h.transform.right;
            Vector3 spot = h.transform.position - h.transform.forward * 1.8f + side * 1.6f;
            if ((transform.position - spot).sqrMagnitude > 4f) agent.SetDestination(spot); else if (agent.hasPath) agent.ResetPath();
            if ((transform.position - h.transform.position).sqrMagnitude > 40f * 40f) Warp(spot);   // left far behind (a travel point): catch up
        }

        EnemyAI Nearest(float within)
        {
            EnemyAI best = null; float bd = within * within;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bd && Mathf.Abs(e.transform.position.y - transform.position.y) < 4f) { bd = d; best = e; }
            }
            return best;
        }

        public void GoDown()
        {
            if (Down) return;
            upAt = Time.time + DownSeconds;
            if (agent.isOnNavMesh) agent.ResetPath();
            var a = GetComponentInChildren<Animator>(); if (a != null) a.SetTrigger("Die");
            Core.UIMessageEvent.Show((identity == PartyMember.Ezra ? "Ezra" : "Nyx") + " is down — a few seconds.", new Color(0.95f, 0.75f, 0.6f));
        }
    }

    /// <summary>The models Chapter XII's people wear (Resources/Visuals), falling back to the ones that exist today.</summary>
    public static class ThroneLooks
    {
        public const string Ezra = "C4_Ezra", NyxPlain = "V5_nyx";
        /// <summary>Nyx after "The Opening": the scarred face, one eye shut (the plain model until the Blender one exists).</summary>
        public static string Nyx => ThroneStory.Has(ThroneStory.EyeLost) && Resources.Load<GameObject>("Visuals/V5_c12_nyx_scarred") != null ? "V5_c12_nyx_scarred" : NyxPlain;
        public static string NyxScarred => Resources.Load<GameObject>("Visuals/V5_c12_nyx_scarred") != null ? "V5_c12_nyx_scarred" : NyxPlain;
        public static string Of(string own, string fallback) => Resources.Load<GameObject>("Visuals/" + own) != null ? own : fallback;
        public static string Morwen => Of("V5_c11_ruler", "V5_c10_silhouette");
        public static string MorwenMonstrous => Of("V5_c12_morwen_ember", Morwen);
        public static string Vane => Of("V5_c12_vane", "V5_c10_graive");
        public static string RoyalGuard => Of("V5_c12_royal_guard", "V5_c11_knight");
        public static string GuardCaptain => Of("V5_c12_guard_captain", "V5_c11_guard_sergeant");
        public static string Caddoc => Of("V5_c12_caddoc", "V5_c11_knight");
        public static string Severine => Of("V5_c12_severine", "V5_c11_battle_mage");
        public static string Kestrel => Of("V5_c12_kestrel", "V5_c11_battle_mage");
        public static string Juror => Of("V5_c12_juror", "V5_c11_battle_mage");
        public const string Stroud = "V5_c10_stroud", Graive = "V5_c10_graive", Mire = "V5_c10_mire", Wren = "V5_wren";
        public const string Crossbow = "V5_c11_guard_crossbow";
    }
}
