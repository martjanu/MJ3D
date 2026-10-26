using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "What the River Brings" (Lantern Gardens): dead fish, and something in the river that bites. At the
    /// fishing dock three river eels come up out of the water — their skin glitters violet. Then upstream, where the river
    /// comes in under the east wall, the grate ("river_grate") is choked with violet silt: crystal dust, washed down from
    /// somewhere beyond the walls (the mining hint). Added to the Vellmark manager at runtime.
    /// </summary>
    public class RiverJob : MonoBehaviour
    {
        public const string Quest = "q_ch5_job_river", EelsDone = "ch5_river_eels", Source = "ch5_river_source";
        public const string EelId = "enemy_c5_river_eel", DockSpot = "vm_fishing_dock1",GrateSite = "river_grate";
        const float Near = 16f;

        readonly List<EnemyAI> eels = new List<EnemyAI>();
        float nextCheck;

        static GameSession S => GameSession.Current;

        void OnEnable() => JobSite.Handlers[GrateSite] = Grate;
        void OnDisable() => JobSite.Handlers.Remove(GrateSite);

        static bool Grate(Hero hero)
        {
            var s = S; if (s == null || s.Quests.StateOf(Quest) != QuestState.Active) return false;
            if (s.Flags.Has(Source)) return false;
            if (!s.Flags.Has(EelsDone))
            {
                UIMessageEvent.Show("The water under the grate runs a faint violet. Odd — but the fishers downstream are the ones in trouble.", new Color(0.8f, 0.75f, 0.95f));
                return true;
            }
            VellmarkStory.Mark(Source);
            UIMessageEvent.Show("The grate is choked with silt that glitters violet — crystal dust, ground fine, washed in from beyond the wall. Whatever is digging out there, the river carries it here.", new Color(0.8f, 0.7f, 1f));
            return true;
        }

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var s = S; var hero = Hero.Current;
            if (s == null || hero == null) return;
            if (s.Quests.StateOf(Quest) != QuestState.Active || s.Flags.Has(EelsDone)) { Clear(); return; }
            if (eels.Count == 0)
            {
                var dock = Npc.NpcSpot.Find(DockSpot);
                if (dock != null && Vector3.Distance(hero.transform.position, dock.transform.position) < Near) Spawn(dock.transform);
                return;
            }
            foreach (var e in eels) if (e != null && !e.IsDead) return;
            eels.Clear();
            VellmarkStory.Mark(EelsDone);
            UIMessageEvent.Show("Their skin glitters violet where the light catches it — like dust ground into the scales. It came down the river. Upstream, then: where it comes in under the east wall.", new Color(0.8f, 0.75f, 0.95f));
        }

        void Spawn(Transform dock)
        {
            var vm = VellmarkManager.Current;
            var def = vm != null ? vm.JobEnemy(EelId) : null;
            if (def == null || vm.enemyPrefab == null) { Debug.LogError("[River] missing " + EelId + " or the enemy prefab."); return; }
            UIMessageEvent.Show("The water by the dock boils — something long and dark slides up onto the planks!", new Color(0.95f, 0.75f, 0.5f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = dock.position + Quaternion.Euler(0f, -60f + i * 60f, 0f) * dock.forward * 6f;
                if (!UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 5f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                var e = Dungeon.EnemyFactory.Spawn(vm.enemyPrefab, def, hit.position, dock.eulerAngles.y + 180f, transform, transform);
                e.Notice(false);
                eels.Add(e);
            }
        }

        void Clear()
        {
            foreach (var e in eels) if (e != null && !e.IsDead) Destroy(e.gameObject);
            eels.Clear();
        }
    }
}
