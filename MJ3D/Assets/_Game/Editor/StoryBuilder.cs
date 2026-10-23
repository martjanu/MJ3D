using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Npc;
using Ashvale.Quests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter I story layer, built on top of Build Residents + Build Quests (run those first, then this):
    /// the "Letter of Trust" before registration (Marta's flour, Garrick's inspection, Fennick's tale), the orb
    /// stages on Brannoc's turn-ins and the villagers' remarks about it, the stranger "Aldric" and his request,
    /// Fennick's rune cutscene, the romance with Elin or Lira (two favours and a date), and extra town quests.
    /// New residents Elin and Aldric are created and added to the Town scene with their spots.
    /// Idempotent: every node it adds has an id starting with "story_" and is replaced on a re-run.
    /// Menu: Ashvale / Build Story.
    /// </summary>
    public static class StoryBuilder
    {
        const string QuestDir = "Assets/_Game/Data/Quests", NpcDir = "Assets/_Game/Data/Npcs", DlgDir = "Assets/_Game/Data/Dialogues";

        public const string QTrust = "q_intro_trust", QStranger = "q_main_stranger";
        public const string QLove1 = "q_love_favour1", QLove2 = "q_love_favour2", QDate = "q_love_date";
        public const string QTobin = "q_side_tobin", QGarrick = "q_side_ore", QMarta = "q_side_herbs";

        const string Flour = "item_flour_sack", Letter = "item_letter_reference", Token = "item_garrick_token";
        const string TrustMarta = "trust_marta", TrustGarrick = "trust_garrick", TrustFennick = "trust_fennick", FlourTask = "flour_task";
        const string StrangerArrived = "stranger_arrived", StrangerHelped = "stranger_helped", RuneGiven = "rune_given";
        const string Orb1 = "orb_stage_1", Orb2 = "orb_stage_2";

        [MenuItem("Ashvale/Build Story")]
        public static void Build()
        {
            var quests = BuildQuests();
            var elin = BuildElin();
            var aldric = BuildAldric();
            WireLira();
            WireMarta();
            WireGarrick();
            WireFennick();
            WireBrannoc();
            WireTobin();
            WireOrbRemarks();

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var so = new SerializedObject(db);
            AppendUnique(so.FindProperty("quests"), quests.ToArray());
            AppendUnique(so.FindProperty("residents"), new Object[] { elin, aldric });
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            PatchTownScene(db);
            Debug.Log("[Story] story quests, Elin, Aldric and dialogue layers built.");
        }

        // ================================================================ quests

        static List<QuestDefinition> BuildQuests()
        {
            var l = new List<QuestDefinition>();
            l.Add(Quest(QTrust, "A Letter of Trust", true, "Lira",
                "The guild won't register a stranger without three people of Ashvale vouching for them. Help Marta, let Garrick look at your steel, and sit with Old Fennick.",
                "Bring your letter of trust to Lira at the guild.", null, StoryFlags.Intro, Rw(0, 30, 10, null, 0),
                Obj(ObjectiveKind.Flag, TrustMarta, 1, "Carry Marta's flour from the cart by the inn"),
                Obj(ObjectiveKind.Flag, TrustGarrick, 1, "Let Garrick the smith inspect your weapon"),
                Obj(ObjectiveKind.Flag, TrustFennick, 1, "Hear Old Fennick out at the inn")));
            l.Add(Quest(QStranger, "A Traveller's Request", true, "Aldric",
                "A pale traveller called Aldric has taken a room at the inn the same week the orb appeared. He asks for a Glow Crystal and a strand of Spider Silk from the Hollow, 'for his studies'.",
                "Bring them to Aldric at the inn.", null, StrangerArrived, Rw(0, 60, 15, null, 0),
                Obj(ObjectiveKind.Collect, "item_glow_crystal", 1, "Bring a Glow Crystal"),
                Obj(ObjectiveKind.Collect, "item_spider_silk", 1, "Bring Spider Silk")));
            l.Add(Quest(QLove1, "A Small Favour", true, "A friend in Ashvale",
                "Cave herbs only grow where it's dark. Someone in Ashvale would very much like three of them.",
                "Bring the herbs back.", null, StoryFlags.Registered, Rw(10, 25, 0, null, 0),
                Obj(ObjectiveKind.Collect, "item_cave_herb", 3, "Bring 3 Cave Herbs")));
            l.Add(Quest(QLove2, "Something That Glows", true, "A friend in Ashvale",
                "A Glow Crystal from the Hollow — 'something to remember the dark by'.",
                "Bring the crystal back.", QLove1, null, Rw(0, 35, 0, null, 0),
                Obj(ObjectiveKind.Collect, "item_glow_crystal", 1, "Bring a Glow Crystal")));
            l.Add(Quest(QDate, "An Evening Off", true, "A friend in Ashvale",
                "Dinner at the inn, then a walk to the well. No monsters. Probably.",
                "Talk to them in town.", QLove2, null, Rw(0, 50, 0, null, 0),
                Obj(ObjectiveKind.Flag, "love_date_done", 1, "Spend the evening together")));
            l.Add(Quest(QTobin, "The Secret Ingredient", false, "Tobin",
                "Tobin's famous stew needs meat, and the rats of the Hollow are, he insists, 'basically rabbits'. Bring him raw meat.",
                "Bring the meat to Tobin's kitchen.", null, StoryFlags.Registered, Rw(25, 30, 10, "item_cooked_meat", 3),
                Obj(ObjectiveKind.Collect, "item_raw_meat", 4, "Bring 4 Raw Meat")));
            l.Add(Quest(QGarrick, "Ore for the Forge", false, "Garrick",
                "Garrick's ore cart hasn't come up the road in a month. The Hollow has iron veins, if you can stand the swinging.",
                "Bring the ore to Garrick.", StoryBuilderPrereq, StoryFlags.Registered, Rw(70, 45, 15, null, 0),
                Obj(ObjectiveKind.Collect, "item_iron_ore", 4, "Bring 4 Iron Ore")));
            l.Add(Quest(QMarta, "Herbs for the Pot", false, "Marta",
                "Marta's pantry is short of the bitter cave herbs that make her stew 'taste like home'.",
                "Bring the herbs to Marta.", null, StoryFlags.Registered, Rw(30, 30, 10, "item_bread", 3),
                Obj(ObjectiveKind.Collect, "item_cave_herb", 4, "Bring 4 Cave Herbs")));
            return l;
        }

        const string StoryBuilderPrereq = "q_main_first_descent";

        // ================================================================ new residents

        static NpcDefinition BuildElin()
        {
            var n = Npc("elin", "Elin", "Herbalist's apprentice", "Freckled, quick-witted, braver than she should be. Gathers herbs at the very mouth of the Hollow.",
                new Color(0.62f, 0.72f, 0.45f), 0.95f,
                Sched(6f, "elin_herbs", "gathering herbs", 13f, "square_notice", "at the market", 18f, "tavern_4", "at the inn", 22f, "home_4", "at home"));
            var nodes = new List<DialogueNode>();
            nodes.AddRange(LoveNodes(RomanceFlag(false), "Elin",
                offer1: "You're the one who goes down there every day. I gather herbs right at the mouth of the Hollow; the good ones only grow where it's dark. Would you bring me three cave herbs? I'd go myself, but the rats have opinions about me.",
                active1: "Three cave herbs. Dark, bitter, smell like wet stone. You can't miss them. Well... you can, but don't.",
                done1: "These are perfect! You even kept the roots. Most people don't. Here, it isn't much, but... thank you. Really.",
                offer2: "Can I ask something silly? Bring me a Glow Crystal. I want to wear one. Something to remember the dark by, so it doesn't scare me so much.",
                active2: "A glow crystal. Blue, cold, and it hums if you hold it to your ear. Or I imagine that. Probably.",
                done2: "Oh. Oh, it's beautiful. I'll make a pendant tonight. ...You're staring. Is there herb on my face?",
                dateOffer: "Marta's making her good stew tonight, and I'm tired of eating it alone with the cat. Dinner? And then the well, when the sky goes orange. Unless you're busy being heroic.",
                dateLife: "My mother was the herbalist. When she got sick I took over the garden at eleven. I know eighty plants by smell. I know one rat by name. His name is Gerald. He is not a good rat.",
                dateEnd: "This was... the nicest night I've had since the Hollow started breathing again. Walk me to the well? I want to look at the sky with you for a minute."));
            nodes.Add(Node("story_greet", true, null,
                "Careful by the cave mouth. Some of these mushrooms bite. Well, they don't bite, but they make you see things that bite.",
                Choice("What do you gather?", "story_herbs"), Choice("I'll be careful.", "")));
            nodes.Add(Node("story_herbs", false, null,
                "Cave herbs for Selwyn's potions, nightcap moss for sleep, and bitterleaf for Marta's stew. The best ones grow just inside the Hollow, where it's dark and damp.",
                Choice("Good to know.", "")));
            n.dialogue = Graph("elin", nodes.ToArray());
            EditorUtility.SetDirty(n);
            return n;
        }

        static NpcDefinition BuildAldric()
        {
            var n = Npc("aldric", "Aldric", "A pale traveller", "Soft-spoken, polite, always by the fire. Knows a little too much. Something violet about his eyes.",
                new Color(0.24f, 0.2f, 0.32f), 1.04f,
                Sched(0f, "inn_corner", "by the fire"));
            n.appearsWithFlag = StrangerArrived;
            n.goneWithFlag = RuneGiven;
            var nodes = new List<DialogueNode>();
            nodes.Add(TurnIn(QStranger, "story_turnin_stranger",
                "Crystal and silk. Thank you, {name}. You asked for nothing in return, which is rare. I will remember it. I always remember.",
                new DialogueEffect { kind = EffectKind.SetFlag, key = StrangerHelped }));
            nodes.Add(Active(QStranger, "story_active_stranger", "A Glow Crystal and a strand of the spiders' silk. For my studies. I promise they are dull studies."));
            nodes.Add(Offer(QStranger, "story_offer_stranger",
                "Ah. The one who goes below. Forgive me — Aldric, a traveller, nobody of note. I study old things. Would you bring me a Glow Crystal and a strand of Spider Silk from the Hollow? I can't go down there myself. Weak lungs.",
                "I'll bring them.", "Find someone else."));
            nodes.Add(Node("story_after", true, Cond(ConditionKind.FlagSet, StrangerHelped),
                "The orb grows patient, doesn't it? Patient things usually win. Rest well tonight, {name}. The fifth floor is colder than the fourth.",
                Choice("How do you know about the fifth floor?", "story_how"), Choice("Goodnight, Aldric.", "")));
            nodes.Add(Node("story_how", false, null,
                "Everyone in this inn talks about it. I only listen more carefully than most. ...Goodnight.",
                Choice("...", "")));
            nodes.Add(Node("story_default", true, null, "Good evening. The fire is warm and the wine is terrible. Sit, if you like.", Choice("Goodnight.", "")));
            n.dialogue = Graph("aldric", nodes.ToArray());
            EditorUtility.SetDirty(n);
            return n;
        }

        // ================================================================ romance

        static string RomanceFlag(bool lira) => lira ? "love_lira" : "love_elin";

        static List<DialogueNode> LoveNodes(string loveFlag, string who, string offer1, string active1, string done1, string offer2, string active2, string done2,
                                            string dateOffer, string dateLife, string dateEnd)
        {
            var reg = new DialogueCondition { kind = ConditionKind.FlagSet, key = StoryFlags.Registered };
            var love = new DialogueCondition { kind = ConditionKind.FlagSet, key = loveFlag };
            var l = new List<DialogueNode>();
            DialogueCondition[] C(params DialogueCondition[] extra) { var x = new List<DialogueCondition> { reg, love }; x.AddRange(extra); return x.ToArray(); }
            DialogueCondition Q(string q, QuestState s) => new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)s };

            // the date itself (quest active): dinner at the inn, then the well
            l.Add(Node("story_date", true, C(Q(QDate, QuestState.Active)),
                "Marta has saved the corner table, and Tobin has made the stew 'with extra secret'. " + who + " leans in over the candle. \"So, hero. Tell me something nobody in Ashvale knows.\"",
                Choice("Tell the story of the rat that stole your boot.", "story_date_rat"),
                Choice("Ask about her life in Ashvale.", "story_date_life"),
                Choice("Praise the stew loudly so Tobin hears.", "story_date_stew")));
            l.Add(Node("story_date_rat", false, null,
                "She laughs so hard Tobin comes out of the kitchen to check on her. \"It took your BOOT? And you chased it? Down a hole?\" She wipes her eyes. \"I'm telling everyone.\"",
                Choice("Walk her to the well.", "story_date_well")));
            l.Add(Node("story_date_life", false, null, dateLife, Choice("Walk her to the well.", "story_date_well")));
            l.Add(Node("story_date_stew", false, null,
                "\"BEST STEW IN THE KINGDOM!\" Tobin appears in the doorway, beaming, and sends out a second bowl each. " + who + " hides her face in her hands, shaking with laughter. \"You're terrible. Do it again.\"",
                Choice("Walk her to the well.", "story_date_well")));
            l.Add(Node("story_date_well", false, null,
                "The sky over the well turns orange, then violet. The dark thing over the hill is there too, but for a while neither of you looks at it.",
                Choice("Tell her she's the best part of Ashvale.", "story_date_end"),
                Choice("Make a terrible joke about spiders.", "story_date_end"),
                Choice("Say nothing. Just enjoy the quiet.", "story_date_end")));
            l.Add(new DialogueNode
            {
                id = "story_date_end", entry = false, line = dateEnd,
                onEnter = new[] { Fx(EffectKind.SetFlag, "love_date_done", 0) },
                choices = new[] { Choice("Walk with her.", "", null, Fx(EffectKind.CompleteQuest, QDate, 0), Fx(EffectKind.PlayCutscene, "love", 0)) }
            });
            // offers, reminders and thanks
            l.Add(TurnIn(QLove2, "story_turnin_love2", done2, null, C()));
            l.Add(Active(QLove2, "story_active_love2", active2, C()));
            l.Add(Offer(QLove2, "story_offer_love2", offer2, "I'll find you one.", "Maybe later.", C(Q(QLove1, QuestState.TurnedIn), Q("q_main_first_descent", QuestState.TurnedIn))));
            l.Add(TurnIn(QLove1, "story_turnin_love1", done1, null, C()));
            l.Add(Active(QLove1, "story_active_love1", active1, C()));
            l.Add(Offer(QLove1, "story_offer_love1", offer1, "Three herbs. Easy.", "Not right now.", C()));
            l.Add(Offer(QDate, "story_offer_date", dateOffer, "It's a date.", "Another night.", C(Q(QLove2, QuestState.TurnedIn), Q("q_main_bones", QuestState.TurnedIn))));
            l.Add(Node("story_love_after", true, C(new DialogueCondition { kind = ConditionKind.FlagSet, key = "love_scene_done" }),
                "There you are. You know you're allowed to just come and say hello, right? You don't need a quest for it. ...Hello.",
                Choice("Hello.", "")));
            return l;
        }

        static void WireLira()
        {
            var g = Dlg("lira");
            var mine = new List<DialogueNode>();
            var notReg = new DialogueCondition { kind = ConditionKind.FlagNotSet, key = StoryFlags.Registered };
            DialogueCondition Q(QuestState s) => new DialogueCondition { kind = ConditionKind.QuestState, key = QTrust, value = (int)s };
            mine.Add(Node("story_trust_ready", true, new[] { notReg, Q(QuestState.Complete) },
                "Marta's reference, Garrick's token and... Fennick says you 'listened like a proper adventurer', which from Fennick is a knighthood. Registration is twenty gold. Name?",
                Choice("{name}. Here's the twenty gold.", "story_signed", new[] { new DialogueCondition { kind = ConditionKind.GoldAtLeast, value = 20 } },
                    Fx(EffectKind.SpendGold, "", 20), Fx(EffectKind.TakeItem, Letter, 1), Fx(EffectKind.TakeItem, Token, 1),
                    Fx(EffectKind.CompleteQuest, QTrust, 0), Fx(EffectKind.SetFlag, StoryFlags.Registered, 0), Fx(EffectKind.GiveXp, "", 10)),
                Choice("I don't have twenty gold yet.", "story_poor")));
            mine.Add(Node("story_poor", false, null, "Then Marta pays for kitchen work, and Odo buys anything that isn't nailed down. Come back with twenty.", Choice("I will.", "")));
            mine.Add(Node("story_signed", false, null,
                "Stamped and filed! {name}, adventurer, rank F. The cave entrance is north-east, past the inn. Talk to Brannoc before you go down; he'll have a job for you. And do come back up.",
                Choice("Thank you.", "")));
            mine.Add(Node("story_trust_active", true, new[] { notReg, Q(QuestState.Active) },
                "Three people, {name}: Marta at the inn, Garrick at the forge, and Old Fennick in the inn's corner. When all three vouch for you, come back and I'll stamp you in.",
                Choice("On my way.", "")));
            mine.Add(Node("story_trust_offer", true, new[] { notReg, Q(QuestState.Unavailable) },
                "Welcome to the Adventurers' Guild of Ashvale! You're the one from the cart, aren't you? The one who said 'I'll do it' in the square. Everyone's talking. " +
                "But the guild can't register a stranger, not since the last stranger ran off with the ledger. I need a Letter of Trust: three people of Ashvale vouching for you.",
                Choice("Who should I ask?", "story_trust_who", null, Fx(EffectKind.StartQuest, QTrust, 0)),
                Choice("Three people? For a piece of paper?", "story_trust_paper")));
            mine.Add(Node("story_trust_paper", false, null,
                "For the paper, the stamp, the register, and the guild sending someone to drag your body out of the Hollow. It's tradition. Fennick calls it 'the waltz'.",
                Choice("Fine. Who should I ask?", "story_trust_who", null, Fx(EffectKind.StartQuest, QTrust, 0))));
            mine.Add(Node("story_trust_who", false, null,
                "Marta at the inn always needs a strong back. Garrick won't vouch for anyone whose sword he hasn't held. And Old Fennick... just let him talk. He'll know if you're the real thing.",
                Choice("Marta, Garrick, Fennick. Got it.", "")));
            // romance (only when this playthrough's partner is Lira)
            mine.AddRange(LoveNodes(RomanceFlag(true), "Lira",
                offer1: "{name}! Can I ask a favour that isn't paperwork? My tea tastes like ink. Selwyn swears cave herbs fix everything. Three of them? I'd owe you. I'd write it down, even.",
                active1: "Three cave herbs. I've made a little space on my desk for them. Next to the stamp. It's an honour.",
                done1: "You actually brought them! You're the only adventurer who ever brought me anything but bad news and mud. Here. And thank you.",
                offer2: "This is silly, but... could you bring me a Glow Crystal? The guild lamp keeps going out and I keep pretending it's for the lamp. It's for me. I want something that glows.",
                active2: "A glow crystal. For the lamp. Which is me. You know what I mean.",
                done2: "It's... it's perfect. I'm putting it right here where I can see it. You're staring. Is there ink on my face? There's always ink on my face.",
                dateOffer: "I close the ledger at eight. Marta's making her good stew, and I'm tired of eating it with the paperwork. Dinner? And then the well, when the sky goes orange. If you can tear yourself away from heroics.",
                dateLife: "I came to Ashvale at fourteen to apprentice for the guild because I wanted to be an adventurer. Then I saw what came back up the stairs. So now I make sure every one of them is written down, and I make sure they know someone is waiting.",
                dateEnd: "Nobody has ever made me laugh during closing hours. This was... the nicest night I've had in years. Walk me to the well? I want to look at the sky with you for a minute."));
            g.nodes = Merge(g.nodes, mine, front: true);
            EditorUtility.SetDirty(g);
        }

        static void WireMarta()
        {
            var g = Dlg("marta");
            var mine = new List<DialogueNode>();
            var active = new DialogueCondition { kind = ConditionKind.QuestState, key = QTrust, value = (int)QuestState.Active };
            var notDone = new DialogueCondition { kind = ConditionKind.FlagNotSet, key = TrustMarta };
            mine.Add(Node("story_flour_done", true, new[] { active, notDone, new DialogueCondition { kind = ConditionKind.HasItem, key = Flour, value = 3 } },
                "All three, and not a grain spilled! Put them by the oven, love. Here: a reference, signed and floury. Lira can't argue with that.",
                Choice("Thank you, Marta.", "", null, Fx(EffectKind.TakeItem, Flour, 3), Fx(EffectKind.GiveItem, Letter, 1), Fx(EffectKind.SetFlag, TrustMarta, 0))));
            mine.Add(Node("story_flour_active", true, new[] { active, notDone, new DialogueCondition { kind = ConditionKind.FlagSet, key = FlourTask } },
                "Three sacks on the cart outside, by the inn's west wall. Heavy, mind your back.",
                Choice("On it.", "")));
            mine.Add(Node("story_flour_offer", true, new[] { active, notDone },
                "A Letter of Trust, is it? I'll vouch for anyone who works. The miller's cart left three sacks of flour outside and Tobin's back is gone again. Carry them in and you'll have my name on your letter.",
                Choice("I'll carry them.", "", null, Fx(EffectKind.SetFlag, FlourTask, 0)),
                Choice("Later.", "")));
            mine.AddRange(SideQuestNodes(QMarta,
                "Since you're going down there anyway... my stew wants bitter cave herbs, the ones that grow in the dark. Four of them, and you'll eat free bread for a week. Well, three loaves.",
                "Bring them.", "Not now.", "Four cave herbs, love. The bitter ones.", "Ooh, these are lovely and bitter. Here's your bread, and don't tell Tobin I'm soft."));
            g.nodes = Merge(g.nodes, mine, front: true);
            EditorUtility.SetDirty(g);
        }

        static void WireGarrick()
        {
            var g = Dlg("garrick");
            var mine = new List<DialogueNode>();
            var active = new DialogueCondition { kind = ConditionKind.QuestState, key = QTrust, value = (int)QuestState.Active };
            var notDone = new DialogueCondition { kind = ConditionKind.FlagNotSet, key = TrustGarrick };
            mine.Add(Node("story_trust_garrick", true, new[] { active, notDone },
                "Lira sent you. Letter of Trust. Hm. Give me your blade.",
                Choice("Hand him your weapon.", "story_trust_garrick2")));
            mine.Add(Node("story_trust_garrick2", false, null,
                "He turns it over in the forge light for a long time, sights down the edge, taps it, listens. \"Dented. Cheap. But looked after. Somebody who looks after a cheap blade will look after an expensive one.\" He presses an iron token into your palm.",
                Choice("Thank you.", "", null, Fx(EffectKind.SetFlag, TrustGarrick, 0), Fx(EffectKind.GiveItem, Token, 1))));
            mine.AddRange(SideQuestNodes(QGarrick,
                "Ore cart hasn't come up the road in a month. There's iron in the Hollow if you've got the arms for it. Four ore. I pay fair.",
                "Four ore. Done.", "Not today.", "Four iron ore. Hit the vein, not your foot.", "Good ore. Seventy gold. If you ever want something made with it, you know where I am."));
            g.nodes = Merge(g.nodes, mine, front: true);
            EditorUtility.SetDirty(g);
        }

        static void WireFennick()
        {
            var g = Dlg("fennick");
            var mine = new List<DialogueNode>();
            // the rune scene: after the third main quest and the stranger's favour
            var m3 = new DialogueCondition { kind = ConditionKind.QuestState, key = "q_main_deeper", value = (int)QuestState.TurnedIn };
            var noRune = new DialogueCondition { kind = ConditionKind.FlagNotSet, key = RuneGiven };
            mine.Add(Node("story_rune", true, new[] { m3, noRune, new DialogueCondition { kind = ConditionKind.FlagSet, key = StrangerHelped } },
                "There you are. Put the drink down. No, mine. Come outside with me, I want you to see something.",
                Choice("Follow him outside.", "", null, Fx(EffectKind.PlayCutscene, "rune", 0))));
            mine.Add(Node("story_rune_hint", true, new[] { m3, noRune },
                "That pale traveller by the fire keeps asking about you. Aldric, he calls himself. Help the man out, lad. Strangers remember favours, and you'll want every favour you can get before the fifth floor.",
                Choice("I'll talk to him.", "")));
            // the Letter of Trust: Fennick's tale
            var active = new DialogueCondition { kind = ConditionKind.QuestState, key = QTrust, value = (int)QuestState.Active };
            mine.Add(Node("story_trust_fennick", true, new[] { active, new DialogueCondition { kind = ConditionKind.FlagNotSet, key = TrustFennick } },
                "Lira wants my name on your letter? Then you'll sit and you'll listen. That's the price. Sit.",
                Choice("Sit and listen.", "story_tale1")));
            mine.Add(Node("story_tale1", false, null,
                "Corwin Hale kept that Hollow for thirty years. Not a hero, just stubborn. Then, this spring, the hill started to breathe at night. Warm air from the cave mouth. Webs on the second floor where there never were webs.",
                Choice("What woke up?", "story_tale2")));
            mine.Add(Node("story_tale2", false, null,
                "A Queen. Brannoc's old nest on the fifth floor had one egg left, and it hatched. Corwin went down with a torch and his old sword and said he'd be back for supper. I kept his chair warm. I'm still keeping it warm.",
                Choice("I'm sorry.", "story_tale3")));
            mine.Add(Node("story_tale3", false, null,
                "Don't be sorry. Be careful. Fire, lad. She hates fire. And if you ever find his cloak down there... bring me back a scrap of it. There. You listened. That's more than most. My name's on your letter.",
                Choice("Thank you, Fennick.", "", null, Fx(EffectKind.SetFlag, TrustFennick, 0))));
            g.nodes = Merge(g.nodes, mine, front: true);
            EditorUtility.SetDirty(g);
        }

        static void WireBrannoc()
        {
            var g = Dlg("brannoc");
            foreach (var n in g.nodes)
            {
                if (n == null) continue;
                // the orb grows at the main beats
                if (n.id == "turnin_q_main_bones") n.onEnter = AddFx(n.onEnter, Fx(EffectKind.SetFlag, Orb1, 0), Fx(EffectKind.SetFlag, StrangerArrived, 0));
                if (n.id == "turnin_q_main_deeper") n.onEnter = AddFx(n.onEnter, Fx(EffectKind.SetFlag, Orb2, 0));
                // the last job waits for the rune
                if (n.id == "offer_q_main_queen") n.entryConditions = AddCond(n.entryConditions, new DialogueCondition { kind = ConditionKind.FlagSet, key = RuneGiven });
            }
            var mine = new List<DialogueNode>
            {
                Node("story_wait_rune", true, new[]
                {
                    new DialogueCondition { kind = ConditionKind.QuestState, key = "q_main_deeper", value = (int)QuestState.TurnedIn },
                    new DialogueCondition { kind = ConditionKind.QuestState, key = "q_main_queen", value = (int)QuestState.Unavailable },
                    new DialogueCondition { kind = ConditionKind.FlagNotSet, key = RuneGiven }
                },
                "Before I send you to the fifth floor: go and see Fennick. He's been pacing all day, and Fennick doesn't pace. Something about that thing over the hill.",
                Choice("I'll find him.", ""))
            };
            g.nodes = Merge(g.nodes, mine, front: true);
            EditorUtility.SetDirty(g);
        }

        static void WireTobin()
        {
            var g = Dlg("tobin");
            var mine = SideQuestNodes(QTobin,
                "Psst. The secret ingredient? It's meat. Marta says rat isn't meat. Marta is wrong. Bring me four raw meat from down below and I'll cook you something special.",
                "Four raw meat. Deal.", "I'll pass.", "Four raw meat, friend. Basically rabbits. Don't tell Marta.",
                "Perfect. Basically rabbits! Here, three portions, cooked properly. And twenty-five gold for your silence.");
            g.nodes = Merge(g.nodes, mine, front: true);
            EditorUtility.SetDirty(g);
        }

        /// <summary>Once the orb appears, several villagers mention it the next time you talk (once each).</summary>
        static void WireOrbRemarks()
        {
            var lines = new Dictionary<string, string>
            {
                { "marta", "Have you seen that thing over the hill? Black as a burnt pot and it hums at night. I've started leaving a candle in every window. Don't laugh." },
                { "pip", "Did you see the ball in the sky?! Garrick says don't look at it. I looked at it. It looked back. Probably. Is that bad?" },
                { "selwyn", "The orb? Hm. Hm hm. It's not anything. Nothing I've read about, which means... nothing. It's nothing. Please stop asking me about it." },
                { "elowen", "A judgement. That's what it is. We let the Hollow rot under our feet for twenty years, and now heaven has opened one eye. I pray it closes it again." },
                { "hobb", "My cows won't go near the north fence since that thing showed up. Neither will I. Neither should you." },
                { "odo", "Business is terrible since that thing appeared. Nobody buys anything when they're staring at the sky. I've started selling 'orb-proof' charms. They're spoons." },
                { "tobin", "The milk keeps going sour. Marta says it's the heat. I say it's that thing. Marta is usually right. Not this time." }
            };
            foreach (var kv in lines)
            {
                var g = Dlg(kv.Key);
                if (g == null) continue;
                string flag = "orb_talk_" + kv.Key;
                var node = new DialogueNode
                {
                    id = "story_orb_" + kv.Key, entry = true,
                    entryConditions = new[] { new DialogueCondition { kind = ConditionKind.FlagSet, key = Orb1 }, new DialogueCondition { kind = ConditionKind.FlagNotSet, key = flag } },
                    line = kv.Value, onEnter = new[] { Fx(EffectKind.SetFlag, flag, 0) },
                    choices = new[] { Choice("...", "") }
                };
                g.nodes = Merge(g.nodes, new List<DialogueNode> { node }, front: false, afterQuestNodes: true);
                EditorUtility.SetDirty(g);
            }
        }

        // ================================================================ scene

        static void PatchTownScene(GameDatabase db)
        {
            const string path = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Spot("elin_herbs", new Vector3(21.2f, 0f, 22.5f), false);
            Spot("inn_corner", new Vector3(22.6f, 0f, 5.4f), true);
            var spawner = Object.FindFirstObjectByType<NpcSpawner>();
            if (spawner != null)
            {
                var so = new SerializedObject(spawner);
                var arr = so.FindProperty("residents");
                arr.arraySize = db.residents.Length;
                for (int i = 0; i < db.residents.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = db.residents[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void Spot(string id, Vector3 pos, bool indoors)
        {
            foreach (var s in Object.FindObjectsByType<NpcSpot>(FindObjectsSortMode.None)) if (s.id == id) { s.transform.position = pos; s.indoors = indoors; return; }
            var parent = GameObject.Find("Npc Spots");
            var go = new GameObject("Spot " + id);
            if (parent != null) go.transform.SetParent(parent.transform, true);
            go.transform.position = pos;
            var sp = go.AddComponent<NpcSpot>();
            sp.id = id; sp.indoors = indoors;
        }

        // ================================================================ helpers

        static List<DialogueNode> SideQuestNodes(string q, string offer, string yes, string no, string active, string done)
        {
            var reg = new DialogueCondition { kind = ConditionKind.FlagSet, key = StoryFlags.Registered };
            return new List<DialogueNode>
            {
                TurnIn(q, "story_turnin_" + q, done, null, new[] { reg }),
                Active(q, "story_active_" + q, active, new[] { reg }),
                Offer(q, "story_offer_" + q, offer, yes, no, new[] { reg })
            };
        }

        static DialogueNode Offer(string q, string id, string line, string yes, string no, DialogueCondition[] extra = null)
        {
            var c = new List<DialogueCondition> { new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)QuestState.Unavailable } };
            if (extra != null) c.AddRange(extra);
            return new DialogueNode { id = id, entry = true, entryConditions = c.ToArray(), line = line,
                choices = new[] { Choice(yes, "", null, Fx(EffectKind.StartQuest, q, 0)), Choice(no, "") } };
        }

        static DialogueNode Active(string q, string id, string line, DialogueCondition[] extra = null)
        {
            var c = new List<DialogueCondition> { new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)QuestState.Active } };
            if (extra != null) c.AddRange(extra);
            return new DialogueNode { id = id, entry = true, entryConditions = c.ToArray(), line = line, choices = new[] { Choice("On my way.", "") } };
        }

        static DialogueNode TurnIn(string q, string id, string line, DialogueEffect? extraFx = null, DialogueCondition[] extra = null)
        {
            var c = new List<DialogueCondition> { new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)QuestState.Complete } };
            if (extra != null) c.AddRange(extra);
            var fx = new List<DialogueEffect> { Fx(EffectKind.CompleteQuest, q, 0) };
            if (extraFx.HasValue) fx.Add(extraFx.Value);
            return new DialogueNode { id = id, entry = true, entryConditions = c.ToArray(), line = line, onEnter = fx.ToArray(), choices = new[] { Choice("Thank you.", "") } };
        }

        /// <summary>Replace earlier copies of our nodes (same ids), then add ours at the front, the end, or right after the quest nodes.</summary>
        static DialogueNode[] Merge(DialogueNode[] existing, List<DialogueNode> mine, bool front, bool afterQuestNodes = false)
        {
            var mineIds = new HashSet<string>();
            foreach (var m in mine) mineIds.Add(m.id);
            var kept = new List<DialogueNode>();
            if (existing != null) foreach (var n in existing) if (n != null && !mineIds.Contains(n.id)) kept.Add(n);
            var result = new List<DialogueNode>();
            if (afterQuestNodes)
            {
                int i = 0;
                while (i < kept.Count && (kept[i].id.StartsWith("offer_") || kept[i].id.StartsWith("active_") || kept[i].id.StartsWith("turnin_") || kept[i].id.StartsWith("story_"))) i++;
                result.AddRange(kept.GetRange(0, i));
                result.AddRange(mine);
                result.AddRange(kept.GetRange(i, kept.Count - i));
            }
            else if (front) { result.AddRange(mine); result.AddRange(kept); }
            else { result.AddRange(kept); result.AddRange(mine); }
            return result.ToArray();
        }

        static void AppendUnique(SerializedProperty arr, Object[] items)
        {
            var have = new HashSet<Object>();
            for (int i = 0; i < arr.arraySize; i++) have.Add(arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var it in items)
            {
                if (it == null || have.Contains(it)) continue;
                arr.arraySize++;
                arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = it;
            }
        }

        static DialogueEffect[] AddFx(DialogueEffect[] a, params DialogueEffect[] b)
        {
            var l = new List<DialogueEffect>(); if (a != null) l.AddRange(a);
            foreach (var x in b) if (!l.Exists(e => e.kind == x.kind && e.key == x.key)) l.Add(x);
            return l.ToArray();
        }

        static DialogueCondition[] AddCond(DialogueCondition[] a, DialogueCondition c)
        {
            var l = new List<DialogueCondition>(); if (a != null) l.AddRange(a);
            if (!l.Exists(x => x.kind == c.kind && x.key == c.key)) l.Add(c);
            return l.ToArray();
        }

        static QuestDefinition Quest(string id, string title, bool main, string giver, string desc, string hint, string requires, string requiresFlag, QuestReward reward, params QuestObjective[] objectives)
        {
            string path = QuestDir + "/" + id + ".asset";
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

        static NpcDefinition Npc(string id, string name, string title, string personality, Color color, float height, ScheduleEntry[] schedule)
        {
            string path = NpcDir + "/npc_" + id + ".asset";
            var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
            n.id = "npc_" + id; n.displayName = name; n.title = title; n.personality = personality;
            n.bodyColor = color; n.height = height; n.runsService = ""; n.schedule = schedule;
            EditorUtility.SetDirty(n);
            return n;
        }

        static ScheduleEntry[] Sched(params object[] triples)
        {
            var list = new List<ScheduleEntry>();
            for (int i = 0; i + 2 < triples.Length; i += 3)
                list.Add(new ScheduleEntry { startHour = System.Convert.ToSingle(triples[i]), spot = (string)triples[i + 1], activity = (string)triples[i + 2] });
            list.Sort((a, b) => a.startHour.CompareTo(b.startHour));
            return list.ToArray();
        }

        static DialogueGraph Graph(string id, params DialogueNode[] nodes)
        {
            string path = DlgDir + "/dlg_" + id + ".asset";
            var g = AssetDatabase.LoadAssetAtPath<DialogueGraph>(path);
            if (g == null) { g = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(g, path); }
            g.id = "dlg_" + id;
            g.nodes = nodes;
            EditorUtility.SetDirty(g);
            return g;
        }

        static DialogueGraph Dlg(string id) => AssetDatabase.LoadAssetAtPath<DialogueGraph>(DlgDir + "/dlg_" + id + ".asset");

        static DialogueNode Node(string id, bool entry, DialogueCondition[] conds, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = conds, line = line, choices = choices };
        static DialogueChoice Choice(string text, string next, DialogueCondition[] conditions = null, params DialogueEffect[] effects)
            => new DialogueChoice { text = text, next = next, conditions = conditions, effects = effects };
        static DialogueCondition[] Cond(ConditionKind kind, string key) => new[] { new DialogueCondition { kind = kind, key = key } };
        static DialogueEffect Fx(EffectKind kind, string key, int value) => new DialogueEffect { kind = kind, key = key, value = value };
    }
}
