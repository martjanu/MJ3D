using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.City
{
    /// <summary>
    /// The harbour guard's line across the arrival pier where it meets the quay (the user, 2026-11-01): nobody walks into
    /// Vellmark until the harbour fee is settled with Harbourmaster Quint, paid, or written on the city's books when your
    /// purse can't cover it (<see cref="VellmarkStory.HarbourOwedAction"/>). A carving NavMesh obstacle holds the line;
    /// walk up to it and the guard tells you why. Gone for good once <see cref="VellmarkStory.HarbourPaid"/> is set.
    /// Added to the Vellmark manager at runtime.
    /// </summary>
    public class HarbourGate : MonoBehaviour
    {
        public const string GuardId = "npc_c5_pier_guard";
        /// <summary>The line: across the middle pier, three metres short of the quay.</summary>
        public static Vector3 LinePoint => new Vector3(VellmarkMap.Quay.x - 3f, 0f, VellmarkMap.Piers[1].y);
        const float Width = 7f, Warn = 3.5f, WarnEvery = 6f;

        GameObject line;
        float nextWarn, nextCheck;

        static bool Paid => GameSession.Current == null || GameSession.Current.Flags.Has(VellmarkStory.HarbourPaid);

        void Start()
        {
            if (Paid || TitleScene.Active) return;
            line = new GameObject("Harbour Guard Line");
            line.transform.position = LinePoint + Vector3.up * 1f;
            var ob = line.AddComponent<NavMeshObstacle>();
            ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(1.2f, 3f, Width); ob.carving = true; ob.carveOnlyStationary = false;
        }

        void Update()
        {
            if (line == null || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            if (Paid) { Destroy(line); line = null; return; }
            var hero = Hero.Current;
            if (hero == null || Time.time < nextWarn) return;
            Vector3 p = hero.transform.position;
            if (Mathf.Abs(p.z - LinePoint.z) < Width * 0.5f + 1f && Mathf.Abs(p.x - LinePoint.x) < Warn)
            {
                nextWarn = Time.time + WarnEvery;
                UIMessageEvent.Show("Harbour Guard: \"Not one step into the city till the fee's settled. Harbourmaster Quint — back there on the pier.\"", new Color(0.95f, 0.8f, 0.55f));
            }
        }

        void OnDestroy() { if (line != null) Destroy(line); }
    }
}
