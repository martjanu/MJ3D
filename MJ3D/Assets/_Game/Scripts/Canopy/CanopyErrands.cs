using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's planning, played (the design's "phases and errands"): what the talks can't do by flags alone. The
    /// talks' scripted actions (Garrick's meeting, calling the war council, asking the Three for a spar), Aldren's note
    /// broken open from the bag, and the phases moving on: phase 2 once the camp knows you (everyone met, Dora fed, the
    /// note delivered, Garrick found), phase 3 once the news has gone round (the boats supplied, Agna's charm, the news
    /// chain, Vaelor's Ember tried). Each phase starts with a save.
    /// </summary>
    public static class CanopyErrands
    {
        public const string CouncilHour = "17.5";
        static bool askedGate;

        public static void Register()
        {
            askedGate = false;
            DialogueActions.Register("c10_garrick", MeetGarrick);
            DialogueActions.Register("c10_council", CallCouncil);
            DialogueActions.Register("c10_spar_ezra", () => Spar.Ask(CanopyStory.Ezra));
            DialogueActions.Register("c10_spar_nyx", () => Spar.Ask(CanopyStory.Nyx));
            DialogueActions.Register("c10_spar_vaelor", () => Spar.Ask(CanopyStory.Vaelor));
            ItemUse.Register(CanopyStory.SealedNote, (inv, i) => BreakSeal(inv, i));
        }

        public static void Unregister()
        {
            foreach (var id in new[] { "c10_garrick", "c10_council", "c10_spar_ezra", "c10_spar_nyx", "c10_spar_vaelor" }) DialogueActions.Unregister(id);
        }

        static void Say(string text) => UIMessageEvent.Show(text, new Color(0.95f, 0.85f, 0.6f));

        /// <summary>"Garrick?" — the smith from Ashvale, alive, up a tree: "You're Alive", and the armoury opens.</summary>
        static void MeetGarrick()
        {
            if (CanopyStory.Has(CanopyStory.GarrickMet)) return;
            Cinematics.CanopyScenes.YoureAlive();
        }

        /// <summary>The scene's end (or a skip): Garrick known, met, the armoury open.</summary>
        public static void GarrickKnown()
        {
            CanopyStory.Mark(CanopyStory.MetPrefix + CanopyStory.Garrick.Substring("npc_c10_".Length));
            CanopyStory.Mark(CanopyStory.GarrickMet);
        }

        /// <summary>Bram calls everyone to the table. Before dusk the hero helps round the camp until then.</summary>
        static void CallCouncil()
        {
            var s = GameSession.Current;
            if (s == null || CanopyStory.Has(CanopyStory.CouncilHeld)) return;
            float h = s.Clock.Hour;
            if (h < 17f && h >= 5f)
            {
                s.Clock.AdvanceHours(17.5f - h);
                Say("You help round the camp until dusk. Then they come to the table, one by one.");
            }
            Cinematics.CanopyScenes.ThePlan();
        }

        /// <summary>Aldren's note, broken open on the way: the opened note in its place, and Merrow will know.</summary>
        static void BreakSeal(Player.HeroInventory inv, int index)
        {
            if (inv == null || !Services.TryGet(out GameDatabase db)) return;
            var opened = db.FindItem(CanopyStory.OpenedNote);
            if (opened == null || inv.Bag.TakeAt(index) == null) return;
            inv.Add(new ItemInstance(opened, 1));
            inv.NotifyChanged();
            CanopyStory.Mark(CanopyStory.NoteOpened);
            Audio.AudioDirector.Play(Audio.SfxKind.UiTick, 0.7f, 0.6f);
            UIMessageEvent.Show("You break the wax. Inside, in a soldier's square hand: \"Merrow — see if {he} opens it. A.\"", new Color(0.9f, 0.8f, 0.6f));
        }

        // ---------------------------------------------------------------- the phases

        /// <summary>A few times a second from the manager: has a phase finished?</summary>
        public static void Tick()
        {
            var s = GameSession.Current;
            if (s == null || Cinematics.Cutscene.Active) return;
            if (!CanopyStory.Has(CanopyStory.MetEveryone))
            {
                bool all = true;
                foreach (var r in CanopyStory.Rebels) if (!CanopyStory.Has(CanopyStory.MetPrefix + r.Substring("npc_c10_".Length))) { all = false; break; }
                if (all) { CanopyStory.Mark(CanopyStory.MetEveryone); Say("That's everyone. Whether they trust you is another thing."); }
            }
            if (CanopyStory.Phase == 1 && CanopyStory.Has(CanopyStory.MetEveryone) && CanopyStory.Has(CanopyStory.MeatBrought)
                && CanopyStory.Has(CanopyStory.NoteDelivered) && CanopyStory.Has(CanopyStory.GarrickMet))
            {
                CanopyStory.Mark(CanopyStory.Phase2);
                s.StartQuest(CanopyStory.QuestNews);
                Say("Bram wants you: the camp's news has to go round, and you're the one with legs.");
                Save(s);
            }
            if (CanopyStory.Phase == 2 && CanopyStory.Has(CanopyStory.BoatsSupplied) && CanopyStory.Has(CanopyStory.CharmGiven)
                && CanopyStory.Has(CanopyStory.NewsDone) && CanopyStory.Has(CanopyStory.EmberTested))
            {
                CanopyStory.Mark(CanopyStory.Phase3);
                s.StartQuest(CanopyStory.QuestCouncil);
                Say("Everything's in place. Bram's calling the war council at dusk.");
                Save(s);
            }
            if (CanopyStory.Has(CanopyStory.CouncilHeld) && !CanopyStory.GateChosen && !askedGate)
            {
                askedGate = true;
                Say("Bram wants a word: who leads the Water Gate?");
            }
            if (CanopyStory.Has(CanopyStory.CouncilHeld) && CanopyStory.GateChosen && s.Quests.StateOf(CanopyStory.QuestEvening) == Quests.QuestState.Unavailable)
                s.StartQuest(CanopyStory.QuestEvening);
        }

        static void Save(GameSession s)
        {
            if (Cinematics.CutsceneGallery.Testing) return;
            if (s.SaveCheckpoint()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
        }
    }
}
