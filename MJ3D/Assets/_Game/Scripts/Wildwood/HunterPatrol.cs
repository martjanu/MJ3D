using Ashvale.AI;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// How a hunter moves while he isn't chasing anyone (<see cref="EnemyAI.IsIdle"/>), at a walk:
    /// <list type="bullet">
    /// <item><b>Route</b>: walks his patrol's points in a loop, pausing at each.</item>
    /// <item><b>Post</b>: stands at his post (a bridge, a crossroads), looking down the road.</item>
    /// <item><b>Search</b>: combs the ground around where the hero was last seen, a little wider as time goes on.</item>
    /// <item><b>Trail</b>: a dog with its nose down, following the hero's trail (<see cref="HeroTrail"/>); with none to
    /// follow it sniffs about like a searcher.</item>
    /// <item><b>Flee</b>: a volunteer or a traveller running off from the hero, then back to searching.</item>
    /// </list>
    /// Stops while his <see cref="HunterSenses"/> is half aware (he stands and looks). His AI's home follows him, so a
    /// chase given up ends near where it began, not back at the region's start.
    /// </summary>
    [RequireComponent(typeof(EnemyAI))]
    public class HunterPatrol : MonoBehaviour
    {
        public enum Mode { Route, Post, Search, Trail, Flee }

        public Mode mode = Mode.Route;
        /// <summary>Sent by the stars (the <see cref="SearchDirector"/> may call him off); not one of the region's own.</summary>
        public bool searcher;
        /// <summary>Goes at its full pace even while idle (the bear after the honey).</summary>
        public bool hurry;
        /// <summary>His party's lot, 0..1 (the same for all of a party; below 0: never called, a posted guard or a
        /// searcher). While the stars' share (<see cref="StarTiers.ZoneShare"/>) is above it, his party leaves its round
        /// and makes for the circle the hunt believes the hero is in (<see cref="WildwoodManager.ZoneCentre"/>).</summary>
        public float draw = -1f;
        bool inZone; int zoneStamp = -1; float zoneFar;

        const float WalkShare = 0.42f, Think = 0.5f;

        EnemyAI ai;
        HunterSenses senses;
        NavMeshAgent agent;
        Vector3[] route;
        int leg;
        Vector3 center, fleeFrom;
        float radius, nextThink, pauseUntil, fleeUntil, searchSince;
        Mode afterFlee = Mode.Search;
        bool stopped;

        void Awake()
        {
            ai = GetComponent<EnemyAI>();
            senses = GetComponent<HunterSenses>();
            agent = GetComponent<NavMeshAgent>();
            nextThink = Random.value * Think;
        }

        public void Walk(Vector3[] points, bool post)
        {
            route = points != null && points.Length > 0 ? points : new[] { transform.position };
            mode = post ? Mode.Post : Mode.Route;
            leg = 0;
        }

        public void SearchAround(Vector3 c, float startRadius = 8f)
        {
            center = c; radius = startRadius; searchSince = Time.time;
            if (mode != Mode.Trail && mode != Mode.Flee) mode = Mode.Search;
            pauseUntil = 0f;
        }

        public void FollowTrail() { mode = Mode.Trail; pauseUntil = 0f; }

        public void FleeFrom(Vector3 from, float seconds)
        {
            if (mode != Mode.Flee) afterFlee = mode == Mode.Post || mode == Mode.Route ? mode : Mode.Search;
            fleeFrom = from; fleeUntil = Time.time + seconds; mode = Mode.Flee;
            center = from; radius = 10f;
            nextThink = 0f;
        }

        void Update()
        {
            if (ai == null || ai.IsDead || !ai.enabled || agent == null || !agent.enabled || !agent.isOnNavMesh) return;
            if (!ai.IsIdle) { ai.IdleSpeedShare = 1f; return; }
            bool fleeing = mode == Mode.Flee && Time.time < fleeUntil;
            ai.IdleSpeedShare = fleeing || hurry ? 1f : inZone && zoneFar > 0f ? ZoneWalkShare : WalkShare;
            if (!fleeing && senses != null && senses.Awareness >= 0.45f)
            {
                // something caught his eye or ear: he stops and looks
                if (!stopped) { agent.ResetPath(); stopped = true; }
                return;
            }
            stopped = false;
            if (Time.time < nextThink) return;
            nextThink = Time.time + Think;
            ai.SetHome(transform.position);
            bool arrived = !agent.pathPending && (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.6f);
            var wm = WildwoodManager.Current;
            CalledToTheZone(wm);
            switch (mode)
            {
                case Mode.Post:
                    if (route != null && (transform.position - route[0]).sqrMagnitude > 2.25f) { if (arrived) Go(route[0]); }
                    else if (route != null && route.Length > 1)
                    {
                        Vector3 look = route[1] - route[0]; look.y = 0f;
                        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 90f * Think);
                    }
                    break;
                case Mode.Route:
                    if (route == null) break;
                    if (arrived)
                    {
                        if (pauseUntil <= 0f) { pauseUntil = Time.time + Random.Range(1f, 3.5f); break; }
                        if (Time.time < pauseUntil) break;
                        pauseUntil = 0f;
                        leg = (leg + 1) % route.Length;
                        Go(route[leg]);
                    }
                    break;
                case Mode.Search:
                    if (wm != null && wm.LastKnownTime > searchSince) { center = wm.LastKnown; radius = 8f; searchSince = wm.LastKnownTime; }
                    if (arrived)
                    {
                        if (pauseUntil <= 0f) { pauseUntil = Time.time + Random.Range(1.5f, 4f); break; }
                        if (Time.time < pauseUntil) break;
                        pauseUntil = 0f;
                        radius = Mathf.Min(StarTiers.On && wm != null && wm.Search != null ? StarTiers.SearchRadius(wm.Search.Stars) : 28f, radius + 2f);
                        Go(Around(center, radius));
                    }
                    break;
                case Mode.Trail:
                    int next = wm != null ? wm.Trail.NextFor(transform.position, 16f) : -1;
                    if (next >= 0) { Go(wm.Trail[next]); radius = 6f; center = wm.Trail[next]; }
                    else if (arrived) Go(Around(center, Mathf.Min(18f, radius += 2f)));
                    break;
                case Mode.Flee:
                    if (Time.time >= fleeUntil) { mode = afterFlee; if (mode == Mode.Route || mode == Mode.Post) leg = 0; Go(route != null ? route[0] : center); break; }
                    Vector3 away = transform.position - fleeFrom; away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) { var r2 = Random.insideUnitCircle; away = new Vector3(r2.x, 0f, r2.y); }
                    Go(transform.position + away.normalized * 10f);
                    break;
            }
        }

        /// <summary>On the way to the circle he steps out (a brisk walk, not a run): he has somewhere to be.</summary>
        public const float ZoneWalkShare = 0.7f;

        /// <summary>Is a party with this lot called at these stars (plain rule, for the tests)?</summary>
        public static bool Called(float draw, int stars) => draw >= 0f && draw < StarTiers.ZoneShare(stars);

        /// <summary>The stars call his party in, or let it go back to its round.</summary>
        void CalledToTheZone(WildwoodManager wm)
        {
            if (searcher || draw < 0f || !StarTiers.On || wm == null || wm.Search == null || mode == Mode.Flee || mode == Mode.Post) return;
            bool called = wm.ZoneOn && Called(draw, wm.Search.Stars);
            if (called)
            {
                Vector3 to = wm.ZoneCentre - transform.position; to.y = 0f;
                zoneFar = to.magnitude > wm.ZoneRadius + 15f ? 1f : 0f;
                if (inZone && zoneStamp == wm.ZoneStamp) return;
                inZone = true; zoneStamp = wm.ZoneStamp;
                // somewhere in the circle, each party its own spot; from there they comb outward like searchers
                SearchAround(Around(wm.ZoneCentre, wm.ZoneRadius * 0.6f), Mathf.Min(14f, wm.ZoneRadius));
                if (senses != null && senses.nose) FollowTrail();
                Go(center);
            }
            else if (inZone)
            {
                inZone = false; zoneFar = 0f; zoneStamp = -1;
                if (senses != null && senses.nose) { SearchAround(route != null ? route[0] : transform.position); FollowTrail(); }
                else if (route != null) { mode = Mode.Route; pauseUntil = 0f; Go(route[leg % route.Length]); }
            }
        }

        /// <summary>A point on the ground within <paramref name="r"/> of <paramref name="c"/> (flat: a sphere's height put
        /// it metres off the NavMesh, and the searcher stood still).</summary>
        static Vector3 Around(Vector3 c, float r) { var d = Random.insideUnitCircle * r; return new Vector3(c.x + d.x, c.y, c.z + d.y); }

        void Go(Vector3 p)
        {
            p = WildwoodGround.Snap(p);   // on the hills the spot's height is the ground's there, not his own
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }
    }
}
