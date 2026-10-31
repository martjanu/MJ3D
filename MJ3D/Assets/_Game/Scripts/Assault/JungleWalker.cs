using System.Collections;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Assault
{
    /// <summary>
    /// One of the Three on the march (design §3, §15): walks the day's route at its own pace, waits when the hero falls
    /// far behind (Vaelor grumbles) and walks on when he catches up; kills whatever comes at them — they can't be hurt
    /// (the user: "they have no health to lose"). At camp they stand at their spots. The talk leader (Vaelor) starts
    /// the march talk at each stop (<see cref="MarchTalk"/>).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class JungleWalker : MonoBehaviour
    {
        public enum Who { Vaelor, Ezra, Nyx }

        public Who who;
        public bool talkLeader;
        /// <summary>Side offset from the route (so the three don't walk in one file).</summary>
        public float side;

        public const float WaitBehind = 26f, GoOnWithin = 12f, Speed = 3.4f;

        NavMeshAgent agent;
        JungleRegion region;
        int stop = 1;
        bool waiting;
        float nextFight, nextGrumble, nextLook;

        public string Name => who.ToString();
        public static Color Colour(Who w) => w == Who.Vaelor ? new Color(0.82f, 0.72f, 1f) : w == Who.Ezra ? new Color(0.95f, 0.75f, 0.45f) : new Color(0.7f, 0.8f, 0.85f);

        /// <summary>The walker for <paramref name="w"/> in the scene (talk lines go over their heads).</summary>
        public static JungleWalker Find(string name)
        {
            foreach (var j in FindObjectsByType<JungleWalker>(FindObjectsSortMode.None)) if (j.Name == name) return j;
            return null;
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = Speed; agent.stoppingDistance = 0.8f; agent.angularSpeed = 540f;
        }

        /// <summary>At the camp, at their spot (the night; the start of a day).</summary>
        public void AtCamp(JungleRegion r, Transform spot)
        {
            region = r; stop = 1; waiting = false;
            if (spot != null) Warp(spot.position);
            if (agent.isOnNavMesh) agent.ResetPath();
        }

        /// <summary>The first night, before there's a camp: walk beside the hero.</summary>
        public void Follow(Transform target)
        {
            if (target == null || !agent.enabled || !agent.isOnNavMesh) return;
            Vector3 want = target.position + Quaternion.Euler(0f, 110f * (int)who + 140f, 0f) * target.forward * 2.6f;
            if ((transform.position - target.position).sqrMagnitude > 3.2f * 3.2f && (agent.destination - want).sqrMagnitude > 1f) agent.SetDestination(want);
        }

        public void Warp(Vector3 at)
        {
            if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
            transform.position = at;
            if (agent.enabled) agent.Warp(at);
        }

        void Update()
        {
            var hero = Hero.Current;
            if (hero == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (Cinematics.Cutscene.Active) { agent.ResetPath(); return; }
            Fight();
            if (!AssaultStory.Has(AssaultStory.Marching) || region == null || region.route == null || region.route.Length == 0)
            {
                if (Time.time >= nextLook) { nextLook = Time.time + 2f; FaceTo(hero.transform.position); }
                return;
            }
            Vector3 toHero = hero.transform.position - transform.position; toHero.y = 0f;
            float behind = toHero.magnitude;
            if (!waiting && behind > WaitBehind && stop > 1) { waiting = true; agent.ResetPath(); }
            else if (waiting && behind < GoOnWithin) waiting = false;
            if (waiting)
            {
                FaceTo(hero.transform.position);
                if (talkLeader && Time.time >= nextGrumble)
                {
                    nextGrumble = Time.time + Random.Range(14f, 22f);
                    SpeechBubble.Say(transform, Name, Grumble(), Colour(who));
                }
                return;
            }
            if (stop >= region.route.Length) { agent.ResetPath(); FaceTo(hero.transform.position); return; }
            var goal = region.route[stop].position + transform.right * 0f + Quaternion.Euler(0f, 90f, 0f) * Dir(stop) * side;
            if (!agent.hasPath || (agent.destination - goal).sqrMagnitude > 1f) agent.SetDestination(goal);
            if ((transform.position - goal).sqrMagnitude < 2.5f * 2.5f)
            {
                if (talkLeader) StartCoroutine(Talk(region.index, stop));
                stop++;
            }
        }

        Vector3 Dir(int i)
        {
            if (region.route.Length < 2) return Vector3.forward;
            int a = Mathf.Clamp(i - 1, 0, region.route.Length - 2);
            var d = region.route[a + 1].position - region.route[a].position; d.y = 0f;
            return d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
        }

        string Grumble()
        {
            switch (Random.Range(0, 4))
            {
                case 0: return "{name}! We don't have all day. Literally.";
                case 1: return "The light won't wait for you. Neither will I.";
                case 2: return "Keep up. I meant what I said.";
                default: return "Every minute you dawdle is a minute closer to dusk.";
            }
        }

        void FaceTo(Vector3 p)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 0.5f);
        }

        // ---------------- talk

        IEnumerator Talk(int regionIndex, int at)
        {
            var sets = regionIndex == AssaultStory.HighForest ? MarchTalk.HighForest : MarchTalk.Lowlands;
            int idx = at - 1;
            if (idx < 0 || idx >= sets.Length) yield break;
            string flag = "ch11_march_talk_" + regionIndex + "_" + idx;
            if (AssaultStory.Has(flag)) yield break;
            AssaultStory.Mark(flag);
            foreach (var say in sets[idx])
            {
                var w = Find(say.who);
                if (w != null) SpeechBubble.Say(w.transform, say.who, say.line.Replace("{name}", GameSession.Current != null ? GameSession.Current.HeroName : "you"), Colour(w.who));
                yield return new WaitForSeconds(Mathf.Clamp(2.4f + say.line.Length * 0.045f, 3f, 6.5f));
            }
        }

        // ---------------- fighting: whatever comes at them, dies

        void Fight()
        {
            if (Time.time < nextFight) return;
            float reach = who == Who.Vaelor ? 9f : 3.2f;
            EnemyAI best = null; float bd = reach * reach;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || !e.gameObject.activeInHierarchy) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            if (best == null) { nextFight = Time.time + 0.3f; return; }
            nextFight = Time.time + (who == Who.Ezra ? 1.5f : who == Who.Nyx ? 0.85f : 1.7f);
            FaceTo(best.transform.position);
            var anim = GetComponentInChildren<Animator>();
            if (anim != null) anim.SetTrigger("Attack");
            // a share of its health: Ezra's greatsword hardest, Nyx quickest, Vaelor's fire from a portal at range
            float share = who == Who.Ezra ? 0.45f : who == Who.Nyx ? 0.3f : 0.35f;
            var body = best.Damageable;
            var info = DamageInfo.Simple(Mathf.Max(30f, body.Health.Max * share), who == Who.Vaelor ? DamageType.Fire : DamageType.Physical, gameObject);
            if (who == Who.Vaelor) StartCoroutine(PortalBolt(best.transform, info));
            else
            {
                AudioDirector.Play(SfxKind.Swing, 0.5f, who == Who.Ezra ? 0.8f : 1.2f, transform.position);
                body.ApplyDamage(info);
            }
        }

        /// <summary>Vaelor's attacks come through his teleport (the user, 2026-10-30): a portal opens beside him and the
        /// fire flies out of it at the target.</summary>
        IEnumerator PortalBolt(Transform target, DamageInfo info)
        {
            Vector3 at = transform.position + transform.right * 0.8f + Vector3.up * 1.6f;
            var portal = PortalCast.Open(at, (target.position - at).normalized, PortalCast.Fire, 0.9f);
            yield return new WaitForSeconds(0.35f);
            if (target == null) yield break;
            yield return PortalCast.Bolt(at, target, PortalCast.Fire);
            var d = target != null ? target.GetComponent<Damageable>() : null;
            if (d != null && d.IsAlive) d.ApplyDamage(info);
            if (portal != null) PortalCast.Close(portal);
        }
    }
}
