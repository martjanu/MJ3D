using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Coast
{
    /// <summary>
    /// The fishmen of Saltreach. By day there are none (they are in the sea) — unless it rains: then some come up even by day. From dusk they crawl up out of the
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
        public int baseCount = 6;
        [Tooltip("The ceiling with no quests done; rain lets this many more out.")]
        public int maxCount = 8, rainExtra = 4;
        /// <summary>Each finished quest: this many more at full tide, and the ceiling this much higher.</summary>
        const float PerQuest = 1f, CapPerQuest = 1.5f;
        /// <summary>Daytime rain: a share of the night's numbers come up out of the grey water.</summary>
        public const float RainDayTide = 0.35f;
        /// <summary>The full-moon frenzy: health, damage and speed multipliers.</summary>
        public const float MoonHealth = 0.6f, MoonDamage = 1.6f, MoonSpeed = 1.3f;
        [Tooltip("The frenzied nights (the keeper out in town): this many more, all hunting him.")]
        public int frenzyExtra = 10;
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
            for (float x = -144f; x <= 125f; x += 7f) Add(new Vector3(x, 0f, SaltreachMap.QuayZ - 1.6f), new Vector3(x, SaltreachMap.SeaLevel - 1.4f, SaltreachMap.QuayZ + 2.5f));
            for (float x = -200f; x <= -152f; x += 8f) Add(new Vector3(x, 0f, 54f), new Vector3(x, SaltreachMap.SeaLevel - 1.2f, 64f));
            // along both sides of the breakwater: only on the frenzied walk home, when they come for the keeper there
            for (float z = 52f; z <= 92f; z += 5f)
            {
                float x = 134f + (z - 46f) * 4f / 50f;
                foreach (float side in new[] { -1f, 1f })
                    if (NavMesh.SamplePosition(new Vector3(x + side * 2.2f, 0f, z), out var h, 2.5f, NavMesh.AllAreas))
                        breakwater.Add(new SpawnSpot { land = h.position, water = new Vector3(x + side * 7.5f, SaltreachMap.SeaLevel - 1.4f, z) });
            }
        }

        readonly List<SpawnSpot> breakwater = new List<SpawnSpot>();

        /// <summary>How many live fishmen stand within <paramref name="r"/> of a point (the gates count them).</summary>
        public int CountNear(Vector3 p, float r)
        {
            int n = 0; float r2 = r * r;
            foreach (var e in live) if (e != null && !e.IsDead && (e.transform.position - p).sqrMagnitude <= r2) n++;
            return n;
        }

        void Add(Vector3 land, Vector3 water)
        {
            if (!NavMesh.SamplePosition(land, out var hit, 3f, NavMesh.AllAreas)) return;
            if (SaltreachMap.InSquare(hit.position) || SaltreachMap.FishmenAvoid(hit.position)) return;
            water.y = Mathf.Min(water.y, hit.position.y - 1.6f);
            spots.Add(new SpawnSpot { land = hit.position, water = water });
        }

        public static int QuestsDone(GameSession s)
        {
            if (s == null) return 0;
            int n = 0;
            foreach (var id in new[] { CoastManager.SurviveQuest, CoastManager.SurvivorQuest, CoastManager.TideQuest, CoastManager.FishQuest,
                                       Chapter3Story.PartsQuest, Chapter3Story.OilQuest, Chapter3Story.ShoreQuest, Chapter3Story.HomeQuest })
                if (s.Quests.StateOf(id) == Quests.QuestState.TurnedIn) n++;
            return n;
        }

        public static bool Unlocked(GameSession s)
        {
            if (ForceActive) return true;
            if (s == null) return false;
            return s.Quests.StateOf(CoastManager.SurviveQuest) == Quests.QuestState.TurnedIn || s.Quests.StateOf(CoastManager.TideQuest) != Quests.QuestState.Unavailable;
        }

        float lastHour = -1f;
        bool placedOnLoad;

        void Update()
        {
            var s = GameSession.Current;
            var hero = Hero.Current;
            // dawn (or waking up after sleeping through the night): some of them stay behind in the town
            if (s != null && s.Clock != null && hero != null && spots.Count > 0)
            {
                float hh = s.Clock.Hour;
                bool dayNow = !CoastTime.IsDark(hh);
                if (lastHour >= 0f && dayNow && CoastTime.IsDark(lastHour)) PlaceLurkers(hero.transform.position);
                else if (!placedOnLoad && dayNow && !Cinematics.Cutscene.Active) PlaceLurkers(hero.transform.position);
                placedOnLoad = true;
                lastHour = hh;
            }
            if (s == null || s.Clock == null || hero == null || enemyPrefab == null || fishman == null || spots.Count == 0) return;
            for (int i = live.Count - 1; i >= 0; i--) if (live[i] == null || live[i].IsDead) live.RemoveAt(i);
            float hour = s.Clock.Hour;
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;
            float tide = Unlocked(s) ? Mathf.Max(CoastTime.FishmanTide(hour), rain ? RainDayTide : 0f) : 0f;
            if (tide <= 0f || Cinematics.Cutscene.Active || Time.time < nextSpawn) return;
            nextSpawn = Time.time + spawnEvery;

            int done = QuestsDone(s);
            bool frenzy = Chapter3Story.Frenzy;
            int cap = maxCount + Mathf.RoundToInt(CapPerQuest * done) + (rain ? rainExtra : 0) + (frenzy ? frenzyExtra : 0);
            int target = Mathf.Min(cap, Mathf.RoundToInt(((baseCount + PerQuest * done) * (rain ? 1.3f : 1f) + (frenzy ? frenzyExtra : 0)) * Mathf.Max(tide, frenzy ? 0.6f : 0f)));
            if (frenzy) nextSpawn = Time.time + spawnEvery * 0.5f;
            bool black = CoastTime.Blackness(hour) > 0.5f;
            // the keeper's job: in the black hours make sure some of the deep ones come out near the hero
            bool wantDeep = black && s.Quests.StateOf(CoastManager.TideQuest) == Quests.QuestState.Active && CountDeep() < 3;
            if (live.Count >= target && !wantDeep) return;
            var focus = Chapter3Story.FrenzyFocus;
            Vector3 near = focus != null ? focus.position : hero.transform.position;
            SpawnOne(near, black ? deepFishman ?? fishman : fishman, done, rain, wantDeep || focus != null);
        }

        int CountDeep() { int n = 0; foreach (var e in live) if (e != null && e.Definition != null && deepFishman != null && e.Definition.id == deepFishman.id) n++; return n; }

        /// <summary>Stats for the current progress: every finished quest +20%, rain +25%. Under the full moon they come
        /// up frenzied: hitting much harder and faster, but with less in them (60% of the health).</summary>
        EnemyDefinition Scaled(EnemyDefinition def, int done, bool rain)
        {
            bool moon = Chapter3Story.MoonNight;
            int key = done * 4 + (rain ? 1 : 0) + (moon ? 2 : 0);
            if (scaledFor != key) { foreach (var v in scaled.Values) if (v != null) Destroy(v); scaled.Clear(); scaledFor = key; }
            if (scaled.TryGetValue(def, out var d) && d != null) return d;
            d = Instantiate(def);
            d.name = def.name;
            float k = (1f + 0.2f * done) * (rain ? 1.25f : 1f);
            d.maxHealth *= k; d.attackDamage *= k; d.xp = Mathf.RoundToInt(d.xp * (1f + 0.15f * done));
            if (moon) { d.maxHealth *= MoonHealth; d.attackDamage *= MoonDamage; d.moveSpeed *= MoonSpeed; d.displayName = "Frenzied " + def.displayName; }
            scaled[def] = d;
            return d;
        }

        void SpawnOne(Vector3 heroPos, EnemyDefinition def, int done, bool rain, bool close)
        {
            // a spot in the water near the hero but out of the way (never right on top of them), else the nearest
            var pool = spots;
            if (Chapter3Story.Frenzy && breakwater.Count > 0 && heroPos.x > 110f && heroPos.z > 40f) pool = breakwater;
            int best = -1; float bestScore = float.MaxValue;
            for (int i = 0; i < pool.Count; i++)
            {
                float d = Flat(pool[i].land - heroPos);
                float score = close ? Mathf.Abs(d - 16f) + Random.Range(0f, 6f) : (d < 18f ? 1000f + d : Mathf.Abs(d - 35f)) + Random.Range(0f, 12f);
                if (score < bestScore) { bestScore = score; best = i; }
            }
            if (best < 0) return;
            var spot = pool[best];
            var e = EnemyFactory.Spawn(enemyPrefab, Scaled(def, done, rain), spot.land, Yaw(spot.water, spot.land), root, staging);
            if (e == null) return;
            live.Add(e);
            FishmanLook.Dim(e.transform);
            if (Chapter3Story.MoonNight) FishmanBrain.Frenzied(e);
            e.gameObject.AddComponent<FishmanBrain>().Emerge(spot.water, spot.land, close);
        }

        // ---------------- the ones that stay behind by day ----------------

        /// <summary>
        /// Some never go back to the sea: by day they wait in cellars, upstairs in the empty houses and in the shade
        /// between them, for you to stumble on. More after every finished quest; now and then a whole pack in one cellar.
        /// </summary>
        public void PlaceLurkers(Vector3 heroPos)
        {
            var s = GameSession.Current;
            if (!Unlocked(s) || enemyPrefab == null || fishman == null) return;
            int done = QuestsDone(s);
            int n = Mathf.Min(12, Mathf.RoundToInt(1f + 1.3f * done));
            foreach (var e in live) if (e != null && !e.IsDead && e.TryGetComponent(out FishmanBrain b) && b.Lurker) n--;
            if (n <= 0) return;
            var houses = Object.FindObjectsByType<HouseLevels>(FindObjectsSortMode.None);
            var cellars = new List<HouseLevels>(); var uppers = new List<HouseLevels>();
            foreach (var h in houses) { if (h.cellarFloorY < -0.5f) cellars.Add(h); if (h.upperFloorY > 0.5f) uppers.Add(h); }
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;
            // sometimes a pack of them huddled together down in one cellar
            if (cellars.Count > 0 && Random.value < Mathf.Min(0.7f, 0.25f + 0.07f * done))
            {
                var h = cellars[Random.Range(0, cellars.Count)];
                int pack = Random.Range(4, 7);
                for (int i = 0; i < pack; i++)
                    if (InHouse(h, h.cellarFloorY, heroPos, out var p)) SpawnLurker(p, done, rain, h, 1);
            }
            for (int i = 0, tries = 0; i < n && tries < n * 6; tries++)
            {
                float r = Random.value;
                bool ok; Vector3 p; HouseLevels where = null; int level = 0;
                if (r < 0.4f && cellars.Count > 0) { where = cellars[Random.Range(0, cellars.Count)]; level = 1; ok = InHouse(where, where.cellarFloorY, heroPos, out p); }
                else if (r < 0.75f && uppers.Count > 0) { where = uppers[Random.Range(0, uppers.Count)]; level = 3; ok = InHouse(where, where.upperFloorY, heroPos, out p); }
                else ok = InShade(houses, heroPos, out p);
                if (!ok) continue;
                SpawnLurker(p, done, rain, where, level);
                i++;
            }
        }

        internal static Bounds Footprint(HouseLevels h)
        {
            bool any = false; var b = new Bounds(h.transform.position, Vector3.zero);
            foreach (var r in h.ground) if (r != null) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) b = new Bounds(h.transform.position, new Vector3(8f, 4f, 8f));
            return b;
        }

        /// <summary>A free spot on one floor of a house (the cellar or upstairs), not right where the hero is.</summary>
        static bool InHouse(HouseLevels h, float floorY, Vector3 heroPos, out Vector3 p)
        {
            p = Vector3.zero;
            var b = Footprint(h);
            float y = h.transform.position.y + floorY;
            for (int k = 0; k < 10; k++)
            {
                var q = new Vector3(b.center.x + Random.Range(-b.extents.x, b.extents.x) * 0.7f, y + 0.3f, b.center.z + Random.Range(-b.extents.z, b.extents.z) * 0.7f);
                if (!NavMesh.SamplePosition(q, out var hit, 2f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - y) > 0.8f || !b.Contains(new Vector3(hit.position.x, b.center.y, hit.position.z))) continue;
                if ((hit.position - heroPos).sqrMagnitude < 18f * 18f) continue;
                p = hit.position; return true;
            }
            return false;
        }

        /// <summary>In the shade between the houses: a street spot just off a wall.</summary>
        static bool InShade(HouseLevels[] houses, Vector3 heroPos, out Vector3 p)
        {
            p = Vector3.zero;
            if (houses.Length == 0) return false;
            for (int k = 0; k < 10; k++)
            {
                var b = Footprint(houses[Random.Range(0, houses.Length)]);
                Vector3 side = Random.value < 0.5f ? new Vector3(Random.value < 0.5f ? -1f : 1f, 0f, Random.Range(-0.8f, 0.8f)) : new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.value < 0.5f ? -1f : 1f);
                var q = new Vector3(b.center.x + side.x * (b.extents.x + 1.4f), b.min.y + 0.3f, b.center.z + side.z * (b.extents.z + 1.4f));
                if (!NavMesh.SamplePosition(q, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (SaltreachMap.InSquare(hit.position) || SaltreachMap.FishmenAvoid(hit.position) || hit.position.z > SaltreachMap.QuayZ - 2f) continue;
                if ((hit.position - heroPos).sqrMagnitude < 25f * 25f) continue;
                p = hit.position; return true;
            }
            return false;
        }

        void SpawnLurker(Vector3 at, int done, bool rain, HouseLevels house, int level)
        {
            var e = EnemyFactory.Spawn(enemyPrefab, Scaled(fishman, done, rain), at, Random.Range(0f, 360f), root, staging);
            if (e == null) return;
            live.Add(e);
            FishmanLook.Dim(e.transform);
            var b = e.gameObject.AddComponent<FishmanBrain>();
            b.Lurker = true; b.House = house; b.Level = level;
        }

        /// <summary>One pulled up out of the water on a fishing line: it climbs onto the pier and goes straight for the hero.</summary>
        public void SpawnHooked(Vector3 water, Vector3 land)
        {
            var s = GameSession.Current;
            if (enemyPrefab == null || fishman == null) return;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool black = CoastTime.Blackness(hour) > 0.5f;
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;
            var e = EnemyFactory.Spawn(enemyPrefab, Scaled(black && deepFishman != null ? deepFishman : fishman, QuestsDone(s), rain), land, Yaw(water, land), root, staging);
            if (e == null) return;
            live.Add(e);
            FishmanLook.Dim(e.transform);
            var b = e.gameObject.AddComponent<FishmanBrain>();
            b.Hooked = true;
            b.Emerge(water, land);
        }

        /// <summary>Dead fishmen still lying about (food for the others).</summary>
        public IEnumerable<EnemyAI> Corpses()
        {
            foreach (Transform c in root)
                if (c != null && c.TryGetComponent(out EnemyAI e) && e.IsDead && !FishmanBrain.BeingEaten(e)) yield return e;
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
    /// One fishman: climbs up out of the sea onto the quay, then shambles about the streets between the houses —
    /// it does not know where the hero is. It only attacks once it actually sees them: in front of it, in the
    /// open (walls block its view), close enough — and a carried light can be seen from much further. Up close
    /// it notices you whatever way it faces (the AI's own short sense). Hit one and the others nearby join in
    /// (the AI's pack alert). Idle ones go and eat the bodies of the dead, five seconds a body.
    /// They never wander out onto the breakwater or the lighthouse rock, though they will chase you there.
    /// At dawn — or once the tide is closed — it walks back to the edge and slips under.
    /// </summary>
    public class FishmanBrain : MonoBehaviour
    {
        const float SightDark = 11f, SightLit = 18f, Cone = 65f, EatSeconds = 5f, ShambleSpeed = 1.5f;
        static readonly HashSet<EnemyAI> eaten = new HashSet<EnemyAI>();

        EnemyAI ai;
        NavMeshAgent agent;
        bool busy, leaving, hunter;
        float nextLook, nextRoam, nextFood;
        EnemyAI meal;
        Coroutine eating;

        public static bool BeingEaten(EnemyAI corpse) => eaten.Contains(corpse);
        /// <summary>Pulled up on a fishing line: fights the hero at once, even by day, until one of them is dead.</summary>
        public bool Hooked;
        /// <summary>Stayed behind by day (a cellar, upstairs, the shade): waits where it is; doesn't go back to the sea.
        /// At dusk it joins the others.</summary>
        public bool Lurker;
        public HouseLevels House;
        /// <summary>The floor it waits on in <see cref="House"/>: 1 cellar, 2 ground, 3 upstairs.</summary>
        public int Level;

        void Awake() { ai = GetComponent<EnemyAI>(); agent = GetComponent<NavMeshAgent>(); }

        void OnDestroy() { Drop(); }

        /// <summary>The full-moon look: a cold blue cast and two glowing eyes.</summary>
        public static void Frenzied(EnemyAI e)
        {
            e.Damageable.SetTint(new Color(0.5f, 0.75f, 1.45f));
            MoonGlow(e.transform);
            MoonEyes(e.transform);
        }

        /// <summary>The neon of the full moon: the whole body glows cyan from within (not just the eyes). One shared
        /// glowing copy per source material, so a deck full of them still batches.</summary>
        public static void MoonGlow(Transform root, float strength = 0.3f)
        {
            int level = Mathf.RoundToInt(strength * 10f);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || r.name == "Moon Eye") continue;
                var src = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < src.Length; i++)
                {
                    var m = src[i];
                    if (m == null || glowing.Contains(m) || !m.HasProperty("_EmissionColor") || m.IsKeywordEnabled("_EMISSION")) continue;
                    var key = (m, level);
                    if (!glowMats.TryGetValue(key, out var g) || g == null)
                    {
                        g = new Material(m) { name = m.name + " (moon glow)" };
                        g.EnableKeyword("_EMISSION");
                        g.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                        if (g.HasProperty("_EmissionMap")) g.SetTexture("_EmissionMap", null);
                        g.SetColor("_EmissionColor", NeonGlow * strength);
                        glowMats[key] = g; glowing.Add(g);
                    }
                    src[i] = g; changed = true;
                }
                if (changed) r.sharedMaterials = src;
            }
        }
        public static readonly Color NeonGlow = new Color(0.22f, 0.95f, 1.5f);
        static readonly Dictionary<(Material, int), Material> glowMats = new Dictionary<(Material, int), Material>();
        static readonly HashSet<Material> glowing = new HashSet<Material>();

        /// <summary>Two glowing moon-blue eyes on whatever wears a fishman's body (cutscene actors too).</summary>
        public static void MoonEyes(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "AF_EyeL") return;   // the anglerfish has its own
            Transform head = null;
            var anim = root.GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman) head = anim.GetBoneTransform(HumanBodyBones.Head);
            var mat = new Material(Core.ShaderLibrary.Unlit);
            var glow = new Color(0.45f, 0.9f, 1f) * 2.2f;
            mat.color = glow; if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glow);
            foreach (float side in new[] { -1f, 1f })
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(eye.GetComponent<Collider>());
                eye.name = "Moon Eye";
                var r = eye.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (head != null)
                {
                    eye.transform.SetParent(head, false);
                    eye.transform.position = head.position + root.forward * 0.13f + root.right * side * 0.06f + Vector3.up * 0.04f;
                    eye.transform.localScale = Vector3.one * (0.08f / Mathf.Max(0.01f, head.lossyScale.x));
                }
                else
                {
                    eye.transform.SetParent(root, false);
                    eye.transform.localPosition = new Vector3(side * 0.07f, 1.62f, 0.2f);
                    eye.transform.localScale = Vector3.one * 0.09f;
                }
            }
        }

        bool vanishing;
        /// <summary>Under the full moon the dead don't lie long: they melt into the stones in a few seconds.</summary>
        IEnumerator Vanish()
        {
            vanishing = true;
            yield return new WaitForSeconds(MoonCorpseSeconds - 1.5f);
            Vector3 from = transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f) { transform.position = from + Vector3.down * (1.2f * t); yield return null; }
            Destroy(gameObject);
        }
        const float MoonCorpseSeconds = 7f;

        /// <param name="huntHero">Sent out for the keeper's job: it drifts toward the hero's part of town (still has to see them).</param>
        public void Emerge(Vector3 water, Vector3 land, bool huntHero = false)
        {
            busy = true; hunter = huntHero;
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
            Audio.AudioDirector.Play(Audio.SfxKind.Splash, 0.8f, Random.Range(0.9f, 1.15f), water);   // breaking the surface
            // up the quay wall, a heave over the edge, then onto the stones
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.1f) { transform.position = Vector3.Lerp(water, edge, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 1f, Random.Range(0.7f, 0.85f), edge);   // a wet hand slapping onto the stones
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f) { transform.position = Vector3.Lerp(edge, land, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            if (agent != null) { agent.enabled = true; agent.Warp(land); }
            if (ai != null) ai.enabled = true;
            busy = false;
            nextRoam = Time.time + Random.Range(0.5f, 2f);
            if (Hooked && ai != null) ai.Notice(false);
        }

        void Update()
        {
            if (ai != null && !ai.enabled && (busy || leaving) && !ai.Damageable.IsAlive)
            {
                // cut down mid-climb (or on its way back into the water): stop there and fall like any other
                StopAllCoroutines(); busy = false; leaving = false;
                ai.enabled = true;   // its OnEnable sees the 0 HP and runs the death
            }
            if (busy || ai == null || ai.IsDead)
            {
                if (ai != null && ai.IsDead) { Drop(); if (!vanishing && Chapter3Story.MoonNight) StartCoroutine(Vanish()); }
                return;
            }
            var s = GameSession.Current;
            var hero = Hero.Current;
            bool day = s != null && s.Clock != null && !CoastTime.IsDark(s.Clock.Hour);
            HideOffFloor();
            if (Lurker && !day) { Lurker = false; House = null; }   // dusk: out with the rest of them
            bool rain = CoastWeather.Current != null && CoastWeather.Current.Raining;   // daytime rain keeps them out
            if (((day && !rain) || !FishmanTide.Unlocked(s)) && !leaving && !Hooked && !Lurker) { Drop(); StartCoroutine(BackToSea()); return; }
            if (leaving || agent == null || !agent.isOnNavMesh) return;
            if (ai.IsAggro) { Drop(); Retarget(hero); return; }   // fighting: the AI does the rest

            // eyes first: does it see the hero (or, on the frenzied nights, the keeper)?
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + 0.25f;
                var keeper = Chapter3Story.FrenzyFocus != null ? KeeperEscort.Current : null;
                bool seesHero = hero != null && hero.IsAlive && Sees(hero.transform.position, hero.GetComponent<Player.HeroLight>());
                bool seesKeeper = keeper != null && keeper.Alive && Sees(keeper.transform.position, null, 16f);
                if (seesHero || seesKeeper)
                {
                    Drop();
                    bool goKeeper = seesKeeper && (!seesHero || (keeper.transform.position - transform.position).sqrMagnitude < (hero.transform.position - transform.position).sqrMagnitude);
                    ai.AltTarget = goKeeper ? keeper.Damageable : null;
                    ai.Notice(false);
                    return;
                }
            }
            if (eating != null) return;
            if (Lurker) { if (agent.isOnNavMesh && agent.hasPath) agent.ResetPath(); return; }   // waiting in the dark corner it chose

            // something to eat?
            if (Time.time >= nextFood)
            {
                nextFood = Time.time + 1.5f;
                if (meal == null) meal = FindMeal();
                if (meal != null) { GoEat(); return; }
            }

            // otherwise wander the streets
            if (Time.time >= nextRoam && !agent.pathPending && (agent.remainingDistance <= 0.6f || Time.time >= nextRoam + 12f))
            {
                nextRoam = Time.time + Random.Range(1.5f, 4.5f);   // stand and sway a little before moving on
                if (PickWander(hero, out var to)) agent.SetDestination(to);
            }
        }

        void LateUpdate()
        {
            // the AI sets the run speed every frame; unaware, they shamble
            if (!busy && !leaving && ai != null && !ai.IsDead && !ai.IsAggro && agent != null && agent.enabled) agent.speed = ShambleSpeed;
        }

        bool hiddenOffFloor;
        float nextFloorCheck;

        /// <summary>Inside a house the floors you're not on are hidden: so is whoever waits on them.</summary>
        void HideOffFloor()
        {
            if (House == null || Time.time < nextFloorCheck) return;
            nextFloorCheck = Time.time + 0.25f;
            var hero = Hero.Current;
            bool hide = false;
            if (hero != null && Mathf.Abs(hero.transform.position.y - transform.position.y) > 2f)
            {
                // the hero is in this house, on another floor: that floor (and this one with it) isn't drawn
                var b = FishmanTide.Footprint(House);
                var hp = hero.transform.position;
                hide = b.Contains(new Vector3(hp.x, b.center.y, hp.z));
            }
            if (hide == hiddenOffFloor) return;
            hiddenOffFloor = hide;
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = !hide;
        }

        bool Sees(Vector3 who, Player.HeroLight light, float allRound = 0f)
        {
            if (Mathf.Abs(who.y - transform.position.y) > 2.2f) return false;   // a floor (or the ground) in between
            Vector3 to = who - transform.position; to.y = 0f;
            float d = to.magnitude;
            bool lit = light != null && light.HasLight;
            bool frenzy = Chapter3Story.Frenzy;
            float range = Mathf.Max(lit ? SightLit : SightDark, allRound, frenzy ? 16f : 0f);
            if (d > range) return false;
            // a lamp in the dark is seen from any side (and on the frenzied nights they look everywhere); otherwise only in front
            if (!lit && !frenzy && allRound <= 0f && d > 2.5f && Vector3.Angle(transform.forward, to) > Cone) return false;
            return CombatQuery.HasLineOfSight(transform.position, who, Layers.WallMask);
        }

        float nextRetarget;
        /// <summary>The frenzied nights: in a fight, go for whichever of the two is closer (a blow from the hero turns it on the hero).</summary>
        void Retarget(Hero hero)
        {
            if (Time.time < nextRetarget || Chapter3Story.FrenzyFocus == null) return;
            nextRetarget = Time.time + 2.5f;
            var keeper = KeeperEscort.Current;
            if (keeper == null || !keeper.Alive || hero == null) return;
            float dk = (keeper.transform.position - transform.position).sqrMagnitude, dh = (hero.transform.position - transform.position).sqrMagnitude;
            if (ai.AltTarget == null && dk + 16f < dh && Time.time - lastHit > 4f) ai.AltTarget = keeper.Damageable;
        }

        float lastHit = -99f;
        void OnEnable() { var d = GetComponent<Damageable>(); if (d != null) d.Damaged += OnHit; }
        void OnDisable() { var d = GetComponent<Damageable>(); if (d != null) d.Damaged -= OnHit; }
        void OnHit(DamageResult r, DamageInfo i) { if (Hero.Current != null && i.source == Hero.Current.gameObject) lastHit = Time.time; }

        bool PickWander(Hero hero, out Vector3 to)
        {
            to = transform.position;
            Vector3 c = transform.position;
            // sent out for the keeper's job (or the frenzied nights): it drifts about where its quarry is
            var focus = Chapter3Story.FrenzyFocus;
            if (focus != null)
            {
                hunter = true;
                c = focus.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
                // shut out (the square's gates are closed)? then go and hammer on the nearest gate
                var probe = new NavMeshPath();
                if (NavMesh.SamplePosition(focus.position, out var fh, 3f, NavMesh.AllAreas) && (!agent.CalculatePath(fh.position, probe) || probe.status != NavMeshPathStatus.PathComplete))
                {
                    SquareGate best = null; float bd = float.MaxValue;
                    foreach (var g in Object.FindObjectsByType<SquareGate>(FindObjectsSortMode.None))
                    {
                        if (!g.Closed) continue;
                        float d = (g.transform.position - transform.position).sqrMagnitude;
                        if (d < bd) { bd = d; best = g; }
                    }
                    if (best != null)
                    {
                        Vector3 away = best.transform.position - SaltreachMap.SquareCenter; away.y = 0f;
                        Vector3 outside = best.transform.position + away.normalized * 1.8f + new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f));
                        if (NavMesh.SamplePosition(outside, out var gh, 2.5f, NavMesh.AllAreas)) { to = gh.position; return true; }
                    }
                }
            }
            else if (hunter && hero != null) c = hero.transform.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
            var path = new NavMeshPath();
            for (int i = 0; i < 8; i++)
            {
                float ang = Random.Range(0f, 360f) * Mathf.Deg2Rad, r = Random.Range(hunter ? 2f : 8f, hunter ? 8f : 24f);
                Vector3 p = c + new Vector3(Mathf.Sin(ang) * r, 0f, Mathf.Cos(ang) * r);
                if (p.z > SaltreachMap.QuayZ - 1f) p.z = SaltreachMap.QuayZ - 1f - Random.Range(0f, 6f);   // keep off the piers mostly
                if (!NavMesh.SamplePosition(p, out var hit, 3f, NavMesh.AllAreas)) continue;
                if (SaltreachMap.FishmenAvoid(hit.position) && focus == null) continue;
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                to = hit.position;
                return true;
            }
            return false;
        }

        EnemyAI FindMeal()
        {
            var tide = FishmanTide.Current;
            if (tide == null) return null;
            EnemyAI best = null; float bd = 26f * 26f;
            foreach (var c in tide.Corpses())
            {
                float d = (c.transform.position - transform.position).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            if (best != null) eaten.Add(best);
            return best;
        }

        void GoEat()
        {
            if (meal == null) return;
            eating = StartCoroutine(Eat(meal));
        }

        IEnumerator Eat(EnemyAI body)
        {
            // walk over to it
            float give = Time.time + 25f;
            if (agent.isOnNavMesh) agent.SetDestination(body.transform.position);
            while (body != null && Time.time < give && Flat3(body.transform.position - transform.position) > 1.4f)
            {
                if (agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance < 0.3f) agent.SetDestination(body.transform.position);
                yield return null;
            }
            if (body == null || Time.time >= give) { Drop(); yield break; }
            if (agent.isOnNavMesh) agent.ResetPath();
            transform.rotation = Quaternion.LookRotation(Flat(body.transform.position - transform.position));
            // hunched over it, tearing: the body shrinks away
            Vector3 size = body.transform.localScale;
            for (float t = 0f; t < EatSeconds; t += Time.deltaTime)
            {
                if (body == null) break;
                body.transform.localScale = Vector3.Lerp(size, size * 0.15f, t / EatSeconds);
                if (Mathf.Repeat(t, 1.1f) < Time.deltaTime)
                {
                    VFX.SpellVfx.Burst(body.transform.position + Vector3.up * 0.3f, 0.35f, new Color(0.35f, 0.08f, 0.08f));
                    Audio.AudioDirector.Play(Audio.SfxKind.Eat, 0.7f, 0.7f, body.transform.position);
                }
                yield return null;
            }
            if (body != null) { eaten.Remove(body); Destroy(body.gameObject); }
            meal = null; eating = null;
            nextRoam = Time.time + Random.Range(1f, 3f);
        }

        /// <summary>Give up the meal (it saw the hero, was hit, or is leaving): someone else may have it.</summary>
        void Drop()
        {
            if (eating != null) { StopCoroutine(eating); eating = null; }
            if (meal != null) { eaten.Remove(meal); meal = null; }
        }

        IEnumerator BackToSea()
        {
            leaving = true;
            var tide = FishmanTide.Current;
            if (tide == null || !tide.NearestWater(transform.position, out var land, out var water)) { Destroy(gameObject); yield break; }
            if (ai != null) ai.enabled = false;
            if (agent != null && agent.isOnNavMesh) { agent.isStopped = false; agent.speed = ShambleSpeed * 1.5f; agent.SetDestination(land); }
            float give = Time.time + 40f;
            while (agent != null && agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > 0.8f) && Time.time < give) yield return null;
            if (agent != null) agent.enabled = false;
            Vector3 from = transform.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { transform.position = Vector3.Lerp(from, water, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
            VFX.SpellVfx.Burst(new Vector3(water.x, SaltreachMap.SeaLevel + 0.05f, water.z), 0.8f, new Color(0.7f, 0.85f, 0.9f));
            Destroy(gameObject);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude < 0.0001f ? Vector3.forward : v; }
        static float Flat3(Vector3 v) { v.y = 0f; return v.magnitude; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => eaten.Clear();
    }
}
