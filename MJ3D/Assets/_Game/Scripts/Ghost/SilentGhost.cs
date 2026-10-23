using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Audio;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Ghost
{
    /// <summary>
    /// What the hero looks like to the silent ghosts this frame: 0 = can't be seen at all (in a locker), up to 1 =
    /// a lit figure moving about. Darkness hides you a little, standing still in the dark hides you more, and the
    /// bigger your light the further off you can be noticed.
    /// </summary>
    public static class Stealth
    {
        /// <summary>Set by a <see cref="HidingSpot"/> while the hero is inside it.</summary>
        public static HidingSpot Hidden { get; set; }
        /// <summary>The ghost that's most aware of you, 0..1 (for the eye on the HUD).</summary>
        public static float Awareness { get; set; }
        public static int Chasers { get; set; }
        public static bool Active => DungeonManager.Current != null && DungeonManager.Current.IsHold && (DungeonManager.Current.HoldKind == HoldFloors.Kind.Silent || DungeonManager.Current.HoldKind == HoldFloors.Kind.GreatGhost);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Hidden = null; Awareness = 0f; Chasers = 0; }

        public static float LitRange(Hero hero)
        {
            var hl = hero != null ? hero.GetComponent<HeroLight>() : null;
            return hl != null ? hl.LitRange / HeroLight.HoldRange : 0f;   // judged as on deck: the hold's longer reach doesn't give you away sooner
        }

        public static float Visibility(Hero hero)
        {
            if (hero == null || !hero.IsAlive || Hidden != null) return 0f;
            float lit = LitRange(hero);
            bool moving = hero.Movement != null && hero.Movement.Agent != null && hero.Movement.Agent.enabled && hero.Movement.Agent.velocity.sqrMagnitude > 0.2f;
            var mind = hero.GetComponent<HeroSanity>();
            bool anyLight = lit > 0.01f || (mind != null && mind.InLight);
            if (!anyLight) return moving ? 0.5f : 0.22f;
            return Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(lit / 10f)) * (moving ? 1f : 0.8f);
        }

        /// <summary>How far a ghost can notice a hero: a few metres in the dark, much more when he carries a lamp.</summary>
        public static float SightRange(Hero hero) => 4.5f + LitRange(hero) * 1.5f;
    }

    /// <summary>
    /// A ghost of the Silent Decks (Chapter IV): a drowned crewman's spirit on its endless rounds. Nothing can hurt it
    /// but a holy bomb. It has a cone of sight: see it see you and the eye on the HUD fills; filled, it comes after
    /// you — slow, but it doesn't stop, and while it has you in sight your sanity runs out (more of them, faster).
    /// Break its line of sight for a while and it drifts back to its rounds. It is drawn to light: a lamp burning
    /// near its path pulls it over to look. Its cold touch costs sanity and shoves you off.
    /// </summary>
    public class SilentGhost : MonoBehaviour
    {
        public static readonly List<SilentGhost> All = new List<SilentGhost>();
        enum State { Patrol, Curious, Chase, Return }

        public float sightDeg = 80f, patrolSpeed = 1.6f, chaseSpeed = 2.7f, drainPerSecond = 1.1f;
        public bool Gone { get; private set; }
        public bool Chasing => state == State.Chase;
        public float Awareness { get; private set; }

        NavMeshAgent agent;
        State state;
        Vector3[] route;
        int leg;
        float wait, lastSeen = -99f, nextTouch, curiousUntil, bob;
        Vector3 curiousAt;
        Transform visual;
        Light lamp;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static SilentGhost Spawn(Transform parent, Vector3[] route, Color tint)
        {
            var go = new GameObject("Silent Ghost");
            go.transform.SetParent(parent, false);
            go.transform.position = route[0];
            var g = go.AddComponent<SilentGhost>();
            g.route = route;
            g.agent = go.AddComponent<NavMeshAgent>();
            g.agent.radius = 0.4f; g.agent.height = 1.8f; g.agent.speed = g.patrolSpeed; g.agent.angularSpeed = 240f; g.agent.acceleration = 6f;
            g.agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            g.agent.areaMask = NavMesh.AllAreas;
            var vis = CreatureVisual.Build(CreatureKind.Ghost, go.transform, tint, 1.05f);
            g.visual = vis.transform;
            foreach (var r in vis.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.lamp = new GameObject("Spirit Light").AddComponent<Light>();
            g.lamp.transform.SetParent(go.transform, false); g.lamp.transform.localPosition = Vector3.up * 1.3f;
            g.lamp.type = LightType.Point; g.lamp.color = new Color(0.6f, 0.8f, 1f); g.lamp.intensity = 0.9f; g.lamp.range = 4.5f; g.lamp.shadows = LightShadows.None;
            All.Add(g);
            return g;
        }

        void OnDestroy() => All.Remove(this);

        void Update()
        {
            if (Gone) return;
            var hero = Hero.Current;
            bob += Time.deltaTime;
            if (visual != null) visual.localPosition = Vector3.up * (0.2f + Mathf.Sin(bob * 1.6f) * 0.12f);
            if (hero == null || !hero.IsAlive || Cinematics.Cutscene.Active) { Patrol(); return; }
            Vector3 to = hero.transform.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            bool sees = Sees(hero, to, dist);
            // the eye: what it makes of you
            float vis = Stealth.Visibility(hero);
            if (sees) { Awareness = Mathf.Min(1f, Awareness + Time.deltaTime * (0.55f + 0.9f * vis) * (state == State.Chase ? 3f : 1f)); lastSeen = Time.time; }
            else Awareness = Mathf.Max(0f, Awareness - Time.deltaTime * (state == State.Chase ? 0.12f : 0.35f));

            switch (state)
            {
                case State.Patrol:
                case State.Return:
                    if (Awareness >= 1f) BeginChase(hero);
                    else if (Lured(hero, dist)) { state = State.Curious; curiousAt = hero.transform.position; curiousUntil = Time.time + 6f; agent.speed = patrolSpeed * 1.4f; agent.SetDestination(curiousAt); }
                    else Patrol();
                    break;
                case State.Curious:
                    if (Awareness >= 1f) { BeginChase(hero); break; }
                    if (Lured(hero, dist) && (hero.transform.position - curiousAt).sqrMagnitude > 4f) { curiousAt = hero.transform.position; agent.SetDestination(curiousAt); curiousUntil = Time.time + 6f; }
                    if (Time.time >= curiousUntil || (!agent.pathPending && agent.remainingDistance < 1f && Time.time >= curiousUntil - 3f)) { state = State.Return; agent.speed = patrolSpeed; agent.SetDestination(route[leg]); }
                    break;
                case State.Chase:
                    if (Time.time - lastSeen > 6f && Awareness <= 0.01f) { state = State.Return; agent.speed = patrolSpeed; agent.SetDestination(route[leg]); Stealth.Chasers = Mathf.Max(0, Stealth.Chasers - 1); break; }
                    if (Time.time - lastSeen < 1.5f) agent.SetDestination(hero.transform.position);
                    if (sees)
                    {
                        var mind = hero.GetComponent<HeroSanity>();
                        if (mind != null) mind.Drain(drainPerSecond);
                    }
                    if (dist < 1.3f && Time.time >= nextTouch)
                    {
                        nextTouch = Time.time + 2.2f;
                        var mind = hero.GetComponent<HeroSanity>();
                        if (mind != null) mind.Fright(6f, "Its hand goes through your chest, and the cold of it stops your heart for a beat.", false);
                        AudioDirector.Play(SfxKind.Wail, 0.6f, 1.3f, transform.position);
                        if (hero.Movement != null && hero.Movement.Agent != null && hero.Movement.Agent.enabled) hero.Movement.Agent.velocity = to.normalized * 6f;
                    }
                    break;
            }
            if (lamp != null) lamp.intensity = state == State.Chase ? 1.6f + 0.4f * Mathf.Sin(Time.time * 9f) : 0.9f;
            if (Awareness > Stealth.Awareness) Stealth.Awareness = Awareness;
        }

        void BeginChase(Hero hero)
        {
            if (state != State.Chase) { Stealth.Chasers++; AudioDirector.Play(SfxKind.Wail, 0.9f, 0.8f, transform.position); UIMessageEvent.Warn("It has seen you."); }
            state = State.Chase;
            agent.speed = chaseSpeed;
            agent.SetDestination(hero.transform.position);
        }

        bool Sees(Hero hero, Vector3 to, float dist)
        {
            if (Stealth.Hidden != null) return false;
            float range = Stealth.SightRange(hero) * (state == State.Chase ? 1.4f : 1f);
            if (dist > range) return false;
            float half = state == State.Chase ? 110f : sightDeg * 0.5f;
            if (dist > 1.6f && Vector3.Angle(transform.forward, to) > half) return false;
            return CombatQuery.HasLineOfSight(transform.position + Vector3.up * 1.2f, hero.transform.position + Vector3.up * 1f, Layers.WallMask);
        }

        /// <summary>A light burning near its rounds draws it over to look — the bigger the light, the further off.</summary>
        bool Lured(Hero hero, float dist)
        {
            float lit = Stealth.LitRange(hero);
            if (lit <= 0.01f || Stealth.Hidden != null) return false;
            return dist < 3f + lit * 2.2f;
        }

        void Patrol()
        {
            if (route == null || route.Length == 0 || !agent.enabled || !agent.isOnNavMesh) return;
            if (state == State.Return && !agent.pathPending && agent.remainingDistance < 1f) state = State.Patrol;
            if (state != State.Patrol) return;
            if (!agent.hasPath || (!agent.pathPending && agent.remainingDistance < 0.8f))
            {
                if (wait > 0f) { wait -= Time.deltaTime; return; }
                leg = (leg + 1) % route.Length;
                agent.speed = patrolSpeed;
                agent.SetDestination(route[leg]);
                wait = Random.Range(1f, 3f);
            }
        }

        /// <summary>A holy bomb: torn apart.</summary>
        public void Banish()
        {
            if (Gone) return;
            Gone = true;
            if (state == State.Chase) Stealth.Chasers = Mathf.Max(0, Stealth.Chasers - 1);
            AudioDirector.Play(SfxKind.Wail, 1f, 1.6f, transform.position);
            if (agent != null) agent.enabled = false;
            StartCoroutine(Fade());
        }

        System.Collections.IEnumerator Fade()
        {
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                if (visual != null) visual.localScale = Vector3.one * (1.05f + t * 1.5f) * (1f - t / 0.8f);
                transform.position += Vector3.up * Time.deltaTime * 1.5f;
                if (lamp != null) lamp.intensity = 3f * (1f - t / 0.8f);
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// A locker, a sea-chest or a hanging cabinet you can shut yourself into: inside it the ghosts can't see you at all
    /// (unless one watched you climb in). Click it again — or move — to come out. Being shut in the dark costs a
    /// little sanity.
    /// </summary>
    public class HidingSpot : MonoBehaviour, Interaction.IInteractable
    {
        public Vector3 front;
        Hero inside;
        Vector3 wasAt;
        float since;
        readonly List<Renderer> hid = new List<Renderer>();

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.TransformPoint(front);
        public bool CanInteract => true;

        public void Interact(Hero hero)
        {
            if (hero == null) return;
            if (inside == hero) { Out(); return; }
            if (Stealth.Hidden != null) return;
            inside = hero;
            wasAt = hero.transform.position;
            hero.Movement.Stop();
            hero.Movement.Agent.enabled = false;
            hero.transform.position = transform.position;
            foreach (var r in hero.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hid.Add(r); }
            hero.Damageable.Invulnerable = true;
            Stealth.Hidden = this;
            since = Time.time;
            AudioDirector.Play(SfxKind.DoorOpen, 0.5f, 1.4f, transform.position);
            UIMessageEvent.Show("You squeeze in and pull the door to. Dark, and the smell of old rope. (Click it again, or move, to come out.)", new Color(0.75f, 0.78f, 0.85f));
        }

        void Update()
        {
            if (inside == null) return;
            if (GameInput.MovePressed && Time.time - since > 0.4f) { Out(); return; }
            var mind = inside.GetComponent<HeroSanity>();
            if (mind != null) mind.Drain(0.25f);
        }

        void Out()
        {
            var hero = inside; inside = null;
            if (hero == null) return;
            foreach (var r in hid) if (r != null) r.enabled = true;
            hid.Clear();
            hero.transform.position = wasAt;
            hero.Movement.Agent.enabled = true;
            hero.Movement.Warp(wasAt);
            hero.Damageable.Invulnerable = false;
            if (Stealth.Hidden == this) Stealth.Hidden = null;
            AudioDirector.Play(SfxKind.DoorOpen, 0.5f, 1.2f, transform.position);
        }

        void OnDestroy() { if (inside != null) Out(); }
    }
}
