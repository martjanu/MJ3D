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
    public class ItemSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        Image frame, icon, durability;
        Text label, count, placeholder;
        ItemInstance item;

        public ItemInstance Item => item;
        public event Action<ItemSlotView> Clicked;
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

        public void Set(ItemInstance it)
        {
            item = it;
            bool has = it != null;
            placeholder.enabled = !has;
            icon.color = has ? Color.Lerp(it.Definition.iconColor, Color.black, 0.25f) : Color.clear;
            label.text = has ? it.Definition.shortLabel : "";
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

        public void OnPointerEnter(PointerEventData e) { hovered = true; if (item != null) ItemTooltip.Show(item); Hovered?.Invoke(this); }
        public void OnPointerExit(PointerEventData e) { hovered = false; ItemTooltip.Hide(); }
        void OnDisable() { if (hovered) { hovered = false; ItemTooltip.Hide(); } }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Clicked?.Invoke(this);
        }
    }
}
