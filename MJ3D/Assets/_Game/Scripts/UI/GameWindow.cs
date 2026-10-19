using System.Collections.Generic;
using Ashvale.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Base for toggleable screens (inventory, character, loot...). Builds its UI on the HUD canvas once,
    /// refreshes only while open, and closes with its X button or Esc. The game keeps running.
    /// </summary>
    public abstract class GameWindow : MonoBehaviour
    {
        static readonly List<GameWindow> open = new List<GameWindow>();
        static int escFrame = -1;
        /// <summary>True while any window is open (later: block skill keys under typing fields, etc.).</summary>
        public static bool AnyOpen => open.Count > 0;
        /// <summary>This frame's Esc press was already used (closed a window or the pause menu).</summary>
        public static bool EscConsumedThisFrame => escFrame == Time.frameCount;
        public static void ConsumeEsc() => escFrame = Time.frameCount;

        // panels that aren't GameWindows (quests, map, dialogue, desert map) register here so Esc closes them too
        static readonly List<System.Func<bool>> panelOpen = new List<System.Func<bool>>();
        static readonly List<System.Action> panelClose = new List<System.Action>();
        static int handledFrame = -1;
        static bool handledResult;

        public static void RegisterPanel(System.Func<bool> isOpen, System.Action close)
        {
            panelOpen.Add(isOpen); panelClose.Add(close);
        }

        /// <summary>Is any window or registered panel open?</summary>
        public static bool AnythingOpen
        {
            get
            {
                if (open.Count > 0) return true;
                for (int i = 0; i < panelOpen.Count; i++) { try { if (panelOpen[i]()) return true; } catch { } }
                return false;
            }
        }

        /// <summary>
        /// Esc closes EVERYTHING that is open at once (all windows and panels). Returns true if something
        /// closed this frame — then the pause menu must not open. Safe to call from many Updates per frame.
        /// </summary>
        public static bool HandleEsc()
        {
            if (!GameInput.PausePressed) return false;
            if (handledFrame == Time.frameCount) return handledResult;
            handledFrame = Time.frameCount;
            if (escFrame == Time.frameCount) { handledResult = false; return false; }   // already used (pause menu, cutscene)
            bool any = false;
            foreach (var w in open.ToArray()) if (w != null && w.IsOpen) { w.Close(); any = true; }
            for (int i = 0; i < panelOpen.Count; i++)
            {
                try { if (panelOpen[i]()) { panelClose[i](); any = true; } } catch { }
            }
            if (any) escFrame = Time.frameCount;
            handledResult = any;
            return any;
        }

        protected RectTransform Root { get; private set; }
        protected RectTransform Content { get; private set; }
        protected Text Title { get; private set; }
        protected HUD Hud { get; private set; }

        public bool IsOpen => Root != null && Root.gameObject.activeSelf;

        protected abstract string WindowTitle { get; }
        protected abstract Vector2 Anchor { get; }
        protected abstract Vector2 Position { get; }
        protected abstract Vector2 Size { get; }
        protected abstract void Build(RectTransform content);
        protected abstract void Refresh();
        /// <summary>Key that toggles this window (null = opened by code only).</summary>
        protected virtual bool TogglePressed => false;

        protected virtual void Start()
        {
            Hud = FindFirstObjectByType<HUD>();
            Content = UIFactory.Window(GetType().Name, Hud.Canvas.transform, WindowTitle, Anchor, Anchor, Position, Size, Close, out var root, out var title);
            Root = root;
            Title = title;
            Build(Content);
            Root.gameObject.SetActive(false);
        }

        protected virtual void Update()
        {
            if (Root == null) return;
            if (TogglePressed) Toggle();
            else if (IsOpen) HandleEsc();
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public virtual void Open()
        {
            if (Root == null) return;
            Root.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            Audio.AudioDirector.Play(Audio.SfxKind.UiOpen, 0.5f);
            open.Remove(this);
            open.Add(this);
            Refresh();
        }

        public virtual void Close()
        {
            if (Root == null || !IsOpen) return;
            Root.gameObject.SetActive(false);
            open.Remove(this);
            ItemTooltip.Hide();
            Audio.AudioDirector.Play(Audio.SfxKind.UiClose, 0.5f);
        }

        protected virtual void OnDestroy() => open.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { open.Clear(); panelOpen.Clear(); panelClose.Clear(); handledFrame = -1; }
    }
}
