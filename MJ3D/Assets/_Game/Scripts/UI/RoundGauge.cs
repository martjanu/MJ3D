using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// A round survival gauge (Don't Starve style): dark disc, a coloured ring that empties clockwise, a gold
    /// rim, the need's glyph in the middle (Resources/HudIcons/hud_*) and the percentage written underneath.
    /// </summary>
    public class RoundGauge
    {
        public const float Size = 72f;
        readonly RectTransform root;
        readonly Image fill, icon;
        readonly Text label;
        static Sprite disc, ring;

        public Image FillImage => fill;

        public RoundGauge(string name, Transform parent, Vector2 bottomLeft, Color color, string iconName)
        {
            if (disc == null) { disc = Circle(128, 0f); ring = Circle(128, 0.78f); }
            root = UIFactory.Rect(name, parent, Vector2.zero, Vector2.zero, bottomLeft, new Vector2(Size, Size + 22f));
            var face = Part("Face", disc, new Color(0.06f, 0.05f, 0.07f, 0.92f), 0f);
            fill = Part("Fill", ring, color, 3f);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true;
            var rim = Part("Rim", Circle(128, 0.93f), new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.9f), 0f);
            icon = Part("Icon", null, Color.white, 13f);
            SetIcon(iconName);
            label = UIFactory.Text("Percent", root, "", 17, new Color(1f, 0.95f, 0.82f), TextAnchor.LowerCenter);
            label.fontStyle = FontStyle.Bold;
            var lr = label.rectTransform; lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 0f); lr.pivot = new Vector2(0.5f, 0f);
            lr.anchoredPosition = new Vector2(0f, -2f); lr.sizeDelta = new Vector2(30f, 22f);
        }

        Image Part(string n, Sprite s, Color c, float inset)
        {
            var img = UIFactory.Image(n, root, c);
            img.sprite = s;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f); rt.anchorMax = new Vector2(1f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 22f + inset); rt.sizeDelta = new Vector2(-inset * 2f, Size - inset * 2f);
            return img;
        }

        public void SetIcon(string iconName)
        {
            var sp = Resources.Load<Sprite>("HudIcons/" + iconName);
            if (sp == null) { var tex = Resources.Load<Texture2D>("HudIcons/" + iconName); if (tex != null) sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)); }
            icon.sprite = sp; icon.preserveAspect = true; icon.enabled = sp != null;
        }

        /// <summary>value 0..1 fills the ring; text is what is written under it.</summary>
        public void Set(float value01, string text) { fill.fillAmount = Mathf.Clamp01(value01); label.text = text; }
        public void SetVisible(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        public void MoveTo(Vector2 bottomLeft) => root.anchoredPosition = bottomLeft;

        /// <summary>A white disc (inner = 0) or ring (inner = hole radius share), anti-aliased.</summary>
        static Sprite Circle(int n, float inner)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                    float a = Mathf.Clamp01((1f - d) * r);
                    if (inner > 0f) a *= Mathf.Clamp01((d - inner) * r);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
