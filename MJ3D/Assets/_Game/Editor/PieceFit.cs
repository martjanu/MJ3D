using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Fitting a Blender piece into the box it stands for (the interiors audit, 2026-11-09): of the four quarter turns,
    /// those that lay the model's long side along the box's; of those, the one whose front faces <c>want</c> (or no
    /// turn when it doesn't matter). Then the model is scaled per axis to the box and stood on the box's floor.
    /// </summary>
    public static class PieceFit
    {
        public static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>A box's size and middle in <paramref name="parent"/>'s space (a unit cube scaled, or its BoxCollider).</summary>
        public static void BoxIn(Transform box, Transform parent, out Vector3 size, out Vector3 centre, out Quaternion rot)
        {
            rot = Quaternion.Inverse(parent.rotation) * box.rotation;
            var bc = box.GetComponent<BoxCollider>();
            var mf = box.GetComponent<MeshFilter>();
            Vector3 local = Vector3.one, c = Vector3.zero;
            if (mf != null && mf.sharedMesh != null) { local = mf.sharedMesh.bounds.size; c = mf.sharedMesh.bounds.center; }
            else if (bc != null) { local = bc.size; c = bc.center; }
            var ls = box.lossyScale; var ps = parent.lossyScale;
            size = new Vector3(local.x * ls.x / ps.x, local.y * ls.y / ps.y, local.z * ls.z / ps.z);
            centre = parent.InverseTransformPoint(box.TransformPoint(c));
        }

        /// <summary>The bounds of everything that draws under go, in <paramref name="space"/>'s frame.</summary>
        public static Bounds LocalBounds(Transform space, GameObject go)
        {
            bool any = false; var b = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var mbb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mbb.center + Vector3.Scale(mbb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>Put <paramref name="src"/> under <paramref name="parent"/> filling the box (size/centre/rotation
        /// in the parent's frame), its front (model space) toward <paramref name="want"/> (parent space; zero = any).</summary>
        public static GameObject Into(GameObject src, Transform parent, string name, Vector3 size, Vector3 centre, Quaternion boxRot, Vector3 modelFront, Vector3 want)
        {
            var mb = LocalBounds(src.transform, src);
            float bestScore = float.MinValue; Quaternion best = Quaternion.identity;
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, 90f * k, 0f);
                var rs = Abs(q * mb.size);
                bool alongOk = (rs.x >= rs.z) == (size.x >= size.z) || Mathf.Abs(size.x - size.z) < 0.05f;
                float face = want == Vector3.zero ? (k == 0 ? 1f : 0f) : Vector3.Dot(boxRot * q * modelFront, want);
                float score = (alongOk ? 10f : 0f) + face;
                if (score > bestScore) { bestScore = score; best = q; }
            }
            var rot = boxRot * best;
            var inModel = Abs(Quaternion.Inverse(best) * size);
            var scale = new Vector3(inModel.x / Mathf.Max(1e-4f, mb.size.x), inModel.y / Mathf.Max(1e-4f, mb.size.y), inModel.z / Mathf.Max(1e-4f, mb.size.z));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.name = name;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            var bottom = centre - boxRot * Vector3.up * size.y / 2f;
            go.transform.localPosition = bottom - rot * Vector3.Scale(scale, new Vector3(mb.center.x, mb.min.y, mb.center.z));
            foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }
    }
}
