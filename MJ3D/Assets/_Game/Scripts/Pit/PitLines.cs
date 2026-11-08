using System.Collections.Generic;
using Ashvale.Dungeon;

namespace Ashvale.Pit
{
    /// <summary>
    /// What each prisoner has to say for themselves (backlog 58, 2026-11-08): two to four short lines of their own —
    /// why they're here, then something about the Pit, Nyx, the Bottom or the people who put them here. Friendlier near
    /// the top, bitter deep down. Fixed by their id, so the same prisoner says the same things. Talking never changes
    /// whether someone attacks (<see cref="PitTalk"/>).
    /// </summary>
    public static class PitLines
    {
        static readonly string[] WhyTop =
        {
            "Bread. Two loaves for my sister's children. They called it theft against the Crown.",
            "I owed the wrong man. He owed the magistrate. Here I am.",
            "I sang a song about the governor in a tavern. A funny song. Nobody laughed but me.",
            "Wrong street, wrong night, wrong face. That's all it takes in Vellmark.",
            "I was a clerk. I saw a ledger I wasn't meant to see.",
            "Poaching. One deer, in a bad winter. The Crown counts its deer.",
        };
        static readonly string[] WhyDeep =
        {
            "Doesn't matter what I did. Down here we're all the same thing: meat that hasn't stopped moving.",
            "I killed a man. He had it coming. So do you, maybe.",
            "They said smuggling. I said nothing. Silence buys you a deeper floor.",
            "I don't remember anymore. Ten years? Fifteen? The why wore off.",
            "I was a guard. Up there. Funny, isn't it? They don't like it when you talk.",
            "Ask the gas why I'm here. It's the one that keeps moving me.",
        };
        static readonly string[] PitTop =
        {
            "Share when you can. The slab remembers who shared — and so do people.",
            "Up here we still say good morning. Mostly.",
            "Count the days on the wall. When you stop counting, that's when it gets you.",
            "Eighty floors, they say. I've only seen twelve. Twelve's plenty.",
        };
        static readonly string[] PitDeep =
        {
            "Up there they eat first and call it fair. Down here we eat what's left. Even each other.",
            "The rot gets in your teeth, then your head. Watch the ones who smile.",
            "Nobody climbs out. Some climb up a floor. Then the gas puts them back.",
            "Light? Forget light. You learn the dark by smell.",
        };
        static readonly string[] NyxTop =
        {
            "There's a story about a girl at the Bottom. The guards still send food that far. Why would they?",
            "Someone down there whistles at night, they say. A woman. Nobody's seen her.",
        };
        static readonly string[] NyxDeep =
        {
            "The thing at the Bottom has eyes. I've seen them, once, from the slab. Didn't sleep for days.",
            "She's not a woman. A woman would be dead by now.",
        };
        static readonly string[] BottomTop =
        {
            "The Bottom's where the slab turns round. Nothing comes back from it but the slab.",
            "They say the water at the Bottom is black and there are fish in it. Blind ones.",
        };
        static readonly string[] BottomDeep =
        {
            "I've been close to the Bottom. It's quiet there. Too quiet. Like something's listening.",
            "Ride the slab to the end and you'll see why nobody does.",
        };
        static readonly string[] CrownTop =
        {
            "The Crown Council don't come down here. They don't even look down.",
            "Someone stabbed the governor, I heard. On Ruler's Day, in her own box. The guards were fuming.",
            "The Watch is busy hunting someone. 'The Sword', they call him. Good luck to him.",
        };
        static readonly string[] CrownDeep =
        {
            "Kings, councils, governors. They all piss downhill. And we're the bottom of the hill.",
            "If the Crown wanted us dead, we'd be dead. They want us forgotten. Worse.",
            "The governor's dead, they say. Good. Another one'll be fatter.",
        };

        /// <summary>This prisoner's own lines (2–4): why they're here first, then the rest. Deeper, bitter.</summary>
        public static List<string> Of(PitWorld w, PrisonerData p)
        {
            var list = new List<string>();
            if (w == null || p == null) return list;
            var z = w.Zone(p.floor);
            bool deep = z == PitZone.Rot || z == PitZone.Hungry || z == PitZone.Bottom || p.temper == 2;
            var r = new SeededRandom(w.Data.seed, "pit/lines:" + p.id);
            list.Add(r.Pick(deep ? WhyDeep : WhyTop));
            int more = r.RangeInclusive(1, 3);
            var pools = new List<string[]> { deep ? PitDeep : PitTop, deep ? NyxDeep : NyxTop, deep ? BottomDeep : BottomTop, deep ? CrownDeep : CrownTop };
            for (int i = 0; i < more && pools.Count > 0; i++)
            {
                int k = r.Range(0, pools.Count);
                list.Add(r.Pick(pools[k]));
                pools.RemoveAt(k);
            }
            return list;
        }
    }
}
