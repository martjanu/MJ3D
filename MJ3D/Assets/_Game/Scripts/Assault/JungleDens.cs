using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The jungle's creatures (design §3, §5), on one region: each den is a place, a kind, a count and how it behaves
    /// (<see cref="JungleCreature.Kind"/>). A den fills when the hero is far from it and it hasn't been emptied today;
    /// the day's kills are kept in the save (one number per den), as Chapter X's branches. Night dens (the mosquito
    /// swarms come at dusk) only fill from dusk to dawn.
    /// </summary>
    public class JungleDens : MonoBehaviour
    {
        [System.Serializable]
        public struct Den
        {
            public string id;
            public EnemyDefinition kind;
            public JungleCreature.Kind behaviour;
            public Vector3 at;
            public int count;
            public bool duskOnly;
        }

        public const string DayKeyPrefix = "ch11_den_day_", KilledKeyPrefix = "ch11_den_killed_";
        public const float FillDistance = 40f;

        [SerializeField] Den[] dens = new Den[0];
        readonly Dictionary<int, List<EnemyAI>> alive = new Dictionary<int, List<EnemyAI>>();
        float nextCheck;

        public Den[] Dens => dens;
        public void SetDens(Den[] d) => dens = d;

        /// <summary>The mosquitoes' hours: dusk to dawn.</summary>
        public static bool DuskHours(float hour) => hour >= 17.5f || hour < 6.5f;

        void OnDisable()
        {
            foreach (var kv in alive) foreach (var e in kv.Value) if (e != null) Destroy(e.gameObject);
            alive.Clear();
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 1f;
            var s = GameSession.Current; var m = JungleManager.Current; var h = Hero.Current;
            if (s == null || m == null || h == null || Cinematics.Cutscene.Active) return;
            bool dusk = DuskHours(s.Clock.Hour);
            for (int i = 0; i < dens.Length; i++)
            {
                var d = dens[i];
                if (d.kind == null) continue;
                if (!alive.TryGetValue(i, out var list)) alive[i] = list = new List<EnemyAI>();
                for (int k = list.Count - 1; k >= 0; k--)
                    if (list[k] == null || list[k].IsDead)
                    {
                        list.RemoveAt(k);
                        int today = s.Clock.Day;
                        if (s.Flags.Number(DayKeyPrefix + d.id) != today) { s.Flags.SetNumber(DayKeyPrefix + d.id, today); s.Flags.SetNumber(KilledKeyPrefix + d.id, 0); }
                        s.Flags.SetNumber(KilledKeyPrefix + d.id, s.Flags.Number(KilledKeyPrefix + d.id) + 1);
                    }
                if (d.duskOnly && !dusk) { Clear(list); continue; }
                if (list.Count > 0) continue;
                Vector3 at = transform.TransformPoint(d.at);
                if ((h.transform.position - at).sqrMagnitude < FillDistance * FillDistance) continue;
                int left = Canopy.CanopyCreatures.Remaining(d.count, s.Clock.Day, s.Flags.Number(DayKeyPrefix + d.id), s.Flags.Number(KilledKeyPrefix + d.id));
                for (int k = 0; k < left; k++)
                {
                    Vector3 p = at + Quaternion.Euler(0f, k * 360f / Mathf.Max(1, left), 0f) * Vector3.forward * 2.4f;
                    var e = m.Spawn(d.kind, p, Random.Range(0f, 360f));
                    if (e == null) continue;
                    e.gameObject.AddComponent<JungleCreature>().kind = d.behaviour;
                    list.Add(e);
                }
            }
        }

        static void Clear(List<EnemyAI> list)
        {
            foreach (var e in list) if (e != null && !e.IsDead && !e.IsAggro) Destroy(e.gameObject);
            list.RemoveAll(e => e == null || !e.IsAggro);
        }
    }
}
