using System;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Settings rows in the Gilded Dusk style (volumes, graphics quality, display mode, screen shake),
    /// shared by the title screen and the pause menu. Every change applies and saves immediately.
    /// </summary>
    public static class SettingsPanel
    {
        const float RowH = 40f, ControlW = 176f;

        /// <summary>Build the rows at <paramref name="top"/> in <paramref name="parent"/>; returns the y below them.</summary>
        public static float Build(Transform parent, float x, float top, float width)
        {
            float y = top;
            float cx = x + width - ControlW;
            Row(parent, "Master volume", x, y); SliderRow(parent, cx, y, GameSettings.MasterVolume, GameSettings.SetMasterVolume); y += RowH;
            Row(parent, "Music", x, y); SliderRow(parent, cx, y, GameSettings.MusicVolume, GameSettings.SetMusicVolume); y += RowH;
            Row(parent, "Effects", x, y); SliderRow(parent, cx, y, GameSettings.EffectsVolume, GameSettings.SetEffectsVolume); y += RowH;

            Row(parent, "Graphics", x, y);
            Selector(parent, cx, y,
                () => GameSettings.QualityNames.Length > 0 ? GameSettings.QualityNames[Mathf.Clamp(QualityLevel, 0, GameSettings.QualityNames.Length - 1)] : "-",
                d => GameSettings.SetQuality(Mathf.Clamp(QualityLevel + d, 0, GameSettings.QualityNames.Length - 1)));
            y += RowH;
            Row(parent, "Display", x, y);
            Selector(parent, cx, y, () => GameSettings.Fullscreen ? "Fullscreen" : "Windowed", d => GameSettings.SetFullscreen(!GameSettings.Fullscreen));
            y += RowH;
            Row(parent, "Screen shake", x, y);
            Selector(parent, cx, y, () => GameSettings.ScreenShake ? "On" : "Off", d => GameSettings.SetScreenShake(!GameSettings.ScreenShake));
            y += RowH + 6f;

            var note = MenuStyle.Label("Keys Note", parent, "Key bindings can be changed in a later update.", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted);
            MenuStyle.At(note, x, y, width, 24f);
            return y + 30f;
        }

        static int QualityLevel => GameSettings.Quality >= 0 ? GameSettings.Quality : QualitySettings.GetQualityLevel();

        static void Row(Transform parent, string caption, float x, float y)
        {
            var t = MenuStyle.Label(caption, parent, caption, MenuStyle.Body, 20, MenuStyle.TextBody);
            t.fontStyle = FontStyle.Bold;
            MenuStyle.At(t, x, y, 170f, RowH);
        }

        static void SliderRow(Transform parent, float x, float y, float value, Action<float> set)
        {
            var root = UIFactory.Rect("Slider", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.TopLeft(root, x, y + RowH / 2f - 10f, ControlW - 46f, 20f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            var track = UIFactory.Image("Track", root, new Color(1f, 1f, 1f, 0.14f));
            var tr = track.rectTransform; tr.anchorMin = new Vector2(0f, 0.5f); tr.anchorMax = new Vector2(1f, 0.5f);
            tr.sizeDelta = new Vector2(0f, 2f); tr.anchoredPosition = Vector2.zero;

            var fillArea = UIFactory.Rect("Fill Area", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 2f); fillArea.anchoredPosition = Vector2.zero;
            var fill = UIFactory.Image("Fill", fillArea, MenuStyle.GoldLine);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = UIFactory.Rect("Handle Area", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UIFactory.Fill(handleArea);
            var handle = UIFactory.Image("Handle", handleArea, MenuStyle.Gold, true);
            handle.rectTransform.sizeDelta = new Vector2(10f, 10f);
            handle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var pct = MenuStyle.Label("Value", parent, "", MenuStyle.Display, 13, MenuStyle.TextSoft, TextAnchor.MiddleRight);
            MenuStyle.At(pct, x + ControlW - 44f, y, 44f, RowH);

            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f; s.maxValue = 1f;
            s.value = value;
            pct.text = Mathf.RoundToInt(value * 100f) + "%";
            s.onValueChanged.AddListener(v => { set(v); pct.text = Mathf.RoundToInt(v * 100f) + "%"; });
        }

        static void Selector(Transform parent, float x, float y, Func<string> value, Action<int> change)
        {
            var text = MenuStyle.Label("Value", parent, value(), MenuStyle.Display, 14, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            MenuStyle.At(text, x + 26f, y, ControlW - 52f, RowH);
            Arrow(parent, "<", x, y, () => { change(-1); text.text = value(); });
            Arrow(parent, ">", x + ControlW - 26f, y, () => { change(1); text.text = value(); });
        }

        static void Arrow(Transform parent, string glyph, float x, float y, Action click)
        {
            var hit = UIFactory.Image("Arrow " + glyph, parent, new Color(0f, 0f, 0f, 0f), true);
            MenuStyle.At(hit, x, y + 7f, 26f, RowH - 14f);
            var t = MenuStyle.Label("Glyph", hit.transform, glyph, MenuStyle.Display, 18, MenuStyle.TextIdle, TextAnchor.MiddleCenter);
            UIFactory.Fill(t.rectTransform);
            var b = hit.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.3f, 1.1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.colorMultiplier = 1.4f;
            b.colors = colors;
            b.onClick.AddListener(() => click());
        }
    }
}
