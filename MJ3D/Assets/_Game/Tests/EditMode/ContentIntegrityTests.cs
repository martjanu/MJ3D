using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.Quests;
using NUnit.Framework;
using UnityEditor;

namespace Ashvale.Tests
{
    /// <summary>
    /// Content wiring that no compiler checks: a dialogue choice that leads nowhere, a scripted action nobody
    /// registers, a quest flag nothing ever sets, an NPC whose schedule names a spot no scene has (they never appear —
    /// Old Nettie's bug). Scans the assets under Data, the scenes and the runtime scripts' text.
    /// </summary>
    public class ContentIntegrityTests
    {
        static string scriptText, sceneText, dataText;

        static string Read(string folder, string pattern)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var f in Directory.GetFiles(folder, pattern, SearchOption.AllDirectories)) sb.Append(File.ReadAllText(f)).Append('\n');
            return sb.ToString();
        }

        static string Scripts => scriptText ?? (scriptText = Read("Assets/_Game/Scripts", "*.cs"));
        static string Scenes => sceneText ?? (sceneText = Read("Assets/_Game/Scenes", "*.unity"));
        static string Data => dataText ?? (dataText = Read("Assets/_Game/Data", "*.asset"));

        static IEnumerable<T> All<T>() where T : UnityEngine.Object
        {
            foreach (var g in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Game/Data" }))
            {
                var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g));
                if (a != null) yield return a;
            }
        }

        /// <summary>A string written as a C# literal somewhere in the runtime scripts.</summary>
        static bool InScripts(string s) => Scripts.Contains("\"" + s + "\"");

        [Test]
        public void Dialogues_ChoicesLeadToRealNodes()
        {
            var problems = new List<string>();
            foreach (var g in All<DialogueGraph>())
            {
                if (g.nodes == null) continue;
                var ids = new HashSet<string>();
                foreach (var n in g.nodes) if (n != null) ids.Add(n.id);
                foreach (var n in g.nodes)
                {
                    if (n?.choices == null) continue;
                    foreach (var c in n.choices)
                        if (c != null && !string.IsNullOrEmpty(c.next) && !ids.Contains(c.next)) problems.Add(g.id + "/" + n.id + ": '" + c.text + "' → missing node '" + c.next + "'");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void Dialogues_CustomActionsExistInCode_AndQuestsExist()
        {
            var quests = new HashSet<string>();
            foreach (var q in All<QuestDefinition>()) quests.Add(q.id);
            var problems = new List<string>();
            foreach (var g in All<DialogueGraph>())
            {
                if (g.nodes == null) continue;
                foreach (var n in g.nodes)
                {
                    if (n == null) continue;
                    var effects = new List<DialogueEffect>();
                    if (n.onEnter != null) effects.AddRange(n.onEnter);
                    if (n.choices != null) foreach (var c in n.choices) if (c?.effects != null) effects.AddRange(c.effects);
                    foreach (var e in effects)
                    {
                        if (e.kind == EffectKind.Custom && !string.IsNullOrEmpty(e.key) && !InScripts(e.key) && !Scripts.Contains(e.key))
                            problems.Add(g.id + "/" + n.id + ": action '" + e.key + "' is not registered by any script");
                        if ((e.kind == EffectKind.StartQuest || e.kind == EffectKind.CompleteQuest) && !quests.Contains(e.key))
                            problems.Add(g.id + "/" + n.id + ": quest '" + e.key + "' does not exist");
                    }
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>A flag condition keyed by a quest id is a slip (it never matches, so FlagNotSet is always true): Elder
        /// Oshane's "not ready yet" node opened every talk early in Chapter II and hid her quests until this test.
        /// QuestState conditions must name a real quest.</summary>
        [Test]
        public void Dialogues_ConditionsUseTheRightKindOfKey()
        {
            var quests = new HashSet<string>();
            foreach (var q in All<QuestDefinition>()) quests.Add(q.id);
            var problems = new List<string>();
            void Check(DialogueGraph g, string where, DialogueCondition[] conds)
            {
                if (conds == null) return;
                foreach (var c in conds)
                {
                    if ((c.kind == ConditionKind.FlagSet || c.kind == ConditionKind.FlagNotSet) && quests.Contains(c.key))
                        problems.Add(g.id + "/" + where + ": " + c.kind + " on '" + c.key + "', which is a quest id (QuestState meant?)");
                    if (c.kind == ConditionKind.QuestState && !quests.Contains(c.key))
                        problems.Add(g.id + "/" + where + ": QuestState on unknown quest '" + c.key + "'");
                }
            }
            foreach (var g in All<DialogueGraph>())
            {
                if (g.nodes == null) continue;
                foreach (var n in g.nodes)
                {
                    if (n == null) continue;
                    Check(g, n.id, n.entryConditions);
                    if (n.choices != null) foreach (var c in n.choices) if (c != null) Check(g, n.id + " '" + c.text + "'", c.conditions);
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void QuestFlow_ListsNameRealQuests()
        {
            var quests = new HashSet<string>();
            foreach (var q in All<QuestDefinition>()) quests.Add(q.id);
            var problems = new List<string>();
            foreach (var id in QuestFlow.SelfHandIn) if (!quests.Contains(id)) problems.Add("SelfHandIn: " + id);
            foreach (var kv in QuestFlow.AutoNext) { if (!quests.Contains(kv.Key)) problems.Add("AutoNext: " + kv.Key); if (!quests.Contains(kv.Value)) problems.Add("AutoNext → " + kv.Value); }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void QuestFlagObjectives_AreSetSomewhere()
        {
            // a flag is "set somewhere" when a script names it, or a dialogue / other asset carries it (SetFlag effects)
            var problems = new List<string>();
            foreach (var q in All<QuestDefinition>())
            {
                if (q.objectives == null) continue;
                foreach (var o in q.objectives)
                {
                    if (o.kind != ObjectiveKind.Flag || string.IsNullOrEmpty(o.key)) continue;
                    if (Scripts.Contains(o.key)) continue;
                    int inData = Regex.Matches(Data, Regex.Escape(o.key)).Count;
                    // the quest asset itself names it once; anything more is a setter (a dialogue effect, a trigger…)
                    if (inData > 1 || Scenes.Contains(o.key)) continue;
                    if (ComposedAndBacked(o.key)) continue;
                    problems.Add(q.id + ": flag '" + o.key + "' is never set");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>Flags a script builds from a prefix ("poi_" + id, "c4_seal_" + key): the prefix is a literal followed
        /// by "+" in the scripts, and the rest must exist too — an id in a scene (a DesertPoi's id) or a literal in code.</summary>
        static bool ComposedAndBacked(string flag)
        {
            foreach (Match m in Regex.Matches(Scripts, "\"([a-z0-9_]+_)\"\\s*\\+"))
            {
                string prefix = m.Groups[1].Value;
                if (!flag.StartsWith(prefix) || flag.Length == prefix.Length) continue;
                string rest = flag.Substring(prefix.Length);
                if (Regex.IsMatch(Scenes, "id: " + Regex.Escape(rest) + "\\r?\\n") || InScripts(rest)) return true;
            }
            return false;
        }

        [Test]
        public void NpcSchedules_NameSpotsThatExist()
        {
            var problems = new List<string>();
            foreach (var d in All<NpcDefinition>())
            {
                if (d.schedule == null) continue;
                foreach (var e in d.schedule)
                {
                    if (string.IsNullOrEmpty(e.spot)) continue;
                    if (Scenes.Contains("id: " + e.spot + "\n") || Scenes.Contains("id: " + e.spot + "\r") || InScripts(e.spot)) continue;
                    problems.Add(d.id + ": spot '" + e.spot + "' (from " + e.startHour + " h) is in no scene");
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
