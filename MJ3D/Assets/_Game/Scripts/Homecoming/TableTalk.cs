using System.Collections.Generic;
using Ashvale.Dialogue;
using UnityEngine;
using Line = Ashvale.UI.TableTalkWindow.Line;
using Topic = Ashvale.UI.TableTalkWindow.Topic;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// The talk round the homestead's table (Chapter IX; the user's spec: serious, with humour — Ezra jokes, Nyx is dry
    /// and sharp, Vaelor calm; they all know the hero). The lines are Claude's; the user corrects them. Each topic talked
    /// through is a flag (<see cref="Flag"/>), so a load picks up where the talk was. "I'm with you" closes it.
    /// Also the dialogue hooks Vaelor's talk at the base uses (the table, the three lessons, setting off).
    /// </summary>
    public static class TableTalk
    {
        const string V = "Vaelor", E = "Ezra", N = "Nyx", H = "{hero}";
        public const string Revolutionaries = "Who are you people, really?", Government = "The government — who is it, really?",
                            EzraCaught = "How did they catch you, Ezra?", NyxCaught = "And you, Nyx?", Next = "What happens now?", Join = "I'm with you.";

        public static string Flag(string topic)
        {
            switch (topic)
            {
                case Revolutionaries: return "ch9_talk_who";
                case Government: return "ch9_talk_government";
                case EzraCaught: return "ch9_talk_ezra";
                case NyxCaught: return "ch9_talk_nyx";
                case Next: return "ch9_talk_next";
                default: return "ch9_talk_join";
            }
        }

        public static readonly Dictionary<string, Color> Colours = new Dictionary<string, Color>
        {
            [V] = new Color(0.82f, 0.72f, 1f), [E] = new Color(0.95f, 0.75f, 0.45f), [N] = new Color(0.7f, 0.8f, 0.85f), [H] = new Color(0.95f, 0.9f, 0.8f),
        };

        static Line L(string who, string text) => new Line(who, text);

        public static readonly Topic[] Topics =
        {
            new Topic { label = Revolutionaries, lines = new[]
            {
                L(V, "A few hundred people, all over the world, who don't think one man should own it."),
                L(E, "Plus a ship's worth of pirates, a hamlet full of cutthroats, and — as of tonight — one farm {boy}."),
                L(N, "Fewer than they think. More than they'd like."),
                L(H, "And the government calls that villainy."),
                L(V, "The government calls everything it can't buy villainy."),
            } },
            new Topic { label = Government, lines = new[]
            {
                L(V, "Four rulers who meet in the dark, and Aurelian Vane over all of them. He took the council forty years ago and never gave it back."),
                L(N, "Every law since has been written to keep him there. The Pit was his idea."),
                L(E, "So were the posters. Have you seen yours? They got your nose all wrong."),
                L(H, "I've seen it."),
                L(E, "Mine has a hat. I don't even own a hat."),
            } },
            new Topic { label = EzraCaught, lines = new[]
            {
                L(E, "Honestly? A girl in white and gold, on a dock in Vellmark, smiling at me. Then chains of light out of nowhere, and I couldn't move a finger."),
                L(V, "Chain magic. Mine. I taught it to her."),
                L(E, "...You taught the girl who put me in a cursed galleon's hold?"),
                L(V, "I didn't know what she was. None of us did."),
                L(H, "She's dead. At Ashvale's gate."),
                L(E, "...Well. Remind me never to take lessons from you, Vaelor."),
            } },
            new Topic { label = NyxCaught, lines = new[]
            {
                L(N, "Sold. Somebody wanted the price on my head more than they wanted me breathing. I'll find out who, one day."),
                L(N, "Eighty floors down, you learn patience. Then one day a fool walks into your cell and asks you the way out."),
                L(H, "You're welcome."),
                L(N, "I didn't say thank you."),
            } },
            new Topic { label = Next, after = new[] { Revolutionaries, Government }, lines = new[]
            {
                L(V, "We gather. Everyone who's left — Maren's people, the mountain folk, Saltreach, Ezra's crew. A camp far from any road."),
                L(E, "And then we go knocking on the government's front door. Politely. With a few hundred friends."),
                L(N, "\"Three will knock at the high door.\" You carried those words to Maren yourself."),
                L(V, "We leave when you're ready. Not before. Are you with us?"),
            } },
            new Topic { label = Join, after = new[] { Next }, closes = true, lines = new[]
            {
                L(H, "I came home to live quietly. ...Somebody's using my house as a war room. I don't think quiet's coming back."),
                L(H, "I'm with you."),
                L(V, "Good. Then first, you train — you'll not keep up with me as you are. Out in the yard."),
                L(E, "Welcome to the worst job in the world. The pay's terrible."),
                L(N, "Don't die. It's embarrassing for the rest of us."),
            } },
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Register()
        {
            DialogueActions.Register("c9_table", () => { if (HomeBase.Current != null) HomeBase.Current.OpenTalk(); });
            DialogueActions.Register("c9_course", () => { if (VaelorLessons.Current != null) VaelorLessons.Current.Course(); });
            DialogueActions.Register("c9_duel", () => { if (VaelorLessons.Current != null) VaelorLessons.Current.Duel(); });
            DialogueActions.Register("c9_focus", () => { if (VaelorLessons.Current != null) VaelorLessons.Current.Focus(); });
            DialogueActions.Register("c9_setoff", () => { if (HomeBase.Current != null) HomeBase.Current.SetOff(); });
            // Ezra's and Nyx's lessons (2026-11-27)
            DialogueActions.Register("c9_ezra_duel", () => { if (EzraLessons.Current != null) EzraLessons.Current.Sabre(); });
            DialogueActions.Register("c9_ezra_knives", () => { if (EzraLessons.Current != null) EzraLessons.Current.Knives(); });
            DialogueActions.Register("c9_ezra_boarding", () => { if (EzraLessons.Current != null) EzraLessons.Current.Boarding(); });
            DialogueActions.Register("c9_nyx_unseen", () => { if (NyxLessons.Current != null) NyxLessons.Current.Unseen(); });
            DialogueActions.Register("c9_nyx_key", () => { if (NyxLessons.Current != null) NyxLessons.Current.Key(); });
            DialogueActions.Register("c9_nyx_tail", () => { if (NyxLessons.Current != null) NyxLessons.Current.Tail(); });
        }
    }
}
