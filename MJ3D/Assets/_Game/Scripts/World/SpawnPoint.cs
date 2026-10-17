using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>Named place where the hero appears when entering a scene ("start", "dungeon_path"...).</summary>
    public class SpawnPoint : MonoBehaviour
    {
        public string id = GameSession.ArriveNewGame;

        static readonly List<SpawnPoint> all = new List<SpawnPoint>();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Plain C# null when missing (safe to use with ??).</summary>
        public static SpawnPoint Find(string id)
        {
            foreach (var s in all) if (s != null && s.id == id) return s;
            return null;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.5f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, transform.position + Vector3.up * 0.5f + transform.forward);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();
    }
}
