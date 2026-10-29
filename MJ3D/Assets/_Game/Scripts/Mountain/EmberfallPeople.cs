using Ashvale.Npc;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// Emberfall's people (Chapter VIII): Wren Morne, Bram Coldwater, the craftspeople at their stalls and the smithy, the
    /// mage at the tower's door, the refugees by the braziers. They come out at their spots when the Snowfields become
    /// the hero's region. Walking into the village the first time marks it reached.
    /// </summary>
    public class EmberfallPeople : MonoBehaviour
    {
        [SerializeField] NpcDefinition[] people;
        [SerializeField] Transform[] spots;
        public float radius = 44f;

        bool spawned;

        void OnEnable()
        {
            if (spawned) return;
            spawned = true;
            for (int i = 0; people != null && i < people.Length && spots != null && i < spots.Length; i++)
            {
                if (people[i] == null || spots[i] == null) continue;
                var npc = NpcSpawner.Spawn(people[i], transform, spots[i].position, false);
                npc.transform.rotation = spots[i].rotation;
            }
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
