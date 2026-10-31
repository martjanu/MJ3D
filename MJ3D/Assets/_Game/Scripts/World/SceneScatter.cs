using System.Collections.Generic;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Lays a scene's packed kit pieces (<see cref="ScatterData"/>) back out as the scene loads, before anything else's
    /// Awake looks for them. Pieces under an inactive parent (a region not yet entered) wait there, as before.
    /// In the editor (not playing) they are laid out too, as a preview that is never saved into the scene.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-10000)]
    public class SceneScatter : MonoBehaviour
    {
        public ScatterData data;
        public Transform[] parents = new Transform[0];

        public int Spawned { get; private set; }

        readonly List<GameObject> preview = new List<GameObject>();

        void Awake()
        {
            if (Application.isPlaying) Spawn(false);
        }

        void OnEnable()
        {
            if (!Application.isPlaying && preview.Count == 0) Spawn(true);
        }

        void OnDisable()
        {
            if (Application.isPlaying) return;
            foreach (var g in preview) if (g != null) DestroyImmediate(g);
            preview.Clear();
            Spawned = 0;
        }

        void Spawn(bool editorPreview)
        {
            if (data == null) return;
            var pieces = data.pieces;
            for (int i = 0; i < pieces.Length; i++)
            {
                var p = pieces[i];
                var prefab = p.prefab >= 0 && p.prefab < data.prefabs.Length ? data.prefabs[p.prefab] : null;
                if (prefab == null) continue;
                Transform parent = p.parent >= 0 && p.parent < parents.Length ? parents[p.parent] : null;
                var go = Instantiate(prefab, parent, false);
                go.name = p.name;
                go.layer = p.layer;
                go.transform.SetLocalPositionAndRotation(p.position, p.rotation);
                go.transform.localScale = p.scale;
                for (int k = 0; k < p.partCount; k++) AddPart(go.transform, data.parts[p.firstPart + k]);
                if (p.occlusion) go.AddComponent<OcclusionGroup>();
                if (!p.active) go.SetActive(false);
                if (editorPreview)
                {
                    foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
                    preview.Add(go);
                }
                Spawned++;
            }
        }

        static void AddPart(Transform owner, ScatterData.Part part)
        {
            var g = new GameObject(part.name);
            g.layer = part.layer;
            g.transform.SetParent(owner, false);
            g.transform.SetLocalPositionAndRotation(part.position, part.rotation);
            g.transform.localScale = part.scale;
            switch (part.shape)
            {
                case ScatterData.Shape.Box:
                    var b = g.AddComponent<BoxCollider>(); b.center = part.center; b.size = part.size; b.isTrigger = part.trigger; break;
                case ScatterData.Shape.Sphere:
                    var s = g.AddComponent<SphereCollider>(); s.center = part.center; s.radius = part.radius; s.isTrigger = part.trigger; break;
                default:
                    var c = g.AddComponent<CapsuleCollider>(); c.center = part.center; c.radius = part.radius; c.height = part.height; c.direction = part.direction; c.isTrigger = part.trigger; break;
            }
        }
    }
}
