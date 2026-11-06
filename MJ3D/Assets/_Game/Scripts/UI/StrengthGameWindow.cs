using Ashvale.City;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Ruler's Day's arm-wrestling table (<see cref="FestivalGames"/>) against Hob the Anvil: a marker swings across a
    /// bar; press "Pull!" while it's in the green and your arm gains, outside it you lose ground; Hob pushes back all
    /// the time, harder as it goes on. Push his arm down to win (30 gold); yours down and he wins. Made on first use.
    /// </summary>
    public class StrengthGameWindow : GameWindow
    {
        const float W = 520f, BarW = 480f, Prize = 30f;
        static StrengthGameWindow instance;
        static bool openWhenReady;

        RectTransform marker, zone, tugFill;
        Text status;
        Button pull, startButton;
        float pos, dir = 1f, tug, elapsed, zoneCenter;
        bool running;
        readonly System.Random rng = new System.Random();

        protected override string WindowTitle => "Arm Wrestling · Hob the Anvil";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 20f);
        protected override Vector2 Size => new Vector2(W + 28f, 300f);

        float ZoneWidth => Mathf.Lerp(0.26f, 0.12f, Mathf.Clamp01(elapsed / 25f));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; }

        public static void Show()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<StrengthGameWindow>();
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
            // the struggle: your share of the table, left to right
            var tugBar = UIFactory.Image("Tug", content, new Color(0.35f, 0.12f, 0.1f), true);
            UIFactory.TopLeft(tugBar.rectTransform, (W - BarW) / 2f, 6f, BarW, 22f);
            tugFill = UIFactory.Image("You", tugBar.transform, new Color(0.85f, 0.7f, 0.25f)).rectTransform;
            tugFill.anchorMin = new Vector2(0f, 0f); tugFill.anchorMax = new Vector2(0.5f, 1f); tugFill.offsetMin = tugFill.offsetMax = Vector2.zero;
            // the timing bar
            var bar = UIFactory.Image("Bar", content, new Color(0.08f, 0.08f, 0.1f), true);
            UIFactory.TopLeft(bar.rectTransform, (W - BarW) / 2f, 60f, BarW, 34f);
            zone = UIFactory.Image("Zone", bar.transform, new Color(0.3f, 0.75f, 0.35f)).rectTransform;
            zone.anchorMin = new Vector2(0.4f, 0f); zone.anchorMax = new Vector2(0.6f, 1f); zone.offsetMin = zone.offsetMax = Vector2.zero;
            marker = UIFactory.Image("Marker", bar.transform, new Color(1f, 0.95f, 0.85f)).rectTransform;
            marker.anchorMin = marker.anchorMax = new Vector2(0f, 0.5f); marker.pivot = new Vector2(0.5f, 0.5f); marker.sizeDelta = new Vector2(6f, 44f);
            pull = UIFactory.Button("Pull", content, "Pull!", 22, Pull);
            UIFactory.TopLeft((RectTransform)pull.transform, (W - 200f) / 2f, 112f, 200f, 52f);
            startButton = UIFactory.Button("Start", content, "Grip hands", 18, Begin);
            UIFactory.TopLeft((RectTransform)startButton.transform, (W - 200f) / 2f, 112f, 200f, 52f);
            status = UIFactory.Text("Status", content, "", 15, MenuStyle.TextBright, TextAnchor.MiddleCenter);
            UIFactory.TopLeft(status.rectTransform, 0f, 176f, W, 40f);
        }

        public override void Open()
        {
            base.Open();
            UIFactory.TopLeft(status.rectTransform, 0f, 176f, W, 40f); status.fontSize = 15; status.alignment = TextAnchor.MiddleCenter;   // back below the game after a result
            running = false; tug = 0.5f; elapsed = 0f; pos = 0f; dir = 1f; NewZone();
            pull.gameObject.SetActive(false); startButton.gameObject.SetActive(true);
            status.text = "Press Pull! while the marker is in the green. Push Hob's arm all the way down. Prize: " + Prize + " gold.";
            Draw();
        }

        void Begin() { running = true; startButton.gameObject.SetActive(false); pull.gameObject.SetActive(true); }

        void NewZone() { zoneCenter = 0.2f + (float)rng.NextDouble() * 0.6f; }

        void Pull()
        {
            if (!running) return;
            bool good = Mathf.Abs(pos - zoneCenter) <= ZoneWidth / 2f;
            tug += good ? 0.11f : -0.06f;
            Audio.AudioDirector.Play(good ? Audio.SfxKind.Thud : Audio.SfxKind.UiTick, good ? 0.5f : 0.6f, good ? 1.3f : 0.8f);
            if (good) NewZone();
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen && closeAt > 0f && Time.unscaledTime >= closeAt) { closeAt = -1f; Close(); return; }
            if (!IsOpen || !running) return;
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            pos += dir * dt * Mathf.Lerp(0.9f, 1.6f, Mathf.Clamp01(elapsed / 25f));
            if (pos > 1f) { pos = 1f; dir = -1f; } else if (pos < 0f) { pos = 0f; dir = 1f; }
            tug -= dt * Mathf.Lerp(0.035f, 0.07f, Mathf.Clamp01(elapsed / 25f));   // Hob leans in
            Draw();
            if (tug >= 1f) End(true);
            else if (tug <= 0f) End(false);
        }

        void Draw()
        {
            tugFill.anchorMax = new Vector2(Mathf.Clamp01(tug), 1f);
            marker.anchoredPosition = new Vector2(pos * BarW, 0f);
            float w = ZoneWidth;
            zone.anchorMin = new Vector2(Mathf.Clamp01(zoneCenter - w / 2f), 0f); zone.anchorMax = new Vector2(Mathf.Clamp01(zoneCenter + w / 2f), 1f);
        }

        void End(bool won)
        {
            running = false;
            ShowResult(FestivalGames.Result(won ? Mathf.RoundToInt(Prize) : 0, won ? "Hob's knuckles hit the table. The crowd roars." : "Your knuckles hit the table. Hob grins.",
                                            "Pull while the marker is in the green: push his arm all the way down to win."));
        }

        /// <summary>The result stays up, big, for a few seconds (or till you close the window), then the window goes.</summary>
        void ShowResult(string text)
        {
            status.supportRichText = true; status.alignment = TextAnchor.MiddleCenter; status.fontSize = 20;
            status.horizontalOverflow = HorizontalWrapMode.Wrap; status.verticalOverflow = VerticalWrapMode.Overflow;
            UIFactory.TopLeft(status.rectTransform, 0f, 0f, W, 216f);   // over the game itself, where the eye is
            status.text = text;
            closeAt = Time.unscaledTime + 4.5f;
        }
        float closeAt = -1f;

        public override void Close()
        {
            closeAt = -1f;
            if (running) { running = false; Core.UIMessageEvent.Show("You let go. Hob shrugs and keeps your fee."); }
            base.Close();
        }

        protected override void Refresh() { }
    }
}
