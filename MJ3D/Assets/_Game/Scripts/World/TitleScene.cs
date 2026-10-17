using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ashvale.World
{
    /// <summary>
    /// Title screen background: loads the village additively, freezes the light at dusk (lamps lit),
    /// hides the name plates, adds evening haze and slowly circles the camera around Ashvale, keeping the
    /// village to the right of the menu panel.
    /// </summary>
    public class TitleScene : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] Vector3 center = new Vector3(2f, 3f, 6f);
        [SerializeField, Min(10f)] float radius = 64f;
        [SerializeField] float height = 15f;
        [SerializeField] float degreesPerSecond = 1.6f;
        [SerializeField] float startYaw = 205f;
        [Tooltip("Aim this far to the left of the centre so the village sits right of the menu panel.")]
        [SerializeField] float sideOffset = 15f;
        [SerializeField, Range(0f, 24f)] float hour = 19.6f;
        [SerializeField] Color fogColor = new Color(0.25f, 0.19f, 0.25f);
        [SerializeField] Color landColor = new Color(0.05f, 0.065f, 0.055f);
        [SerializeField] Color treeColor = new Color(0.03f, 0.045f, 0.04f);

        float yaw;
        Material treeMaterial;

        /// <summary>True once the village background has loaded (the menu fades in after this).</summary>
        public static bool Loaded { get; private set; }

        IEnumerator Start()
        {
            Loaded = false;
            yaw = startYaw;
            DayNightLighting.PreviewHour = hour;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 330f;
            BuildLandscape();
            if (RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_Exposure"))
            {
                var sky = new Material(RenderSettings.skybox) { name = "Title Dusk Sky" };
                sky.SetFloat("_Exposure", 0.55f);
                if (sky.HasProperty("_AtmosphereThickness")) sky.SetFloat("_AtmosphereThickness", 1.9f);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.45f, 0.4f, 0.6f));
                if (sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize", 0.03f);
                RenderSettings.skybox = sky;
            }
            var op = SceneManager.LoadSceneAsync(GameSession.TownScene, LoadSceneMode.Additive);
            while (op != null && !op.isDone) yield return null;
            foreach (var b in FindObjectsByType<Billboard>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) b.gameObject.SetActive(false);
            var light = FindFirstObjectByType<DayNightLighting>();
            if (light != null && light.Sun != null) RenderSettings.sun = light.Sun;
            Loaded = true;
        }

        /// <summary>Dark land, hills and tree silhouettes around the village so the horizon reads at dusk.</summary>
        void BuildLandscape()
        {
            var land = new GameObject("Title Landscape").transform;
            var block = new MaterialPropertyBlock();
            System.Func<PrimitiveType, Vector3, Vector3, Color, GameObject> make = (type, pos, scale, color) =>
            {
                var go = GameObject.CreatePrimitive(type);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(land, false);
                go.transform.position = pos;
                go.transform.localScale = scale;
                var r = go.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                block.SetColor("_BaseColor", color);
                r.SetPropertyBlock(block);
                return go;
            };
            make(PrimitiveType.Cube, new Vector3(0f, -0.35f, 0f), new Vector3(900f, 0.5f, 900f), landColor);
            var rng = new System.Random(11);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.2f;
                float d = 150f + (float)rng.NextDouble() * 70f;
                float s = 50f + (float)rng.NextDouble() * 60f;
                make(PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * d, -s * 0.25f, Mathf.Sin(a) * d), new Vector3(s * 1.6f, s * 0.55f, s), landColor * 0.8f);
            }
            var cone = ConeMesh(10);
            for (int i = 0; i < 170; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float d = 58f + (float)rng.NextDouble() * 80f;
                float h = 8f + (float)rng.NextDouble() * 9f;
                var tree = new GameObject("Pine");
                tree.transform.SetParent(land, false);
                tree.transform.position = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                tree.transform.localScale = new Vector3(h * 0.32f, h, h * 0.32f);
                tree.AddComponent<MeshFilter>().sharedMesh = cone;
                var r = tree.AddComponent<MeshRenderer>();
                r.sharedMaterial = treeMaterial != null ? treeMaterial : (treeMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")));
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                block.SetColor("_BaseColor", treeColor);
                r.SetPropertyBlock(block);
            }
        }

        /// <summary>Unit cone (radius 1, height 1, base at y = 0) for pine silhouettes.</summary>
        static Mesh ConeMesh(int segments)
        {
            var v = new Vector3[segments + 2];
            var t = new int[segments * 6];
            v[0] = Vector3.up;
            v[segments + 1] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float ang = i / (float)segments * Mathf.PI * 2f;
                v[i + 1] = new Vector3(Mathf.Cos(ang), 0.12f, Mathf.Sin(ang));
                int n = (i + 1) % segments + 1;
                t[i * 6] = 0; t[i * 6 + 1] = n; t[i * 6 + 2] = i + 1;
                t[i * 6 + 3] = segments + 1; t[i * 6 + 4] = i + 1; t[i * 6 + 5] = n;
            }
            var m = new Mesh { name = "Pine Cone", vertices = v, triangles = t };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        void OnDestroy()
        {
            DayNightLighting.PreviewHour = -1f;
            Loaded = false;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            yaw += degreesPerSecond * Time.unscaledDeltaTime;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.position = center + rot * new Vector3(0f, 0f, -radius) + Vector3.up * height;
            cam.transform.LookAt(center + Vector3.up * 2f - rot * Vector3.right * sideOffset);
        }
    }
}
