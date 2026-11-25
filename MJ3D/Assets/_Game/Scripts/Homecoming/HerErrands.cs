using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Her in Chapter IX's Ashvale (the user, 2026-11-25), put on her by <see cref="AshvaleRuins"/> when she comes out:
    /// <list type="bullet">
    /// <item>Until they meet she stands on the road inside the gate.</item>
    /// <item>After that she keeps her own day (her schedule: about the town, a meal at the inn, the Hollow's mouth at
    /// dusk, asleep at the inn).</item>
    /// <item>She has the shops' keys. Asked for something (her talk's "c9_shop_*" actions), she walks to that counter,
    /// he goes with her, and she opens the shop from behind it (<see cref="KeptCounter"/>). Once he's done, or walks
    /// off, she goes back to her day.</item>
    /// </list>
    /// </summary>
    public class HerErrands : MonoBehaviour
    {
        public const string ToAlchemist = "c9_shop_alchemist", ToSmith = "c9_shop_smith";
        /// <summary>He's at the counter once this near it (m).</summary>
        public const float HeroAtCounter = 3.5f;
        /// <summary>She gives up and goes back to her day when he's this far from the counter for <see cref="WalkedOffSeconds"/>.</summary>
        public const float WalkedOff = 14f, WalkedOffSeconds = 4f;
        /// <summary>...or when the shop has stood shut this long with him not using it (s).</summary>
        public const float IdleSeconds = 90f;

        public static HerErrands Current { get; private set; }

        enum Phase { Waiting, Day, Going, Serving }
        Phase phase;
        NpcBrain brain;
        Transform roadSpot;
        KeptCounter counter;
        float awayFor, idleSince, giveUpAt;
        bool openedOnce;

        /// <summary>Is she behind this counter now, ready to serve?</summary>
        public bool ServingAt(KeptCounter c) => phase == Phase.Serving && counter == c;
        /// <summary>Is she on her way to it?</summary>
        public bool GoingTo(KeptCounter c) => phase == Phase.Going && counter == c;

        /// <summary>The errand's end (plain rule, for the tests): he has walked off for long enough, or left the shop
        /// shut long enough.</summary>
        public static bool ErrandOver(float awaySeconds, float idleSeconds) => awaySeconds >= WalkedOffSeconds || idleSeconds >= IdleSeconds;

        /// <summary>She came out; <paramref name="road"/> is where she stands until they meet.</summary>
        public void Begin(Transform road)
        {
            roadSpot = road;
            brain = GetComponent<NpcBrain>();
            if (HomecomingStory.Has(HomecomingStory.MetHer)) { phase = Phase.Day; return; }
            phase = Phase.Waiting;
            brain.Direct(true);
            if (brain.Agent != null && brain.Agent.isOnNavMesh) { brain.Agent.Warp(road.position); brain.Agent.ResetPath(); }
            transform.rotation = road.rotation;
        }

        void OnEnable()
        {
            Current = this;
            Dialogue.DialogueActions.Register(ToAlchemist, () => Go(KeptCounter.Alchemist));
            Dialogue.DialogueActions.Register(ToSmith, () => Go(KeptCounter.Smith));
        }

        void OnDisable()
        {
            if (Current == this) Current = null;
            Dialogue.DialogueActions.Unregister(ToAlchemist);
            Dialogue.DialogueActions.Unregister(ToSmith);
        }

        void Go(string shopId)
        {
            var c = KeptCounter.Find(shopId);
            if (c == null || c.standAt == null || brain == null) return;
            counter = c;
            phase = Phase.Going;
            openedOnce = false;
            giveUpAt = Time.time + 150f;
            brain.Direct(true);
            var agent = brain.Agent;
            Vector3 to = c.standAt.position;
            if (NavMesh.SamplePosition(to, out var hit, 2f, NavMesh.AllAreas)) to = hit.position;
            if (agent != null && agent.isOnNavMesh) agent.SetDestination(to);
            UIMessageEvent.Show(Cinematics.Romance.Name + ": \"Come on, then. I've the keys to " + c.place + ".\"", new Color(0.85f, 0.85f, 0.75f));
        }

        /// <summary>Open the shop at the counter she's serving (by him clicking it, or once he comes up to it).</summary>
        public void OpenShop(KeptCounter c)
        {
            if (!ServingAt(c)) return;
            openedOnce = true;
            idleSince = Time.time;
            EventBus.Publish(new ServiceRequestedEvent { serviceId = KeptCounter.ShopFor(c.shopId, Cinematics.Romance.IsLira), point = null });
        }

        void Update()
        {
            if (brain == null) return;
            switch (phase)
            {
                case Phase.Waiting:
                    // met on the road: from now on her own day
                    if (HomecomingStory.Has(HomecomingStory.MetHer) && !Cinematics.Cutscene.Active) { phase = Phase.Day; brain.Direct(false); }
                    break;
                case Phase.Going:
                {
                    var agent = brain.Agent;
                    bool there = agent == null || !agent.isOnNavMesh || (!agent.pathPending && agent.remainingDistance <= 0.4f);
                    if (there) { phase = Phase.Serving; idleSince = Time.time; awayFor = 0f; FaceCounter(); }
                    else if (Time.time >= giveUpAt) Release();
                    break;
                }
                case Phase.Serving:
                {
                    var hero = Hero.Current;
                    if (hero == null) break;
                    float d = Vector3.Distance(hero.transform.position, counter.InteractPoint);
                    bool shopOpen = UI.ShopWindow.Current != null && UI.ShopWindow.Current.IsOpen;
                    if (!openedOnce && d <= HeroAtCounter && !Cinematics.Cutscene.Active) OpenShop(counter);
                    if (shopOpen) idleSince = Time.time;
                    awayFor = d > WalkedOff ? awayFor + Time.deltaTime : 0f;
                    if (!shopOpen && ErrandOver(awayFor, Time.time - idleSince)) Release();
                    break;
                }
            }
        }

        void FaceCounter()
        {
            Vector3 dir = counter.InteractPoint - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        void Release()
        {
            phase = Phase.Day;
            counter = null;
            brain.Direct(false);
        }
    }
}
