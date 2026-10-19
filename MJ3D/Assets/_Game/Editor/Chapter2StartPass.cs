using System.Collections.Generic;
using Ashvale.Desert;
using Ashvale.Items;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>Adds the first quest of Chapter II ("Find Shelter": reach Sunwell) to the data and the database.</summary>
    public static class Chapter2StartPass
    {
        const string QuestDir = "Assets/_Game/Data/Quests";

        [MenuItem("Ashvale/Add Chapter II First Quest")]
        public static void Run()
        {
            string path = QuestDir + "/" + DesertManager.FindVillageQuest + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = DesertManager.FindVillageQuest;
            q.title = "Find Shelter";
            q.main = true;
            q.giver = "Yourself";
            q.description = "Sand in every direction and the sun climbing. You won't last long out here. Someone has piled stones into cairns — people pass this way. Follow them and find shelter before the heat finds you.";
            q.turnInHint = "You made it.";
            q.requires = null; q.requiresFlag = null; q.endsChapter = false;
            q.reward = new QuestReward { gold = 0, xp = 120, rankPoints = 0, item = null, itemCount = 1 };
            q.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Flag, key = "poi_village", count = 1, text = "Follow the stone cairns to a village" } };
            EditorUtility.SetDirty(q);

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var list = new List<QuestDefinition>(db.quests ?? new QuestDefinition[0]);
                if (!list.Contains(q)) { list.Add(q); db.quests = list.ToArray(); EditorUtility.SetDirty(db); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Chapter2StartPass] " + q.id + " ready, database has " + (db != null ? db.quests.Length : 0) + " quests.");
        }
    }
}
