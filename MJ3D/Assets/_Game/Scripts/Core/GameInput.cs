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

        /// <summary>True while the pause menu (or a cutscene) owns input: gameplay keys and clicks read as not pressed.</summary>
        public static bool GameplayBlocked { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => GameplayBlocked = false;

        public static Vector2 MousePosition => M != null ? M.position.ReadValue() : Vector2.zero;

        /// <summary>Right mouse: walk / attack.</summary>
        public static bool MoveHeld => M != null && M.rightButton.isPressed && !PointerOverUI && !GameplayBlocked;
        public static bool MovePressed => M != null && M.rightButton.wasPressedThisFrame && !PointerOverUI && !GameplayBlocked;

        /// <summary>Left mouse: select / interact / UI.</summary>
        public static bool SelectPressed => M != null && M.leftButton.wasPressedThisFrame && !PointerOverUI && !GameplayBlocked;

        public static float Zoom => M != null && !GameplayBlocked ? M.scroll.ReadValue().y : 0f;

        // Camera rotation (Z / X)
        public static bool RotateLeftPressed => K != null && !GameplayBlocked && K.zKey.wasPressedThisFrame;
        public static bool RotateRightPressed => K != null && !GameplayBlocked && K.xKey.wasPressedThisFrame;

        // Skills Q W E R
        public static bool SkillPressed(int slot)
        {
            if (K == null || GameplayBlocked) return false;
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
        public static bool InventoryPressed => K != null && !GameplayBlocked && K.aKey.wasPressedThisFrame;
        public static bool CharacterPressed => K != null && !GameplayBlocked && K.cKey.wasPressedThisFrame;
        public static bool SpellbookPressed => K != null && !GameplayBlocked && K.kKey.wasPressedThisFrame;
        public static bool QuestsPressed => K != null && !GameplayBlocked && K.jKey.wasPressedThisFrame;
        public static bool MapPressed => K != null && !GameplayBlocked && K.tabKey.wasPressedThisFrame;
        // Menus (title screen, pause menu): not blocked by GameplayBlocked.
        public static bool MenuUpPressed => K != null && (K.upArrowKey.wasPressedThisFrame || K.wKey.wasPressedThisFrame);
        public static bool MenuDownPressed => K != null && (K.downArrowKey.wasPressedThisFrame || K.sKey.wasPressedThisFrame);
        public static bool MenuConfirmPressed => K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame || K.spaceKey.wasPressedThisFrame);

        /// <summary>Digit keys 1..9 (dialogue answers).</summary>
        public static bool NumberPressed(int n)
        {
            if (K == null || n < 1 || n > 9) return false;
            return K[(UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + n - 1)].wasPressedThisFrame;
        }

        public static bool PausePressed => K != null && K.escapeKey.wasPressedThisFrame;

        static bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>Ray from the camera through the mouse cursor.</summary>
        public static Ray MouseRay(Camera cam) => cam.ScreenPointToRay(MousePosition);
    }
}
