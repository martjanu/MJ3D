using Ashvale.Items;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Ashvale.UI
{
    /// <summary>
    /// A tooltip for anything in a window that is not an item slot (a button that stands for a spellbook, a weapon, a
    /// whole kit): under the mouse it shows an item's own card, or any text it is given, in the game's tooltip
    /// (<see cref="ItemTooltip"/>); gone when the mouse leaves or the thing is hidden.
    /// </summary>
    public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>The item whose card is shown (when no text is given).</summary>
        public ItemInstance item;
        /// <summary>The text shown (rich text; asked for each time, so it is as the hero stands now).</summary>
        public System.Func<string> text;

        bool over;

        public void OnPointerEnter(PointerEventData e)
        {
            over = true;
            string t = text != null ? text() : null;
            if (!string.IsNullOrEmpty(t)) ItemTooltip.ShowText(t);
            else if (item != null) ItemTooltip.Show(item);
        }

        public void OnPointerExit(PointerEventData e) { over = false; ItemTooltip.Hide(); }

        void OnDisable() { if (over) { over = false; ItemTooltip.Hide(); } }
    }
}
