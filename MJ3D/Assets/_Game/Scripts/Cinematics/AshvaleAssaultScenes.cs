using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Homecoming;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Up out of the Hollow with Vaelor: the army all round the Hollow's mouth, and her laughing. She was the
    /// government's from the first day; the medallion in the rubble was a lie to keep him digging. Vaelor: kill the
    /// commander first. (The lines are Claude's; the user corrects them.)</summary>
    public class BetrayalScene : WildScene
    {
        public static void Play() => Launch<BetrayalScene>("Thank You, Hero");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var ruins = AshvaleRuins.Current;
            Vector3 mouth = ruins != null && ruins.HollowSpot != null ? ruins.HollowSpot.position : new Vector3(23f, 0f, 25f);
            Vector3 toTown = new Vector3(-0.5f, 0f, -1f).normalized, side = Vector3.Cross(Vector3.up, toTown);
            string love = Romance.Name;
            float pitch = Pitch(Romance.NpcId);
            var hero = HeroHere();
            hero.position = mouth + side * 0.9f;
            var vaelor = Actor("V5_c1_aldric", "Vaelor", mouth - side * 0.9f, Color.white);
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(false);
            Vector3 herAt = mouth + toTown * 7f;
            var her = Actor(Romance.IsLira ? "V5_c1_lira" : "V5_c1_elin", love, herAt, Color.white);
            // the soldiers in a half ring behind her, archers further back, a mage at each end
            var men = new List<Transform>();
            for (int i = 0; i < 7; i++)
            {
                Vector3 p = mouth + Quaternion.Euler(0f, -70f + i * 23f, 0f) * toTown * 9.5f;
                men.Add(Actor(i == 0 || i == 6 ? "V5_c9_battle_mage" : "V5_c9_soldier", "Soldier", p, Color.white));
            }
            for (int i = 0; i < 3; i++) men.Add(Actor("V5_c9_army_archer", "Archer", mouth + toTown * 13f + side * ((i - 1) * 5f), Color.white));
            foreach (var m in men) Face(m, mouth);
            Face(her, mouth); Face(hero, herAt); Face(vaelor, herAt);
            Vector3 mid = (mouth + herAt) * 0.5f;
            StartCoroutine(cs.Shot(() => mouth - toTown * 3f + side * 4f + Up(4.5f), () => mouth - toTown * 2f + side * 3f + Up(3.8f), () => mid + Up(1f), () => herAt + Up(1.2f), 50f, 44f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1.2f);
            AudioDirector.Play(SfxKind.Thud, 0.6f, 0.9f, herAt);
            yield return cs.Say(love, "Ha! There you are. Thank you, hero — for keeping him in one place.", pitch, 0.5f);
            StartCoroutine(cs.Shot(() => herAt - toTown * 3.4f + side * 1.6f + Up(1.7f), () => herAt - toTown * 3f + side * 1.4f + Up(1.65f), () => Head(her), () => Head(her), 38f, 34f, 10f, 0.002f));
            yield return cs.Say("Vaelor", N("{love}...?"), 0.8f, 0.4f);
            yield return cs.Say(love, "Did you really think a village girl just happened to have that much power in her? I was sent to watch you, Vaelor. From the very first day.", pitch, 0.5f);
            yield return cs.Say(love, "Your medallion in the rubble? There was never any medallion down there. Just a reason to keep you digging until they came.", pitch, 0.5f);
            yield return cs.Say(heroName, N("{love}... why?"), HeroPitch, 0.4f);
            yield return cs.Say(love, "Because the side that wins pays better than heroes do. Take them!", pitch, 0.4f);
            StartCoroutine(Walk(her, herAt, herAt + toTown * 9f, 2.5f));
            StartCoroutine(cs.Shot(() => mouth + toTown * 2.2f + side * 1.8f + Up(1.7f), () => mouth + toTown * 1.8f + side * 1.5f + Up(1.6f), () => Head(vaelor), () => Head(vaelor), 36f, 32f, 9f, 0.002f));
            yield return cs.Say("Vaelor", "I spent my mana down there to the last drop — I can't fold us out of this. So we fight.", 0.8f, 0.3f);
            yield return cs.Say("Vaelor", "Look. The south gate — their commander. Kill him first, and the rest will lose heart.", 0.8f, 0.8f);
            yield return cs.Fade(Color.black, 1f, 0.6f);
        }

        protected override void Finish()
        {
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(true);
            if (CutsceneGallery.Active) return;
            HomecomingStory.Mark(HomecomingStory.Betrayed);
            if (AshvaleRuins.Current != null) AshvaleRuins.Current.StartAssault();
        }
    }

    /// <summary>The army breaks; at the south gate she stands in the way, throws off her cloak — the government's white
    /// and gold under it — and the chains come out.</summary>
    public class InTheWayScene : WildScene
    {
        public static void Play() => Launch<InTheWayScene>("She Stands in the Way");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var fight = HerFight.Current;
            Vector3 at = fight != null ? fight.Spot : new Vector3(24f, 0f, -37f);
            Vector3 heroAt = fight != null ? fight.HeroAt : at + Vector3.forward * 9f;
            string love = Romance.Name;
            float pitch = Pitch(Romance.NpcId);
            var hero = HeroHere(); hero.position = heroAt;
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(false);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", heroAt + Vector3.right * 1.6f, Color.white);
            var her = Actor(Romance.IsLira ? "V5_c1_lira" : "V5_c1_elin", love, at, Color.white);
            Face(hero, at); Face(vaelor, at); Face(her, heroAt);
            Vector3 d = heroAt - at; d.y = 0f; d.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, d);
            StartCoroutine(cs.Shot(() => at + d * 3f + side * 2.4f + Up(1.8f), () => at + d * 2.5f + side * 2f + Up(1.7f), () => Head(her), () => Head(her), 38f, 34f, 9f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return cs.Say(love, "Not so fast.", pitch, 0.5f);
            yield return cs.Say(heroName, N("Let us go, {love}. It's over — they're running."), HeroPitch, 0.4f);
            yield return cs.Say(love, "They are. I'm not. Vane wants him... and now he wants you as well.", pitch, 0.4f);
            Player.AnimCue.Fire(her, Player.CutsceneMoves.CloakOff, "Interact");   // the cloak off: white and gold under it
            yield return Cutscene.Wait(1.1f);   // her hands at the clasp, then the cloak flung back: the light as it goes
            VFX.SpellVfx.HolyLight(at, 1.6f);
            her.gameObject.SetActive(false);
            her = Actor(Romance.IsLira ? "V5_c9_lira_mage" : "V5_c9_elin_mage", love, at, Color.white);
            Face(her, heroAt);
            // the arms finish the throw (the new body picks the move up half-way, as the old one left it)
            var herAnim = her.GetComponentInChildren<Animator>();
            if (Player.AnimCue.HasState(her, Player.CutsceneMoves.CloakOff)) { herAnim.Rebind(); herAnim.Play(Player.CutsceneMoves.CloakOff, 0, 0.5f); herAnim.Update(0f); }
            AudioDirector.Play(SfxKind.Sting, 0.8f, 1.3f, at);
            yield return Cutscene.Wait(0.8f);
            // in front of Vaelor, between him and her (the camera used to stand inside him; 2026-11-04)
            Vector3 vp = vaelor.position;
            StartCoroutine(cs.Shot(() => vp - d * 2.8f + side * 1.1f + Up(1.75f), () => vp - d * 2.4f + side * 0.9f + Up(1.7f), () => Head(vaelor), () => Head(vaelor), 38f, 34f, 7f, 0.002f));
            yield return cs.Say("Vaelor", "Careful. Those chains are my own magic. I taught it to her.", 0.8f, 0.3f);
            yield return cs.Say(love, "And you taught it well.", pitch, 0.6f);
            yield return cs.Fade(Color.black, 1f, 0.5f);
        }

        protected override void Finish()
        {
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(true);
            if (!CutsceneGallery.Active && HerFight.Current != null) HerFight.Current.Begin();
        }
    }

    /// <summary>Her end: proud to the last, no remorse.</summary>
    public class HerDeathScene : WildScene
    {
        static Vector3 where;
        public static void Play(Vector3 at) { where = at; Launch<HerDeathScene>("Vane Sees Everything"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 0.6f);
            cs.Letterbox(true);
            yield return null;
            string love = Romance.Name;
            float pitch = Pitch(Romance.NpcId);
            var fight = HerFight.Current;
            if (fight != null && fight.Her != null) fight.Her.gameObject.SetActive(false);
            Vector3 at = where != Vector3.zero ? where : new Vector3(24f, 0f, -37f);
            var her = Actor(Romance.IsLira ? "V5_c9_lira_mage" : "V5_c9_elin_mage", love, at, Color.white);
            var hero = HeroHere();
            Vector3 d = hero.position - at; d.y = 0f;
            if (d.magnitude < 1.5f || d.magnitude > 4f) { hero.position = at + (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward) * 2.2f; d = hero.position - at; d.y = 0f; }
            d.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, d);
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(false);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", hero.position + side * 1.8f + d * 0.6f, Color.white);
            Face(her, hero.position); Face(hero, at); Face(vaelor, at);
            Player.AnimCue.Fire(her, Player.CutsceneMoves.HitBody, "Hit");
            StartCoroutine(cs.Shot(() => at + d * 2.6f + side * 3f + Up(1.7f), () => at + d * 2.2f + side * 2.6f + Up(1.6f), () => (at + hero.position) * 0.5f + Up(1.1f), () => Head(her, 1.1f), 40f, 36f, 10f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return cs.Say(heroName, "It didn't have to be like this.", HeroPitch, 0.6f);
            yield return cs.Say(love, "...Didn't it? You'll lose anyway. All of you.", pitch, 0.5f);
            yield return cs.Say(love, "Vane sees everything.", pitch, 1.2f);
            yield return cs.Fade(Color.black, 1f, 1.4f);
            her.gameObject.SetActive(false);
            StartCoroutine(cs.Shot(() => vaelor.position - d * 2.4f + side * 1.2f + Up(1.7f), () => vaelor.position - d * 2f + side * 1f + Up(1.6f), () => Head(vaelor), () => Head(vaelor), 36f, 32f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return cs.Say("Vaelor", "...She was the best student I ever had.", 0.8f, 1.2f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(true);
            if (CutsceneGallery.Active) return;
            HomecomingStory.Mark(HomecomingStory.HerDead);
            InvitationScene.Play();
        }
    }

    /// <summary>Vaelor's invitation: a meeting not far off, an old empty house past the farms; they walk (his mana);
    /// three days with the whole country after them. Then the flight begins.</summary>
    public class InvitationScene : WildScene
    {
        public static void Play() => Launch<InvitationScene>("The Invitation");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 h = hero.position, f = hero.forward; f.y = 0f;
            if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
            f.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, f);
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(false);
            var vaelor = Actor("V5_c1_aldric", "Vaelor", h + f * 1.8f + side * 0.6f, Color.white);
            Face(vaelor, h); Face(hero, vaelor.position);
            Vector3 mid = (h + vaelor.position) * 0.5f;
            StartCoroutine(cs.Shot(() => mid + side * 3.6f + Up(1.8f), () => mid + side * 3f + Up(1.7f), () => mid + Up(1.3f), () => mid + Up(1.3f), 40f, 36f, 14f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return cs.Say("Vaelor", "Come with me. I have a meeting, not far from here — an old house out past the farms. Nobody's lived there for years. Two friends of mine will be waiting.", 0.8f, 0.4f);
            yield return cs.Say("Vaelor", "I've heard a great deal about you. I think they'd like to meet you.", 0.8f, 0.4f);
            yield return cs.Say(heroName, "Can't you just... fold us there?", HeroPitch, 0.4f);
            yield return cs.Say("Vaelor", "Down there I spent every drop of mana I had, and it comes back slowly. I'll need all of it later. So we walk.", 0.8f, 0.4f);
            yield return cs.Say("Vaelor", "Three days. Somebody will have run to tell them by now that you're really here. They'll be on us the whole way.", 0.8f, 0.4f);
            yield return cs.Say(heroName, "An old house, out past the farms. ...Which old house?", HeroPitch, 0.4f);
            yield return cs.Say("Vaelor", "You'll see. Now run.", 0.8f, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish()
        {
            var vc = VaelorCompanion.Current; if (vc != null) vc.gameObject.SetActive(true);
            if (!CutsceneGallery.Active) AshvaleRuins.BeginFlight();
        }
    }
}
