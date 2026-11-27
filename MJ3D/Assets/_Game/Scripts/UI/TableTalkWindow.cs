using System.Collections.Generic;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// A conversation round a table (Chapter IX: Ezra, Nyx, Vaelor and the hero at the homestead; the user's spec, a
    /// group dialogue window rather than a cutscene). The hero picks a topic; the others talk it through among
    /// themselves, a line at a time (click to go on), each with their name; then back to the topics. Some topics only
    /// open after others; the closing one ends the talk.
    /// </summary>
    public class TableTalkWindow : MonoBehaviour
    {
        public struct Line { public string who, text; public Line(string w, string t) { who = w; text = t; } }

        public class Topic
        {
            public string label;
            public Line[] lines;
            /// <summary>Shown once these topics have been talked through.</summary>
            public string[] after;
            /// <summary>Taking it ends the talk.</summary>
            public bool closes;
        }

        public static TableTalkWindow Current { get; private set; }
        public static bool IsOpen => Current != null;

        Topic[] topics;
        readonly HashSet<string> done = new HashSet<string>();
        System.Action<string> onTopic;
        System.Action onClosed;
        Canvas canvas;
        RectTransform list;
        Text speaker, line, hint;
        GameObject linePanel;
        Queue<Line> queue;
        Topic current;
        readonly Dictionary<string, Color> colours = new Dictionary<string, Color>();

        /// <summary>Open the talk. <paramref name="talked"/>: topics already talked through (a load); onTopic after each
        /// topic (its label); onClosed once the closing topic is over.</summary>
        public static TableTalkWindow Show(Topic[] topics, IEnumerable<string> talked, Dictionary<string, Color> nameColours, System.Action<string> onTopic, System.Action onClosed)
        {
            if (Current != null) Destroy(Current.gameObject);
            var w = new GameObject("Table Talk").AddComponent<TableTalkWindow>();
            w.topics = topics; w.onTopic = onTopic; w.onClosed = onClosed;
            if (talked != null) foreach (var t in talked) w.done.Add(t);
            if (nameColours != null) foreach (var kv in nameColours) w.colours[kv.Key] = kv.Value;
            w.Build();
            w.ShowTopics();
            return w;
        }

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            var h = Hero.Current;
            if (h != null) h.Movement.AcceptInput = h.IsAlive;
        }

        void Build()
        {
            var h = Hero.Current;
            if (h != null) { h.Movement.Stop(); h.Movement.AcceptInput = false; }
            canvas = UIFactory.CreateCanvas("Table Talk Canvas", 60, transform);
            var shade = UIFactory.Image("Shade", canvas.transform, new Color(0f, 0f, 0f, 0.35f), true);
            UIFactory.Fill(shade.rectTransform);
            // the lines: a wide panel low on the screen; a click anywhere goes on
            linePanel = new GameObject("Lines");
            linePanel.transform.SetParent(canvas.transform, false);
            var lp = linePanel.AddComponent<RectTransform>();
            UIFactory.Fill(lp);
            var next = linePanel.AddComponent<Image>(); next.color = new Color(0f, 0f, 0f, 0.001f);
            var btn = linePanel.AddComponent<Button>(); btn.onClick.AddListener(Advance);
            var box = UIFactory.Rect("Box", linePanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1100f, 190f));
            UIFactory.Fill(UIFactory.Image("Back", box, UIFactory.PanelColor, false).rectTransform);
            speaker = UIFactory.Text("Speaker", box, "", 26, MenuStyle.TextMuted, TextAnchor.UpperLeft);
            UIFactory.TopLeft(speaker.rectTransform, 30f, 18f, 1040f, 34f);
            line = UIFactory.Text("Line", box, "", 22, Color.white, TextAnchor.UpperLeft);
            UIFactory.TopLeft(line.rectTransform, 30f, 58f, 1040f, 92f);
            UIFactory.FitInside(line, 14);   // a long line shrinks to stay in its box (the user, 2026-11-26)
            hint = UIFactory.Text("Hint", box, "click to go on", 15, MenuStyle.TextMuted, TextAnchor.LowerRight);
            UIFactory.TopLeft(hint.rectTransform, 30f, 154f, 1040f, 26f);
            // the topics: a column on the right
            list = UIFactory.Rect("Topics", canvas.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(520f, 440f));
            UIFactory.Fill(UIFactory.Image("Back", list, UIFactory.PanelColor, false).rectTransform);
            var title = UIFactory.Text("Title", list, "At the table", 26, MenuStyle.TextMuted, TextAnchor.UpperLeft);
            UIFactory.TopLeft(title.rectTransform, 24f, 16f, 470f, 34f);
        }

        void ShowTopics()
        {
            linePanel.SetActive(false);
            list.gameObject.SetActive(true);
            for (int i = list.childCount - 1; i >= 0; i--) { var c = list.GetChild(i); if (c.name.StartsWith("Topic")) Destroy(c.gameObject); }
            float y = 64f;
            foreach (var t in topics)
            {
                if (done.Contains(t.label) || !Open(t)) continue;
                var topic = t;
                var b = UIFactory.Button("Topic " + t.label, list, t.label, 20, () => Take(topic));
                UIFactory.TopLeft((RectTransform)b.transform, 24f, y, 470f, 52f);
                var label = b.GetComponentInChildren<Text>();
                if (label != null) UIFactory.FitInside(label, 12);
                y += 60f;
            }
        }

        bool Open(Topic t)
        {
            if (t.after == null) return true;
            foreach (var a in t.after) if (!done.Contains(a)) return false;
            return true;
        }

        void Take(Topic t)
        {
            current = t;
            queue = new Queue<Line>(t.lines);
            list.gameObject.SetActive(false);
            linePanel.SetActive(true);
            Advance();
        }

        void Advance()
        {
            // a click while a line is still being spoken shows the rest of it at once
            if (speaking != null) { StopCoroutine(speaking); speaking = null; line.text = full; return; }
            if (queue != null && queue.Count > 0)
            {
                var l = queue.Dequeue();
                string who = l.who == "{hero}" ? HeroName : l.who;
                speaker.text = who;
                speaker.color = colours.TryGetValue(l.who, out var c) ? c : MenuStyle.TextMuted;
                full = World.HeroEpithet.Fill(l.text.Replace("{name}", HeroName).Replace("{love}", Cinematics.Romance.Name));
                speaking = StartCoroutine(Speak(full, l.who == "{hero}" ? "hero_" + HeroName : "npc_c9_" + l.who.ToLowerInvariant()));
                return;
            }
            if (current == null) return;
            var finished = current;
            current = null;
            done.Add(finished.label);
            onTopic?.Invoke(finished.label);
            if (finished.closes) { onClosed?.Invoke(); Destroy(gameObject); return; }
            ShowTopics();
        }

        Coroutine speaking;
        string full;

        /// <summary>The line comes out as it's said: letter by letter, each few letters a syllable of the speaker's own
        /// voice, as in the cutscenes (the user, 2026-11-26: "at home their voices must be heard when they talk").</summary>
        System.Collections.IEnumerator Speak(string text, string voiceId)
        {
            line.text = "";
            int accent = Audio.VoiceAccent.ForSpeaker(voiceId), per = Audio.VoiceAccent.Of(accent).lettersPerSyllable + 1;
            float pitch = Cinematics.Cutscene.VoicePitch(voiceId), acc = 0f;
            int shown = 0, since = 0;
            while (shown < text.Length)
            {
                acc += Time.unscaledDeltaTime * 34f;
                while (acc >= 1f && shown < text.Length)
                {
                    acc -= 1f;
                    char ch = text[shown++];
                    if (char.IsLetter(ch) && ++since >= per) { since = 0; Audio.AudioDirector.PlayVoice(accent, ch, 0.66f, pitch * Random.Range(0.94f, 1.06f)); }
                }
                line.text = text.Substring(0, shown);
                yield return null;
            }
            speaking = null;
        }

        static string HeroName => World.GameSession.Current != null && !string.IsNullOrEmpty(World.GameSession.Current.HeroName) ? World.GameSession.Current.HeroName : "Adventurer";
    }
}
