using Ashvale.Npc;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// A home in Emberfall, seen and heard from outside (Chapter VIII; the user, 2026-11-17: "from 00:00 to 6 in the
    /// morning the lights in the houses are out and no sounds of people are heard; at other times, if an NPC is at home,
    /// they can be heard"). Stands at the home's door. Its window light burns in the dark hours before midnight and in
    /// the early morning, and is out from <see cref="QuietFrom"/> to <see cref="QuietUntil"/>. While somebody is indoors
    /// here and it isn't the quiet of the night, a voice comes through the logs now and then: a word, a laugh, a cough.
    /// </summary>
    public class HomeLife : MonoBehaviour
    {
        public const float QuietFrom = 0f, QuietUntil = 6f, LampFrom = 16.5f, MorningLampUntil = 8f;
        /// <summary>From this hour whoever is at home has gone to bed: no voice through the wall till <see cref="QuietUntil"/>
        /// (the user, 2026-11-24: "people make no sound at night till 6 once they've gone to sleep: I hear laughing").
        /// Everyone's home hour in Emberfall is 20:00 or later; the mage's tower, home from 17:00, talks till then.</summary>
        public const float AsleepFrom = 20f;
        const float HearWithin = 13f;

        public Light lamp;
        float nextLook, nextVoice;

        /// <summary>The dead of the night: every house dark and silent.</summary>
        public static bool Quiet(float hour) => hour >= QuietFrom && hour < QuietUntil;
        /// <summary>Is the window lit at this hour? (Never in the quiet hours; in the evening, and at first light.)</summary>
        public static bool LampLit(float hour) => !Quiet(hour) && (hour >= LampFrom || hour < MorningLampUntil);
        /// <summary>Can the people indoors be heard at this hour?</summary>
        public static bool Heard(float hour, bool someoneHome) => someoneHome && !Quiet(hour) && hour < AsleepFrom;

        void Update()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            var s = GameSession.Current;
            float hour = s != null && s.Clock != null ? s.Clock.Hour : 12f;
            bool lit = LampLit(hour);
            if (lamp != null && lamp.enabled != lit) lamp.enabled = lit;
            if (Time.time < nextVoice) return;
            nextVoice = Time.time + Random.Range(7f, 19f);
            var hero = Player.Hero.Current;
            if (hero == null || Cinematics.Cutscene.Active) return;
            float d = Vector3.Distance(hero.transform.position, transform.position);
            if (d > HearWithin || !Heard(hour, SomeoneHome()) || !EmberfallPeople.Heard(transform.position, HearWithin)) return;   // (not from outside the palisade)
            // through a log wall: quiet, low, and quieter with every step away
            float k = 1f - d / HearWithin;
            float roll = Random.value;
            var kind = roll < 0.5f ? Audio.SfxKind.Greet : roll < 0.75f ? Audio.SfxKind.Laugh : Audio.SfxKind.Cough;
            Audio.AudioDirector.Play(kind, 0.1f + 0.2f * k, Random.Range(0.82f, 0.95f), transform.position);
        }

        /// <summary>Is one of the village's people behind this door now?</summary>
        public bool SomeoneHome()
        {
            foreach (var n in NpcBrain.All)
                if (n != null && n.HomeSpotId != null && (n.transform.position - transform.position).sqrMagnitude < 9f) return true;
            return false;
        }
    }
}
