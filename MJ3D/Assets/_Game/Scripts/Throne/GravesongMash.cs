using Ashvale.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Ashvale.Throne
{
    /// <summary>
    /// The last move's prompt (design: "The player must click the mouse many times, because she resists"; build plan §7e):
    /// shown inside "The Opening" while Ezra holds her. Every click (or the pad's attack button) drives Gravesong a little
    /// further in; when the clicking stops she pushes it slowly back. It can't be lost (<see cref="MashLogic"/>). Each click
    /// is a heartbeat of sound and a shake; the bar is the blade going in.
    /// </summary>
    public class GravesongMash : MonoBehaviour
    {
        public MashLogic Logic { get; } = new MashLogic();
        public bool Done => Logic.Done;
        /// <summary>The cutscene's skip: it ends as if driven home.</summary>
        public void Finish() { while (!Logic.Done) Logic.Click(); }

        Image fill;
        Text hint;
        float shownAt;

        public static GravesongMash Show()
        {
            var canvas = UIFactory.CreateCanvas("Gravesong", 950);
            var m = canvas.gameObject.AddComponent<GravesongMash>();
            var box = UIFactory.Rect("Box", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(620f, 120f));
            var title = MenuStyle.Label("Title", box, "GRAVESONG", MenuStyle.Display, 30, MenuStyle.Gold, TextAnchor.UpperCenter, true);
            Place(title.rectTransform, 0f, 0f, 38f);
            m.hint = MenuStyle.Label("Hint", box, "Click — again and again. She is fighting it.", MenuStyle.Body, 22, MenuStyle.TextBright, TextAnchor.UpperCenter, true);
            Place(m.hint.rectTransform, 0f, -40f, 30f);
            var back = UIFactory.Image("Bar Back", box, new Color(0.04f, 0.03f, 0.06f, 0.85f));
            var brt = back.rectTransform; brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 0f); brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 6f); brt.sizeDelta = new Vector2(-40f, 18f);
            m.fill = UIFactory.Image("Bar", back.transform, ShadowForm.Rim);
            var frt = m.fill.rectTransform; frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 0.5f);
            frt.anchoredPosition = Vector2.zero; frt.sizeDelta = Vector2.zero;
            m.shownAt = Time.unscaledTime;
            return m;
        }

        static void Place(RectTransform rt, float x, float y, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(0f, h);
        }

        void Update()
        {
            if (Done) return;
            bool click = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                      || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.buttonWest.wasPressedThisFrame));
            if (click && Time.unscaledTime - shownAt > 0.2f)
            {
                Logic.Click();
                Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.5f, 0.6f + Logic.Progress * 0.5f);
                if (CameraSystem.IsoCameraRig.Main != null) CameraSystem.IsoCameraRig.Main.AddTrauma(0.05f);
            }
            Logic.Tick(Time.unscaledDeltaTime);
            var r = fill.rectTransform.parent as RectTransform;
            if (r != null) fill.rectTransform.sizeDelta = new Vector2(r.rect.width * Logic.Progress, 0f);
            if (Logic.Progress > 0.7f) hint.text = "Through the amulet — almost!";
            else if (Logic.Progress > 0.35f) hint.text = "It's going in. Don't stop.";
            if (Done) { hint.text = ""; Destroy(gameObject, 0.4f); }
        }
    }
}
