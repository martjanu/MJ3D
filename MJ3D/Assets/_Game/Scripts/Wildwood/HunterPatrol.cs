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

        /// <summary>How long one of the region's own people goes on searching a spot with no news of him before he
        /// gives it up and goes back to his round (seconds). It never ended: a party that had once been alerted combed
        /// the same thirty metres for good (the user, 2026-11-15: "three of them mill about by my hiding place").</summary>
        public const float SearchGivesUp = 45f;
        /// <summary>Is the search given up (plain rule, for the tests)? Not by the stars' own searchers, nor while his
        /// party is called to the circle.</summary>
        public static bool GivesUp(float sinceNews, bool starsSearcher, bool called) => !starsSearcher && !called && sinceNews > SearchGivesUp;
        Mode homeMode = Mode.Route;
        /// <summary>No longer wanted (the stars fell): he is walking off, and news of the hero alone turns him back.</summary>
        public bool Leaving { get; private set; }

        /// <summary>The search is called off for him: he walks away to <paramref name="p"/>.</summary>
        public void LeaveFor(Vector3 p)
        {
            Leaving = true; center = p; radius = 4f; searchSince = Time.time; pauseUntil = 0f;
            mode = Mode.Search;
            Go(p);
        }
        float noTrailSince;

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
            homeMode = mode;
            leg = 0;
        }

        /// <summary>The leg of his round he is on (saved with the game).</summary>
        public int Leg => leg;
        /// <summary>A loaded game: he was making for this leg's end, and goes on to it (the round's next step takes him
        /// there, as after any pause).</summary>
        public void ResumeLeg(int saved)
        {
            if (route == null || route.Length == 0) return;
            leg = (((saved - 1) % route.Length) + route.Length) % route.Length;
        }

        public void SearchAround(Vector3 c, float startRadius = 8f)
        {
            center = c; radius = startRadius; searchSince = Time.time; Leaving = false;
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
                    if (wm != null && wm.LastKnownTime > searchSince) { center = wm.LastKnown; radius = 8f; searchSince = wm.LastKnownTime; Leaving = false; }
                    if (Leaving) { if (arrived) Go(Around(center, 4f)); break; }   // (he waits out of the way to be called home)
                    if (route != null && GivesUp(Time.time - searchSince, searcher, inZone)) { GoHome(); break; }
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
                    if (Leaving && next < 0) { if (arrived) Go(Around(center, 4f)); break; }
                    if (next >= 0) { Go(wm.Trail[next]); radius = 6f; center = wm.Trail[next]; noTrailSince = 0f; Leaving = false; }
                    else
                    {
                        // the scent has ended: it casts about for a while, then goes back to where its people walk
                        if (noTrailSince <= 0f) noTrailSince = Time.time;
                        if (route != null && (center - route[0]).sqrMagnitude > 25f * 25f && GivesUp(Time.time - noTrailSince, searcher, inZone)) { GoHome(); break; }
                        if (arrived) Go(Around(center, Mathf.Min(18f, radius += 2f)));
                    }
                    break;
                case Mode.Flee:
                    if (Time.time >= fleeUntil) { mode = afterFlee; if (mode == Mode.Route || mode == Mode.Post) leg = 0; Go(route != null ? route[0] : center); break; }
                    Vector3 away = transform.position - fleeFrom; away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) { var r2 = Random.insideUnitCircle; away = new Vector3(r2.x, 0f, r2.y); }
                    Go(transform.position + away.normalized * 10f);
                    break;
            }
        }

        /// <summary>Nothing found: back to his round or his post; a dog back to its people's ground, nose down again.</summary>
        void GoHome()
        {
            pauseUntil = 0f; noTrailSince = 0f;
            if (senses != null && senses.nose) { center = route[0]; radius = 6f; mode = Mode.Trail; Go(route[0]); return; }
            mode = homeMode == Mode.Post ? Mode.Post : Mode.Route;
            Go(route[mode == Mode.Post ? 0 : leg % route.Length]);
        }

        /// <summary>On the way to the circle he steps out (a brisk walk, not a run): he has somewhere to be.</summary>
        public const float ZoneWalkShare = 0.7f;

        /// <summary>Is a party with this lot called at these stars (plain rule, for the tests)?</summary>
        public static bool Called(float draw, int stars) => draw >= 0f && draw < StarTiers.ZoneShare(stars);

        /// <summary>How far out from the circle's middle a called party makes for (plain rule, for the tests): in a wide
        /// circle anywhere inside it (0: no ring); in a small one, a ring of its own by its lot, from
        /// <see cref="RingNear"/> to <see cref="RingFar"/> metres, so the many who are called stand round the place and
        /// not all on it.</summary>
        public static float RingFor(float draw, float zoneRadius) => zoneRadius >= SmallZone ? 0f : Mathf.Lerp(RingNear, RingFar, Mathf.Clamp01(draw));
        public const float SmallZone = 45f, RingNear = 9f, RingFar = 55f;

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
                // somewhere in the circle, each party its own spot; from there they comb outward like searchers. A small
                // circle would put a hundred of them on one spot (the user, 2026-11-15, a dozen shoulder to shoulder by
                // his hiding place: "the others crowd terribly"): each party keeps its own distance out, by its lot
                Vector3 spot = Around(wm.ZoneCentre, wm.ZoneRadius * 0.6f);
                float ring = RingFor(draw, wm.ZoneRadius);
                if (ring > 0f)
                {
                    Vector3 out2 = transform.position - wm.ZoneCentre; out2.y = 0f;
                    if (out2.sqrMagnitude < 1f) { var r3 = Random.insideUnitCircle.normalized; out2 = new Vector3(r3.x, 0f, r3.y); }
                    // on the side he came from, a little to one side or the other
                    spot = wm.ZoneCentre + Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * out2.normalized * ring;
                }
                SearchAround(spot, Mathf.Min(14f, Mathf.Max(wm.ZoneRadius, 8f)));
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
