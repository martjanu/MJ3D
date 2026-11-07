using Ashvale.Core;
using Ashvale.Dialogue;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.UI;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// The first prisoner's diary (2026-11-07, the user): years ago a man set out for the Bottom and scratched a few lines
    /// into the wall of a floor every so often on the way (<see cref="PitWorld.DiaryFloors"/>), the last at the Bottom.
    /// Right-click an entry to read it (the talk panel, nothing to answer). Whoever reads them all finds what he left at
    /// the end: a healing potion and an antidote, laid at the reader's feet the moment the last one is read.
    /// </summary>
    public class PitDiary : MonoBehaviour, IInteractable
    {
        public const string AllRead = "ch6_diary_all";
        PitManager manager;
        int index;
        static DialogueGraph graph;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => graph = null;

        public void Init(PitManager m, int i) { manager = m; index = i; }

        public float InteractRange => 1.8f;
        public Vector3 InteractPoint => transform.position + transform.forward * 0.6f + Vector3.down * 1.1f;
        public bool CanInteract => manager != null && !manager.Aboard && !DialogueWindow.IsOpen;

        public void Interact(Hero hero)
        {
            if (hero == null || !CanInteract) return;
            var d = manager.World.Data;
            bool first = !d.diaryRead.Contains(index);
            if (first) d.diaryRead.Add(index);
            int n = Entries.Length;
            string line = Entries[Mathf.Clamp(index, 0, n - 1)];
            if (first && d.diaryRead.Count >= n && !PitStory.Has(AllRead))
            {
                PitStory.Mark(AllRead);
                manager.DropOnFloor(manager.HeroFloor, hero.transform.position + hero.transform.forward * 0.6f, new DishData { id = PitWorld.HealPotion, portions = 1f, sector = -1 });
                manager.DropOnFloor(manager.HeroFloor, hero.transform.position + hero.transform.forward * 0.6f + hero.transform.right * 0.4f, new DishData { id = PitWorld.Antidote, portions = 1f, sector = -1 });
                line += "\n\n(At the foot of the wall, under a loose stone, two small bottles wrapped in rag. He kept them for whoever came this far.)";
            }
            if (graph == null) { graph = ScriptableObject.CreateInstance<DialogueGraph>(); graph.hideFlags = HideFlags.DontSave; graph.id = "dlg_pit_diary"; }
            graph.nodes = new[] { new DialogueNode { id = "entry", entry = true, entryConditions = new DialogueCondition[0], onEnter = new DialogueEffect[0], line = line,
                choices = new[] { new DialogueChoice { text = "Leave it.", next = null, conditions = new DialogueCondition[0], effects = new DialogueEffect[0] } } } };
            EventBus.Publish(new TalkToEvent
            {
                who = transform, name = "Scratched into the wall", voiceKey = "pit_diary",
                title = "The first prisoner · " + (index + 1) + " of " + n + " · you have read " + d.diaryRead.Count,
                graph = graph,
            });
        }

        /// <summary>The entries, top to bottom (the man's name was Ansel).</summary>
        public static readonly string[] Entries =
        {
            "Day 9. They say no one gets out. I say no one has tried properly. The slab goes down, so there is a down. I am going to find the bottom of it. — A.",
            "Floor 10. Traded my boots for a rope and a promise. The promise was worth more. People up here still talk. Lower down, they tell me, they stop.",
            "Eighteen. The walls sweat here. Drink what drips, not what pools. I learned that the hard way. Two days on my knees. — A.",
            "Twenty-six. A man named Tam is coming down with me. He laughs at everything. It helps more than food.",
            "Thirty-four. The food never gets this far. We eat what crawls. Tam says rats taste like chicken if you are hungry enough. He is lying.",
            "Forty-two. They took Tam in the night. I heard it and did nothing. I am still going down. I don't know what else to do. — A.",
            "Fifty. I have stopped counting days. I count floors. Floors are honest. The people here are not people any more.",
            "Fifty-eight. Singing, from far below. A child's voice. I thought I had gone mad. The others hear it too.",
            "Sixty-six. They say there is a girl at the bottom. Thrown down too young to be anything but quick. They say she bites.",
            "Seventy-four. Almost there. My hands shake. If I don't come back up — well. No one comes back up. That was the joke all along.",
            "The Bottom. I found her. A girl, cat's eyes, all bones and spite. I taught her what I know: how to wait, how to eat poison slow, how to climb. I'm too old to climb now. She isn't. Whoever you are, if you came down for her too — she was worth it. — Ansel",
        };
    }
}
