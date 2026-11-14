using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// Chapter VII's mandatory tasks (the user, 2026-11-10; backlog 72–73): every region is a chain of things that must
    /// be done to get through. A task isn't given by anyone: it appears when the hero comes up against its obstacle
    /// (a thought of his, then the journal). No arrows, no marks on the map; Nyx's notes and what people say are the
    /// only hints. Ids are permanent (saves).
    /// <list type="bullet">
    /// <item>1, the river and the road: cross the Alder (the deer's ford, or a raft); pass the bridge's post in a
    /// warden's gear.</item>
    /// <item>2, the pinewood: mend the rope bridge over Splitrock; get the woodcutters off their barricade (honey and
    /// the bear).</item>
    /// <item>3, the fen: bring the eel-catcher her herb; cross the bog by the path she shows.</item>
    /// <item>4, the old wood: take down Varek's bell lines; find Nyx's four marks.</item>
    /// </list>
    /// </summary>
    public static class WildTasks
    {
        // quests (one flag each) and their flags
        public const string QRiver = "q_ch7_river", QPost = "q_ch7_post", QBridge = "q_ch7_ropebridge", QBarricade = "q_ch7_barricade",
                            QEel = "q_ch7_eelcatcher", QBog = "q_ch7_bog", QBells = "q_ch7_bells", QMarks = "q_ch7_marks";
        public const string RiverCrossed = "ch7_river_crossed", PostPassed = "ch7_post_passed", BridgeMended = "ch7_bridge_mended",
                            BarricadePassed = "ch7_barricade_passed", HerbGiven = "ch7_herb_given", BogCrossed = "ch7_bog_crossed",
                            BellsDown = "ch7_bells_down", MarksFound = "ch7_marks_found";
        // steps along the way
        /// <summary>He has looked the bridge's post over (its scene has played, or he was driven up to it with the hunt on him).</summary>
        public const string PostSeen = "ch7_post_seen";
        public const string RaftBuilt = "ch7_raft_built", RaftNorthBank = "ch7_raft_north", GearGot = "ch7_warden_gear",
                            BarricadeOpen = "ch7_barricade_open", PathKnown = "ch7_path_known", MarkPrefix = "ch7_mark_", BellPrefix = "ch7_bell_";
        // things
        public const string Rope = "item_coil_rope", Planks = "item_plank_bundle", Honeycomb = "item_honeycomb", Fenwort = "item_fenwort";
        public static readonly string[] WardenGear = { "item_warden_cap", "item_warden_tabard", "item_warden_gloves", "item_warden_boots" };
        public const string EelCatcherNpc = "npc_ch7_eelcatcher";

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => WildwoodStory.Has(flag);

        /// <summary>The hero comes up against an obstacle: his thought, and its task in the journal (once).</summary>
        public static void Reach(string quest, string thought)
        {
            var s = S;
            if (s == null || Cinematics.CutsceneGallery.Testing || s.Quests.StateOf(quest) != Quests.QuestState.Unavailable) return;
            if (!string.IsNullOrEmpty(thought)) UIMessageEvent.Show(thought, new Color(0.9f, 0.88f, 0.75f));
            s.StartQuest(quest);
        }

        /// <summary>A task's end: its flag, and its quest handed in (started first if he never met its obstacle head on).</summary>
        public static void Finish(string quest, string flag, string line = null)
        {
            var s = S;
            if (s == null || Cinematics.CutsceneGallery.Testing || Has(flag)) return;
            if (s.Quests.StateOf(quest) == Quests.QuestState.Unavailable) s.StartQuest(quest);
            WildwoodStory.Mark(flag);
            if (s.Quests.StateOf(quest) != Quests.QuestState.TurnedIn) s.CompleteQuest(quest);
            if (!string.IsNullOrEmpty(line)) UIMessageEvent.Show(line, new Color(0.8f, 0.9f, 1f));
        }

        public static ItemDefinition Item(string id) => Services.TryGet(out GameDatabase db) ? db.FindItem(id) : null;

        public static int Count(Hero hero, string id)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var d = Item(id);
            return inv != null && d != null ? inv.CountOf(d) : 0;
        }

        public static bool Give(Hero hero, string id, int n = 1)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var d = Item(id);
            return inv != null && d != null && inv.Add(new ItemInstance(d, n)) > 0;
        }

        public static bool Take(Hero hero, string id, int n = 1)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            var d = Item(id);
            return inv != null && d != null && inv.RemoveItems(d, n);
        }

        // ----------------------------------------------------------------- the warden's gear

        /// <summary>Which of the four pieces are on (plain rule, for the tests): all four make the disguise.</summary>
        public static bool Disguised(string helmet, string chest, string gloves, string boots)
            => helmet == WardenGear[0] && chest == WardenGear[1] && gloves == WardenGear[2] && boots == WardenGear[3];

        static string Worn(Equipment gear, WornSlot slot) { var it = gear != null ? gear[slot] : null; return it != null ? it.Definition.id : null; }

        /// <summary>How many of the four pieces these are (plain rule, for the tests).</summary>
        public static int PiecesWorn(string helmet, string chest, string gloves, string boots)
            => (helmet == WardenGear[0] ? 1 : 0) + (chest == WardenGear[1] ? 1 : 0) + (gloves == WardenGear[2] ? 1 : 0) + (boots == WardenGear[3] ? 1 : 0);

        /// <summary>How many of the warden's four pieces the hero has on now.</summary>
        public static int PiecesWornNow
        {
            get
            {
                var hero = Hero.Current;
                var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
                if (inv == null || inv.Gear == null) return 0;
                return PiecesWorn(Worn(inv.Gear, WornSlot.Helmet), Worn(inv.Gear, WornSlot.Chest), Worn(inv.Gear, WornSlot.Gloves), Worn(inv.Gear, WornSlot.Boots));
            }
        }

        /// <summary>What he's told when what he wears changes (plain rule, for the tests; null: nothing to say). Found
        /// 2026-11-13 in the user's own save: he had changed the tabard for a better tunic, kept the cap, gloves and
        /// boots on, and "nine times in ten they knew him": nothing had told him the disguise wants all four.</summary>
        public static string GearWord(int before, int now)
        {
            if (now == before) return null;
            if (now == 4) return "Cap, tabard, gloves and boots: you look like one of the road wardens. Walk, don't run, and nobody looks twice. A hound still knows your smell.";
            if (before == 4) return "Without all four pieces nobody takes you for a warden: it wants the cap, the tabard, the gloves and the boots.";
            return null;
        }
        /// <summary>Said once after a game is loaded with only part of the gear on.</summary>
        public const string GearPartWord = "Part of a warden's gear fools nobody: it wants the cap, the tabard, the gloves and the boots, all four.";

        /// <summary>The hero wears a road warden's cap, tabard, gloves and boots: from a little way off he's one of them.</summary>
        public static bool DisguisedNow
        {
            get
            {
                var hero = Hero.Current;
                var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
                if (inv == null || inv.Gear == null) return false;
                return Disguised(Worn(inv.Gear, WornSlot.Helmet), Worn(inv.Gear, WornSlot.Chest), Worn(inv.Gear, WornSlot.Gloves), Worn(inv.Gear, WornSlot.Boots));
            }
        }

        /// <summary>How near a hunter must be to see through the warden's gear, and how fast he grows sure (a share of the
        /// usual). Running in it gives him away like anyone running.</summary>
        public const float DisguiseSeenWithin = 3.5f, DisguiseAwareness = 0.3f;

        /// <summary>Does someone this far off see through the gear (plain rule, for the tests)? Nobody does while no star
        /// is up, however near he walks past them (the user, 2026-11-13: "only the first wardens let me through; for
        /// everyone after them the gear does nothing: nine times in ten they know me": every party that passed within
        /// <see cref="DisguiseSeenWithin"/> of him saw through it). With a star up they are looking for a man, and one
        /// who comes close enough is looked at twice. A dog's nose was never fooled (<see cref="HunterSenses"/>).</summary>
        public static bool SeenThrough(float distance, float stars) => stars >= DisguiseHoldsBelow && distance <= DisguiseSeenWithin;
        /// <summary>The stars from which the gear can be seen through from close by.</summary>
        public const float DisguiseHoldsBelow = 1f;

        /// <summary>A road warden's four pieces go into what he carries (his pockets while he's out cold, his body when he's
        /// dead): those the hero doesn't have yet. Taking them is the hero's own doing (the loot window).</summary>
        public static void GearInto(Interaction.Corpse body, Hero hero)
        {
            if (body == null) return;
            foreach (string id in WardenGear)
            {
                var d = Item(id);
                if (d == null || Count(hero, id) > 0) continue;
                bool there = false;
                foreach (var it in body.Items) if (it != null && it.Definition == d) { there = true; break; }
                if (!there) body.AddItem(new ItemInstance(d, 1));
            }
        }

        /// <summary>All four pieces are in his bag or on him for the first time: he's told what they're for (once).</summary>
        public static void NoticeGear(Hero hero)
        {
            if (hero == null || Has(GearGot)) return;
            foreach (string id in WardenGear) if (Count(hero, id) <= 0 && !Wearing(hero, id)) return;
            WildwoodStory.Mark(GearGot);
            UIMessageEvent.Show("The cap, the tabard, the gloves, the boots. Near enough your size. Wearing all four, you're a road warden to anyone who doesn't look twice.", new Color(0.8f, 0.9f, 1f));
        }

        static bool Wearing(Hero hero, string id)
        {
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || inv.Gear == null) return false;
            return Worn(inv.Gear, WornSlot.Helmet) == id || Worn(inv.Gear, WornSlot.Chest) == id || Worn(inv.Gear, WornSlot.Gloves) == id || Worn(inv.Gear, WornSlot.Boots) == id;
        }

        /// <summary>(Before 2026-11-10 the gear was handed over the moment a warden went down unseen; kept for older callers.)
        /// A road warden went down by the hero's hand with nobody looking: his gear is the hero's (once).</summary>
        public static void WardenDown(Hero hero)
        {
            if (hero == null || Has(GearGot)) return;
            foreach (var h in HunterSenses.All) if (h != null && !h.IsBody && (h.SeesHero || h.Ai.IsAggro)) return;   // not with the others watching
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return;
            foreach (string id in WardenGear) if (Item(id) == null) return;
            foreach (string id in WardenGear) if (Count(hero, id) <= 0 && !Give(hero, id)) { UIMessageEvent.Warn("No room in your bag for his gear."); return; }
            WildwoodStory.Mark(GearGot);
            UIMessageEvent.Show("You strip him fast: the cap, the tabard, the gloves, the boots. Near enough your size. Wearing all four, you're a road warden to anyone who doesn't look twice.", new Color(0.8f, 0.9f, 1f));
        }
    }
}
