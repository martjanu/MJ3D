using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>Helpers to build uGUI in code. Shared primitives carry the Gilded Dusk style (see MenuStyle).</summary>
    public static class UIFactory
    {
        static Font font;
        /// <summary>Default text font: the Gilded Dusk body serif, falling back to the built-in font.</summary>
        public static Font Font => MenuStyle.Body != null ? MenuStyle.Body : (font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")));

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Stretch to fill the parent with optional padding.</summary>
        public static RectTransform Fill(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding); rt.offsetMax = new Vector2(-padding, -padding);
            return rt;
        }

        public static Image Image(string name, Transform parent, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100, 100));
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Keep a line inside its box: it wraps, and shrinks (down to <paramref name="minSize"/>) rather than run out
        /// over whatever lies beside or below it (the user, 2026-11-19: "the text doesn't fit in the box, or sticks out").</summary>
        public static Text FitInside(Text t, int minSize = 11)
        {
            if (t == null) return t;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(minSize, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
            return t;
        }

        public static Text Text(string name, Transform parent, string value, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200, 40));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = value;
            t.fontSize = Mathf.RoundToInt(size * 1.1f);   // the serif runs small for its point size
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        public static readonly Color PanelColor = MenuStyle.InkSolid;
        public static readonly Color HeaderColor = new Color(0.06f, 0.065f, 0.1f, 1f);
        public static readonly Color ButtonColor = new Color(0.09f, 0.095f, 0.14f, 1f);
        public static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.5f);

        /// <summary>Clickable button with a centred label.</summary>
        public static Button Button(string name, Transform parent, string label, int fontSize, System.Action onClick)
        {
            var img = Image(name, parent, ButtonColor, true);
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.6f, 1.5f, 1.3f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            b.colors = colors;
            var edge = Image("Edge", img.transform, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.55f));
            Fill(edge.rectTransform);
            var inner = Image("Inner", edge.transform, ButtonColor);
            Fill(inner.rectTransform, 1f);
            var t = Text("Label", img.transform, label, fontSize, MenuStyle.TextBright);
            t.font = MenuStyle.Display != null ? MenuStyle.Display : Font;
            t.fontSize = Mathf.RoundToInt(fontSize * 0.9f);
            Fill(t.rectTransform);
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        /// <summary>
        /// A window: raycast-blocking background (so clicks don't walk the hero), a title bar and an X button.
        /// Returns the content area (below the title bar).
        /// </summary>
        public static RectTransform Window(string name, Transform parent, string title, Vector2 anchor, Vector2 pivot,
                                           Vector2 pos, Vector2 size, System.Action onClose, out RectTransform root, out Text titleText)
        {
            root = Rect(name, parent, anchor, pivot, pos, size);
            var bg = Image("Background", root, PanelColor, true);
            Fill(bg.rectTransform);
            MenuStyle.Frame(root, 0.55f, 6f);

            var header = Rect("Header", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f); header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(0f, -46f); header.offsetMax = Vector2.zero;
            titleText = Text("Title", header, MenuStyle.Spaced(title.ToUpperInvariant()), 18, MenuStyle.Gold);
            titleText.font = MenuStyle.Display != null ? MenuStyle.Display : Font;
            titleText.fontSize = 19;
            titleText.fontStyle = FontStyle.Bold;
            Fill(titleText.rectTransform);
            titleText.rectTransform.offsetMin = new Vector2(0f, -6f);
            var rule = Image("Rule", root, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.6f));
            var rr = rule.rectTransform;
            rr.anchorMin = new Vector2(0f, 1f); rr.anchorMax = new Vector2(1f, 1f); rr.pivot = new Vector2(0.5f, 1f);
            rr.offsetMin = new Vector2(26f, -47f); rr.offsetMax = new Vector2(-26f, -46f);
            var diamond = MenuStyle.Diamond("Rule Diamond", root, 8f, MenuStyle.GoldLine);
            diamond.anchorMin = diamond.anchorMax = new Vector2(0.5f, 1f); diamond.pivot = new Vector2(0.5f, 0.5f);
            diamond.anchoredPosition = new Vector2(0f, -46.5f);

            var close = Button("Close", header, "X", 16, onClose);
            var cr = (RectTransform)close.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0.5f); cr.pivot = new Vector2(1f, 0.5f);
            cr.anchoredPosition = new Vector2(-12f, 0f); cr.sizeDelta = new Vector2(28f, 28f);

            var content = Rect("Content", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            content.anchorMin = Vector2.zero; content.anchorMax = Vector2.one;
            content.offsetMin = new Vector2(14f, 14f); content.offsetMax = new Vector2(-14f, -56f);
            return content;
        }

        /// <summary>Position a rect inside a top-left anchored layout (y grows downward).</summary>
        public static RectTransform TopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }

    /// <summary>A horizontal bar whose fill is driven by anchors (no sprite needed) plus a label.</summary>
    public class UIBar
    {
        public readonly RectTransform Root;
        public readonly Image FillImage;
        readonly RectTransform fill;
        readonly Text label;
        string prefix;
        int lastCurrent = int.MinValue, lastMax = int.MinValue;

        public UIBar(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size,
                     Color fillColor, string prefix, int fontSize = 16)
        {
            this.prefix = prefix;
            Root = UIFactory.Rect(name, parent, anchor, pivot, pos, size);
            var edge = UIFactory.Image("Edge", Root, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.5f));
            UIFactory.Fill(edge.rectTransform);
            var bg = UIFactory.Image("Background", Root, new Color(0.02f, 0.02f, 0.035f, 0.85f));
            UIFactory.Fill(bg.rectTransform, 1f);
            var f = UIFactory.Image("Fill", Root, fillColor);
            fill = UIFactory.Fill(f.rectTransform, 2f);
            FillImage = f;
            fill.pivot = new Vector2(0f, 0.5f);
            label = UIFactory.Text("Label", Root, "", fontSize, Color.white);
            UIFactory.Fill(label.rectTransform);
        }

        /// <summary>Updates fill every call, text only when the rounded numbers change (no garbage per frame).</summary>
        public void Set(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            fill.anchorMax = new Vector2(ratio, 1f);
            int c = Mathf.CeilToInt(current), m = Mathf.RoundToInt(max);
            if (c > m) c = m;   // a fractional max (poison, 2026-11-07) showed 1001 / 1000 when full
            if (c == lastCurrent && m == lastMax) return;
            lastCurrent = c; lastMax = m;
            label.text = string.IsNullOrEmpty(prefix) ? $"{c} / {m}" : $"{prefix}  {c} / {m}";
        }

        public void SetVisible(bool v) { if (Root.gameObject.activeSelf != v) Root.gameObject.SetActive(v); }

        /// <summary>Change the caption (the body-temperature bar reads Heat / Cold / Body).</summary>
        public void SetLabel(string text) { if (prefix == text) return; prefix = text; lastCurrent = int.MinValue; }
    }
}
