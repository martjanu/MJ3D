using Ashvale.City;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The betting booth at the arena (<see cref="TournamentBetting"/>): the other bouts of the round you fight next,
    /// with odds; pick a fighter, pick a stake, place the slip. A decided slip is collected here. Made on first use.
    /// </summary>
    public class BettingWindow : GameWindow
    {
        const float W = 560f, RowH = 34f;
        static BettingWindow instance;
        static bool openWhenReady;

        Text header, slip;
        readonly Button[] pickA = new Button[8], pickB = new Button[8];
        readonly Text[] labelA = new Text[8], labelB = new Text[8];
        readonly Button[] stakeButtons = new Button[4];
        Button placeButton, collectButton;
        int pick = -1, other = -1, stake = 25;

        protected override string WindowTitle => "The Bookmaker's Booth";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 10f);
        protected override Vector2 Size => new Vector2(W + 28f, 470f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; }

        public static void Show()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<BettingWindow>();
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
            header = UIFactory.Text("Header", content, "", 15, MenuStyle.Gold, TextAnchor.UpperLeft);
            header.horizontalOverflow = HorizontalWrapMode.Wrap; header.supportRichText = true;
            UIFactory.TopLeft(header.rectTransform, 2f, 0f, W, 44f);
            for (int i = 0; i < 8; i++)
            {
                int k = i; float y = 50f + i * (RowH + 4f);
                pickA[i] = UIFactory.Button("A" + i, content, "", 14, () => Pick(k, 0));
                UIFactory.TopLeft((RectTransform)pickA[i].transform, 0f, y, W / 2f - 20f, RowH);
                labelA[i] = pickA[i].GetComponentInChildren<Text>();
                pickB[i] = UIFactory.Button("B" + i, content, "", 14, () => Pick(k, 1));
                UIFactory.TopLeft((RectTransform)pickB[i].transform, W / 2f + 20f, y, W / 2f - 20f, RowH);
                labelB[i] = pickB[i].GetComponentInChildren<Text>();
            }
            for (int i = 0; i < 4; i++)
            {
                int s = TournamentBetting.Stakes[i];
                stakeButtons[i] = UIFactory.Button("Stake " + s, content, s + " g", 15, () => { stake = s; Refresh(); });
                UIFactory.TopLeft((RectTransform)stakeButtons[i].transform, i * 74f, 360f, 68f, 34f);
            }
            placeButton = UIFactory.Button("Place", content, "Place the bet", 16, Place);
            UIFactory.TopLeft((RectTransform)placeButton.transform, W - 200f, 358f, 196f, 38f);
            slip = UIFactory.Text("Slip", content, "", 14, MenuStyle.TextBright, TextAnchor.MiddleLeft);
            slip.horizontalOverflow = HorizontalWrapMode.Wrap; slip.supportRichText = true;
            UIFactory.TopLeft(slip.rectTransform, 2f, 402f, W - 210f, 40f);
            collectButton = UIFactory.Button("Collect", content, "Hand in the slip", 15, () => { TournamentBetting.Collect(); Refresh(); });
            UIFactory.TopLeft((RectTransform)collectButton.transform, W - 200f, 402f, 196f, 36f);
        }

        void Pick(int bout, int side)
        {
            var bouts = OtherBouts();
            if (bout >= bouts.Count) return;
            pick = side == 0 ? bouts[bout].a : bouts[bout].b;
            other = side == 0 ? bouts[bout].b : bouts[bout].a;
            Refresh();
        }

        void Place()
        {
            if (pick < 0) { Core.UIMessageEvent.Warn("Pick a fighter first."); return; }
            string why = TournamentBetting.Place(pick, other, stake);
            if (!string.IsNullOrEmpty(why)) Core.UIMessageEvent.Warn(why);
            pick = other = -1;
            Refresh();
        }

        /// <summary>The bouts of the round you fight next, without yours.</summary>
        static System.Collections.Generic.List<(int a, int b)> OtherBouts()
        {
            var list = new System.Collections.Generic.List<(int, int)>();
            int r = TournamentBetting.OpenRound; if (r < 0) return list;
            foreach (var b in TournamentBracket.Bouts(r, TournamentBetting.Seed)) if (b.a != TournamentBracket.Hero && b.b != TournamentBracket.Hero) list.Add(b);
            return list;
        }

        protected override void Refresh()
        {
            if (header == null) return;
            int r = TournamentBetting.OpenRound;
            string[] roundName = { "Round one", "The quarter-finals", "The semi-finals" };
            header.text = r < 0 ? "The booth takes bets on Ruler's Day's second day, between your bouts. Come back then."
                                : roundName[r] + ": pick a fighter in one of the other bouts. Paid when the round has been fought, less the city's tenth.";
            var bouts = OtherBouts();
            for (int i = 0; i < 8; i++)
            {
                bool shown = i < bouts.Count && !TournamentBetting.HasBet;
                pickA[i].gameObject.SetActive(shown); pickB[i].gameObject.SetActive(shown);
                if (!shown) continue;
                var (a, b) = bouts[i];
                labelA[i].text = Mark(a) + TournamentBracket.Names[a] + "  ·  " + TournamentBracket.Odds(a, b).ToString("0.0");
                labelB[i].text = Mark(b) + TournamentBracket.Names[b] + "  ·  " + TournamentBracket.Odds(b, a).ToString("0.0");
            }
            bool canBet = r >= 0 && !TournamentBetting.HasBet;
            for (int i = 0; i < 4; i++) { stakeButtons[i].gameObject.SetActive(canBet); stakeButtons[i].GetComponentInChildren<Text>().text = (TournamentBetting.Stakes[i] == stake ? "> " : "") + TournamentBetting.Stakes[i] + " g"; }
            placeButton.gameObject.SetActive(canBet);
            if (TournamentBetting.HasBet)
                slip.text = "Your slip: " + TournamentBetting.BetStake + " g on " + TournamentBracket.Names[TournamentBetting.BetPick] + " at " + TournamentBracket.Odds(TournamentBetting.BetPick, TournamentBetting.BetOther).ToString("0.0") + "." +
                            (TournamentBetting.BetDecided ? "  <color=#B8D890>The bout has been fought.</color>" : "  <i>Not fought yet.</i>");
            else slip.text = pick >= 0 ? "On " + TournamentBracket.Names[pick] + ", " + stake + " g." : "";
            collectButton.gameObject.SetActive(TournamentBetting.BetDecided);
        }

        string Mark(int f) => f == pick ? "> " : "";
    }
}
