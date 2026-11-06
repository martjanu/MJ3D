using Ashvale.City;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// The Adventurers' Guild job board in Vellmark (<see cref="GuildJobs"/>): the current tier's four district jobs with their
    /// pay and the guild's cut, take one or collect its pay; your rank, how many jobs to the next, the levy owed; and the
    /// two notices everyone reads — Lord Vaelor's bounty and the Ruler's Day tournament. Made on first use (on the HUD).
    /// </summary>
    public class JobBoardWindow : GameWindow
    {
        const float W = 840f, RowH = 124f;   // big enough to read (the user, 2026-11-06: "the board must be bigger, the font is too small")
        const int Body = 19, Btn = 18;
        static JobBoardWindow instance;
        static bool openWhenReady;

        Text header, notices;
        Text[] rowText;
        Button[] rowButton;
        Text[] rowLabel;
        /// <summary>A C-tier job still in hand after the board moved on to B → A.</summary>
        GameObject leftoverRow;
        Text leftoverText, leftoverLabel;
        Button leftoverButton;
        const float LeftoverH = 60f;
        /// <summary>Ruler's Day: put your name on the tournament's lists (rank A).</summary>
        Button entryButton;

        protected override string WindowTitle => "Guild Job Board";
        protected override Vector2 Anchor => new Vector2(0.5f, 0.5f);
        protected override Vector2 Position => new Vector2(0f, 10f);
        protected override Vector2 Size => new Vector2(W + 28f, 70f + Mathf.Max(GuildJobs.TierC.Length, GuildJobs.TierB.Length) * (RowH + 6f) + LeftoverH + 290f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; openWhenReady = false; }

        public static void Show()
        {
            if (instance == null)
            {
                var hud = FindFirstObjectByType<HUD>();
                if (hud == null) return;
                instance = hud.gameObject.AddComponent<JobBoardWindow>();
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

        protected override void OnDestroy()
        {
            if (instance == this) instance = null;
            base.OnDestroy();
        }

        protected override void Update()
        {
            base.Update();
            if (IsOpen && Time.frameCount % 20 == 0) Refresh();
            // walked away from the board
            var hero = Player.Hero.Current;
            if (IsOpen && hero != null && GuildBoard.Current != null && Interaction.PlayerInteraction.Distance(hero.transform.position, GuildBoard.Current.transform.position) > GuildBoard.Current.InteractRange + 3f) Close();
        }

        protected override void Build(RectTransform content)
        {
            header = UIFactory.Text("Header", content, "", 22, MenuStyle.Gold, TextAnchor.UpperLeft);
            header.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFactory.TopLeft(header.rectTransform, 2f, 0f, W, 56f);
            int n = Mathf.Max(GuildJobs.TierC.Length, GuildJobs.TierB.Length);
            rowText = new Text[n]; rowButton = new Button[n]; rowLabel = new Text[n];
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                float y = 62f + i * (RowH + 6f);
                var bg = UIFactory.Image("Job " + i, content, new Color(0f, 0f, 0f, 0.35f));
                UIFactory.TopLeft(bg.rectTransform, 0f, y, W, RowH);
                rowText[i] = UIFactory.Text("Text", bg.transform, "", Body, new Color(0.9f, 0.86f, 0.78f), TextAnchor.UpperLeft);
                rowText[i].horizontalOverflow = HorizontalWrapMode.Wrap; rowText[i].supportRichText = true;
                UIFactory.TopLeft(rowText[i].rectTransform, 10f, 8f, W - 210f, RowH - 12f);
                rowButton[i] = UIFactory.Button("Act", bg.transform, "", Btn, () => Act(idx));
                UIFactory.TopLeft((RectTransform)rowButton[i].transform, W - 192f, (RowH - 50f) / 2f, 182f, 50f);
                rowLabel[i] = rowButton[i].GetComponentInChildren<Text>();
            }
            float ly = 62f + n * (RowH + 6f);
            var lbg = UIFactory.Image("Leftover Job", content, new Color(0f, 0f, 0f, 0.25f));
            UIFactory.TopLeft(lbg.rectTransform, 0f, ly, W, LeftoverH);
            leftoverRow = lbg.gameObject;
            leftoverText = UIFactory.Text("Text", lbg.transform, "", Body, new Color(0.85f, 0.8f, 0.72f), TextAnchor.MiddleLeft);
            leftoverText.horizontalOverflow = HorizontalWrapMode.Wrap; leftoverText.supportRichText = true;
            UIFactory.TopLeft(leftoverText.rectTransform, 10f, 2f, W - 210f, LeftoverH - 4f);
            leftoverButton = UIFactory.Button("Act", lbg.transform, "", Btn, ActLeftover);
            UIFactory.TopLeft((RectTransform)leftoverButton.transform, W - 192f, (LeftoverH - 46f) / 2f, 182f, 46f);
            leftoverLabel = leftoverButton.GetComponentInChildren<Text>();
            notices = UIFactory.Text("Notices", content, "", Body, new Color(0.8f, 0.76f, 0.68f), TextAnchor.UpperLeft);
            notices.horizontalOverflow = HorizontalWrapMode.Wrap; notices.supportRichText = true;
            UIFactory.TopLeft(notices.rectTransform, 2f, ly + LeftoverH + 8f, W - 260f, 240f);
            entryButton = UIFactory.Button("Enter the tournament", content, "Enter the tournament", Btn, EnterTournament);
            UIFactory.TopLeft((RectTransform)entryButton.transform, W - 250f, ly + LeftoverH + 50f, 246f, 50f);
        }

        void EnterTournament()
        {
            string why = RulersDay.Enter();
            if (!string.IsNullOrEmpty(why)) Core.UIMessageEvent.Warn(why);
            Refresh();
        }

        void ActLeftover()
        {
            var j = GuildJobs.Leftover();
            if (j.HasValue && GuildJobs.State(j.Value) == QuestState.Complete) GuildJobs.Collect(j.Value);
            Refresh();
        }

        void Act(int i)
        {
            var tier = GuildJobs.CurrentTier;
            if (i >= tier.Length) return;
            var j = tier[i];
            var st = GuildJobs.State(j);
            if (st == QuestState.Unavailable) GuildJobs.Take(j);
            else if (st == QuestState.Complete) GuildJobs.Collect(j);
            Refresh();
        }

        /// <summary>When Ruler's Day is, and whether you're on the lists.</summary>
        static string FestivalLine(GameSession s)
        {
            var phase = RulersDay.Current;
            if (phase == RulersDay.Phase.None) return "";
            int day1 = s.Flags.HasNumber(RulersDay.Day1Key) ? s.Flags.Number(RulersDay.Day1Key) : 0;
            int left = s.Clock != null ? day1 - s.Clock.Day : 0;
            string when = phase == RulersDay.Phase.Waiting ? (left == 1 ? "\n<i>Ruler's Day is tomorrow.</i>" : "\n<i>Ruler's Day in " + left + " days.</i>")
                        : phase == RulersDay.Phase.Day1 ? "\n<i>Ruler's Day: the festival is on. The Governor speaks in the Market Square at noon.</i>"
                        : phase == RulersDay.Phase.Day2 ? "\n<i>The tournament: rounds at 9, 13 and 19 bells. Report to the herald at the arena gate.</i>"
                        : "\n<i>The final: 15 bells, before the Governor's box.</i>";
            return when + (RulersDay.Entered ? "  <color=#B8D890>Your name is on the lists.</color>" : "");
        }

        protected override void Refresh()
        {
            if (header == null) return;
            var s = GameSession.Current; if (s == null) return;
            var tier = GuildJobs.CurrentTier;
            bool tierB = tier == GuildJobs.TierB;
            int done = GuildJobs.Done(tier);
            string gold = UIFactory.Hex(MenuStyle.Gold);
            string progress = !tierB ? (s.Flags.Has(GuildJobs.RankBFlag) ? "   ·   rank B earned" : "   ·   jobs done " + done + " of " + GuildJobs.TierSize + " for rank B")
                            : s.Flags.Has(GuildJobs.RankAFlag) ? "   ·   rank A earned: the tournament is open to you"
                            : "   ·   jobs done " + done + " of " + GuildJobs.TierSize + " for rank A (The Unbeaten must be one)";
            header.text = "Your rank: " + s.Quests.CurrentRank + progress +
                          (GuildJobs.Debt > 0 ? "\n<color=#E8A070>Levy owed to Vesna Crane: " + GuildJobs.Debt + " gold — no new jobs until it's paid.</color>" : "\nThe guild takes its cut of every pay.");
            header.supportRichText = true;
            for (int i = 0; i < rowText.Length; i++)
            {
                bool shown = i < tier.Length;
                rowText[i].transform.parent.gameObject.SetActive(shown);
                if (!shown) continue;
                var j = tier[i];
                var st = GuildJobs.State(j);
                string why = GuildJobs.CantTake(j);
                rowText[i].text = "<color=#" + gold + "><b>" + j.title + "</b></color>  ·  " + j.district + "\n" + j.blurb +
                                  "\n<i>Pay " + j.pay + " g, guild cut " + j.cut + " g: you get " + j.Net + " g.</i>" + (why != null && st == QuestState.Unavailable ? "  <color=#E8A070>" + why + "</color>" : "");
                rowLabel[i].text = st == QuestState.Unavailable ? "Take the job" : st == QuestState.Active ? "In progress" : st == QuestState.Complete ? "See Odile" : "Done";
                rowButton[i].interactable = st == QuestState.Unavailable && why == null;   // the pay comes from Odile Sparrow, not the board
            }
            var left = GuildJobs.Leftover();
            if (leftoverRow != null)
            {
                leftoverRow.SetActive(left.HasValue);
                if (left.HasValue)
                {
                    var lst = GuildJobs.State(left.Value);
                    leftoverText.text = "<i>Still in hand from rank C:</i> <b>" + left.Value.title + "</b> · " + left.Value.district + " · you get " + left.Value.Net + " g";
                    leftoverLabel.text = lst == QuestState.Complete ? "See Odile" : "In progress";
                    leftoverButton.interactable = false;
                }
            }
            notices.text = "<b>WANTED — LORD VAELOR MORNE.</b> Traitor, murderer, the last of the three. Alive: " + (s.Flags.Has(RulersDay.SpeechFlag) ? "20 000 gold (doubled by the Governor)" : "10 000 gold") + ". By order of the Governor.\n" +
                           "<b>RULER'S DAY TOURNAMENT</b> in the Arena. Rank A only. The winner becomes the city's only rank S. Entry " + Economy.CityTax.FeeLabel(RulersDay.EntryFee, RulersDay.EntryTax, Economy.CityTax.ArenaLevy) + "." + FestivalLine(s);
            bool canEnter = s.Flags.Has(GuildJobs.RankAFlag) && !RulersDay.Entered;
            entryButton.gameObject.SetActive(canEnter);
        }
    }
}
