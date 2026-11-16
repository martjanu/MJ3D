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
