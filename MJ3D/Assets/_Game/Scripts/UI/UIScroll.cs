using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// A clipped, mouse-wheel scrollable area in the Gilded Dusk style (thin gold scrollbar on the right).
    /// Build children into the returned content with top-left coordinates, then call <see cref="SetHeight"/>.
    /// </summary>
    public static class UIScroll
    {
        public const float BarW = 6f;

        public static RectTransform Create(Transform parent, float x, float y, float w, float h)
        {
            var viewport = UIFactory.Rect("Scroll View", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIFactory.TopLeft(viewport, x, y, w, h);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0f);
            catcher.raycastTarget = true;   // wheel works over the gaps between rows too

            var content = UIFactory.Rect("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0f, 1f);
            content.offsetMin = new Vector2(0f, -h); content.offsetMax = new Vector2(-(BarW + 8f), 0f);

            var track = UIFactory.Image("Scrollbar", viewport, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.18f), true);
            var trt = track.rectTransform;
            trt.anchorMin = new Vector2(1f, 0f); trt.anchorMax = new Vector2(1f, 1f); trt.pivot = new Vector2(1f, 0.5f);
            trt.sizeDelta = new Vector2(BarW, 0f); trt.anchoredPosition = Vector2.zero;
            var area = UIFactory.Rect("Sliding Area", trt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            area.offsetMin = Vector2.zero; area.offsetMax = Vector2.zero;
            var handle = UIFactory.Image("Handle", area, new Color(MenuStyle.Gold.r, MenuStyle.Gold.g, MenuStyle.Gold.b, 0.75f), true);
            handle.rectTransform.offsetMin = Vector2.zero; handle.rectTransform.offsetMax = Vector2.zero;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;

            var sr = viewport.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport; sr.content = content;
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.inertia = false;
            sr.scrollSensitivity = 40f;
            sr.verticalScrollbar = bar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        /// <summary>Set the scrolled height (the y below the last row) and jump back to the top.</summary>
        public static void SetHeight(RectTransform content, float height)
        {
            var size = content.sizeDelta; size.y = height; content.sizeDelta = size;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
            var sr = content.GetComponentInParent<ScrollRect>();
            if (sr != null) sr.verticalNormalizedPosition = 1f;
        }
    }
}
