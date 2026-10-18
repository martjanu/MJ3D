using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Big centred call to action for dramatic moments ("Use the Blue Flame Rune! (SPACE)", "Mash SPACE to break free!").
    /// Self-built overlay canvas above the HUD; pulses gently with unscaled time so it reads during slow motion.
    /// </summary>
    public class ScreenPrompt : MonoBehaviour
    {
        static ScreenPrompt instance;
        Text main, sub;
        CanvasGroup group;
        float shownAt;
        bool visible;
        Color color = Color.white;

        static ScreenPrompt Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("Screen Prompt");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ScreenPrompt>();
            instance.Build();
            return instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false; group.interactable = false;
            main = Make("Main", 54, new Vector2(0f, 120f), new Vector2(1600f, 90f), MenuStyle.Display);
            main.fontStyle = FontStyle.Bold;
            sub = Make("Sub", 26, new Vector2(0f, 60f), new Vector2(1400f, 50f), MenuStyle.Body);
            group.alpha = 0f;
        }

        Text Make(string name, int size, Vector2 pos, Vector2 dims, Font font)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var t = go.AddComponent<Text>();
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Outline>(); sh.effectColor = new Color(0f, 0f, 0f, 0.85f); sh.effectDistance = new Vector2(3f, -3f);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = dims;
            return t;
        }

        public static void Show(string text, string subText, Color c)
        {
            var p = Get();
            p.main.text = text; p.sub.text = subText ?? "";
            p.color = c;
            if (!p.visible) p.shownAt = Time.unscaledTime;
            p.visible = true;
        }

        public static void Hide() { if (instance != null) instance.visible = false; }

        void Update()
        {
            float target = visible ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * (visible ? 6f : 3f));
            if (group.alpha <= 0f) return;
            float pulse = 0.82f + 0.18f * Mathf.Sin((Time.unscaledTime - shownAt) * 7f);
            main.color = new Color(color.r, color.g, color.b, 1f) * pulse + new Color(0f, 0f, 0f, 1f - pulse);
            float s = visible ? Mathf.Lerp(1.25f, 1f, Mathf.Clamp01((Time.unscaledTime - shownAt) * 5f)) : 1f;
            main.rectTransform.localScale = Vector3.one * s;
            sub.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        }
    }
}
