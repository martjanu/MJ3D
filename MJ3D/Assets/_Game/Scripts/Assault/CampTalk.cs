using System.Collections.Generic;
using UnityEngine;
using Line = Ashvale.UI.TableTalkWindow.Line;
using Topic = Ashvale.UI.TableTalkWindow.Topic;

namespace Ashvale.Assault
{
    /// <summary>
    /// Chapter XI's talks round the fire, in Chapter IX's table-talk window (design §2, §9; the user's spec for the
    /// Three: serious, with humour — Ezra jokes, Nyx is dry and sharp, Vaelor calm). The first night, on the river
    /// bank: who got out, what now, the plan without boats, why Vaelor doesn't fold them there; it ends "We go at first
    /// light". The last night, cold in the reeds before the assault. The lines are Claude's; the user corrects them.
    /// Each topic talked through is a flag, so a load picks up where the talk was.
    /// </summary>
    public static class CampTalk
    {
        const string V = "Vaelor", E = "Ezra", N = "Nyx", H = "{hero}";

        public static readonly Dictionary<string, Color> Colours = Homecoming.TableTalk.Colours;

        static Line L(string who, string text) => new Line(who, text);

        // ---------------- the first night, the river bank
        public const string WhoGotOut = "Did anyone else get out?", WhatNow = "What now?", NoBoats = "No boats. How do we cross?",
                            WhyNotFold = "Why not just fold us there, Vaelor?", FirstLight = "We go at first light.";

        public static readonly Topic[] RiverBank =
        {
            new Topic { label = WhoGotOut, lines = new[]
            {
                L(N, "Some. I saw torches going down the far trunks before the tree went. Not how many."),
                L(E, "Bram's too stubborn to die in a fire. Garrick's too slow to have been near it."),
                L(V, "We'll learn who later. Not from here, and not tonight."),
                L(H, "And if they're..."),
                L(V, "Then we make what they died for worth it."),
            } },
            new Topic { label = WhatNow, lines = new[]
            {
                L(E, "Now? Now I wring out my boots."),
                L(N, "Now they think we're dead, or running. Neither is true. That's the only thing we've got."),
                L(V, "The Capital is two days east of here, on foot. Through the jungle, no roads."),
                L(H, "Four of us. Against the Capital."),
                L(E, "When you put it like that it sounds bad. Say it the other way round."),
            } },
            new Topic { label = NoBoats, after = new[] { WhatNow }, lines = new[]
            {
                L(V, "We don't cross. We go under. The plans showed the old drains: they run out under the lake bed to a pipe on the near shore."),
                L(N, "Sewers. Of course it's sewers."),
                L(E, "Every great assault in history smelled of something."),
                L(V, "One of us goes under. The others go over the walls, their own ways. We'll settle who does what when we can see them."),
            } },
            new Topic { label = WhyNotFold, lines = new[]
            {
                L(V, "Because when we get there I will need every drop of it. A ward to break, people to pull out of trouble. Folding four of us that far would leave me empty for days."),
                L(E, "So we walk. Through the jungle. With the crocodiles."),
                L(V, "With the crocodiles."),
                L(N, "I'll walk in front. You two are loud."),
            } },
            new Topic { label = FirstLight, after = new[] { WhatNow, NoBoats }, closes = true, lines = new[]
            {
                L(V, "Sleep while you can. We go at first light."),
                L(V, "And one thing, all of you. We keep moving. Two days, a camp each dusk. Fall behind and the jungle has you."),
                L(E, "Is that a warning, or a threat?"),
                L(V, "Follow us. If you fall too far behind, I'll kill you myself. It'll be kinder than what's out there."),
                L(N, "He's joking."),
                L(V, "I'm not."),
            } },
        };

        // ---------------- the last night, the reeds
        public const string Tomorrow = "Tomorrow, then.", IfItGoesWrong = "If it goes wrong?", After = "And after?", Sleep = "Get some sleep.";

        public static readonly Topic[] Reeds =
        {
            new Topic { label = Tomorrow, lines = new[]
            {
                L(V, "Dusk. The rain's coming in from the west; the old ones in the reeds smell it. We go when it does."),
                L(N, "The bell on the Harbour Wall is mine. Nobody rings it."),
                L(E, "The Water Gate's mine. Everybody hears that."),
                L(V, "The ward on the Iron Gate is mine. And you, {name} — under it all. You open the second gate."),
            } },
            new Topic { label = IfItGoesWrong, lines = new[]
            {
                L(E, "Then I'll be very loud for a very long time."),
                L(N, "Then you keep going. Nobody turns back for anybody."),
                L(V, "I'll be watching all of you from the rooftops. If I can pull you out, I will. If I can't..."),
                L(H, "Then we keep going."),
                L(N, "Good. You're learning."),
            } },
            new Topic { label = After, lines = new[]
            {
                L(E, "A ship. Mine again. A long way from anybody's walls."),
                L(N, "...I'll find who sold me. Then I'll sleep for a week."),
                L(V, "I'd like to see my mother's grave with nobody hunting me. Just once."),
                L(E, "And you, farm {boy}?"),
                L(H, "My house. Somebody owes me a table."),
                L(E, "Fair."),
            } },
            new Topic { label = Sleep, after = new[] { Tomorrow }, closes = true, lines = new[]
            {
                L(V, "No fire tonight; they'd see it from the walls. Sleep cold, and sleep anyway."),
                L(N, "Wake me at dusk. Not before."),
            } },
        };

        public static string Flag(string label) => "ch11_talk_" + Slug(label);

        static string Slug(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s.ToLowerInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c); else if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_');
            return sb.ToString().TrimEnd('_');
        }
    }
}
