namespace Ashvale.Mountain
{
    /// <summary>
    /// Emberfall's work for him (Chapter VIII; the user, 2026-11-18: tasks the people give "for XP and money, and since
    /// everything in this chapter is dear, they pay well for the work"; asked: "not side quests: all main, a chain, one
    /// after another"). Eight main quests, each given by one of the village's people only once the one before is turned
    /// in, easiest first. A quest is a Collect of the thing asked; handing it over pays gold and XP. When the chain, Bram's
    /// list and Wren's medallion are all done, the crossing itself is given (<see cref="GreyspineManager"/>).
    /// </summary>
    public static class EmberfallJobs
    {
        public struct Job
        {
            public string quest, giver, item, title, ask, wait, done; public int count, gold, xp;
        }

        public static string QuestId(int i) => "q_ch8_job_" + (i + 1);
        /// <summary>The little quest before each job: go and speak with the one who has it (the user, 2026-11-18: "when you
        /// finish a mission, the next is a mini quest to talk to another NPC; he gives the next quest; so you can follow
        /// whom to talk to"). A Talk objective, done the moment their talk opens, and handed in by itself.</summary>
        public static string TalkId(int i) => "q_ch8_jobtalk_" + (i + 1);

        /// <summary>The giver's name as the log and the arrow say it.</summary>
        public static string GiverName(string npc)
        {
            switch (npc)
            {
                case GreyspineStory.RefugeeANpc: return "Tomas"; case GreyspineStory.RefugeeBNpc: return "Agna"; case GreyspineStory.GerdNpc: return "Gerd";
                case GreyspineStory.OdranNpc: return "Odran"; case GreyspineStory.HildeNpc: return "Hilde"; case GreyspineStory.SefaNpc: return "Sefa";
                case GreyspineStory.IlvaneNpc: return "Master Ilvane"; default: return npc;
            }
        }

        /// <summary>The talk quest to give now, or -1: the first once Emberfall is reached, then each after the job before
        /// it is handed in (and only if neither it nor its job is under way or done).</summary>
        public static int TalkDue(Quests.QuestLog log, bool reachedEmberfall)
        {
            if (log == null) return -1;
            for (int i = 0; i < Chain.Length; i++)
            {
                if (log.StateOf(QuestId(i)) != Quests.QuestState.Unavailable || log.StateOf(TalkId(i)) != Quests.QuestState.Unavailable) continue;
                bool before = i == 0 ? reachedEmberfall : log.StateOf(QuestId(i - 1)) == Quests.QuestState.TurnedIn;
                return before ? i : -1;
            }
            return -1;
        }

        public static readonly Job[] Chain =
        {
            new Job { giver = GreyspineStory.RefugeeANpc, item = EmberfallCrafts.Log, count = 3, gold = 90, xp = 300, title = "Logs for the Square",
                      ask = "The square's fires eat wood faster than I can drag it in. Three logs, felled and brought here. I'll pay what I can, and it's more than you'd think.",
                      wait = "Three logs. Odran makes axes, Gerd sells one. The trees are all round the village.",
                      done = "Three good logs! That's a week of fires. Here, take it, you've earned every coin." },
            new Job { giver = GreyspineStory.RefugeeBNpc, item = EmberfallCrafts.Firewood, count = 12, gold = 80, xp = 300, title = "Firewood for the Hall",
                      ask = "The refugees' hall is cold at night, and there are old ones in it. Twelve pieces of split firewood. Split the logs on the block by the forge.",
                      wait = "Twelve pieces of firewood, split. The block's by Odran's forge.",
                      done = "Twelve. They'll sleep warm tonight. Thank you." },
            new Job { giver = GreyspineStory.GerdNpc, item = EmberfallCrafts.Glowstone, count = 5, gold = 110, xp = 400, title = "Light Without Oil",
                      ask = "Oil comes up the mountain on someone's back, and it's dear. Glowstone shines for nothing. Five of them, from the mine's walls, and I'll pay you well.",
                      wait = "Five glowstones. They glint in the mine's walls; a pick gets them out.",
                      done = "Five! Lovely. My customers will think I've gone soft. Your pay." },
            new Job { giver = GreyspineStory.OdranNpc, item = EmberfallCrafts.IronOre, count = 6, gold = 120, xp = 500, title = "Iron for the Forge",
                      ask = "My forge is cold more days than it's hot. Six lumps of iron ore from the mine, and I'll pay you better than any trader would.",
                      wait = "Six iron ore. The mine's full of it, if you've a pick.",
                      done = "Good ore, this. Six. The forge will sing tomorrow. Here's yours." },
            new Job { giver = GreyspineStory.HildeNpc, item = EmberfallCrafts.WolfPelt, count = 4, gold = 140, xp = 500, title = "Wolf Pelts",
                      ask = "Winter's coming and the village needs fur. Four wolf pelts. The packs hunt the snowfields at night; you'll not have to look far.",
                      wait = "Four wolf pelts. The wolves come out at night, further from the palisade.",
                      done = "Four good pelts. Clean work. The children will have warm hoods. Your pay, and gladly." },
            new Job { giver = GreyspineStory.SefaNpc, item = "item_spider_silk", count = 5, gold = 120, xp = 600, title = "Silk for Rope",
                      ask = "The best rope I make has spider silk twisted into it. The mine's spiders spin it. Five skeins of silk, and I'll pay for every one.",
                      wait = "Five skeins of spider silk. The mine's spiders carry it.",
                      done = "Five! This'll make rope you could hang a bear from. Here, take it." },
            new Job { giver = GreyspineStory.OdranNpc, item = EmberfallCrafts.SilverOre, count = 3, gold = 150, xp = 700, title = "Silver for the Edges",
                      ask = "Iron's fine, but the good blades want silver in the edge. Three lumps of silver ore. It's deep, and only an iron pick cuts it.",
                      wait = "Three silver ore. Deep in the mine; you'll need an iron pick.",
                      done = "Silver! Three. You went deep for this. Here's your pay, and well earned." },
            new Job { giver = GreyspineStory.IlvaneNpc, item = EmberfallCrafts.BlueCrystal, count = 3, gold = 180, xp = 800, title = "Crystal for the Tower",
                      ask = "The tower's wards are fed with blue crystal, and the last of ours is cracked. Three clear blue crystals from the deep mine. I pay the tower's price.",
                      wait = "Three blue crystals. They grow in the deepest levels of the mine.",
                      done = "Three, and clear. The wards will hold another winter. The tower thanks you, and pays." },
        };

        /// <summary>Every job in the chain turned in.</summary>
        public static bool AllDone(Quests.QuestLog log)
        {
            if (log == null) return false;
            for (int i = 0; i < Chain.Length; i++) if (log.StateOf(QuestId(i)) != Quests.QuestState.TurnedIn) return false;
            return true;
        }
    }
}
