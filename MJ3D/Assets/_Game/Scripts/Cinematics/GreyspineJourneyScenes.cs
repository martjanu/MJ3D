using System.Collections;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Mountain;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    // Chapter VIII's way through the mountains (ashvale-chapter8-design.md, "Cutscenes"): the way in, the first snow,
    // Emberfall and Wren, the golem waking, the cave-in, the waterfall, leaving Emberfall, the way down and time to go home. The secret room is in GreyspineCutscenes.cs.

    /// <summary>8.1 Into the mountains: from behind him on the last of the road, up and out over the foothills to the
    /// snow on the peaks.</summary>
    public class EnterMountainsScene : GreyScene
    {
        public static void Play() => Launch<EnterMountainsScene>("Into the Mountains");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 p = hero.position, f = Flat(hero.forward), r = Vector3.Cross(Vector3.up, f);
            StartCoroutine(Walk(hero, p, p + f * 5f, 7f));
            StartCoroutine(cs.Shot(() => p - f * 2.6f + r * 0.9f + Up(1.6f), () => p - f * 7f + r * 3f + Up(10f),
                                   () => p + f * 4f + Up(1.4f), () => p + f * 70f + Up(32f), 40f, 54f, 10f, 0.003f));
            yield return cs.Fade(Color.black, 0f, 1.4f);
            AudioDirector.Play(SfxKind.Howl, 0.25f, 0.7f, p + f * 60f);   // far off, the wind in the rocks
            yield return Cutscene.Wait(1.6f);
            yield return cs.Title("The Greyspine", "Chapter VIII", 1.6f);
            yield return cs.Say(heroName, "Mountains. Real ones. Snow on every top, and the road just... gives up.", HeroPitch, 0.6f);
            yield return cs.Say(heroName, "Maren said there's a town up there that doesn't ask questions. Emberfall.", HeroPitch, 0.6f);
            yield return cs.Say(heroName, "Keep warm. Keep dry. Keep walking. How hard can it be.", HeroPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish() { }
    }

    /// <summary>8.2 The first snow (the high pass, the first time): flakes come down out of a grey sky; he holds out a
    /// hand and feels the cold for what it is. The snow keeps falling after.</summary>
    public class FirstSnowScene : GreyScene
    {
        public static void Play() => Launch<FirstSnowScene>("First Snow");

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            if (MountainClimate.Current != null) MountainClimate.Current.BeginSnow(Survival.Snowfall.Light);
            yield return null;
            var hero = HeroHere();
            Vector3 p = hero.position, f = Flat(hero.forward), r = Vector3.Cross(Vector3.up, f);
            // in front of him, low, looking up past his face into the falling snow
            StartCoroutine(cs.Shot(() => p + f * 2.4f + r * 0.6f + Up(1.2f), () => p + f * 2.0f + r * 0.5f + Up(1.0f),
                                   () => p + Up(1.7f), () => p + Up(3.5f) - f * 2f, 40f, 46f, 9f, 0.003f));
            yield return Cutscene.Wait(1.4f);
            var anim = Anim(hero); if (anim != null) anim.SetTrigger("Interact");   // a hand out, palm up
            yield return cs.Say(heroName, "Snow.", HeroPitch, 0.5f);
            yield return cs.Say(heroName, "It doesn't melt on my glove. That's how cold it is up here.", HeroPitch, 0.6f);
            StartCoroutine(cs.Shot(() => p - f * 5f + r * 3f + Up(4f), () => p - f * 8f + r * 4f + Up(7f), () => p + Up(1.2f), () => p + f * 30f + Up(8f), 46f, 52f, 7f, 0.003f));
            yield return cs.Say(heroName, "Wet boots, a wet coat, and a night out here would finish me. I need a fire, and warmer things to wear.", HeroPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish()
        {
            if (MountainClimate.Current != null && !CutsceneGallery.Active) MountainClimate.Current.BeginSnow(Survival.Snowfall.Light);
        }
    }

    /// <summary>8.3 Emberfall (the first time he walks in): a look over the town under the high crossing — the tower, the
    /// refugees' smoke — then a young woman with a mage's satchel stops in front of him and looks at him a moment too
    /// long. Wren Morne. (She's met for real in her dialogue; this only puts her face to the name.)</summary>
    public class EmberfallArrivalScene : GreyScene
    {
        public static void Play() => Launch<EmberfallArrivalScene>("Emberfall");

        GameObject hidden;
        Vector3 wrenEnd, heroAt;
        bool met;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var town = Object.FindFirstObjectByType<EmberfallPeople>();
            var hero = HeroHere();
            Vector3 c = town != null ? town.transform.position : hero.position + Flat(hero.forward) * 20f;
            StartCoroutine(cs.Orbit(() => c, 210f, 150f, 42f, 34f, 22f, 15f, Up(2f), 50f, 46f, 8f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            yield return cs.Title("Emberfall", "The last town under the high crossing", 1.6f);
            // Wren: out of the street towards him
            Vector3 p = hero.position, toTown = Flat(c - p), side = Vector3.Cross(Vector3.up, toTown);
            var real = Person(GreyspineStory.WrenNpc);
            if (real != null) { real.gameObject.SetActive(false); hidden = real.gameObject; }
            wrenEnd = p + toTown * 1.8f + side * 0.3f; heroAt = p; met = true;
            var wren = Actor("V5_wren", "Wren Morne", p + toTown * 6f + side * 1.5f, Color.white);
            Face(hero, wren.position);
            StartCoroutine(Walk(wren, wren.position, p + toTown * 1.8f + side * 0.3f, 2.6f));
            StartCoroutine(cs.Shot(() => OverShoulder(hero, wren, 1.0f, 2.0f, 1.9f), () => OverShoulder(hero, wren, 0.9f, 1.7f, 1.8f),
                                   () => Head(wren), () => Head(wren), 38f, 34f, 6f, 0.003f));
            yield return Cutscene.Wait(2.6f);
            Face(wren, hero.position);
            yield return cs.Say("Wren Morne", "You came up the foothills? On foot, in this? Nobody comes that way any more.", WrenPitch, 0.5f);
            yield return cs.Say(heroName, "I was told there's a town up here that doesn't ask questions.", HeroPitch, 0.4f);
            StartCoroutine(cs.Shot(() => OverShoulder(wren, hero, 1.0f, 2.0f, 1.9f), () => OverShoulder(wren, hero, 0.9f, 1.7f, 1.8f), () => Head(hero), () => Head(hero), 38f, 34f, 6f, 0.003f));
            yield return cs.Say("Wren Morne", "Then you were told right. We don't ask. ...You look like someone I used to know, that's all.", WrenPitch, 0.6f);
            yield return cs.Say("Wren Morne", "Get warm first, you're blue. I'm Wren. When you've thawed, come and find me.", WrenPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish()
        {
            if (hidden != null) hidden.SetActive(true);
            // she's still standing where she stopped in front of him, and walks back to her place from there
            var town = Object.FindFirstObjectByType<EmberfallPeople>();
            if (met && town != null && !CutsceneGallery.Active) town.WalkBackFrom(GreyspineStory.WrenNpc, wrenEnd, heroAt);
        }
    }

    /// <summary>8.4 The crystal golem wakes (the mine's bottom level, the first time he comes near it): the violet in the
    /// rock pulses, the heap of crystal stands up.</summary>
    public class GolemWakesScene : GreyScene
    {
        static Transform golemAt;
        public static void Play(Transform golem) { golemAt = golem; Launch<GolemWakesScene>("The Crystal Golem"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 g = golemAt != null ? golemAt.position : hero.position + Flat(hero.forward) * 10f;
            Vector3 toG = Flat(g - hero.position), side = Vector3.Cross(Vector3.up, toG);
            Face(hero, g);
            var glow = new GameObject("Crystal Glow").AddComponent<Light>();
            glow.transform.SetParent(actors, false); glow.transform.position = g + Up(2.5f);
            glow.type = LightType.Point; glow.range = 14f; glow.color = new Color(0.7f, 0.35f, 1f); glow.intensity = 0f; glow.shadows = LightShadows.None;
            StartCoroutine(cs.Shot(() => hero.position - toG * 2.2f + side * 0.9f + Up(1.7f), () => hero.position - toG * 1.6f + side * 0.7f + Up(1.6f),
                                   () => g + Up(1.5f), () => g + Up(2.5f), 42f, 38f, 5f, 0.003f));
            yield return cs.Say(heroName, "The whole hall's humming. That heap of crystal in the middle...", HeroPitch, 0.3f);
            for (int i = 0; i < 3; i++)
            {
                AudioDirector.Play(SfxKind.Rumble, 0.6f, 0.6f + i * 0.1f, g);
                for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime) { glow.intensity = Mathf.Sin(t / 0.7f * Mathf.PI) * (3f + i * 2f); yield return null; }
            }
            // up close on it as it stands
            StartCoroutine(cs.Shot(() => g + toG * -5f + side * 3f + Up(1f), () => g + toG * -6.5f + side * 3.5f + Up(1.4f), () => g + Up(2f), () => g + Up(4f), 40f, 48f, 3f, 0.004f));
            glow.intensity = 6f;
            cs.Shake(0.5f);
            AudioDirector.Play(SfxKind.BossRoar, 1f, 0.55f, g);
            VFX.SpellVfx.Burst(g + Up(1f), 2.5f, new Color(0.7f, 0.4f, 1f));
            yield return Cutscene.Wait(2.2f);
            yield return cs.Say(heroName, "...That's not a heap.", HeroPitch, 0.8f);
        }

        protected override void Finish() { if (!CutsceneGallery.Active) GreyspineStory.Mark(GreyspineStory.SawGolem); }
    }

    /// <summary>8.5 The cave-in (the golem dead): the crystal's hum swells, the government's old charges go off one after
    /// another up the shaft, the way out comes down, and the floor under him cracks open. Then the fall (the caves,
    /// <see cref="MineIncident"/>; skipped or not).</summary>
    public class CaveInScene : GreyScene
    {
        static System.Action after;
        public static void Play(System.Action then) { after = then; Launch<CaveInScene>("The Cave-in"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 p = hero.position, f = Flat(hero.forward), r = Vector3.Cross(Vector3.up, f);
            StartCoroutine(cs.Shot(() => p + f * 3f + r * 1.2f + Up(1.4f), () => p + f * 2.6f + r * 1f + Up(1.5f), () => p + Up(1.5f), () => p + Up(2.2f), 40f, 38f, 4f, 0.004f));
            AudioDirector.Play(SfxKind.Rumble, 0.7f, 0.5f, p);
            yield return cs.Say(heroName, "It's still humming. Louder. The golem's gone, so what—", HeroPitch, 0.1f);
            for (int i = 0; i < 4; i++)
            {
                AudioDirector.Play(SfxKind.Thud, 1f, Random.Range(0.45f, 0.6f));
                cs.Shake(0.3f + i * 0.12f);
                VFX.SpellVfx.Burst(p + Random.insideUnitSphere * 5f + Up(4f), 1.2f, new Color(0.5f, 0.45f, 0.4f));
                yield return Cutscene.Wait(0.8f);
            }
            yield return cs.Say(heroName, "Charges. Someone wired this place to come down!", HeroPitch, 0.1f);
            // high, looking down on him as the floor goes
            StartCoroutine(cs.Shot(() => p + Up(7f) - f * 2f, () => p + Up(9f) - f * 2.5f, () => p, () => p + Up(-2f), 50f, 58f, 2.4f, 0.006f));
            AudioDirector.Play(SfxKind.TreeFall, 1f, 0.5f, p);
            cs.Shake(1f);
            for (int i = 0; i < 6; i++) VFX.SpellVfx.Burst(p + new Vector3(Random.Range(-3f, 3f), 0.2f, Random.Range(-3f, 3f)), 1.6f, new Color(0.45f, 0.4f, 0.36f));
            yield return Cutscene.Wait(0.8f);
            StartCoroutine(Sink(hero, 6f, 1.4f));
            yield return cs.Fade(Color.black, 1f, 1.2f);
            yield return Cutscene.Wait(0.6f);
        }

        IEnumerator Sink(Transform t, float depth, float seconds)
        {
            Vector3 from = t.position;
            for (float k = 0f; k < seconds; k += Time.unscaledDeltaTime) { t.position = from + Vector3.down * depth * (k / seconds) * (k / seconds); yield return null; }
        }

        protected override void Finish()
        {
            var a = after; after = null;
            if (!CutsceneGallery.Active && a != null) a();
        }
    }

    /// <summary>8.6 The waterfall (the end of the caves): the river goes over a lip into the dark; he looks back once at
    /// the way he came, breathes in, and jumps. Then the lake below Emberfall (<see cref="WaterfallExit"/>).</summary>
    public class WaterfallScene : GreyScene
    {
        static Transform lip;
        static System.Action after;
        public static void Play(Transform at, System.Action then) { lip = at; after = then; Launch<WaterfallScene>("The Waterfall"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 w = lip != null ? lip.position : hero.position + Flat(hero.forward) * 3f;
            Vector3 f = Flat(w - hero.position), r = Vector3.Cross(Vector3.up, f);
            Face(hero, w);
            StartCoroutine(cs.Shot(() => hero.position - f * 2.5f + r * 1.4f + Up(1.8f), () => hero.position - f * 2f + r * 1.2f + Up(1.6f), () => w + Up(0.5f), () => w + f * 4f - Up(1f), 44f, 40f, 6f, 0.003f));
            AudioDirector.Play(SfxKind.Splash, 0.5f, 0.6f, w);
            yield return cs.Say(heroName, "The river goes over the edge... and down, into the dark. I can't see the bottom.", HeroPitch, 0.5f);
            yield return cs.Say(heroName, "No way back up. Water has to come out somewhere.", HeroPitch, 0.4f);
            yield return cs.Say(heroName, "Deep breath.", HeroPitch, 0.3f);
            yield return Walk(hero, hero.position, w + f * 1.2f, 1.2f);
            // over the lip: down with the water
            StartCoroutine(cs.Shot(() => w + f * 2f + Up(2.5f), () => w + f * 2.2f + Up(1.5f), () => hero.position, () => hero.position, 50f, 56f, 1.6f, 0.006f));
            Vector3 from = hero.position;
            for (float k = 0f; k < 1.2f; k += Time.unscaledDeltaTime) { float t = k / 1.2f; hero.position = from + f * t * 2.5f + Vector3.down * 9f * t * t; yield return null; }
            AudioDirector.Play(SfxKind.Splash, 1f, 0.8f, hero.position);
            yield return cs.Fade(Color.black, 1f, 0.6f);
            yield return Cutscene.Wait(0.8f);
        }

        protected override void Finish()
        {
            var a = after; after = null;
            if (!CutsceneGallery.Active && a != null) a();
        }
    }

    /// <summary>8.7 Leaving Emberfall (the first time he walks on to the high crossing with Vaelor's map): he looks back at
    /// the town's lights below the pass.</summary>
    public class LeaveEmberfallScene : GreyScene
    {
        static System.Action after;
        public static void Play(System.Action then) { after = then; Launch<LeaveEmberfallScene>("Leaving Emberfall"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            var town = Object.FindFirstObjectByType<EmberfallPeople>();
            Vector3 p = hero.position, c = town != null ? town.transform.position : p - Flat(hero.forward) * 60f;
            Vector3 back = Flat(c - p), r = Vector3.Cross(Vector3.up, back);
            Face(hero, c);
            // from behind his shoulder, down the way to the town's smoke and lit windows
            StartCoroutine(cs.Shot(() => p - back * 2.2f + r * 0.8f + Up(1.8f), () => p - back * 3f + r * 1.4f + Up(3f), () => p + back * 8f + Up(1f), () => c + Up(4f), 42f, 50f, 9f, 0.003f));
            yield return Cutscene.Wait(1.2f);
            yield return cs.Say(heroName, "Vaelor's town. His sister. His map.", HeroPitch, 0.5f);
            yield return cs.Say(heroName, "And the line on it runs west, to Ashvale. Of every place in the world.", HeroPitch, 0.6f);
            Face(hero, p - back * 10f);
            StartCoroutine(cs.Shot(() => p + back * 2.5f + r * 1f + Up(1.6f), () => p + back * 3.5f + r * 1.5f + Up(2.5f), () => Head(hero), () => p - back * 30f + Up(14f), 40f, 50f, 6f, 0.003f));
            yield return cs.Say(heroName, "Over the top, then. Before the weather turns.", HeroPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish()
        {
            var a = after; after = null;
            if (!CutsceneGallery.Active) GreyspineStory.Mark(GreyspineStory.LeftEmberfall);
            if (!CutsceneGallery.Active && a != null) a();
        }
    }

    /// <summary>8.8 The way down (the far edge, with ropes, pitons and Vaelor's map): a piton hammered in, the rope over,
    /// and down the face along the line on his map into the cloud. Then the last look west (<see cref="TimeToGoHomeScene"/>).</summary>
    public class DescentScene : GreyScene
    {
        static Transform edgeAt;
        public static void Play(Transform edge) { edgeAt = edge; Launch<DescentScene>("The Way Down"); }

        protected override IEnumerator Run()
        {
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 e = edgeAt != null ? edgeAt.position : hero.position;
            Vector3 f = edgeAt != null ? Flat(edgeAt.forward) : Flat(hero.forward), r = Vector3.Cross(Vector3.up, f);
            hero.position = e - f * 0.6f;
            Face(hero, e - f * 3f);   // back to the drop, the way you rope down
            StartCoroutine(cs.Shot(() => e - f * 3f + r * 2f + Up(1.4f), () => e - f * 2.6f + r * 1.8f + Up(1.2f), () => hero.position + Up(0.6f), () => hero.position + Up(0.4f), 40f, 36f, 5f, 0.003f));
            var anim = Anim(hero);
            for (int i = 0; i < 3; i++)
            {
                Player.AnimCue.Fire(anim, "Chop", "Interact");
                AudioDirector.Play(SfxKind.Thud, 0.8f, 1.6f, e);   // iron on rock
                yield return Cutscene.Wait(0.55f);
            }
            yield return cs.Say(heroName, "Piton's in. Rope's tied. Vaelor's line goes down the left of that rib, then a ledge, then... cloud.", HeroPitch, 0.4f);
            yield return cs.Say(heroName, "Don't look down. Look at the map.", HeroPitch, 0.3f);
            // from out over the drop: him going down the face into the cloud
            Vector3 from = e + f * 4.5f;   // over the lip, on the rope
            StartCoroutine(cs.Shot(() => e + f * 9f + r * 4f + Up(1f), () => e + f * 10f + r * 5f + Up(-8f), () => hero.position + Up(1f), () => hero.position, 46f, 50f, 7f, 0.004f));
            for (float k = 0f; k < 7f; k += Time.unscaledDeltaTime) { float t = k / 7f; hero.position = from + Vector3.down * 16f * t + f * Mathf.Sin(t * 18f) * 0.15f; yield return null; }
            yield return cs.Fade(Color.white, 1f, 1.2f);
        }

        protected override void Finish()
        {
            if (!CutsceneGallery.Active) TimeToGoHomeScene.Play();
        }
    }

    /// <summary>8.9 Time to go home (the chapter's last scene; the user, 2026-10-29): at the foot of the face, out of the
    /// cloud, he unrolls Vaelor's map and looks out over the meadows to the west. Ashvale is somewhere out there, two
    /// days off. Then the chapter's card. (What has become of Ashvale is Chapter IX's to show.)</summary>
    public class TimeToGoHomeScene : GreyScene
    {
        public static void Play() => Launch<TimeToGoHomeScene>("Time to Go Home");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.white, 1f);
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            var edge = Object.FindFirstObjectByType<FinalDescent>();
            Vector3 e = edge != null ? edge.transform.position : hero.position;
            Vector3 f = edge != null ? Flat(edge.transform.forward) : Flat(hero.forward), r = Vector3.Cross(Vector3.up, f);
            Vector3 foot = e + f * 9f + Up(-30f);
            if (Physics.Raycast(e + f * 9f + Up(5f), Vector3.down, out var ground, 200f, ~0, QueryTriggerInteraction.Ignore)) foot = ground.point;   // the foot of the face
            hero.position = foot; Face(hero, foot + f * 10f);
            // behind him, low, looking past him out over the open country
            StartCoroutine(cs.Shot(() => foot - f * 5f + r * 2.4f + Up(3f), () => foot - f * 4.2f + r * 2f + Up(2.4f), () => foot + Up(1f), () => foot + f * 60f + Up(4f), 50f, 44f, 9f, 0.003f));
            yield return cs.Fade(Color.white, 0f, 2f);
            yield return cs.Say(heroName, "Down. Every bone I've got aches... but I'm down.", HeroPitch, 0.6f);
            Player.AnimCue.Fire(hero, "UseItem", "Interact");   // the map out of his pack, unrolled
            AudioDirector.Play(SfxKind.Pickup, 0.5f, 0.7f, hero.position);
            yield return cs.Say(heroName, "Vaelor's line runs on from here. West, over the meadows, by the little roads.", HeroPitch, 0.6f);
            StartCoroutine(cs.Shot(() => foot + f * 2.8f + r * 1f + Up(1.6f), () => foot + f * 2.4f + r * 0.8f + Up(1.6f), () => Head(hero), () => Head(hero), 36f, 32f, 6f, 0.002f));
            yield return cs.Say(heroName, "Two days to Ashvale, maybe. ...All right. Time to go home.", HeroPitch, 1.4f);
            yield return cs.Fade(Color.black, 1f, 1.5f);
        }

        protected override void Finish()
        {
            if (!CutsceneGallery.Active) UI.StoryScreen.ShowChapterEightEnding();
        }
    }
}
