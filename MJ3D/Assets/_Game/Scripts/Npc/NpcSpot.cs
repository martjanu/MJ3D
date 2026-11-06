using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Npc
{
    /// <summary>A named place an NPC's schedule can send them to (counter, tavern table, home door, well).</summary>
    public class NpcSpot : MonoBehaviour
    {
        public string id;
        [Tooltip("Inside a building: the NPC is considered 'at work' here (counters open).")]
        public bool indoors;
        [Tooltip("A home's door (or a bed upstairs): the NPC goes inside, disappears from the street and the house is locked until they come out.")]
        public bool home;
        [Tooltip("Shown in the locked-door message, e.g. \"the inn\".")]
        public string houseName;
        [Tooltip("A bed: on reaching this spot the NPC lies down here (feet at this point, head away from its forward) and sleeps, still in view.")]
        public Transform lieAt;
        [Tooltip("Shown when the hero tries to talk to the sleeper.")]
        [TextArea] public string sleepMessage;
        [Tooltip("Somewhere to potter about: while the schedule says this spot, the NPC goes from one of these to the next (the first one first), lingering a while at each.")]
        public NpcSpot[] roam = new NpcSpot[0];
        [Tooltip("Lingering here, the NPC reads (a book in hand).")]
        public bool reads;
        [Tooltip("How long to linger here when roaming (seconds, min..max).")]
        public Vector2 stay = new Vector2(10f, 22f);
        [Tooltip("A place several people share (a square, a game's crowd): each stands somewhere within this many metres of it, not all on the one point (2026-11-06).")]
        public float spread;

        static readonly List<NpcSpot> all = new List<NpcSpot>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static NpcSpot Find(string id)
        {
            foreach (var s in all) if (s != null && s.id == id) return s;
            return null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.1f, new Vector3(0.6f, 0.2f, 0.6f));
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + transform.forward * 0.8f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
