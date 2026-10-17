using System;
using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>One menu entry in the Gilded Dusk style. Hover selects, left click (or Enter) activates.</summary>
    public class MenuItemView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        Text label;
        GameObject marker;
        Action onClick;
        bool selected, interactable = true;

        public event Action<MenuItemView> Hovered;

        public void Init(Text text, GameObject markerObject, string caption, Action click)
        {
            label = text;
            marker = markerObject;
            onClick = click;
            SetText(caption);
        }

        public void SetText(string caption) => label.text = MenuStyle.Spaced(caption.ToUpperInvariant());
        /// <summary>Dialogue answers: sentence case, no letter spacing, body font.</summary>
        public void SetPlainText(string caption) => label.text = caption;
        public Text Label => label;
        public void SetAction(Action click) => onClick = click;

        public bool Interactable
        {
            get => interactable;
            set { interactable = value; Refresh(); }
        }

        public bool Selected
        {
            get => selected;
            set { selected = value; Refresh(); }
        }

        void Refresh()
        {
            if (label == null) return;
            label.color = !interactable ? MenuStyle.TextDisabled : selected ? MenuStyle.TextBright : MenuStyle.TextIdle;
            if (marker != null) marker.SetActive(selected && interactable);
        }

        public void OnPointerEnter(PointerEventData e) => Hovered?.Invoke(this);

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Activate();
        }

        public void Activate()
        {
            if (interactable && gameObject.activeInHierarchy) { Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.6f); onClick?.Invoke(); }
        }
    }

    /// <summary>A vertical list of menu items with keyboard navigation (arrows / W S, Enter / Space).</summary>
    public class MenuGroup
    {
        readonly List<MenuItemView> items = new List<MenuItemView>();
        int index = -1;

        public MenuItemView Current => index >= 0 && index < items.Count ? items[index] : null;

        public MenuItemView Add(MenuItemView v)
        {
            items.Add(v);
            v.Hovered += OnHovered;
            v.Selected = false;
            return v;
        }

        void OnHovered(MenuItemView v)
        {
            int i = items.IndexOf(v);
            if (i >= 0 && Usable(v)) Select(i);
        }

        static bool Usable(MenuItemView v) => v != null && v.Interactable && v.gameObject.activeInHierarchy;

        public void Select(int i)
        {
            if (i != index && i >= 0 && index >= 0) Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.5f);
            for (int k = 0; k < items.Count; k++) items[k].Selected = k == i;
            index = i;
        }

        public void SelectFirst()
        {
            for (int i = 0; i < items.Count; i++) if (Usable(items[i])) { Select(i); return; }
            Select(-1);
        }

        void Move(int dir)
        {
            if (items.Count == 0) return;
            int start = index < 0 ? (dir > 0 ? -1 : 0) : index;
            for (int step = 1; step <= items.Count; step++)
            {
                int i = ((start + dir * step) % items.Count + items.Count) % items.Count;
                if (Usable(items[i])) { Select(i); return; }
            }
        }

        /// <summary>Call every frame while the group is the active one.</summary>
        public void Tick()
        {
            if (TextFieldFocused()) return;
            if (GameInput.MenuUpPressed) Move(-1);
            else if (GameInput.MenuDownPressed) Move(1);
            else if (GameInput.MenuConfirmPressed && Current != null) Current.Activate();
        }

        public static bool TextFieldFocused()
        {
            var es = EventSystem.current;
            var go = es != null ? es.currentSelectedGameObject : null;
            return go != null && go.TryGetComponent(out InputField f) && f.isFocused;
        }
    }
}
