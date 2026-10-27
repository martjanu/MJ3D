using System.Collections.Generic;
using Ashvale.AI;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// A guild job's fight: a few enemies spawned round a spot (Act 2's B → A jobs), watched until they're all down.
    /// Plain C#: the job component owns it and calls <see cref="Clear"/> when the fight is called off.
    /// </summary>
    public class JobSquad
    {
        readonly List<EnemyAI> members = new List<EnemyAI>();

        public bool Spawned => members.Count > 0;

        /// <summary>Everyone spawned is down (false while nobody has been spawned).</summary>
        public bool AllDown
        {
            get
            {
                if (members.Count == 0) return false;
                foreach (var e in members) if (e != null && !e.IsDead) return false;
                return true;
            }
        }

        /// <summary>Spawn <paramref name="count"/> of the job enemy <paramref name="enemyId"/> in an arc in front of
        /// <paramref name="spot"/>, facing back toward it. False if the definition or the enemy prefab is missing.</summary>
        public bool Spawn(string enemyId, Vector3 at, float yaw, int count, float spread, Transform parent)
        {
            var vm = VellmarkManager.Current;
            var def = vm != null ? vm.JobEnemy(enemyId) : null;
            if (def == null || vm.enemyPrefab == null) { Debug.LogError("[GuildJob] missing " + enemyId + " or the enemy prefab."); return false; }
            Clear();
            var rot = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * spread;
                Vector3 p = at + rot * new Vector3(x, 0f, 3f + Mathf.Abs(x) * 0.3f);
                if (UnityEngine.AI.NavMesh.SamplePosition(p + Vector3.up, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) p = hit.position;
                var e = Dungeon.EnemyFactory.Spawn(vm.enemyPrefab, def, p, yaw + 180f, parent, parent);
                e.Notice(false);
                members.Add(e);
            }
            return true;
        }

        /// <summary>Remove whoever is still standing (the hero walked away; the job was called off).</summary>
        public void Clear()
        {
            foreach (var e in members) if (e != null && !e.IsDead) Object.Destroy(e.gameObject);
            members.Clear();
        }

        /// <summary>Forget the fallen (their bodies stay where they lie).</summary>
        public void Forget() => members.Clear();
    }
}
