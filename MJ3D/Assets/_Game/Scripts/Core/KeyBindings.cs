using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Ashvale.Core
{
    /// <summary>Rebindable keyboard actions (the mouse, Esc and Enter stay fixed; digits answer in dialogue).</summary>
    public enum GameAction { Inventory, Character, Spellbook, Quests, Map, PlaceLight, RotateLeft, RotateRight, Skill1, Skill2, Skill3, Skill4, UseRune, QuickSlot1, QuickSlot2, Run }

    /// <summary>Key bindings stored in PlayerPrefs ("ashvale.key.&lt;action&gt;"); GameInput reads them.</summary>
    public static class KeyBindings
    {
        static readonly Key[] Defaults =
        {
            Key.A, Key.C, Key.K, Key.J, Key.Tab, Key.L, Key.Z, Key.X, Key.Q, Key.W, Key.E, Key.R, Key.Space, Key.Digit1, Key.Digit2, Key.LeftShift
        };
        static readonly Key[] current = new Key[Defaults.Length];
        static bool loaded;

        public static event Action Changed;

        public static int Count => Defaults.Length;

        public static Key Get(GameAction a) { Load(); return current[(int)a]; }
        public static Key Default(GameAction a) => Defaults[(int)a];

        public static void Set(GameAction a, Key key)
        {
            Load();
            if (key == Key.None || key == Key.Escape || key == Key.Enter || key == Key.NumpadEnter) return;
            // A key can serve one action: the previous owner takes over the old key of this action.
            for (int i = 0; i < current.Length; i++)
                if (i != (int)a && current[i] == key) current[i] = current[(int)a];
            current[(int)a] = key;
            Save();
        }

        public static void ResetDefaults()
        {
            Array.Copy(Defaults, current, Defaults.Length);
            Save();
        }

        public static bool Pressed(GameAction a)
        {
            var k = Keyboard.current;
            if (k == null) return false;
            var key = Get(a);
            return key != Key.None && k[key].wasPressedThisFrame;
        }

        public static bool Held(GameAction a)
        {
            var k = Keyboard.current;
            if (k == null) return false;
            var key = Get(a);
            return key != Key.None && k[key].isPressed;
        }

        public static string Label(GameAction a) => Label(Get(a));

        public static string Label(Key key)
        {
            switch (key)
            {
                case Key.None: return "-";
                case Key.Tab: return "TAB";
                case Key.Space: return "SPACE";
                case Key.LeftShift: return "L SHIFT";
                case Key.RightShift: return "R SHIFT";
                case Key.LeftCtrl: return "L CTRL";
                case Key.RightCtrl: return "R CTRL";
                case Key.LeftAlt: return "L ALT";
                case Key.RightAlt: return "R ALT";
                case Key.Backspace: return "BKSP";
                case Key.CapsLock: return "CAPS";
                case Key.Backquote: return "`";
                case Key.Minus: return "-";
                case Key.Equals: return "=";
                case Key.LeftBracket: return "[";
                case Key.RightBracket: return "]";
                case Key.Semicolon: return ";";
                case Key.Quote: return "'";
                case Key.Comma: return ",";
                case Key.Period: return ".";
                case Key.Slash: return "/";
                case Key.Backslash: return "\\";
            }
            var s = key.ToString();
            if (s.StartsWith("Digit")) return s.Substring(5);
            if (s.StartsWith("Numpad")) return "NUM " + s.Substring(6).ToUpperInvariant();
            if (s.EndsWith("Arrow")) return s.Substring(0, s.Length - 5).ToUpperInvariant();
            return s.ToUpperInvariant();
        }

        public static string Caption(GameAction a)
        {
            switch (a)
            {
                case GameAction.Inventory: return "Inventory";
                case GameAction.Character: return "Character";
                case GameAction.Spellbook: return "Spellbook";
                case GameAction.Quests: return "Quest log";
                case GameAction.Map: return "Map";
                case GameAction.PlaceLight: return "Set light down";
                case GameAction.RotateLeft: return "Camera left";
                case GameAction.RotateRight: return "Camera right";
                case GameAction.Skill1: return "Skill 1";
                case GameAction.Skill2: return "Skill 2";
                case GameAction.Skill3: return "Skill 3";
                case GameAction.UseRune: return "Use rune";
                case GameAction.QuickSlot1: return "Quick slot 1";
                case GameAction.QuickSlot2: return "Quick slot 2";
                case GameAction.Run: return "Run (hold)";
                default: return "Skill 4";
            }
        }

        /// <summary>The key pressed this frame while rebinding (Escape cancels and returns Key.Escape), or Key.None.</summary>
        public static Key ListenThisFrame()
        {
            var k = Keyboard.current;
            if (k == null) return Key.None;
            if (k.escapeKey.wasPressedThisFrame) return Key.Escape;
            foreach (Key key in Enum.GetValues(typeof(Key)))
            {
#pragma warning disable CS0618   // IMESelected is obsolete, but Enum.GetValues still yields it: skip it, never bind it
                if (key == Key.None || key == Key.IMESelected || key == Key.Escape || key == Key.Enter || key == Key.NumpadEnter) continue;
#pragma warning restore CS0618
                KeyControl c;
                try { c = k[key]; } catch { continue; }
                if (c != null && c.wasPressedThisFrame) return key;
            }
            return Key.None;
        }

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            for (int i = 0; i < Defaults.Length; i++)
            {
                int v = PlayerPrefs.GetInt("ashvale.key." + (GameAction)i, (int)Defaults[i]);
                current[i] = Enum.IsDefined(typeof(Key), v) ? (Key)v : Defaults[i];
            }
        }

        static void Save()
        {
            for (int i = 0; i < current.Length; i++) PlayerPrefs.SetInt("ashvale.key." + (GameAction)i, (int)current[i]);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; Changed = null; }
    }
}
