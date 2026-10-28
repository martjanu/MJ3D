using System.Collections;
using Ashvale.Audio;
using Ashvale.Homestead;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// 0-1 "Nothing ever happens here": dawn over the homestead — the pond, the horse in her meadow, the house under the
    /// trees — and the hero waking in his bed, talking to himself: the same quiet days, alone; he needs something new.
    /// "...but first, the chores. And then — maybe it's finally time to go." Then the tutorial's first step.
    /// </summary>
    public class HomesteadOpening : StoryScene
    {
        public static void Play() => Launch<HomesteadOpening>("Nothing Ever Happens Here");
        Hero hidden;

        protected override IEnumerator Run()
        {
            yield return null;
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 6.3f;
            AudioDirector.MusicOverride = MusicKind.Title;
            AudioDirector.AmbienceOverride = AmbienceKind.Village;
            hidden = Hero.Current; if (hidden != null) hidden.gameObject.SetActive(false);
            var m = HomesteadManager.Current;

            // the pond in the first light, mist on the water
            Vector3 pond = HomesteadMap.Pond;
            StartCoroutine(cs.Fade(Color.black, 0f, 2f));
            yield return cs.Shot(() => pond + new Vector3(18f, 4f, -16f), () => pond + new Vector3(12f, 3.2f, -10f), () => pond + Vector3.up * 0.5f, () => pond + new Vector3(-4f, 1f, 6f), 44f, 40f, 5.5f, 0.004f);
            // the horse, grazing
            Vector3 horse = m != null && m.Horse != null ? m.Horse.position : HomesteadMap.Horse;
            yield return cs.Shot(() => horse + new Vector3(-7f, 2.2f, -6f), () => horse + new Vector3(-5f, 1.8f, -4f), () => horse + Vector3.up * 1.2f, () => horse + Vector3.up * 1.2f, 42f, 38f, 4.5f, 0.004f);
            // the house in its clearing, the forest all round
            Vector3 house = HomesteadMap.House;
            yield return cs.Shot(() => house + new Vector3(-26f, 14f, -30f), () => house + new Vector3(-14f, 7f, -20f), () => house + Vector3.up * 2f, () => house + Vector3.up * 2f, 48f, 42f, 6f, 0.003f);
            yield return cs.Fade(Color.black, 1f, 0.8f);

            // in the bedroom: he lies there a moment, then sits up
            Vector3 bed = HomesteadMap.Bed;
            var hero = HeroActor(bed + new Vector3(0f, 0f, -1.3f));
            hero.rotation = Quaternion.Euler(0f, 180f, 0f);
            Vector3 eye = bed + new Vector3(2.8f, 2.3f, -2.6f);
            StartCoroutine(cs.Shot(() => eye, () => eye + new Vector3(-0.6f, -0.3f, 0.4f), () => Head(hero), () => Head(hero), 40f, 36f, 14f, 0.01f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return cs.Say(heroName, "...Morning. Same birds. Same light on the same wall.", HeroPitch, 1.1f);
            yield return cs.Say(heroName, "Feed the horse, mend the fence, fish, eat, sleep. Nobody up the road for a month. Nothing ever happens here.", HeroPitch, 1.5f);
            yield return cs.Say(heroName, "I'm not old. I could still see something — Ashvale, the coast, anywhere with people in it.", HeroPitch, 1.3f);
            yield return cs.Say(heroName, "...but first, the chores. And then — maybe it's finally time to go.", HeroPitch, 1.4f);
            yield return cs.Title("CHAPTER 0", "The Quiet Life", 2.2f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            AudioDirector.MusicOverride = null; AudioDirector.AmbienceOverride = null;
            if (hidden != null) hidden.gameObject.SetActive(true);
            GameSession.PlaceHero(HomesteadMap.Bed + new Vector3(0f, 0f, -1.3f), 180f);
            var s = GameSession.Current;
            if (s != null && !CutsceneGallery.Testing && s.Quests.StateOf(HomesteadManager.QWake) == Quests.QuestState.Unavailable) s.StartQuest(HomesteadManager.QWake);
        }
    }

    /// <summary>
    /// 0-2 "Wolves at Dusk": the chores done, the light going; a howl, eyes at the forest edge, three wolves slinking out
    /// toward the meadow, the horse rearing at the fence. Then the fight (<see cref="WolvesAtDusk"/>): protect your horse.
    /// It plays again whenever the fight restarts.
    /// </summary>
    public class WolvesAtDuskCutscene : StoryScene
    {
        public static void Play() => Launch<WolvesAtDuskCutscene>("Wolves at Dusk");
        Hero hidden;

        protected override IEnumerator Run()
        {
            yield return null;
            cs.Letterbox(true);
            hidden = Hero.Current; if (hidden != null) hidden.gameObject.SetActive(false);
            DayNightLighting.OverrideHour = WolvesAtDusk.DuskHour + 0.3f;
            var m = HomesteadManager.Current;
            Vector3 horse = m != null && m.Horse != null ? m.Horse.position : HomesteadMap.Horse;
            // the cameras stand in the clearing and look out at the trees where the den is (the den itself is in the forest)
            Vector3 outward = new Vector3(HomesteadMap.WolfDen.x, 0f, HomesteadMap.WolfDen.z).normalized;
            Vector3 den = outward * (HomesteadMap.ClearingRadius - 6f);

            // the light going over the clearing; a howl somewhere in the trees
            StartCoroutine(cs.Fade(Color.black, 0f, 1.2f));
            AudioDirector.Play(SfxKind.BossRoar, 0.55f, 2.3f);
            yield return cs.Shot(() => den - outward * 30f + Vector3.up * 8f, () => den - outward * 24f + Vector3.up * 6f, () => den + Vector3.up, () => den + Vector3.up, 46f, 42f, 3.6f, 0.004f);

            // eyes at the forest edge, then the wolves come out of the trees
            var wolves = new Transform[WolvesAtDusk.WolfCount];
            for (int i = 0; i < wolves.Length; i++)
            {
                var w = new GameObject("Wolf " + i).transform;
                w.SetParent(actors, false);
                AI.CreatureVisual.Build(AI.CreatureKind.Jackal, w, WolvesAtDusk.WolfGrey, 1.15f, WolvesAtDusk.WolfModel);
                wolves[i] = w;
            }
            Vector3 toHorse = (horse - den); toHorse.y = 0f; toHorse.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toHorse);
            for (int i = 0; i < wolves.Length; i++)
            {
                Vector3 from = den + outward * 5f + side * (i - 1) * 2.4f;
                StartCoroutine(Walk(wolves[i], from, from + toHorse * 9f, 4.2f + i * 0.3f));
            }
            AudioDirector.Play(SfxKind.BossRoar, 0.45f, 2.6f);
            yield return cs.Shot(() => den - outward * 13f + side * 3f + Vector3.up * 1.6f, () => den - outward * 11f + side * 3f + Vector3.up * 1.2f, () => den + Vector3.up * 0.6f, () => den + toHorse * 5f + Vector3.up * 0.6f, 40f, 34f, 4.4f, 0.006f);

            // the horse: up on her hind legs at the fence
            var h = m != null ? m.Horse : null;
            Quaternion rest = h != null ? h.rotation : Quaternion.identity;
            yield return cs.Shot(() => horse + new Vector3(-6f, 2f, -5f), () => horse + new Vector3(-5f, 1.7f, -4f), () => horse + Vector3.up * 1.3f, () => horse + Vector3.up * 1.6f, 42f, 38f, 0.1f, 0f);
            for (float t = 0f; t < 1.6f && h != null; t += Time.unscaledDeltaTime)
            {
                h.rotation = rest * Quaternion.Euler(-28f * Mathf.Sin(Mathf.Clamp01(t / 1.6f) * Mathf.PI), 0f, 0f);
                yield return null;
            }
            if (h != null) h.rotation = rest;
            yield return cs.Say(heroName, "Wolves — and they're going for her. Not tonight.", HeroPitch, 1.2f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            if (hidden != null) hidden.gameObject.SetActive(true);
            if (!CutsceneGallery.Testing && WolvesAtDusk.Current != null) WolvesAtDusk.Current.StartFight();
        }
    }

    /// <summary>
    /// 0-3 "Departure": the horse hitched, the hero climbs onto the cart, and it rolls out of the yard and down the
    /// forest road toward Ashvale. Then Chapter I opens as it always did — the newcomer arriving on a cart.
    /// </summary>
    public class HomesteadDeparture : StoryScene
    {
        public static void Play() => Launch<HomesteadDeparture>("Departure");
        Hero hidden; Transform wagon;

        protected override IEnumerator Run()
        {
            yield return null;
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            DayNightLighting.OverrideHour = 8f;
            AudioDirector.MusicOverride = MusicKind.Title;
            hidden = Hero.Current; if (hidden != null) hidden.gameObject.SetActive(false);
            var m = HomesteadManager.Current;
            if (m != null && m.Horse != null) m.Horse.gameObject.SetActive(false);   // she's in the shafts now
            var parked = GameObject.Find("Cart (parked)"); if (parked != null) parked.SetActive(false);

            Vector3 start = HomesteadMap.Cart;
            var w = Resources.Load<GameObject>("Visuals/Wagon");
            wagon = (w != null ? Instantiate(w, start, Quaternion.identity) : Dungeon.KitProps.Spawn("Cart", actors, start, 0f, 1.15f)).transform;
            wagon.SetParent(actors, true);
            WagonGait.On(wagon.gameObject);   // the horse walks, the wheels turn
            Vector3 a = start, b = HomesteadMap.RoadOut, c = HomesteadMap.RoadBend, d = HomesteadMap.RoadForest;
            wagon.rotation = Quaternion.LookRotation(b - a);
            var hero = HeroActor(start + Vector3.left * 1.6f);
            Face(hero, start);

            // he looks back at the house once, then climbs up
            Vector3 eye = start + new Vector3(-5f, 2.2f, 4f);
            StartCoroutine(cs.Shot(() => eye, () => eye + new Vector3(1f, 0f, -1f), () => Head(hero), () => Head(hero), 40f, 36f, 6f, 0.01f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            Face(hero, HomesteadMap.House);
            yield return cs.Say(heroName, "Door's shut. Fire's out. ...That's it, then.", HeroPitch, 1.2f);
            yield return cs.Fade(Color.black, 1f, 0.5f);
            hero.SetParent(wagon, true); hero.localPosition = new Vector3(0f, 0.9f, 1.4f); hero.localRotation = Quaternion.identity;   // on the box seat
            yield return cs.Fade(Color.black, 0f, 0.6f);

            // out of the yard and down the road, the camera dropping back as the trees close in
            float secs = 16f;
            StartCoroutine(Roll(wagon, a, b, c, d, secs));
            yield return cs.Shot(() => wagon.position + wagon.rotation * new Vector3(4f, 2.4f, -5f), () => wagon.position + wagon.rotation * new Vector3(6f, 3.2f, -9f),
                                 () => wagon.position + Vector3.up * 1.2f, () => wagon.position + Vector3.up * 1.2f, 42f, 46f, 7f, 0.004f);
            yield return cs.Say(heroName, "Ashvale. Two days, the pedlar said. Let's see what two days away looks like.", HeroPitch, 1.4f);
            Vector3 stay = HomesteadMap.RoadBend + new Vector3(-6f, 3.5f, 4f);
            yield return cs.Shot(() => stay, () => stay + Vector3.up * 1.5f, () => wagon.position + Vector3.up, () => wagon.position + Vector3.up, 44f, 36f, 6f, 0.003f);
            yield return cs.Fade(Color.black, 1f, 1.6f);
        }

        static IEnumerator Roll(Transform t, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float seconds)
        {
            Vector3 P(float k) { Vector3 ab = Vector3.Lerp(a, b, k), bc = Vector3.Lerp(b, c, k), cd = Vector3.Lerp(c, d, k); Vector3 abc = Vector3.Lerp(ab, bc, k), bcd = Vector3.Lerp(bc, cd, k); return Vector3.Lerp(abc, bcd, k); }
            for (float x = 0f; x < 1f && t != null; x += Time.unscaledDeltaTime / seconds)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, x * 1.05f));
                Vector3 p = P(k), n = P(Mathf.Min(1f, k + 0.01f)); Vector3 dir = n - p; dir.y = 0f;
                t.position = p + Vector3.up * Mathf.Abs(Mathf.Sin(x * 40f)) * 0.03f;
                if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Sin(x * 30f) * 1f, 0f, Mathf.Sin(x * 23f) * 1.5f);
                yield return null;
            }
        }

        protected override void Finish()
        {
            DayNightLighting.OverrideHour = -1f;
            AudioDirector.MusicOverride = null;
            if (hidden != null) hidden.gameObject.SetActive(true);
            var s = GameSession.Current;
            if (s != null && !CutsceneGallery.Testing) s.BeginChapter1();
        }
    }
}
