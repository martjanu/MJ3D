using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The New Game screen's hero (backlog 1, 2026-11-25): the chosen look standing in its idle, turning slowly, filmed by
    /// a camera of its own far below the title's world and shown in a RawImage. Built at runtime; <see cref="Show"/> puts
    /// another look on the same body.
    /// </summary>
    public class HeroPreview : MonoBehaviour
    {
        static readonly Vector3 Stage = new Vector3(0f, -900f, 0f);
        const int Layer = 31;   // nothing else in the title draws on it

        RenderTexture rt;
        Camera cam;
        GameObject body, lightGo;
        Transform turntable;
        int look = -1;
        float yaw = 200f;

        public RawImage Image { get; private set; }

        /// <summary>The preview in <paramref name="parent"/> (a RawImage of the given size).</summary>
        public static HeroPreview Create(Transform parent, Vector2 size)
        {
            var go = new GameObject("Hero Preview", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<HeroPreview>();
            p.Build(size);
            return p;
        }

        void Build(Vector2 size)
        {
            rt = new RenderTexture(Mathf.RoundToInt(size.x * 1.5f), Mathf.RoundToInt(size.y * 1.5f), 24) { name = "Hero Preview", antiAliasing = 4 };
            Image = gameObject.AddComponent<RawImage>();
            Image.texture = rt; Image.raycastTarget = false;
            ((RectTransform)transform).sizeDelta = size;

            turntable = new GameObject("Hero Preview Stage").transform;
            turntable.position = Stage;
            var camGo = new GameObject("Hero Preview Camera");
            camGo.transform.SetParent(turntable, false);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.cullingMask = 1 << Layer; cam.targetTexture = rt; cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 30f;
            cam.transform.localPosition = new Vector3(0f, 1.05f, 6.2f);
            cam.transform.LookAt(Stage + new Vector3(0f, 0.85f, 0f));
            if (camGo.TryGetComponent(out AudioListener al)) Destroy(al);
            lightGo = new GameObject("Hero Preview Light");
            lightGo.transform.SetParent(turntable, false);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.25f; l.color = new Color(1f, 0.93f, 0.82f);
            l.cullingMask = 1 << Layer; l.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(35f, 160f, 0f);
        }

        /// <summary>Stand this look on the stage.</summary>
        public void Show(int heroLook)
        {
            heroLook = HeroLooks.Clamp(heroLook);
            if (heroLook == look && body != null) return;
            look = heroLook;
            if (body == null)
            {
                var src = HeroLooks.Prefab(0);
                if (src == null) return;
                body = Instantiate(src, Stage, Quaternion.Euler(0f, yaw, 0f));
                body.name = "Hero Preview Body";
                KayKitRig.Ensure(body);
                foreach (var c in body.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }
            HeroLooks.Apply(body, look);
            foreach (var t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Update()
        {
            if (body == null) return;
            yaw += Time.unscaledDeltaTime * 22f;
            body.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void OnDestroy()
        {
            if (body != null) Destroy(body);
            if (turntable != null) Destroy(turntable.gameObject);
            if (rt != null) { rt.Release(); Destroy(rt); }
        }
    }
}
