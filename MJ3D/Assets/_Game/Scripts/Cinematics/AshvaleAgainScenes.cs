using System.Collections;
using Ashvale.Audio;
using Ashvale.Homecoming;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>Chapter IX in Ashvale (the lines are Claude's; the user corrects them): coming home to a damaged, empty
    /// town; the girl he loved at the Hollow's mouth; the one who digs at the bottom; the medallion.</summary>
    public class AshvaleArrivalScene : WildScene
    {
        public static void Play() => Launch<AshvaleArrivalScene>("Ashvale Again");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var hero = HeroHere();
            Vector3 h = hero.position;
            Face(hero, Vector3.zero);
            // high over the gate road, looking up the town to the square: holes in the roofs, scorched walls, nobody
            StartCoroutine(cs.Shot(() => h + new Vector3(-8f, 8f, 2f), () => h + new Vector3(-12f, 7f, 4f), () => new Vector3(-6f, 1f, -32f), () => new Vector3(-24f, 1f, -18f), 52f, 46f, 9f, 0.002f));   // over the fallen houses and the barn
            yield return cs.Fade(Color.black, 0f, 2f);
            AudioDirector.Play(SfxKind.Creak, 0.4f, 0.8f, h + new Vector3(-8f, 2f, 6f));   // a shutter on one hinge, in the wind
            yield return cs.Say(heroName, "Ashvale...", HeroPitch, 1.0f);
            yield return cs.Say(heroName, "Half the roofs gone. The walls black with smoke. ...What happened here?", HeroPitch, 0.8f);
            StartCoroutine(cs.Shot(() => h + new Vector3(1.6f, 1.7f, 2.4f), () => h + new Vector3(1.3f, 1.6f, 2f), () => Head(hero), () => Head(hero), 36f, 32f, 6f, 0.002f));
            yield return cs.Say(heroName, "Hello?! ...Anyone?", HeroPitch, 1.4f);
            yield return cs.Say(heroName, "Two days on foot to get home, and there's no one to come home to.", HeroPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 1f);
        }

        protected override void Finish() => Core.UIMessageEvent.Show("Look around. Someone might still be here.", new Color(0.95f, 0.85f, 0.6f));
    }

    /// <summary>She's on the road into town (Elin or Lira; at the Hollow's mouth before 2026-11-25): he's very glad to see her; the monsters came up out of the
    /// Hollow, everyone else was sent away, she stayed to finish something; someone's been digging at the bottom.</summary>
    public class MeetHerScene : WildScene
    {
        public static void Play() => Launch<MeetHerScene>("At the Hollow's Mouth");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var ruins = AshvaleRuins.Current;
            Vector3 spot = ruins != null && ruins.HerSpot != null ? ruins.HerSpot.position : new Vector3(25f, 0f, 29f);
            string love = Romance.Name;
            var her = Actor(Romance.IsLira ? "V5_c1_lira" : "V5_c1_elin", love, spot, Color.white);
            if (ruins != null && ruins.Her != null) ruins.Her.gameObject.SetActive(false);
            Vector3 toTown = new Vector3(-0.5f, 0f, -1f).normalized;
            var hero = HeroHere();
            hero.position = spot + toTown * 2.2f;
            Face(her, hero.position); Face(hero, spot);
            float pitch = Pitch(Romance.NpcId);
            Vector3 mid = (spot + hero.position) * 0.5f, side = Vector3.Cross(Vector3.up, toTown);
            // side on, the two of them in the frame; then closer on each
            StartCoroutine(cs.Shot(() => mid + side * 4.2f + Up(1.8f), () => mid + side * 3.4f + Up(1.6f), () => mid + Up(1.3f), () => mid + Up(1.3f), 40f, 36f, 8f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            yield return cs.Say(love, "...You? It's really you!", pitch, 0.6f);
            yield return cs.Say(heroName, N("{love}! You're here. When I saw the town, I thought—"), HeroPitch, 0.5f);
            yield return cs.Say(love, "I'm all right. I'm all right. Look at you — you look like you walked over a mountain.", pitch, 0.5f);
            yield return cs.Say(heroName, "Two of them, more or less. What happened here?", HeroPitch, 0.5f);
            StartCoroutine(cs.Shot(() => spot + side * 2.2f - toTown * 0.6f + Up(1.6f), () => spot + side * 1.9f - toTown * 0.4f + Up(1.55f), () => Head(her), () => Head(her), 34f, 30f, 8f, 0.002f));
            yield return cs.Say(love, "Monsters. Out of the Hollow, all at once, in the spring. Bigger than anything you and I ever saw down there. The guild couldn't hold them.", pitch, 0.5f);
            yield return cs.Say(love, "Everyone else was sent south. I stayed. I've a few things to finish here before I go too.", pitch, 0.6f);
            yield return cs.Say(heroName, "I walked all this way to come home and live quietly. ...This isn't quite what I had in mind.", HeroPitch, 0.5f);
            StartCoroutine(cs.Shot(() => spot + toTown * 4.5f + new Vector3(3f, 2.2f, 0f), () => spot + toTown * 4f + new Vector3(2.4f, 2f, 0f), () => spot + Up(1.3f), () => spot + new Vector3(4f, 1.5f, 5f), 44f, 40f, 9f, 0.002f));
            yield return cs.Say(love, "There's something else. Someone's been down there at the bottom for days. Digging through the rubble where the ceiling came down. I can hear it at night.", pitch, 0.5f);
            yield return cs.Say(love, "Maybe you can find out who. You're the only one I'd trust to go down there now.", pitch, 0.6f);
            yield return cs.Say(heroName, "Then I'll go and see.", HeroPitch, 1.0f);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            var ruins = AshvaleRuins.Current;
            if (ruins != null && ruins.Her != null) ruins.Her.gameObject.SetActive(true);
            if (!CutsceneGallery.Active) AshvaleRuins.SentDown();
        }
    }

    /// <summary>The collapsed fifth level: a man in a grey travelling cloak digging at the rubble; he turns on the hero at
    /// once (he expected no one down here). The hero half knows the face: Aldric, from the guild.</summary>
    public class TravellerIntroScene : WildScene
    {
        public static void Play() => Launch<TravellerIntroScene>("The One Who Digs");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            yield return null;
            var fight = TravellerFight.Current;
            Vector3 at = fight != null ? fight.Home : Vector3.zero;
            Vector3 entry = fight != null ? fight.Entry : at + Vector3.back * 12f;
            if (fight != null && fight.Boss != null) fight.Boss.gameObject.SetActive(false);
            var him = Actor("V5_c1_aldric", "The Traveller", at, Color.white);
            var hero = HeroHere();
            Vector3 dir = at - entry; dir.y = 0f; dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            hero.position = at - dir * 8f;
            Face(hero, at); Face(him, at + dir * 3f);   // his back to the hero, at the rubble
            Vector3 across = Vector3.Cross(Vector3.up, dir);
            StartCoroutine(cs.Shot(() => hero.position - dir * 3f + across * 2.2f + Up(3.6f), () => hero.position - dir * 2.2f + across * 1.8f + Up(3f), () => at + Up(1.2f), () => at + Up(1.4f), 44f, 38f, 6f, 0.002f));
            yield return cs.Fade(Color.black, 0f, 1f);
            for (int i = 0; i < 3; i++) { AudioDirector.Play(SfxKind.Thud, 0.5f, 0.8f, at); yield return Cutscene.Wait(0.5f); }
            yield return cs.Say(heroName, "Hello? ...Are you the one who's been digging?", HeroPitch, 0.4f);
            yield return TurnTo(him, hero.position, 0.5f);
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            StartCoroutine(cs.Shot(() => at - dir * 3f + side * 1.6f + Up(1.7f), () => at - dir * 2.5f + side * 1.3f + Up(1.6f), () => Head(him), () => Head(him), 34f, 30f, 6f, 0.003f));
            yield return cs.Say("The Traveller", "No one comes down here. No one. Who sent you?", 0.8f, 0.4f);
            yield return cs.Say(heroName, "Wait — I know you. Aldric? From the guild?", HeroPitch, 0.3f);
            yield return cs.Say("The Traveller", "Then you know too much already. You should have stayed up there.", 0.8f, 0.3f);
            VFX.SpellVfx.CastCharge(him, Combat.DamageType.Fire, 1.2f);
            AudioDirector.Play(SfxKind.BossRoar, 0.5f, 1.4f, at);
            yield return Cutscene.Wait(1.0f);
            yield return cs.Fade(Color.black, 1f, 0.4f);
        }

        protected override void Finish()
        {
            var fight = TravellerFight.Current;
            if (fight == null) return;
            if (fight.Boss != null) fight.Boss.gameObject.SetActive(true);
            if (!CutsceneGallery.Active) fight.Begin();
        }
    }

    /// <summary>The Traveller has lost a third of his health: the medallion falls out of the hero's pack. He knows it —
    /// his mother's, from Wren. The fight is over; the talk begins.</summary>
    public class MedallionScene : WildScene
    {
        public static void Play() => Launch<MedallionScene>("The Medallion");

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.white, 0.6f);
            cs.Letterbox(true);
            yield return null;
            var fight = TravellerFight.Current;
            var boss = fight != null ? fight.Boss : null;
            Vector3 at = boss != null ? boss.transform.position : Vector3.zero;
            if (boss != null) boss.gameObject.SetActive(false);
            var him = Actor("V5_c1_aldric", "Vaelor", at, Color.white);
            var hero = HeroHere();
            Vector3 h = hero.position;
            if ((h - at).magnitude < 4f) { Vector3 d = h - at; d.y = 0f; h = at + (d.sqrMagnitude > 0.01f ? d.normalized : Vector3.back) * 5f; hero.position = h; }
            Face(hero, at); Face(him, h);
            Vector3 mid = (h + at) * 0.5f;
            var medal = Actor("Medallion", "Medallion", mid, Color.white, 1f);   // (a missing prefab leaves an empty actor: the lines carry it)
            StartCoroutine(cs.Shot(() => mid + new Vector3(1.4f, 1.1f, -1.4f), () => mid + new Vector3(1.0f, 0.8f, -1.0f), () => mid + Up(0.1f), () => mid + Up(0.1f), 30f, 26f, 4f, 0.002f));
            yield return cs.Fade(Color.white, 0f, 0.6f);
            AudioDirector.Play(SfxKind.Coin, 0.8f, 0.7f, mid);   // silver on stone
            yield return Cutscene.Wait(1.2f);
            StartCoroutine(cs.Shot(() => OverShoulder(hero, him), () => OverShoulder(hero, him, 0.6f, 1.0f), () => Head(him), () => Head(him), 36f, 32f, 9f, 0.002f));
            yield return cs.Say("Vaelor", "...Stop. That medallion. The flame in the ring of runes.", 0.8f, 0.5f);
            yield return cs.Say("Vaelor", "That's my mother's. I lost it in the Emberfall mine when I was a boy. Where did you get it?", 0.8f, 0.4f);
            yield return cs.Say(heroName, "In that mine. Wren gave it back to me — she said to give it to you. That you'd know it came from her.", HeroPitch, 0.5f);
            yield return cs.Say("Vaelor", "Wren. ...Wren.", 0.8f, 0.8f);
            StartCoroutine(cs.Shot(() => OverShoulder(him, hero), () => OverShoulder(him, hero, 0.6f, 1.0f), () => Head(hero), () => Head(hero), 36f, 32f, 9f, 0.002f));
            yield return cs.Say("Vaelor", "Then you're no enemy of mine. Forgive me — down here, alone, I took you for one of theirs.", 0.8f, 0.4f);
            yield return cs.Say("Vaelor", "And you've grown. When you signed on at the guild you could barely lift a sword. I'd have put you down in one breath, back then.", 0.8f, 0.4f);
            yield return cs.Say(heroName, "Aldric. ...Or Vaelor, I suppose. The third villain off the posters.", HeroPitch, 0.4f);
            yield return cs.Say("Vaelor", "Both. Aldric was for Ashvale. Pick it up, it's yours to give. Then we should talk.", 0.8f, 1.0f);
            if (medal != null) medal.gameObject.SetActive(false);
            yield return cs.Fade(Color.black, 1f, 0.8f);
        }

        protected override void Finish()
        {
            var fight = TravellerFight.Current;
            if (fight != null && !CutsceneGallery.Active) fight.BecomeVaelor();
            Core.UIMessageEvent.Show("Talk to Vaelor.", new Color(0.95f, 0.85f, 0.6f));
        }
    }
}
