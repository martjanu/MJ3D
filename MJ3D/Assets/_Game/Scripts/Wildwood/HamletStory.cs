using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Wildwood
{
    /// <summary>
    /// The hidden hamlet's story (design: "The village (a rogue bunker)"): Maren Grau reads Nyx's letter and the coded
    /// words, opens the chests (<see cref="UI.HamletGearWindow"/>: two of four spellbooks, a weapon, an outfit, food and
    /// water), won't let the hero leave without them, and at the last sends him over the Greyspine toward Ashvale with
    /// a map: the end of Chapter VII. Ids are permanent (saves).
    /// </summary>
    public static class HamletStory
    {
        public const string Arrived = "ch7_hamlet_reached", LetterGiven = "ch7_letter_given", GearTaken = "ch7_gear_taken",
                            KilledInnocent = "ch7_killed_innocent";
        public const string QuestLetter = "q_ch7_letter", QuestOnward = "q_ch7_onward";
        public const string MarenNpc = "npc_maren", RunnerNpc = "npc_hamlet_runner", TraderNpc = "npc_hamlet_trader", ThiefNpc = "npc_hamlet_thief";
        /// <summary>The map over the mountains Maren gives at the end (a quest item, for Chapter VIII).</summary>
        public const string MountainMapItem = "item_greyspine_map";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            DialogueActions.Register("c7_letter", GiveLetter);
            DialogueActions.Register("c7_gear", () => UI.HamletGearWindow.Show());
            DialogueActions.Register("c7_leave", Leave);
        }

        /// <summary>The hero walked into the hamlet: Nyx's people found (the first quest done; the letter's begins).</summary>
        public static void Reached()
        {
            var s = GameSession.Current;
            if (s == null) return;
            WildwoodStory.Mark(Arrived);
            // (arriving straight here, as a test or a load can, the first quest may not have been taken yet)
            if (s.Quests.StateOf(WildwoodStory.QuestVillage) == Quests.QuestState.Unavailable) s.StartQuest(WildwoodStory.QuestVillage);
            var st = s.Quests.StateOf(WildwoodStory.QuestVillage);
            if (st == Quests.QuestState.Active || st == Quests.QuestState.Complete) s.CompleteQuest(WildwoodStory.QuestVillage);
            if (!WildwoodStory.Has(LetterGiven) && s.Quests.StateOf(QuestLetter) == Quests.QuestState.Unavailable) s.StartQuest(QuestLetter);
        }

        /// <summary>Letter and words given (the dialogue took the letter): the chests open to him.</summary>
        static void GiveLetter()
        {
            var s = GameSession.Current;
            if (s == null || WildwoodStory.Has(LetterGiven)) return;
            WildwoodStory.Mark(LetterGiven);
            if (s.Quests.StateOf(QuestLetter) != Quests.QuestState.TurnedIn) s.CompleteQuest(QuestLetter);
            if (s.Quests.StateOf(QuestOnward) == Quests.QuestState.Unavailable) s.StartQuest(QuestOnward);
            Cinematics.MarenLetterScene.Play();   // he reads it, burns it, and opens the chests
        }

        /// <summary>The window's Confirm: what he chose is his (the window put it in the bag).</summary>
        public static void GearChosen() => WildwoodStory.Mark(GearTaken);

        /// <summary>The last word with Maren: his farewell scene, then the chapter's end.</summary>
        static void Leave()
        {
            if (GameSession.Current == null || !WildwoodStory.Has(GearTaken)) return;
            Cinematics.HamletFarewellScene.Play(EndChapter);
        }

        /// <summary>The mountain map, the chapter's end (its card, then the next chapter's wait).</summary>
        static void EndChapter()
        {
            var s = GameSession.Current;
            if (s == null) return;
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv != null && Services.TryGet(out Items.GameDatabase db))
            {
                var map = db.FindItem(MountainMapItem);
                if (map != null && inv.CountOf(map) <= 0) inv.Add(new Items.ItemInstance(map, 1));
            }
            WildwoodStory.Mark(WildwoodStory.Done);
            if (s.Quests.StateOf(QuestOnward) != Quests.QuestState.TurnedIn) s.CompleteQuest(QuestOnward);
            s.SaveAtChapterEnd();
            UI.StoryScreen.ShowChapterSevenEnding();
        }
    }
}
