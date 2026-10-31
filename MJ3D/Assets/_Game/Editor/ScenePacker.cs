using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Takes a built scene's plain kit pieces out of the scene file into a <see cref="ScatterData"/> asset, laid back
    /// out on load by a <see cref="SceneScatter"/>. Run by a builder last, after its NavMesh is baked. A piece is packed
    /// only when it is a model (.fbx) placed as it is: changed in nothing but its place, name, layer, static flags and
    /// active state; nothing added but an OcclusionGroup and childless collider children; and nothing in the scene
    /// refers to it or to anything inside it. Everything else stays in the scene as it was.
    /// </summary>
    public static class ScenePacker
    {
        static readonly HashSet<string> Allowed = new HashSet<string> { "m_Name", "m_StaticEditorFlags", "m_Layer", "m_IsActive" };

        /// <summary>Pack <paramref name="scene"/>'s plain kit pieces into <paramref name="dataPath"/>; the number packed.</summary>
        public static int Pack(Scene scene, string dataPath)
        {
            var all = new List<GameObject>();
            foreach (var r in scene.GetRootGameObjects()) foreach (var t in r.GetComponentsInChildren<Transform>(true)) all.Add(t.gameObject);

            var candidates = new HashSet<GameObject>();
            foreach (var go in all)
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(go) && AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go)).EndsWith(".fbx"))
                    candidates.Add(go);

            // anything a script (or anything else that isn't a piece's own make-up) points at stays in the scene
            var referenced = new HashSet<GameObject>();
            foreach (var go in all)
                foreach (var c in go.GetComponents<Component>())
                {
                    if (c == null || c is Transform || c is MeshFilter || c is Renderer || c is Collider || c is OcclusionGroup) continue;
                    var it = new SerializedObject(c).GetIterator();
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                        var o = it.objectReferenceValue;
                        var target = o is GameObject g ? g : o is Component oc ? oc.gameObject : null;
                        for (var t = target != null && target.scene == scene ? target.transform : null; t != null; t = t.parent)
                            if (candidates.Contains(t.gameObject)) referenced.Add(t.gameObject);
                    }
                }

            var data = AssetDatabase.LoadAssetAtPath<ScatterData>(dataPath);
            if (data == null) { data = ScriptableObject.CreateInstance<ScatterData>(); AssetDatabase.CreateAsset(data, dataPath); }
            var prefabs = new List<GameObject>(); var prefabIndex = new Dictionary<GameObject, int>();
            var parents = new List<Transform>(); var parentIndex = new Dictionary<Transform, int>();
            var pieces = new List<ScatterData.Piece>(); var parts = new List<ScatterData.Part>();
            var packed = new List<GameObject>();

            foreach (var go in candidates)
            {
                if (referenced.Contains(go) || !Plain(go, out bool occlusion, out var childParts)) continue;
                var src = (GameObject)PrefabUtility.GetCorrespondingObjectFromSource(go);
                if (!prefabIndex.TryGetValue(src, out int pi)) { pi = prefabs.Count; prefabs.Add(src); prefabIndex[src] = pi; }
                int par = -1;
                var parent = go.transform.parent;
                if (parent != null && !parentIndex.TryGetValue(parent, out par)) { par = parents.Count; parents.Add(parent); parentIndex[parent] = par; }
                pieces.Add(new ScatterData.Piece
                {
                    prefab = pi, parent = par, name = go.name, layer = go.layer, active = go.activeSelf, occlusion = occlusion,
                    position = go.transform.localPosition, rotation = go.transform.localRotation, scale = go.transform.localScale,
                    firstPart = parts.Count, partCount = childParts.Count,
                });
                parts.AddRange(childParts);
                packed.Add(go);
            }

            foreach (var go in packed) Object.DestroyImmediate(go);
            data.prefabs = prefabs.ToArray(); data.pieces = pieces.ToArray(); data.parts = parts.ToArray();
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);

            var holder = new GameObject("Scene Scatter");
            SceneManager.MoveGameObjectToScene(holder, scene);
            var sc = holder.AddComponent<SceneScatter>();
            sc.data = data; sc.parents = parents.ToArray();
            Debug.Log("[ScenePacker] " + pieces.Count + " pieces (" + prefabs.Count + " models, " + parts.Count + " colliders) packed into " + dataPath + "; " + referenced.Count + " kept for references");
            return pieces.Count;
        }

        /// <summary>The piece is the model as it is (bar its place and the few things <see cref="SceneScatter"/> restores).</summary>
        static bool Plain(GameObject go, out bool occlusion, out List<ScatterData.Part> childParts)
        {
            occlusion = false; childParts = new List<ScatterData.Part>();
            var srcGo = PrefabUtility.GetCorrespondingObjectFromSource(go);
            var srcTr = srcGo.transform;
            foreach (var m in PrefabUtility.GetPropertyModifications(go) ?? new PropertyModification[0])
            {
                if (m.target != srcGo && m.target != srcTr) return false;
                string p = m.propertyPath;
                if (!(p.StartsWith("m_LocalPosition.") || p.StartsWith("m_LocalRotation.") || p.StartsWith("m_LocalScale.") || p.StartsWith("m_LocalEulerAnglesHint.") || Allowed.Contains(p))) return false;
            }
            if (PrefabUtility.GetRemovedComponents(go).Count > 0 || PrefabUtility.GetRemovedGameObjects(go).Count > 0) return false;
            foreach (var a in PrefabUtility.GetAddedComponents(go))
            {
                if (!(a.instanceComponent is OcclusionGroup) || a.instanceComponent.gameObject != go) return false;
                occlusion = true;
            }
            foreach (var a in PrefabUtility.GetAddedGameObjects(go))
            {
                var child = a.instanceGameObject;
                if (child.transform.parent != go.transform || child.transform.childCount > 0 || !child.activeSelf) return false;
                var cols = child.GetComponents<Component>();
                if (cols.Length != 2) return false;   // its Transform and one collider
                var part = new ScatterData.Part
                {
                    name = child.name, layer = child.layer,
                    position = child.transform.localPosition, rotation = child.transform.localRotation, scale = child.transform.localScale,
                };
                switch (cols[1])
                {
                    case BoxCollider b: part.shape = ScatterData.Shape.Box; part.center = b.center; part.size = b.size; part.trigger = b.isTrigger; break;
                    case SphereCollider s: part.shape = ScatterData.Shape.Sphere; part.center = s.center; part.radius = s.radius; part.trigger = s.isTrigger; break;
                    case CapsuleCollider c: part.shape = ScatterData.Shape.Capsule; part.center = c.center; part.radius = c.radius; part.height = c.height; part.direction = c.direction; part.trigger = c.isTrigger; break;
                    default: return false;
                }
                if (!((Collider)cols[1]).enabled) return false;
                childParts.Add(part);
            }
            return true;
        }
    }
}
