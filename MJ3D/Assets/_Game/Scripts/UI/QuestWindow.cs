using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;
using UnityEngine.UI;

namespace Ashvale.UI
{
    /// <summary>
    /// Quest log (J) in the Gilded Dusk style: rank and progress at the top, then active quests (main
    /// first) with their objectives, then finished ones. Hover an entry to read its description. Click an open quest
    /// to track it (again to stop): an arrow at the screen's edge then points the way (<see cref="QuestCompass"/>).
    /// </summary>
    public class QuestWindow : MonoBehaviour
    {
        const float W = 560f, H = 600f, X = 40f, ColW = W - 2f * X;

        RectTransform root;
        Text rank, body, empty;
        readonly System.Text.StringBuilder sb = new System.Text.StringBuilder();
        bool dirty = true;
        // one clickable block per open quest (click = track / stop tracking), the finished list in `body` under them
        readonly List<Image> blocks = new List<Image>();
        readonly List<Text> blockTexts = new List<Text>();
        readonly List<string> blockQuest = new List<string>();

        public static bool IsOpen { get; private set; }
        RectTransform scroll;

        void Start()
        {
            GameWindow.RegisterPanel(() => this != null && IsOpen, () => { if (this != null) Close(); });
            var canvas = MenuStyle.CreateCanvas("Quest Canvas", 25, transform);
            var win = UIFactory.Image("Quest Log", canvas.transform, MenuStyle.InkSolid, true);
            root = win.rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(0f, 0.5f);
            root.pivot = new Vector2(0f, 0.5f);
            root.sizeDelta = new Vector2(W, H);
            root.anchoredPosition = new Vector2(40f, 20f);
            MenuStyle.Frame(root, 0.55f, 7f);

            var title = MenuStyle.Label("Title", root, MenuStyle.Spaced("QUESTS"), MenuStyle.Display, 24, MenuStyle.Gold, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            MenuStyle.At(title, 0f, 24f, W, 36f);
            var close = UIFactory.Button("Close", root, "X", 16, Close);
            MenuStyle.At(close, W - 48f, 22f, 30f, 30f);
            rank = MenuStyle.Label("Rank", root, "", MenuStyle.Display, 15, MenuStyle.TextSoft, TextAnchor.MiddleCenter);
            MenuStyle.At(rank, 0f, 60f, W, 24f);
            MenuStyle.Ornament(root, X, 92f, ColW, MenuStyle.GoldLine);

            // the list scrolls (mouse wheel / gold bar) so long logs never spill out of the window
            scroll = UIScroll.Create(root, X, 108f, ColW + UIScroll.BarW + 8f, H - 136f);
            body = MenuStyle.Label("Body", scroll, "", MenuStyle.Body, 18, MenuStyle.TextBody, TextAnchor.UpperLeft);
            body.supportRichText = true;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.lineSpacing = 1.05f;
            MenuStyle.At(body, 0f, 0f, ColW, 10f);

            empty = MenuStyle.Label("Empty", root, "No quests yet. Talk to the people of Ashvale; work finds those who ask.", MenuStyle.BodyItalic, 18, MenuStyle.TextMuted, TextAnchor.UpperLeft);
            empty.horizontalOverflow = HorizontalWrapMode.Wrap;
            MenuStyle.At(empty, X, 108f, ColW, 60f);

            root.gameObject.SetActive(false);
        }

        void OnEnable() => EventBus.Subscribe<QuestUpdatedEvent>(OnQuest);
        void OnDisable() => EventBus.Unsubscribe<QuestUpdatedEvent>(OnQuest);

        void OnQuest(QuestUpdatedEvent e)
        {
            dirty = true;
            var q = e.quest;
            if (q == null) return;
            if (e.objective >= 0 && q.State == QuestState.Active)
            {
                var o = q.Def.objectives[e.objective];
                var l = GameSession.Current != null ? GameSession.Current.Quests : null;
                if (l != null) UIMessageEvent.Show(q.Def.title + ": " + o.text + "  " + l.Progress(q, e.objective) + " / " + QuestLog.Required(o), new Color(0.9f, 0.86f, 0.7f));
            }
            else if (e.objective < 0 && q.State == QuestState.Complete)
                UIMessageEvent.Show(q.Def.title + ": done. " + q.Def.turnInHint, new Color(0.95f, 0.85f, 0.55f));
        }

        void Update()
        {
            if (root == null) return;
            if (GameInput.QuestsPressed) { if (IsOpen) Close(); else Open(); }
            else if (IsOpen) GameWindow.HandleEsc();
            if (IsOpen && dirty) Refresh();
        }

        public void Open()
        {
            IsOpen = true;
            root.gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            root.gameObject.SetActive(false);
        }

        void Refresh()
        {
            dirty = false;
            var s = GameSession.Current;
            if (s == null) return;
            var l = s.Quests;
            rank.text = MenuStyle.Spaced("ADVENTURER RANK " + l.CurrentRank) + (l.PointsToNextRank > 0 ? "   ·   " + l.RankPoints + " / " + (l.RankPoints + l.PointsToNextRank) + " to rank " + (Rank)((int)l.CurrentRank + 1) : "")
                      + (l.PendingRankPoints > 0 ? "   ·   " + l.PendingRankPoints + " unverified" : "");

            var active = new List<QuestProgress>();
            var done = new List<QuestProgress>();
            foreach (var q in l.All) (q.State == QuestState.TurnedIn ? done : active).Add(q);
            active.Sort((a, b) => a.Def.main == b.Def.main ? string.CompareOrdinal(a.Def.title, b.Def.title) : (a.Def.main ? -1 : 1));
            // nothing on: say where the next work is (the user, 2026-11-01: always clear where the next quest is)
            bool vellmark = s.Flags.Has("chapter5_started") && !s.Flags.Has(Pit.PitStory.Started);
            string hint = vellmark && active.Count == 0 ? "<color=#" + UIFactory.Hex(MenuStyle.Gold) + "><b>Nothing on right now.</b></color>\nNext: " + NextLeadText() + ".\n\n" : "";
            empty.gameObject.SetActive(active.Count == 0 && done.Count == 0 && hint.Length == 0);

            float y = 0f;
            int used = 0;
            foreach (var q in active)
            {
                sb.Clear();
                bool tracked = City.QuestWaypoint.IsTracked(q.Def.id);
                sb.Append("<color=#").Append(UIFactory.Hex(MenuStyle.Gold)).Append("><b>").Append(q.Def.title).Append("</b></color>");
                sb.Append(tracked ? "  <color=#FFD040><b>◉ tracking</b></color>" : "  <color=#" + UIFactory.Hex(MenuStyle.TextMuted) + ">○ click to track</color>");
                sb.Append("  <color=#").Append(UIFactory.Hex(MenuStyle.TextMuted)).Append("><i>").Append(q.Def.main ? "main quest" : "side quest");
                string giverShown = q.Def.GiverShown;
                if (!string.IsNullOrEmpty(giverShown)) sb.Append(" · ").Append(giverShown);
                sb.Append("</i></color>\n");
                for (int i = 0; i < q.Counts.Length; i++)
                {
                    var o = q.Def.objectives[i];
                    bool ok = l.ObjectiveDone(q, i);
                    // (Chapter VII's tasks say what the next step is, as it changes)
                    sb.Append(ok ? "   <color=#8FD08F>✓</color>  " : "   ◆  ").Append(ok ? o.text : Wildwood.WildWay.StepNow(q.Def.id, o.text));
                    int req = QuestLog.Required(o);
                    if (req > 1 || o.kind == ObjectiveKind.Collect) sb.Append("  <color=#").Append(UIFactory.Hex(MenuStyle.TextMuted)).Append('>').Append(l.Progress(q, i)).Append(" / ").Append(req).Append("</color>");
                    sb.Append('\n');
                    // the old wood's main task, as the things still to be done there
                    var todo = ok ? null : Wildwood.WildWay.ToDoNow(q.Def.id);
                    if (todo != null)
                        foreach (var step in todo)
                            sb.Append(step.done ? "         <color=#8FD08F>✓  " : "         <color=#" + UIFactory.Hex(MenuStyle.TextSoft) + ">○  ").Append(step.text).Append("</color>\n");
                    // a "gather everything" objective spelled out as a to-do list
                    if (!ok && o.kind == ObjectiveKind.Flag && (o.key == Desert.TravelKitGate.OutfitFlag || o.key == Desert.Chapter2Story.ReadyFlag) && Player.Hero.Current != null)
                        foreach (var need in Desert.TravelKitGate.Checklist(Player.Hero.Current))
                            sb.Append(need.done ? "         <color=#8FD08F>✓  " : "         <color=#").Append(need.done ? "" : UIFactory.Hex(MenuStyle.TextSoft) + ">○  ").Append(need.text).Append("</color>\n");
                }
                if (q.State == QuestState.Complete) sb.Append("   <color=#").Append(UIFactory.Hex(MenuStyle.TextBright)).Append("><i>").Append(q.Def.turnInHint).Append("</i></color>\n");
                string reward = RewardText(q.Def);
                if (reward.Length > 0) sb.Append("   <color=#").Append(UIFactory.Hex(MenuStyle.TextMuted)).Append("><i>Reward: ").Append(reward).Append("</i></color>");
                y += Block(used++, q.Def.id, sb.ToString().TrimEnd('\n'), tracked, y) + 12f;
            }
            for (int i = used; i < blocks.Count; i++) blocks[i].gameObject.SetActive(false);
            sb.Clear();
            sb.Append(hint);
            if (done.Count > 0)
            {
                sb.Append("<color=#").Append(UIFactory.Hex(MenuStyle.TextMuted)).Append("><i>Finished</i></color>\n");
                foreach (var q in done) sb.Append("   <color=#").Append(UIFactory.Hex(MenuStyle.TextMuted)).Append(">✓  ").Append(q.Def.title).Append("</color>\n");
            }
            body.text = World.HeroEpithet.Fill(sb.ToString());   // the hero's pronoun and epithet tokens in quest text
            MenuStyle.At(body, 0f, y, ColW, 10f);
            float bodyH = done.Count > 0 || hint.Length > 0 ? body.preferredHeight + 12f : 0f;
            body.rectTransform.sizeDelta = new Vector2(ColW, Mathf.Max(10f, bodyH));
            UIScroll.SetHeight(scroll, Mathf.Max(10f, y + bodyH));
        }

        /// <summary>Lay out open quest block <paramref name="i"/> at <paramref name="y"/>; returns its height.</summary>
        float Block(int i, string questId, string text, bool tracked, float y)
        {
            while (blocks.Count <= i)
            {
                var bg = UIFactory.Image("Quest", scroll, Color.clear, true);
                var t = MenuStyle.Label("Text", bg.transform, "", MenuStyle.Body, 18, MenuStyle.TextBody, TextAnchor.UpperLeft);
                t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
                t.lineSpacing = 1.05f; t.raycastTarget = false;
                int idx = blocks.Count;
                var b = bg.gameObject.AddComponent<Button>(); b.targetGraphic = bg; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Toggle(idx));
                blocks.Add(bg); blockTexts.Add(t); blockQuest.Add(null);
            }
            var block = blocks[i]; var txt = blockTexts[i];
            blockQuest[i] = questId;
            block.gameObject.SetActive(true);
            block.color = tracked ? new Color(1f, 0.8f, 0.25f, 0.05f) : new Color(1f, 1f, 1f, 0.001f);   // (near-clear still takes the click)
            txt.text = text;
            MenuStyle.At(txt, 8f, 4f, ColW - 16f, 10f);
            float h = txt.preferredHeight + 8f;
            txt.rectTransform.sizeDelta = new Vector2(ColW - 16f, h);
            MenuStyle.At(block, 0f, y, ColW, h + 4f);
            return h + 4f;
        }

        void Toggle(int i)
        {
            if (i < 0 || i >= blockQuest.Count || string.IsNullOrEmpty(blockQuest[i])) return;
            string id = blockQuest[i];
            bool on = !City.QuestWaypoint.IsTracked(id);
            City.QuestWaypoint.SetTracked(id, on);
            dirty = true;
            if (!on) return;
            // say when the arrow can't show (yet)
            var s = GameSession.Current;
            QuestProgress q = null;
            if (s != null) foreach (var p in s.Quests.All) if (p.Def != null && p.Def.id == id) q = p;
            if (City.VellmarkManager.Current == null) UIMessageEvent.Show("Tracking. For now the way is shown only in Vellmark, with a map of the city.", new Color(0.9f, 0.85f, 0.6f));
            else if (!City.VellmarkChart.HeroHasMap()) UIMessageEvent.Show("Tracking. You need a map of Vellmark to see the way: Hob Pennywort sells them in the market square.", new Color(0.9f, 0.85f, 0.6f));
            else if (q == null || !City.QuestWaypoint.Where(q, out _, out _)) UIMessageEvent.Show("Tracking. Nobody here can say where that is yet.", new Color(0.9f, 0.85f, 0.6f));
        }

        static string NextLeadText() { City.VellmarkStory.NextLead(out string why); return why; }

        static string RewardText(QuestDefinition def)
        {
            var r = def.reward;
            var parts = new List<string>();
            if (r.gold > 0) parts.Add(r.gold + " gold");
            if (r.xp > 0) parts.Add(r.xp + " XP");
            if (r.item != null) parts.Add((r.itemCount > 1 ? r.itemCount + "× " : "") + r.item.displayName);
            if (r.rankPoints > 0) parts.Add(QuestLog.IsUnverified(def) ? "+" + r.rankPoints + " rank (recorded, no guild here)" : "+" + r.rankPoints + " rank");
            return string.Join("  ·  ", parts.ToArray());
        }
    }
}
