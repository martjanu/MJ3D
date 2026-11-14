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
        [Tooltip("The giver's name as the log shows it, when 'giver' is an NPC id (filled by Ashvale > Quests > Fill Giver Names).")]
        public string giverName;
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

        /// <summary>Who the log names as the giver: never a raw NPC id (the user, 2026-11-14, with "npc_ch7_eelcatcher"
        /// running out of the quest's row). The name set for it; else whoever of that id is about; else nothing.</summary>
        public string GiverShown
        {
            get
            {
                if (!string.IsNullOrEmpty(giverName)) return giverName;
                if (string.IsNullOrEmpty(giver) || !giver.StartsWith("npc_")) return giver ?? "";
                foreach (var n in Npc.NpcBrain.All) if (n != null && n.Definition != null && n.Definition.id == giver) return n.DisplayName;
                return "";
            }
        }
    }
}
