using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Canopy;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter X's last three scenes (design: "The cutscenes" 5–7): the night (a storm that dies down, the horn, saws,
    /// fire below), the tree leaning (the fall's checkpoint), and the river (the four on the bank, the camp burning
    /// above). The lines are Claude's, for the user to correct.
    /// </summary>
    public static class FireNightScenes
    {
        public static void TheNight(System.Action then) => TheNightScene.Play(then);
        public static void TheTreeLeans(System.Action then) => TreeLeansScene.Play(then);
        public static void TheRiver(System.Action then) => RiverScene.Play(then);
    }

    /// <summary>10.5 The night: rain hammering the thatch, then easing; a horn far below; saws; an orange glow climbing
    /// the trunks. Bram shouting the camp awake.</summary>
    public class TheNightScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next) { then = next; Chain = false; Launch<TheNightScene>("The Night"); }
        List<GameObject> hidden;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            hidden = CanopyScenes.Hide(CanopyStory.Bram, CanopyStory.Ezra, CanopyStory.Nyx, CanopyStory.Vaelor);
            World.DayNightLighting.FullMoon = 1f;   // a moon behind the storm: the night must read
            World.DayNightLighting.OverrideHour = 23.3f;   // (the gallery plays it at its own hour: it's always this night)
            yield return null;
            Vector3 h = CanopyMap.Hammock, huts = CanopyMap.Huts.Deck;
            Vector3 outward = h - huts; outward.y = 0f; outward.Normalize();
            var hero = HeroActor(h);
            StartCoroutine(cs.Shot(() => h + outward * 4f + Up(3f), () => h + outward * 3.5f + Up(2.6f), () => h + Up(0.8f), () => h + Up(0.9f), 44f, 42f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 2f);
            AudioDirector.Play(SfxKind.Rumble, 0.6f, 0.7f, h);       // thunder over the canopy
            yield return Cutscene.Wait(3f);
            // the rain eases; down there, far below, a horn
            AudioDirector.Play(SfxKind.Horn, 1f, 0.75f, h + Vector3.down * 40f);
            yield return Cutscene.Wait(1.6f);
            Vector3 trunk = new Vector3(CanopyMap.Command.at.x, CanopyMap.DeckY, CanopyMap.Command.at.y);
            StartCoroutine(cs.Shot(() => trunk + outward * 18f + Up(-6f), () => trunk + outward * 16f + Up(-30f), () => trunk + Up(-20f), () => new Vector3(trunk.x, 200f, trunk.z), 52f, 56f, 6f, 0.001f));
            AudioDirector.Play(SfxKind.Repair, 0.9f, 0.6f, trunk + Vector3.down * 30f);   // saws in the trunks
            yield return Cutscene.Wait(1.2f);
            AudioDirector.Play(SfxKind.Repair, 0.9f, 0.55f, trunk + Vector3.down * 30f);
            var glow = new GameObject("Fire Below").AddComponent<Light>();
            glow.transform.SetParent(actors, false); glow.transform.position = trunk + Vector3.down * 70f;
            glow.type = LightType.Point; glow.range = 90f; glow.intensity = 0f; glow.color = new Color(1f, 0.45f, 0.15f);
            var up = new GameObject("Fire Light Rising").AddComponent<Light>();
            up.transform.SetParent(actors, false); up.transform.rotation = Quaternion.Euler(-60f, 20f, 0f);
            up.type = LightType.Directional; up.intensity = 0f; up.color = new Color(1f, 0.5f, 0.2f); up.shadows = LightShadows.None;
            // the fire itself, climbing the trunks below
            for (int k = 0; k < 5; k++) Canopy.CanopyFire.Add(actors, trunk + new Vector3(Mathf.Sin(k * 1.3f) * 4f, -40f - k * 6f, Mathf.Cos(k * 1.3f) * 4f), 3f, 3f, k == 0, k == 0);
            AudioDirector.Play(SfxKind.FireRoar, 1f, 0.8f, trunk + Vector3.down * 60f);
            for (float u = 0f; u < 3f; u += Time.deltaTime) { glow.intensity = u * 25f; up.intensity = u * 0.25f; glow.transform.position += Vector3.up * 12f * Time.deltaTime; yield return null; }
            var bram = Actor("V5_ww_traveller", "Bram", huts + outward * 2f, Color.white);
            Face(bram, h);
            StartCoroutine(cs.Shot(() => h + outward * 3.5f + Up(2f), () => h + outward * 3.2f + Up(1.9f), () => Head(bram), () => Head(bram), 40f, 38f, 4f, 0.002f));
            yield return cs.Say("Bram", "UP! Everyone up! They're under us — they're cutting the trees and they've fired the trunks!", Pitch(CanopyStory.Bram), 0.3f);
            yield return cs.Say("Bram", "Get to the Training Tree, the four of you! Go! GO!", Pitch(CanopyStory.Bram), 0.6f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            CanopyScenes.Show(hidden);
            World.DayNightLighting.FullMoon = 0f;
            World.DayNightLighting.OverrideHour = -1f;
            if (CutsceneGallery.Active) { then = null; return; }
            CanopyScenes.Hide(CanopyStory.Rebels);   // nobody is seen in the burning camp; their fate is the next chapter's
            CanopyScenes.Hide(CanopyStory.Bram, CanopyStory.Ezra, CanopyStory.Nyx, CanopyStory.Vaelor);
            var t = then; then = null;
            t?.Invoke();
        }
    }

    /// <summary>10.6 The tree leans: the four together on the Training Tree's deck, the trunk cracking, the whole crown
    /// going over. The checkpoint of the fall.</summary>
    public class TreeLeansScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next) { then = next; Chain = false; Launch<TreeLeansScene>("The Tree Leans"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var t = CanopyMap.Training;
            Vector3 at = t.Point(90f, 4f), deck = t.Deck;
            Vector3 outward = at - deck; outward.y = 0f; outward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            // the same night as "The Night" wherever it plays (the gallery too, 2026-11-04): the storm's dark, the moon
            // behind it, the fire climbing the trunks below and its light coming up
            World.DayNightLighting.FullMoon = 1f;
            World.DayNightLighting.OverrideHour = 23.3f;
            AudioDirector.AmbienceOverride = AmbienceKind.Rain;
            var glow = new GameObject("Fire Below").AddComponent<Light>();
            glow.transform.SetParent(actors, false); glow.transform.position = deck + Vector3.down * 25f;
            glow.type = LightType.Point; glow.range = 70f; glow.intensity = 45f; glow.color = new Color(1f, 0.45f, 0.15f);
            var up = new GameObject("Fire Light Rising").AddComponent<Light>();
            up.transform.SetParent(actors, false); up.transform.rotation = Quaternion.Euler(-60f, 20f, 0f);
            up.type = LightType.Directional; up.intensity = 0.6f; up.color = new Color(1f, 0.5f, 0.2f); up.shadows = LightShadows.None;
            for (int k = 0; k < 4; k++) Canopy.CanopyFire.Add(actors, deck + new Vector3(Mathf.Sin(k * 1.7f) * 3f, -12f - k * 7f, Mathf.Cos(k * 1.7f) * 3f), 3f, 3f, k == 0, k == 0);
            AudioDirector.Play(SfxKind.FireRoar, 0.8f, 0.8f, deck + Vector3.down * 20f);
            var hero = HeroActor(at);
            var ezra = Actor("C4_Ezra", "Ezra", at + side * 1.4f, Color.white);
            var nyx = Actor("V5_nyx", "Nyx", at - side * 1.4f, Color.white);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", at - outward * 1.4f, Color.white);
            foreach (var a in new[] { hero, ezra, nyx, vaelor }) Face(a, at + outward * 5f);
            StartCoroutine(cs.Shot(() => at + outward * 6f + Up(2.5f), () => at + outward * 5.5f + Up(2.2f), () => at + Up(1.2f), () => at + Up(1.2f), 46f, 44f, 6f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 0.8f);
            AudioDirector.Play(SfxKind.TreeCreak, 1f, 0.6f, deck);
            cs.Shake(0.3f);
            yield return cs.Say("Ezra", "Tell me that noise is the wind.", Pitch("npc_c4_ezra"), 0.2f);
            yield return cs.Say("Nyx", "It's the tree.", Pitch("npc_nyx"), 0.2f);
            AudioDirector.Play(SfxKind.WoodSnap, 1f, 0.7f, deck);
            cs.Shake(0.6f);
            yield return cs.Say("Vaelor", "I can't fold four of us — not this far, not now. Hold on to something. When it goes, jump for whatever comes close!", 0.8f, 0.4f);
            AudioDirector.Play(SfxKind.TreeFall, 1f, 0.7f, deck);
            cs.Shake(1f);
            // the camera tips with the deck
            StartCoroutine(cs.Shot(() => at + outward * 6f + Up(2.5f), () => at + outward * 9f + Up(-3f), () => at + Up(1.2f), () => at + outward * 40f + Up(-60f), 46f, 60f, 2.5f, 0.01f));
            yield return Cutscene.Wait(2.2f);
            yield return cs.Fade(Color.black, 1f, 0.4f);
        }

        protected override void Finish()
        {
            World.DayNightLighting.FullMoon = 0f;
            World.DayNightLighting.OverrideHour = -1f;
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>10.7 The river: the current carries the four out from under the trees; on the bank, the canopy burning
    /// above. "The plan's ash. So we go now." The chapter ends.</summary>
    public class RiverScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next) { then = next; Chain = false; Launch<RiverScene>("The River"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            cs.DarkSet(true);
            yield return null;
            // a staged bank by the water, far from everything: the river running past in front of them, its far bank
            // overgrown, the jungle's giant trunks going up and up, and high in their crowns the camp burning
            Vector3 c = new Vector3(2600f, -300f, 400f);
            Transform K(string n, Vector3 at, float yaw, Vector3 sc)
            {
                var src = Resources.Load<GameObject>("Canopy/" + n);
                if (src == null) return null;
                var g = Object.Instantiate(src, actors, false); g.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); g.transform.localScale = sc;
                return g.transform;
            }
            var mud = Core.RuntimeMaterials.SharedLit(new Color(0.2f, 0.17f, 0.11f), 0.15f);
            var bank = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(bank.GetComponent<Collider>());
            bank.transform.SetParent(actors, false); bank.transform.position = c + new Vector3(0f, -0.5f, -6f); bank.transform.localScale = new Vector3(70f, 1f, 16f);
            bank.GetComponent<Renderer>().sharedMaterial = mud;
            var river = GameObject.CreatePrimitive(PrimitiveType.Plane); Object.Destroy(river.GetComponent<Collider>());
            river.transform.SetParent(actors, false); river.transform.position = c + new Vector3(0f, -0.45f, 12f); river.transform.localScale = new Vector3(9f, 1f, 2.4f);
            river.GetComponent<Renderer>().sharedMaterial = Core.RuntimeMaterials.SharedLit(new Color(0.03f, 0.07f, 0.08f), 0.55f);   // dark, moving water
            for (int k = -4; k <= 4; k++)
            {
                K("CK_CrownDark", c + new Vector3(k * 9f, -1.5f, 27f + (k & 1) * 3f), k * 40f, Vector3.one * 0.55f);   // the far bank's undergrowth
                K("CK_CrownDark", c + new Vector3(k * 9f + 4f, -1.8f, -12f - (k & 1) * 2f), k * 25f, Vector3.one * 0.45f);   // behind them
                if ((k & 1) == 0) K("CK_Trunk", c + new Vector3(k * 11f, -1f, 34f + (k & 2) * 4f), k * 20f, new Vector3(3.4f, 12f, 3.4f));
            }
            // the camp burning far above: crowns on fire against the night
            for (int k = -2; k <= 2; k++)
            {
                Vector3 crown = c + new Vector3(k * 14f, 30f + (k & 1) * 8f, 44f);
                K("CK_Crown", crown, k * 30f, Vector3.one * 1.6f);
                Canopy.CanopyFire.Add(actors, crown + Vector3.up * 3f, 7f, 4f, true, k == 0);
            }
            var sky = new GameObject("Burning Canopy").AddComponent<Light>();
            sky.transform.SetParent(actors, false); sky.transform.rotation = Quaternion.Euler(22f, 20f, 0f);
            sky.type = LightType.Directional; sky.intensity = 0.9f; sky.color = new Color(1f, 0.5f, 0.2f); sky.shadows = LightShadows.Soft;
            var near = new GameObject("Glow").AddComponent<Light>();
            near.transform.SetParent(actors, false); near.transform.position = c + new Vector3(0f, 4f, -4f);
            near.type = LightType.Point; near.range = 22f; near.intensity = 6f; near.color = new Color(1f, 0.55f, 0.25f); near.shadows = LightShadows.None;
            var hero = HeroActor(c + new Vector3(0f, 0f, 2f));
            var ezra = Actor("C4_Ezra", "Ezra", c + new Vector3(-2f, 0f, 1f), Color.white);
            var nyx = Actor("V5_nyx", "Nyx", c + new Vector3(2.2f, 0f, 1.5f), Color.white);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", c + new Vector3(0.8f, 0f, -0.6f), Color.white);
            ezra.position = c + new Vector3(-2f, -0.9f, 5.5f);    // still waist-deep, wading out
            vaelor.position = c + new Vector3(1.2f, -0.6f, 4.4f);
            foreach (var a in new[] { hero, ezra, nyx, vaelor }) Face(a, c + new Vector3(0f, 20f, 40f));
            StartCoroutine(Drip(new[] { hero, ezra, nyx, vaelor }));
            AudioDirector.Play(SfxKind.WaterFlow, 0.8f, 1f, c);
            StartCoroutine(cs.Shot(() => c + new Vector3(0.5f, 1.9f, -6.5f), () => c + new Vector3(0f, 2.3f, -8.5f), () => c + new Vector3(0f, 2.5f, 10f), () => c + new Vector3(0f, 6f, 20f), 48f, 52f, 10f, 0.001f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            AudioDirector.Play(SfxKind.Splash, 0.6f, 1.1f, c);   // water running off them onto the bank
            yield return Cutscene.Wait(2.5f);
            yield return cs.Say("Ezra", "...Everyone still got all their bits?", Pitch("npc_c4_ezra"), 0.6f);
            yield return cs.Say("Nyx", "The others. Bram. Dora. Kip...", Pitch("npc_nyx"), 0.9f);
            yield return cs.Say("Vaelor", "We don't know. We can't know, not tonight.", 0.8f, 0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.3f, 1.7f, 5.2f), () => c + new Vector3(1.1f, 1.7f, 4.8f), () => Head(hero), () => Head(hero), 38f, 36f, 6f, 0.002f));
            yield return cs.Say(heroName, "No boats. No army. No dawn.", HeroPitch, 0.5f);
            yield return cs.Say("Vaelor", "The plan's ash. So we go now. The four of us, down the river to the lake, and in.", 0.8f, 0.8f);
            yield return cs.Say("Ezra", "In through three walls. Four of us. Tonight.", Pitch("npc_c4_ezra"), 0.3f);
            yield return cs.Say("Nyx", "We've done worse.", Pitch("npc_nyx"), 0.6f);
            yield return cs.Say("Ezra", "Name one.", Pitch("npc_c4_ezra"), 1.2f);
            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 2.4f, -9f), () => c + new Vector3(0f, 5f, -16f), () => c + new Vector3(0f, 3f, 12f), () => c + new Vector3(0f, 12f, 30f), 52f, 56f, 6f, 0.001f));
            yield return Cutscene.Wait(3.5f);
            yield return cs.Fade(Color.black, 1f, 2f);
        }

        /// <summary>River water running off the four.</summary>
        IEnumerator Drip(Transform[] who)
        {
            var blue = new Color(0.55f, 0.75f, 0.95f);
            while (true)
            {
                foreach (var t in who) if (t != null) VFX.SpellVfx.Burst(t.position + Vector3.up * Random.Range(0.6f, 1.5f), 0.25f, blue);
                yield return Cutscene.Wait(0.35f);
            }
        }

        protected override void Finish()
        {
            if (cs != null) cs.DarkSet(false);
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }
}
