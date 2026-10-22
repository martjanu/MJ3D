using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Gives a flat sea plane enough vertices for the Ashvale/Sea shader's swell to roll (a Unity plane has only
    /// 10 × 10 quads). The grid keeps the plane's own extent (±5 local units), so scale and placement don't change.
    /// <see cref="Flow"/> slides the waves past (the open sea under a moving ship).
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public class SeaSurface : MonoBehaviour
    {
        [Tooltip("Roughly how many metres per grid quad (smaller = smoother swell, more vertices).")]
        public float metresPerQuad = 4f;
        public int maxPerSide = 200;

        static readonly int FlowId = Shader.PropertyToID("_Flow");
        Material mat;

        /// <summary>The water's drift past a still world (m/s, world x and z): set by the voyage, zero in the harbour.</summary>
        public Vector2 Flow
        {
            get => mat != null ? (Vector2)mat.GetVector(FlowId) : Vector2.zero;
            set { if (mat == null) Grab(); if (mat != null) mat.SetVector(FlowId, new Vector4(value.x, value.y, 0f, 0f)); }
        }

        void Awake()
        {
            Grab();
            var mf = GetComponent<MeshFilter>();
            var s = transform.lossyScale;
            int nx = Mathf.Clamp(Mathf.RoundToInt(10f * Mathf.Abs(s.x) / metresPerQuad), 10, maxPerSide);
            int nz = Mathf.Clamp(Mathf.RoundToInt(10f * Mathf.Abs(s.z) / metresPerQuad), 10, maxPerSide);
            mf.sharedMesh = Grid(nx, nz);
        }

        void Grab()
        {
            var r = GetComponent<Renderer>();
            if (r != null && r.sharedMaterial != null && Application.isPlaying) mat = r.material;   // an instance: flow is per sea
        }

        static Mesh Grid(int nx, int nz)
        {
            var m = new Mesh { name = "Sea Grid " + nx + "x" + nz };
            if ((nx + 1) * (nz + 1) > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            var v = new Vector3[(nx + 1) * (nz + 1)];
            var uv = new Vector2[v.Length];
            for (int z = 0; z <= nz; z++)
                for (int x = 0; x <= nx; x++)
                {
                    int i = z * (nx + 1) + x;
                    v[i] = new Vector3(-5f + 10f * x / nx, 0f, -5f + 10f * z / nz);
                    uv[i] = new Vector2(x / (float)nx, z / (float)nz);
                }
            var tri = new int[nx * nz * 6];
            int k = 0;
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int a = z * (nx + 1) + x, b = a + 1, c = a + nx + 1, d = c + 1;
                    tri[k++] = a; tri[k++] = c; tri[k++] = b;
                    tri[k++] = b; tri[k++] = c; tri[k++] = d;
                }
            m.vertices = v; m.uv = uv; m.triangles = tri;
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(10f, 4f, 10f));
            return m;
        }
    }
}
