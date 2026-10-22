using System.Collections;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// Tobias Wren out of his tower (the keeper's last two jobs). Takes his NPC over from its schedule
    /// (<see cref="NpcBrain.Direct"/>) and walks him: down the spiral stair and the whole slow way to the hero's camp
    /// in the square (leaving at dawn, arriving just before dusk), sitting by the tent through the night and the next
    /// day, and — the evening after — hurrying home, so that dusk catches him about thirty metres short of his door.
    /// He can be hurt (the fishmen go for him on those nights); if he dies, <see cref="Chapter3Story"/> rewinds.
    /// Reaching the foot of the stair, he climbs it in one go and is safe.
    /// </summary>
    public class KeeperEscort : MonoBehaviour
    {
        public enum Mode { None, Outbound, Camp, Homeward }

        public const string KeeperId = "npc_keeper";
        const float MaxHp = 650f;
        /// <summary>He wants to be at the camp by this hour (just before dusk).</summary>
        const float ArriveBy = 17.4f;
        /// <summary>How far short of his door he should be when the light goes, walking home.</summary>
        const float ShortAtDusk = 30f;

        public static KeeperEscort Current { get; private set; }

        public Mode Current_Mode => mode;
        public bool Alive => dmg != null && dmg.IsAlive;
        public Damageable Damageable => dmg;
        public bool OnStairs => onStairs;

        NpcBrain brain;
        NavMeshAgent agent;
        Damageable dmg;
        Mode mode;
        bool onStairs;
        float nextPlan, pathLeft;
        Transform bar, barFill;
        System.Action arrived, home;

        /// <summary>The keeper NPC in this scene (null if he isn't spawned).</summary>
        public static NpcBrain FindKeeper()
        {
            foreach (var n in NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == KeeperId) return n;
            return null;
        }

        public static KeeperEscort Take(NpcBrain keeper)
        {
            if (keeper == null) return null;
            var e = keeper.GetComponent<KeeperEscort>();
            if (e == null) e = keeper.gameObject.AddComponent<KeeperEscort>();
            return e;
        }

        void Awake()
        {
            Current = this;
            brain = GetComponent<NpcBrain>();
            agent = GetComponent<NavMeshAgent>();
            dmg = GetComponent<Damageable>();
            if (dmg == null) dmg = gameObject.AddComponent<Damageable>();
            dmg.Configure(MaxHp, 1.2f, 3f, null, CreatureTag.None);
            dmg.Friendly = true;   // a click on him is a click to talk, never a swing
            dmg.Died += OnDied;
            dmg.Damaged += OnHurt;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (dmg != null) { dmg.Died -= OnDied; dmg.Damaged -= OnHurt; dmg.Friendly = false; }
            if (brain != null) brain.BusyMessage = null;
            if (bar != null) Destroy(bar.gameObject);
        }

        public void SetMode(Mode m, System.Action onArrive = null, System.Action onHome = null)
        {
            if (m == mode && onStairs) return;
            mode = m;
            brain.BusyMessage = Walking(m) ? BusyLine : null;
            if (onArrive != null) arrived = onArrive;
            if (onHome != null) home = onHome;
            if (m == Mode.None) { brain.Direct(false); if (bar != null) bar.gameObject.SetActive(false); return; }
            if (!brain.Directed) brain.Direct(true);
            nextPlan = 0f;
        }

        /// <summary>Put him straight at the camp (loading into the night he spends there).</summary>
        public void PlaceAtCamp()
        {
            Vector3 p = CampSpot();
            if (!brain.Directed) brain.Direct(true);
            if (agent.isOnNavMesh) agent.Warp(p); else { agent.enabled = false; transform.position = p; agent.enabled = true; agent.Warp(p); }
        }

        const string BusyLine = "Tobias waves you off without slowing down. \"Talk later — keep your eyes on the alleys!\"";
        static bool Walking(Mode m) => m == Mode.Outbound || m == Mode.Homeward;

        public static Vector3 CampSpot()
        {
            var s = GameSession.Current;
            Vector3 tent = s != null && s.HasCamp ? s.Camp.Value : SaltreachMap.TentSpot;
            Vector3 p = tent + new Vector3(2.4f, 0f, -1.6f);
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) p = hit.position;
            return p;
        }

        static float Hour => GameSession.Current != null && GameSession.Current.Clock != null ? GameSession.Current.Clock.Hour : 12f;

        /// <summary>Real seconds until the clock reads <paramref name="h"/> today (0 if past).</summary>
        static float SecondsUntil(float h)
        {
            var c = GameSession.Current != null ? GameSession.Current.Clock : null;
            if (c == null) return 60f;
            float hours = h - c.Hour;
            if (hours <= 0f) return 0f;
            return hours * 60f / Mathf.Max(0.01f, c.MinutesPerSecond);
        }

        bool InTower => transform.position.y > 6f && (transform.position - SaltreachMap.Lighthouse).sqrMagnitude < 15f * 15f;

        void Update()
        {
            UpdateBar();
            if (onStairs || mode == Mode.None || brain == null || brain.Talking) return;
            if (!agent.enabled || !agent.isOnNavMesh) return;
            if (Time.time < nextPlan) return;
            nextPlan = Time.time + 1f;
            switch (mode)
            {
                case Mode.Outbound:
                    if (InTower) { GoDownstairs(); return; }
                    {
                        Vector3 to = CampSpot();
                        if (Flat(to - transform.position) < 1.6f) { agent.ResetPath(); var a = arrived; arrived = null; mode = Mode.Camp; brain.BusyMessage = null; a?.Invoke(); return; }
                        if (GateInTheWay(to)) return;
                        pathLeft = PathLength(to);
                        float secs = SecondsUntil(ArriveBy);
                        agent.speed = secs > 1f ? Mathf.Clamp(pathLeft / secs, 0.35f, 2.6f) : 2.6f;
                        agent.SetDestination(to);
                    }
                    break;
                case Mode.Camp:
                    {
                        Vector3 to = CampSpot();
                        if (Flat(to - transform.position) > 2f) { agent.speed = 1.8f; agent.SetDestination(to); }
                        else
                        {
                            agent.ResetPath();
                            // looks out toward the sea road, or at the hero when they come near
                            var hero = Player.Hero.Current;
                            Vector3 look = hero != null && (hero.transform.position - transform.position).sqrMagnitude < 36f ? hero.transform.position : transform.position + new Vector3(0.3f, 0f, 1f);
                            Vector3 d = look - transform.position; d.y = 0f;
                            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
                        }
                    }
                    break;
                case Mode.Homeward:
                    {
                        var stair = StairWay.Spiral;
                        if (stair == null) return;
                        Vector3 to = stair.bottom;
                        if (Flat(to - transform.position) < 1.3f) { StartCoroutine(GoUpstairs(stair)); return; }
                        if (GateInTheWay(to)) return;
                        pathLeft = PathLength(to);
                        float secs = SecondsUntil(CoastTime.DuskStart);
                        // hurrying: at dusk he should still be about thirty metres short; after that he's spent
                        agent.speed = secs > 1f ? Mathf.Clamp((pathLeft - ShortAtDusk) / secs, 0.9f, 2.8f) : 0.95f;
                        agent.SetDestination(to);
                    }
                    break;
            }
        }

        /// <summary>A shut gate of the square between him and where he's going: walk up to it and open it.</summary>
        bool GateInTheWay(Vector3 to)
        {
            var p = new NavMeshPath();
            if (agent.CalculatePath(to, p) && p.status == NavMeshPathStatus.PathComplete) return false;
            SquareGate best = null; float bd = float.MaxValue;
            foreach (var g in Object.FindObjectsByType<SquareGate>(FindObjectsSortMode.None))
            {
                if (!g.Closed) continue;
                float d = (g.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = g; }
            }
            if (best == null) return false;
            if (Mathf.Sqrt(bd) < 3.2f) { best.OpenBy("Tobias"); return true; }
            Vector3 side = transform.position - best.transform.position; side.y = 0f;
            Vector3 at = best.transform.position + side.normalized * 1.6f;
            if (NavMesh.SamplePosition(at, out var hit, 2.5f, NavMesh.AllAreas)) { agent.speed = Mathf.Max(agent.speed, 1.2f); agent.SetDestination(hit.position); }
            return true;
        }

        float PathLength(Vector3 to)
        {
            var p = new NavMeshPath();
            if (!agent.CalculatePath(to, p) || p.corners.Length < 2) return Flat(to - transform.position);
            float l = 0f;
            for (int i = 1; i < p.corners.Length; i++) l += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            return l;
        }

        void GoDownstairs()
        {
            var stair = StairWay.Spiral;
            if (stair == null) return;
            if (Flat(stair.top - transform.position) > 1.2f) { agent.speed = 1.2f; agent.SetDestination(stair.top); return; }
            StartCoroutine(Carry(stair, false));
        }

        IEnumerator Carry(StairWay stair, bool up)
        {
            onStairs = true;
            yield return stair.CarryUp(transform, up, up ? 2.2f : 1.3f);
            onStairs = false;
            nextPlan = 0f;
        }

        IEnumerator GoUpstairs(StairWay stair)
        {
            onStairs = true;
            var h = home; home = null;
            h?.Invoke();   // the moment he sets foot on the stair he is safe: nothing follows him up
            yield return stair.CarryUp(transform, true, 2.2f);
            onStairs = false;
            mode = Mode.None;
            brain.BusyMessage = null;
            brain.Direct(false);
            if (dmg != null) dmg.Heal(MaxHp);
        }

        float lastHurtMsg;
        void OnHurt(DamageResult r, DamageInfo i)
        {
            if (Time.time - lastHurtMsg < 6f) return;
            lastHurtMsg = Time.time;
            UIMessageEvent.Warn(dmg.Health.Current < MaxHp * 0.35f ? "Tobias is badly hurt — get them off him!" : "They're on Tobias!");
        }

        void OnDied()
        {
            if (Chapter3Story.Current != null) Chapter3Story.Current.KeeperDown();
        }

        public void HealFully() { if (dmg != null && dmg.IsAlive) dmg.Heal(MaxHp); }

        // ---------------- a little health bar over his head while he's out ----------------

        void UpdateBar()
        {
            bool show = mode != Mode.None && dmg != null && dmg.IsAlive;
            if (!show) { if (bar != null) bar.gameObject.SetActive(false); return; }
            if (bar == null)
            {
                bar = new GameObject("Keeper Health").transform;
                var bg = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(bg.GetComponent<Collider>());
                bg.transform.SetParent(bar, false); bg.transform.localScale = new Vector3(1.1f, 0.14f, 1f);
                bg.GetComponent<Renderer>().material = Unlit(new Color(0.05f, 0.05f, 0.05f));
                var fill = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(fill.GetComponent<Collider>());
                fill.transform.SetParent(bar, false); fill.transform.localPosition = new Vector3(0f, 0f, -0.01f);
                fill.GetComponent<Renderer>().material = Unlit(new Color(0.35f, 0.85f, 0.4f));
                barFill = fill.transform;
            }
            bar.gameObject.SetActive(true);
            bar.position = transform.position + Vector3.up * 2.35f;
            var cam = Camera.main;
            if (cam != null) bar.rotation = Quaternion.LookRotation(bar.position - cam.transform.position);
            float k = Mathf.Clamp01(dmg.Health.Current / MaxHp);
            barFill.localScale = new Vector3(1.04f * k, 0.1f, 1f);
            barFill.localPosition = new Vector3(-0.52f * (1f - k), 0f, -0.01f);
            barFill.GetComponent<Renderer>().material.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.85f, 0.4f), k);
        }

        static Material Unlit(Color c)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var m = new Material(sh); m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            return m;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
