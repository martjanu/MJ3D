using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Quests;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter 1 quests (4 main + 6 side) and the dialogue branches that offer, track and turn them in.
    /// Run after Build Residents (it edits the residents' dialogue graphs). Menu: Ashvale / Build Quests.
    /// </summary>
    public static class QuestsBuilder
    {
        const string Dir = "Assets/_Game/Data/Quests";

        // quest ids
        public const string M1 = "q_main_first_descent", M2 = "q_main_bones", M3 = "q_main_deeper", M4 = "q_main_queen";
        public const string S1 = "q_side_rats", S2 = "q_side_silk", S3 = "q_side_ectoplasm", S4 = "q_side_lantern",
                            S5 = "q_side_shiny", S6 = "q_side_fennick";
        public const string BossId = "enemy_spider_queen";

        [MenuItem("Ashvale/Build Quests")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/_Game/Data", "Quests");
            var list = new List<QuestDefinition>();

            // ---------------- main ----------------
            list.Add(Quest(M1, "First Descent", true, "Brannoc",
                "Brannoc wants proof you can survive the first floor of Mossfang Hollow: clear out the rats and come back up alive.",
                "Report to Brannoc at the guild.", null, StoryFlags.Registered,
                Rw(40, 40, 30, null, 0),
                Obj(ObjectiveKind.Kill, "enemy_giant_rat", 8, "Kill giant rats on the first floors"),
                Obj(ObjectiveKind.ReachFloor, "", 1, "Enter Mossfang Hollow")));

            list.Add(Quest(M2, "Bones That Walk", true, "Brannoc",
                "The dead are walking on the second floor. Brannoc needs to know how many, and whether something is leading them. Bring back bones as proof.",
                "Report to Brannoc at the guild.", M1, null,
                Rw(80, 90, 35, "item_minor_health_potion", 2),
                Obj(ObjectiveKind.Kill, "enemy_skeleton_warrior", 6, "Destroy skeleton warriors"),
                Obj(ObjectiveKind.Collect, "item_bones", 5, "Bring Brannoc bones")));

            list.Add(Quest(M3, "The Breathing Wall", true, "Brannoc",
                "Fennick spoke of webs on the fourth floor and something breathing behind the wall. Brannoc wants eyes on it: reach the fourth floor and come back.",
                "Report to Brannoc at the guild.", M2, null,
                Rw(120, 150, 35, "item_scroll_teleport", 2),
                Obj(ObjectiveKind.ReachFloor, "", 4, "Reach the fourth floor of the Hollow"),
                Obj(ObjectiveKind.Kill, "enemy_ghost", 3, "Lay ghosts to rest")));

            list.Add(Quest(M4, "The Queen Below", true, "Brannoc",
                "Twenty years ago the guild sealed the fifth floor on a nest. The seal is failing. Go down and end it: kill the Giant Spider Queen.",
                "Return to Brannoc. Ashvale will want to hear it.", M3, null,
                Rw(300, 400, 60, null, 0),
                Obj(ObjectiveKind.KillBoss, BossId, 1, "Kill the Giant Spider Queen")));
            list[list.Count - 1].endsChapter = true;

            // ---------------- side ----------------
            list.Add(Quest(S1, "Rats in the Barn", false, "Hobb",
                "Hobb's barn is overrun with rats that come up from the hill at night. Thin them out below and he'll pay.",
                "Tell Hobb at the farm.", null, StoryFlags.Registered,
                Rw(30, 25, 10, "item_bread", 3),
                Obj(ObjectiveKind.Kill, "enemy_giant_rat", 12, "Kill giant rats")));

            list.Add(Quest(S2, "Spider Silk", false, "Odo",
                "Odo pays well for spider silk; the weavers in the next town can't get enough. The spiders live on the lower floors.",
                "Bring the silk to Odo.", M2, null,
                Rw(90, 60, 15, null, 0),
                Obj(ObjectiveKind.Collect, "item_spider_silk", 5, "Collect spider silk")));

            list.Add(Quest(S3, "A Jar of Light", false, "Selwyn",
                "Selwyn needs ectoplasm for a potion he refuses to describe. Ghosts leave it behind when they finally rest.",
                "Bring the ectoplasm to Selwyn.", M2, null,
                Rw(70, 50, 15, "item_minor_mana_potion", 2),
                Obj(ObjectiveKind.Collect, "item_ectoplasm", 3, "Collect ectoplasm")));

            list.Add(Quest(S4, "Bones to Rest", false, "Sister Elowen",
                "Sister Elowen asks you to lay the restless dead to rest and bring their bones to the chapel so she can bless them.",
                "Bring the bones to Sister Elowen.", null, StoryFlags.Registered,
                Rw(25, 40, 15, "item_regen_draught", 1),
                Obj(ObjectiveKind.Collect, "item_bones", 6, "Bring bones to the chapel")));

            list.Add(Quest(S5, "Something Shiny", false, "Pip",
                "Pip wants to see something from the dungeon. Any ring or amulet will do; Garrick will pretend not to look.",
                "Show Pip at the smithy.", null, StoryFlags.Registered,
                Rw(20, 30, 10, null, 0),
                Obj(ObjectiveKind.Collect, "item_copper_ring", 1, "Bring Pip a copper ring")));

            list.Add(Quest(S6, "Fennick's Wager", false, "Old Fennick",
                "Fennick bets you can't reach the third floor and come back to buy him a drink. He's lost that bet before.",
                "Buy Fennick his drink (tell him at the tavern).", null, StoryFlags.Registered,
                Rw(0, 60, 15, "item_stamina_tonic", 2),
                Obj(ObjectiveKind.ReachFloor, "", 3, "Reach the third floor")));

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var so = new SerializedObject(db);
            var arr = so.FindProperty("quests");
            arr.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            WireDialogues();
            AssetDatabase.SaveAssets();
            Debug.Log("[Quests] " + list.Count + " quests built and dialogues wired.");
        }

        // ---------------- dialogue wiring ----------------

        static void WireDialogues()
        {
            // Brannoc: main chain replaces his "met" / "registered" entries.
            var b = Dlg("brannoc");
            var nodes = new List<DialogueNode>();
            nodes.Add(TurnIn(M4, "You... killed her. Twenty years I've waited to hear that. Ashvale is yours, {name}. The road south opens when you're ready to leave us; until then, there's always more Hollow.", 1));
            nodes.Add(Active(M4, "She's down there. Fire, {name}. Lots of it. Come back."));
            nodes.Add(Offer(M4, "Fennick was right. It's a nest, and she's awake. The guild sealed her in; the guild sends you to finish it. Kill the Giant Spider Queen on the fifth floor.",
                "I'll end it.", "Give me time to prepare.", M3));
            nodes.Add(TurnIn(M3, "Webs. Breathing. So it's true. Here, take these scrolls; you'll want a fast way out. Rest, then come see me. I have one more job and I don't like it.", 1));
            nodes.Add(Active(M3, "Fourth floor. Eyes open, feet quiet. Lay the ghosts down on the way; Holy Light or Spirit Bolt, nothing else touches them."));
            nodes.Add(Offer(M3, "Fennick says there are webs on the fourth floor and something breathing behind the wall. Fennick is drunk, but Fennick was there. Go to the fourth floor. Look. Come back.",
                "I'll go.", "Not yet.", M2));
            nodes.Add(TurnIn(M2, "Six of them, and the bones to prove it. Something is leading them. We'll find out what. Potions, on the guild. Don't waste them.", 1));
            nodes.Add(Active(M2, "Second floor. Skeleton warriors, six of them, and bring me five bones. Holy magic puts them down fastest."));
            nodes.Add(Offer(M2, "The dead walk on the second floor. I want six of them put down and bones brought back so Lira can file a report nobody will read. You up for it?",
                "I'm up for it.", "Let me rest first.", M1));
            nodes.Add(TurnIn(M1, "Eight rats and you're standing. Good. Forty gold. Now the real work starts.", 1));
            nodes.Add(Active(M1, "First floor. Eight rats. You're not back until you're back."));
            nodes.Add(Offer(M1, "So you're the new one. Lira says you paid. The Hollow doesn't care about receipts. First job: go down, kill eight rats on the first floor, come back up. That's how we learn if you're worth the ink.",
                "I'll do it.", "Give me a moment.", null));
            nodes.Add(Node("start", true, null, "You're not registered. I don't talk business with tourists. Lira. Desk. Twenty gold.", Choice("Understood.", "")));
            // keep the "advice"/"leg" lore reachable from Active nodes
            foreach (var n in nodes) if (n.id.StartsWith("active_")) n.choices = new[] { Choice("Any advice?", "advice"), Choice("On my way.", "") };
            nodes.Add(Node("advice", false, null, "Three things. Rats come in packs: hit the group, not the rat. Bones walk because something keeps them walking. And when your food bar is low, you're already losing. Eat first.", Choice("Noted.", "")));
            b.nodes = nodes.ToArray();
            // Offers need registration
            foreach (var n in b.nodes) if (n.id.StartsWith("offer_") || n.id.StartsWith("active_") || n.id.StartsWith("turnin_")) n.entryConditions = Append(n.entryConditions, Cond(ConditionKind.FlagSet, StoryFlags.Registered));
            EditorUtility.SetDirty(b);

            SideQuest("hobb", S1, "Rats. In my barn. Big as cats. They come up from the hill. You're the guild hand? Kill a dozen down there and I'll pay, and there's bread in it.",
                "A dozen rats. Done.", "Not my problem.", "Rats still in my barn. A dozen, I said.", "A dozen fewer rats! Here, thirty gold, and bread from this morning. Bless you.");
            SideQuest("odo", S2, "Spider silk, friend. The weavers two towns over pay a fortune and the spiders down below make it for free. Five bundles and I'll make it worth your while.",
                "I'll bring silk.", "Spiders? No thanks.", "Silk, friend. Five bundles. The spiders won't miss it.", "Silk! Real silk! Ninety gold, and I won't even haggle. Much.");
            SideQuest("selwyn", S3, "Ectoplasm. Three jars... well, three handfuls. Ghosts leave it when they, hm, stop. Don't ask what the potion is for. It's for a friend.",
                "Three handfuls of ectoplasm.", "I'd rather not know.", "Ectoplasm, yes? Three. Ghosts. Holy Light. You know.", "Marvellous. Seventy gold and two mana potions. The friend thanks you. The friend is me.");
            SideQuest("elowen", S4, "The bones you find down there were people. Bring me six and I will bless them, and they will not walk again. Please.",
                "I'll bring them.", "I can't promise that.", "Have you found their bones? Six, and I will do the rest.", "Rest now, all of you. Thank you, {name}. Take this draught; the chapel brews it for the sick.");
            SideQuest("pip", S5, "If you find anything shiny down there, a ring, an amulet, anything, bring it and show me! I'll give you... twenty gold. I've been saving.",
                "I'll find you something shiny.", "Keep your savings.", "Anything shiny yet? A ring? Even a bent one?", "A RING. A real one from the real dungeon. Twenty gold, every coin I have. Worth it.");
            SideQuest("fennick", S6, "Bet you can't reach the third floor and come back to buy me a drink. Everyone who took that bet is dead or drinking with me. Sixty... no, I'll give you tonics. I'm not made of gold.",
                "You're on.", "I don't gamble.", "Third floor. Then a drink. I'll be here. I'm always here.", "Third floor, and back! Marta, a drink for the... fine, I'll buy my own. Here, tonics. Told you I'm not made of gold.");
        }

        /// <summary>Insert offer / active / turn-in entries at the top of an NPC's graph (above their plain greeting).</summary>
        static void SideQuest(string npc, string questId, string offerLine, string yes, string no, string activeLine, string doneLine)
        {
            var g = Dlg(npc);
            var kept = new List<DialogueNode>();
            foreach (var n in g.nodes) if (!n.id.StartsWith("offer_") && !n.id.StartsWith("active_") && !n.id.StartsWith("turnin_") && !n.id.StartsWith("done_")) kept.Add(n);
            var list = new List<DialogueNode>();
            list.Add(TurnIn(questId, doneLine, 0));
            list.Add(Active(questId, activeLine));
            list.Add(Offer(questId, offerLine, yes, no, null));
            foreach (var n in list) n.entryConditions = Append(n.entryConditions, Cond(ConditionKind.FlagSet, StoryFlags.Registered));
            list.AddRange(kept);
            g.nodes = list.ToArray();
            EditorUtility.SetDirty(g);
        }

        static DialogueNode Offer(string questId, string line, string yes, string no, string requiresTurnedIn)
        {
            var conds = new List<DialogueCondition> { new DialogueCondition { kind = ConditionKind.QuestState, key = questId, value = (int)QuestState.Unavailable } };
            if (!string.IsNullOrEmpty(requiresTurnedIn)) conds.Add(new DialogueCondition { kind = ConditionKind.QuestState, key = requiresTurnedIn, value = (int)QuestState.TurnedIn });
            return new DialogueNode
            {
                id = "offer_" + questId, entry = true, entryConditions = conds.ToArray(), line = line,
                choices = new[] { Choice(yes, "", null, new DialogueEffect { kind = EffectKind.StartQuest, key = questId }), Choice(no, "") }
            };
        }

        static DialogueNode Active(string questId, string line) => new DialogueNode
        {
            id = "active_" + questId, entry = true,
            entryConditions = new[] { new DialogueCondition { kind = ConditionKind.QuestState, key = questId, value = (int)QuestState.Active } },
            line = line, choices = new[] { Choice("On my way.", "") }
        };

        /// <summary>Turn-in entry: shown when the quest is Complete; taking the choice completes it (rewards).</summary>
        static DialogueNode TurnIn(string questId, string line, int unused) => new DialogueNode
        {
            id = "turnin_" + questId, entry = true,
            entryConditions = new[] { new DialogueCondition { kind = ConditionKind.QuestState, key = questId, value = (int)QuestState.Complete } },
            line = line, onEnter = new[] { new DialogueEffect { kind = EffectKind.CompleteQuest, key = questId } },
            choices = new[] { Choice("Thank you.", "") }
        };

        static DialogueGraph Dlg(string id) => AssetDatabase.LoadAssetAtPath<DialogueGraph>("Assets/_Game/Data/Dialogues/dlg_" + id + ".asset");

        static DialogueCondition[] Append(DialogueCondition[] a, DialogueCondition[] b)
        {
            var l = new List<DialogueCondition>();
            if (a != null) l.AddRange(a);
            l.AddRange(b);
            return l.ToArray();
        }

        static QuestDefinition Quest(string id, string title, bool main, string giver, string desc, string hint, string requires, string requiresFlag, QuestReward reward, params QuestObjective[] objectives)
        {
            string path = Dir + "/" + id + ".asset";
            var q = AssetDatabase.LoadAssetAtPath<QuestDefinition>(path);
            if (q == null) { q = ScriptableObject.CreateInstance<QuestDefinition>(); AssetDatabase.CreateAsset(q, path); }
            q.id = id; q.title = title; q.main = main; q.giver = giver; q.description = desc; q.turnInHint = hint;
            q.requires = requires; q.requiresFlag = requiresFlag; q.reward = reward; q.objectives = objectives;
            EditorUtility.SetDirty(q);
            return q;
        }

        static QuestObjective Obj(ObjectiveKind kind, string key, int count, string text) => new QuestObjective { kind = kind, key = key, count = count, text = text };

        static QuestReward Rw(int gold, int xp, int rank, string itemId, int count)
        {
            var item = itemId != null ? AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Game/Data/Items/" + itemId + ".asset") : null;
            return new QuestReward { gold = gold, xp = xp, rankPoints = rank, item = item, itemCount = Mathf.Max(1, count) };
        }

        static DialogueNode Node(string id, bool entry, DialogueCondition[] conds, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = conds, line = line, choices = choices };
        static DialogueChoice Choice(string text, string next, DialogueCondition[] conditions = null, params DialogueEffect[] effects)
            => new DialogueChoice { text = text, next = next, conditions = conditions, effects = effects };
        static DialogueCondition[] Cond(ConditionKind kind, string key) => new[] { new DialogueCondition { kind = kind, key = key } };
    }
}
