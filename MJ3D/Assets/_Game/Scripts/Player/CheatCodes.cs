using Ashvale.Core;
using Ashvale.Survival;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ashvale.Player
{
    /// <summary>
    /// Debug cheats (self-spawning). Ctrl+Shift+F (or F10) toggles the explorer cheat: the hunger bar stays full and the hero's light is 7x stronger underground and the hero moves 3x faster (but never during a cutscene: those always play at normal speed).
    /// The choice is remembered between sessions (PlayerPrefs).
    /// </summary>
    public class CheatCodes : MonoBehaviour
    {
        const string NoHungerKey = "ashvale.cheat.nohunger";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Spawn()
        {
            var go = new GameObject("Cheat Codes");
            DontDestroyOnLoad(go);
            go.AddComponent<CheatCodes>();
            SurvivalNeeds.CheatNoHunger = PlayerPrefs.GetInt(NoHungerKey, 0) == 1;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
            bool shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
            if ((ctrl && shift && kb.fKey.wasPressedThisFrame) || kb.f10Key.wasPressedThisFrame)
            {
                SurvivalNeeds.CheatNoHunger = !SurvivalNeeds.CheatNoHunger;
                PlayerPrefs.SetInt(NoHungerKey, SurvivalNeeds.CheatNoHunger ? 1 : 0);
                PlayerPrefs.Save();
                UIMessageEvent.Show(SurvivalNeeds.CheatNoHunger ? "Cheat ON: never hungry, 7x light underground, 3x speed" : "Cheat OFF", new Color(0.6f, 1f, 0.6f));
            }
        }
    }
}
