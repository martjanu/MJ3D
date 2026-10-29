using Ashvale.Npc;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The hidden hamlet (region 5): brings its people out at their spots when the hero arrives (Maren Grau by the
    /// fire, the runner, the archer who trades, the young thief), and keeps the cavern dark but for its torches while
    /// he's down there.
    /// </summary>
    public class HamletPeople : MonoBehaviour
    {
        [SerializeField] NpcDefinition[] people;
        [SerializeField] Transform[] spots;

        bool spawned;

        void OnEnable()
        {
            World.DayNightLighting.Underground = 0.85f;
            HamletStory.Reached();
            if (spawned) return;
            spawned = true;
            for (int i = 0; people != null && i < people.Length && spots != null && i < spots.Length; i++)
            {
                if (people[i] == null || spots[i] == null) continue;
                var npc = NpcSpawner.Spawn(people[i], transform, spots[i].position, false);
                npc.transform.rotation = spots[i].rotation;
            }
        }

        void OnDisable() => World.DayNightLighting.Underground = 0f;
    }
}
