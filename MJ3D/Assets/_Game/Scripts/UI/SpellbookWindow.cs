using Ashvale.Core;
using Ashvale.Player;
using Ashvale.Skills;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Spellbook (K): every known spell with Q/W/E/R buttons to put it on a slot. Spells can only be
    /// swapped in town (design doc); in the dungeon the book is read-only.
    /// </summary>
    public class SpellbookWindow : GameWindow
    {
        const int Rows = 8;
        static readonly string[] Keys = { "Q", "W", "E", "R" };

        SkillCaster caster;
        Text note;
        Text[] names;
        Button[,] keyButtons;
        Image[,] keyImages;

        protected override string WindowTitle => "Spellbook";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 30f);
        protected override Vector2 Size => new Vector2(560f, 440f);
        protected override bool TogglePressed => GameInput.SpellbookPressed;

        protected override void Build(RectTransform content)
        {
            note = UIFactory.Text("Note", content, "", 15, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
            UIFactory.TopLeft(note.rectTransform, 2f, 0f, 528f, 40f);
            names = new Text[Rows];
            keyButtons = new Button[Rows, 4];
            keyImages = new Image[Rows, 4];
            for (int r = 0; r < Rows; r++)
            {
                float y = 46f + r * 40f;
                names[r] = UIFactory.Text("Spell " + r, content, "", 15, Color.white, TextAnchor.MiddleLeft);
                names[r].supportRichText = true;
                UIFactory.TopLeft(names[r].rectTransform, 4f, y, 330f, 34f);
                for (int k = 0; k < 4; k++)
                {
                    int row = r, key = k;
                    var b = UIFactory.Button("Key " + r + k, content, Keys[k], 16, () => Assign(row, key));
                    UIFactory.TopLeft((RectTransform)b.transform, 340f + k * 48f, y, 42f, 34f);
                    keyButtons[r, k] = b;
                    keyImages[r, k] = b.GetComponent<Image>();
                }
            }
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen && Time.frameCount % 20 == 0) Refresh();
        }

        protected override void Refresh()
        {
            if (names == null) return;
            if (caster == null && Hero.Current != null) caster = Hero.Current.GetComponent<SkillCaster>();
            if (caster == null) return;
            bool inTown = TownManager.Current != null;
            note.text = inTown ? "Click Q, W, E or R to put a spell on that key. Click a lit key again to clear it."
                               : "<color=#FF9A80>You can only change your spells in town.</color> Read new skill books from your bag.";
            note.supportRichText = true;
            var learned = caster.Learned;
            for (int r = 0; r < Rows; r++)
            {
                bool used = r < learned.Count;
                names[r].gameObject.SetActive(used);
                for (int k = 0; k < 4; k++) keyButtons[r, k].gameObject.SetActive(used);
                if (!used) continue;
                var s = learned[r];
                names[r].text = "<b>" + s.displayName + "</b>  <color=#A8A29A>" + s.element + " · " + s.manaCost.ToString("0") + " mana · " + s.cooldown.ToString("0.#") + " s</color>";
                for (int k = 0; k < 4; k++)
                {
                    bool on = caster.GetSlot(k) == s;
                    keyImages[r, k].color = on ? new Color(0.85f, 0.65f, 0.25f) : UIFactory.ButtonColor;
                    keyButtons[r, k].interactable = inTown;
                }
            }
        }

        void Assign(int row, int key)
        {
            if (caster == null || TownManager.Current == null) return;
            if (row >= caster.Learned.Count) return;
            var s = caster.Learned[row];
            caster.Assign(key, caster.GetSlot(key) == s ? null : s);
            Refresh();
        }
    }
}
