using Ashvale.Combat;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Dungeon
{
    public struct FloorLoadingEvent { public int floor; }
    public struct FloorEnteredEvent { public int floor; public bool firstVisit; }

    /// <summary>Graybox props built in code until real models exist.</summary>
    public static class PropFactory
    {
        public static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Color color, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            r.SetPropertyBlock(block);
            return go;
        }

        /// <summary>Root on the Interactable layer with a trigger-free box collider for right-click picking.</summary>
        public static GameObject InteractableRoot(string name, Transform parent, Vector3 position, Vector3 colliderSize)
        {
            var go = new GameObject(name);
            go.layer = Layers.Interactable;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var col = go.AddComponent<BoxCollider>();
            col.size = colliderSize;
            col.center = new Vector3(0f, colliderSize.y * 0.5f, 0f);
            return go;
        }
    }
}
