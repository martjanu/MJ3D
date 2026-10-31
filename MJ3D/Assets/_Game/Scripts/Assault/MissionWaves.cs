using System.Collections.Generic;
using Ashvale.AI;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Waves of the garrison at a place (Ezra's holdout at the Water Gate: spears, crossbows on the wall, a mixed rush, a
    /// sergeant with a shield wall; the knights in the gate street; the guards breaking into the winch house). Each wave
    /// comes when the last is down; <see cref="Done"/> when all are. <see cref="Clear"/> puts it back for a restart.
    /// </summary>
    public class MissionWaves : MonoBehaviour
    {
        [System.Serializable]
        public struct Wave { public EnemyDefinition[] kinds; public Vector3[] at; public string line; public JungleCreature.Kind behaviour; }

        public Wave[] waves = new Wave[0];
        public EnemyAI enemyPrefab;
        public float gap = 2.5f;

        public int Current { get; private set; } = -1;
        public bool Running { get; private set; }
        public bool Done => Running && Current >= waves.Length;
        public System.Action<int> WaveStarted;

        readonly List<EnemyAI> alive = new List<EnemyAI>();
        float next;

        public void Begin() { Clear(); Running = true; Current = -1; next = Time.time + 1f; }

        public void Clear()
        {
            foreach (var e in alive) if (e != null) Destroy(e.gameObject);
            alive.Clear();
            Running = false; Current = -1;
        }

        void Update()
        {
            if (!Running || Current >= waves.Length) return;
            alive.RemoveAll(e => e == null || e.IsDead);
            if (alive.Count > 0) { next = Time.time + gap; return; }
            if (Time.time < next) return;
            Current++;
            if (Current >= waves.Length) return;
            var w = waves[Current];
            for (int i = 0; i < w.kinds.Length; i++)
            {
                Vector3 p = transform.TransformPoint(w.at != null && w.at.Length > 0 ? w.at[i % w.at.Length] : Vector3.zero) + Random.insideUnitSphere.Flat() * 1.2f;
                var e = Dungeon.EnemyFactory.Spawn(enemyPrefab, w.kinds[i], p, Random.Range(0f, 360f), transform, null);
                if (e == null) continue;
                if (w.behaviour != JungleCreature.Kind.Plain) e.gameObject.AddComponent<JungleCreature>().kind = w.behaviour;
                if (w.behaviour != JungleCreature.Kind.Crawler) e.Notice(false);
                alive.Add(e);
            }
            if (!string.IsNullOrEmpty(w.line)) Core.UIMessageEvent.Show(w.line, new Color(1f, 0.75f, 0.5f));
            WaveStarted?.Invoke(Current);
        }
    }

    static class VecExt
    {
        public static Vector3 Flat(this Vector3 v) { v.y = 0f; return v; }
    }
}
