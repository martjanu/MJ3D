using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Canopy;
using Ashvale.Npc;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter X's scenes (ashvale-chapter10-design.md, "The cutscenes"; the lines are Claude's, for the user to correct).
    /// When each plays: the arrival once the chapter starts, Garrick's when you first speak to him, the plan when Bram
    /// calls the council; the night, the tree leaning and the river belong to the fire night (<see cref="FireNight"/>).
    /// </summary>
    public static class CanopyScenes
    {
        public static void Arrival(System.Action then = null) => IntoTheCanopyScene.Play(then);
        public static void YoureAlive() => YoureAliveScene.Play();
        public static void ThePlan() => ThePlanScene.Play();

        /// <summary>The camp's people stand aside while a scene uses their actors (and come back after).</summary>
        public static List<GameObject> Hide(params string[] npcIds)
        {
            var hidden = new List<GameObject>();
            foreach (var b in Object.FindObjectsByType<NpcBrain>(FindObjectsSortMode.None))
                if (b != null && b.Definition != null && System.Array.IndexOf(npcIds, b.Definition.id) >= 0) { b.gameObject.SetActive(false); hidden.Add(b.gameObject); }
            return hidden;
        }

        public static void Show(List<GameObject> hidden) { if (hidden != null) foreach (var g in hidden) if (g != null) g.SetActive(true); }
    }

    /// <summary>10.2 Into the canopy: Vaelor's circle on a deck in the trees, the four step out of the white; the camera
    /// goes over the edge and down, a kilometre of jungle under them; Bram coming over the bridge.</summary>
    public class IntoTheCanopyScene : WildScene
    {
        static System.Action then;
        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<IntoTheCanopyScene>("Into the Canopy"); }
        List<GameObject> hidden;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.white, 1f);
            cs.Letterbox(true);
            hidden = CanopyScenes.Hide(CanopyStory.Bram, CanopyStory.Ezra, CanopyStory.Nyx, CanopyStory.Vaelor);
            CanopyWeather.ForceStorm = 0f;   // the user: a dry dusk, orange light, the lanterns coming on
            // the low sun from the west lights the trunks all the way down for the look over the edge
            var dusk = new GameObject("Dusk Sun").AddComponent<Light>();
            dusk.transform.SetParent(actors, false); dusk.transform.rotation = Quaternion.Euler(22f, 250f, 0f);
            dusk.type = LightType.Directional; dusk.intensity = 1.1f; dusk.color = new Color(1f, 0.62f, 0.32f); dusk.shadows = LightShadows.Soft;
            yield return null;
            Vector3 at = CanopyMap.ArrivalSpot, deck = CanopyMap.Command.Deck;
            Vector3 outward = (at - deck); outward.y = 0f; outward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, outward);
            var hero = HeroActor(at);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", at + side * 1.3f, Color.white);
            var ezra = Actor("C4_Ezra", "Ezra", at - side * 1.3f, Color.white);
            var nyx = Actor("V5_nyx", "Nyx", at - outward * 1.3f, Color.white);
            foreach (var t in new[] { hero, vaelor, ezra, nyx }) { Ground(t); Face(t, at + outward * 5f); }
            var circle = VioletCircle(actors, at + Up(0.03f), 5f);
            AudioDirector.Play(SfxKind.HitMagic, 0.9f, 0.5f, at);
            StartCoroutine(cs.Shot(() => at + outward * 6f + Up(2.2f) + side * 2f, () => at + outward * 5f + Up(2f) + side * 1.5f, () => at + Up(1.2f), () => at + Up(1.3f), 44f, 42f, 5f, 0.002f));
            yield return cs.Fade(Color.white, 0f, 1.6f);
            if (circle != null) circle.SetActive(false);
            yield return cs.Say("Ezra", "...Why is the ground so far away?", Pitch("npc_c4_ezra"), 0.4f);
            // over the edge: the deck, the branches, the dark green, and a kilometre down the floor of the jungle
            Vector3 edge = deck + outward * (CanopyMap.Command.deck + 1.5f);
            StartCoroutine(cs.Shot(() => edge + Up(2.5f), () => edge + outward * 4f + Up(-18f), () => edge + outward * 6f + Up(-40f), () => new Vector3(edge.x, 0f, edge.z) + outward * 40f, 50f, 58f, 5.5f, 0.001f));
            AudioDirector.Play(SfxKind.Creak, 0.5f, 0.8f, edge);
            yield return Cutscene.Wait(3.2f);
            yield return cs.Say("Vaelor", "About a kilometre. Don't look down. ...You looked down.", 0.8f, 0.6f);
            StartCoroutine(cs.Shot(() => at + outward * 7f + Up(3f), () => at + outward * 6f + Up(2.6f), () => at + Up(1.2f), () => deck + Up(1.5f), 46f, 44f, 6f, 0.002f));
            var bram = Actor("V5_ww_traveller", "Bram Coldwater", deck - outward * 6f, Color.white);
            yield return Walk(bram, bram.position, at - outward * 2.6f, 3.2f);
            Ground(bram);
            Face(bram, at);
            // over the hero's shoulder, so the four don't hide him
            StartCoroutine(cs.Shot(() => OverShoulder(hero, bram, 1.1f, 2.0f), () => OverShoulder(hero, bram, 1.0f, 1.7f), () => Head(bram), () => Head(bram), 42f, 40f, 7f, 0.002f));
            yield return cs.Say("Bram Coldwater", "Vaelor Morne! You're late. Three days late. And you've brought... ha. Him. The fourth villain himself.", Pitch(CanopyStory.Bram), 0.6f);
            yield return cs.Say("Bram Coldwater", "Welcome to the camp, all of you. Come and find me when you've got your legs.", Pitch(CanopyStory.Bram), 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        /// <summary>Stand an actor on whatever deck is under it (the deck's planks sit a little proud of its centre).</summary>
        static void Ground(Transform t)
        {
            if (Physics.Raycast(t.position + Vector3.up * 2f, Vector3.down, out var hit, 6f, 1 << LayerMask.NameToLayer("Ground"), QueryTriggerInteraction.Ignore))
                t.position = hit.point;
        }

        protected override void Finish()
        {
            CanopyScenes.Show(hidden);
            CanopyWeather.ForceStorm = -1f;
            if (CutsceneGallery.Active) return;
            // and dry for the first evening (the sky's own weather after that)
            var gs = GameSession.Current;
            if (gs != null) gs.Flags.SetNumber(CanopyWeather.DryUntilKey, Mathf.FloorToInt((gs.Clock.Day - 1) * 24f + gs.Clock.Hour) + 6);
            CanopyStory.Mark(CanopyStory.Arrived);
            GameSession.PlaceHero(CanopyMap.ArrivalSpot, 270f);
            var t = then; then = null; t?.Invoke();
        }
    }

    /// <summary>10.3 "You're alive": the smith from Ashvale at the armoury's anvil, a kilometre up a tree.</summary>
    public class YoureAliveScene : WildScene
    {
        public static void Play() { Chain = false; Launch<YoureAliveScene>("You're Alive"); }
        List<GameObject> hidden;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            hidden = CanopyScenes.Hide(CanopyStory.Garrick);
            yield return null;
            Vector3 rack = CanopyMap.ArmouryRack, deck = CanopyMap.Armoury.Deck;
            Vector3 toDeck = (deck - rack); toDeck.y = 0f; toDeck.Normalize();
            var garrick = Actor("V5_c1_garrick", "Garrick", rack + toDeck * 1.2f, Color.white);
            Face(garrick, rack);
            var hero = HeroActor(rack + toDeck * 4f);
            Face(hero, garrick.position);
            StartCoroutine(cs.Shot(() => OverShoulder(hero, garrick, 0.8f, 1.6f), () => OverShoulder(hero, garrick, 0.7f, 1.3f), () => Head(garrick), () => Head(garrick), 40f, 38f, 4f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            AudioDirector.Play(SfxKind.Repair, 0.7f, 1f, garrick.position);   // the hammer on the anvil
            yield return Cutscene.Wait(0.9f);
            yield return cs.Say(heroName, "Garrick?", HeroPitch, 0.4f);
            yield return TurnTo(garrick, hero.position, 0.6f);
            AudioDirector.Play(SfxKind.Thud, 0.6f, 0.9f, garrick.position);     // the hammer dropped on the boards
            StartCoroutine(cs.Shot(() => OverShoulder(garrick, hero, 0.8f, 1.6f), () => OverShoulder(garrick, hero, 0.7f, 1.4f), () => Head(hero), () => Head(hero), 40f, 38f, 3f, 0.002f));
            yield return cs.Say("Garrick", "...You're alive.", Pitch(CanopyStory.Garrick), 0.8f);
            StartCoroutine(cs.Shot(() => OverShoulder(hero, garrick, 0.8f, 1.6f), () => OverShoulder(hero, garrick, 0.7f, 1.3f), () => Head(garrick), () => Head(garrick), 40f, 38f, 8f, 0.002f));
            yield return cs.Say("Garrick", "They said you went down the Hollow and never came up. Then your face was on every wall in the world. Then the soldiers came to Ashvale, and a light took us — a circle on the ground, and we were somewhere else.", Pitch(CanopyStory.Garrick), 0.6f);
            yield return cs.Say(heroName, "It's a long story.", HeroPitch, 0.4f);
            yield return cs.Say("Garrick", "Up here they all are. Come on. Let's see what you're carrying, and what I can make of it.", Pitch(CanopyStory.Garrick), 1.0f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            CanopyScenes.Show(hidden);
            if (!CutsceneGallery.Active) CanopyErrands.GarrickKnown();
        }
    }

    /// <summary>10.4 The war council: everyone at the plans table at dusk; the book's pages turn with what is said — the
    /// island, the walls, the cisterns, the Keep. Boats by night; the Water Gate burning to draw every eye south. Dawn.</summary>
    public class ThePlanScene : WildScene
    {
        public static void Play() { Chain = false; Launch<ThePlanScene>("The Plan"); }
        List<GameObject> hidden;

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            hidden = CanopyScenes.Hide(CanopyStory.Bram, CanopyStory.Ezra, CanopyStory.Nyx, CanopyStory.Vaelor, CanopyStory.Aldren, CanopyStory.Fenn);
            yield return null;
            Vector3 t = CanopyMap.PlansTable, deck = CanopyMap.Command.Deck;
            Vector3 toDeck = (deck - t); toDeck.y = 0f; toDeck.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toDeck);
            var bram = Actor("V5_ww_traveller", "Bram", t - toDeck * 1.4f, Color.white);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", t + side * 2.1f, Color.white);
            var ezra = Actor("C4_Ezra", "Ezra", t - side * 2.1f, Color.white);
            var nyx = Actor("V5_nyx", "Nyx", t - side * 2.4f + toDeck * 1.4f, Color.white);
            var aldren = Actor("V5_c10_aldren", "Aldren", t + side * 2.3f + toDeck * 1.3f, Color.white);
            var fenn = Actor("V5_c10_fenn", "Fenn", t - side * 1.2f - toDeck * 1.5f, Color.white);
            var hero = HeroActor(t + toDeck * 1.5f);
            foreach (var a in new[] { bram, vaelor, ezra, nyx, aldren, fenn, hero }) Face(a, t);
            StartCoroutine(cs.Shot(() => t + toDeck * 6f + Up(4.5f), () => t + toDeck * 4.5f + Up(3.4f), () => t + Up(0.9f), () => t + Up(1f), 46f, 42f, 7f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.5f);
            yield return cs.Say("Bram", "Everyone. Here's how we take the Capital.", Pitch(CanopyStory.Bram), 0.5f);
            Page(UI.PlansBookWindow.Island);
            yield return cs.Say("Aldren", "An island in the Crown Mere, and three walls round the Keep. The Harbour Wall, the Iron Wall, the Golden Wall. Every ring watched better than the last.", Pitch(CanopyStory.Aldren), 0.6f);
            yield return cs.Say("Aldren", "Nobody walks in through the gates. I watched them for eleven years.", Pitch(CanopyStory.Aldren), 0.5f);
            Page(UI.PlansBookWindow.FirstPlan);
            yield return cs.Say("Fenn", "But the lake runs under the Keep. The old cisterns. The inlet's dark on the north side, and four small boats can slip in by night.", Pitch(CanopyStory.Fenn), 0.6f);
            Page(UI.PlansBookWindow.FirstView + 2);
            yield return cs.Say("Vaelor", "And from the cisterns, up. The Great Hall. War, Law, Magic: a governor on each floor. Then the throne.", 0.8f, 0.6f);
            Page(UI.PlansBookWindow.Island);
            yield return cs.Say("Bram", "The rest of us storm the Water Gate at dawn, loud as we can. Fire, horns, everything we've got. Every guard on that island looks south.", Pitch(CanopyStory.Bram), 0.5f);
            yield return cs.Say("Ezra", "And while they look south, the four of us row north.", Pitch("npc_c4_ezra"), 0.4f);
            yield return cs.Say("Nyx", "Into the cisterns. Under all of them.", Pitch("npc_nyx"), 0.6f);
            Page(-1);
            StartCoroutine(cs.Shot(() => t + toDeck * 3.2f + side * 1.5f + Up(2f), () => t + toDeck * 3f + side * 1.2f + Up(1.9f), () => Head(bram), () => Head(bram), 40f, 38f, 6f, 0.002f));
            yield return cs.Say("Bram", "Dawn, then. Eat. Sleep. Nobody's coming up a kilometre of tree tonight.", Pitch(CanopyStory.Bram), 1.4f);
            yield return cs.Fade(Color.black, 1f, 1.2f);
        }

        UnityEngine.UI.RawImage sheet;

        /// <summary>The book open over the scene at <paramref name="page"/> (a leaf turning between pages); -1 closes it.</summary>
        void Page(int page)
        {
            if (sheet == null)
            {
                var canvas = cs.GetComponentInChildren<Canvas>();
                if (canvas == null) return;
                var go = new GameObject("Plans Page", typeof(RectTransform));
                go.transform.SetParent(canvas.transform, false);
                sheet = go.AddComponent<UnityEngine.UI.RawImage>();
                sheet.raycastTarget = false;
                var r = sheet.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.73f, 0.58f);
                r.sizeDelta = new Vector2(620f, 465f);
                go.transform.SetAsFirstSibling();
            }
            if (page < 0) { sheet.gameObject.SetActive(false); return; }
            sheet.gameObject.SetActive(true);
            sheet.texture = Resources.Load<Texture2D>("Plans/" + UI.PlansBookWindow.Pages[page]);
            AudioDirector.Play(SfxKind.UiTick, 0.7f, 0.75f);   // the leaf turning
        }

        protected override void Finish()
        {
            if (sheet != null) Destroy(sheet.gameObject);
            CanopyScenes.Show(hidden);
            if (CutsceneGallery.Active) return;
            CanopyStory.Mark(CanopyStory.CouncilHeld);
            GameSession.PlaceHero(CanopyMap.PlansTable + (CanopyMap.Command.Deck - CanopyMap.PlansTable).normalized * 1.8f, 0f);
        }
    }
}
