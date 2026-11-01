using System.Collections;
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
    /// Guild job "The Bell Tower" (Old Town): gargoyles nest in the cathedral's belfry. The tower door ("tower_door") takes
    /// you up the stair to the belfry walk (a balcony round the tower, its own NavMesh); four gargoyles and their nest-mother
    /// wait there. Clear them and the belfry is yours: from then on the stair is a quick way across the city
    /// (<see cref="UI.BelfryWindow"/>) — the bell-ringer's view. "tower_stair" on the walk takes you down again.
    /// Added to the Vellmark manager at runtime.
    /// </summary>
    public class BellTowerJob : MonoBehaviour
    {
        public const string Quest = "q_ch5_job_bell_tower", Cleared = "ch5_tower_cleared";
        public const string DoorSite = "tower_door", StairSite = "tower_stair";
        public const string GargoyleId = "enemy_c5_gargoyle", MotherId = "enemy_c5_gargoyle_mother";
        /// <summary>Scene objects the builder makes: where you step out on the walk, where they perch, where you come out below.</summary>
        public const string ArriveName = "Belfry Arrive", PerchPrefix = "Belfry Perch ", StreetName = "Belfry Street";

        readonly List<EnemyAI> nest = new List<EnemyAI>();
        bool moving, watching;

        static GameSession S => GameSession.Current;

        void OnEnable()
        {
            JobSite.Handlers[DoorSite] = Up;
            JobSite.Handlers[StairSite] = Down;
        }

        void OnDisable()
        {
            JobSite.Handlers.Remove(DoorSite);
            JobSite.Handlers.Remove(StairSite);
        }

        bool Up(Hero hero)
        {
            var s = S; if (s == null || moving) return true;
            bool cleared = s.Flags.Has(Cleared);
            if (!cleared && s.Quests.StateOf(Quest) != QuestState.Active) return false;   // locked: the idle message ("the verger keeps the key")
            var arrive = GameObject.Find(ArriveName);
            if (arrive == null) { Debug.LogError("[BellTower] no '" + ArriveName + "' in the scene."); return true; }
            StartCoroutine(Move(arrive.transform, cleared ? "The belfry. All of Vellmark below you." : "Wings shift in the dark of the belfry. Something hisses.", !cleared));
            return true;
        }

        bool Down(Hero hero)
        {
            if (moving) return true;
            if (S != null && S.Flags.Has(Cleared)) { UI.BelfryWindow.Show(); return true; }
            if (Alive() > 0) { UIMessageEvent.Show("Not with them at your back.", new Color(0.9f, 0.8f, 0.6f)); return true; }
            GoDown();
            return true;
        }

        /// <summary>The stair down to the cathedral door.</summary>
        public void GoDown()
        {
            var street = GameObject.Find(StreetName);
            if (street != null && !moving) StartCoroutine(Move(street.transform, null, false));
        }

        IEnumerator Move(Transform to, string line, bool fight)
        {
            moving = true;
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(0.8f);
            GameSession.PlaceHero(to.position, to.eulerAngles.y);
            if (fight && Alive() == 0) SpawnNest();
            yield return new WaitForSeconds(0.3f);
            EventBus.Publish(new FadeRequestEvent { dark = false });
            if (!string.IsNullOrEmpty(line)) UIMessageEvent.Show(line, new Color(0.85f, 0.85f, 0.75f));
            moving = false;
        }

        int Alive() { int n = 0; foreach (var e in nest) if (e != null && !e.IsDead) n++; return n; }

        void SpawnNest()
        {
            var vm = VellmarkManager.Current;
            var g = vm != null ? vm.JobEnemy(GargoyleId) : null; var mother = vm != null ? vm.JobEnemy(MotherId) : null;
            if (g == null || mother == null || vm.enemyPrefab == null) { Debug.LogError("[BellTower] missing gargoyle definitions or the enemy prefab."); return; }
            foreach (var e in nest) if (e != null) Destroy(e.gameObject);
            nest.Clear();
            wave = 0;
            SpawnWave(g, mother);
            watching = true;
        }

        /// <summary>The nest comes at you in waves (two, two, then the mother), so there's room on the walk to fight
        /// them (all five at once piled up and couldn't reach you, the user 2026-11-01).</summary>
        static readonly int[][] Waves = { new[] { 0, 1 }, new[] { 2, 3 }, new[] { 4 } };
        int wave;

        void SpawnWave(AI.EnemyDefinition g, AI.EnemyDefinition mother)
        {
            var vm = VellmarkManager.Current;
            if (vm == null || wave >= Waves.Length) return;
            foreach (int i in Waves[wave])
            {
                var perch = GameObject.Find(PerchPrefix + i);
                if (perch == null) continue;
                var e = Dungeon.EnemyFactory.Spawn(vm.enemyPrefab, i == 4 ? mother : g, perch.transform.position, perch.transform.eulerAngles.y, transform, transform);
                if (i == 4) UI.BossBar.Expedition = e;
                nest.Add(e);
            }
            if (wave > 0) UIMessageEvent.Show(wave == Waves.Length - 1 ? "A shriek from the bell-loft. The nest-mother drops onto the walk." : "More wings in the dark above the bells...", new Color(0.9f, 0.8f, 0.6f));
            wave++;
        }

        void Update()
        {
            if (!watching || nest.Count == 0 || Alive() > 0) return;
            if (wave < Waves.Length)
            {
                var vm = VellmarkManager.Current;
                SpawnWave(vm != null ? vm.JobEnemy(GargoyleId) : null, vm != null ? vm.JobEnemy(MotherId) : null);
                return;
            }
            watching = false;
            nest.Clear();
            UI.BossBar.Expedition = null;
            VellmarkStory.Mark(Cleared);
            UIMessageEvent.Show("The belfry is quiet. Under the bell, bones and a dog's collar. From up here you can see the whole city — and the stair is yours now.", new Color(0.95f, 0.85f, 0.55f));
        }
    }
}
