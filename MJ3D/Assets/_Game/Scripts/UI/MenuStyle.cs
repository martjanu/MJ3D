using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The "Gilded Dusk" menu look (design option A): ink panels with gold hairlines, Cinzel capitals for
    /// titles and buttons, Cormorant Garamond for body text, diamond ornaments. Used by the title screen,
    /// the pause menu and settings. Canvases from <see cref="CreateCanvas"/> use a 1280x720 reference so the
    /// numbers match the design mockups 1:1.
    /// </summary>
    public static class MenuStyle
    {
        public static readonly Color Gold = new Color(0.91f, 0.79f, 0.54f);
        public static readonly Color GoldLine = new Color(0.79f, 0.64f, 0.36f);
        public static readonly Color Ink = new Color(0.027f, 0.031f, 0.055f, 0.86f);
        public static readonly Color InkSolid = new Color(0.035f, 0.039f, 0.07f, 0.96f);
        public static readonly Color TextBright = new Color(0.965f, 0.875f, 0.663f);
        public static readonly Color TextIdle = new Color(0.714f, 0.667f, 0.561f);
        public static readonly Color TextBody = new Color(0.804f, 0.749f, 0.624f);
        public static readonly Color TextSoft = new Color(0.741f, 0.69f, 0.573f);
        public static readonly Color TextMuted = new Color(0.56f, 0.52f, 0.44f);
        public static readonly Color TextDisabled = new Color(0.4f, 0.37f, 0.32f);
        public static readonly Color Danger = new Color(0.93f, 0.55f, 0.48f);

        static Font display, body, bodyItalic;

        public static Font Display => display != null ? display : (display = Load("Fonts/Cinzel"));
        public static Font Body => body != null ? body : (body = Load("Fonts/CormorantGaramond"));
        public static Font BodyItalic => bodyItalic != null ? bodyItalic : (bodyItalic = Load("Fonts/CormorantGaramond-Italic"));

        static Font Load(string path)
        {
            var f = Resources.Load<Font>(path);
            return f != null ? f : UIFactory.Font;
        }

        /// <summary>Overlay canvas with a 1280x720 reference (matches the mockups).</summary>
        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            var c = UIFactory.CreateCanvas(name, sortingOrder, parent);
            var scaler = c.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;
            return c;
        }

        /// <summary>"CONTINUE" → "C O N T I N U E": letter spacing for the legacy text component.</summary>
        public static string Spaced(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new System.Text.StringBuilder(s.Length * 2);
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(s[i] == ' ' ? "  " : s[i].ToString());
            }
            return sb.ToString();
        }

        public static Text Label(string name, Transform parent, string value, Font font, int size, Color color,
                                 TextAnchor align = TextAnchor.MiddleLeft, bool shadow = false)
        {
            var rt = UIFactory.Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(200f, 30f));
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = value;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.75f);
                s.effectDistance = new Vector2(1f, -1f);
            }
            return t;
        }

        /// <summary>Place a rect in top-left coordinates of its parent (y grows downward), like the mockups.</summary>
        public static RectTransform At(Component c, float x, float y, float w, float h) => UIFactory.TopLeft((RectTransform)c.transform, x, y, w, h);

        public static Image Line(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var img = UIFactory.Image(name, parent, color);
            At(img, x, y, w, h);
            return img;
        }

        /// <summary>A diamond (rotated square). Hollow ones get an inner square in <paramref name="inner"/>.</summary>
        public static RectTransform Diamond(string name, Transform parent, float size, Color color, Color? inner = null)
        {
            float side = size / 1.4142f;
            var outer = UIFactory.Image(name, parent, color);
            var rt = outer.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(side, side);
            rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            if (inner.HasValue)
            {
                var i = UIFactory.Image("Inner", rt, inner.Value);
                UIFactory.Fill(i.rectTransform, 1.2f);
            }
            return rt;
        }

        /// <summary>Centre a diamond at (x, y) top-left coordinates.</summary>
        public static RectTransform DiamondAt(string name, Transform parent, float x, float y, float size, Color color, Color? inner = null)
        {
            var d = Diamond(name, parent, size, color, inner);
            d.anchoredPosition = new Vector2(x, -y);
            return d;
        }

        /// <summary>Line — diamond — line divider.</summary>
        public static void Ornament(Transform parent, float x, float y, float w, Color color)
        {
            float half = w / 2f;
            Line("Ornament L", parent, x, y, half - 12f, 1f, color);
            Line("Ornament R", parent, x + half + 12f, y, half - 12f, 1f, color);
            DiamondAt("Ornament", parent, x + half, y + 0.5f, 10f, color);
        }

        /// <summary>The crest: two nested hollow diamonds with a gold dot.</summary>
        public static void Crest(Transform parent, float x, float y, float size)
        {
            float c = size / 2f;
            DiamondAt("Crest Outer", parent, x + c, y + c, size, GoldLine, InkSolid);
            DiamondAt("Crest Inner", parent, x + c, y + c, size * 0.5f, GoldLine, InkSolid);
            var dot = UIFactory.Image("Crest Dot", parent, Gold);
            At(dot, x + c - 3f, y + c - 3f, 6f, 6f);
        }

        /// <summary>Gold hairline frame (outer line + faint inner line) inside a rect.</summary>
        public static void Frame(RectTransform rt, float alpha = 0.5f, float inset = 7f)
        {
            Edge(rt, "Frame", 0f, new Color(GoldLine.r, GoldLine.g, GoldLine.b, alpha));
            Edge(rt, "Frame Inner", inset, new Color(GoldLine.r, GoldLine.g, GoldLine.b, alpha * 0.45f));
        }

        static void Edge(RectTransform rt, string name, float inset, Color c)
        {
            for (int i = 0; i < 4; i++)
            {
                var img = UIFactory.Image(name + " " + i, rt, c);
                var r = img.rectTransform;
                bool horizontal = i < 2;
                r.anchorMin = horizontal ? new Vector2(0f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 0f);
                r.anchorMax = horizontal ? new Vector2(1f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                if (horizontal)
                {
                    r.offsetMin = new Vector2(inset, 0f); r.offsetMax = new Vector2(-inset, 0f);
                    r.sizeDelta = new Vector2(r.sizeDelta.x, 1f);
                    r.anchoredPosition = new Vector2(0f, i == 0 ? -inset : inset);
                }
                else
                {
                    r.offsetMin = new Vector2(0f, inset); r.offsetMax = new Vector2(0f, -inset);
                    r.sizeDelta = new Vector2(1f, r.sizeDelta.y);
                    r.anchoredPosition = new Vector2(i == 2 ? inset : -inset, 0f);
                }
            }
        }

        /// <summary>A menu entry: diamond marker + spaced Cinzel capitals; highlights when selected.</summary>
        public static MenuItemView MenuItem(Transform parent, string label, float x, float y, float w, Action onClick, int fontSize = 20, float h = 44f)
        {
            var rt = UIFactory.Rect("Item " + label, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(w, h));
            UIFactory.TopLeft(rt, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            var marker = DiamondAt("Marker", rt, 6f, h / 2f, 12f, Gold);
            var text = Label("Label", rt, "", Display, fontSize, TextIdle);
            At(text, 28f, 0f, w - 28f, h);
            var v = rt.gameObject.AddComponent<MenuItemView>();
            v.Init(text, marker.gameObject, label, onClick);
            return v;
        }

        /// <summary>Key hint chip ("ENTER  SELECT"), right-aligned rows are laid out by the caller.</summary>
        public static RectTransform KeyHint(Transform parent, string key, string action)
        {
            var root = UIFactory.Rect("Hint " + key, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(140f, 26f));
            float keyW = 16f + key.Length * 9f;
            var border = UIFactory.Image("Key Border", root, new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            At(border, 0f, 0f, keyW, 26f);
            var box = UIFactory.Image("Key", border.transform, new Color(0.027f, 0.031f, 0.055f, 0.92f));
            UIFactory.Fill(box.rectTransform, 1f);
            var k = Label("Key Label", box.transform, key, Display, 12, TextBright, TextAnchor.MiddleCenter);
            UIFactory.Fill(k.rectTransform);
            var a = Label("Action", root, Spaced(action), Display, 13, new Color(0.886f, 0.839f, 0.733f), TextAnchor.MiddleLeft, true);
            At(a, keyW + 10f, 0f, 120f, 26f);
            root.sizeDelta = new Vector2(keyW + 10f + action.Length * 14f, 26f);
            return root;
        }

        /// <summary>Full-screen darkening toward the edges (centre at <paramref name="center"/> in 0..1).</summary>
        public static RawImage Vignette(Transform parent, Vector2 center, float clearRadius, float maxAlpha)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x / (size - 1f) - center.x, dy = y / (size - 1f) - center.y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 0.75f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(clearRadius, 1f, d)) * maxAlpha;
                    px[y * size + x] = new Color32(5, 6, 11, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            var go = new GameObject("Vignette", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            UIFactory.Fill(img.rectTransform);
            return img;
        }
    }
}
