using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// A scene's plain kit pieces (plants, trees, rocks nothing refers to) as data instead of thousands of prefab
    /// instances in the scene file, which kept Chapter XI's scenes past the repository's size limit. Written by the
    /// editor's ScenePacker after a builder has laid the scene out (and baked its NavMesh); laid back out on load by
    /// <see cref="SceneScatter"/>. A piece keeps its name, layer, place, any OcclusionGroup and the collider children the
    /// builder gave it.
    /// </summary>
    public class ScatterData : ScriptableObject
    {
        [System.Serializable]
        public struct Piece
        {
            public int prefab, parent;          // indexes into prefabs / SceneScatter.parents (-1: the scene root)
            public string name;
            public int layer;
            public bool active, occlusion;
            public Vector3 position, scale;
            public Quaternion rotation;
            public int firstPart, partCount;    // its collider children in parts
        }

        public enum Shape { Box, Sphere, Capsule }

        [System.Serializable]
        public struct Part
        {
            public string name;
            public int layer;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Shape shape;
            public bool trigger;
            public Vector3 center, size;
            public float radius, height;
            public int direction;
        }

        public GameObject[] prefabs = new GameObject[0];
        public Piece[] pieces = new Piece[0];
        public Part[] parts = new Part[0];
    }
}
