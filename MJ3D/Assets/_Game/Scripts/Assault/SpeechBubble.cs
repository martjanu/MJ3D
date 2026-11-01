using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Assault
{
    /// <summary>
    /// A short line over someone's head (Chapter XI's march talk, design §15: "bubbles over their heads"; the game doesn't
    /// stop). Follows the speaker on screen, fades after a few seconds, hidden behind the camera or during cutscenes.
    /// </summary>
    public class SpeechBubble : MonoBehaviour
    {
        static Canvas canvas;

        Transform speaker;
        Text text;
        Image back;
        CanvasGroup group;
        float until, born;

        /// <summary>Say <paramref name="line"/> over <paramref name="who"/> for a time that suits its length.</summary>
        public static SpeechBubble Say(Transform who, string name, string line, Color nameColour)
        {
            if (who == null || string.IsNullOrEmpty(line)) return null;
            line = World.HeroEpithet.Fill(line.Replace("{name}", World.GameSession.Current != null ? World.GameSession.Current.HeroName : "you"));
            if (canvas == null)
            {
                canvas = UIFactory.CreateCanvas("Speech Bubbles", 8);
                Object.DontDestroyOnLoad(canvas.gameObject);
            }
            foreach (var old in canvas.GetComponentsInChildren<SpeechBubble>()) if (old.speaker == who) Destroy(old.gameObject);
            var rt = UIFactory.Rect("Bubble", canvas.transform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(420f, 70f));
            var b = rt.gameObject.AddComponent<SpeechBubble>();
            b.group = rt.gameObject.AddComponent<CanvasGroup>();
            b.back = UIFactory.Image("Back", rt, new Color(0.03f, 0.03f, 0.05f, 0.72f));
            UIFactory.Fill(b.back.rectTransform);
            b.text = MenuStyle.Label("Line", rt, "<color=#" + UIFactory.Hex(nameColour) + ">" + name + "</color>  " + line, MenuStyle.Body, 19, MenuStyle.TextBody, TextAnchor.MiddleCenter);
            var tr = b.text.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(10f, 4f); tr.offsetMax = new Vector2(-10f, -4f);
            b.text.supportRichText = true;
            b.text.horizontalOverflow = HorizontalWrapMode.Wrap;
            b.speaker = who;
            b.born = Time.time;
            b.until = Time.time + Mathf.Clamp(2.2f + line.Length * 0.055f, 3f, 8f);
            b.LateUpdate();
            return b;
        }

        public static void ClearAll() { if (canvas != null) foreach (var b in canvas.GetComponentsInChildren<SpeechBubble>()) Destroy(b.gameObject); }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (speaker == null || Time.time > until) { Destroy(gameObject); return; }
            if (cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(speaker.position + Vector3.up * 2.4f);
            bool show = sp.z > 0f && !Cinematics.Cutscene.Active;
            float fade = Mathf.Min(Mathf.Clamp01((Time.time - born) * 4f), Mathf.Clamp01((until - Time.time) * 1.5f));
            group.alpha = show ? fade : 0f;
            var rt = (RectTransform)transform;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            rt.anchoredPosition = new Vector2(sp.x / scale, sp.y / scale);
        }
    }
}
