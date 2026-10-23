using System;
using UnityEngine;

namespace Ashvale.Dialogue
{
    /// <summary>What a choice checks before it is offered (all conditions must pass).</summary>
    public enum ConditionKind
    {
        /// <summary>Flag is set.</summary>
        FlagSet,
        /// <summary>Flag is not set.</summary>
        FlagNotSet,
        /// <summary>Hero has at least this much gold.</summary>
        GoldAtLeast,
        /// <summary>Hero has less than this much gold.</summary>
        GoldBelow,
        /// <summary>Hero has at least N of the item.</summary>
        HasItem,
        /// <summary>Quest state check (quests step): value = state index.</summary>
        QuestState,
        /// <summary>Hero's Luck is at least the value (extra dialogue options). (Was Charisma: same slot.)</summary>
        LuckAtLeast
    }

    /// <summary>What happens when a choice is taken (applied once, in order).</summary>
    public enum EffectKind
    {
        SetFlag,
        ClearFlag,
        /// <summary>Take gold (the choice is only offered if the hero has it).</summary>
        SpendGold,
        GiveGold,
        GiveItem,
        TakeItem,
        /// <summary>Open a shop / service window (text = service id).</summary>
        OpenService,
        StartQuest,
        CompleteQuest,
        /// <summary>XP reward.</summary>
        GiveXp,
        /// <summary>Close the talk and play a story cutscene (key = cutscene id).</summary>
        PlayCutscene,
        /// <summary>Run a scripted action registered in <see cref="DialogueActions"/> (key = action id).</summary>
        Custom
    }

    /// <summary>Scripted dialogue effects (a catch that depends on the day's luck...): scenes register them by id.</summary>
    public static class DialogueActions
    {
        static readonly System.Collections.Generic.Dictionary<string, System.Action> actions = new System.Collections.Generic.Dictionary<string, System.Action>();
        public static void Register(string id, System.Action run) { if (!string.IsNullOrEmpty(id)) actions[id] = run; }
        public static void Unregister(string id) { if (id != null) actions.Remove(id); }
        public static void Run(string id) { if (id != null && actions.TryGetValue(id, out var a)) a?.Invoke(); }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => actions.Clear();
    }

    [Serializable]
    public struct DialogueCondition
    {
        public ConditionKind kind;
        [Tooltip("Flag name, item id or quest id depending on the kind.")]
        public string key;
        public int value;
    }

    [Serializable]
    public struct DialogueEffect
    {
        public EffectKind kind;
        [Tooltip("Flag name, item id, quest id or service id depending on the kind.")]
        public string key;
        public int value;
    }

    [Serializable]
    public class DialogueChoice
    {
        [TextArea(1, 3)] public string text = "...";
        [Tooltip("Node id to go to; empty = end the conversation.")]
        public string next;
        public DialogueCondition[] conditions;
        public DialogueEffect[] effects;
    }

    [Serializable]
    public class DialogueNode
    {
        [Tooltip("Unique within the graph. The graph starts at the first node whose conditions pass.")]
        public string id = "start";
        [Tooltip("Entry nodes are tried in order; the first whose conditions pass is where the talk starts. Non-entry nodes are only reached through choices.")]
        public bool entry;
        public DialogueCondition[] entryConditions;
        [TextArea(2, 6)] public string line = "...";
        [Tooltip("Up to 3. None = the conversation ends after the line ('Farewell' is added).")]
        public DialogueChoice[] choices;
        [Tooltip("Applied when the node is shown.")]
        public DialogueEffect[] onEnter;
    }

    /// <summary>
    /// One NPC's conversation: nodes with a line and 2–3 answers. Entry nodes are tried top to bottom, so
    /// put the most specific (quest active, registered…) first and the plain greeting last.
    /// </summary>
    [CreateAssetMenu(fileName = "Dialogue", menuName = "Ashvale/Dialogue Graph")]
    public class DialogueGraph : ScriptableObject
    {
        public string id = "dialogue_id";
        public DialogueNode[] nodes;

        public DialogueNode Find(string nodeId)
        {
            if (nodes == null || string.IsNullOrEmpty(nodeId)) return null;
            foreach (var n in nodes) if (n != null && n.id == nodeId) return n;
            return null;
        }
    }
}
