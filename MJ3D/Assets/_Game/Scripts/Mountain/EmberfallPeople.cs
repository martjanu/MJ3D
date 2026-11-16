using Ashvale.Npc;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Emberfall's people (Chapter VIII): Wren Morne, Bram Coldwater, the craftspeople in their tents and at the smithy,
    /// the mage at the tower's door, the refugees. They come out when the Snowfields become the hero's region, and each
    /// lives a day of their own (the user, 2026-11-17: "NPCs have their own ways: who does what at which hour; they go
    /// into their houses, and often sleep there at night"): work from morning, the square's braziers at dusk, home for
    /// the night (their <see cref="NpcDefinition.schedule"/>, the spots <see cref="WorkSpot"/>, <see cref="FireA"/>,
    /// <see cref="HomeSpot"/>). They feel the cold as he does, though he's never shown it (<see cref="Cold"/>): on a
    /// bitter morning they stand at a brazier before they start, and in a blizzard those who work in the open go home.
    /// Walking into the village the first time marks it reached.
    /// </summary>
    public class EmberfallPeople : MonoBehaviour
    {
        public const string FireA = "c8_fire_a", FireB = "c8_fire_b";
        public static string WorkSpot(int i) => "c8_work_" + i;
        public static string HomeSpot(int i) => "c8_home_" + i;
        /// <summary>Colder than this and nobody starts work before warming up at a brazier.</summary>
        public const float BitterCelsius = -12f;

        [SerializeField] NpcDefinition[] people;
        [SerializeField] Transform[] spots;
        public float radius = 44f;

        bool spawned;

        void OnEnable()
        {
            NpcBrain.AdjustSchedule = Cold;
            if (!spawned) StartCoroutine(Spawn());
        }

        void OnDisable() { if (NpcBrain.AdjustSchedule == Cold) NpcBrain.AdjustSchedule = null; }

        System.Collections.IEnumerator Spawn()
        {
            spawned = true;
            yield return null;   // the region's walking mesh is in place a frame after the region wakes
            for (int i = 0; people != null && i < people.Length && spots != null && i < spots.Length; i++)
            {
                if (people[i] == null || spots[i] == null) continue;
                // at the place their day puts them right now (a home's door at night: they're indoors at once)
                bool planned = people[i].schedule != null && people[i].schedule.Length > 0;
                var npc = planned ? NpcSpawner.Spawn(people[i], transform) : NpcSpawner.Spawn(people[i], transform, spots[i].position, false);
                if (!planned) npc.transform.rotation = spots[i].rotation;
            }
        }

        /// <summary>Which of the village's people this is (-1: not one of them).</summary>
        int IndexOf(NpcDefinition def)
        {
            for (int i = 0; people != null && i < people.Length; i++) if (people[i] == def) return i;
            return -1;
        }

        /// <summary>
        /// The cold on a person's day (plain rule in <see cref="ColdPlace"/>): where their hour says "work", a blizzard
        /// sends those who work in the open home, and a bitter morning sends everyone to a brazier first. The tents, the
        /// smithy and the tower have fires of their own; Wren and the mage carry their warmth with them.
        /// </summary>
        ScheduleEntry Cold(NpcDefinition def, float hour, ScheduleEntry entry)
        {
            int i = IndexOf(def);
            var climate = MountainClimate.Current;
            if (i < 0 || climate == null || entry.spot != WorkSpot(i)) return entry;
            switch (ColdPlace(i, climate.Snow == Survival.Snowfall.Blizzard, climate.Celsius))
            {
                case 1: return new ScheduleEntry { startHour = entry.startHour, spot = i % 2 == 0 ? FireA : FireB, activity = "warming up at the brazier before the day's work" };
                case 2: return new ScheduleEntry { startHour = entry.startHour, spot = HomeSpot(i), activity = "indoors, out of the blizzard" };
                default: return entry;
            }
        }

        /// <summary>Who works under a hide or a roof with a fire (the three tents, the smithy, the tower): 2 Hilde, 3 Odran,
        /// 4 Sefa, 5 Ilvane, 6 Gerd. And who carries their own warmth: 0 Wren, 5 Ilvane (mages).</summary>
        static bool HasAFire(int i) => i >= 2 && i <= 6;
        static bool Mage(int i) => i == 0 || i == 5;

        /// <summary>Where the cold puts person <paramref name="i"/> in their working hours: 0 at work, 1 at a brazier, 2 at home.</summary>
        public static int ColdPlace(int i, bool blizzard, float celsius)
        {
            if (Mage(i) || HasAFire(i)) return 0;
            if (blizzard) return 2;
            return celsius < BitterCelsius ? 1 : 0;
        }

        /// <summary>
        /// After the arrival scene Wren is where the scene left her, in front of him, and walks back to her place (the
        /// user, 2026-11-16: "a person came up in the cutscene; after it they vanish"): the scene's actor was a double,
        /// and the real Wren stood by his house all along.
        /// </summary>
        public void WalkBackFrom(string npcId, Vector3 at, Vector3 lookAt)
        {
            for (int i = 0; people != null && i < people.Length && i < spots.Length; i++)
            {
                if (people[i] == null || people[i].id != npcId || spots[i] == null) continue;
                foreach (var n in Npc.NpcBrain.All)
                    if (n != null && n.Definition == people[i]) { StartCoroutine(WalkBack(n, at, lookAt, spots[i])); return; }
            }
        }

        System.Collections.IEnumerator WalkBack(Npc.NpcBrain npc, Vector3 at, Vector3 lookAt, Transform home)
        {
            npc.transform.position = at;
            Vector3 d = lookAt - at; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) npc.transform.rotation = Quaternion.LookRotation(d);
            npc.Direct(true);
            yield return new WaitForSeconds(2.5f);   // she stands a moment, as the scene ended, then goes
            var agent = npc.Agent;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false; agent.SetDestination(home.position);
                float until = Time.time + 40f;
                while (npc != null && Time.time < until && (agent.pathPending || agent.remainingDistance > 0.6f)) yield return null;
            }
            if (npc == null) yield break;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Warp(home.position); else npc.transform.position = home.position;
            npc.transform.rotation = home.rotation;
            npc.Direct(false);
        }

        void Update()
        {
            if (GreyspineStory.Has(GreyspineStory.ReachedEmberfall) || Time.frameCount % 20 != 0) return;
            var hero = Player.Hero.Current;
            if (hero == null) return;
            Vector3 d = hero.transform.position - transform.position; d.y = 0f;
            if (d.magnitude >= radius || Cinematics.Cutscene.Active) return;
            GreyspineStory.Mark(GreyspineStory.ReachedEmberfall);
            if (!Cinematics.CutsceneGallery.Testing) Cinematics.EmberfallArrivalScene.Play();
        }
    }
}
