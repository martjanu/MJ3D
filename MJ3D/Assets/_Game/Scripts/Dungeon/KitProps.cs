using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>Runtime access to the kit prop prefabs (Resources/Props/*, built by PropVisualsBuilder).</summary>
    public static class KitProps
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        public static bool Has(string key) => Load(key) != null;

        static GameObject Load(string key)
        {
            if (cache.TryGetValue(key, out var p)) return p;
            p = Resources.Load<GameObject>("Props/" + key);
            cache[key] = p;
            return p;
        }

        /// <summary>Instantiate a prop under <paramref name="parent"/>; null when the prefab doesn't exist (caller keeps its graybox).</summary>
        public static GameObject Spawn(string key, Transform parent, Vector3 localPos, float yaw = 0f, float scale = 1f)
        {
            var prefab = Load(key);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent);
            go.name = key;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();
    }
}
