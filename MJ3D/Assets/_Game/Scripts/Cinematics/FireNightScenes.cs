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
            glow.transform.SetParent(actors, false); glow.transform.position = trunk + Vector3.down * 120f;
            glow.type = LightType.Point; glow.range = 200f; glow.intensity = 0f; glow.color = new Color(1f, 0.45f, 0.15f);
            AudioDirector.Play(SfxKind.FireRoar, 1f, 0.8f, trunk + Vector3.down * 60f);
            for (float u = 0f; u < 3f; u += Time.deltaTime) { glow.intensity = u * 4f; glow.transform.position += Vector3.up * 20f * Time.deltaTime; yield return null; }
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
            // a staged bank by the water, far from everything: the burning canopy is a red sky above the trees
            Vector3 c = new Vector3(2600f, -300f, 400f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(ground.GetComponent<Collider>());
            ground.transform.SetParent(actors, false); ground.transform.position = c + Vector3.down * 0.5f; ground.transform.localScale = new Vector3(30f, 1f, 30f);
            ground.GetComponent<Renderer>().sharedMaterial = Core.RuntimeMaterials.SharedLit(new Color(0.18f, 0.16f, 0.1f), 0.1f);
            var river = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(river.GetComponent<Collider>());
            river.transform.SetParent(actors, false); river.transform.position = c + new Vector3(0f, -0.35f, 9f); river.transform.localScale = new Vector3(60f, 0.5f, 14f);
            river.GetComponent<Renderer>().sharedMaterial = Core.RuntimeMaterials.SharedLit(new Color(0.1f, 0.22f, 0.26f), 0.85f);
            // the burning canopy over the river: a low red-orange glow from upstream, and the water's own faint light
            var sky = new GameObject("Burning Canopy").AddComponent<Light>();
            sky.transform.SetParent(actors, false); sky.transform.rotation = Quaternion.Euler(22f, 20f, 0f);
            sky.type = LightType.Directional; sky.intensity = 0.9f; sky.color = new Color(1f, 0.5f, 0.2f); sky.shadows = LightShadows.Soft;
            var near = new GameObject("Glow").AddComponent<Light>();
            near.transform.SetParent(actors, false); near.transform.position = c + new Vector3(0f, 4f, -4f);
            // across the river, the jungle's trunks and the camp burning high in their crowns
            var dark = Core.RuntimeMaterials.SharedLit(new Color(0.08f, 0.06f, 0.05f), 0.1f);
            var burn = Core.RuntimeMaterials.SharedLit(new Color(1f, 0.4f, 0.1f), 0.2f, 0f, 3f);
            var rnd = new System.Random(7);
            for (int i = 0; i < 9; i++)
            {
                float x = -40f + i * 10f + (float)rnd.NextDouble() * 4f, z = 30f + (float)rnd.NextDouble() * 12f, h = 40f + (float)rnd.NextDouble() * 20f;
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(actors, false); trunk.transform.position = c + new Vector3(x, h / 2f, z); trunk.transform.localScale = new Vector3(3f, h / 2f, 3f);
                trunk.GetComponent<Renderer>().sharedMaterial = dark;
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(crown.GetComponent<Collider>());
                crown.transform.SetParent(actors, false); crown.transform.position = c + new Vector3(x, h, z); crown.transform.localScale = new Vector3(14f, 7f, 14f);
                crown.GetComponent<Renderer>().sharedMaterial = i % 3 == 1 ? dark : burn;
            }
            near.type = LightType.Point; near.range = 22f; near.intensity = 6f; near.color = new Color(1f, 0.55f, 0.25f); near.shadows = LightShadows.None;
            var hero = HeroActor(c + new Vector3(0f, 0f, 2f));
            var ezra = Actor("C4_Ezra", "Ezra", c + new Vector3(-2f, 0f, 1f), Color.white);
            var nyx = Actor("V5_nyx", "Nyx", c + new Vector3(2.2f, 0f, 1.5f), Color.white);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", c + new Vector3(0.8f, 0f, -0.6f), Color.white);
            foreach (var a in new[] { hero, ezra, nyx, vaelor }) Face(a, c + new Vector3(0f, 20f, 40f));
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

        protected override void Finish()
        {
            if (cs != null) cs.DarkSet(false);
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }
}
