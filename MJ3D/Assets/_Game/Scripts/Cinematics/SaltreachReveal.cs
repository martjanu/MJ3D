using System.Collections;
using Ashvale.Audio;
using Ashvale.Coast;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter III opens: the last dune of the crossing. The hero climbs it hoping out loud — a port, ships, food,
    /// a bed — crests it, and the harbour below is dead: wrecks with their masts out of the water, the pier broken,
    /// dark windows, the lighthouse unlit, fog creeping in off the sea. "...What happened here?"
    /// </summary>
    public class SaltreachReveal : StoryScene
    {
        public const string SeenFlag = "ch3_reveal_seen";

        public static void Play() { Launch<SaltreachReveal>("Saltreach"); }

        static Vector3 T(float x, float z)
        {
            var t = Terrain.activeTerrain;
            float y = t != null ? t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y : 0f;
            return new Vector3(x, y, z);
        }

        protected override IEnumerator Run()
        {
            yield return null;
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            AudioDirector.MusicOverride = MusicKind.Crossing;
            AudioDirector.AmbienceOverride = AmbienceKind.None;
            DayNightLighting.OverrideHour = 16.2f;
            CoastWeather.Forced = CoastSky.Overcast;

            Vector3 below = T(SaltreachMap.DuneBelow.x, SaltreachMap.DuneBelow.z), crest = T(SaltreachMap.DuneCrest.x, SaltreachMap.DuneCrest.z);
            var hero = HeroActor(below);
            Face(hero, crest);

            // 1 — from below the dune: the hero climbs, nothing but sky ahead, hoping out loud
            StartCoroutine(Walk(hero, below, crest + (below - crest).normalized * 1.5f, 9f));
            StartCoroutine(cs.Shot(() => below + new Vector3(2.8f, 0.9f, -4.5f), () => crest + new Vector3(2.4f, 0.4f, -7f),
                                   () => Head(hero), () => Head(hero) + Vector3.up * 0.8f, 46f, 40f, 9f, 0.02f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, "Salt on the wind... gulls. It has to be a port.", HeroPitch, 1.2f);
            yield return cs.Say(heroName, "Ships. Food that isn't lizard. A real bed...", HeroPitch, 1.2f);
            yield return cs.Say(heroName, "...and someone who's heard of Ashvale.", HeroPitch, 1.4f);

            // 2 — the crest: the music dies, the camera rises over the shoulder, the bay opens up below
            AudioDirector.MusicOverride = MusicKind.None;
            AudioDirector.AmbienceOverride = AmbienceKind.Sea;
            hero.position = crest;
            Face(hero, new Vector3(crest.x, crest.y, crest.z + 50f));
            yield return cs.Shot(() => crest + new Vector3(1.1f, 1.9f, -2.4f), () => crest + new Vector3(3.5f, 8f, -5f),
                                 () => crest + new Vector3(0f, 1.6f, 10f), () => new Vector3(0f, 0f, 60f), 42f, 50f, 6.5f, 0.01f);
            yield return Cutscene.Wait(1.2f);

            // 3 — what's down there: the wrecks, the broken pier, the dark lighthouse, fog on the water
            yield return cs.Shot(() => new Vector3(-70f, 20f, -10f), () => new Vector3(-40f, 15f, 18f),
                                 () => SaltreachMap.WreckA + new Vector3(0f, 1f, 0f), () => SaltreachMap.WreckB + new Vector3(0f, 2f, 0f), 46f, 40f, 6f, 0.004f);
            yield return cs.Shot(() => new Vector3(80f, 14f, 30f), () => new Vector3(100f, 12f, 48f),
                                 () => SaltreachMap.Lighthouse + Vector3.up * 11f, () => SaltreachMap.Lighthouse + Vector3.up * 19f, 40f, 34f, 5f, 0.004f);
            yield return cs.Shot(() => new Vector3(-3f, 13f, -30f), () => new Vector3(-1f, 10f, -19f),
                                 () => new Vector3(0f, 2f, 10f), () => new Vector3(0f, 3f, 24f), 48f, 44f, 4.5f, 0.004f);

            // 4 — back on the hero
            StartCoroutine(cs.Shot(() => crest + new Vector3(-1.6f, 1.7f, 2.6f), () => crest + new Vector3(-1.2f, 1.65f, 2.1f),
                                   () => Head(hero), () => Head(hero), 38f, 34f, 4f, 0.01f));
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, "No smoke. No lights. Not one sail moving.", HeroPitch, 1.2f);
            yield return cs.Say(heroName, "...What happened here?", HeroPitch, 1.8f);

            AudioDirector.MusicOverride = MusicKind.CoastDay;
            StartCoroutine(cs.Shot(() => crest + new Vector3(4f, 10f, -9f), () => crest + new Vector3(6f, 22f, -18f),
                                   () => crest + Vector3.up, () => new Vector3(0f, 0f, 70f), 46f, 52f, 6f, 0.004f));
            yield return Cutscene.Wait(1.2f);
            yield return cs.Title("CHAPTER III", "Saltreach", 2.6f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            CoastWeather.Forced = null;
            var s = GameSession.Current;
            if (s == null) return;
            if (!CutsceneGallery.Testing)
            {
                s.Flags.Set(SeenFlag, true);
                // the crossing ends in the afternoon: daylight left to get down into town
                float h = s.Clock.Hour;
                if (h < 9f || h > 16.5f) s.Clock.AdvanceHours((15.5f - h + 24f) % 24f);
                Vector3 crest = T(SaltreachMap.DuneCrest.x, SaltreachMap.DuneCrest.z);
                GameSession.PlaceHero(crest, 0f);
            }
        }
    }
}
