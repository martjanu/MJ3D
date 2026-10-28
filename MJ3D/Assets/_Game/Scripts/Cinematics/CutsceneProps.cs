using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The Blender props that replaced primitive shapes in the cutscenes and the voyage (Art/Resources/CutsceneProps,
    /// approved 2026-10-28): the ghost galleon's boarding plank, the scene boat and its oars, the survivor's canvas
    /// bundle, Sunwell's falling debris. Each returns null when its model is missing, and the caller keeps its old shape.
    /// </summary>
    public static class CutsceneProps
    {
        const string Dir = "CutsceneProps/";

        static GameObject Load(string name) => Resources.Load<GameObject>(Dir + name);

        /// <summary>The boarding plank, centred on the parent's origin like the old board (its top 0.07 above), running
        /// along +Z for <paramref name="length"/> metres; the iron spikes bite at the -Z end (the Kittiwake's rail).</summary>
        public static Transform Plank(Transform parent, float length)
        {
            var src = Load("CP_BoardingPlank"); if (src == null) return null;
            var g = Object.Instantiate(src, parent, false);
            g.name = "Board";
            g.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            g.transform.localScale = new Vector3(1f, 1f, length / 8f);
            return g.transform;
        }

        /// <summary>The canvas bundle, its middle at the parent's origin.</summary>
        public static Transform Bundle(Transform parent)
        {
            var src = Load("CP_Bundle"); if (src == null) return null;
            var g = Object.Instantiate(src, parent, false);
            g.name = "Bundle";
            return g.transform;
        }

        /// <summary>The boat's hull, keel on the parent's origin, bow toward +Z.</summary>
        public static Transform BoatHull(Transform parent)
        {
            var src = Load("CP_Boat"); if (src == null) return null;
            var g = Object.Instantiate(src, parent, false);
            g.name = "Hull";
            return g.transform;
        }

        /// <summary>An oar under its pivot: the handle 0.35 up the pivot's +Y, the blade down its -Y.</summary>
        public static Transform Oar(Transform pivot)
        {
            var src = Load("CP_Oar"); if (src == null) return null;
            var g = Object.Instantiate(src, pivot, false);
            g.name = "Oar Model";
            return g.transform;
        }

        /// <summary>One of Sunwell's debris pieces (mud bricks, a broken roof beam, a lump of adobe), about a metre.</summary>
        public static GameObject Debris(int variant)
        {
            var src = Load("CP_Debris_" + (char)('A' + Mathf.Abs(variant) % 3));
            return src != null ? Object.Instantiate(src) : null;
        }
    }
}
