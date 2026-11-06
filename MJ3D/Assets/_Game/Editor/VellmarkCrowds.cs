using System.Collections.Generic;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Vellmark's shared places (the user, 2026-11-06: "several crowd into one place"): a street spot that two or more
    /// people's days send them to gets a <see cref="NpcSpot.spread"/>, so each stands somewhere of their own round it.
    /// Homes, doors, beds, stalls, places to potter and anyone's work spot (a keeper's) keep their one point.
    /// </summary>
    public static class VellmarkCrowds
    {
        [MenuItem("Ashvale/Chapter 5/Spread the shared standing places")]
        static void Menu()
        {
            var root = GameObject.Find("Vellmark");
            if (root == null) { Debug.LogError("[Crowds] Open the Vellmark scene first."); return; }
            Spread(root.transform, null);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        public static void Spread(Transform root, List<NpcDefinition> extra)
        {
            var people = new HashSet<NpcDefinition>();
            foreach (var sp in Object.FindObjectsByType<NpcSpawner>(FindObjectsSortMode.None))
            {
                var arr = new SerializedObject(sp).FindProperty("residents");
                for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue is NpcDefinition d) people.Add(d);
            }
            if (extra != null) foreach (var d in extra) if (d != null) people.Add(d);
            var users = new Dictionary<string, HashSet<string>>();
            var work = new HashSet<string>();
            foreach (var d in people)
            {
                if (d.schedule == null) continue;
                foreach (var e in d.schedule)
                {
                    if (string.IsNullOrEmpty(e.spot)) continue;
                    if (!users.TryGetValue(e.spot, out var set)) users[e.spot] = set = new HashSet<string>();
                    set.Add(d.id);
                    if (d.schedule.Length == 1 || !string.IsNullOrEmpty(d.runsService)) work.Add(e.spot);
                }
            }
            int n = 0;
            foreach (var s in Object.FindObjectsByType<NpcSpot>(FindObjectsSortMode.None))
            {
                if (s.gameObject.scene != root.gameObject.scene || s.id == null) continue;
                bool shared = users.TryGetValue(s.id, out var u) && u.Count >= 2;
                bool keep = s.home || s.indoors || s.lieAt != null || (s.roam != null && s.roam.Length > 0) || s.id.EndsWith("_door") || s.id.StartsWith("vm_stall_") || work.Contains(s.id);
                float want = shared && !keep ? Mathf.Clamp(0.9f * Mathf.Sqrt(u.Count), 1.4f, 3.5f) : 0f;
                if (s.id == "vm_fest_crowd") want = 3.5f;
                if (Mathf.Abs(s.spread - want) > 0.01f) { s.spread = want; EditorUtility.SetDirty(s); }
                if (want > 0f) n++;
            }
            Debug.Log("[Crowds] " + n + " shared places spread.");
        }
    }
}
