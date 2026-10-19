using System.Collections;
using Ashvale.Audio;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// The first sight of Sunwell after the long walk: the hero stops, sees walls, palms and smoke, the camera
    /// rises over the village, and the relief lands — civilization, finally. Plays at whatever hour it is.
    /// Skip = same end (the hero stands where they stopped).
    /// </summary>
    public class SunwellCutscene : StoryScene
    {
        Vector3 spot, returnPos;
        float returnYaw;
        Transform hero;

        public static void Play(Vector3 heroPos)
        {
            if (Cutscene.Active) return;
            var h = Player.Hero.Current;
            var s = Launch<SunwellCutscene>("Sunwell");
            s.spot = heroPos;
            if (h != null) { s.returnPos = h.transform.position; s.returnYaw = h.transform.eulerAngles.y; }
        }

        protected override IEnumerator Run()
        {
            yield return null;   // fields are set right after Launch
            Vector3 village = Desert.DesertClimate.Current != null ? Desert.DesertClimate.Current.villageCenter : Vector3.zero;
            Vector3 toVillage = village - spot; toVillage.y = 0f;
            if (toVillage.sqrMagnitude < 1f) toVillage = Vector3.forward;
            toVillage.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toVillage);
            Vector3 ground = Desert.Sandworm.Ground(spot);
            hero = HeroActor(ground);
            Face(hero, village);
            AudioDirector.MusicOverride = IsNight ? MusicKind.TownNight : MusicKind.TownDay2;
            cs.Letterbox(true);
            StartCoroutine(cs.Fade(Color.black, 0f, 0.8f));

            // 1 — over his shoulder: walls, palms, smoke on the horizon
            StartCoroutine(cs.Shot(() => ground - toVillage * 4.2f + side * 1.3f + Vector3.up * 1.7f, () => ground - toVillage * 2.8f + side * 1.0f + Vector3.up * 1.8f,
                                   () => village + Vector3.up * 3f, () => village + Vector3.up * 2.5f, 46f, 40f, 4.2f, 0.01f));
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, "Walls... palm trees... smoke from a cooking fire...", HeroPitch, 1.2f);

            // 2 — the camera rises over Sunwell
            StartCoroutine(cs.Shot(() => village - toVillage * 42f + side * 10f + Vector3.up * 18f, () => village - toVillage * 30f + side * 6f + Vector3.up * 12f,
                                   () => village + Vector3.up * 1.5f, () => village + Vector3.up * 2f, 50f, 46f, 5f, 0.005f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Say(heroName, "People. Real people!", HeroPitch, 1.4f);

            // 3 — on his face: the relief
            StartCoroutine(cs.Shot(() => ground + toVillage * 3.8f + side * 1.2f + Vector3.up * 1.35f, () => ground + toVillage * 3.3f + side * 1.0f + Vector3.up * 1.35f,
                                   () => Head(hero, 1.2f), () => Head(hero, 1.25f), 36f, 33f, 4f, 0.015f));
            yield return cs.Say(heroName, "Civilization... Finally. Water, shade — and maybe someone who knows the way home.", HeroPitch, 1.4f);
            // 4 — he walks on toward the gate; the name over the village
            StartCoroutine(Walk(hero, hero.position, Desert.Sandworm.Ground(ground + toVillage * 6f), 3f));
            StartCoroutine(cs.Shot(() => ground - toVillage * 6f + side * 2.2f + Vector3.up * 2.6f, () => ground - toVillage * 5f + side * 1.8f + Vector3.up * 2.8f,
                                   () => village + Vector3.up * 4f, () => village + Vector3.up * 4f, 44f, 42f, 3.5f, 0.005f));
            yield return cs.Title("SUNWELL", "A village in the Sunscar", 1.6f);
        }

        protected override void Finish()
        {
            if (!UI.DesertMap.HeroHasMap())
                Core.UIMessageEvent.Show("Pell, the caravan trader in the plaza, sells a map of the whole Sunscar.", new Color(1f, 0.9f, 0.7f));
            if (returnPos != Vector3.zero)
            {
                Vector3 village = Desert.DesertClimate.Current != null ? Desert.DesertClimate.Current.villageCenter : Vector3.zero;
                Vector3 d = village - returnPos;
                GameSession.PlaceHero(returnPos, d.sqrMagnitude > 1f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : returnYaw);
            }
        }
    }
}
