using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The day's clock on the march (design §15, <see cref="MarchDay"/>): the game clock runs at the march's pace (dawn
    /// to dusk in about 25 real minutes); Vaelor warns at 85 % and 95 %; at dusk, still short of the camp, he keeps his
    /// word — a portal opens over the hero and a stone drops out of it ("Vaelor Keeps His Word"). A death like any
    /// other: back to the last camp, the day again.
    /// </summary>
    public class JungleDay : MonoBehaviour
    {
        int given;
        bool stoning;

        public static float Progress => GameSession.Current != null ? MarchDay.Progress(GameSession.Current.Clock.Hour) : 0f;

        void OnDisable() => GameSession.ClockSpeed = 1f;

        void Update()
        {
            var s = GameSession.Current;
            var hero = Hero.Current;
            bool marching = AssaultStory.Has(AssaultStory.Marching);
            GameSession.ClockSpeed = marching && s != null ? MarchDay.ClockSpeed(s.Clock.DayLengthSeconds) : 1f;
            if (!marching || s == null || hero == null || !hero.IsAlive || Cinematics.Cutscene.Active || stoning) { if (!marching) given = 0; return; }
            int due = MarchDay.Due(MarchDay.Progress(s.Clock.Hour), given);
            if (due == 0) return;
            given = due;
            var v = JungleWalker.Find("Vaelor");
            if (due == 1) Warn(v, "The light's going. The camp's still ahead of us. Move.");
            else if (due == 2) Warn(v, "{name}. Dusk is minutes away. I told you what happens.");
            else StartCoroutine(Stone(hero));
        }

        static void Warn(JungleWalker v, string line)
        {
            if (v != null) SpeechBubble.Say(v.transform, "Vaelor", line, JungleWalker.Colour(JungleWalker.Who.Vaelor));
            UIMessageEvent.Show("Vaelor: “" + line.Replace("{name}", GameSession.Current != null ? GameSession.Current.HeroName : "you") + "”", new Color(0.82f, 0.72f, 1f));
        }

        /// <summary>Dusk, and not at the camp: the portal, the stone.</summary>
        IEnumerator Stone(Hero hero)
        {
            stoning = true;
            yield return Cinematics.VaelorKeepsHisWordScene.PlayAndWait(hero);
            if (hero != null && hero.IsAlive) { hero.Damageable.HealthFloor = 0f; hero.Damageable.Invulnerable = false; hero.Damageable.Kill(); }
            stoning = false;
        }
    }
}
