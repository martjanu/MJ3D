using System;
using Ashvale.Items;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// One square item slot: coloured placeholder icon + short label, stack count, durability strip,
    /// rarity border. Hover shows the tooltip; left click invokes <see cref="Clicked"/>.
    /// </summary>
    public class ItemSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
                                IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IInitializePotentialDragHandler
    {
        /// <summary>The bag can rearrange: hold and drag an item onto another slot (move or swap).</summary>
        public bool Draggable;
        /// <summary>Accepts items dropped on it without being draggable itself (quick slots).</summary>
        public bool DropTarget;
        /// <summary>Inventory index this slot shows (set by the window that owns it).</summary>
        public int Index = -1;
        /// <summary>(dragged slot, slot it was dropped on) — raised on the target.</summary>
        public event Action<ItemSlotView, ItemSlotView> DroppedOn;
        static ItemSlotView dragging;
        static RectTransform ghost;
        Image frame, icon, glyph, durability;
        Text label, count, placeholder;
        ItemInstance item;

        public ItemInstance Item => item;
        public event Action<ItemSlotView> Clicked;
        /// <summary>Right click on the slot (the bag uses it to drop items).</summary>
        public event Action<ItemSlotView> RightClicked;
        /// <summary>Pointer entered the slot (shops show prices for the hovered item).</summary>
        public event Action<ItemSlotView> Hovered;

        public static ItemSlotView Create(string name, Transform parent, float size, string emptyLabel = "")
        {
            var rt = UIFactory.Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(size, size));
            var v = rt.gameObject.AddComponent<ItemSlotView>();
            v.frame = rt.gameObject.AddComponent<Image>();
            v.frame.color = new Color(0.38f, 0.32f, 0.2f, 0.55f);
            v.frame.raycastTarget = true;
            var bg = UIFactory.Image("Back", rt, UIFactory.SlotColor); UIFactory.Fill(bg.rectTransform, 2f);
            v.icon = UIFactory.Image("Icon", rt, Color.clear); UIFactory.Fill(v.icon.rectTransform, 6f);
            v.glyph = UIFactory.Image("Glyph", rt, Color.clear); UIFactory.Fill(v.glyph.rectTransform, Mathf.Max(4f, size * 0.12f));
            v.glyph.preserveAspect = true;
            v.placeholder = UIFactory.Text("Empty", rt, emptyLabel, 12, new Color(1f, 1f, 1f, 0.3f)); UIFactory.Fill(v.placeholder.rectTransform);
            v.label = UIFactory.Text("Label", rt, "", 14, Color.white); UIFactory.Fill(v.label.rectTransform, 4f);
            v.count = UIFactory.Text("Count", rt, "", 14, Color.white, TextAnchor.LowerRight); UIFactory.Fill(v.count.rectTransform, 5f);
            v.durability = UIFactory.Image("Durability", rt, new Color(0.3f, 0.85f, 0.3f));
            var dr = v.durability.rectTransform;
            dr.anchorMin = new Vector2(0f, 0f); dr.anchorMax = new Vector2(1f, 0f); dr.pivot = new Vector2(0f, 0f);
            dr.offsetMin = new Vector2(4f, 3f); dr.offsetMax = new Vector2(-4f, 7f);
            v.Set(null);
            return v;
        }

        /// <summary>Show a bare icon (no item), e.g. gold in the loot window.</summary>
        public void SetIcon(Sprite sprite, Color color)
        {
            Set(null);
            placeholder.enabled = false;
            if (sprite == null) return;
            icon.color = new Color(color.r * 0.28f, color.g * 0.28f, color.b * 0.28f, 0.9f);
            glyph.sprite = sprite; glyph.color = Color.Lerp(color, Color.white, 0.35f);
        }

        public void Set(ItemInstance it)
        {
            item = it;
            bool has = it != null;
            placeholder.enabled = !has;
            var sprite = has ? it.Definition.Icon : null;
            if (sprite != null)
            {
                // dark tinted tile behind a light glyph in the item's colour
                var c = it.Definition.iconColor;
                icon.color = new Color(c.r * 0.28f, c.g * 0.28f, c.b * 0.28f, 0.9f);
                glyph.sprite = sprite;
                glyph.color = Color.Lerp(c, Color.white, 0.45f);
                label.text = "";
            }
            else
            {
                icon.color = has ? Color.Lerp(it.Definition.iconColor, Color.black, 0.25f) : Color.clear;
                glyph.sprite = null; glyph.color = Color.clear;
                label.text = has ? it.Definition.shortLabel : "";
            }
            count.text = has && it.Count > 1 ? it.Count.ToString() : "";
            frame.color = has && it.Rarity != Rarity.Common ? RarityInfo.Color(it.Rarity) : new Color(0.38f, 0.32f, 0.2f, 0.55f);
            bool showDur = has && it.Definition.Breakable && it.Durability01 < 0.999f;
            durability.enabled = showDur;
            if (showDur)
            {
                float d = it.Durability01;
                durability.rectTransform.anchorMax = new Vector2(Mathf.Max(0.02f, d), 0f);
                durability.color = d > 0.5f ? new Color(0.3f, 0.85f, 0.3f) : d > 0.2f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.95f, 0.25f, 0.2f);
            }
            if (hovered) ItemTooltip.Show(item);
        }

        bool hovered;
        Text keyLabel;

        /// <summary>A quick slot: the linked item kind with how many are left (dimmed at none), or empty.</summary>
        public void ShowStock(ItemDefinition d, int have)
        {
            if (d == null) { Set(null); return; }
            Set(new ItemInstance(d, Mathf.Max(1, have)));
            count.text = have.ToString();
            count.color = have > 0 ? Color.white : new Color(1f, 0.45f, 0.4f);
            if (have <= 0) { glyph.color *= new Color(1f, 1f, 1f, 0.35f); icon.color *= new Color(1f, 1f, 1f, 0.5f); label.color = new Color(1f, 1f, 1f, 0.4f); }
            else label.color = Color.white;
        }

        /// <summary>A small key hint in the top-left corner ("1", "2").</summary>
        public void SetKey(string key)
        {
            if (keyLabel == null)
            {
                keyLabel = UIFactory.Text("Key", transform, "", 13, new Color(1f, 0.92f, 0.7f, 0.95f), TextAnchor.UpperLeft);
                UIFactory.Fill(keyLabel.rectTransform, 4f);
                keyLabel.raycastTarget = false;
                keyLabel.fontStyle = FontStyle.Bold;
            }
            keyLabel.text = key;
            keyLabel.transform.SetAsLastSibling();
        }

        public void OnPointerEnter(PointerEventData e) { hovered = true; if (item != null) ItemTooltip.Show(item); Hovered?.Invoke(this); }
        public void OnPointerExit(PointerEventData e) { hovered = false; ItemTooltip.Hide(); }
        void OnDisable() { if (hovered) { hovered = false; ItemTooltip.Hide(); } }

        // ---------------- drag & drop ----------------

        /// <summary>
        /// Slots that can't be dragged (worn gear) never start a drag: a click that moves the mouse a few pixels
        /// would otherwise turn into a drag and the click (unequip) would be lost.
        /// </summary>
        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (!Draggable || item == null) e.pointerDrag = null;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!Draggable || item == null || e.button != PointerEventData.InputButton.Left) return;
            dragging = this;
            ItemTooltip.Hide();
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            var size = ((RectTransform)transform).rect.size;
            var img = UIFactory.Image("Drag Ghost", canvas.transform, icon.color);
            img.raycastTarget = false;
            ghost = img.rectTransform;
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.sizeDelta = size * 0.9f;
            var g = UIFactory.Image("Glyph", ghost, glyph.color);
            g.sprite = glyph.sprite; g.preserveAspect = true; g.raycastTarget = false;
            UIFactory.Fill(g.rectTransform, 6f);
            var cg = ghost.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.85f; cg.blocksRaycasts = false;
            ghost.SetAsLastSibling();
            glyph.color = new Color(glyph.color.r, glyph.color.g, glyph.color.b, 0.3f);
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (dragging != this || ghost == null) return;
            var parent = (RectTransform)ghost.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, e.position, e.pressEventCamera, out var local))
                ghost.anchoredPosition = local;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (dragging != this) return;
            dragging = null;
            if (ghost != null) { Destroy(ghost.gameObject); ghost = null; }
            Set(item);   // restore the faded glyph
            // dropped back onto itself: that was a slightly shaky click, not a move
            var over = e.pointerCurrentRaycast.gameObject;
            if (over != null && over.transform.IsChildOf(transform) && e.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
        }

        public void OnDrop(PointerEventData e)
        {
            var src = dragging;
            if (src == null || src == this || !(Draggable || DropTarget)) return;
            DroppedOn?.Invoke(src, this);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
            else if (e.button == PointerEventData.InputButton.Right) RightClicked?.Invoke(this);
        }
    }
}
