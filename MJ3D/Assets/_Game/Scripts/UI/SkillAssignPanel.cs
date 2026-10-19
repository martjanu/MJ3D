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
    /// there, drag between slots to swap, drag a slot out to clear it — or use the small Q/W/E/R buttons.
    /// Used by the Spellbook (K) and the Skills tab of the Character window (C). Spells change only in town.
    /// </summary>
    public class SkillAssignPanel
    {
        const int Rows = 8;
        const float SlotSize = 64f, RowsTop = 118f;
        static readonly string[] Keys = { "Q", "W", "E", "R" };
        static readonly GameAction[] SkillActions = { GameAction.Skill1, GameAction.Skill2, GameAction.Skill3, GameAction.Skill4 };

        SkillCaster caster;
        Text note, hint;
        Text[] names;
        SkillDragIcon[] rowIcons;
        SkillDragIcon[] slotIcons;
        Text[] slotKeys;
        Button[,] keyButtons;
        Image[,] keyImages;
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

            names = new Text[Rows];
            rowIcons = new SkillDragIcon[Rows];
            keyButtons = new Button[Rows, 4];
            keyImages = new Image[Rows, 4];
            for (int r = 0; r < Rows; r++)
            {
                int row = r;
                float y = RowsTop + r * 40f;
                var holder = UIFactory.Image("Spell Icon " + r, content, new Color(0f, 0f, 0f, 0.5f), true);
                UIFactory.TopLeft(holder.rectTransform, 4f, y, 34f, 34f);
                rowIcons[r] = SkillDragIcon.Create(holder.rectTransform, () => Caster != null && row < Caster.Learned.Count ? Caster.Learned[row] : null, -1);
                rowIcons[r].Dropped += OnDropped;
                rowIcons[r].Hover += ShowHover;
                names[r] = UIFactory.Text("Spell " + r, content, "", 15, Color.white, TextAnchor.MiddleLeft);
                names[r].supportRichText = true;
                UIFactory.TopLeft(names[r].rectTransform, 46f, y, 290f, 34f);
                for (int k = 0; k < 4; k++)
                {
                    int key = k;
                    var b = UIFactory.Button("Key " + r + k, content, Keys[k], 16, () => AssignRow(row, key));
                    UIFactory.TopLeft((RectTransform)b.transform, 340f + k * 48f, y, 42f, 34f);
                    keyButtons[r, k] = b;
                    keyImages[r, k] = b.GetComponent<Image>();
                }
            }
        }

        SkillCaster Caster
        {
            get { if (caster == null && Hero.Current != null) caster = Hero.Current.GetComponent<SkillCaster>(); return caster; }
        }

        static bool InTown => TownManager.Current != null;

        public void Refresh()
        {
            if (names == null || Caster == null) return;
            bool inTown = InTown;
            var learned = caster.Learned;
            note.text = hoverText != null ? hoverText
                      : learned.Count == 0 ? "You don't know any spells yet. Skill books teach them."
                      : inTown ? "Pick the four spells you take into the dungeon."
                               : "<color=#FF9A80>You can only change your spells in town.</color> Read new skill books from your bag.";
            for (int k = 0; k < 4; k++)
            {
                slotIcons[k].Refresh();
                slotKeys[k].text = KeyBindings.Label(SkillActions[k]);
            }
            for (int r = 0; r < Rows; r++)
            {
                bool used = r < learned.Count;
                names[r].gameObject.SetActive(used);
                rowIcons[r].transform.parent.gameObject.SetActive(used);
                for (int k = 0; k < 4; k++) keyButtons[r, k].gameObject.SetActive(used);
                if (!used) continue;
                var s = learned[r];
                rowIcons[r].Refresh();
                names[r].text = "<b>" + s.displayName + "</b>  <color=#A8A29A>" + s.element + " · " + s.manaCost.ToString("0") + " mana · " + s.cooldown.ToString("0.#") + " s</color>";
                for (int k = 0; k < 4; k++)
                {
                    bool on = caster.GetSlot(k) == s;
                    keyImages[r, k].color = on ? new Color(0.85f, 0.65f, 0.25f) : UIFactory.ButtonColor;
                    keyButtons[r, k].interactable = inTown;
                }
            }
        }

        void ShowHover(SkillDefinition s)
        {
            hoverText = s == null ? null : "<b>" + s.displayName + "</b>  <color=#C9BFA8>" + (string.IsNullOrEmpty(s.description) ? "" : s.description) + "</color>";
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
            if (!InTown) { UIMessageEvent.Warn("You can only change your spells in town."); return; }
            caster.Assign(key, s);
            Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.5f, 1.1f);
            Refresh();
        }

        void AssignRow(int row, int key)
        {
            if (Caster == null || row >= caster.Learned.Count) return;
            var s = caster.Learned[row];
            Assign(key, caster.GetSlot(key) == s ? null : s);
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
