using System;
using Ashvale.Items;
using UnityEngine;

namespace Ashvale.Quests
{
    public enum ObjectiveKind
    {
        /// <summary>Kill N enemies of the given id (any id if empty).</summary>
        Kill,
        /// <summary>Have N of an item at turn-in (the items are taken).</summary>
        Collect,
        /// <summary>Reach dungeon floor N.</summary>
        ReachFloor,
        /// <summary>Talk to an NPC (set by a dialogue effect: objective key = npc id).</summary>
        Talk,
        /// <summary>Kill the boss with this enemy id.</summary>
        KillBoss,
        /// <summary>Set by a story flag (dialogue, scripted event).</summary>
        Flag
    }

    [Serializable]
    public struct QuestObjective
    {
        public ObjectiveKind kind;
        [Tooltip("Enemy id, item id, npc id or flag depending on the kind.")]
        public string key;
        [Min(1)] public int count;
        [TextArea(1, 2)] public string text;
    }

    [Serializable]
    public struct QuestReward
    {
        [Min(0)] public int gold;
        [Min(0)] public int xp;
        [Tooltip("Rank progress toward the next adventurer rank.")]
        [Min(0)] public int rankPoints;
        public ItemDefinition item;
        [Min(1)] public int itemCount;
    }

    /// <summary>One quest: who gives it, what to do, what it pays. Main quests gate the story; side quests are optional.</summary>
    [CreateAssetMenu(fileName = "Quest", menuName = "Ashvale/Quest")]
    public class QuestDefinition : ScriptableObject
    {
        public string id = "quest_id";
        public string title = "Quest";
        [TextArea(2, 5)] public string description;
        public bool main;
        [Tooltip("NPC id who gives and takes the quest (for the log).")]
        public string giver;
        [Tooltip("Shown in the log when all objectives are done.")]
        public string turnInHint = "Return to the quest giver.";
        public QuestObjective[] objectives;
        public QuestReward reward;
        [Tooltip("Needs this quest turned in first (empty = none).")]
        public string requires;
        [Tooltip("Needs this story flag first (empty = none).")]
        public string requiresFlag;
        [Tooltip("Turning this quest in ends the chapter (ending screen, south gate opens).")]
        public bool endsChapter;
    }
}
