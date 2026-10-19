using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Npc
{
    /// <summary>Right-click on a villager: talk.</summary>
    public struct TalkRequestedEvent { public NpcBrain npc; }

    /// <summary>
    /// A villager in town: follows the daily schedule from the game clock (walks between spots on the
    /// NavMesh, faces the spot's direction when there), turns to the hero while talking, and is a
    /// right-click interactable that opens the dialogue window.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcBrain : MonoBehaviour, IInteractable
    {
        [SerializeField] NpcDefinition definition;
        [SerializeField, Range(0.5f, 4f)] float walkSpeed = 1.9f;

        public static readonly List<NpcBrain> All = new List<NpcBrain>();

        NavMeshAgent agent;
        NpcSpot spot;
        string spotId;
        float nextCheck, stuckFor;
        Vector3 stuckFrom;
        bool talking;

        public NpcDefinition Definition => definition;
        public string DisplayName => definition != null ? definition.displayName : name;
        /// <summary>What the NPC is doing now, from the schedule.</summary>
        public ScheduleEntry Activity { get; private set; }
        /// <summary>Standing at the scheduled spot (close enough), not walking.</summary>
        public bool AtSpot { get; private set; }
        public bool Talking => talking;
        /// <summary>Gone in through their front door (night): hidden, not interactable, the house is locked.</summary>
        public bool Inside { get; private set; }
        public string HomeSpotId => Inside ? spotId : null;

        public float InteractRange => 4f;   // generous: some NPCs stand behind counters
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => definition != null && definition.dialogue != null && !talking && !Inside;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Configure(NpcDefinition def)
        {
            definition = def;
            name = def.displayName;
        }

        void Start()
        {
            agent.speed = walkSpeed;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 0.2f;
            agent.avoidancePriority = 60;
            // Start the day already at the right place.
            UpdateSchedule(true);
        }

        public void Interact(Hero hero) => EventBus.Publish(new TalkRequestedEvent { npc = this });

        /// <summary>The dialogue window sets this while the talk lasts; the NPC stops and faces the hero.</summary>
        public void SetTalking(bool on)
        {
            talking = on;
            if (on && agent.isOnNavMesh) agent.ResetPath();
            if (on && TryGetComponent(out Player.CharacterAnimator anim)) anim.Interact();
            if (!on) nextCheck = 0f;
        }

        void Update()
        {
            if (talking)
            {
                var hero = Hero.Current;
                if (hero != null) Face(hero.transform.position - transform.position);
                return;
            }
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                UpdateSchedule(false);
            }
            if (spot == null || Inside) return;
            float d = PlayerInteraction.Distance(transform.position, spot.transform.position);
            bool arrived = d <= 0.45f;
            if (arrived != AtSpot)
            {
                AtSpot = arrived;
                if (arrived && agent.isOnNavMesh) agent.ResetPath();
            }
            if (AtSpot) Face(spot.transform.forward);
            // walled in (a counter's corner of the NavMesh, a crowd): after a few seconds without progress, slip
            // through to the spot as if by a back door, so nobody is ever left standing in the street at night
            if (!AtSpot && agent.isOnNavMesh)
            {
                if ((transform.position - stuckFrom).sqrMagnitude > 0.25f) { stuckFrom = transform.position; stuckFor = 0f; }
                else if ((stuckFor += Time.deltaTime) > 4f) { stuckFor = 0f; WarpTo(spot); }
            }
            else stuckFor = 0f;
            if (AtSpot && spot.home) GoInside(true);
            // the door spot itself may sit just off the NavMesh: close enough and stopped also counts
            else if (spot.home && d < 1.8f && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 0.6f) GoInside(true);
        }

        // ---------------- home ----------------

        void WarpTo(NpcSpot s)
        {
            var p = s.transform.position;
            if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) p = hit.position;
            agent.Warp(p);
            transform.rotation = s.transform.rotation;
        }

        /// <summary>In through the door: the villager vanishes from the street and the house counts as locked.</summary>
        void GoInside(bool sound)
        {
            if (Inside) return;
            Inside = true;
            if (sound) Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 0.55f, 1.1f, transform.position);
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
            SetVisible(false);
        }

        /// <summary>Out of the door again in the morning, then off to the next spot.</summary>
        void ComeOut()
        {
            if (!Inside) return;
            Inside = false;
            agent.enabled = true;
            var p = transform.position;
            if (NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) p = hit.position;
            agent.Warp(p);
            SetVisible(true);
        }

        void SetVisible(bool on)
        {
            foreach (Transform c in transform) c.gameObject.SetActive(on);
            foreach (var col in GetComponents<Collider>()) col.enabled = on;
        }

        /// <summary>Who is asleep behind this home's door right now.</summary>
        public static List<NpcBrain> InsideAt(string homeSpotId)
        {
            var list = new List<NpcBrain>();
            foreach (var n in All) if (n != null && n.Inside && n.spotId == homeSpotId) list.Add(n);
            return list;
        }

        void UpdateSchedule(bool teleport)
        {
            var session = GameSession.Current;
            float hour = session != null ? session.Clock.Hour : 12f;
            if (definition == null) return;
            var entry = definition.Current(hour);
            Activity = entry;
            if (entry.spot == spotId && spot != null) { if (!Inside && !AtSpot && agent.isOnNavMesh && !agent.hasPath) agent.SetDestination(spot.transform.position); return; }
            if (Inside) ComeOut();
            spotId = entry.spot;
            spot = NpcSpot.Find(spotId);
            AtSpot = false;
            if (spot == null) return;
            if (teleport || !agent.isOnNavMesh)
            {
                var p = spot.transform.position;
                if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) p = hit.position;
                agent.Warp(p);
                transform.rotation = spot.transform.rotation;
                AtSpot = true;
                if (spot.home) GoInside(false);   // the town loads at night: already in bed
            }
            else agent.SetDestination(spot.transform.position);
        }

        void Face(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
        }

        /// <summary>The keeper who runs a service, if they are at their indoor work spot right now.</summary>
        public static NpcBrain KeeperOnDuty(string serviceId)
        {
            foreach (var n in All)
                if (n != null && n.definition != null && n.definition.runsService == serviceId)
                    return n.spot != null && n.spot.indoors && n.Activity.spot == n.spotId ? n : null;
            return null;
        }

        /// <summary>Does anyone run this service at all (no keeper = always open, e.g. campfire).</summary>
        public static bool HasKeeper(string serviceId)
        {
            foreach (var n in All) if (n != null && n.definition != null && n.definition.runsService == serviceId) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();
    }
}
