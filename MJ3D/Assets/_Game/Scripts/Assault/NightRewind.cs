using System.Collections;
using Ashvale.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.Assault
{
    /// <summary>
    /// Between two missions (design §14): the screen goes dark, the clock spins back ("Earlier that evening…"), and a
    /// card shows who is next and what they must do. The split cutscene, shifted to follow the one who leaves, plays
    /// between the line and the card (the scene passes it in).
    /// </summary>
    public class NightRewind : MonoBehaviour
    {
        Image back;
        Text line, nameText, goalText, clockText;
        CanvasGroup group;

        public static bool Playing { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Playing = false;

        /// <summary>Play the rewind to <paramref name="next"/>; <paramref name="split"/> (optional) runs between the line and the card.</summary>
        public static IEnumerator Play(PartyMember next, int alreadyDone, System.Func<IEnumerator> split = null)
        {
            var nr = Build();
            Playing = true;
            try
            {
                yield return nr.Run(next, alreadyDone, split);
            }
            finally
            {
                Playing = false;
                if (nr != null) Destroy(nr.gameObject);
            }
        }

        static NightRewind Build()
        {
            var canvas = UIFactory.CreateCanvas("Night Rewind", 60);
            var nr = canvas.gameObject.AddComponent<NightRewind>();
            nr.group = canvas.gameObject.AddComponent<CanvasGroup>();
            nr.back = UIFactory.Image("Back", canvas.transform, Color.black, true);
            UIFactory.Fill(nr.back.rectTransform);
            nr.clockText = Centre(MenuStyle.Label("Clock", canvas.transform, "", MenuStyle.Display, 64, MenuStyle.Gold, TextAnchor.MiddleCenter), 90f, 90f);
            nr.line = Centre(MenuStyle.Label("Line", canvas.transform, "", MenuStyle.BodyItalic, 40, MenuStyle.TextBody, TextAnchor.MiddleCenter), -10f, 60f);
            nr.nameText = Centre(MenuStyle.Label("Name", canvas.transform, "", MenuStyle.Display, 58, MenuStyle.TextBright, TextAnchor.MiddleCenter), 40f, 80f);
            nr.goalText = Centre(MenuStyle.Label("Goal", canvas.transform, "", MenuStyle.Body, 30, MenuStyle.TextBody, TextAnchor.MiddleCenter), -40f, 50f);
            nr.group.alpha = 0f;
            return nr;
        }

        static Text Centre(Text t, float y, float h)
        {
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, y); rt.sizeDelta = new Vector2(1400f, h);
            return t;
        }

        IEnumerator Fade(float to, float seconds)
        {
            float from = group.alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { group.alpha = Mathf.Lerp(from, to, t / seconds); yield return null; }
            group.alpha = to;
        }

        IEnumerator Run(PartyMember next, int alreadyDone, System.Func<IEnumerator> split)
        {
            nameText.text = goalText.text = line.text = clockText.text = "";
            yield return Fade(1f, 0.6f);
            var rewind = AssaultNight.RewindLine(alreadyDone);
            if (rewind != null)
            {
                // the clock spins back from where the last mission ended to the split (T+18 → T+0, as minutes past dusk)
                line.text = rewind;
                Audio.AudioDirector.Play(Audio.SfxKind.Whisper, 0.5f, 0.8f);
                for (float t = 0f; t < 2.2f; t += Time.unscaledDeltaTime)
                {
                    float k = 1f - Mathf.SmoothStep(0f, 1f, t / 2.2f);
                    int minutes = Mathf.RoundToInt(18f * k);
                    clockText.text = "T + " + minutes;
                    yield return null;
                }
                clockText.text = "T + 0";
                yield return Wait(1f);
                line.text = clockText.text = "";
            }
            if (split != null)
            {
                yield return Fade(0f, 0.5f);
                yield return split();
                yield return Fade(1f, 0.5f);
            }
            nameText.text = MenuStyle.Spaced(next == PartyMember.Hero ? "THE HERO" : next.ToString().ToUpperInvariant());
            goalText.text = AssaultNight.Goal(next);
            Audio.AudioDirector.Play(Audio.SfxKind.Sting, 0.6f, 1f);
            yield return Wait(3.2f);
            nameText.text = goalText.text = "";
            yield return Fade(0f, 0.8f);
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.unscaledDeltaTime) yield return null; }
    }
}
