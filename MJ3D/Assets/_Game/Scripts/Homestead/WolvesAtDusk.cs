using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Dungeon;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Homestead
{
    /// <summary>
    /// Chapter 0, Part 3: dusk, and wolves out of the forest for the horse. The horse gets a health bar (the boss bar,
    /// "Your horse"); the wolves go for her until the hero draws them off. All wolves dead: the step is done. The horse
    /// or the hero going down: back to the start of the dusk — the cutscene again, the wolves again, full health.
    /// Lives on the homestead manager; not saved mid-fight (saving is blocked while it runs).
    /// </summary>
    public class WolvesAtDusk : MonoBehaviour
    {
        public static WolvesAtDusk Current { get; private set; }
        /// <summary>The fight is on (or its cutscene): saving waits, a death restarts it.</summary>
        public static bool InProgress => Current != null && Current.running;

        public const int WolfCount = 3;
        public const float DuskHour = 18.5f;
        /// <summary>The wolf's look until its Blender model exists: the Jackal body in grey. A model at
        /// Resources/Creatures/Wolf replaces it (in the fight and the cutscene) with no code change.</summary>
        public static readonly Color WolfGrey = new Color(0.36f, 0.38f, 0.43f);
        public const string WolfModel = "Wolf";
        const float HorseHealth = 450f;   // three wolves take ~17/s: time to run over from anywhere in the clearing
        /// <summary>Where they come out of the trees, around the den at the forest edge.</summary>
        static readonly Vector3[] Spawns = { new Vector3(-3f, 0f, 2f), new Vector3(2.5f, 0f, -1.5f), new Vector3(5f, 0f, 3f) };

        HomesteadManager manager;
        Damageable horse;
        readonly List<EnemyAI> wolves = new List<EnemyAI>();
        Transform root;
        bool running, fighting;

        public Damageable Horse => horse;

        void Awake() { Current = this; manager = GetComponent<HomesteadManager>(); }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            UI.BossBar.ScriptedOn = false;
            if (fighting) Audio.AudioDirector.MusicOverride = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>Dusk falls: the cutscene, then the fight.</summary>
        public void Begin()
        {
            running = true;
            Clear();
            var s = World.GameSession.Current;
            // dusk: the sun low, still light enough to see them coming
            if (s != null && s.Clock != null && s.Clock.Hour < DuskHour - 0.1f)
                s.Clock.SetTotalMinutes(System.Math.Floor(s.Clock.TotalMinutes / Survival.GameClock.MinutesPerDay) * Survival.GameClock.MinutesPerDay + DuskHour * 60.0);
            Cinematics.WolvesAtDuskCutscene.Play();
        }

        /// <summary>Called when the cutscene ends (or is skipped): the wolves are out.</summary>
        public void StartFight()
        {
            if (manager == null || manager.Horse == null || manager.enemyPrefab == null || manager.wolf == null)
            {
                Debug.LogError("[Homestead] Wolves at dusk: horse, enemy prefab or wolf definition not wired on the HomesteadManager.");
                Win();   // never strand the tutorial on missing wiring
                return;
            }
            running = true; fighting = true;
            horse = manager.Horse.GetComponent<Damageable>();
            if (horse == null)
            {
                horse = manager.Horse.gameObject.AddComponent<Damageable>();
                horse.Configure(HorseHealth, 0f, 2f, null, CreatureTag.None);
            }
            if (horse.Health.Max < HorseHealth) horse.Health.SetMax(HorseHealth);
            horse.Revive();
            Clear();
            root = new GameObject("Wolves").transform;
            var staging = new GameObject("Wolves (staging)").transform;
            staging.gameObject.SetActive(false);
            staging.SetParent(root, false);
            foreach (var off in Spawns)
            {
                var e = EnemyFactory.Spawn(manager.enemyPrefab, manager.wolf, InsideClearing(HomesteadMap.WolfDen + off), 330f, root, staging);
                if (e == null) continue;
                e.AltTarget = horse;   // they want the horse; hitting one turns it on you
                e.Notice(false);
                wolves.Add(e);
            }
            Audio.AudioDirector.MusicOverride = Audio.MusicKind.Siege;
            UI.BossBar.ScriptedOn = true;
            UI.BossBar.ScriptedLabel = "Your horse";
            UI.BossBar.ScriptedValue = 1f;
            UIMessageEvent.Warn("Wolves! They're going for the horse — drive them off.");
        }

        /// <summary>The den's rocks stand out in the trees, past the clearing's hidden ring: the wolves step out of the
        /// forest just inside it, on the clearing's NavMesh (spawned out there, they could never reach the meadow).</summary>
        static Vector3 InsideClearing(Vector3 p)
        {
            Vector3 flat = new Vector3(p.x, 0f, p.z);
            float max = HomesteadMap.ClearingRadius - 6f;
            if (flat.magnitude > max) p = flat.normalized * max;
            return p;
        }

        void Update()
        {
            if (!fighting) return;
            UI.BossBar.ScriptedValue = horse != null ? horse.Health.Ratio : 0f;
            if (horse == null || !horse.IsAlive) { Restart("She's down... You wake at dusk again, the howling starting up in the trees."); return; }
            // a wolf that lost its interest in you goes back for the horse
            int alive = 0;
            foreach (var w in wolves)
            {
                if (w == null || w.IsDead) continue;
                alive++;
                if (w.AltTarget == null && !w.IsAggro) { w.AltTarget = horse; w.Notice(false); }
            }
            if (alive == 0) Win();
        }

        void Win()
        {
            fighting = false; running = false;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
            if (manager != null) manager.Mark(HomesteadManager.FWolves);
            if (horse != null) horse.Revive();
            UIMessageEvent.Show("The last of them limps off into the dark. She's shaking, but whole. Bed — and in the morning, go.", new Color(0.95f, 0.85f, 0.55f));
        }

        /// <summary>Back to the start of the dusk (the horse died, or the hero did).</summary>
        void Restart(string why)
        {
            fighting = false;
            UI.BossBar.ScriptedOn = false;
            Audio.AudioDirector.MusicOverride = null;
            Clear();
            var hero = Hero.Current;
            if (hero != null)
            {
                if (!hero.IsAlive) hero.Revive(HomesteadMap.YardGate + Vector3.forward * 2f);
                else World.GameSession.PlaceHero(HomesteadMap.YardGate + Vector3.forward * 2f, 45f);
                hero.RestoreAll();
            }
            UIMessageEvent.Warn(why);
            Begin();
        }

        /// <summary>The hero died: if it was in this fight, restart it (GameSession asks before its own death handling).</summary>
        public static bool HandleDeath()
        {
            if (!InProgress) return false;
            Current.Restart("You go down under the wolves... and wake at dusk again. Once more.");
            return true;
        }

        void Clear()
        {
            foreach (var w in wolves) if (w != null) Destroy(w.gameObject);
            wolves.Clear();
            if (root != null) Destroy(root.gameObject);
            root = null;
        }
    }
}
