using Ashvale.City;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Ruler's Day's archery butts (<see cref="FestivalGames"/>): three targets slide across the range at different
    /// speeds; click one to put an arrow in it. Twenty seconds; the hits decide the prize. Made on first use (on the HUD).
    /// </summary>
    public class ArcheryGameWindow : GameWindow
    {
        const float W = 600f, H = 300f, Seconds = 20f, TargetSize = 46f;
        static ArcheryGameWindow instance;
        static bool openWhenReady;

        RectTransform range;
        readonly RectTransform[] targets = new RectTransform[3];
        readonly float[] speed = new float[3];
        Text status;
        Button startButton;
        float left;
        int hits;
        bool running;
        System.Random rng = new System.Random();

        protected override string WindowTitle => "The Archery Butts";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 20f);
        protected override Vector2 Size => new Vector2(W + 28f, H + 110f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; }

        public static void Show()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<ArcheryGameWindow>();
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

        protected override void Build(RectTransform content)
        {
            var bg = UIFactory.Image("Range", content, new Color(0.16f, 0.22f, 0.12f, 1f), true);
            range = bg.rectTransform; UIFactory.TopLeft(range, 0f, 0f, W, H);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var t = UIFactory.Image("Target " + i, range, new Color(0.92f, 0.88f, 0.78f), true);
                targets[i] = t.rectTransform; targets[i].sizeDelta = new Vector2(TargetSize, TargetSize);
                targets[i].anchorMin = targets[i].anchorMax = new Vector2(0f, 1f); targets[i].pivot = new Vector2(0.5f, 0.5f);
                var ring = UIFactory.Image("Ring", t.transform, new Color(0.75f, 0.15f, 0.12f)); ring.rectTransform.sizeDelta = new Vector2(TargetSize * 0.62f, TargetSize * 0.62f);
                var eye = UIFactory.Image("Eye", t.transform, new Color(0.95f, 0.8f, 0.2f)); eye.rectTransform.sizeDelta = new Vector2(TargetSize * 0.26f, TargetSize * 0.26f);
                var b = t.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => Hit(k));
            }
            status = UIFactory.Text("Status", content, "", 16, MenuStyle.TextBright, TextAnchor.MiddleLeft);
            UIFactory.TopLeft(status.rectTransform, 4f, H + 10f, W - 200f, 36f);
            startButton = UIFactory.Button("Start", content, "Draw!", 18, Begin);
            UIFactory.TopLeft((RectTransform)startButton.transform, W - 180f, H + 8f, 176f, 40f);
        }

        public override void Open()
        {
            base.Open();
            UIFactory.TopLeft(status.rectTransform, 4f, H + 10f, W - 200f, 36f); status.fontSize = 16; status.alignment = TextAnchor.MiddleLeft;   // back below the game after a result
            running = false; hits = 0; left = Seconds;
            for (int i = 0; i < 3; i++) Place(i);
            startButton.gameObject.SetActive(true);
            status.text = "Click the targets as they slide past. " + Mathf.RoundToInt(Seconds) + " seconds. 6 hits for a prize, 14 for the best.";
        }

        void Begin() { running = true; startButton.gameObject.SetActive(false); }

        void Place(int i)
        {
            float y = 40f + i * 90f + (float)rng.NextDouble() * 30f;
            bool fromLeft = rng.NextDouble() < 0.5;
            targets[i].anchoredPosition = new Vector2(fromLeft ? -TargetSize : W + TargetSize, -y);
            speed[i] = (fromLeft ? 1f : -1f) * (150f + (float)rng.NextDouble() * 170f + hits * 6f);
        }

        void Hit(int i)
        {
            if (!running) return;
            hits++;
            Audio.AudioDirector.Play(Audio.SfxKind.HitPhysical, 0.6f, 1.5f);
            Place(i);
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen && closeAt > 0f && Time.unscaledTime >= closeAt) { closeAt = -1f; Close(); return; }
            if (!IsOpen || !running) return;
            float dt = Time.unscaledDeltaTime;
            left -= dt;
            for (int i = 0; i < 3; i++)
            {
                var p = targets[i].anchoredPosition; p.x += speed[i] * dt; targets[i].anchoredPosition = p;
                if (p.x < -TargetSize * 1.5f || p.x > W + TargetSize * 1.5f) Place(i);
            }
            status.text = "Hits: " + hits + "     Time: " + Mathf.CeilToInt(Mathf.Max(0f, left)) + " s";
            if (left <= 0f) Finish();
        }

        void Finish()
        {
            running = false;
            int next = hits < 6 ? 6 : hits < 10 ? 10 : 14;
            ShowResult(FestivalGames.Result(FestivalGames.ArcheryPrize(hits), hits + " hits.", hits >= 14 ? "" : "Hit " + next + " for a prize: 6 → 8 gold, 10 → 20, 14 → the purse (40)."));
        }

        /// <summary>The result stays up, big, for a few seconds (or till you close the window), then the window goes.</summary>
        void ShowResult(string text)
        {
            status.supportRichText = true; status.alignment = TextAnchor.MiddleCenter; status.fontSize = 20;
            status.horizontalOverflow = HorizontalWrapMode.Wrap; status.verticalOverflow = VerticalWrapMode.Overflow;
            UIFactory.TopLeft(status.rectTransform, 0f, 60f, W, H - 60f);   // over the game itself, where the eye is
            status.text = text;
            closeAt = Time.unscaledTime + 4.5f;
        }
        float closeAt = -1f;

        public override void Close()
        {
            closeAt = -1f;
            if (running) { running = false; Core.UIMessageEvent.Show("You put the bow down. The fee stays with the range."); }
            base.Close();
        }

        protected override void Refresh() { }
    }
}
