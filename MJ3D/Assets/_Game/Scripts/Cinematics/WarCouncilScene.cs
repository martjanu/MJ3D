using System.Collections;
using Ashvale.Audio;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter IX, just before the teleport (ashvale-chapter10-design.md §1): the War Council on the Keep's first floor
    /// (the approved sketch `Maps/Keep/view_2_war.png`). Marshal Stroud loud, Lord Chancellor Graive cold, Archmagister
    /// Mire quiet; they mean to confirm the rebels' camp and burn it. A messenger brings Ashvale's failure. Anger, then
    /// wariness. A woman's silhouette past the lamp listens and says nothing.
    /// The set is built here, far below the world, and goes with the actors.
    /// </summary>
    public class WarCouncilScene : WildScene
    {
        /// <summary>Seen in this game (a save that ended IX before the scene existed sees it at X's start).</summary>
        public const string SeenFlag = "ch10_war_council_seen";
        static System.Action then;

        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<WarCouncilScene>("The War Council"); }


        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            cs.DarkSet(true);
            cs.SpeakersKeepFacing = true;   // the hero isn't here: they face the table, the messenger his lords
            Vector3 c = new Vector3(0f, -400f, 0f);
            KeepWarSet.Build(actors, c);
            yield return null;

            // Stroud stands at the table's far side; Graive and Mire sit; the woman stands in the dark past the lamp
            var stroud = Actor("V5_c10_stroud", "Marshal Garran Stroud", c + new Vector3(0f, 0f, 2.9f), Color.white, 1.08f);
            var graive = Actor("V5_c10_graive", "Lord Chancellor Cassius Graive", c + new Vector3(-2.5f, 0f, 1.1f), Color.white);
            var mire = Actor("V5_c10_mire", "Archmagister Lucan Mire", c + new Vector3(2.5f, 0f, 1.1f), Color.white);
            var her = Actor("V5_c10_silhouette", "Silhouette", c + new Vector3(3.4f, 0f, 7.6f), Color.white, 1.04f);
            Vector3 table = c + Up(0.9f);
            Face(stroud, table); Face(graive, table); Face(mire, table); Face(her, table);
            float loud = 0.74f, cold = 0.9f, quiet = 1.0f;

            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 6.2f, -9.4f), () => c + new Vector3(0f, 3.6f, -7f), () => c + Up(1.4f), () => c + Up(1.2f), 42f, 38f, 7f, 0.003f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.0f, 2.3f, -0.9f), () => c + new Vector3(0.7f, 2.2f, -0.6f), () => graive.position + Up(1.3f), () => graive.position + Up(1.25f), 40f, 38f, 6f, 0.002f));
            yield return cs.Say("Lord Chancellor Graive", "Ashvale is settled. A hundred men, a commander, and our agent at his side. The intelligence was right: he was there.", cold, 1.0f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.5f, 2.0f, -2.2f), () => c + new Vector3(1.2f, 1.95f, -1.8f), () => stroud.position + Up(1.5f), () => stroud.position + Up(1.5f), 34f, 32f, 6f, 0.002f));
            yield return cs.Say("Marshal Stroud", "Then we close the book on the Traveller. One less name on the board.", loud, 0.9f);
            yield return cs.Say("Archmagister Mire", "And the other matter, Marshal?", quiet, 0.6f);
            yield return cs.Say("Marshal Stroud", "The rebels' camp. We have it, roughly: west of here, somewhere in the old jungle. Not exact.", loud, 0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.0f, 2.3f, -0.9f), () => c + new Vector3(0.7f, 2.2f, -0.6f), () => graive.position + Up(1.3f), () => graive.position + Up(1.25f), 40f, 38f, 6f, 0.002f));
            yield return cs.Say("Lord Chancellor Graive", "Then we confirm it. And if it is true, we destroy it. Whether they are home or not, that nest burns.", cold, 1.2f);

            // the messenger
            var m = Actor("V5_messenger", "Messenger", c + new Vector3(-0.6f, 0f, -8f), Color.white);
            AudioDirector.Play(SfxKind.DoorOpen, 1f, 0.9f, m.position);
            StartCoroutine(cs.Shot(() => c + new Vector3(2.6f, 2.0f, -5.8f), () => c + new Vector3(1.8f, 1.9f, -1.6f), () => m.position + Up(1.3f), () => c + new Vector3(-0.4f, 1.3f, -3.6f), 42f, 38f, 2.4f, 0.005f));
            yield return Walk(m, m.position, c + new Vector3(-0.4f, 0f, -3.6f), 1.6f);
            Face(m, stroud.position);
            yield return cs.Say("Messenger", "My lords... Ashvale. The assault failed. The commander is dead, and so is your agent.", 1.08f, 0.8f);
            yield return cs.Say("Marshal Stroud", "Dead? A hundred men, and the Traveller still walks?", loud, 0.5f);
            yield return cs.Say("Messenger", N("He wasn't alone, my lord. {Epithet} was with him. {He} stood between us and the Traveller, and {he} cut {his} way out."), 1.08f, 0.9f);

            // the table takes the fist
            StartCoroutine(cs.Shot(() => c + new Vector3(1.7f, 2.4f, -2.4f), () => c + new Vector3(1.4f, 2.3f, -2.0f), () => stroud.position + Up(1.3f), () => stroud.position + Up(1.2f), 36f, 33f, 3f, 0.002f));
            yield return Cutscene.Wait(0.4f);
            AudioDirector.Play(SfxKind.Thud, 1f, 0.7f, stroud.position);
            cs.Shake(0.35f);
            yield return cs.Say("Marshal Stroud", "Then why are you still standing here? Out! OUT!", loud * 0.95f, 0.3f);
            StartCoroutine(Walk(m, m.position, c + new Vector3(-0.6f, 0f, -9f), 1.4f));
            yield return Cutscene.Wait(1.2f);
            AudioDirector.Play(SfxKind.DoorOpen, 0.8f, 1.1f, c + new Vector3(0f, 0f, -9f));
            m.gameObject.SetActive(false);

            StartCoroutine(cs.Shot(() => c + new Vector3(1.0f, 2.3f, -0.9f), () => c + new Vector3(0.6f, 2.2f, -0.5f), () => graive.position + Up(1.3f), () => graive.position + Up(1.25f), 40f, 38f, 6f, 0.002f));
            yield return cs.Say("Lord Chancellor Graive", "A hundred men. A commander. An agent years in the placing. That is the price of one afternoon in Ashvale.", cold, 1.0f);
            StartCoroutine(cs.Shot(() => c + new Vector3(-1.0f, 2.3f, -0.9f), () => c + new Vector3(-0.6f, 2.2f, -0.5f), () => mire.position + Up(1.3f), () => mire.position + Up(1.3f), 40f, 38f, 9f, 0.002f));
            yield return cs.Say("Archmagister Mire", N("The Sword. The Shadow. Now the Traveller. All three loose, and {epithet} beside them."), quiet, 0.8f);
            yield return cs.Say("Archmagister Mire", "We don't know where they are. We don't know what they mean to do. I would be ready, my lords. We may be attacked.", quiet, 1.0f);
            yield return cs.Say("Marshal Stroud", "Let them come.", loud, 1.2f);

            // past the lamp: she was there all along, and turns her head a little
            StartCoroutine(cs.Shot(() => c + new Vector3(-1.2f, 2.2f, 0.6f), () => c + new Vector3(0.9f, 1.8f, 3.9f), () => stroud.position + Up(1.4f), () => her.position + Up(1.5f), 40f, 30f, 5f, 0.001f));
            yield return Cutscene.Wait(3.4f);
            yield return TurnTo(her, her.position + new Vector3(-1f, 0f, -0.5f), 1.4f);
            yield return Cutscene.Wait(1.4f);
            yield return cs.Fade(Color.black, 1f, 1.8f);
        }

        protected override void Finish()
        {
            if (cs != null) cs.DarkSet(false);
            if (!CutsceneGallery.Active && GameSession.Current != null) GameSession.Current.Flags.Set(SeenFlag, true);
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }
}
