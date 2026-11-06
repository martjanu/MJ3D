using Ashvale.City;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Ruler's Day's third game (the user, 2026-11-06: "there could be more games"): Nimble Nell's cups. The pea goes
    /// under one of three cups, she shuffles them — faster each round you win — and you pick. Three rounds in a row wins
    /// the purse; one right wins your fee back and a little. Made on first use (on the HUD).
    /// </summary>
    public class ShellGameWindow : GameWindow
    {
        const float W = 560f, H = 260f, CupW = 110f, CupH = 120f;
        static ShellGameWindow instance;
        static bool openWhenReady;

        readonly RectTransform[] cups = new RectTransform[3];
        readonly Button[] cupButtons = new Button[3];
        RectTransform pea;
        Text status;
        Button startButton;
        readonly int[] slotOf = new int[3];   // cup → slot (0..2, left to right)
        int peaCup, round, swapsLeft;
        bool shuffling, choosing, done;
        float swapT, swapDur;
        int swapA, swapB;
        float closeAt = -1f;
        readonly System.Random rng = new System.Random();

        protected override string WindowTitle => "Nimble Nell's Cups";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 20f);
        protected override Vector2 Size => new Vector2(W + 28f, H + 110f);

        /// <summary>Rounds won in a row → prize (gold).</summary>
        public static int PrizeFor(int rounds) => rounds >= 3 ? 45 : rounds == 2 ? 18 : rounds == 1 ? 9 : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; }

        public static void Show()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<ShellGameWindow>();
                openWhenReady = true;
                return;
            }
            instance.Open();
        }

        protected override void Start()
        {
            instance = this;
            base.Start();
            if (openWhenReady) { openWhenReady = false; Open(); }
        }

        protected override void OnDestroy() { if (instance == this) instance = null; base.OnDestroy(); }

        static float SlotX(int slot) => W / 2f + (slot - 1) * 170f;

        protected override void Build(RectTransform content)
        {
            var table = UIFactory.Image("Table", content, new Color(0.3f, 0.18f, 0.1f, 1f), true);
            UIFactory.TopLeft(table.rectTransform, 0f, 0f, W, H);
            var p = UIFactory.Image("Pea", table.rectTransform, new Color(0.55f, 0.8f, 0.3f));
            pea = p.rectTransform; pea.sizeDelta = new Vector2(26f, 26f); pea.anchorMin = pea.anchorMax = new Vector2(0f, 1f);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var c = UIFactory.Image("Cup " + i, table.rectTransform, new Color(0.62f, 0.42f, 0.22f), true);
                cups[i] = c.rectTransform; cups[i].sizeDelta = new Vector2(CupW, CupH);
                cups[i].anchorMin = cups[i].anchorMax = new Vector2(0f, 1f); cups[i].pivot = new Vector2(0.5f, 0f);
                var rim = UIFactory.Image("Rim", c.transform, new Color(0.45f, 0.28f, 0.14f)); rim.rectTransform.sizeDelta = new Vector2(CupW + 14f, 16f);
                rim.rectTransform.anchorMin = rim.rectTransform.anchorMax = new Vector2(0.5f, 0f); rim.rectTransform.anchoredPosition = new Vector2(0f, 6f);
                cupButtons[i] = c.gameObject.AddComponent<Button>(); cupButtons[i].onClick.AddListener(() => Pick(k));
            }
            status = UIFactory.Text("Status", content, "", 16, MenuStyle.TextBright, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(status.rectTransform, 4f, H + 10f, W - 200f, 36f);
            startButton = UIFactory.Button("Start", content, "Shuffle!", 18, NextRound);
            UIFactory.TopLeft((RectTransform)startButton.transform, W - 180f, H + 8f, 176f, 40f);
        }

        public override void Open()
        {
            base.Open();
            closeAt = -1f; round = 0; done = false; shuffling = choosing = false;
            UIFactory.TopLeft(status.rectTransform, 4f, H + 10f, W - 200f, 36f); status.fontSize = 16; status.alignment = TextAnchor.MiddleLeft;
            for (int i = 0; i < 3; i++) { slotOf[i] = i; Lift(i, false); }
            peaCup = rng.Next(3); ShowPea(true);
            startButton.gameObject.SetActive(true);
            status.text = "Watch the cup with the pea. Win 1 round: 9 gold, 2 in a row: 18, all 3: the purse (45).";
        }

        void Lift(int cup, bool up) => cups[cup].anchoredPosition = new Vector2(SlotX(slotOf[cup]), -H + 40f + (up ? 70f : 0f));

        void ShowPea(bool on)
        {
            pea.gameObject.SetActive(on);
            pea.anchoredPosition = new Vector2(SlotX(slotOf[peaCup]), -H + 52f);
            Lift(peaCup, on);
        }

        void NextRound()
        {
            startButton.gameObject.SetActive(false);
            ShowPea(false);
            swapsLeft = 5 + round * 3; swapDur = Mathf.Max(0.16f, 0.4f - round * 0.1f);
            shuffling = true; StartSwap();
            status.text = "Round " + (round + 1) + " of 3. Keep your eye on it…";
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.5f, 1.2f);
        }

        void StartSwap()
        {
            swapA = rng.Next(3); swapB = (swapA + 1 + rng.Next(2)) % 3; swapT = 0f;
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen && closeAt > 0f && Time.unscaledTime >= closeAt) { closeAt = -1f; Close(); return; }
            if (!IsOpen || !shuffling) return;
            swapT += Time.unscaledDeltaTime / swapDur;
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, swapT));
            float xa = Mathf.Lerp(SlotX(slotOf[swapA]), SlotX(slotOf[swapB]), k), xb = Mathf.Lerp(SlotX(slotOf[swapB]), SlotX(slotOf[swapA]), k);
            float arc = Mathf.Sin(k * Mathf.PI) * 30f;
            cups[swapA].anchoredPosition = new Vector2(xa, -H + 40f + arc); cups[swapB].anchoredPosition = new Vector2(xb, -H + 40f - arc * 0.4f);
            if (swapT < 1f) return;
            int t = slotOf[swapA]; slotOf[swapA] = slotOf[swapB]; slotOf[swapB] = t;
            Lift(swapA, false); Lift(swapB, false);
            Audio.AudioDirector.Play(Audio.SfxKind.Place, 0.35f, 1.4f);
            if (--swapsLeft > 0) { StartSwap(); return; }
            shuffling = false; choosing = true;
            status.text = "Which cup? Click it.";
        }

        void Pick(int cup)
        {
            if (!choosing || done) return;
            choosing = false;
            bool right = cup == peaCup;
            Lift(cup, true);
            ShowPea(true);
            if (right)
            {
                round++;
                Audio.AudioDirector.Play(Audio.SfxKind.UiConfirm, 0.7f, 1.2f);
                if (round >= 3) { Finish(); return; }
                status.text = "Right! Round " + round + " won. Go on for more, or take " + PrizeFor(round) + " gold now?";
                startButton.gameObject.SetActive(true);
                ShowTake(true);
                return;
            }
            Finish();
        }

        Button takeButton;

        void ShowTake(bool on)
        {
            if (takeButton == null)
            {
                takeButton = UIFactory.Button("Take", status.transform.parent, "Take it", 18, Finish);
                UIFactory.TopLeft((RectTransform)takeButton.transform, W - 370f, H + 8f, 176f, 40f);
            }
            takeButton.gameObject.SetActive(on);
        }

        void Finish()
        {
            if (done) return;
            done = true; choosing = shuffling = false;
            ShowTake(false); startButton.gameObject.SetActive(false);
            int prize = PrizeFor(round);
            string text = FestivalGames.Result(prize, round == 0 ? "The pea was under another cup." : round + (round == 1 ? " round won." : " rounds won in a row."),
                                               "Win a round for 9 gold, two for 18, all three for the purse (45).");
            UIFactory.TopLeft(status.rectTransform, 0f, 30f, W, H - 120f);
            status.supportRichText = true; status.alignment = TextAnchor.MiddleCenter; status.fontSize = 20;
            status.horizontalOverflow = HorizontalWrapMode.Wrap; status.verticalOverflow = VerticalWrapMode.Overflow;
            status.text = text;
            closeAt = Time.unscaledTime + 4.5f;
        }

        public override void Close()
        {
            closeAt = -1f;
            if (!done && (shuffling || choosing || round > 0)) { done = true; Core.UIMessageEvent.Show("You walk away. Nell keeps your fee" + (round > 0 ? " — and you leave the winnings on the table." : ".")); }
            if (takeButton != null) takeButton.gameObject.SetActive(false);
            base.Close();
        }

        protected override void Refresh() { }
    }
}
