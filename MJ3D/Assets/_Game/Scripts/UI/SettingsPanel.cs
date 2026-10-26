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
            Row(parent, "Window", x, y);
            Selector(parent, cx, y, () => WindowNames[(int)GameSettings.WindowMode],
                d => GameSettings.SetWindowMode((GameSettings.Window)(((int)GameSettings.WindowMode + d + WindowNames.Length) % WindowNames.Length)));
            y += RowH;
            Row(parent, "Resolution", x, y);
            Selector(parent, cx, y, () => { var r = GameSettings.CurrentResolution; return r.x + " x " + r.y; }, StepResolution);
            y += RowH;
            Row(parent, "VSync", x, y);
            Selector(parent, cx, y, () => GameSettings.VSync ? "On" : "Off", d => GameSettings.SetVSync(!GameSettings.VSync));
            y += RowH;
            Row(parent, "Frame limit", x, y);
            Selector(parent, cx, y, () => GameSettings.VSync ? "VSync" : GameSettings.FrameLimit > 0 ? GameSettings.FrameLimit + " fps" : "None", StepFrameLimit);
            y += RowH;
            Row(parent, "Screen shake", x, y);
            Selector(parent, cx, y, () => GameSettings.ScreenShake ? "On" : "Off", d => GameSettings.SetScreenShake(!GameSettings.ScreenShake));
            y += RowH + 6f;

            var head = MenuStyle.Label("Keys Head", parent, MenuStyle.Spaced("CONTROLS"), MenuStyle.Display, 14, MenuStyle.TextSoft);
            MenuStyle.At(head, x, y, width, 22f);
            y += 26f;
            const float KeyRowH = 30f;
            float colW = width / 2f;
            int n = KeyBindings.Count;
            int rows = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                int col = i / rows, row = i % rows;
                float kx = x + col * colW, ky = y + row * KeyRowH;
                var a = (GameAction)i;
                var cap = MenuStyle.Label("Key " + a, parent, KeyBindings.Caption(a), MenuStyle.Body, 16, MenuStyle.TextBody);
                cap.horizontalOverflow = HorizontalWrapMode.Overflow;
                cap.resizeTextForBestFit = true; cap.resizeTextMinSize = 11; cap.resizeTextMaxSize = 16;
                MenuStyle.At(cap, kx, ky, colW - 66f, KeyRowH);
                cap.horizontalOverflow = HorizontalWrapMode.Wrap;
                KeyChip(parent, a, kx + colW - 62f, ky + 3f);
            }
            y += rows * KeyRowH + 4f;
            var reset = MenuStyle.Label("Keys Reset", parent, "Reset keys to defaults", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted);
            MenuStyle.At(reset, x, y, 220f, 24f);
            var hit = reset.gameObject.AddComponent<Button>();
            hit.targetGraphic = reset; reset.raycastTarget = true;
            hit.onClick.AddListener(KeyBindings.ResetDefaults);
            var hint = MenuStyle.Label("Keys Hint", parent, "Click a key, then press the new one. Esc cancels.", MenuStyle.BodyItalic, 15, MenuStyle.TextMuted);
            MenuStyle.At(hint, x, y + 24f, width, 22f);
            return y + 54f;
        }

        static void KeyChip(Transform parent, GameAction a, float x, float y)
        {
            var border = UIFactory.Image("Chip " + a, parent, new Color(MenuStyle.Gold.r, MenuStyle.Gold.g, MenuStyle.Gold.b, 0.6f), true);
            MenuStyle.At(border, x, y, 56f, 24f);
            var box = UIFactory.Image("Key", border.transform, new Color(0.027f, 0.031f, 0.055f, 0.92f));
            UIFactory.Fill(box.rectTransform, 1f);
            var t = MenuStyle.Label("Key Label", box.transform, "", MenuStyle.Display, 12, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            UIFactory.Fill(t.rectTransform);
            var rb = border.gameObject.AddComponent<KeyRebindButton>();
            rb.Init(a, t, border);
            var b = border.gameObject.AddComponent<Button>();
            b.targetGraphic = border;
            b.onClick.AddListener(rb.Click);
        }

        static int QualityLevel => GameSettings.Quality >= 0 ? GameSettings.Quality : QualitySettings.GetQualityLevel();
        static readonly string[] WindowNames = { "Borderless", "Fullscreen", "Windowed" };

        static void StepResolution(int d)
        {
            var list = GameSettings.Resolutions();
            var cur = GameSettings.CurrentResolution;
            int i = System.Array.IndexOf(list, cur);
            if (i < 0) i = list.Length - 1;
            var next = list[Mathf.Clamp(i + d, 0, list.Length - 1)];
            GameSettings.SetResolution(next.x, next.y);
        }

        static void StepFrameLimit(int d)
        {
            if (GameSettings.VSync) return;   // the monitor sets the pace while VSync is on
            var limits = GameSettings.FrameLimits;
            int i = Mathf.Max(0, System.Array.IndexOf(limits, GameSettings.FrameLimit));
            GameSettings.SetFrameLimit(limits[(i + d + limits.Length) % limits.Length]);
        }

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
