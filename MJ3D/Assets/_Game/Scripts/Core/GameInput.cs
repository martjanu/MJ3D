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
        public static bool RotateLeftPressed => !GameplayBlocked && KeyBindings.Pressed(GameAction.RotateLeft);
        public static bool RotateRightPressed => !GameplayBlocked && KeyBindings.Pressed(GameAction.RotateRight);

        // Skills Q W E R
        public static bool SkillPressed(int slot)
        {
            if (K == null || GameplayBlocked || slot < 0 || slot > 3) return false;
            return KeyBindings.Pressed((GameAction)((int)GameAction.Skill1 + slot));
        }

        /// <summary>Run (held, Left Shift by default): faster, burning stamina.</summary>
        /// <summary>Shift held (either one): a click on a stack moves the whole stack instead of one.</summary>
        public static bool ShiftHeld => K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed);
        public static bool RunHeld => K != null && !GameplayBlocked && !UI.KeyRebindButton.Listening && KeyBindings.Held(GameAction.Run);

        /// <summary>Chapter XI's wardens' fight: keys 1–4 and Tab switch between the four (the user, 2026-10-30), so they
        /// don't use the quick slots or open the map while it lasts (the slots can still be clicked).</summary>
        public static bool PartySwitching { get; set; }

        /// <summary>Quick slot 1 / 2 (keys 1 and 2): use a potion or food from the bags.</summary>
        public static bool QuickUsePressed(int q)
        {
            if (K == null || PartySwitching || GameplayBlocked || q < 0 || q > 1 || UI.KeyRebindButton.Listening || UI.DialogueWindow.IsOpen) return false;
            return KeyBindings.Pressed(q == 0 ? GameAction.QuickSlot1 : GameAction.QuickSlot2);
        }

        // Screens
        public static bool InventoryPressed => !GameplayBlocked && !UI.KeyRebindButton.Listening && KeyBindings.Pressed(GameAction.Inventory);
        public static bool CharacterPressed => !GameplayBlocked && !UI.KeyRebindButton.Listening && KeyBindings.Pressed(GameAction.Character);
        public static bool SpellbookPressed => !GameplayBlocked && !UI.KeyRebindButton.Listening && KeyBindings.Pressed(GameAction.Spellbook);
        public static bool QuestsPressed => !GameplayBlocked && !UI.KeyRebindButton.Listening && KeyBindings.Pressed(GameAction.Quests);
        public static bool PlaceLightPressed => !GameplayBlocked && KeyBindings.Pressed(GameAction.PlaceLight);
        /// <summary>Use the Blue Flame Rune (works during the boss's slow motion even though gameplay input is otherwise free).</summary>
        public static bool UseRunePressed => !UI.KeyRebindButton.Listening && KeyBindings.Pressed(GameAction.UseRune);
        public static bool MapPressed => !GameplayBlocked && !PartySwitching && !UI.KeyRebindButton.Listening && KeyBindings.Pressed(GameAction.Map);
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

        public static bool PausePressed => K != null && !UI.KeyRebindButton.Listening && K.escapeKey.wasPressedThisFrame;

        static bool PointerOverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>Ray from the camera through the mouse cursor.</summary>
        public static Ray MouseRay(Camera cam) => cam.ScreenPointToRay(MousePosition);
    }
}
