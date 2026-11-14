using Ashvale.Npc;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Fills every quest's <see cref="QuestDefinition.giverName"/> where its giver is an NPC id (the log showed the raw
    /// id: the user, 2026-11-14). Run after adding quests whose giver is an id: Ashvale > Quests > Fill Giver Names.
    /// </summary>
    public static class QuestGiverNames
    {
        [MenuItem("Ashvale/Quests/Fill Giver Names")]
        public static void Fill()
        {
            int set = 0, missing = 0;
            foreach (string g in AssetDatabase.FindAssets("t:QuestDefinition", new[] { "Assets/_Game/Data/Quests" }))
            {
                var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (q == null || string.IsNullOrEmpty(q.giver) || !q.giver.StartsWith("npc_")) continue;
                var npc = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/" + q.giver + ".asset");
                if (npc == null) { missing++; Debug.LogWarning("[Quests] no NPC asset for the giver of " + q.id + ": " + q.giver); continue; }
                if (q.giverName == npc.displayName) continue;
                q.giverName = npc.displayName; EditorUtility.SetDirty(q); set++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Quests] giver names: " + set + " set, " + missing + " without an NPC asset");
        }
    }
}
