using System.Collections.Generic;

namespace Ashvale.Dialogue
{
    /// <summary>
    /// What the dialogue needs from the game: flags, gold, items, quests, stats. Implemented by the hero
    /// bridge at runtime and by a fake in tests.
    /// </summary>
    public interface IDialogueWorld
    {
        bool HasFlag(string flag);
        void SetFlag(string flag, bool on);
        int Gold { get; }
        bool SpendGold(int amount);
        void GiveGold(int amount);
        int ItemCount(string itemId);
        bool GiveItem(string itemId, int count);
        bool TakeItem(string itemId, int count);
        int QuestState(string questId);
        void StartQuest(string questId);
        void CompleteQuest(string questId);
        void OpenService(string serviceId);
        void GiveXp(int amount);
        float Luck { get; }
    }

    /// <summary>
    /// Walks a <see cref="DialogueGraph"/>: picks the entry node, filters choices by their conditions and
    /// applies effects exactly once per transition. Plain C#, unit-tested.
    /// </summary>
    public class DialogueRunner
    {
        readonly IDialogueWorld world;
        readonly List<DialogueChoice> available = new List<DialogueChoice>(4);

        public DialogueGraph Graph { get; private set; }
        public DialogueNode Node { get; private set; }
        public bool IsActive => Node != null;
        /// <summary>Choices the player may pick right now (conditions already applied).</summary>
        public IReadOnlyList<DialogueChoice> Choices => available;
        /// <summary>Set when a choice asked to open a shop/service window: the UI closes the talk and opens it.</summary>
        public string RequestedService { get; private set; }
        /// <summary>Set when a choice asked for a story cutscene: the UI closes the talk and plays it.</summary>
        public string RequestedCutscene { get; set; }
        /// <summary>
        /// The service this NPC runs (shop, smithy, inn). Every node then also offers "Let's do business",
        /// so a quest conversation never hides the shop.
        /// </summary>
        public string ServiceId { get; set; }
        DialogueChoice tradeChoice, byeChoice;

        /// <summary>
        /// Who's talking, when they may also be asked about the way and the news (the user, 2026-11-01: people in every
        /// town talk about your quests and where to find someone, and pass on rumours). Null: not offered. The answers
        /// come from <see cref="FolkAnswer"/> (key "next" or "news", the speaker's id).
        /// </summary>
        public string Folk { get; set; }
        public static System.Func<string, string, string> FolkAnswer { get; set; }
        const string FolkAsk = "@folk", FolkNext = "@folk:next", FolkNews = "@folk:news";
        DialogueNode folkReturn;

        DialogueNode FolkNode(string id)
        {
            DialogueChoice C(string text, string next) => new DialogueChoice { text = text, next = next };
            string back = folkReturn != null ? folkReturn.id : null;
            switch (id)
            {
                case FolkAsk:
                    return new DialogueNode { id = FolkAsk, line = "Hm? What is it?", choices = new[] { C("Where should I go next?", FolkNext), C("Heard any news?", FolkNews), C("Never mind.", back) } };
                case FolkNext:
                case FolkNews:
                    string line = FolkAnswer != null ? FolkAnswer(id == FolkNext ? "next" : "news", Folk) : null;
                    return new DialogueNode { id = id, line = string.IsNullOrEmpty(line) ? "Can't help you there." : line, choices = new[] { C("One more thing...", FolkAsk), C("Thanks.", null) } };
            }
            return null;
        }

        public DialogueRunner(IDialogueWorld world) { this.world = world; }

        /// <summary>
        /// May this quest be started now (its earlier quests turned in, its story flag set)? Null = always.
        /// A node or choice that would start a quest the story hasn't reached yet is skipped.
        /// </summary>
        public static System.Func<string, bool> QuestGate { get; set; }

        static bool StartsBlockedQuest(DialogueEffect[] effects)
        {
            if (QuestGate == null || effects == null) return false;
            foreach (var e in effects) if (e.kind == EffectKind.StartQuest && !QuestGate(e.key)) return true;
            return false;
        }

        static bool OffersBlockedQuest(DialogueNode n)
        {
            if (QuestGate == null || n.choices == null) return false;
            foreach (var c in n.choices) if (c != null && StartsBlockedQuest(c.effects)) return true;
            return StartsBlockedQuest(n.onEnter);
        }

        /// <summary>Start the graph at its first entry node whose conditions pass. False if none.</summary>
        public bool Start(DialogueGraph graph)
        {
            Graph = graph;
            RequestedService = null;
            RequestedCutscene = null;
            Node = null;
            if (graph == null || graph.nodes == null) return false;
            foreach (var n in graph.nodes)
                if (n != null && n.entry && Passes(n.entryConditions) && !OffersBlockedQuest(n)) { Enter(n); return true; }
            return false;
        }

        void Enter(DialogueNode n)
        {
            Node = n;
            Apply(n.onEnter);
            available.Clear();
            if (n.choices != null)
                foreach (var c in n.choices)
                    if (c != null && Passes(c.conditions) && !StartsBlockedQuest(c.effects) && available.Count < 3) available.Add(c);
            // the way and the news: one more choice where the talk can end anyway (never in the middle of a story beat)
            bool folkNode = n.id != null && n.id.StartsWith(FolkAsk);
            if (!folkNode && !string.IsNullOrEmpty(Folk) && FolkAnswer != null && available.Count < 3)
            {
                bool canEnd = available.Count == 0;
                foreach (var c in available) if (string.IsNullOrEmpty(c.next)) canEnd = true;
                if (canEnd || n.entry)
                {
                    bool wasEmpty = available.Count == 0;
                    folkReturn = n; available.Add(new DialogueChoice { text = "Something else...", next = FolkAsk });
                    if (wasEmpty) { if (byeChoice == null) byeChoice = new DialogueChoice { text = "Farewell.", next = null }; available.Add(byeChoice); }
                }
            }
            if (!string.IsNullOrEmpty(ServiceId))
            {
                foreach (var c in available)
                    if (c.effects != null) foreach (var e in c.effects) if (e.kind == EffectKind.OpenService) return;
                bool wasEmpty = available.Count == 0;
                if (tradeChoice == null || tradeChoice.effects[0].key != ServiceId)
                    tradeChoice = new DialogueChoice { text = "Let's do business.", next = null, effects = new[] { new DialogueEffect { kind = EffectKind.OpenService, key = ServiceId } } };
                available.Add(tradeChoice);
                if (wasEmpty)
                {
                    if (byeChoice == null) byeChoice = new DialogueChoice { text = "Farewell.", next = null };
                    available.Add(byeChoice);
                }
            }
        }

        /// <summary>Take the i-th available choice (or end the talk when there are none).</summary>
        public void Choose(int i)
        {
            if (Node == null) return;
            if (available.Count == 0) { End(); return; }
            if (i < 0 || i >= available.Count) return;
            var c = available[i];
            Apply(c.effects);
            var next = c.next != null && c.next.StartsWith(FolkAsk) ? FolkNode(c.next) : Graph.Find(c.next);
            if (next == null || !string.IsNullOrEmpty(RequestedService) || !string.IsNullOrEmpty(RequestedCutscene)) End();
            else Enter(next);
        }

        public void End()
        {
            Node = null;
            available.Clear();
        }

        public bool Passes(DialogueCondition[] conditions)
        {
            if (conditions == null) return true;
            foreach (var c in conditions) if (!Passes(c)) return false;
            return true;
        }

        bool Passes(DialogueCondition c)
        {
            switch (c.kind)
            {
                case ConditionKind.FlagSet: return world.HasFlag(c.key);
                case ConditionKind.FlagNotSet: return !world.HasFlag(c.key);
                case ConditionKind.GoldAtLeast: return world.Gold >= c.value;
                case ConditionKind.GoldBelow: return world.Gold < c.value;
                case ConditionKind.HasItem: return world.ItemCount(c.key) >= System.Math.Max(1, c.value);
                case ConditionKind.QuestState: return world.QuestState(c.key) == c.value;
                case ConditionKind.LuckAtLeast: return world.Luck >= c.value;
                default: return true;
            }
        }

        void Apply(DialogueEffect[] effects)
        {
            if (effects == null) return;
            foreach (var e in effects)
            {
                switch (e.kind)
                {
                    case EffectKind.SetFlag: world.SetFlag(e.key, true); break;
                    case EffectKind.ClearFlag: world.SetFlag(e.key, false); break;
                    case EffectKind.SpendGold: world.SpendGold(e.value); break;
                    case EffectKind.GiveGold: world.GiveGold(e.value); break;
                    case EffectKind.GiveItem: world.GiveItem(e.key, System.Math.Max(1, e.value)); break;
                    case EffectKind.TakeItem: world.TakeItem(e.key, System.Math.Max(1, e.value)); break;
                    case EffectKind.OpenService: RequestedService = e.key; world.OpenService(e.key); break;
                    case EffectKind.StartQuest: world.StartQuest(e.key); break;
                    case EffectKind.CompleteQuest: world.CompleteQuest(e.key); break;
                    case EffectKind.GiveXp: world.GiveXp(e.value); break;
                    case EffectKind.PlayCutscene: RequestedCutscene = e.key; break;
                    case EffectKind.Custom: DialogueActions.Run(e.key); break;
                }
            }
        }
    }
}
