using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The end credits (Chapter XII; build plan §9c): they roll up over the last shot of the two on the cliff at sunset,
    /// to the full title theme. The studio, the game, and every free asset the game stands on (as in Art/CREDITS.md and
    /// the title's Credits). Esc, Space or a click skips ahead; <see cref="Done"/> when the roll has gone by.
    /// </summary>
    public class CreditsRoll : MonoBehaviour
    {
        public bool Done { get; private set; }

        const float Speed = 46f;
        RectTransform roll;
        float height, shownAt;
        CanvasGroup group;

        public const string Text =
            "<size=46>ASHVALE</size>\n\n" +
            "A game by Martynas\n<size=26>MJStudio</size>\n\n\n" +
            "<size=30>STORY · DESIGN</size>\nMartynas\n\n" +
            "<size=30>MADE WITH</size>\nUnity 6 · Universal Render Pipeline\nBlender (every model made for this game)\nFluidSynth and the FluidR3Mono soundfont (MIT)\n\n\n" +
            "<size=30>FONTS</size>\nCinzel by Natanael Gama\nCormorant Garamond by Christian Thalmann\nSIL Open Font License\n\n" +
            "<size=30>3D KITS AND RIGS</size>\nKenney — Mini Dungeon, Fantasy Town, Nature (CC0)\nKayKit Character Packs by Kay Lousberg (CC0)\n\n" +
            "<size=30>ICONS</size>\ngame-icons.net (CC BY 3.0)\nLorc · Delapouite · Willdabeast · Faithtoken · Skoll · Sbed\n\n" +
            "<size=30>SOUND</size>\nKenney — RPG Audio, Impact Sounds, Interface Sounds (CC0)\nrubberduck · artisticdude · qubodup · PagDev · JaggedStone\nAntumDeluge · Iwan Gabovitch · Spring Spring · Wolfgang_\nDepartment64 · kheetor · Luke.RUSTLTD (CC0, OpenGameArt.org)\n\n\n" +
            "\n\n" +
            "<size=34>Thank you for playing.</size>\n\n\n";

        public static CreditsRoll Show()
        {
            var canvas = UIFactory.CreateCanvas("Credits", 960);
            var c = canvas.gameObject.AddComponent<CreditsRoll>();
            c.group = canvas.gameObject.AddComponent<CanvasGroup>();
            var mask = UIFactory.Rect("Mask", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 1080f));
            mask.anchorMin = new Vector2(0.5f, 0f); mask.anchorMax = new Vector2(0.5f, 1f); mask.sizeDelta = new Vector2(900f, 0f);
            mask.gameObject.AddComponent<RectMask2D>();
            var t = MenuStyle.Label("Roll", mask, Text, MenuStyle.Display, 24, MenuStyle.Gold, TextAnchor.UpperCenter, true);
            t.supportRichText = true; t.lineSpacing = 1.15f;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            c.roll = t.rectTransform;
            c.roll.anchorMin = new Vector2(0f, 0f); c.roll.anchorMax = new Vector2(1f, 0f); c.roll.pivot = new Vector2(0.5f, 1f);
            c.height = t.preferredHeight + 200f;
            c.roll.sizeDelta = new Vector2(0f, c.height);
            c.roll.anchoredPosition = new Vector2(0f, 0f);
            c.shownAt = Time.unscaledTime;
            return c;
        }

        void Update()
        {
            if (Done) return;
            float y = (Time.unscaledTime - shownAt) * Speed;
            roll.anchoredPosition = new Vector2(0f, y);
            var parent = roll.parent as RectTransform;
            float top = parent != null ? parent.rect.height : 1080f;
            bool skip = Time.unscaledTime - shownAt > 1.5f && ((Keyboard.current != null && (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
                                                              || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame));
            if (skip) shownAt -= 8f;   // ahead faster
            if (y > top + height) { Done = true; Destroy(gameObject, 0.1f); }
        }
    }
}
