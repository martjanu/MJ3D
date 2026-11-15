using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Brings the Wildwood's hunters out (none are saved in the scene or the save):
    /// <list type="bullet">
    /// <item>The region's own: each <see cref="PatrolMarker"/> becomes its group when the region begins (the day-only
    /// ones only by day).</item>
    /// <item>The stars' search parties: as many as <see cref="SearchParties.Wanted"/> (at most 8, fewer at night, fewer and
    /// weaker after three deaths since the last save), sent out in pairs of the region's kinds to comb the ground where
    /// the hero was last seen; the dogs go on his trail. They come in out of sight: 35–60 m off, outside the camera's
    /// view, with no line of sight to him. When the stars fall, the ones far off and out of view are called back.</item>
    /// </list>
    /// </summary>
    public class SearchDirector : MonoBehaviour
    {
        [SerializeField] EnemyAI enemyPrefab;
        [SerializeField] HunterSpec[] specs;

        public const float SpawnMin = 35f, SpawnMax = 60f, CallOffBeyond = 45f;

        readonly List<HunterSenses> searchers = new List<HunterSenses>();
        readonly List<HunterSenses> placed = new List<HunterSenses>();
        readonly List<HunterSenses> exitWatch = new List<HunterSenses>();
        WildwoodRegion region;
        Transform root, staging;
        float nextCheck;
        int partyIndex;

        public int SearcherCount => searchers.Count;

        void Awake()
        {
            var st = new GameObject("Hunter Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        HunterSpec Spec(HunterKind k)
        {
            if (specs != null) foreach (var s in specs) if (s != null && s.kind == k && s.def != null) return s;
            return null;
        }

        /// <summary>A new region (or the first): everything out there goes, the region's own come out.</summary>
        public void RegionBegan(WildwoodRegion region)
        {
            if (root != null) Destroy(root.gameObject);
            searchers.Clear(); placed.Clear(); exitWatch.Clear();
            this.region = region;
            if (region == null) return;
            root = new GameObject("Hunters").transform;
            root.SetParent(region.transform, false);
            float hour = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
            bool day = Stealth.Daylight(hour) > 0.8f;
            foreach (var m in region.GetComponentsInChildren<PatrolMarker>(true))
            {
                if ((m.dayOnly && !day) || (m.nightOnly && day)) continue;
                var route = m.Route();
                float draw = m.post ? -1f : Random.value;   // the party's lot for the stars' call (HunterPatrol.draw)
                for (int i = 0; i < m.group.Length; i++)
                {
                    Vector3 at = WildwoodGround.Snap(route[0] + new Vector3((i % 2) * 1.4f, 0f, (i / 2) * 1.4f));
                    if (NavMesh.SamplePosition(at, out var onMesh, 6f, NavMesh.AllAreas)) at = onMesh.position;
                    var spec = Spec(m.group[i]);
                    if (spec != null && spec.animal) { SpawnAnimal(spec, at, route, m.post); continue; }
                    var h = Spawn(m.group[i], at, Random.Range(0f, 360f));
                    if (h == null) continue;
                    var p = h.GetComponent<HunterPatrol>();
                    if (h.nose) { p.SearchAround(route[0]); p.FollowTrail(); }
                    else p.Walk(route, m.post);
                    p.draw = draw;
                    h.sleeper = m.sleeper;
                    placed.Add(h);
                }
            }
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 1f;
            var wm = WildwoodManager.Current;
            var hero = Hero.Current;
            if (wm == null || wm.Search == null || hero == null || !hero.IsAlive || root == null) return;
            searchers.RemoveAll(h => h == null || (h.Ai != null && h.Ai.IsDead));
            float hour = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
            int want = wm.BossFight || FenFire.Burning ? 0 : SearchParties.Wanted(wm.Search, wm.Eased, hour);   // nobody comes looking while the fen burns
            int active = 0;
            foreach (var h in searchers) if (!h.KnockedOut) active++;
            if (active < want) SendParty(wm, hero, want - active);
            else if (active > want) CallOff(hero, active - want);
            WatchTheExit(wm, hero);
        }

        /// <summary>High stars: two hunters stand at the way out (brought in out of sight); low again, they leave when unseen.</summary>
        void WatchTheExit(WildwoodManager wm, Hero hero)
        {
            exitWatch.RemoveAll(h => h == null || (h.Ai != null && h.Ai.IsDead));
            int stars = wm.Search.Stars;
            var exit = region != null ? region.GetComponentInChildren<RegionExit>() : null;
            if (exit == null || wm.BossFight || FenFire.Burning) return;
            if (stars >= SearchParties.ExitWatchFrom && exitWatch.Count == 0)
            {
                var cam = Camera.main;
                Vector3 e = exit.transform.position;
                if (InView(cam, e) || (e - hero.transform.position).sqrMagnitude < 25f * 25f) return;   // never pops up in front of him
                var kinds = SearchParties.ExitWatch(wm.Region);
                for (int i = 0; i < kinds.Length; i++)
                {
                    Vector3 at = e + new Vector3(i == 0 ? -2.5f : 2.5f, 0f, -3f);
                    if (NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas)) at = hit.position;
                    var h = Spawn(kinds[i], at, 180f);
                    if (h == null) continue;
                    h.GetComponent<HunterPatrol>().Walk(new[] { at }, true);
                    exitWatch.Add(h);
                }
            }
            else if (stars <= SearchParties.ExitWatchUntil && exitWatch.Count > 0)
            {
                var cam = Camera.main;
                for (int i = exitWatch.Count - 1; i >= 0; i--)
                {
                    var h = exitWatch[i];
                    if (h.Ai.IsAggro || h.KnockedOut || InView(cam, h.transform.position)) continue;
                    exitWatch.RemoveAt(i);
                    Destroy(h.gameObject);
                }
            }
        }

        void SendParty(WildwoodManager wm, Hero hero, int room)
        {
            int stars = wm.Search.Stars;
            var kinds = SearchParties.Party(wm.Region, partyIndex++, stars);
            float strong = StarTiers.On ? StarTiers.Strength(stars) : 1f;
            Vector3 focus = wm.LastKnownTime > 0f ? wm.LastKnown : hero.transform.position;
            if (!HiddenSpot(hero, out var at)) return;
            for (int i = 0; i < kinds.Length && i < room; i++)
            {
                var h = Spawn(kinds[i], WildwoodGround.Snap(at + new Vector3(i * 1.3f, 0f, 0f)), Random.Range(0f, 360f));
                if (h == null) continue;
                var p = h.GetComponent<HunterPatrol>();
                p.searcher = true;
                p.SearchAround(focus, 10f);
                if (h.nose) p.FollowTrail();
                if (strong > 1.001f) { h.Ai.Damageable.Health.SetMax(h.Ai.Damageable.Health.Max * strong, true); h.Ai.Damageable.Health.Fill(); }   // sent at these stars: hardier
                if (wm.Eased) h.Ai.Damageable.Health.Drain(h.Ai.Damageable.Health.Max * (1f - wm.Tuning.easedStrength));
                searchers.Add(h);
            }
        }

        /// <summary>The stars fell: searchers far off and out of view go home (they just leave).</summary>
        void CallOff(Hero hero, int surplus)
        {
            var cam = Camera.main;
            for (int i = searchers.Count - 1; i >= 0; i--)
            {
                var h = searchers[i];
                if (h == null || h.Ai.IsAggro || h.KnockedOut) continue;
                Vector3 p = h.transform.position;
                if ((p - hero.transform.position).sqrMagnitude < CallOffBeyond * CallOffBeyond || InView(cam, p)) continue;
                searchers.RemoveAt(i);
                Destroy(h.gameObject);
                return;   // one at a time
            }
            // none of them is far off: the ones no longer wanted turn and walk away (they used to comb the ground round
            // his last known place for good, never far enough off to be called back: the user, 2026-11-15, "three of
            // them mill about by my hiding place"); once out of sight and far off they are gone, as above
            Vector3 hp = hero.transform.position;
            for (int i = searchers.Count - 1; i >= 0 && surplus > 0; i--)
            {
                var h = searchers[i];
                if (h == null || h.Ai.IsAggro || h.KnockedOut) continue;
                surplus--;
                var patrol = h.GetComponent<HunterPatrol>();
                if (patrol == null || patrol.Leaving) continue;
                Vector3 away = h.transform.position - hp; away.y = 0f;
                if (away.sqrMagnitude < 1f) { var r2 = Random.insideUnitCircle.normalized; away = new Vector3(r2.x, 0f, r2.y); }
                Vector3 to = WildwoodGround.Snap(hp + away.normalized * WalksOffTo);
                if (NavMesh.SamplePosition(to, out var hit, 12f, NavMesh.AllAreas)) patrol.LeaveFor(hit.position);
            }
        }

        /// <summary>How far from him a searcher who is no longer wanted walks before he is gone (m).</summary>
        public const float WalksOffTo = 85f;

        /// <summary>A place to bring someone in unseen: on the NavMesh, 35–60 m from the hero, off camera, no sight line.</summary>
        bool HiddenSpot(Hero hero, out Vector3 at)
        {
            var cam = Camera.main;
            Vector3 hp = hero.transform.position;
            for (int tries = 0; tries < 24; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(SpawnMin, SpawnMax);
                Vector3 p = WildwoodGround.Snap(hp + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
                if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) continue;
                p = hit.position;
                if (InView(cam, p)) continue;
                if (Combat.CombatQuery.HasLineOfSight(hp + Vector3.up * 1.5f, p + Vector3.up * 1.5f, Core.Layers.WallMask) && (p - hp).sqrMagnitude < 50f * 50f) continue;
                at = p; return true;
            }
            at = hp; return false;
        }

        static bool InView(Camera cam, Vector3 p)
        {
            if (cam == null) return false;
            Vector3 v = cam.WorldToViewportPoint(p + Vector3.up);
            return v.z > 0f && v.x > -0.15f && v.x < 1.15f && v.y > -0.15f && v.y < 1.15f;
        }

        /// <summary>An animal: its own AI's eyes (not the hunt's), going for whoever is nearest; it wanders its marker's
        /// ground (or lies in wait at a post: the bear's den, a snake in the reeds).</summary>
        void SpawnAnimal(HunterSpec spec, Vector3 at, Vector3[] route, bool post)
        {
            if (enemyPrefab == null || spec.def == null) return;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, spec.def, at, Random.Range(0f, 360f), root, staging);
            e.gameObject.AddComponent<WildAnimal>();
            var p = e.gameObject.AddComponent<HunterPatrol>();
            if (post || route.Length < 2) p.SearchAround(route[0], 6f); else p.Walk(route, false);
        }

        /// <summary>Brings an animal out at a spot (the pinewood: another bear comes down for the honey if none is left).</summary>
        public void BringAnimal(HunterKind kind, Vector3 at)
        {
            var spec = Spec(kind);
            if (spec == null || !spec.animal || root == null) return;
            at = WildwoodGround.Snap(at);
            if (NavMesh.SamplePosition(at, out var hit, 8f, NavMesh.AllAreas)) at = hit.position;
            SpawnAnimal(spec, at, new[] { at }, true);
        }

        HunterSenses Spawn(HunterKind kind, Vector3 at, float yaw)
        {
            var spec = Spec(kind);
            if (spec == null || enemyPrefab == null) return null;
            var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, spec.def, at, yaw, root, staging);
            var senses = e.gameObject.AddComponent<HunterSenses>();
            senses.Configure(spec);
            e.gameObject.AddComponent<HunterPatrol>();
            return senses;
        }
    }
}
