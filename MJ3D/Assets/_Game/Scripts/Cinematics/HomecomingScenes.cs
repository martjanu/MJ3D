using System.Collections;
using Ashvale.Audio;
using Ashvale.Homecoming;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter IX's scenes (ashvale-chapter9-design.md, "Cutscenes"). The opening (the council, then the montage of
    /// the old places learning he is "the fourth villain") runs once, on the first arrival in the meadows.
    /// </summary>
    public static class HomecomingScenes
    {
        /// <summary>Once a game: the council, then the montage.</summary>
        public static void Opening()
        {
            if (HomecomingStory.Has(HomecomingStory.SawOpening)) return;
            HomecomingStory.Mark(HomecomingStory.SawOpening);
            CouncilNineScene.Play(true);
        }
    }

    /// <summary>9.1 The council again: the Sword and the Shadow gone without a trace; the man who freed them named the
    /// fourth villain, to every board in the world; and a plan for the Traveller: "our agent in Ashvale".</summary>
    public class CouncilNineScene : WildScene
    {
        public static void Play(bool chain = false) { Chain = chain; Launch<CouncilNineScene>("The Fourth Villain"); }
        GameObject hall;
        static readonly Color Shadow = new Color(0.13f, 0.12f, 0.14f);

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            hall = WildwoodScenes.Set("Council Hall");
            if (hall == null) yield break;
            hall.SetActive(true);
            cs.DarkSet(true);
            yield return null;
            Vector3 c = hall.transform.position;
            var rulers = new Transform[4];
            Vector3[] at = { new Vector3(0f, 0f, 3.2f), new Vector3(-1.6f, 0f, 1.2f), new Vector3(1.6f, 0f, 1.2f), new Vector3(-1.6f, 0f, -1.2f) };
            // only silhouettes, never faces (the user, 2026-11-09), as in Chapter VII's council
            for (int i = 0; i < 4; i++) { rulers[i] = Actor("V5_council", "Ruler", c + at[i], Shadow, i == 0 ? 1.06f : 1f); CouncilScene.Silhouette(rulers[i]); Face(rulers[i], c + new Vector3(0f, 0f, 0.4f)); }
            Transform head = rulers[0];
            float deep = 0.72f, cold = 0.86f, dry = 0.95f, sharp = 1.05f;
            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 5.5f, -9f), () => c + new Vector3(0f, 3.4f, -6f), () => c + Up(1f), () => c + Up(1.2f), 40f, 36f, 7f, 0.004f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            yield return cs.Say("A voice in the dark", "The Sword is gone. The Shadow is gone. Not a footprint, not a whisper, from the Wildwood to the sea.", cold, 1.0f);
            yield return cs.Say("Another", "And the one who opened both their cages walked out over the Greyspine in winter. Nobody does that by accident.", dry, 0.9f);
            StartCoroutine(cs.Shot(() => c + new Vector3(2.8f, 2.2f, -2.4f), () => c + new Vector3(2.4f, 2.0f, -2.0f), () => rulers[2].position + Up(1.4f), () => rulers[2].position + Up(1.4f), 34f, 32f, 5f, 0.003f));
            yield return cs.Say("The fourth", N("{He} is with them. Then let the world know it. Every board, every gate, every tavern wall."), sharp, 0.9f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.1f, 2.1f, -1.3f), () => c + new Vector3(0.9f, 2.0f, -0.9f), () => head.position + Up(1.4f), () => head.position + Up(1.4f), 34f, 32f, 6f, 0.003f));
            yield return cs.Say("At the head of the table", N("So be it. Name {him}. {Epithet}. The fourth villain."), deep, 1.2f);
            yield return cs.Say("A voice in the dark", "And the Traveler?", cold, 0.6f);
            yield return cs.Say("At the head of the table", "The Traveler goes home sooner or later. They all do. We have someone waiting for him in Ashvale.", deep, 0.8f);
            yield return cs.Say("Another", "Our agent in Ashvale. Patient, and very, very good.", dry, 0.9f);
            yield return cs.Say("At the head of the table", "When he comes, she will hold him for us. And this time we will be ready.", deep, 1.5f);
            yield return cs.Fade(Color.black, 1f, 1.5f);
        }

        protected override void Finish()
        {
            if (hall != null) hall.SetActive(false);
            if (cs != null) cs.DarkSet(false);
            Next(() => FourthVillainMontage.Play(true));
        }
    }

    /// <summary>9.2 The montage: the news goes round the world, place by place — Vellmark's square, the Wildwood's
    /// crossroads and Maren, Emberfall, the lighthouse at Saltreach, Sunwell rebuilt beside its ruins.</summary>
    public class FourthVillainMontage : WildScene
    {
        public static void Play(bool chain = false) { Chain = chain; Launch<FourthVillainMontage>("The News Goes Round"); }
        GameObject set;
        bool desert;
        /// <summary>Sunwell's people wear the desert's robes and head-wraps (Chapter II), not Ashvale's clothes.</summary>
        protected override bool DesertPeople => desert;

        IEnumerator Place(string setName)
        {
            if (set != null) set.SetActive(false);
            set = WildwoodScenes.Set(setName);
            if (set != null) set.SetActive(true);
            yield return null;
        }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            string hero = heroName;

            // Vellmark: a crier on the square, a fresh poster, the crowd
            yield return Place("IX Vellmark");
            if (set != null)
            {
                Vector3 c = set.transform.position;
                var crier = Actor("V5_herald", "Town Crier", c + new Vector3(-1.2f, 0f, 0.6f), Color.white);
                var a = Actor("V5_commoner_m", "Townsman", c + new Vector3(-2.9f, 0f, -0.6f), Color.white);
                var b = Actor("V5_commoner_f", "Townswoman", c + new Vector3(-2.3f, 0f, -1.8f), Color.white);
                Face(crier, c + new Vector3(-2.6f, 0f, -1.2f)); Face(a, crier.position); Face(b, crier.position);
                StartCoroutine(cs.Shot(() => c + new Vector3(2.6f, 2.3f, -6.5f), () => c + new Vector3(1.8f, 2.0f, -5.4f), () => c + new Vector3(-1.2f, 1.4f, 0f), () => c + new Vector3(-1.2f, 1.3f, 0f), 44f, 40f, 7f, 0.003f));
                yield return cs.Fade(Color.black, 0f, 1f);
                AudioDirector.Play(SfxKind.Bell, 0.6f, 1f, crier.position);
                yield return cs.Say("Town Crier", "By order of the Crown Council! Wanted, alive or dead: " + hero + ", " + World.HeroEpithet.Lower + ", the fourth villain, who freed the Sword and walked the Shadow out of the Pit!", 0.95f, 0.6f);
                yield return cs.Say("Townsman", N("The one from Ruler's Day? I watched {him} fight."), 1.0f, 0.5f);
                yield return cs.Fade(Color.black, 1f, 0.5f);
            }
            // the Wildwood: a road warden nails a notice to the crossroads post; at her fire, Maren reads one
            yield return Place("IX Crossroads");
            if (set != null)
            {
                Vector3 c = set.transform.position;
                var warden = Actor("V5_ww_guard", "Road Warden", c + new Vector3(0.9f, 0f, -0.4f), Color.white);
                Face(warden, c + new Vector3(0f, 0f, 0.4f));
                var anim = Anim(warden); if (anim != null) anim.SetTrigger("Attack");
                StartCoroutine(cs.Shot(() => c + new Vector3(-3f, 1.8f, -3.5f), () => c + new Vector3(-2.2f, 1.7f, -2.8f), () => c + Up(1.6f), () => c + Up(1.6f), 40f, 36f, 4f, 0.003f));
                yield return cs.Fade(Color.black, 0f, 0.6f);
                for (int i = 0; i < 3; i++) { AudioDirector.Play(SfxKind.Thud, 0.6f, 1.5f, c); yield return Cutscene.Wait(0.35f); }
                var maren = Actor("V5_maren", "Maren Grau", c + new Vector3(8f, 0f, 2f), Color.white);
                Face(maren, maren.position + new Vector3(2.4f, 0f, 3.9f));   // toward the camera, the notice in her hands
                StartCoroutine(cs.Shot(() => maren.position + new Vector3(2.6f, 1.8f, 4.2f), () => maren.position + new Vector3(2.2f, 1.7f, 3.6f), () => maren.position + Up(1.1f), () => maren.position + Up(1.2f), 42f, 38f, 4f, 0.002f));
                yield return cs.Say("Maren Grau", N("{Epithet}. Hm. Whether {he} likes it or not, {he}'s one of us now."), Pitch(Wildwood.HamletStory.MarenNpc), 0.8f);
                yield return cs.Fade(Color.black, 1f, 0.5f);
            }
            // Emberfall: Bram and Wren with the notice, laughing
            yield return Place("IX Emberfall");
            if (set != null)
            {
                Vector3 c = set.transform.position;
                var bram = Actor("V5_ww_traveller", "Bram Coldwater", c + new Vector3(-0.8f, 0f, 0f), Color.white);
                var wren = Actor("V5_wren", "Wren Morne", c + new Vector3(0.8f, 0f, 0.2f), Color.white);
                Face(bram, wren.position); Face(wren, bram.position);
                StartCoroutine(cs.Shot(() => c + new Vector3(0f, 1.8f, -4f), () => c + new Vector3(0f, 1.6f, -3.2f), () => c + Up(1.4f), () => c + Up(1.4f), 40f, 36f, 6f, 0.003f));
                yield return cs.Fade(Color.black, 0f, 0.6f);
                yield return cs.Say("Bram Coldwater", N("Ha! Over the high crossing in winter, and now this. {Epithet}, the fourth villain! {He} brought it on {himself}, that one."), 0.9f, 0.4f);
                yield return cs.Say("Wren Morne", N("{He}'ll be all right. {He}'s got the medallion... and my brother's map."), Pitch(Mountain.GreyspineStory.WrenNpc), 0.8f);
                yield return cs.Fade(Color.black, 1f, 0.5f);
            }
            // Saltreach: someone who'd climbed the lighthouse before brings Tobias the news
            yield return Place("IX Lighthouse");
            if (set != null)
            {
                Vector3 c = set.transform.position;
                var keeper = Actor("V5_c3_keeper", "Tobias Wren", c + new Vector3(0.9f, 0f, 0.4f), Color.white);
                var visitor = Actor("V5_merchant", "A Traveller", c + new Vector3(-0.9f, 0f, 0f), Color.white);
                Face(keeper, visitor.position); Face(visitor, keeper.position);
                StartCoroutine(cs.Shot(() => c + new Vector3(1.2f, 2.4f, -7.5f), () => c + new Vector3(0.8f, 2.1f, -6.2f), () => c + new Vector3(0f, 2.2f, 1f), () => c + new Vector3(0f, 1.8f, 0.5f), 46f, 40f, 6f, 0.003f));
                yield return cs.Fade(Color.black, 0f, 0.6f);
                AudioDirector.Play(SfxKind.Splash, 0.25f, 0.6f, c);   // the sea at the rocks below
                yield return cs.Say("A Traveller", N("You remember the one who mended your lamp? They're calling {him} {epithet} now. The fourth villain. Posters in every port."), 1.0f, 0.4f);
                yield return cs.Say("Tobias Wren", N("Hah! Good {lad}. Anybody the government hangs a name like that on is worth knowing."), Pitch("npc_keeper"), 0.8f);
                yield return cs.Fade(Color.black, 1f, 0.5f);
            }
            // Sunwell, rebuilt beside its ruins: a poster on a new wall
            yield return Place("IX Sunwell");
            if (set != null)
            {
                Vector3 c = set.transform.position;
                desert = true;
                var a = Villager("Sunwell Villager", c + new Vector3(-0.8f, 0f, -0.6f), new Color(0.8f, 0.7f, 0.5f));
                var b = Villager("Sunwell Elder", c + new Vector3(1.0f, 0f, -0.9f), new Color(0.7f, 0.6f, 0.45f));
                Face(a, c + new Vector3(0.2f, 0f, 1.9f)); Face(b, c + new Vector3(0.2f, 0f, 1.9f));
                StartCoroutine(cs.Shot(() => c + new Vector3(-6f, 3f, -8f), () => c + new Vector3(-3.5f, 2.2f, -5f), () => c + Up(1.5f), () => c + Up(1.5f), 46f, 38f, 7f, 0.003f));
                yield return cs.Fade(Color.black, 0f, 0.8f);
                yield return cs.Say("Sunwell Villager", N("That's {him}. That's the one who stood with us when the worms came."), 1.05f, 0.4f);
                yield return cs.Say("Sunwell Elder", "Then it's the government that has it wrong. Leave the poster. Let them see who we'd follow.", 0.85f, 1.0f);
                yield return cs.Fade(Color.black, 1f, 0.8f);
            }
            if (set != null) set.SetActive(false);
            set = null;
        }

        protected override void Finish()
        {
            if (set != null) set.SetActive(false);
            Core.UIMessageEvent.Show("West, over the meadows, to Ashvale. Mind the roads: your face is on every post.", new Color(0.95f, 0.85f, 0.6f));
        }
    }
}
