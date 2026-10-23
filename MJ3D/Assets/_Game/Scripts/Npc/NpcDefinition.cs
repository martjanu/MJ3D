using System;
using Ashvale.Dialogue;
using UnityEngine;

namespace Ashvale.Npc
{
    /// <summary>One block of an NPC's day: from <see cref="startHour"/> they stand at the named spot.</summary>
    [Serializable]
    public struct ScheduleEntry
    {
        [Range(0f, 24f)] public float startHour;
        [Tooltip("Name of an NpcSpot in the town scene (e.g. 'smith_counter', 'tavern_1', 'home_2').")]
        public string spot;
        [Tooltip("Shown in dialogue window as what they are doing ('working', 'at the tavern').")]
        public string activity;
    }

    /// <summary>A villager: name, look, personality notes, daily schedule and conversation.</summary>
    [CreateAssetMenu(fileName = "Npc", menuName = "Ashvale/NPC")]
    public class NpcDefinition : ScriptableObject
    {
        public string id = "npc_id";
        public string displayName = "Villager";
        [TextArea(1, 3)] public string title;
        [TextArea(2, 5)] public string personality;
        public Color bodyColor = new Color(0.7f, 0.6f, 0.5f);
        [Range(0.8f, 1.3f)] public float height = 1f;
        [Tooltip("A model of their own instead of the villager visual (Ezra in his chains).")]
        public GameObject visualPrefab;
        public DialogueGraph dialogue;
        [Tooltip("Sorted by startHour. The last entry wraps past midnight.")]
        public ScheduleEntry[] schedule;
        [Tooltip("Shop/service this keeper runs; its counter is closed while they are away.")]
        public string runsService;
        [Tooltip("Only lives in town once this story flag is set (empty = always).")]
        public string appearsWithFlag;
        [Tooltip("Leaves town for good once this story flag is set (empty = never).")]
        public string goneWithFlag;

        public bool PresentNow(Dialogue.StoryFlags flags)
        {
            if (!string.IsNullOrEmpty(appearsWithFlag) && (flags == null || !flags.Has(appearsWithFlag))) return false;
            if (!string.IsNullOrEmpty(goneWithFlag) && flags != null && flags.Has(goneWithFlag)) return false;
            return true;
        }

        /// <summary>The schedule entry in force at <paramref name="hour"/> (wraps around midnight).</summary>
        public ScheduleEntry Current(float hour)
        {
            if (schedule == null || schedule.Length == 0) return default;
            var best = schedule[schedule.Length - 1];
            foreach (var e in schedule) if (hour >= e.startHour) best = e;
            return best;
        }
    }
}
