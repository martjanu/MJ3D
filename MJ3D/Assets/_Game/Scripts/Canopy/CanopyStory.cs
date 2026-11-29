using Ashvale.World;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's story ids ("The Camp in the Canopy"; the plan: Docs/Ashvale/ashvale-chapter10-design.md and
    /// ashvale-chapter10-build-plan.md): flags, quests, people, items and arrivals. Ids are permanent (saves).
    /// The way: the arrival in the camp, 1 km up in the jungle → phase 1, trust → phase 2, the messenger (and Vaelor's
    /// Ember) → phase 3, the war council → a free evening → the night of the fire → the fall → the river.
    /// </summary>
    public static class CanopyStory
    {
        public const string Started = "chapter10_started", Done = "chapter10_done";

        // ---------------- arrivals
        /// <summary>Out of Vaelor's teleport onto the camp's deck; the fall's checkpoint (the tree leaning).</summary>
        public const string ArriveCamp = "ch10_camp", ArriveFall = "ch10_fall";

        // ---------------- the phases
        public const string Arrived = "ch10_arrived";                  // the arrival scene seen
        public const string Phase2 = "ch10_phase2", Phase3 = "ch10_phase3";
        public const string CouncilHeld = "ch10_war_council_held";     // the plan laid out at the table; the assault set for dawn
        public const string FireNight = "ch10_fire_night";             // the horn, the saws, the fire below
        public const string FallStarted = "ch10_fall_started";         // the tree leans: the fall's checkpoint
        public const string FallDone = "ch10_fall_done";               // in the river

        // ---------------- the errands (one flag each, set when the errand is done)
        public const string MetEveryone = "ch10_met_everyone";
        public const string MetPrefix = "ch10_met_";                   // + the npc id: introduced to this one
        public const string MeatBrought = "ch10_meat_brought";
        public const string NoteDelivered = "ch10_note_delivered";
        /// <summary>Aldren's sealed note opened on the way: Merrow sees it, and Aldren stays cold a while longer.</summary>
        public const string NoteOpened = "ch10_note_opened";
        public const string GarrickMet = "ch10_garrick_met";           // "You're alive": the armoury opens
        public const string ResinGot = "ch10_resin_got", RopeGot = "ch10_rope_got", BoatsSupplied = "ch10_boats_supplied";
        public const string CharmGiven = "ch10_charm_given";
        public const string NewsPrefix = "ch10_news_";                 // + 1..4: the chain's steps
        public const string NewsDone = "ch10_news_done";
        public const string FungusBrought = "ch10_fungus_brought", EmberGiven = "ch10_ember_given", EmberTested = "ch10_ember_tested";
        /// <summary>The hero already knew Ember: Vaelor's book made it wider and cheaper instead.</summary>
        public const string EmberUpgraded = "ch10_ember_upgraded";

        // ---------------- spars with the Three
        public const string SparWonPrefix = "ch10_spar_won_";          // + ezra / nyx / vaelor
        public const string SparDayPrefix = "ch10_spar_day_";          // number: the day each last sparred
        public const string SparredAll = "ch10_spar_won_all";
        /// <summary>Any one of the Three beaten in a spar (the achievement).</summary>
        public const string SparWonAny = "ch10_spar_won_any";
        /// <summary>Vaelor's book read: Ember learnt, or the Pit's Ember upgraded (the achievement).</summary>
        public const string EmberLearned = "ch10_ember_learned";
        /// <summary>The war council's choice: who leads the distraction at the Water Gate (Chapter XI shows them there).</summary>
        public const string GateAldren = "ch10_gate_aldren", GateFenn = "ch10_gate_fenn", GateBram = "ch10_gate_bram";
        public static bool GateChosen => Has(GateAldren) || Has(GateFenn) || Has(GateBram);

        // ---------------- quests (ids permanent)
        public const string QuestCamp = "q_ch10_camp";                 // the main line
        public const string QuestIntroduce = "q_ch10_introduce";
        public const string QuestMeat = "q_ch10_meat";
        public const string QuestNote = "q_ch10_note";
        public const string QuestGarrick = "q_ch10_garrick";
        public const string QuestBoats = "q_ch10_boats";
        public const string QuestCharm = "q_ch10_charm";
        public const string QuestNews = "q_ch10_news";
        public const string QuestEmber = "q_ch10_ember";
        public const string QuestCouncil = "q_ch10_council";
        public const string QuestEvening = "q_ch10_evening";

        // ---------------- people (ids permanent)
        public const string Bram = "npc_c10_bram", Ezra = "npc_c10_ezra", Nyx = "npc_c10_nyx", Vaelor = "npc_c10_vaelor";
        public const string Garrick = "npc_c10_garrick", Dora = "npc_c10_dora", Aldren = "npc_c10_aldren", Fenn = "npc_c10_fenn";
        public const string Merrow = "npc_c10_merrow", Kip = "npc_c10_kip", Tomas = "npc_c10_tomas", Agna = "npc_c10_agna";
        /// <summary>The rebels Bram wants you to meet (Phase 1's introductions).</summary>
        public static readonly string[] Rebels = { Garrick, Dora, Aldren, Fenn, Merrow, Kip, Tomas, Agna };

        // ---------------- items (ids permanent)
        public const string BoarMeat = "item_c10_boar_meat";
        public const string SealedNote = "item_c10_sealed_note", OpenedNote = "item_c10_opened_note";
        public const string ApeResin = "item_c10_ape_resin", BoatRope = "item_c10_boat_rope";
        public const string BatWing = "item_c10_bat_wing", BatCharm = "item_c10_bat_charm";
        public const string PatrolNotes = "item_c10_patrol_notes";
        public const string GlowFungus = "item_c10_glow_fungus";
        /// <summary>Vaelor's Ember book: teaches the Pit's Ember (one spell), or upgrades it for those who know it.</summary>
        public const string EmberBook = "item_book_skill_c10_ember", EmberSkill = "skill_pit_ember";
        public const string Feather = "item_c10_feather", Silk = "item_c10_silk", GlowDust = "item_c10_glow_dust";
        /// <summary>What the viper and the ape leave (2026-11-27: animals carry no coin; each leaves something to sell).</summary>
        /// <summary>Kip's map of the branches: bought (a save id) and its price.</summary>
        public const string KipMapBought = "ch10_kip_map_bought";
        public const int KipMapPrice = 150;
        public const string ViperSkin = "item_c10_viper_skin", ViperFang = "item_c10_viper_fang", HowlerPelt = "item_c10_howler_pelt", ApeTusk = "item_c10_ape_tusk";

        /// <summary>The hero's hammock on the Sleeping Tree: sleep and save.</summary>
        public const string HammockService = "c10_hammock";
        /// <summary>The camp's rain barrels: the water window's label (drink, fill a waterskin).</summary>
        public const string RainBarrelLabel = "the rain barrel";
        /// <summary>The kitchen fire: the hearth window's label (cook raw food).</summary>
        public const string KitchenFireLabel = "the kitchen fire";

        /// <summary>Phase 1 → 2 → 3 by the flags (1 before anything).</summary>
        public static int Phase => Has(Phase3) ? 3 : Has(Phase2) ? 2 : 1;

        static GameSession S => GameSession.Current;
        public static bool Has(string flag) => S != null && S.Flags.Has(flag);
        public static void Mark(string flag) => GameSession.Mark(flag);
    }
}
