using Ashvale.Core;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Vellmark guild's ledger (Chapter V): right after "Sign me up." the hero writes his epithet, one word, "the"
    /// added for him, with a live "Kael the Wolf" under it. The first press of the button asks once more (it can't be
    /// changed); the second signs. It can't be closed unsigned, and the clerk's talk waits behind it
    /// (<see cref="DialogueWindow"/> holds while <see cref="Pending"/>). Made on first use.
    /// </summary>
    public class EpithetWindow : GameWindow
    {
        const float W = 480f;
        static EpithetWindow instance;
        static bool openWhenReady;

        /// <summary>The ledger is waiting for his word.</summary>
        public static bool Pending { get; private set; }

        InputField field;
        Text preview, hint, error, signLabel;
        bool confirming, prevBlocked;

        protected override string WindowTitle => "The Guild Ledger";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 40f);
        protected override Vector2 Size => new Vector2(W + 28f, 330f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; Pending = false; }

        public static void Show()
        {
            if (HeroEpithet.Chosen) return;
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                Pending = true;
                instance = hud.gameObject.AddComponent<EpithetWindow>();
                openWhenReady = true;
                return;
            }
            Pending = true;
            instance.Open();
        }

        protected override void Start()
        {
            instance = this;
            base.Start();
            var close = Root.Find("Header/Close");
            if (close != null) close.gameObject.SetActive(false);   // signed, not dismissed
            if (openWhenReady) { openWhenReady = false; Open(); }
        }

        protected override void OnDestroy()
        {
            if (instance == this) { instance = null; if (Pending) { Pending = false; GameInput.GameplayBlocked = prevBlocked; } }
            base.OnDestroy();
        }

        protected override void Build(RectTransform content)
        {
            var q = MenuStyle.Label("Question", content, "“And what do they call you? Every name in this book has one.”", MenuStyle.BodyItalic, 20, MenuStyle.TextBody);
            q.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(q, 4f, 4f, W - 8f, 50f);

            var the = MenuStyle.Label("The", content, "the", MenuStyle.Display, 21, MenuStyle.TextBright);
            MenuStyle.At(the, 4f, 66f, 50f, 46f);
            var box = UIFactory.Image("Epithet Field", content, new Color(0.02f, 0.024f, 0.04f, 0.9f), true);
            MenuStyle.At(box, 58f, 66f, W - 62f, 46f);
            MenuStyle.Frame(box.rectTransform, 0.6f, 4f);
            var text = MenuStyle.Label("Text", box.transform, "", MenuStyle.Display, 20, MenuStyle.TextBright);
            UIFactory.Fill(text.rectTransform, 0f);
            text.rectTransform.offsetMin = new Vector2(16f, 0f); text.rectTransform.offsetMax = new Vector2(-16f, 0f);
            text.supportRichText = false;
            var ph = MenuStyle.Label("Placeholder", box.transform, "Wolf", MenuStyle.BodyItalic, 20, MenuStyle.TextMuted);
            UIFactory.Fill(ph.rectTransform, 0f);
            ph.rectTransform.offsetMin = new Vector2(16f, 0f); ph.rectTransform.offsetMax = new Vector2(-16f, 0f);
            field = box.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.placeholder = ph;
            field.characterLimit = HeroEpithet.MaxLength;
            field.onValidateInput += (s, i, c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ? c : '\0';   // letters only, as typed
            field.caretColor = MenuStyle.Gold;
            field.selectionColor = new Color(0.79f, 0.64f, 0.36f, 0.35f);
            field.customCaretColor = true;
            field.onValueChanged.AddListener(_ => { confirming = false; Refresh(); });
            field.onSubmit.AddListener(_ => Sign());

            preview = MenuStyle.Label("Preview", content, "", MenuStyle.Display, 22, MenuStyle.Gold, TextAnchor.MiddleCenter);
            MenuStyle.At(preview, 0f, 124f, W, 34f);
            hint = MenuStyle.Label("Hint", content, "", MenuStyle.BodyItalic, 16, MenuStyle.TextMuted, TextAnchor.MiddleCenter);
            hint.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(hint, 0f, 160f, W, 24f);
            error = MenuStyle.Label("Error", content, "", MenuStyle.BodyItalic, 17, MenuStyle.Danger, TextAnchor.MiddleCenter);
            MenuStyle.At(error, 0f, 186f, W, 24f);

            var sign = UIFactory.Button("Sign", content, "Sign the ledger", 17, Sign);
            UIFactory.TopLeft((RectTransform)sign.transform, W / 2f - 150f, 218f, 300f, 40f);
            signLabel = sign.GetComponentInChildren<Text>();
        }

        public override void Open()
        {
            bool was = IsOpen;
            base.Open();
            if (!IsOpen) return;
            if (!was) { prevBlocked = GameInput.GameplayBlocked; GameInput.GameplayBlocked = true; }   // typing mustn't open the bags or cast
            confirming = false;
            field.text = "";
            field.Select(); field.ActivateInputField();
            Refresh();
        }

        /// <summary>Not until he has signed.</summary>
        public override void Close()
        {
            if (Pending && IsOpen) { if (field != null) field.ActivateInputField(); return; }
            base.Close();
        }

        protected override void Update()
        {
            if (Root == null || !IsOpen) return;
            if (GameInput.PausePressed && Pending) GameWindow.ConsumeEsc();   // Esc neither closes it nor pauses over it
        }

        void Sign()
        {
            var s = GameSession.Current;
            string why = HeroEpithet.Check(field.text, out string word);
            if (s == null) return;
            if (why != null) { error.text = why; confirming = false; field.ActivateInputField(); RefreshLabels(word); return; }
            if (!confirming) { confirming = true; RefreshLabels(word); field.ActivateInputField(); return; }
            if (!s.SignEpithet(word)) return;
            Audio.AudioDirector.Play(Audio.SfxKind.Scratch, 0.45f, 1.7f);   // the pen across the page
            Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.5f);
            UIMessageEvent.Show("The clerk blots the ink. " + s.HeroName + " " + HeroEpithet.Lower + ", rank E.", new Color(0.95f, 0.85f, 0.55f));
            Pending = false;
            GameInput.GameplayBlocked = prevBlocked;
            base.Close();
        }

        protected override void Refresh()
        {
            if (field == null) return;
            error.text = "";
            HeroEpithet.Check(field.text, out string word);
            RefreshLabels(word);
        }

        void RefreshLabels(string word)
        {
            string name = GameSession.Current != null ? GameSession.Current.HeroName : "Adventurer";
            preview.text = word.Length > 0 ? name + " the " + word : name + " the …";
            hint.text = confirming ? "Sure? It's written in ink: it can't be changed. Press again to sign."
                                   : "One word, letters only, " + HeroEpithet.MinLength + "–" + HeroEpithet.MaxLength + ". Once signed, it's yours for good.";
            signLabel.text = confirming ? "Sign as " + name + " the " + word : "Sign the ledger";
        }
    }
}
