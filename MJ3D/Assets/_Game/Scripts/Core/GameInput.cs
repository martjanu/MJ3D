using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Ashvale.Core
{
    /// <summary>
    /// One place for all player input, so key bindings can be changed (and later rebound in settings)
    /// without touching gameplay code.
    /// </summary>
    public static class GameInput
    {
        static Mouse M => Mouse.current;
        static Keyboard K => Keyboard.current;

        public static Vector2 MousePosition => M != null ? M.position.ReadValue() : Vector2.zero;

        /// <summary>Right mouse: walk / attack.</summary>
        public static bool MoveHeld => M != null && M.rightButton.isPressed && !PointerOverUI;
        public static bool MovePressed => M != null && M.rightButton.wasPressedThisFrame && !PointerOverUI;

        /// <summary>Left mouse: select / interact / UI.</summary>
        public static bool SelectPressed => M != null && M.leftButton.wasPressedThisFrame && !PointerOverUI;

        public static float Zoom => M != null ? M.scroll.ReadValue().y : 0f;

        // Camera rotation (Z / X)
        public static bool RotateLeftPressed => K != null && K.zKey.wasPressedThisFrame;
        public static bool RotateRightPressed => K != null && K.xKey.wasPressedThisFrame;

        // Skills Q W E R
        public static bool SkillPressed(int slot)
        {
            if (K == null) return false;
            switch (slot)
            {
                case 0: return K.qKey.wasPressedThisFrame;
                case 1: return K.wKey.wasPressedThisFrame;
                case 2: return K.eKey.wasPressedThisFrame;
                case 3: return K.rKey.wasPressedThisFrame;
                default: return false;
            }
        }

        // Screens
        public static bool InventoryPressed => K != null && K.aKey.wasPressedThisFrame;
        public static bool CharacterPressed => K != null && K.cKey.wasPressedThisFrame;
        public static bool SpellbookPressed => K != null && K.kKey.wasPressedThisFrame;
        public static bool QuestsPressed => K != null && K.jKey.wasPressedThisFrame;
        public static bool MapPressed => K != null && K.tabKey.wasPressedThisFrame;
        public static bool PausePressed => K != null && K.escapeKey.wasPressedThisFrame;

        static bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>Ray from the camera through the mouse cursor.</summary>
        public static Ray MouseRay(Camera cam) => cam.ScreenPointToRay(MousePosition);
    }
}
