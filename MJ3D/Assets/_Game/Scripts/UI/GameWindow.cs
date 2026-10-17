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
            else if (IsOpen && GameInput.PausePressed && escFrame != Time.frameCount && open.Count > 0 && open[open.Count - 1] == this)
            {
                escFrame = Time.frameCount;   // Esc closes only the top window per press
                Close();
            }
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
        static void ResetStatics() => open.Clear();
    }
}
