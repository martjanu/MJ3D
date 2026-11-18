using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Mountain;
using Ashvale.Npc;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>Emberfall's chain of jobs (<see cref="EmberfallJobs"/>): the eight main quests and, in each giver's talk, the
    /// offer, the reminder and the hand-over.</summary>
    public static partial class GreyspineBuilder
    {
        static void MakeJobQuests()
        {
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            for (int i = 0; i < EmberfallJobs.Chain.Length; i++)
            {
                var j = EmberfallJobs.Chain[i];
                string id = EmberfallJobs.QuestId(i), path = "Assets/_Game/Data/Quests/" + id + ".asset";
                var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
                if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
                var item = db.FindItem(j.item);
                q.id = id; q.title = j.title; q.description = j.ask; q.main = true; q.giver = j.giver; q.turnInHint = "Bring it to " + Name(j.giver) + ".";
                q.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Collect, key = j.item, count = j.count, text = "Bring " + j.count + " " + (item != null ? item.displayName : j.item) } };
                q.reward = new QuestReward { gold = j.gold, xp = j.xp, itemCount = 1 };
                q.requires = i > 0 ? EmberfallJobs.QuestId(i - 1) : null; q.requiresFlag = null; q.endsChapter = false;
                EditorUtility.SetDirty(q);
                var so = new SerializedObject(db);
                var list = so.FindProperty("quests");
                bool there = false;
                for (int k = 0; k < list.arraySize; k++) if (list.GetArrayElementAtIndex(k).objectReferenceValue == q) there = true;
                if (!there) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = q; so.ApplyModifiedPropertiesWithoutUndo(); }
                // and the little one before it: go and speak with them
                string tid = EmberfallJobs.TalkId(i), tpath = "Assets/_Game/Data/Quests/" + tid + ".asset";
                var t = AssetDatabase.LoadAssetAtPath<QuestDefinition>(tpath);
                if (t == null) { t = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(t, tpath); }
                string who = EmberfallJobs.GiverName(j.giver);
                t.id = tid; t.title = "Speak with " + who; t.description = who + " in Emberfall has work for you, and pays for it."; t.main = true; t.giver = j.giver; t.turnInHint = "";
                t.objectives = new[] { new QuestObjective { kind = ObjectiveKind.Talk, key = j.giver, count = 1, text = "Talk to " + who } };
                t.reward = new QuestReward { itemCount = 1 }; t.requires = null; t.requiresFlag = null; t.endsChapter = false;
                EditorUtility.SetDirty(t);
                so = new SerializedObject(db); list = so.FindProperty("quests"); there = false;
                for (int k = 0; k < list.arraySize; k++) if (list.GetArrayElementAtIndex(k).objectReferenceValue == t) there = true;
                if (!there) { list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = t; so.ApplyModifiedPropertiesWithoutUndo(); }
            }
        }

        static string Name(string npc)
        {
            switch (npc)
            {
                case GreyspineStory.RefugeeANpc: return "Tomas"; case GreyspineStory.RefugeeBNpc: return "Agna"; case GreyspineStory.GerdNpc: return "Gerd";
                case GreyspineStory.OdranNpc: return "Odran"; case GreyspineStory.HildeNpc: return "Hilde"; case GreyspineStory.SefaNpc: return "Sefa";
                case GreyspineStory.IlvaneNpc: return "Master Ilvane"; default: return npc;
            }
        }

        /// <summary>Into each giver's greeting: "Need a hand?" (when the job before is handed in and this one isn't taken),
        /// "About the job..." while it's under way, and "I've brought it." when it's all in the pack.</summary>
        static void AddJobTalk(NpcDefinition[] defs)
        {
            int A = (int)QuestState.Active, Done = (int)QuestState.Complete, Free = (int)QuestState.Unavailable, In = (int)QuestState.TurnedIn;
            foreach (var def in defs)
            {
                var g = def != null ? def.dialogue : null;
                if (g == null || g.nodes == null) continue;
                DialogueNode hello = null; foreach (var n in g.nodes) if (n.entry && hello == null) hello = n;
                if (hello == null) continue;
                var nodes = new List<DialogueNode>(); foreach (var n in g.nodes) if (n.id == null || !n.id.StartsWith("job")) nodes.Add(n);
                var choices = new List<DialogueChoice>(); if (hello.choices != null) foreach (var c in hello.choices) if (c.next == null || !c.next.StartsWith("job")) choices.Add(c);
                var add = new List<DialogueChoice>();
                for (int i = 0; i < EmberfallJobs.Chain.Length; i++)
                {
                    var j = EmberfallJobs.Chain[i]; if (j.giver != def.id) continue;
                    string q = EmberfallJobs.QuestId(i), tag = "job" + (i + 1);
                    var offer = i == 0 ? new[] { C(ConditionKind.QuestState, q, Free) } : new[] { C(ConditionKind.QuestState, q, Free), C(ConditionKind.QuestState, EmberfallJobs.QuestId(i - 1), In) };
                    add.Add(Ch("Need a hand with anything?", tag + "_ask", offer));
                    add.Add(Ch("About the job: " + j.title + ".", tag + "_wait", new[] { C(ConditionKind.QuestState, q, A) }));
                    add.Add(Ch("I've brought it. (" + j.title + ")", tag + "_done", new[] { C(ConditionKind.QuestState, q, Done) }, E(EffectKind.CompleteQuest, q)));
                    nodes.Add(N(tag + "_ask", j.ask, false, null, Ch("I'll do it.", null, null, E(EffectKind.StartQuest, q)), Ch("Not now.", null)));
                    nodes.Add(N(tag + "_wait", j.wait, false, null, Ch("I'm on it.", null)));
                    nodes.Add(N(tag + "_done", j.done + " (" + j.gold + " g)", false, null, Ch("Glad to help.", null)));
                }
                if (add.Count == 0) continue;
                add.AddRange(choices);
                hello.choices = add.ToArray();
                g.nodes = nodes.ToArray();
                EditorUtility.SetDirty(g);
            }
        }
    }
}
