using Ashvale.Player;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Don't Starve-style temperature warning: the screen edges glow red as the body overheats and frost-blue as it
    /// freezes, stronger (and pulsing) near the danger line. Lives on its own overlay canvas under the HUD.
    /// </summary>
    public class TemperatureVignette : MonoBehaviour
    {
        static TemperatureVignette instance;
        /// <summary>The edges only show from this much heat or cold (0..1 of the body-temperature scale).</summary>
        public const float ShowFrom = 0.7f;   // (0.95 till 2026-11-19, the user: "the cold's frost round the edges comes from 70 %")
        RawImage image;
        float shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("Temperature Vignette");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<TemperatureVignette>();
        }

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;   // under the HUD (10): bars stay readable
            var go = new GameObject("Edges", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            image = go.AddComponent<RawImage>();
            image.texture = MakeEdgeTexture();
            image.raycastTarget = false;
            image.color = new Color(1f, 1f, 1f, 0f);
        }

        /// <summary>White at the edges and corners, clear in the middle (tinted at runtime).</summary>
        static Texture2D MakeEdgeTexture()
        {
            const int N = 128;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) * 0.55f + Mathf.Sqrt(u * u + v * v) * 0.45f;   // a soft rounded frame
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1.12f, d));   // only the outer rim
                    a *= 0.85f + 0.15f * Mathf.PerlinNoise(x * 0.11f, y * 0.11f);   // a little frost / heat-haze texture
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        void Update()
        {
            var hero = Hero.Current;
            float temp = 0f;
            if (hero != null && hero.IsAlive && hero.TryGetComponent(out HeroDesertNeeds dn) && dn.Active) temp = dn.BodyTemp;
            bool cutscene = Cinematics.Cutscene.Active;
            // only at the very edge: nothing below 95% heat / cold, then it comes in clearly and pulses
            float t = Mathf.Abs(temp);
            float strength = cutscene || t < ShowFrom ? 0f : Mathf.Lerp(0.2f, 1f, Mathf.InverseLerp(ShowFrom, 1f, t));
            if (strength > 0f) strength *= 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
            shown = Mathf.MoveTowards(shown, strength, Time.unscaledDeltaTime * 1.5f);
            Color c = temp >= 0f ? new Color(0.95f, 0.22f, 0.08f) : new Color(0.45f, 0.75f, 1f);
            c.a = shown * 0.75f;
            image.color = c;
        }
    }
}
