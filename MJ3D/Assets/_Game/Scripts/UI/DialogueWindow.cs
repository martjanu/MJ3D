using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>A talk with someone who isn't a town NPC (Chapter VI's prisoners, 2026-11-07): who, what to call them, the
    /// graph to run, and a callback told when the talk starts (true) and ends (false).</summary>
    public struct TalkToEvent
    {
        public Transform who;
        public string name, title, voiceKey;
        public DialogueGraph graph;
        public System.Action<bool> talking;
    }

    /// <summary>
    /// Conversation panel (Gilded Dusk): the speaker's name and title, their line, and up to three
    /// answers as menu items (mouse or 1/2/3 and arrows + Enter). Bottom of the screen so the villager
    /// stays visible. Esc ends the talk.
    /// </summary>
    public class DialogueWindow : MonoBehaviour
    {
        const float W = 960f, H = 262f;

        RectTransform root;
        Text speaker, title, line;
        MenuItemView[] answers = new MenuItemView[4];
        MenuGroup group;
        NpcBrain npc;
        HeroDialogue hero;
        // whoever is talking: a town NPC (npc) or anyone else (TalkToEvent)
        Transform speakerT;
        string speakerName, speakerTitle, voiceKey;
        System.Action<bool> speakerTalking;
        float openedAt;

        public static bool IsOpen { get; private set; }
        /// <summary>The talk waits (hidden, no keys) while the guild's ledger asks for the hero's epithet.</summary>
        static bool Held => EpithetWindow.Pending;
        bool wasHeld;

        void Start()
        {
            GameWindow.RegisterPanel(() => this != null && IsOpen && !Held, () => { if (this != null) Close(); });
            var canvas = MenuStyle.CreateCanvas("Dialogue Canvas", 30, transform);
            var panel = UIFactory.Image("Dialogue", canvas.transform, MenuStyle.InkSolid, true);
            root = panel.rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(W, H);
            root.anchoredPosition = new Vector2(0f, 96f);
            MenuStyle.Frame(root, 0.55f, 6f);

            speaker = MenuStyle.Label("Speaker", root, "", MenuStyle.Display, 20, MenuStyle.Gold);
            speaker.fontStyle = FontStyle.Bold;
            MenuStyle.At(speaker, 36f, 22f, 420f, 28f);
            title = MenuStyle.Label("Title", root, "", MenuStyle.BodyItalic, 17, MenuStyle.TextMuted);
            MenuStyle.At(title, 36f, 48f, 500f, 22f);
            MenuStyle.Line("Rule", root, 36f, 74f, W - 72f, 1f, new Color(MenuStyle.GoldLine.r, MenuStyle.GoldLine.g, MenuStyle.GoldLine.b, 0.45f));

            line = MenuStyle.Label("Line", root, "", MenuStyle.Body, 21, MenuStyle.TextBody, TextAnchor.UpperLeft);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.lineSpacing = 1.05f;
            MenuStyle.At(line, 36f, 84f, 470f, 130f);

            group = new MenuGroup();
            for (int i = 0; i < answers.Length; i++)
            {
                int idx = i;
                answers[i] = group.Add(MenuStyle.MenuItem(root, "", 536f, 84f + i * 42f, 390f, () => Pick(idx), 19, 38f));
                answers[i].Label.font = MenuStyle.Body;
                answers[i].Label.fontStyle = FontStyle.Bold;
                answers[i].Label.horizontalOverflow = HorizontalWrapMode.Wrap;
            }

            root.gameObject.SetActive(false);
        }

        void OnEnable() { EventBus.Subscribe<TalkRequestedEvent>(OnTalk); EventBus.Subscribe<TalkToEvent>(OnTalkTo); }
        void OnDisable() { EventBus.Unsubscribe<TalkRequestedEvent>(OnTalk); EventBus.Unsubscribe<TalkToEvent>(OnTalkTo); }

        void OnTalkTo(TalkToEvent e)
        {
            var h = Hero.Current;
            if (h == null || e.who == null || e.graph == null || IsOpen || !h.TryGetComponent(out hero)) return;
            hero.Runner.ServiceId = null;
            hero.Runner.Folk = null;
            if (!hero.Runner.Start(e.graph)) return;
            npc = null;
            speakerT = e.who; speakerName = e.name ?? ""; speakerTitle = e.title ?? ""; voiceKey = string.IsNullOrEmpty(e.voiceKey) ? speakerName : e.voiceKey;
            speakerTalking = e.talking;
            speakerTalking?.Invoke(true);
            Open(h);
        }

        void Open(Hero h)
        {
            h.Movement.Stop();
            h.Movement.AcceptInput = false;
            foreach (var w in FindObjectsByType<GameWindow>(FindObjectsSortMode.None)) w.Close();
            IsOpen = true;
            openedAt = Time.unscaledTime;
            root.gameObject.SetActive(true);
            Refresh();
        }

        void OnTalk(TalkRequestedEvent e)
        {
            var h = Hero.Current;
            if (h == null || e.npc == null || !h.TryGetComponent(out hero)) return;
            hero.Runner.ServiceId = e.npc.Definition.runsService;
            hero.Runner.Folk = World.FolkTalk.Offers(e.npc) ? e.npc.Definition.id : null;   // the way and the news, in towns
            if (!hero.Runner.Start(e.npc.Talk))
            {
                UIMessageEvent.Show(e.npc.DisplayName + " has nothing to say right now.");
                return;
            }
            npc = e.npc;
            speakerT = npc.transform; speakerName = null; speakerTitle = null; voiceKey = null; speakerTalking = null;
            npc.SetTalking(true);
            Audio.PeopleSounds.Greet(npc);   // "hm?"
            if (World.GameSession.Current != null) World.GameSession.Current.Quests.OnKeyEvent(Quests.ObjectiveKind.Talk, e.npc.Definition.id);
            Open(h);
        }

        void Refresh()
        {
            var r = hero.Runner;
            if (!r.IsActive) { Close(); return; }
            fullLine = Fill(r.Node.line);
            shownChars = 0f; lastChar = 0; line.text = "";
            if (npc != null)
            {
                speaker.text = npc.DisplayName;
                string what = string.IsNullOrEmpty(npc.Activity.activity) ? "" : " · " + npc.Activity.activity;
                title.text = (npc.Definition.title ?? "") + what;
                voicePitch = VoicePitch(npc.Definition != null ? npc.Definition.id : npc.DisplayName);
                accent = Audio.VoiceAccent.ForSpeaker(npc.Definition != null ? npc.Definition.id : npc.DisplayName);
                if (accent == Audio.VoiceAccent.Current() && npc.Definition != null) accent = Audio.VoiceAccent.ForSpeaker(npc.DisplayName);
            }
            else
            {
                speaker.text = speakerName;
                title.text = speakerTitle;
                voicePitch = VoicePitch(voiceKey);
                accent = Audio.VoiceAccent.ForSpeaker(voiceKey);
            }
            int n = r.Choices.Count;
            for (int i = 0; i < answers.Length; i++)
            {
                bool used = i < n || (n == 0 && i == 0);
                answers[i].gameObject.SetActive(used);
                if (!used) continue;
                string text = n == 0 ? "Farewell" : Fill(r.Choices[i].text);
                answers[i].SetPlainText((i + 1) + ".  " + text);
            }
            group.SelectFirst();
        }

        static string GameSessionName() => World.GameSession.Current != null ? World.GameSession.Current.HeroName : "Adventurer";
        /// <summary>A line's names: {name} the hero, {love} the girl he loved in Chapter I (Elin or Lira), {epithet} / {Epithet} his epithet.</summary>
        static string Fill(string text) => text == null ? "" : World.HeroEpithet.Fill(text.Replace("{name}", GameSessionName()).Replace("{love}", Cinematics.Romance.Name));

        void Pick(int i)
        {
            if (!IsOpen || hero == null) return;
            var r = hero.Runner;
            if (r.Choices.Count == 0) { r.End(); Close(); return; }
            r.Choose(i);
            if (!r.IsActive) Close();
            else Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root.gameObject.SetActive(false);
            if (npc != null) npc.SetTalking(false);
            npc = null;
            var was = speakerTalking; speakerTalking = null; speakerT = null;
            was?.Invoke(false);
            var h = Hero.Current;
            if (h != null && h.IsAlive) h.Movement.AcceptInput = true;
            if (hero != null && hero.Runner.IsActive) hero.Runner.End();
            if (hero != null && !string.IsNullOrEmpty(hero.Runner.RequestedCutscene))
            {
                string id = hero.Runner.RequestedCutscene;
                hero.Runner.RequestedCutscene = null;
                Cinematics.StoryCutscenes.Play(id);
            }
            Cinematics.StoryDirector.PlayPending();   // a story scene earned by the quest just handed in
        }

        // ---------------- voice: typewriter text with babble syllables ----------------

        const float CharsPerSecond = 48f;
        string fullLine = "";
        float shownChars, voicePitch = 1f;
        int accent = Audio.VoiceAccent.Ashvale;
        int lastChar, sinceVoice;

        /// <summary>Each NPC gets a stable voice pitch from its id (0.75 - 1.45).</summary>
        static float VoicePitch(string id) => Cinematics.Cutscene.VoicePitch(id);   // one voice per speaker, in dialogue and in cutscenes

        static Audio.SfxKind VowelFor(char c)
        {
            switch (char.ToLowerInvariant(c))
            {
                case 'a': return Audio.SfxKind.VoiceA;
                case 'e': return Audio.SfxKind.VoiceE;
                case 'i': case 'y': return Audio.SfxKind.VoiceI;
                case 'o': return Audio.SfxKind.VoiceO;
                case 'u': case 'w': return Audio.SfxKind.VoiceU;
                default: return (Audio.SfxKind)((int)Audio.SfxKind.VoiceA + (c % 5));
            }
        }

        void TickVoice()
        {
            if (lastChar >= fullLine.Length) return;
            shownChars += Time.unscaledDeltaTime * CharsPerSecond;
            int target = Mathf.Min(fullLine.Length, Mathf.FloorToInt(shownChars));
            while (lastChar < target)
            {
                char c = fullLine[lastChar++];
                if (char.IsLetter(c) && ++sinceVoice >= Audio.VoiceAccent.Of(accent).lettersPerSyllable)
                {
                    sinceVoice = 0;
                    Audio.AudioDirector.PlayVoice(accent, c, 0.54f, voicePitch * Random.Range(0.92f, 1.1f));
                    if (speakerT != null) Player.TalkingMouth.Syllable(speakerT, c);
                }
                else if (!char.IsLetter(c)) sinceVoice = 1;
            }
            line.text = fullLine.Substring(0, lastChar);
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Held) { if (root.gameObject.activeSelf) root.gameObject.SetActive(false); wasHeld = true; return; }
            if (wasHeld) { wasHeld = false; root.gameObject.SetActive(true); openedAt = Time.unscaledTime; Refresh(); return; }   // the line again, with the word now signed
            TickVoice();
            if (GameWindow.HandleEsc()) return;
            if (Time.unscaledTime - openedAt < 0.15f) return;   // don't eat the click that opened the talk
            for (int i = 0; i < answers.Length; i++) if (GameInput.NumberPressed(i + 1)) { Pick(i); return; }
            group.Tick();
        }
    }
}
