using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A Greyspine region's animals (Chapter VIII): snow wolves, rams, bears, mountain cats, the poisoned mice of the
    /// blighted woods, and the yeti up on the high crossing. Packs come in out of sight round the hero (more by night),
    /// go away when he's far, and never inside Emberfall's wall. Their pelts are what the furrier needs.
    /// One per region root (it runs while the region is active).
    /// </summary>
    public class MountainSpawner : MonoBehaviour
    {
        [System.Serializable]
        public struct Pack
        {
            public EnemyDefinition enemy;
            [Min(1)] public int min, max;
            [Range(0f, 5f)] public float weight;
            public bool nightOnly;
        }

        public EnemyAI enemyPrefab;
        public Pack[] packs;
        public int dayBudget = 6, nightBudget = 7;   // (the night was 10: "very many wolves at night", the user, 2026-11-16)
        public float spawnMin = 34f, spawnMax = 60f, despawn = 95f;
        /// <summary>No animals within this of <see cref="safeCenter"/> (Emberfall; 0 = none).</summary>
        public float safeRadius;
        public Vector3 safeCenter;

        Transform root, staging;
        readonly List<EnemyAI> live = new List<EnemyAI>();
        float nextSpawn;

        void Awake()
        {
            root = new GameObject("Mountain Animals").transform;
            root.SetParent(transform, false);
            var st = new GameObject("Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        void OnDisable()
        {
            foreach (var e in live) if (e != null) Destroy(e.gameObject);
            live.Clear();
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        /// <summary>
        /// No animal comes into Emberfall (the user, 2026-11-24: "animals can't wander into the village"): one that reaches
        /// <see cref="safeRadius"/> (a few metres out from the palisade) gives up whatever it was after and turns back, its
        /// home set outside the circle so it doesn't wander in again.
        /// </summary>
        void KeepOut()
        {
            Vector3 safe = transform.TransformPoint(safeCenter);
            for (int i = 0; i < live.Count; i++)
            {
                var e = live[i];
                if (e == null || e.IsDead) continue;
                Vector3 d = e.transform.position - safe; d.y = 0f;
                if (d.magnitude >= safeRadius) continue;
                Vector3 outward = d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward;
                Vector3 home = safe + outward * (safeRadius + 14f);
                if (NavMesh.SamplePosition(home, out var h, 10f, NavMesh.AllAreas)) home = h.position;
                e.SetHome(home);
                e.GoBackHome();
            }
        }

        /// <summary>Is this point inside the circle no animal enters (the pure rule)?</summary>
        public static bool KeptOut(Vector3 at, Vector3 centre, float radius) { at.y = 0f; centre.y = 0f; return radius > 0f && (at - centre).magnitude < radius; }

        void Update()
        {
            var hero = Hero.Current;
            if (safeRadius > 0f) KeepOut();
            if (hero == null || enemyPrefab == null || packs == null || packs.Length == 0 || Time.time < nextSpawn) return;
            nextSpawn = Time.time + 1.5f;
            Vector3 hp = hero.transform.position;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var e = live[i];
                if (e == null) { live.RemoveAt(i); continue; }
                if (Flat(e.transform.position - hp) > despawn) { Destroy(e.gameObject); live.RemoveAt(i); continue; }
                if (e.IsDead) live.RemoveAt(i);
            }
            foreach (Transform c in root) if (c != null && Flat(c.position - hp) > despawn * 1.2f) Destroy(c.gameObject);
            // by night the wolves hunt: any that catch his scent come for him, but only from within NightSense m, never from
            // across the region (the user, 2026-11-18). By day an animal notices him only close by, as before
            bool heroInside = safeRadius > 0f && Flat(hp - transform.TransformPoint(safeCenter)) < safeRadius;
            if (World.GameSession.Current != null && World.GameSession.Current.Clock.IsNight && !heroInside)   // (not into the village after him)
                foreach (var e in live)
                    if (e != null && !e.IsDead && Hunts(e) && Flat(e.transform.position - hp) <= NightSense) e.Notice(true);
            Vector3 safe = transform.TransformPoint(safeCenter);
            if (safeRadius > 0f && Flat(hp - safe) < safeRadius) return;
            bool night = World.GameSession.Current != null && World.GameSession.Current.Clock.IsNight;
            // by night the wild comes in the more, the further he is from Emberfall (the user, 2026-11-18: "a fire makes no
            // difference; they don't go into the village, but camping outside it, the further you go the more often they
            // attack in the night"): near the palisade one pack now and then, far out on the mountain all of them
            float far = NightFar(safeRadius > 0f ? Flat(hp - safe) - safeRadius : float.MaxValue);
            int budget = night ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(1f, nightBudget, far))) : dayBudget;
            if (live.Count >= budget || Cinematics.Cutscene.Active) return;
            if (night) nextSpawn = Time.time + Mathf.Lerp(NearSpawnSeconds, 1.5f, far);
            SpawnPack(hp, night, safe);
        }

        /// <summary>How far out he is by night, 0 (at the palisade) .. 1 (<see cref="FarOut"/> m beyond it, or anywhere with
        /// no village).</summary>
        public static float NightFar(float metresBeyond) => Mathf.Clamp01(metresBeyond / FarOut);
        public const float FarOut = 260f, NearSpawnSeconds = 40f;
        /// <summary>How far off a hunting animal scents him by night (m).</summary>
        public const float NightSense = 150f;   // (45 till 2026-11-19, the user: "at night I met no wolves at all; widen their scent to 150 m")
        /// <summary>The night hunters: wolves.</summary>
        static bool Hunts(EnemyAI e) => e.Definition != null && (e.Definition.id ?? "").Contains("wolf");

        /// <summary>A pack of <paramref name="def"/> at a spot (the end of a <see cref="TrackTrail"/>); they go like the rest.</summary>
        public void SpawnAt(EnemyDefinition def, int count, Vector3 at)
        {
            if (enemyPrefab == null || def == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = at + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                if (NavMesh.SamplePosition(p, out var ph, 4f, NavMesh.AllAreas)) p = ph.position;
                live.Add(EnemyFactory.Spawn(enemyPrefab, def, p, Random.Range(0f, 360f), root, staging));
            }
        }

        void SpawnPack(Vector3 hp, bool night, Vector3 safe)
        {
            float total = 0f;
            foreach (var p in packs) if (p.enemy != null && (!p.nightOnly || night)) total += p.weight;
            if (total <= 0f) return;
            float r = Random.value * total;
            Pack pick = packs[0];
            foreach (var p in packs) { if (p.enemy == null || (p.nightOnly && !night)) continue; r -= p.weight; if (r <= 0f) { pick = p; break; } }
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float a = Random.value * Mathf.PI * 2f, d = Random.Range(spawnMin, spawnMax);
                Vector3 c = hp + new Vector3(Mathf.Sin(a) * d, 0f, Mathf.Cos(a) * d);
                if (safeRadius > 0f && Flat(c - safe) < safeRadius + 10f) continue;
                if (!NavMesh.SamplePosition(c + Vector3.up * 20f, out var hit, 30f, NavMesh.AllAreas)) continue;
                int n = Random.Range(pick.min, pick.max + 1);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = hit.position + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                    if (NavMesh.SamplePosition(p, out var ph, 3f, NavMesh.AllAreas)) p = ph.position;
                    live.Add(EnemyFactory.Spawn(enemyPrefab, pick.enemy, p, Random.Range(0f, 360f), root, staging));
                }
                return;
            }
        }
    }
}
