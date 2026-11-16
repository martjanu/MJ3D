using System;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Skills;
using Ashvale.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Q W E R slots and every known spell (icon, name, numbers). Drag a spell's icon onto a slot to put it
    /// there, drag between slots to swap, drag a slot out to clear it. The list scrolls as more spells are learned.
    /// Used by the Spellbook (K) and the Skills tab of the Character window (C). Spells change only in town.
    /// </summary>
    public class SkillAssignPanel
    {
        const float SlotSize = 64f, RowsTop = 118f, Cell = 88f, Icon = 60f;
        static readonly string[] Keys = { "Q", "W", "E", "R" };
        static readonly GameAction[] SkillActions = { GameAction.Skill1, GameAction.Skill2, GameAction.Skill3, GameAction.Skill4 };

        SkillCaster caster;
        Text note, hint;
        readonly System.Collections.Generic.List<Text> names = new System.Collections.Generic.List<Text>();
        readonly System.Collections.Generic.List<SkillDragIcon> rowIcons = new System.Collections.Generic.List<SkillDragIcon>();
        SkillDragIcon[] slotIcons;
        Text[] slotKeys;
        RectTransform list;
        int listRows = -1;
        string hoverText;

        public void Build(RectTransform content)
        {
            slotIcons = new SkillDragIcon[4];
            slotKeys = new Text[4];
            for (int k = 0; k < 4; k++)
            {
                int key = k;
                var frame = UIFactory.Image("Slot " + Keys[k], content, new Color(0f, 0f, 0f, 0.65f), true);
                UIFactory.TopLeft(frame.rectTransform, 4f + k * (SlotSize + 12f), 4f, SlotSize, SlotSize);
                slotIcons[k] = SkillDragIcon.Create(frame.rectTransform, () => Caster != null ? Caster.GetSlot(key) : null, key);
                slotIcons[k].Dropped += OnDropped;
                slotIcons[k].DroppedOutside += src => Assign(src.Slot, null);
                slotIcons[k].Hover += ShowHover;
                slotKeys[k] = UIFactory.Text("Key", frame.rectTransform, Keys[k], 15, new Color(1f, 0.92f, 0.7f), TextAnchor.UpperLeft);
                UIFactory.Fill(slotKeys[k].rectTransform, 4f);
                slotKeys[k].raycastTarget = false;
                slotKeys[k].GetComponent<RectTransform>().SetAsLastSibling();
            }
            hint = UIFactory.Text("Drag Hint", content, "Drag a spell onto Q W E R.\nDrag between keys to swap, or out to clear.", 14, new Color(0.75f, 0.71f, 0.62f), TextAnchor.MiddleLeft);
            UIFactory.TopLeft(hint.rectTransform, 4f + 4 * (SlotSize + 12f) + 6f, 4f, 230f, SlotSize);

            note = UIFactory.Text("Note", content, "", 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            note.supportRichText = true;
            note.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(note.rectTransform, 2f, 76f, 536f, 38f);

            // the known spells: a scrolling list that fills the rest of the page and grows with every book read
            list = UIScroll.Create(content, 0f, RowsTop, 500f, 300f);
            var viewport = (RectTransform)list.parent;
            viewport.anchorMin = new Vector2(0f, 0f); viewport.anchorMax = new Vector2(1f, 1f); viewport.pivot = new Vector2(0f, 1f);
            viewport.offsetMin = new Vector2(0f, 8f); viewport.offsetMax = new Vector2(-4f, -RowsTop);
        }

        // the known spells as a grid of big icons, the name written under each; the grid scrolls when it grows
        const int columns = 6;

        void EnsureRows(int count)
        {
            while (names.Count < count)
            {
                int row = names.Count;
                float x = (row % columns) * Cell + (Cell - Icon) * 0.5f, y = (row / columns) * (Cell + 18f) + 4f;
                var holder = UIFactory.Image("Spell Icon " + row, list, new Color(0f, 0f, 0f, 0.55f), true);
                UIFactory.TopLeft(holder.rectTransform, x, y, Icon, Icon);
                var icon = SkillDragIcon.Create(holder.rectTransform, () => Caster != null && row < Caster.Learned.Count ? Caster.Learned[row] : null, -1);
                icon.Dropped += OnDropped;
                icon.Hover += ShowHover;
                rowIcons.Add(icon);
                var name = UIFactory.Text("Spell " + row, list, "", 13, new Color(0.95f, 0.9f, 0.8f), TextAnchor.UpperCenter);
                name.supportRichText = true;
                name.raycastTarget = false;
                name.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIFactory.TopLeft(name.rectTransform, x - (Cell - Icon) * 0.5f + 2f, y + Icon + 2f, Cell - 4f, 34f);
                names.Add(name);
            }
            int rows = (count + columns - 1) / columns;
            if (listRows != rows) { listRows = rows; UIScroll.SetHeight(list, rows * (Cell + 18f) + 8f); }
        }

        SkillCaster Caster
        {
            get { if (caster == null && Hero.Current != null) caster = Hero.Current.GetComponent<SkillCaster>(); return caster; }
        }

        /// <summary>Spells change only where it's safe: Ashvale, or Sunwell in Chapter II.</summary>
        static bool InTown => TownManager.Current != null || (Desert.DesertClimate.Current != null && Desert.DesertClimate.Current.InVillage)
                              || InSaltreachSquare || Voyage.VoyageManager.Current != null   // ...and aboard the Kittiwake
                              || Ghost.GhostShipManager.Current != null                      // Chapter IV: the galleon's deck
                              || (City.VellmarkManager.Current != null && City.CityChase.Current == null)   // Chapter V: anywhere in Vellmark, not on the run (2026-10-31)
                              || Pit.PitManager.Current != null                              // Chapter VI: the Pit isn't a dungeon, he sets his spells anywhere in it (2026-11-08, the user)
                              || Mountain.GreyspineManager.SkillsChangeHere                  // Chapter VIII: anywhere in the mountains; on the Snowfields only inside Emberfall (2026-11-16, the user)
                              || (Wildwood.WildwoodManager.Current != null && !Wildwood.WildwoodStory.Ch9)   // Chapter VII: anywhere in the Wildwood, there's no town to go back to (2026-11-10, the user)
                              || (Dungeon.DungeonManager.Current != null && Dungeon.DungeonManager.Current.IsHold && Player.Hero.Current != null && Player.Hero.Current.InSafeZone);   // ...and the hold's safe corners

        /// <summary>Saltreach (Chapter III): spells can be changed anywhere in the town.</summary>
        static bool InSaltreachSquare => Coast.CoastManager.Current != null;

        public void Refresh()
        {
            if (list == null || Caster == null) return;
            bool inTown = InTown;
            var learned = caster.Learned;
            note.text = hoverText != null ? hoverText
                      : learned.Count == 0 ? "You don't know any spells yet. Skill books teach them."
                      : inTown ? "Pick the four spells you take out with you. Hover a spell to read it."
                               : (Coast.CoastManager.Current != null ? "<color=#FF9A80>You can only change your spells in the safety of the town square.</color> Read new skill books from your bag." : Mountain.GreyspineManager.Current != null ? "<color=#FF9A80>On the Snowfields you can only change your spells inside Emberfall.</color> Read new skill books from your bag."
                               : "<color=#FF9A80>You can only change your spells in town.</color> Read new skill books from your bag.");
            for (int k = 0; k < 4; k++)
            {
                slotIcons[k].Refresh();
                slotKeys[k].text = KeyBindings.Label(SkillActions[k]);
            }
            EnsureRows(learned.Count);
            for (int r = 0; r < names.Count; r++)
            {
                bool used = r < learned.Count;
                names[r].gameObject.SetActive(used);
                rowIcons[r].transform.parent.gameObject.SetActive(used);
                if (!used) continue;
                var s = learned[r];
                rowIcons[r].Refresh();
                string on = "";
                for (int k = 0; k < 4; k++) if (caster.GetSlot(k) == s) on += " <color=#E8C98A>[" + KeyBindings.Label(SkillActions[k]) + "]</color>";
                names[r].text = s.displayName + on;
            }
        }

        void ShowHover(SkillDefinition s)
        {
            hoverText = s == null ? null : "<b>" + s.displayName + "</b>  <color=#A8A29A>" + s.element + " · " + s.manaCost.ToString("0") + " mana · " + s.cooldown.ToString("0.#") + " s</color>  <color=#C9BFA8>" + (string.IsNullOrEmpty(s.description) ? "" : s.description) + "</color>";
            // the full card follows the mouse
            if (s != null) ItemTooltip.ShowText(SkillTooltip.Describe(s, Player.Hero.Current)); else ItemTooltip.Hide();
            Refresh();
        }

        void OnDropped(SkillDragIcon src, SkillDragIcon dst)
        {
            if (Caster == null) return;
            if (dst.Slot >= 0)
            {
                if (src.Slot >= 0) { var a = caster.GetSlot(src.Slot); var b = caster.GetSlot(dst.Slot); Assign(dst.Slot, a); Assign(src.Slot, b); }
                else Assign(dst.Slot, src.Skill());
            }
            else if (src.Slot >= 0) Assign(src.Slot, null);   // a key dragged back onto the list: clear it
        }

        void Assign(int key, SkillDefinition s)
        {
            if (Caster == null || key < 0) return;
            if (!InTown) { UIMessageEvent.Warn(Coast.CoastManager.Current != null ? "You can only change your spells in the town square (behind the walls)." : Mountain.GreyspineManager.Current != null ? "On the Snowfields you can only change your spells inside Emberfall." : "You can only change your spells in a town or a safe place."); return; }
            caster.Assign(key, s);
            Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.5f, 1.1f);
            Refresh();
        }
    }

    /// <summary>A spell icon you can drag (from the list or from a Q W E R slot) and drop on another one.</summary>
    public class SkillDragIcon : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Func<SkillDefinition> Skill;
        /// <summary>0..3 for a key slot, -1 for an entry of the spell list.</summary>
        public int Slot = -1;
        public event Action<SkillDragIcon, SkillDragIcon> Dropped;   // (source, this)
        public event Action<SkillDragIcon> DroppedOutside;
        public event Action<SkillDefinition> Hover;

        Image image;
        Text label;
        static SkillDragIcon dragging;
        static RectTransform ghost;
        static bool landed;

        public static SkillDragIcon Create(RectTransform holder, Func<SkillDefinition> skill, int slot)
        {
            var img = UIFactory.Image("Icon", holder, Color.white, true);
            UIFactory.Fill(img.rectTransform, 3f);
            img.preserveAspect = true;
            var d = img.gameObject.AddComponent<SkillDragIcon>();
            d.image = img; d.Skill = skill; d.Slot = slot;
            d.label = UIFactory.Text("Label", img.rectTransform, "", 13, Color.white);
            UIFactory.Fill(d.label.rectTransform);
            d.label.raycastTarget = false;
            return d;
        }

        public void Refresh()
        {
            var s = Skill != null ? Skill() : null;
            var sprite = s != null ? s.Icon : null;
            image.sprite = sprite;
            image.color = s == null ? new Color(1f, 1f, 1f, 0.04f) : sprite != null ? (dragging == this ? new Color(1f, 1f, 1f, 0.3f) : Color.white) : Color.Lerp(s.color, Color.black, 0.35f);
            label.text = s != null && sprite == null ? s.shortLabel : "";
        }

        public void OnBeginDrag(PointerEventData e)
        {
            var s = Skill != null ? Skill() : null;
            if (s == null || e.button != PointerEventData.InputButton.Left) return;
            dragging = this; landed = false;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var g = UIFactory.Image("Spell Ghost", canvas.rootCanvas.transform, Color.white);
            g.sprite = s.Icon; g.preserveAspect = true; g.raycastTarget = false;
            if (g.sprite == null) g.color = s.color;
            ghost = g.rectTransform;
            ghost.anchorMin = ghost.anchorMax = new Vector2(0.5f, 0.5f);
            ghost.sizeDelta = new Vector2(56f, 56f);
            var cg = ghost.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0.9f; cg.blocksRaycasts = false;
            ghost.SetAsLastSibling();
            Refresh();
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
            if (!landed && Slot >= 0) DroppedOutside?.Invoke(this);
            Refresh();
        }

        public void OnDrop(PointerEventData e)
        {
            var src = dragging;
            if (src == null || src == this) return;
            landed = true;
            Dropped?.Invoke(src, this);
        }

        public void OnPointerEnter(PointerEventData e) => Hover?.Invoke(Skill != null ? Skill() : null);
        public void OnPointerExit(PointerEventData e) => Hover?.Invoke(null);
        void OnDisable() { if (dragging == this) { dragging = null; if (ghost != null) Destroy(ghost.gameObject); ghost = null; } }
    }
}
