using System.Collections;
using Ashvale.Audio;
using Ashvale.Homecoming;
using Ashvale.Homestead;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Home at last (Chapter IX; the user's base: a funny one). Sacks on his fence, crates in his yard, a map
    /// on his table: somebody has made his house a base. He only wanted to come home and live quietly. Vaelor walks in:
    /// "Sit down, we can talk." (The lines are Claude's; the user corrects them.)</summary>
    public class HomeArrivalScene : WildScene
    {
        public static void Play(bool chain = true) { Chain = chain; Launch<HomeArrivalScene>("Home, Sweet Base"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var hb = HomeBase.Current;
            if (hb != null && hb.Vaelor != null) hb.Vaelor.gameObject.SetActive(false);
            Vector3 road = HomesteadMap.YardGate + new Vector3(3f, 0f, -6f);
            var hero = HeroHere(); hero.position = road;
            var vaelor = Actor("V5_c1_aldric", "Vaelor", road + new Vector3(1.4f, 0f, -0.6f), Color.white);
            Face(hero, HomesteadMap.House); Face(vaelor, HomesteadMap.House);
            StartCoroutine(cs.Shot(() => road + new Vector3(-3f, 2.4f, -4f), () => road + new Vector3(-2.2f, 2.8f, -3f), () => HomesteadMap.House + Up(1.5f), () => HomesteadMap.YardGate + Up(1.2f), 46f, 40f, 9f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.5f);
            yield return cs.Say(heroName, "...That's my house.", HeroPitch, 0.8f);
            yield return cs.Say(heroName, "There are sacks on my fence. Who puts sacks on a fence?", HeroPitch, 0.5f);
            StartCoroutine(cs.Shot(() => road + new Vector3(2.6f, 1.7f, 2.2f), () => road + new Vector3(2.2f, 1.6f, 1.8f), () => Head(vaelor), () => Head(vaelor), 36f, 32f, 7f, 0.002f));
            yield return cs.Say("Vaelor", "Your house? Then you'll know where the good cups are.", 0.8f, 0.4f);
            yield return cs.Say(heroName, "I walked over a mountain range to come home and live quietly.", HeroPitch, 0.4f);
            yield return cs.Say("Vaelor", "And here you are. Home.", 0.8f, 0.3f);
            StartCoroutine(Walk(vaelor, vaelor.position, HomesteadMap.Door + new Vector3(0f, 0f, -0.6f), 3.5f));
            StartCoroutine(cs.Shot(() => HomesteadMap.Door + new Vector3(3.5f, 2.2f, -5f), () => HomesteadMap.Door + new Vector3(3f, 2f, -4.4f), () => HomesteadMap.Door + Up(1.3f), () => HomesteadMap.Door + Up(1.3f), 44f, 40f, 4f, 0.002f));
            yield return Cutscene.Wait(3.2f);
            yield return cs.Say("Vaelor", "Come in. Sit down — we can talk.", 0.8f, 0.6f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            var hb = HomeBase.Current;
            if (hb != null && hb.Vaelor != null) hb.Vaelor.gameObject.SetActive(true);
            if (!CutsceneGallery.Active && Chain) FeetOnTheTableScene.Play(true);
        }
    }

    /// <summary>Inside: Ezra leaning back on a chair, feet up on the hero's table; a pair of eyes gleaming in the dark
    /// corner — Nyx. Then the talk round the table.</summary>
    public class FeetOnTheTableScene : WildScene
    {
        public static void Play(bool chain = false) { Chain = chain; Launch<FeetOnTheTableScene>("Feet on the Table"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var hb = HomeBase.Current;
            foreach (var n in new[] { hb != null ? hb.Ezra : null, hb != null ? hb.Nyx : null, hb != null ? hb.Vaelor : null }) if (n != null) n.gameObject.SetActive(false);
            Vector3 table = HomesteadMap.Table;
            var ezra = Actor("C4_Ezra", "Ezra", HomeBase.EzraSeat, Color.white);
            Face(ezra, table + Vector3.right * 2f);
            ezra.rotation = ezra.rotation * Quaternion.Euler(-14f, 0f, 0f);   // leaning back on two legs of the chair
            var hero = HeroHere(); hero.position = HomesteadMap.Door + new Vector3(0.3f, 0f, 0.9f);
            Face(hero, table);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", HomesteadMap.Door + new Vector3(-0.8f, 0f, 1.2f), Color.white);
            Face(vaelor, table);
            // two eyes in the dark corner
            var eyes = new GameObject("Eyes").transform; eyes.SetParent(actors, false);
            var eyeMat = Core.RuntimeAssetOwner.Own(eyes.gameObject, new Material(Shader.Find("Universal Render Pipeline/Unlit"))); eyeMat.color = new Color(0.75f, 0.95f, 1f);
            foreach (float x in new[] { -0.06f, 0.06f })
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(e.GetComponent<Collider>());
                e.transform.SetParent(eyes, false); e.transform.localPosition = new Vector3(x, 0f, 0f); e.transform.localScale = new Vector3(0.05f, 0.025f, 0.02f);
                e.GetComponent<Renderer>().sharedMaterial = eyeMat;
            }
            eyes.position = HomeBase.NyxCorner + new Vector3(0f, 1.45f, 0.1f);
            eyes.rotation = Quaternion.LookRotation(hero.position - eyes.position);
            eyes.gameObject.SetActive(false);
            StartCoroutine(cs.Shot(() => table + new Vector3(2.4f, 1.9f, -2.6f), () => table + new Vector3(2f, 1.8f, -2.2f), () => ezra.position + Up(0.9f), () => ezra.position + Up(1f), 42f, 38f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            float ePitch = Pitch("npc_c4_ezra"), nPitch = Pitch("npc_nyx");
            yield return cs.Say("Ezra", "Took your time. You said two days, Vaelor. It's been five.", ePitch, 0.4f);
            yield return cs.Say("Vaelor", "We had company.", 0.8f, 0.4f);
            yield return cs.Say("Ezra", N("{name}! The one who walked me out of the hold. Sit, sit — mind the maps, they're important. Probably."), ePitch, 0.5f);
            yield return cs.Say(heroName, "Your boots are on my table.", HeroPitch, 0.4f);
            yield return cs.Say("Ezra", "It's a very good table.", ePitch, 0.6f);
            // the eyes
            StartCoroutine(cs.Shot(() => hero.position + new Vector3(0.6f, 1.7f, 0.5f), () => hero.position + new Vector3(0.5f, 1.65f, 0.4f), () => eyes.position, () => eyes.position, 34f, 28f, 6f, 0.001f));
            yield return Cutscene.Wait(0.8f);
            eyes.gameObject.SetActive(true);
            AudioDirector.Play(SfxKind.Whisper, 0.5f, 1.2f, eyes.position);
            yield return cs.Say("Nyx", N("Hello, farm {boy}."), nPitch, 0.5f);
            yield return cs.Say(heroName, "Nyx?! How long have you been standing there?", HeroPitch, 0.3f);
            var nyx = Actor("V5_nyx", "Nyx", HomeBase.NyxCorner, Color.white);
            Face(nyx, hero.position);
            eyes.gameObject.SetActive(false);
            yield return cs.Say("Nyx", "Long enough to watch you check the pantry on the way in.", nPitch, 0.5f);
            // Vaelor sits and puts his feet up too
            StartCoroutine(Walk(vaelor, vaelor.position, HomeBase.VaelorSeat, 1.8f));
            StartCoroutine(cs.Shot(() => table + new Vector3(0f, 2.6f, -3.2f), () => table + new Vector3(0f, 2.3f, -2.6f), () => table + Up(0.8f), () => table + Up(0.8f), 48f, 44f, 6f, 0.002f));
            yield return Cutscene.Wait(1.9f);
            Face(vaelor, table + Vector3.left * 2f);
            vaelor.rotation = vaelor.rotation * Quaternion.Euler(-14f, 0f, 0f);
            StartCoroutine(Walk(nyx, nyx.position, HomeBase.NyxCorner + new Vector3(1.4f, 0f, 1.2f), 1.2f));
            yield return cs.Say("Vaelor", "Sit down. We can talk.", 0.8f, 1f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        protected override void Finish()
        {
            var hb = HomeBase.Current;
            if (hb != null) foreach (var n in new[] { hb.Ezra, hb.Nyx, hb.Vaelor }) if (n != null) n.gameObject.SetActive(true);
            if (!CutsceneGallery.Active && hb != null) hb.OpenTalk();
        }
    }

    /// <summary>The chapter's end: all four out through the gate onto the road toward the revolutionaries' camp;
    /// Vaelor's circle, the light, and only the horizon left.</summary>
    public class HorizonScene : WildScene
    {
        public static void Play() => Launch<HorizonScene>("The Horizon");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var hb = HomeBase.Current;
            if (hb != null) foreach (var n in new[] { hb.Ezra, hb.Nyx, hb.Vaelor }) if (n != null) n.gameObject.SetActive(false);
            Vector3 gate = HomesteadMap.YardGate, road = HomesteadMap.RoadOut;
            Vector3 dir = road - gate; dir.y = 0f; dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            var hero = HeroHere(); var vaelor = Actor("V5_c1_aldric", "Vaelor", gate + Vector3.forward * 3f, Color.white);
            var ezra = Actor("C4_Ezra", "Ezra", gate + Vector3.forward * 4.2f + Vector3.left, Color.white);
            var nyx = Actor("V5_nyx", "Nyx", gate + Vector3.forward * 4.4f + Vector3.right, Color.white);
            hero.position = gate + Vector3.forward * 3.2f + Vector3.right * 1.2f;
            var group = new[] { vaelor, hero, ezra, nyx };
            Vector3[] spots = { road, road - side * 1.4f - dir * 0.8f, road + side * 1.4f - dir * 0.8f, road - dir * 1.8f };
            for (int i = 0; i < group.Length; i++) StartCoroutine(Walk(group[i], group[i].position, spots[i], 5.5f));
            StartCoroutine(cs.Shot(() => road + dir * 7f + side * 3f + Up(2.2f), () => road + dir * 6f + side * 2.5f + Up(2f), () => gate + Up(1.2f), () => road + Up(1.2f), 44f, 40f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            yield return cs.Say("Ezra", "Goodbye, very good table.", Pitch("npc_c4_ezra"), 0.4f);
            yield return Cutscene.Wait(3.2f);
            for (int i = 0; i < group.Length; i++) Face(group[i], road + dir * 6f);
            yield return cs.Say("Vaelor", "Stand close. All of you — closer than that, Ezra.", 0.8f, 0.3f);
            var circle = VioletCircle(actors, road - dir * 0.6f + Up(0.03f), 5f);
            AudioDirector.Play(SfxKind.HitMagic, 0.9f, 0.5f, road);
            StartCoroutine(cs.Shot(() => road + dir * 5f + Up(6f), () => road + dir * 4f + Up(7f), () => road, () => road, 50f, 46f, 3f, 0.004f));
            yield return Cutscene.Wait(2.2f);
            yield return cs.Fade(Color.white, 1f, 0.5f);
            foreach (var g in group) g.gameObject.SetActive(false);
            if (circle != null) circle.SetActive(false);
            // only the road and the horizon
            StartCoroutine(cs.Shot(() => road - dir * 3f + Up(1.6f), () => road - dir * 3.5f + Up(2.4f), () => road + dir * 40f + Up(3f), () => road + dir * 80f + Up(14f), 50f, 54f, 8f, 0.001f));
            yield return cs.Fade(Color.white, 0f, 2.5f);
            yield return Cutscene.Wait(3f);
            yield return cs.Fade(Color.black, 1f, 2f);
        }

        protected override void Finish()
        {
            if (!CutsceneGallery.Active) HomeBase.EndChapter();
        }
    }
}
