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
        // a person's walking pace (1.9 until 2026-11-04 was a run: the walk clip then looked like a jog)
        [SerializeField, Range(0.5f, 4f)] float walkSpeed = 1.4f;

        public static readonly List<NpcBrain> All = new List<NpcBrain>();
        /// <summary>A place's own say over the day's schedule (Vellmark's festival keeps the stallholders at their stalls).</summary>
        public static System.Func<NpcDefinition, float, ScheduleEntry, ScheduleEntry> AdjustSchedule;
        /// <summary>A place's say over who goes in at a spot (Vellmark's big buildings: their rooms are another scene).</summary>
        public static System.Func<NpcBrain, NpcSpot, bool> EntersBuilding;

        NavMeshAgent agent;
        NpcSpot spot;
        string spotId;
        float nextCheck, stuckFor;
        double lastMinutes = -1;
        /// <summary>The clock jumped further than this between two looks (game minutes): he slept, rested or waited, and
        /// everyone is where their hour says, not still on the way (the user, 2026-11-24: "I slept the whole night, and the
        /// people who hadn't got to bed went to bed at dawn: they must come out into the village as the time says").</summary>
        public const double JumpMinutes = 45.0;
        public static bool Jumped(double before, double now) => before >= 0 && now - before > JumpMinutes;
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
        /// <summary>Lying in bed at a <see cref="NpcSpot.lieAt"/> spot: in view, but won't talk.</summary>
        public bool Asleep { get; private set; }
        bool waking;
        float roamUntil;
        GameObject zzz, book;

        public float InteractRange => 4f;   // generous: some NPCs stand behind counters
        public Vector3 InteractPoint => transform.position;
        public bool CanInteract => definition != null && (definition.dialogue != null || FallbackTalk != null) && !talking && !Inside;
        /// <summary>A talk for people without a scripted one (Vellmark's townsfolk, <see cref="City.TownTalk"/>): set while
        /// that place is loaded, null elsewhere.</summary>
        public static System.Func<NpcBrain, Dialogue.DialogueGraph> FallbackTalk;
        /// <summary>The talk this NPC has right now: its own, or the place's fallback.</summary>
        public Dialogue.DialogueGraph Talk => definition == null ? null : definition.dialogue != null ? definition.dialogue : FallbackTalk != null ? FallbackTalk(this) : null;

        /// <summary>A story script is moving this NPC (the keeper's walk to town, a ship's crew): no schedule, no bed, no doors.</summary>
        public bool Directed { get; private set; }
        public NavMeshAgent Agent => agent;

        /// <summary>Hand the NPC to a story script (or give it back to its schedule). <paramref name="walk"/> false: a
        /// stand-in that won't walk (a cutscene actor in a boat, a man in chains) — its agent is left as it is, so Unity
        /// never tries to place it where there is no NavMesh ("Failed to create agent…").</summary>
        public void Direct(bool on, bool walk = true)
        {
            if (agent == null) agent = GetComponent<NavMeshAgent>();
            Directed = on;
            StopAllCoroutines();
            waking = false;
            if (on)
            {
                if (Asleep) { Asleep = false; if (zzz != null) Destroy(zzz); transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f); }
                if (Inside) { Inside = false; SetVisible(true); }
                Hold(false); roamUntil = 0f; spot = null; spotId = null; AtSpot = false;
                if (!walk) return;
                // onto the NavMesh first, then the agent (switched on off the mesh, Unity logs a warning)
                if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas)) { transform.position = hit.position; agent.enabled = true; agent.Warp(hit.position); }
                else agent.enabled = true;   // (as before: callers that walk him expect an enabled agent)
            }
            else { spot = null; spotId = null; AtSpot = false; nextCheck = 0f; }
        }

        void Awake() => agent = GetComponent<NavMeshAgent>();

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }
        void OnDestroy() { if (zzz != null) Destroy(zzz); }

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
            if (!Directed) UpdateSchedule(true);
        }

        /// <summary>Set by a story script while the NPC won't stop to talk (Tobias on the march): clicking shows this instead.</summary>
        public string BusyMessage { get; set; }
        /// <summary>A shopkeeper who'll still trade while busy (the Kittiwake's cook and bosun in the fight): clicking opens the shop.</summary>
        public bool TradesWhenBusy { get; set; }

        public void Interact(Hero hero)
        {
            if (!string.IsNullOrEmpty(BusyMessage))
            {
                if (TradesWhenBusy && definition != null && !string.IsNullOrEmpty(definition.runsService))
                {
                    // no time to talk — but they'll still sell you what you need
                    UIMessageEvent.Show(DisplayName + ": \"Quick — take what you need!\"", new Color(0.85f, 0.85f, 0.75f));
                    EventBus.Publish(new World.ServiceRequestedEvent { serviceId = definition.runsService, point = null });
                    return;
                }
                UIMessageEvent.Show(BusyMessage, new Color(0.85f, 0.85f, 0.75f)); return;
            }
            if (Asleep)
            {
                UIMessageEvent.Show(spot != null && !string.IsNullOrEmpty(spot.sleepMessage) ? spot.sleepMessage : DisplayName + " is fast asleep.", new Color(0.8f, 0.85f, 0.95f));
                return;
            }
            // a place where people on their way home stop for a word but won't talk now (Chapter VIII's Emberfall)
            string word = NotNow != null ? NotNow(this) : null;
            if (!string.IsNullOrEmpty(word))
            {
                StartCoroutine(StopForAWord(hero));
                Audio.AudioDirector.Play(Audio.SfxKind.Greet, 0.5f, Random.Range(0.9f, 1.1f), transform.position);
                UIMessageEvent.Show(DisplayName + ": \"" + word + "\"", new Color(0.85f, 0.85f, 0.75f));
                return;
            }
            EventBus.Publish(new TalkRequestedEvent { npc = this });
        }

        /// <summary>Set by a place whose people, on their way home late, stop when spoken to but put the talk off till
        /// tomorrow: the word they say, or null to talk as usual (Chapter VIII, <c>EmberfallPeople</c>).</summary>
        public static System.Func<NpcBrain, string> NotNow;

        /// <summary>He stops, turns to the hero for a moment, and goes on his way.</summary>
        System.Collections.IEnumerator StopForAWord(Hero hero)
        {
            SetTalking(true);
            yield return new WaitForSeconds(2.5f);
            SetTalking(false);
        }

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
            if (Asleep) Snore();
            if (waking) return;
            if (Directed)
            {
                if (talking && Hero.Current != null) Face(Hero.Current.transform.position - transform.position);
                return;
            }
            if (talking)
            {
                var hero = Hero.Current;
                if (hero != null) Face(hero.transform.position - transform.position);
                return;
            }
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                var clock = GameSession.Current != null ? GameSession.Current.Clock : null;
                double now = clock != null ? clock.TotalMinutes : -1;
                bool jumped = clock != null && Jumped(lastMinutes, now);
                lastMinutes = now;
                UpdateSchedule(jumped);
            }
            if (spot == null || Inside || Asleep) return;
            float d = PlayerInteraction.Distance(transform.position, SpotPos);
            bool arrived = d <= 0.45f;
            if (arrived != AtSpot)
            {
                AtSpot = arrived;
                if (arrived && agent.isOnNavMesh) agent.ResetPath();
            }
            if (AtSpot) Face(spot.transform.forward);
            Roam();
            // walled in (a counter's corner of the NavMesh, a crowd): after a few seconds without progress, slip
            // through to the spot as if by a back door, so nobody is ever left standing in the street at night
            if (!AtSpot && agent.isOnNavMesh)
            {
                if ((transform.position - stuckFrom).sqrMagnitude > 0.25f) { stuckFrom = transform.position; stuckFor = 0f; }
                else if ((stuckFor += Time.deltaTime) > 4f) { stuckFor = 0f; WarpTo(spot); }
            }
            else stuckFor = 0f;
            if (AtSpot && spot.lieAt != null) { LieDown(); return; }
            bool goesIn = spot.home || (EntersBuilding != null && EntersBuilding(this, spot));
            if (AtSpot && goesIn) GoInside(true);
            // the door spot itself may sit just off the NavMesh: close enough and stopped also counts
            else if (goesIn && d < 1.8f && agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 0.6f) GoInside(true);
        }

        // ---------------- home ----------------

        void WarpTo(NpcSpot s)
        {
            var p = s.transform.position;
            if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) p = hit.position;
            agent.Warp(p);
            transform.rotation = s.transform.rotation;
        }

        /// <summary>Into bed (a <see cref="NpcSpot.lieAt"/> spot): off the NavMesh, lying on the mattress.</summary>
        void LieDown()
        {
            if (Asleep || spot == null || spot.lieAt == null) return;
            Asleep = true;
            Hold(false); roamUntil = 0f;
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
            transform.SetPositionAndRotation(spot.lieAt.position, spot.lieAt.rotation * Quaternion.Euler(-90f, 0f, 0f));
        }

        /// <summary>Waking: sits up, swings out of bed and stands beside it, then the day (or night) goes on.</summary>
        System.Collections.IEnumerator WakeUp()
        {
            waking = true;
            Asleep = false;
            if (zzz != null) Destroy(zzz);
            var from = transform.position; var fromRot = transform.rotation;
            var to = spot != null ? spot.transform.position : transform.position;
            if (NavMesh.SamplePosition(to, out var hit, 3f, NavMesh.AllAreas)) to = hit.position;
            var toRot = spot != null ? spot.transform.rotation : Quaternion.identity;
            // sit up (still on the mattress), then out of bed
            var sit = Quaternion.Slerp(fromRot, toRot, 0.75f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { transform.rotation = Quaternion.Slerp(fromRot, sit, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            var mid = from + Vector3.up * 0.1f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                transform.SetPositionAndRotation(Vector3.Lerp(mid, to, k), Quaternion.Slerp(sit, toRot, k));
                yield return null;
            }
            agent.enabled = true;
            agent.Warp(to);
            AtSpot = false;
            waking = false;
            nextCheck = 0f;
        }

        /// <summary>Floating "z z z" over a sleeper's head.</summary>
        void Snore()
        {
            if (zzz == null)
            {
                zzz = new GameObject("Zzz");
                var tm = zzz.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.font = font; zzz.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                tm.text = "z Z z"; tm.characterSize = 0.09f; tm.fontSize = 48; tm.anchor = TextAnchor.MiddleCenter;
                tm.color = new Color(0.85f, 0.9f, 1f, 0.9f);
            }
            var hero = Hero.Current;
            bool near = hero != null && Mathf.Abs(hero.transform.position.y - transform.position.y) < 2.5f && (hero.transform.position - transform.position).sqrMagnitude < 400f;
            zzz.SetActive(near);   // only for whoever is in the room with him
            Vector3 head = spot != null && spot.lieAt != null ? spot.lieAt.position - spot.lieAt.forward * 1.5f : transform.position;
            zzz.transform.position = head + Vector3.up * (0.75f + Mathf.Sin(Time.time * 1.6f) * 0.12f);
            var cam = Camera.main;
            if (cam != null) zzz.transform.rotation = Quaternion.LookRotation(zzz.transform.position - cam.transform.position);
        }

        /// <summary>At a spot with somewhere to potter (the keeper's lamp room): linger, then move on to the next place.</summary>
        void Roam()
        {
            var home = NpcSpot.Find(spotId);
            if (home == null || home.roam == null || home.roam.Length == 0 || !AtSpot) return;
            if (roamUntil <= 0f)
            {
                roamUntil = Time.time + Random.Range(spot.stay.x, spot.stay.y);
                Hold(spot.reads);
                if (TryGetComponent(out Player.CharacterAnimator anim)) anim.Interact();
                return;
            }
            if (Time.time < roamUntil) return;
            NpcSpot next = spot;
            for (int i = 0; i < 6 && next == spot; i++) next = home.roam[Random.Range(0, home.roam.Length)];
            if (next == null || next == spot) { roamUntil = 0f; return; }
            spot = next; AtSpot = false; roamUntil = 0f; Hold(false);
            if (agent.isOnNavMesh) agent.SetDestination(SpotPos);
        }

        /// <summary>A book in hand while reading.</summary>
        void Hold(bool reading)
        {
            if (!reading) { if (book != null) book.SetActive(false); return; }
            if (book == null)
            {
                book = GameObject.CreatePrimitive(PrimitiveType.Cube);
                book.name = "Book"; Destroy(book.GetComponent<Collider>());
                book.transform.SetParent(transform, false);
                book.transform.localPosition = new Vector3(0f, 1.15f, 0.38f);
                book.transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                book.transform.localScale = new Vector3(0.26f, 0.04f, 0.19f);
                var r = book.GetComponent<Renderer>();
                r.material.color = new Color(0.42f, 0.18f, 0.12f);
            }
            book.SetActive(true);
        }

        /// <summary>In through the door: the villager vanishes from the street and the house counts as locked.</summary>
        void GoInside(bool sound)
        {
            if (Inside) return;
            Inside = true;
            if (sound && Mountain.EmberfallPeople.Heard(transform.position, 22f)) Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 0.55f, 1.1f, transform.position);   // (only near: it used to sound half across the map)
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
            if (AdjustSchedule != null) entry = AdjustSchedule(definition, hour, entry);
            Activity = entry;
            if (entry.spot == spotId && spot != null)
            {
                if (teleport && !Inside && !Asleep && !AtSpot) { Arrive(); return; }   // (the hours went by while he was still on the way)
                if (!Inside && !AtSpot && agent.isOnNavMesh && !agent.hasPath) agent.SetDestination(SpotPos);
                return;
            }
            if (Inside) ComeOut();
            if (Asleep)
            {
                if (teleport) { Asleep = false; if (zzz != null) Destroy(zzz); agent.enabled = true; }   // (a night slept through: up and about already)
                else { if (!waking) StartCoroutine(WakeUp()); return; }
            }
            spotId = entry.spot;
            spot = NpcSpot.Find(spotId);
            if (spot != null && spot.roam != null && spot.roam.Length > 0 && spot.roam[0] != null) spot = spot.roam[0];   // potter about, starting with the first
            AtSpot = false;
            Hold(false); roamUntil = 0f;
            if (spot == null) return;
            if (teleport || !agent.isOnNavMesh) Arrive();
            else agent.SetDestination(SpotPos);
        }

        /// <summary>Straight to the spot, as if he'd walked there long ago (a load, or hours gone by in a moment).</summary>
        void Arrive()
        {
            var p = SpotPos;
            if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas)) p = hit.position;
            if (!agent.enabled) agent.enabled = true;
            agent.Warp(p);
            transform.rotation = spot.transform.rotation;
            AtSpot = true;
            if (spot.lieAt != null) LieDown();   // loaded while they sleep: already in bed
            else if (spot.home) GoInside(false);   // the town loads at night: already in bed
        }

        /// <summary>Where to stand at the current spot: the spot itself, or — at one many share (<see cref="NpcSpot.spread"/>)
        /// — a place of one's own round it, the same each time (the user, 2026-11-06: they all crowded into one point).</summary>
        Vector3 SpotPos
        {
            get
            {
                if (spot == null) return transform.position;
                if (spot.spread <= 0f || definition == null) return spot.transform.position;
                if (spreadFor == spot) return spreadAt;   // worked out once per spot (it's asked every frame)
                spreadFor = spot;
                int h = (definition.id + "/" + spot.id).GetHashCode();
                float ang = (h & 0xffff) / 65535f * Mathf.PI * 2f, r = spot.spread * (0.35f + 0.65f * (((h >> 16) & 0x7fff) / 32767f));
                var p = spot.transform.position + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                spreadAt = NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas) ? hit.position : spot.transform.position;
                return spreadAt;
            }
        }
        NpcSpot spreadFor; Vector3 spreadAt;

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
        static void ResetStatics() { All.Clear(); FallbackTalk = null; AdjustSchedule = null; EntersBuilding = null; NotNow = null; }
    }
}
