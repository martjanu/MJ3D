using Ashvale.Core;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// Nyx talks on the way up (2026-11-07, the user: "the quiet road up turns into a conversation"): a word on each new
    /// floor (what kind of floor, which stage of the Pit), and now and then something about herself, the Pit, the hero.
    /// Only while she follows him (<see cref="NyxCompanion"/>), never in a scene or a talk.
    /// </summary>
    public partial class PitManager
    {
        int nyxSaidFloor = -1;
        float nyxNext;
        int nyxIdle;

        static void NyxSays(string line) => UIMessageEvent.Show("Nyx: “" + line + "”", new Color(0.78f, 0.7f, 0.95f));

        void NyxTalkTick()
        {
            if (NyxCompanion.Current == null || World == null || Cinematics.Cutscene.Active || UI.DialogueWindow.IsOpen || Aboard) return;
            int f = HeroFloor;
            if (f != nyxSaidFloor)
            {
                nyxSaidFloor = f;
                nyxNext = Time.time + Random.Range(70f, 120f);
                string l = FloorWord(f);
                if (l != null) NyxSays(l);
                return;
            }
            if (Time.time < nyxNext) return;
            nyxNext = Time.time + Random.Range(90f, 150f);
            NyxSays(Idle[nyxIdle++ % Idle.Length]);
        }

        string FloorWord(int f)
        {
            switch (World.KindOf(f))
            {
                case FloorKind.Flooded: return "Wet feet. I spent a winter on a floor like this. You stop feeling your toes, then you stop minding.";
                case FloorKind.Collapsed: return "The ceiling came down here once. Nobody fixed it. Nobody fixes anything in here.";
                case FloorKind.Shrine: return "They still pray up here. I prayed too, the first year. Then I started climbing instead.";
                case FloorKind.Cages: return "Cages. The guards' joke. Don't look up for too long.";
            }
            if (World.DiaryIndex(f) >= 0) return "Ansel's marks. He scratched one of those on his way down. He told me about every one.";
            switch (World.Zone(f))
            {
                case PitZone.Hungry: return Random.value < 0.5f ? "Keep close. Down here they don't ask, they take." : "I can smell them watching us. Walk like you mean it.";
                case PitZone.Rot: return Random.value < 0.5f ? "The Rot. Don't drink from the floor. Don't eat anything that's moving." : "Halfway. My legs remember these stairs that aren't stairs.";
                case PitZone.Drip: return Random.value < 0.5f ? "Hear the water? Up here it's almost clean." : "People still share here, sometimes. Strange, isn't it?";
                default: return f <= 3 ? "Floor " + f + ". I can almost smell the kitchen." : Random.value < 0.5f ? "The Ledge. They eat first, so they think they're better." : "Light. Real light. Give me a moment.";
            }
        }

        static readonly string[] Idle =
        {
            "You fed me when you had nothing. Nobody does that down here. I'm still deciding what that makes you.",
            "Ansel taught me to wait. Waiting's a skill. So is knowing when to stop.",
            "When we're out, I want to see the sky. Not the square of it. All of it.",
            "The guards change at first grey. That's when the kitchen's loud. That's our door.",
            "Don't trust the quiet ones too much. Don't trust the loud ones at all.",
            "I used to count floors to fall asleep. Now I count them to stay awake.",
            "If they gas us before we're out, hold on to my sleeve. I mean it.",
        };
    }
}
