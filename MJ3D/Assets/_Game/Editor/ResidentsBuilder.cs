using System.Collections.Generic;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Npc;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Creates (or re-creates) the Chapter 1 residents of Ashvale: NPC definitions with daily schedules and
    /// their dialogue graphs, under Assets/_Game/Data/Npcs and Data/Dialogues, and registers them on the
    /// GameDatabase. Menu: Ashvale / Build Residents. Edit the assets afterwards in the Inspector; re-running
    /// overwrites them with these defaults.
    /// </summary>
    public static class ResidentsBuilder
    {
        const string NpcDir = "Assets/_Game/Data/Npcs", DlgDir = "Assets/_Game/Data/Dialogues";

        [MenuItem("Ashvale/Build Residents")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(NpcDir)) AssetDatabase.CreateFolder("Assets/_Game/Data", "Npcs");
            if (!AssetDatabase.IsValidFolder(DlgDir)) AssetDatabase.CreateFolder("Assets/_Game/Data", "Dialogues");
            var list = new List<NpcDefinition>();

            // ---------------- Lira (guild clerk) ----------------
            list.Add(Npc("lira", "Lira", "Guild clerk", "Cheerful, fussy about paperwork, secretly proud of every adventurer she signs up.",
                new Color(0.55f, 0.65f, 0.85f), 0.95f, "",
                Sched(7f, "guild_desk", "at the desk", 20f, "tavern_2", "at the tavern", 22.5f, "home_1", "at home"),
                Graph("lira",
                    Node("registered", true, Cond(ConditionKind.FlagSet, StoryFlags.Registered),
                        "Welcome back, {name}. Your registration is in order: rank F, Mossfang Hollow. Brannoc has the postings, if you're looking for work.",
                        Choice("Anything new on the board?", "board"),
                        Choice("Thanks, Lira.", "")),
                    Node("board", false, null,
                        "The board is Brannoc's business, and he does like to deliver bad news in person. Ask him. And bring the paperwork back dry, please.",
                        Choice("I'll do that.", "")),
                    Node("cantpay", true, Cond(ConditionKind.GoldBelow, 20),
                        "Welcome to the Adventurers' Guild of Ashvale! Registration is twenty gold. You... don't seem to have twenty gold. Marta at the inn pays for kitchen work, if you're short.",
                        Choice("I'll come back with the gold.", ""),
                        Choice("Twenty gold for a piece of paper?", "paper")),
                    Node("paper", false, null,
                        "Twenty gold for the paper, the stamp, the register, and the guild sending someone to drag your body out of the Hollow. It's a bargain, really.",
                        Choice("Fair enough.", "")),
                    Node("start", true, null,
                        "Welcome to the Adventurers' Guild of Ashvale! New face... let me guess: you've come for the Hollow. Registration is twenty gold. Name?",
                        Choice("{name}. Here's the twenty gold.", "signed", null, Fx(EffectKind.SpendGold, "", 20), Fx(EffectKind.SetFlag, StoryFlags.Registered, 0), Fx(EffectKind.GiveXp, "", 10)),
                        Choice("What's in the Hollow?", "hollow"),
                        Choice("Not today.", "")),
                    Node("hollow", false, null,
                        "Mossfang Hollow: caves under the hill north of town. Rats, bones that walk, and lately things nobody comes back to describe. The guild seals it to anyone unregistered. Twenty gold, and the seal opens for you.",
                        Choice("Sign me up. Here's twenty gold.", "signed", Cond(ConditionKind.GoldAtLeast, 20), Fx(EffectKind.SpendGold, "", 20), Fx(EffectKind.SetFlag, StoryFlags.Registered, 0), Fx(EffectKind.GiveXp, "", 10)),
                        Choice("I'll think about it.", "")),
                    Node("signed", false, null,
                        "Stamped and filed! {name}, adventurer, rank F. The cave entrance is north-east, past the inn. Talk to Brannoc before you go down; he'll have a job for you. And do come back up.",
                        Choice("Thank you.", "")))));

            // ---------------- Brannoc (guildmaster) ----------------
            list.Add(Npc("brannoc", "Brannoc", "Guildmaster", "Gruff ex-adventurer with a limp. Short sentences. Respects people who come back alive.",
                new Color(0.45f, 0.35f, 0.3f), 1.1f, "",
                Sched(7f, "guild_board", "at the guild", 19f, "tavern_1", "at the tavern", 23f, "home_2", "at home"),
                Graph("brannoc",
                    Node("met", true, Cond(ConditionKind.FlagSet, StoryFlags.MetBrannoc),
                        "{name}. Still breathing. Good. The postings go up when I have something worth your time; the real jobs come with the next chapter of this town's troubles.",
                        Choice("Any advice for the Hollow?", "advice"),
                        Choice("I'll be around.", "")),
                    Node("advice", false, null,
                        "Three things. Rats come in packs: hit the group, not the rat. Bones walk because something keeps them walking. And when your food bar is low, you're already losing. Eat first.",
                        Choice("Noted.", "")),
                    Node("registered", true, Cond(ConditionKind.FlagSet, StoryFlags.Registered),
                        "So you're the new one. Lira says you paid. The Hollow doesn't care about receipts. Go down, kill what's on the first floor, come back up. That's the job until you prove you can do it.",
                        Choice("I can do that.", "", null, Fx(EffectKind.SetFlag, StoryFlags.MetBrannoc, 0)),
                        Choice("What happened to your leg?", "leg", null, Fx(EffectKind.SetFlag, StoryFlags.MetBrannoc, 0))),
                    Node("leg", false, null,
                        "Floor five. Twenty years ago. Something with too many legs. We sealed the lower floors after that. Lately the seal doesn't hold the noises in. Go on, then.",
                        Choice("...", "")),
                    Node("start", true, null,
                        "You're not registered. I don't talk business with tourists. Lira. Desk. Twenty gold.",
                        Choice("Understood.", "")))));

            // ---------------- Marta (innkeeper) ----------------
            list.Add(Npc("marta", "Marta", "Innkeeper", "Warm but stern. Runs the inn like a ship. Will feed anyone who works.",
                new Color(0.75f, 0.4f, 0.35f), 1f, "inn",
                Sched(6f, "inn_counter", "behind the counter", 23.5f, "inn_counter", "behind the counter"),
                Graph("marta",
                    Node("start", true, null,
                        "The inn's open, love. Beds are ten gold, stew is six, and the bread's fresh. If your purse is empty I've dishes that need washing.",
                        Choice("Let's see the menu.", "", null, Fx(EffectKind.OpenService, "inn", 0)),
                        Choice("Anything happening in town?", "gossip"),
                        Choice("Just passing through.", "")),
                    Node("gossip", false, null,
                        "Hobb's barn is full of rats the size of dogs, Sister Elowen prays louder every week, and old Fennick in the corner will tell you about the Hollow for the price of a drink. Don't believe half of it.",
                        Choice("Thanks, Marta.", "")))));

            // ---------------- Tobin (cook) ----------------
            list.Add(Npc("tobin", "Tobin", "Cook at the inn", "Marta's husband. Soft-spoken, always slightly flustered, proud of his stew.",
                new Color(0.8f, 0.6f, 0.4f), 1.05f, "",
                Sched(5.5f, "inn_kitchen", "cooking", 22f, "tavern_4", "resting", 24f, "inn_kitchen", "cooking"),
                Graph("tobin",
                    Node("start", true, null,
                        "Mind the hearth, it spits. If you bring rat meat up from the caves, cook it there, not in my kitchen... oh, go on then, the hearth's right there.",
                        Choice("What's in the stew?", "stew"),
                        Choice("I'll leave you to it.", "")),
                    Node("stew", false, null,
                        "Turnip, barley, whatever Hobb gets to market, and a secret. The secret is more barley.",
                        Choice("Sounds filling.", "")))));

            // ---------------- Garrick (blacksmith) ----------------
            list.Add(Npc("garrick", "Garrick", "Blacksmith", "Few words. Judges people by how they treat their tools.",
                new Color(0.35f, 0.35f, 0.4f), 1.15f, "shop_blacksmith",
                Sched(7f, "smith_counter", "at the forge", 19.5f, "tavern_3", "at the tavern", 22f, "home_3", "at home"),
                Graph("garrick",
                    Node("start", true, null,
                        "Hm. Buying, selling, or fixing?",
                        Choice("Let me see what you have.", "", null, Fx(EffectKind.OpenService, "shop_blacksmith", 0)),
                        Choice("How do upgrades work?", "upgrade"),
                        Choice("Just looking.", "")),
                    Node("upgrade", false, null,
                        "Bones from the walking dead make a good hardening ash. Ectoplasm binds it. Bring me those and gold and I'll put an edge on anything, three times over.",
                        Choice("Good to know.", "")))));

            // ---------------- Pip (apprentice) ----------------
            list.Add(Npc("pip", "Pip", "Smith's apprentice", "Eager, clumsy, talks fast. Dreams of the dungeon. Asks a lot of questions.",
                new Color(0.6f, 0.5f, 0.3f), 0.85f, "",
                Sched(7f, "smith_anvil", "working", 18f, "well", "fetching water", 20f, "home_3", "at home"),
                Graph("pip",
                    Node("start", true, null,
                        "Are you going into the Hollow? Really going? What's it like? Garrick says I'm not allowed until I can lift the big hammer. I can nearly lift the big hammer.",
                        Choice("It's dark and full of rats.", "rats"),
                        Choice("Keep practising with that hammer.", "")),
                    Node("rats", false, null,
                        "Rats! I could fight rats. If you find anything shiny down there, bring it to Garrick. He pretends he doesn't care but he looks at everything.",
                        Choice("I will.", "")))));

            // ---------------- Selwyn (alchemist) ----------------
            list.Add(Npc("selwyn", "Selwyn", "Alchemist", "Absent-minded old mage. Trails off mid-sentence. Knows more than he lets on.",
                new Color(0.5f, 0.4f, 0.65f), 1f, "shop_alchemist",
                Sched(8f, "alchemist_counter", "among the bottles", 21f, "home_4", "at home"),
                Graph("selwyn",
                    Node("start", true, null,
                        "Hm? Oh, a customer. Potions on the left, books on the... where did I put the books. Ah. The spellbook, you know, the K key... no, that's not right, you press K and it opens. Yes.",
                        Choice("Show me your wares.", "", null, Fx(EffectKind.OpenService, "shop_alchemist", 0)),
                        Choice("How do skill books work?", "books"),
                        Choice("Another time.", "")),
                    Node("books", false, null,
                        "Read one and the spell is yours for good; the book turns to dust, which is why they cost what they cost. You can carry four spells at a time. Swap them here in town, never in the caves... the caves don't like it.",
                        Choice("Understood.", "")))));

            // ---------------- Odo (trader) ----------------
            list.Add(Npc("odo", "Odo", "General trader", "Chatty haggler. Everything has a price and a story. Buys anything.",
                new Color(0.4f, 0.55f, 0.4f), 1f, "shop_trader",
                Sched(7.5f, "trader_counter", "at the counter", 20f, "tavern_5", "at the tavern", 23f, "home_4", "at home"),
                Graph("odo",
                    Node("start", true, null,
                        "Friend! Bread, scrolls, odds and ends, and I buy anything you drag up from below. Rat tails, bones, your grandmother's teeth. Business is business.",
                        Choice("Let's trade.", "", null, Fx(EffectKind.OpenService, "shop_trader", 0)),
                        Choice("What's a Scroll of Teleportation?", "scroll"),
                        Choice("Maybe later.", "")),
                    Node("scroll", false, null,
                        "One read, and you're back on Ashvale's doorstep. Only works where it's calm, mind: by a campfire, with nothing breathing down your neck. Cheaper than a funeral.",
                        Choice("I'll take that under advisement.", "")))));

            // ---------------- Sister Elowen ----------------
            list.Add(Npc("elowen", "Sister Elowen", "Keeper of the chapel", "Gentle, worried. Hears the dead under the hill in her prayers.",
                new Color(0.85f, 0.85f, 0.8f), 1f, "",
                Sched(6f, "church_door", "at the chapel", 17f, "church_yard", "in the churchyard", 21f, "church_home", "asleep in the chapel"),
                Graph("elowen",
                    Node("start", true, null,
                        "Peace be with you. You're going under the hill, aren't you? The dead down there were people once. Burn the bones you find, if you can. Fire sends them to rest.",
                        Choice("Why do they walk?", "why"),
                        Choice("I'll remember.", "")),
                    Node("why", false, null,
                        "Something keeps them. The old stories say the guild sealed the fifth floor on a nest, not a tomb. I pray it was a tomb.",
                        Choice("...", "")))));

            // ---------------- Hobb (farmer) ----------------
            list.Add(Npc("hobb", "Hobb", "Farmer", "Practical, tired, grumbles. Rats in the barn, always rats.",
                new Color(0.5f, 0.45f, 0.3f), 1.05f, "",
                Sched(5.5f, "field", "in the field", 12f, "barn_door", "at the barn", 18.5f, "tavern_3", "at the tavern", 21.5f, "home_2", "at home"),
                Graph("hobb",
                    Node("start", true, null,
                        "Rats. In my barn. Big as cats and twice as clever. They come up from the hill at night. You're the new guild hand? Kill enough of them down there and maybe my barn gets some peace.",
                        Choice("How many is enough?", "many"),
                        Choice("I'll see what I can do.", "")),
                    Node("many", false, null,
                        "All of them. But I'd settle for a dozen. The guild pays for proper jobs; ask Brannoc to write it up when the postings open.",
                        Choice("Will do.", "")))));

            // ---------------- Old Fennick ----------------
            list.Add(Npc("fennick", "Old Fennick", "Retired adventurer", "Drunk, rambling, occasionally dead right. Lives in the tavern corner.",
                new Color(0.55f, 0.5f, 0.45f), 0.95f, "",
                Sched(10f, "tavern_1", "in his corner", 2f, "inn_upstairs", "sleeping it off upstairs"),
                Graph("fennick",
                    Node("start", true, null,
                        "Sit, sit. Mossfang Hollow, is it? I did three floors in my day. Three! Listen: the campfires are safe. The stairs are not. And never, ever sleep where you can hear chittering.",
                        Choice("What's on the fourth floor?", "fourth"),
                        Choice("Thanks for the tip.", "")),
                    Node("fourth", false, null,
                        "Webs. Thick as rope. We cut through and heard her breathing behind the wall. Brannoc went in. Brannoc came out with the limp. The rest of us didn't go in.",
                        Choice("Her?", "her"),
                        Choice("I've heard enough.", "")),
                    Node("her", false, null,
                        "Big as a cart. Eyes like lanterns. Hates fire, loves the dark. If you ever see her... well. You'll want fire.",
                        Choice("...", "")))));

            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            if (db != null)
            {
                var so = new SerializedObject(db);
                var arr = so.FindProperty("residents");
                arr.arraySize = list.Count;
                for (int i = 0; i < list.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Residents] " + list.Count + " residents built.");
        }

        // ---------------- helpers ----------------

        static NpcDefinition Npc(string id, string name, string title, string personality, Color color, float height, string runs, ScheduleEntry[] schedule, DialogueGraph dialogue)
        {
            string path = NpcDir + "/npc_" + id + ".asset";
            var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
            n.id = "npc_" + id; n.displayName = name; n.title = title; n.personality = personality;
            n.bodyColor = color; n.height = height; n.runsService = runs; n.schedule = schedule; n.dialogue = dialogue;
            EditorUtility.SetDirty(n);
            return n;
        }

        /// <summary>startHour, spot, activity triples.</summary>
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

        static DialogueNode Node(string id, bool entry, DialogueCondition[] entryConditions, string line, params DialogueChoice[] choices)
            => new DialogueNode { id = id, entry = entry, entryConditions = entryConditions, line = line, choices = choices };

        static DialogueChoice Choice(string text, string next, DialogueCondition[] conditions = null, params DialogueEffect[] effects)
            => new DialogueChoice { text = text, next = next, conditions = conditions, effects = effects };

        static DialogueCondition[] Cond(ConditionKind kind, string key, int value = 0) => new[] { new DialogueCondition { kind = kind, key = key, value = value } };
        static DialogueCondition[] Cond(ConditionKind kind, int value) => new[] { new DialogueCondition { kind = kind, key = "", value = value } };
        static DialogueEffect Fx(EffectKind kind, string key, int value) => new DialogueEffect { kind = kind, key = key, value = value };
    }
}
