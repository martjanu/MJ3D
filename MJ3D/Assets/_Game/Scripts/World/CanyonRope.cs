using UnityEngine;

namespace Ashvale.World
{
    /// <summary>The sun-priest's rope tied at the top of the way down into the canyon: a stake and a rope over the edge.</summary>
    public static class CanyonRope
    {
        public static void Build(Transform at)
        {
            if (at == null || at.Find("Tied Rope") != null) return;
            var root = new GameObject("Tied Rope").transform;
            root.SetParent(at, false);
            root.localPosition = new Vector3(1.2f, 0f, 0.4f);
            var wood = Mat(new Color(0.42f, 0.28f, 0.16f)); var rope = Mat(new Color(0.78f, 0.66f, 0.42f));
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.45f, 0f), new Vector3(0.14f, 0.45f, 0.14f), wood, Vector3.zero);
            Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.7f, 0f), new Vector3(0.22f, 0.05f, 0.22f), rope, Vector3.zero);
            // the rope runs from the stake over the edge and down
            for (int i = 0; i < 6; i++)
                Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.65f - i * 0.05f, 0.3f + i * 0.4f), new Vector3(0.06f, 0.22f, 0.06f), rope, new Vector3(80f - i * 6f, 0f, 0f));
            for (int i = 0; i < 4; i++)
                Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.2f - i * 0.45f, 2.6f), new Vector3(0.06f, 0.24f, 0.06f), rope, Vector3.zero);
        }

        static Material Mat(Color c)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            return m;
        }

        static void Part(PrimitiveType t, Transform p, Vector3 pos, Vector3 scale, Material m, Vector3 euler)
        {
            var g = GameObject.CreatePrimitive(t);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localRotation = Quaternion.Euler(euler);
            g.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
