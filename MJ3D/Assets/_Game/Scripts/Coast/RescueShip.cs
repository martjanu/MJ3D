using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// The ship that saw the lighthouse: from the morning it comes in (<see cref="Chapter3Story.ShipHere"/>) it lies
    /// alongside the west quay, sails furled, gangway down. Its crew of ten come ashore by day and poke about the dead
    /// town; late in the afternoon they all head back aboard, the captain last, waiting at the foot of the gangway for
    /// the hero. Come aboard after that and she sails (the farewell cutscene). Miss it and they wait one more day:
    /// at dusk everyone is aboard and the gangway comes in; in the morning it starts again.
    /// </summary>
    public class RescueShip : MonoBehaviour
    {
        public GameObject shipModel;
        [Tooltip("The ghost galleon of the full moon (Assets/Models/GhostShip).")]
        public GameObject ghostModel;
        public NpcDefinition[] crew = new NpcDefinition[0];

        /// <summary>Where she lies: broadside to the west quay, bow to the west.</summary>
        public static readonly Vector3 Berth = new Vector3(-100f, 1.0f, SaltreachMap.QuayZ + 10.2f);
        public const float BerthYaw = -90f;
        /// <summary>Everyone heads back aboard from this hour; she sails once the hero is aboard after it.</summary>
        public const float RecallHour = 16.5f;
        const float AshoreFrom = 6.6f;

        public static RescueShip Current { get; private set; }
        public ShipRig Ship { get; private set; }
        public bool HeroAboard => Ship != null && Hero.Current != null && Ship.Aboard(Hero.Current.transform.position);

        readonly List<Sailor> sailors = new List<Sailor>();
        bool sailing, toldWait;
        float next;

        static readonly Vector3[] Town =
        {
            new Vector3(5f, 0f, -2f), new Vector3(-8f, 0f, 10f), new Vector3(2f, 0f, 21f), new Vector3(-30f, 0f, 30f), new Vector3(-60f, 0f, 40f),
            new Vector3(-84f, 0f, 46f), new Vector3(-100f, 0f, 22f), new Vector3(-108f, 0f, -14f), new Vector3(-40f, 0f, 2f), new Vector3(20f, 0f, 42f),
            new Vector3(40f, 0f, 32f), new Vector3(-130f, 0f, 44f), new Vector3(-70f, 0f, 15f), new Vector3(-20f, 0f, 46f), new Vector3(60f, 0f, 44f),
        };
        // deck spots (Blender coordinates of the model): where each one stands when aboard
        static readonly Vector3[] Deck =
        {
            new Vector3(1.2f, 34.0f, 3.2f), new Vector3(-2.0f, 29.0f, 3.2f), new Vector3(2.0f, -8.0f, 0f), new Vector3(-3.0f, -4.0f, 0f),
            new Vector3(4.0f, 7.0f, 0f), new Vector3(-5.0f, 10.0f, 0f), new Vector3(3.0f, 14.0f, 0f), new Vector3(-2.0f, -16.0f, 0f),
            new Vector3(5.0f, -18.0f, 0f), new Vector3(-1.5f, -30.0f, 3.0f),
        };

        class Sailor
        {
            public NpcBrain npc; public int index; public bool ashore, stays; public float until; public Vector3 goal;
            public bool Captain => index == 0;
        }

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; }

        static GameSession S => GameSession.Current;
        static float Hour => S != null && S.Clock != null ? S.Clock.Hour : 12f;

        void Start()
        {
            if (S != null && S.Flags.Has(Chapter3Story.ShipHere)) Moor(true);
        }

        /// <summary>The ship at her berth (the arrival cutscene's end, or loading a save with her already in).</summary>
        public void Moor(bool withCrew)
        {
            HideOldWrecks();
            if (Ship == null) Ship = ShipRig.Spawn(shipModel, transform, Berth, BerthYaw, true, false, "Rescue Ship");
            if (Ship == null) return;
            Ship.transform.SetPositionAndRotation(Berth, Quaternion.Euler(0f, BerthYaw, 0f));
            Ship.Sails(ShipRig.SailSet.Furled);
            Ship.BuildNavMesh();
            if (withCrew) SpawnCrew();
        }

        /// <summary>The wrecks that lay where she berths go (a tide, a tug of ropes — it's a game).</summary>
        static void HideOldWrecks()
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t == null || t.parent == null || t.parent.name != "Ships") continue;
                Vector3 p = t.position;
                if ((p - new Vector3(SaltreachMap.QuayShip.x, p.y, SaltreachMap.QuayShip.z)).sqrMagnitude < 30f * 30f ||
                    (p - new Vector3(SaltreachMap.WreckBow.x, p.y, SaltreachMap.WreckBow.z)).sqrMagnitude < 12f * 12f) t.gameObject.SetActive(false);
            }
            var plank = GameObject.Find("Gangplank (later)");
            if (plank != null) plank.SetActive(false);
        }

        public Vector3 DeckSpot(int i) => Ship.transform.TransformPoint(ShipRig.B(Deck[i % Deck.Length].x, Deck[i % Deck.Length].y, Deck[i % Deck.Length].z));
        public Vector3 GangwayFoot => Ship.transform.TransformPoint(ShipRig.B(15.2f, 4.2f, -1.0f));

        void SpawnCrew()
        {
            if (sailors.Count > 0) return;
            var parent = new GameObject("Crew").transform; parent.SetParent(transform, false);
            for (int i = 0; i < crew.Length; i++)
            {
                if (crew[i] == null) continue;
                var npc = NpcSpawner.Spawn(crew[i], parent);
                npc.Direct(true);
                var sl = new Sailor { npc = npc, index = i, stays = i == 8 || i == 9 };   // the cook and the ship's boy keep her
                Place(sl, DeckSpot(i));
                sailors.Add(sl);
            }
        }

        static void Place(Sailor s, Vector3 p)
        {
            var a = s.npc.Agent;
            if (NavMesh.SamplePosition(p, out var hit, 2.5f, NavMesh.AllAreas)) p = hit.position;
            if (a.enabled) a.Warp(p); else s.npc.transform.position = p;
            s.ashore = false; s.until = 0f;
        }

        /// <summary>Everyone straight aboard (cutscenes, nightfall).</summary>
        public void AllAboard()
        {
            foreach (var s in sailors) if (s.npc != null) Place(s, DeckSpot(s.index));
        }

        void Update()
        {
            if (Ship == null || sailing || Cinematics.Cutscene.Active || Time.time < next) return;
            next = Time.time + 0.5f;
            float h = Hour;
            bool dayOut = h >= AshoreFrom && h < RecallHour;
            bool recall = h >= RecallHour && h < CoastTime.DuskStart;
            bool night = !dayOut && !recall;
            Ship.Gangway(!night);

            // the hero comes aboard
            if (HeroAboard)
            {
                if (S != null && !S.Flags.Has(Chapter3Story.Boarded)) Chapter3Story.Mark(Chapter3Story.Boarded);
                if (recall) { Sail(); return; }
                if (!toldWait && dayOut)
                {
                    toldWait = true;
                    UIMessageEvent.Show("Captain Holt calls from the quay: \"Make yourself at home aboard. We sail before dark, once my people are back.\"", new Color(0.85f, 0.85f, 0.75f));
                }
            }
            else if (S != null && S.Flags.Has(Chapter3Story.Boarded) && !recall) { /* stepped off again: fine */ }

            foreach (var s in sailors)
            {
                if (s.npc == null || s.npc.Talking) continue;
                var a = s.npc.Agent;
                if (!a.enabled || !a.isOnNavMesh) continue;
                if (night) { if (s.ashore) Place(s, DeckSpot(s.index)); continue; }
                if (recall)
                {
                    // back aboard; the captain waits on the quay at the foot of the gangway for the hero
                    Vector3 goal = s.Captain ? GangwayFoot + new Vector3(2.2f, 0f, -1.5f) : DeckSpot(s.index);
                    a.speed = 2.4f;
                    if ((a.destination - goal).sqrMagnitude > 1f) a.SetDestination(goal);
                    s.ashore = s.Captain;
                    if (s.Captain && Hero.Current != null && Flat(a.transform.position - goal) < 1.2f)
                    {
                        Face(s.npc.transform, Hero.Current.transform.position);
                        // the first time you come up to the gangway she comes to meet you (its own scene, once)
                        if (!Cinematics.Cutscene.Active && S != null && !S.Flags.Has(Cinematics.ShipGreetingCutscene.Flag) && Flat(Hero.Current.transform.position - GangwayFoot) < 7f)
                        { S.Flags.Set(Cinematics.ShipGreetingCutscene.Flag, true); Cinematics.ShipGreetingCutscene.Play(); }
                    }
                    continue;
                }
                // by day: ashore, looking round the town (two stay aboard)
                if (s.stays) { if (Flat(a.transform.position - DeckSpot(s.index)) > 2f) a.SetDestination(DeckSpot(s.index)); continue; }
                if (!s.ashore || Time.time >= s.until && (!a.hasPath || a.remainingDistance < 1f))
                {
                    s.ashore = true;
                    s.until = Time.time + Random.Range(18f, 40f);
                    var p = Town[Random.Range(0, Town.Length)] + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
                    if (NavMesh.SamplePosition(p, out var hit, 5f, NavMesh.AllAreas)) { s.goal = hit.position; a.speed = 1.7f; a.SetDestination(s.goal); }
                }
            }
        }

        void Sail()
        {
            sailing = true;
            Chapter3Story.Mark(Chapter3Story.MetCaptain);
            Chapter3Story.Mark(Chapter3Story.Boarded);
            if (S != null) S.SaveGame();   // a load comes back to the deck, just before she casts off
            Cinematics.StoryCutscenes.Play(Cinematics.StoryCutscenes.SailAway);
        }

        static void Face(Transform t, Vector3 at)
        {
            Vector3 d = at - t.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(d), 360f * Time.deltaTime);
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;
    }
}
