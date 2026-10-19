using Ashvale.Core;
using UnityEngine;

namespace Ashvale.UI
{
    /// <summary>
    /// Spellbook (K): every known spell with Q/W/E/R buttons to put it on a slot (the same panel as the
    /// Skills tab of the Character window). Spells can only be swapped in town.
    /// </summary>
    public class SpellbookWindow : GameWindow
    {
        readonly SkillAssignPanel panel = new SkillAssignPanel();

        protected override string WindowTitle => "Spellbook";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(580f, 560f);
        protected override bool TogglePressed => GameInput.SpellbookPressed;

        protected override void Build(RectTransform content) => panel.Build(content);

        protected override void Update()
        {
            base.Update();
            if (IsOpen && Time.frameCount % 20 == 0) Refresh();
        }

        protected override void Refresh() => panel.Refresh();
    }
}
