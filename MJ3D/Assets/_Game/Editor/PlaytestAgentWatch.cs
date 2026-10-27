using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Editor-only play-test aid: while on, every editor frame in Play mode notes any enabled NavMeshAgent that is
    /// not on the NavMesh (Unity's "Failed to create agent…" warning has no stack trace), with its path, position and
    /// the scene time, so the spawn behind the warning can be found. Read with <see cref="Report"/>.
    /// </summary>
    public static class PlaytestAgentWatch
    {
        static readonly List<string> seen = new List<string>();
        static readonly HashSet<int> known = new HashSet<int>();
        static bool on;

        public static void Start()
        {
            seen.Clear(); known.Clear();
            if (!on) { EditorApplication.update += Tick; Application.logMessageReceived += OnLog; on = true; }
        }

        public static void Stop() { if (on) { EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog; on = false; } }

        /// <summary>The moment Unity logs the warning, the agent that caused it still exists: note every enabled agent
        /// that isn't on the NavMesh right then (inactive ones included).</summary>
        static void OnLog(string message, string stack, LogType type)
        {
            if (message == null || !message.StartsWith("Failed to create agent")) return;
            var sb = new System.Text.StringBuilder("WARNING at t" + Time.time.ToString("F2") + " frame " + Time.frameCount + ":");
            foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (a == null || a.isOnNavMesh) continue;
                string path = a.name; var t = a.transform.parent;
                for (int d = 0; t != null && d < 5; d++) { path = t.name + "/" + path; t = t.parent; }
                sb.Append(" [" + path + " en=" + a.enabled + " act=" + a.gameObject.activeInHierarchy + " @" + a.transform.position.ToString("F1") + " " + a.gameObject.scene.name + "]");
            }
            if (!string.IsNullOrEmpty(stack)) sb.Append(" stack: " + stack.Replace("\n", " | "));
            seen.Add(sb.ToString());
        }

        public static string Report() => seen.Count == 0 ? "none" : string.Join("\n", seen);

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
            {
                if (a == null || !a.enabled || !a.gameObject.activeInHierarchy || a.isOnNavMesh || !known.Add(a.GetInstanceID())) continue;
                string path = a.name; var t = a.transform.parent;
                for (int d = 0; t != null && d < 5; d++) { path = t.name + "/" + path; t = t.parent; }
                bool near = NavMesh.SamplePosition(a.transform.position, out var h, 5f, NavMesh.AllAreas);
                seen.Add(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " t" + Time.time.ToString("F1") + " " + path + " @" + a.transform.position.ToString("F2")
                         + (near ? " nearest " + h.position.ToString("F2") + " d=" + Vector3.Distance(h.position, a.transform.position).ToString("F2") : " no mesh within 5 m"));
            }
        }
    }
}
