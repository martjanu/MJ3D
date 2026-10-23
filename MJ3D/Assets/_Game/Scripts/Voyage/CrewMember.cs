using Ashvale.AI;
using Ashvale.Coast;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Voyage
{
    /// <summary>
    /// One of the Kittiwake's ten. Day: at their post, drifting to a second spot now and then (the cook in his galley,
    /// the captain at the helm). Night: the watch (bosun, Jory, Hal) walk the deck carrying storm lanterns; the rest
    /// sleep forward. When the fishmen come aboard (<see cref="Fight"/>) they drop their lanterns and fight: a cutlass,
    /// a harpoon or a boathook — the mate and the ship's girl throw fire instead. They can be hurt and killed; the
    /// captain can't (wounded, he falls back to the helm) until the very end.
    /// </summary>
    public class CrewMember : MonoBehaviour
    {
        public int index;
        public static readonly string[] Weapons =
        {
            "item_duelist_sabre", "item_sailors_cutlass", "item_boathook", "item_harpoon", "item_sailors_cutlass",
            "item_boathook", "item_harpoon", "item_sailors_cutlass", "item_rondel_dagger", "item_apprentice_staff",
        };
        static readonly int[] WatchCrew = { 2, 3, 6 };

        NpcBrain npc;
        NavMeshAgent agent;
        Animator anim;
        GameObject lantern;
        Light lanternLight;
        float nextMove, nextSwing;
        bool atSecond, watching;
        int watchLeg;

        public bool Captain => index == 0;
        public bool Caster => index == 1 || index == 9;
        public string DisplayName => npc != null ? npc.DisplayName : name;
        public Damageable Body { get; private set; }
        public bool Alive => gameObject.activeInHierarchy && (Body == null || Body.IsAlive);
        public bool Fighting { get; private set; }
        /// <summary>Can't be killed (the captain through the boarding fight; the last one standing in the kraken's attack).</summary>
        public bool Spared { get => Body != null && Body.HealthFloor > 0f; set { if (Body != null) Body.HealthFloor = value ? 1f : 0f; } }
        public bool Wounded => Body != null && Body.HealthFloor > 0f && Body.Health.Current <= Body.HealthFloor + 0.5f;

        void Awake()
        {
            npc = GetComponent<NpcBrain>();
            agent = GetComponent<NavMeshAgent>();
            if (agent != null) agent.areaMask = NavMesh.AllAreas & ~(1 << VoyageAttack.PlankArea);   // never across to the galleon
        }

        void Start()
        {
            anim = GetComponentInChildren<Animator>();
            nextMove = Time.time + Random.Range(5f, 25f);
        }

        static GameSession S => GameSession.Current;
        VoyageManager V => VoyageManager.Current;
        Vector3 Deck(Vector3 b) => V != null ? V.OnDeck(b) : transform.position;

        void Update()
        {
            if (V == null || npc == null) return;
            if (waiting) { WaitUpdate(); return; }
            if (Fighting) { FightUpdate(); return; }
            if (npc.Talking || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            float hour = S != null && S.Clock != null ? S.Clock.Hour : 12f;
            bool dark = CoastTime.IsDark(hour);
            bool watch = dark && System.Array.IndexOf(WatchCrew, index) >= 0;
            if (watch != watching) { watching = watch; Lantern(watch); nextMove = 0f; }
            if (Time.time < nextMove) { FaceIdle(); return; }
            if (Captain) { Go(VoyageMap.Helm, 1.6f); nextMove = Time.time + 4f; return; }
            if (watching)
            {
                // the watch: round the deck from post to post
                if (!agent.hasPath || agent.remainingDistance < 0.6f)
                {
                    watchLeg = (watchLeg + 1 + index) % VoyageMap.Watch.Length;
                    Go(VoyageMap.Watch[watchLeg], 1.3f);
                    nextMove = Time.time + Random.Range(4f, 9f);
                }
                return;
            }
            if (dark)
            {
                Go(VoyageMap.Berth[index % VoyageMap.Berth.Length], 1.4f);
                nextMove = Time.time + 20f;
                return;
            }
            atSecond = !atSecond && Random.value < 0.6f;
            Go(atSecond ? VoyageMap.DayPost2[index % VoyageMap.DayPost2.Length] : VoyageMap.DayPost[index % VoyageMap.DayPost.Length], 1.5f);
            nextMove = Time.time + Random.Range(18f, 45f);
        }

        void Go(Vector3 blender, float speed)
        {
            var p = Deck(blender);
            agent.speed = speed;
            if ((agent.destination - p).sqrMagnitude > 0.5f) agent.SetDestination(p);
        }

        void FaceIdle()
        {
            if (agent.hasPath && agent.remainingDistance > 0.4f) return;
            var hero = Hero.Current;
            Vector3 look;
            if (hero != null && (hero.transform.position - transform.position).sqrMagnitude < 16f) look = hero.transform.position;
            else if (Captain) look = transform.position + Vector3.forward * 5f;   // ahead, over the bow
            else return;
            Vector3 d = look - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 200f * Time.deltaTime);
        }

        // ---------------- the lantern ----------------

        public void Lantern(bool on)
        {
            if (on && lantern == null)
            {
                HeldGear.Dress(gameObject, Fighting ? Weapons[index] : "", "item_storm_lantern");
                foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == "Grip L") { lantern = t.gameObject; break; }
                if (lantern != null)
                {
                    var lg = new GameObject("Lantern Light");
                    lg.transform.SetParent(lantern.transform, false);
                    lg.transform.localPosition = new Vector3(0f, -0.15f, 0f);
                    lanternLight = lg.AddComponent<Light>();
                    lanternLight.type = LightType.Point; lanternLight.range = 7.5f; lanternLight.intensity = 2.2f;
                    lanternLight.color = new Color(1f, 0.74f, 0.42f); lanternLight.shadows = LightShadows.None;
                }
            }
            else if (!on && lantern != null)
            {
                Destroy(lantern);
                lantern = null; lanternLight = null;
            }
        }

        /// <summary>Let go of the lantern: it drops to the deck (and keeps burning there).</summary>
        void DropLantern()
        {
            if (lantern == null) return;
            var at = lantern.transform.position;
            Destroy(lantern); lantern = null; lanternLight = null;
            var dropped = new GameObject("Dropped Lantern");
            dropped.transform.SetParent(V.transform, false);
            dropped.transform.position = new Vector3(at.x, transform.position.y + 0.15f, at.z);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(dropped.transform, false);
            body.transform.localScale = new Vector3(0.22f, 0.16f, 0.22f);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(60f, 90f));
            body.GetComponent<Renderer>().sharedMaterial = VoyageManager.Glow(new Color(1f, 0.7f, 0.35f));
            var l = dropped.AddComponent<Light>();
            l.type = LightType.Point; l.range = 6f; l.intensity = 1.8f; l.color = new Color(1f, 0.7f, 0.4f); l.shadows = LightShadows.None;
            VoyageAttack.Litter.Add(dropped);
        }

        // ---------------- the fight ----------------

        /// <summary>The fishmen are aboard: lanterns down, weapons out.</summary>
        bool waiting; Vector3 waitFace;
        /// <summary>Off the fight, standing at a spot (the survivor on the galleon's deck, waiting for you); can't be hurt.</summary>
        public void WaitAt(Vector3 at, Vector3 face)
        {
            Fighting = false;
            waiting = true; waitFace = face;
            if (Body != null) { Body.Friendly = true; Body.Invulnerable = true; }
            if (agent != null)
            {
                agent.enabled = true;
                if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
                agent.Warp(at);
                agent.ResetPath();
            }
            else transform.position = at;
            npc.BusyMessage = "\"Across — now! Jump!\"";
            npc.TradesWhenBusy = false;
        }

        void WaitUpdate()
        {
            Vector3 d = waitFace - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
        }

        public void Fight(bool on, float maxHp)
        {
            Fighting = on;
            if (!on) { if (Body != null) Body.Friendly = true; return; }
            DropLantern();
            npc.BusyMessage = "No time — fight!";
            npc.TradesWhenBusy = false;   // no talking, no trading while the fishmen are aboard
            if (Body == null)
            {
                Body = GetComponent<Damageable>() ?? gameObject.AddComponent<Damageable>();
                Body.Configure(maxHp, 4f, 12f, null, CreatureTag.None);
                Body.Friendly = true;
                Body.Died += OnDied;
            }
            else Body.Revive();
            HeldGear.Dress(gameObject, Weapons[index % Weapons.Length], "");
            if (anim != null) { anim.ResetTrigger("Die"); anim.SetTrigger("Revive"); }
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (agent != null) agent.enabled = true;
        }

        /// <summary>Back on their feet at full health (a rewind to the start of the fight).</summary>
        public void Restore(Vector3 at)
        {
            if (agent != null) { agent.enabled = true; agent.Warp(at); }
            if (Body != null) Body.Revive();
        }

        void OnDied()
        {
            if (anim != null) anim.SetTrigger("Die");
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
            if (agent != null) agent.enabled = false;
            npc.BusyMessage = DisplayName + " is dead.";
            npc.TradesWhenBusy = false;
            VoyageAttack.OnCrewDown(this);
        }

        EnemyAI target;
        Tentacle arm;
        float nextLook;

        void FightUpdate()
        {
            if (!Alive || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            // a wounded captain falls back to the helm and holds it
            if (Wounded)
            {
                Go(VoyageMap.Helm, 2.2f);
                return;
            }
            if (Time.time >= nextLook || (target == null && arm == null) || (target != null && target.IsDead) || (arm != null && (arm.Dead || !arm.Stuck)))
            {
                nextLook = Time.time + 0.6f;
                target = Nearest(Caster ? 16f : 22f);
                // no fishman near: an arm of the kraken lying across the deck
                arm = target == null ? Kraken.NearestStuck(transform.position, Caster ? 18f : 24f) : null;
            }
            Damageable foe = target != null ? target.Damageable : arm != null ? arm.Body : null;
            if (foe == null)
            {
                // nothing near: back toward the middle of the deck, ready
                if (!agent.hasPath || agent.remainingDistance < 0.5f) Go(VoyageMap.DayPost[index % VoyageMap.DayPost.Length], 2.4f);
                return;
            }
            Vector3 foePos = foe.transform.position;
            Vector3 to = foePos - transform.position; to.y = 0f;
            float d = to.magnitude;
            float reach = Caster ? 10f : 1.9f + (arm != null ? 1.6f : foe.Radius);
            if (d > reach)
            {
                agent.speed = 3.6f;
                Vector3 dest = foePos;
                if (arm != null && NavMesh.SamplePosition(foePos, out var nh, 3f, NavMesh.AllAreas)) dest = nh.position;
                if ((agent.destination - dest).sqrMagnitude > 1f) agent.SetDestination(dest);
                return;
            }
            agent.ResetPath();
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 540f * Time.deltaTime);
            if (Time.time < nextSwing) return;
            nextSwing = Time.time + (Caster ? 2.4f : 1.3f) + Random.Range(0f, 0.4f);
            if (anim != null) anim.SetTrigger("Attack");
            foreach (var a in GetComponentsInChildren<GripAligner>()) if (a.right) a.Swing();
            if (Caster)
            {
                var info = DamageInfo.Simple(Captain ? 30f : 34f, DamageType.Fire, gameObject);
                Vector3 dir = to.normalized;
                if (arm != null) dir = (foePos - (transform.position + Vector3.up * 1.3f)).normalized;
                CombatFx.LaunchProjectile(new ProjectileSpec
                {
                    origin = transform.position + Vector3.up * 1.3f + dir * 0.6f, direction = dir, speed = 16f, maxDistance = 16f, radius = 0.35f,
                    targetMask = Layers.EnemyMask, damage = info, color = new Color(1f, 0.55f, 0.2f), visualScale = 0.35f,
                });
            }
            else
            {
                var info = DamageInfo.Simple(Captain ? 34f : 24f, DamageType.Physical, gameObject);
                foe.ApplyDamage(info);
            }
        }

        EnemyAI Nearest(float range)
        {
            EnemyAI best = null; float bd = range * range;
            foreach (var e in EnemyAI.All)
            {
                if (e == null || e.IsDead || !e.Visible) continue;
                if (V != null && V.Ship != null && !V.Ship.Aboard(e.transform.position)) continue;   // only what's come aboard her
                if (Mathf.Abs(e.transform.position.y - transform.position.y) > 2.2f) continue;
                float d = (e.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }

        void OnDestroy() { if (Body != null) Body.Died -= OnDied; }
    }
}
