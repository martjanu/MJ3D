using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Player
{
    /// <summary>Display name / npc id → visual prefab. Built by the editor, read at runtime.</summary>
    public class NpcVisualTable : ScriptableObject
    {
        [System.Serializable] public class Entry { public string key; public GameObject prefab; }
        public List<Entry> entries = new List<Entry>();
        Dictionary<string, GameObject> map;

        public GameObject Find(string key)
        {
            if (map == null) { map = new Dictionary<string, GameObject>(System.StringComparer.OrdinalIgnoreCase); foreach (var e in entries) if (!string.IsNullOrEmpty(e.key) && e.prefab != null) map[e.key] = e.prefab; }
            return map.TryGetValue(key, out var p) ? p : null;
        }
    }
}
