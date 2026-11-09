using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Runtime access to prop models that live in a Resources folder (Art/Resources/Galleon: Chapter IV's own props;
    /// Art/Resources/Camp: the camp tent). Built in Blender (Blender/tools/c4_galleon_props.py), set up by
    /// Editor/GalleonPropsBuilder. A missing model returns null, so the caller can keep its old graybox.
    /// The models carry no colliders: clicks, blocks and the NavMesh stay with the callers' own colliders.
    /// </summary>
    public static class PropModels
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();

        /// <summary>"Galleon/GL_Crate", "Camp/Camp_Tent", …</summary>
        public static GameObject Prefab(string path)
        {
            if (cache.TryGetValue(path, out var p)) return p;
            p = Resources.Load<GameObject>(path);
            cache[path] = p;
            return p;
        }

        public static bool Has(string path) => Prefab(path) != null;

        /// <summary>The model under <paramref name="parent"/> at a local position and turn (and scale); null when it's missing.</summary>
        public static GameObject Local(string path, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale)
        {
            var prefab = Prefab(path);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = prefab.name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            return go;
        }

        public static GameObject Local(string path, Transform parent, Vector3 localPos, Quaternion localRot) => Local(path, parent, localPos, localRot, Vector3.one);

        public static GameObject Local(string path, Transform parent) => Local(path, parent, Vector3.zero, Quaternion.identity, Vector3.one);

        /// <summary>The model under <paramref name="parent"/> at a world position and turn (and scale); null when it's missing.</summary>
        public static GameObject Place(string path, Transform parent, Vector3 worldPos, Quaternion worldRot, Vector3 scale)
        {
            var go = Local(path, parent, Vector3.zero, Quaternion.identity, scale);
            if (go == null) return null;
            go.transform.SetPositionAndRotation(worldPos, worldRot);
            return go;
        }

        public static GameObject Place(string path, Transform parent, Vector3 worldPos, Quaternion worldRot) => Place(path, parent, worldPos, worldRot, Vector3.one);

        /// <summary>Every material slot whose material name starts with <paramref name="prefix"/> (e.g. "GL_LanternGlow")
        /// gets <paramref name="material"/> instead: a lamp going out, a brazier lit.</summary>
        public static void Swap(GameObject model, string prefix, Material material)
        {
            if (model == null || material == null) return;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith(prefix)) { mats[i] = material; changed = true; }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>The renderer of one named piece of a model exported as several (the deckhouse's walls, a plate's face).</summary>
        public static Renderer Part(GameObject model, string childName)
        {
            if (model == null) return null;
            var t = model.transform.Find(childName);
            return t != null ? t.GetComponent<Renderer>() : null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => cache.Clear();
    }
}
