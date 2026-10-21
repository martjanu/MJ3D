using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// The fishmen of Saltreach. By day there are none (they are in the sea). From dusk they crawl up out of the
    /// water at the quay edge, a few at a time and more as the night goes on (<see cref="CoastTime.FishmanTide"/>),
    /// and hunt for whoever is out in the streets. In the black hours the ones that come out are the deep kind:
    /// much stronger, and only then do they use their tricks. Every finished Chapter III quest brings more of them
    /// and makes them harder; rain brings more still. At dawn they walk back into the sea.
    /// Nothing comes out until the first quest is done or the keeper has shown you them.
    /// </summary>
    public class FishmanTide : MonoBehaviour
    {
        public EnemyAI enemyPrefab;
        public EnemyDefinition fishman, deepFishman;
        [Tooltip("Live fishmen at full tide with no quests done (each finished quest adds more).")]
        public int baseCount = 5;
        public int perQuest = 3, maxCount = 24;
        public float spawnEvery = 2.2f;

        public static FishmanTide Current { get; private set; }
        /// <summary>Gallery / testing: ignore the quest gate.</summary>
        public static bool ForceActive;

        readonly List<SpawnSpot> spots = new List<SpawnSpot>();
        readonly List<EnemyAI> live = new List<EnemyAI>();
        readonly Dictionary<EnemyDefinition, EnemyDefinition> scaled = new Dictionary<EnemyDefinition, EnemyDefinition>();
        Transform root, staging;
        float nextSpawn;
        int scaledFor = -1;

        struct SpawnSpot { public Vector3 land, water; }

        void Awake()
        {
            Current = this;
            root = new GameObject("Fishmen").transform; root.SetParent(transform, false);
            var st = new GameObject("Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        void OnDestroy() { if (Current == this) Current = null; }

        IEnumerator Start()
        {
            yield return null;
            // where they come out: all along the quay edge, the piers' feet, the beach by the cove
            for (float x = -144f; x <= 132f; x += 7f) Add(new Vector3(x, 0f, SaltreachMap.QuayZ - 1.6f), new Vector3(x, SaltreachMap.SeaLevel - 1.4f, SaltreachMap.QuayZ + 2.5f));
            for (float x = -200f; x <= -152f; x += 8f) Add(new Vector3(x, 0f, 54f), new Vector3(x, SaltreachMap.SeaLevel - 1.2f, 64f));
        }

        void Add(Vector3 land, Vector3 water)
        {
            if (!NavMesh.SamplePosition(land, out var hit, 3f, NavMesh.AllAreas)) return;
            if (SaltreachMap.InSquare(hit.position)) return;
            water.y = Mathf.Min(water.y, hit.position.y - 1.6f);
            spots.Add(new SpawnSpot { land = hit.position, water = water });
        }

        public static int QuestsDone(GameSession s)
        {
            if (s == null) return 0;
            int n = 0;
            foreach (var id in new[] { CoastManager.SurviveQuest, CoastManager.SurvivorQuest, CoastManager.TideQuest, CoastManager.FishQuest })
                if (s.Quests.StateOf(id) == Quests.QuestState.TurnedIn) n++;
            return n;
        }

        public static bool Unlocked(GameSession s)
        {
            if (ForceActive) return true;
            if (s == null) return false;
            return s.Quests.StateOf(CoastManager.SurviveQuest) == Quests.QuestState.TurnedIn || s.Quests.StateOf(CoastManager.TideQuest) != Quests.QuestState.Unavailable;
        }

        void Update()
        {
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (s == null || s.Clock == null || hero == null || enemyPrefab == null || fishman == null || spots.Count == 0) return;
            for (int i = live.Count - 1; i >= 0; i--) if (live[i] == null || live[i].IsDead) live.RemoveAt(i);
            float hour = s.Clock.Hour;
            float tide = Unlocked(s) ? CoastTime.FishmanTide(hour) : 0f;
            if (tide <= 0f || Cinematics.Cutscene.Active || Time.time < nextSpawn) return;
            nextSpawn = Time.time + spawnEvery;

            int done = QuestsDone(s);
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;
            int target = Mathf.Min(maxCount, Mathf.RoundToInt((baseCount + perQuest * done) * (rain ? 1.6f : 1f) * tide));
            bool black = CoastTime.Blackness(hour) > 0.5f;
            // the keeper's job: in the black hours make sure some of the deep ones come out near the hero
            bool wantDeep = black && s.Quests.StateOf(CoastManager.TideQuest) == Quests.QuestState.Active && CountDeep() < 3;
            if (live.Count >= target && !wantDeep) return;
            SpawnOne(hero.transform.position, black ? deepFishman ?? fishman : fishman, done, rain, wantDeep);
        }

        int CountDeep() { int n = 0; foreach (var e in live) if (e != null && e.Definition != null && deepFishman != null && e.Definition.id == deepFishman.id) n++; return n; }

        /// <summary>Stats for the current progress: every finished quest +20%, rain +25%.</summary>
        EnemyDefinition Scaled(EnemyDefinition def, int done, bool rain)
        {
            int key = done * 2 + (rain ? 1 : 0);
            if (scaledFor != key) { foreach (var v in scaled.Values) if (v != null) Destroy(v); scaled.Clear(); scaledFor = key; }
            if (scaled.TryGetValue(def, out var d) && d != null) return d;
            d = Instantiate(def);
            d.name = def.name;
            float k = (1f + 0.2f * done) * (rain ? 1.25f : 1f);
            d.maxHealth *= k; d.attackDamage *= k; d.xp = Mathf.RoundToInt(d.xp * (1f + 0.15f * done));
            scaled[def] = d;
            return d;
        }

        void SpawnOne(Vector3 heroPos, EnemyDefinition def, int done, bool rain, bool close)
        {
            // a spot in the water near the hero but out of the way (never right on top of them), else the nearest
            int best = -1; float bestScore = float.MaxValue;
            for (int i = 0; i < spots.Count; i++)
            {
                float d = Flat(spots[i].land - heroPos);
                float score = close ? Mathf.Abs(d - 16f) : (d < 18f ? 1000f + d : Mathf.Abs(d - 35f)) + Random.Range(0f, 12f);
                if (score < bestScore) { bestScore = score; best = i; }
            }
            if (best < 0) return;
            var spot = spots[best];
            var e = EnemyFactory.Spawn(enemyPrefab, Scaled(def, done, rain), spot.land, Yaw(spot.water, spot.land), root, staging);
            if (e == null) return;
            live.Add(e);
            e.gameObject.AddComponent<FishmanBrain>().Emerge(spot.water, spot.land);
        }

        /// <summary>The nearest place to walk back into the sea from.</summary>
        public bool NearestWater(Vector3 from, out Vector3 land, out Vector3 water)
        {
            land = water = from;
            float bd = float.MaxValue; bool any = false;
            foreach (var sp in spots) { float d = (sp.land - from).sqrMagnitude; if (d < bd) { bd = d; land = sp.land; water = sp.water; any = true; } }
            return any;
        }

        static float Yaw(Vector3 from, Vector3 to) { var d = to - from; d.y = 0f; return d.sqrMagnitude < 0.001f ? 0f : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Current = null; ForceActive = false; }
    }

    /// <summary>
    /// One fishman: climbs up out of the sea onto the quay, then roams toward the hero (their AI takes over once
    /// they see you). At dawn — or if left far behind — it walks back to the edge and slips under.
    /// </summary>
    public class FishmanBrain : MonoBehaviour
    {
        EnemyAI ai;
        NavMeshAgent agent;
        bool busy, leaving;
        float nextHunt;

        void Awake() { ai = GetComponent<EnemyAI>(); agent = GetComponent<NavMeshAgent>(); }

        public void Emerge(Vector3 water, Vector3 land)
        {
            busy = true;
            if (ai != null) ai.enabled = false;
            if (agent != null) agent.enabled = false;
            transform.position = water;
            StartCoroutine(Climb(water, land));
        }

        IEnumerator Climb(Vector3 water, Vector3 land)
        {
            Vector3 edge = Vector3.Lerp(water, land, 0.55f); edge.y = land.y - 0.3f;
            transform.position = water;
            transform.rotation = Quaternion.LookRotation(Flat(land - water));
            VFX.SpellVfx.Burst(new Vector3(water.x, SaltreachMap.SeaLevel + 0.05f, water.z), 0.9f, new Color(0.7f, 0.85f, 0.9f));
            Audio.AudioDirector.Play(Audio.SfxKind.Gather, 0.5f, 0.6f, water);
            // up the quay wall, a heave over the edge, then onto the stones
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { transform.position = Vector3.Lerp(water, edge, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { transform.position = Vector3.Lerp(edge, land, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            if (agent != null) { agent.enabled = true; agent.Warp(land); }
            if (ai != null) ai.enabled = true;
            busy = false;
        }

        void Update()
        {
            if (busy || ai == null || ai.IsDead) return;
            var s = GameSession.Current;
            var hero = Hero.Current;
            bool day = s != null && s.Clock != null && !CoastTime.IsDark(s.Clock.Hour);
            if ((day || !FishmanTide.Unlocked(s)) && !leaving) { StartCoroutine(BackToSea()); return; }
            if (leaving || hero == null || !hero.IsAlive || ai.IsAggro || Time.time < nextHunt || agent == null || !agent.isOnNavMesh) return;
            // not fighting yet: shamble toward the hero (or into the streets), sniffing them out
            nextHunt = Time.time + Random.Range(2.5f, 4f);
            Vector3 goal = hero.transform.position + new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
            if ((goal - transform.position).sqrMagnitude > 90f * 90f) goal = Vector3.Lerp(transform.position, goal, 0.3f);
            if (NavMesh.SamplePosition(goal, out var hit, 4f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        IEnumerator BackToSea()
        {
            leaving = true;
            var tide = FishmanTide.Current;
            if (tide == null || !tide.NearestWater(transform.position, out var land, out var water)) { Destroy(gameObject); yield break; }
            if (ai != null) ai.enabled = false;
            if (agent != null && agent.isOnNavMesh) { agent.isStopped = false; agent.SetDestination(land); }
            float give = Time.time + 40f;
            while (agent != null && agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > 0.8f) && Time.time < give) yield return null;
            if (agent != null) agent.enabled = false;
            Vector3 from = transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { transform.position = Vector3.Lerp(from, water, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            VFX.SpellVfx.Burst(new Vector3(water.x, SaltreachMap.SeaLevel + 0.05f, water.z), 0.8f, new Color(0.7f, 0.85f, 0.9f));
            Destroy(gameObject);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v; }
    }
}
