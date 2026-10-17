using Ashvale.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>A key chip in the settings: click it, press the new key (Esc cancels).</summary>
    public class KeyRebindButton : MonoBehaviour
    {
        public static bool Listening { get; private set; }

        GameAction action;
        Text label;
        Image border;
        bool mine;

        public void Init(GameAction a, Text labelText, Image borderImage)
        {
            action = a; label = labelText; border = borderImage;
            Refresh();
            KeyBindings.Changed += Refresh;
        }

        void OnDestroy() => KeyBindings.Changed -= Refresh;

        public void Click()
        {
            if (Listening) return;
            Listening = true; mine = true;
            label.text = "...";
            border.color = MenuStyle.Gold;
        }

        void Update()
        {
            if (!mine) return;
            var key = KeyBindings.ListenThisFrame();
            if (key == Key.None) return;
            mine = false; Listening = false;
            if (key != Key.Escape) KeyBindings.Set(action, key);
            Refresh();
        }

        void Refresh()
        {
            if (label == null) return;
            label.text = KeyBindings.Label(action);
            border.color = new Color(MenuStyle.Gold.r, MenuStyle.Gold.g, MenuStyle.Gold.b, 0.6f);
        }
    }
}
