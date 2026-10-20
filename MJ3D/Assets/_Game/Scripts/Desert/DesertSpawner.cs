using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Desert
{
    /// <summary>
    /// The open desert is alive: packs of scorpions, snakes, jackals, scarab swarms and vultures appear out of
    /// sight around the hero (never near the village), more at night and in sandstorms, and vanish again when
    /// left far behind. Corpses stay lootable until they're far away too.
    /// </summary>
    public class DesertSpawner : MonoBehaviour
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
        [Tooltip("Live enemies kept around the hero (day / night or storm).")]
        public int dayBudget = 9, nightBudget = 15;
        public float spawnMin = 34f, spawnMax = 60f, despawn = 95f;
        public float safeRadius = 75f;
        public Vector3 villageCenter;

        Transform root, staging;
        readonly List<EnemyAI> live = new List<EnemyAI>();
        float nextSpawn;

        void Awake()
        {
            root = new GameObject("Desert Enemies").transform;
            root.SetParent(transform, false);
            var st = new GameObject("Staging"); st.SetActive(false); staging = st.transform; staging.SetParent(transform, false);
        }

        void Update()
        {
            if (World.TitleScene.Active) return;
            var hero = Hero.Current;
            if (hero == null || enemyPrefab == null || packs == null || packs.Length == 0 || Time.time < nextSpawn) return;
            nextSpawn = Time.time + 1.5f;
            Vector3 hp = hero.transform.position;
            // forget the dead (their corpses stay as loot until far away) and despawn what's far
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var e = live[i];
                if (e == null) { live.RemoveAt(i); continue; }
                if (Flat(e.transform.position - hp) > despawn) { Destroy(e.gameObject); live.RemoveAt(i); continue; }
                if (e.IsDead) live.RemoveAt(i);
            }
            foreach (Transform c in root) if (c != null && Flat(c.position - hp) > despawn * 1.2f) Destroy(c.gameObject);

            var climate = DesertClimate.Current;
            bool night = World.GameSession.Current != null && World.GameSession.Current.Clock.IsNight;
            int budget = night || (climate != null && climate.Storm) ? nightBudget : dayBudget;
            if (climate != null && climate.InVillage) return;
            if (SandwormFight.AnyActive || VillageSiege.Active || Chapter2Story.FinaleRunning) return;   // nothing else joins the worm fight
            if (live.Count >= budget || Cinematics.Cutscene.Active) return;
            SpawnPack(hp, night);
        }

        readonly List<EnemyDefinition> kinds = new List<EnemyDefinition>();
        List<Pack> QuestWanted()
        {
            var r = new List<Pack>();
            var log = Quests.QuestNeeds.CurrentLog;
            if (log == null) return r;
            kinds.Clear();
            foreach (var p in packs) if (p.enemy != null) kinds.Add(p.enemy);
            var want = Quests.QuestNeeds.WantedEnemies(log, kinds);
            foreach (var p in packs) if (p.enemy != null && want.ContainsKey(p.enemy)) r.Add(p);
            return r;
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

        void SpawnPack(Vector3 hp, bool night)
        {
            float total = 0f;
            foreach (var p in packs) if (p.enemy != null && (!p.nightOnly || night)) total += p.weight;
            if (total <= 0f) return;
            float r = Random.value * total;
            Pack pick = packs[0];
            foreach (var p in packs) { if (p.enemy == null || (p.nightOnly && !night)) continue; r -= p.weight; if (r <= 0f) { pick = p; break; } }
            // a quest needs these creatures (kills or their drops): none around → always them, otherwise often
            var wanted = QuestWanted();
            if (wanted.Count > 0)
            {
                var w = wanted[Random.Range(0, wanted.Count)];
                bool anyAlive = false;
                foreach (var e in live) if (e != null && !e.IsDead && e.Definition == w.enemy) { anyAlive = true; break; }
                if (!anyAlive || Random.value < 0.6f) pick = w;
            }
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float a = Random.value * Mathf.PI * 2f, d = Random.Range(spawnMin, spawnMax);
                Vector3 c = hp + new Vector3(Mathf.Sin(a) * d, 0f, Mathf.Cos(a) * d);
                if (Flat(c - villageCenter) < safeRadius) continue;
                if (!NavMesh.SamplePosition(c + Vector3.up * 5f, out var hit, 8f, NavMesh.AllAreas)) continue;
                int n = Random.Range(pick.min, pick.max + 1);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = hit.position + new Vector3(Random.Range(-2.5f, 2.5f), 0f, Random.Range(-2.5f, 2.5f));
                    var e = EnemyFactory.Spawn(enemyPrefab, pick.enemy, p, Random.Range(0f, 360f), root, staging);
                    live.Add(e);
                }
                return;
            }
        }
    }
}
