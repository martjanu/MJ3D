using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// The creatures of the branches below the camp (Chapter X): each den is a place, a kind and a count. A den fills
    /// when the hero is far from it and it hasn't been emptied today; what dies stays dead until the next day (the
    /// day's kills are kept in the save, one number per den). Night dens (the bats) only fill after dark.
    /// Everything that spawns can leap the branch gaps (<see cref="LinkJumper"/>).
    /// </summary>
    public class CanopyCreatures : MonoBehaviour
    {
        [System.Serializable]
        public struct Den
        {
            public string id;
            public EnemyDefinition kind;
            public Vector3 at;
            public int count;
            public bool nightOnly;
            /// <summary>The giant birds: off the NavMesh, flying in from anywhere (<see cref="CanopyFlyer"/>).</summary>
            public bool flies;
        }

        public const string DayKeyPrefix = "ch10_den_day_", KilledKeyPrefix = "ch10_den_killed_";
        public const float FillDistance = 45f;

        [SerializeField] Den[] dens = new Den[0];
        readonly Dictionary<int, List<EnemyAI>> alive = new Dictionary<int, List<EnemyAI>>();
        float nextCheck;

        public Den[] Dens => dens;
        public void SetDens(Den[] d) => dens = d;

        /// <summary>How many of a den's <paramref name="count"/> still live today (the day's kills kept).</summary>
        public static int Remaining(int count, int today, int dayOfKills, int killed) => dayOfKills == today ? Mathf.Max(0, count - killed) : count;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 1f;
            var s = GameSession.Current; var m = CanopyManager.Current; var h = Hero.Current;
            if (s == null || m == null || h == null || Cinematics.Cutscene.Active || FireNight.Running) return;
            bool night = s.Clock.IsNight;
            for (int i = 0; i < dens.Length; i++)
            {
                var d = dens[i];
                if (d.kind == null) continue;
                if (!alive.TryGetValue(i, out var list)) alive[i] = list = new List<EnemyAI>();
                // count the dead
                for (int k = list.Count - 1; k >= 0; k--)
                    if (list[k] == null || list[k].IsDead)
                    {
                        list.RemoveAt(k);
                        int today = s.Clock.Day;
                        if (s.Flags.Number(DayKeyPrefix + d.id) != today) { s.Flags.SetNumber(DayKeyPrefix + d.id, today); s.Flags.SetNumber(KilledKeyPrefix + d.id, 0); }
                        s.Flags.SetNumber(KilledKeyPrefix + d.id, s.Flags.Number(KilledKeyPrefix + d.id) + 1);
                    }
                if (d.nightOnly && !night) { Clear(list); continue; }
                if (list.Count > 0) continue;
                if ((h.transform.position - d.at).sqrMagnitude < FillDistance * FillDistance) continue;
                int left = Remaining(d.count, s.Clock.Day, s.Flags.Number(DayKeyPrefix + d.id), s.Flags.Number(KilledKeyPrefix + d.id));
                for (int k = 0; k < left; k++)
                {
                    Vector3 p = d.at + Quaternion.Euler(0f, k * 360f / Mathf.Max(1, left), 0f) * Vector3.forward * 2.2f;
                    var e = m.Spawn(d.kind, p, Random.Range(0f, 360f));
                    if (e == null) continue;
                    if (d.flies) CanopyFlyer.Take(e); else LinkJumper.Ensure(e.gameObject);
                    list.Add(e);
                }
            }
        }

        static void Clear(List<EnemyAI> list)
        {
            foreach (var e in list) if (e != null && !e.IsDead && !e.IsAggro) Destroy(e.gameObject);
            list.RemoveAll(e => e == null || !e.IsAggro);
        }

        /// <summary>The fire night: every creature gone from the branches.</summary>
        public void ClearAll()
        {
            foreach (var kv in alive) foreach (var e in kv.Value) if (e != null) Destroy(e.gameObject);
            alive.Clear();
        }
    }
}
