using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// A watcher's sight in Nyx's lessons, drawn on the ground as a pale fan (red once it has him). Seen: the hero inside
    /// the fan's reach and angle with nothing solid between (walls, the house, the cart). Turns with its transform.
    /// </summary>
    public class WatchFan : MonoBehaviour
    {
        public float reach = 8f, angle = 70f;
        public bool Seeing { get; private set; }
        MeshRenderer fan;
        Material mat;
        static readonly Color Calm = new Color(1f, 0.95f, 0.75f, 0.22f), Alarm = new Color(1f, 0.25f, 0.2f, 0.4f);

        public static WatchFan Attach(Transform who, float reach, float angle)
        {
            var go = new GameObject("Watch Fan");
            go.transform.SetParent(who, false);
            go.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var f = go.AddComponent<WatchFan>();
            f.reach = reach; f.angle = angle;
            f.Build();
            return f;
        }

        void Build()
        {
            const int seg = 24;
            var mesh = new Mesh { name = "Watch Fan" };
            var v = new Vector3[seg + 2]; var t = new int[seg * 3];
            v[0] = Vector3.zero;
            for (int i = 0; i <= seg; i++)
            {
                float a = Mathf.Deg2Rad * (-angle / 2f + angle * i / seg);
                v[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * reach;
            }
            for (int i = 0; i < seg; i++) { t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = i + 2; }
            mesh.vertices = v; mesh.triangles = t; mesh.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh = Core.RuntimeAssetOwner.Own(gameObject, mesh);
            fan = gameObject.AddComponent<MeshRenderer>();
            fan.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mat = Core.RuntimeAssetOwner.Own(gameObject, new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000;
            mat.color = Calm;
            fan.sharedMaterial = mat;
        }

        /// <summary>Is the point inside a fan at <paramref name="eye"/> facing <paramref name="forward"/> (plain rule, for the
        /// tests; no walls)?</summary>
        public static bool InFan(Vector3 eye, Vector3 forward, Vector3 point, float reach, float angle)
        {
            Vector3 d = point - eye; d.y = 0f; forward.y = 0f;
            if (d.magnitude > reach) return false;
            if (d.sqrMagnitude < 0.01f) return true;
            return Vector3.Angle(forward, d) <= angle / 2f;
        }

        /// <summary>Does it see the hero now (in the fan, and nothing solid between)?</summary>
        public bool Sees(Hero hero)
        {
            if (hero == null || !isActiveAndEnabled) return false;
            Vector3 eye = transform.position + Vector3.up * 1.5f, at = hero.transform.position + Vector3.up * 1.2f;
            if (!InFan(transform.position, transform.forward, hero.transform.position, reach, angle)) return false;
            int walls = LayerMask.GetMask("Wall");
            return !Physics.Linecast(eye, at, walls, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Shown as seeing (red) or calm.</summary>
        public void Show(bool seeing) { Seeing = seeing; if (mat != null) mat.color = seeing ? Alarm : Calm; }
    }
}
