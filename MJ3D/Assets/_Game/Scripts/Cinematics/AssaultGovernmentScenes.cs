using System.Collections;
using Ashvale.Audio;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Cinematics
{
    /// <summary>
    /// Chapter XI's first scene (ashvale-chapter11-design.md §1): the War Council the night after the fire. Stroud reports
    /// the camp destroyed, Graive reads out the dead (Dora, Tomas, Agna, Merrow; the rest alive, nobody knows where; the
    /// four villains not among them), Stroud wants the army in the jungle — and the woman past the lamp steps into its
    /// light for the first time. Calm, cold, few words: "Don't be foolish." The three go quiet. "My lady."
    /// Until her own model is made she wears the silhouette's.
    /// </summary>
    public class MyLadyScene : WildScene
    {
        static System.Action then;

        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<MyLadyScene>("My Lady"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            cs.DarkSet(true);
            cs.SpeakersKeepFacing = true;
            Vector3 c = new Vector3(0f, -400f, 0f);
            KeepWarSet.Build(actors, c);
            yield return null;

            var stroud = Actor("V5_c10_stroud", "Marshal Garran Stroud", c + new Vector3(0f, 0f, 2.9f), Color.white, 1.08f);
            var graive = Actor("V5_c10_graive", "Lord Chancellor Cassius Graive", c + new Vector3(-2.5f, 0f, 1.1f), Color.white);
            var mire = Actor("V5_c10_mire", "Archmagister Lucan Mire", c + new Vector3(2.5f, 0f, 1.1f), Color.white);
            var her = Actor(GovernmentLooks.Ruler, "My Lady", c + new Vector3(3.4f, 0f, 7.6f), Color.white, 1.04f);
            Vector3 table = c + Up(0.9f);
            Face(stroud, table); Face(graive, table); Face(mire, table); Face(her, table);
            float loud = 0.74f, cold = 0.9f, quiet = 1.0f, hers = 0.86f;

            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 6.2f, -9.4f), () => c + new Vector3(0f, 3.6f, -7f), () => c + Up(1.4f), () => c + Up(1.2f), 42f, 38f, 7f, 0.003f));
            yield return cs.Fade(Color.black, 0f, 2.5f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.5f, 2.0f, -2.2f), () => c + new Vector3(1.2f, 1.95f, -1.8f), () => stroud.position + Up(1.5f), () => stroud.position + Up(1.5f), 34f, 32f, 6f, 0.002f));
            yield return cs.Say("Marshal Stroud", "It's done. We found their nest in the jungle, a kilometre up the trees, and we burned it to the river.", loud, 0.8f);
            yield return cs.Say("Marshal Stroud", "Their camp, their boats, their precious plan. Ash.", loud, 1.0f);

            StartCoroutine(cs.Shot(() => c + new Vector3(1.0f, 2.3f, -0.9f), () => c + new Vector3(0.7f, 2.2f, -0.6f), () => graive.position + Up(1.3f), () => graive.position + Up(1.25f), 40f, 38f, 9f, 0.002f));
            yield return cs.Say("Lord Chancellor Graive", "The scouts went down at first light and counted the dead. Four we could name.", cold, 0.7f);
            yield return cs.Say("Lord Chancellor Graive", "Dora Quell, the cook out of Vellmark. Tomas and Agna, the two from Emberfall. And Merrow, the veiled woman from Saltreach.", cold, 0.9f);
            yield return cs.Say("Archmagister Mire", "And the rest?", quiet, 0.5f);
            yield return cs.Say("Lord Chancellor Graive", "Alive, by the tracks. Scattered. Nobody can say where.", cold, 0.7f);
            yield return cs.Say("Lord Chancellor Graive", N("And not one of the four was among the dead. Not the Sword, not the Shadow, not the Traveller. Not {epithet}."), cold, 1.1f);

            StartCoroutine(cs.Shot(() => c + new Vector3(1.7f, 2.4f, -2.4f), () => c + new Vector3(1.4f, 2.3f, -2.0f), () => stroud.position + Up(1.3f), () => stroud.position + Up(1.2f), 36f, 33f, 5f, 0.002f));
            AudioDirector.Play(SfxKind.Thud, 0.9f, 0.75f, stroud.position);
            cs.Shake(0.25f);
            yield return cs.Say("Marshal Stroud", "Then we finish it. Give me the army and I'll comb that jungle tree by tree until I have their heads—", loud * 0.95f, 0.2f);

            // past the lamp: she steps into its light, for the first time
            StartCoroutine(cs.Shot(() => c + new Vector3(-1.6f, 2.1f, 0.2f), () => c + new Vector3(-0.4f, 1.9f, 0.8f), () => her.position + Up(1.5f), () => c + new Vector3(2.2f, 1.55f, 4.2f), 38f, 30f, 4.5f, 0.001f));
            yield return cs.Say("My Lady", "Don't be foolish.", hers, 0.6f);
            var lit = GovernmentLooks.LampOn(actors, c + new Vector3(2.2f, 0f, 4.2f));
            StartCoroutine(GovernmentLooks.Brighten(lit, 3.2f));
            yield return Walk(her, her.position, c + new Vector3(2.2f, 0f, 4.2f), 3.2f);
            Face(her, table);
            yield return Cutscene.Wait(1.2f);   // the three go quiet
            StartCoroutine(cs.Shot(() => c + new Vector3(-0.2f, 1.95f, 0.9f), () => c + new Vector3(0.1f, 1.9f, 1.4f), () => her.position + Up(1.45f), () => her.position + Up(1.45f), 36f, 33f, 12f, 0.001f));
            yield return cs.Say("My Lady", "The jungle will swallow an army, Marshal. Four people, it lets through.", hers, 0.9f);
            yield return cs.Say("My Lady", "They have no camp now, no boats, no friends left to hide them. There is only one place they can go.", hers, 1.0f);
            yield return cs.Say("My Lady", "Here.", hers, 1.2f);
            yield return cs.Say("My Lady", "Keep your men on the walls. Keep the gates shut. And let them come.", hers, 1.2f);

            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 3.2f, -3.6f), () => c + new Vector3(0f, 3.0f, -3.0f), () => c + Up(1.2f), () => c + Up(1.2f), 44f, 42f, 6f, 0.002f));
            yield return Cutscene.Wait(0.8f);
            yield return cs.Say("Lord Chancellor Graive", "Yes, my lady.", cold, 0.6f);
            yield return cs.Say("Marshal Stroud", "...My lady.", loud, 1.4f);
            yield return TurnTo(her, her.position + new Vector3(0f, 0f, 3f), 1.2f);
            StartCoroutine(Walk(her, her.position, c + new Vector3(3.4f, 0f, 7.6f), 3.0f));
            yield return Cutscene.Wait(1.6f);
            yield return cs.Fade(Color.black, 1f, 1.8f);
        }

        protected override void Finish()
        {
            if (cs != null) cs.DarkSet(false);
            if (!CutsceneGallery.Active && GameSession.Current != null) GameSession.Current.Flags.Set(Assault.AssaultStory.CouncilSeen, true);
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>
    /// Chapter XI, when the Iron Gate opens (design §1): the Keep's great bell rings over the city in the rain, a runner
    /// bursts in, the governors argue, and she — calm as before — sends for the three wardens of the Golden Gate.
    /// </summary>
    public class TheBellScene : WildScene
    {
        static System.Action then;

        public static void Play(System.Action next = null) { then = next; Chain = false; Launch<TheBellScene>("The Bell"); }

        protected override IEnumerator Run()
        {
            cs.SetVeil(Color.black, 1f);
            cs.Letterbox(true);
            cs.DarkSet(true);
            cs.SpeakersKeepFacing = true;
            AudioDirector.AmbienceOverride = AmbienceKind.Rain;   // the rain on the high windows
            Vector3 c = new Vector3(0f, -400f, 0f);
            KeepWarSet.Build(actors, c);
            yield return null;

            var stroud = Actor("V5_c10_stroud", "Marshal Garran Stroud", c + new Vector3(0.6f, 0f, 2.9f), Color.white, 1.08f);
            var graive = Actor("V5_c10_graive", "Lord Chancellor Cassius Graive", c + new Vector3(-2.5f, 0f, 1.1f), Color.white);
            var mire = Actor("V5_c10_mire", "Archmagister Lucan Mire", c + new Vector3(2.5f, 0f, 1.1f), Color.white);
            var her = Actor(GovernmentLooks.Ruler, "My Lady", c + new Vector3(2.2f, 0f, 4.2f), Color.white, 1.04f);
            GovernmentLooks.LampOn(actors, her.position).intensity = GovernmentLooks.LampIntensity;   // she stands in the lamp's light already
            Vector3 table = c + Up(0.9f);
            Face(stroud, table); Face(graive, table); Face(mire, table); Face(her, table);
            float loud = 0.74f, cold = 0.9f, quiet = 1.0f, hers = 0.86f;

            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 6.2f, -9.4f), () => c + new Vector3(0f, 4.2f, -8f), () => c + Up(1.4f), () => c + Up(1.3f), 42f, 40f, 6f, 0.003f));
            yield return cs.Fade(Color.black, 0f, 2.0f);
            // the bell: three strokes, the hall's lamp swinging
            for (int i = 0; i < 3; i++)
            {
                AudioDirector.Play(SfxKind.Bell, 1f, 0.42f, c + new Vector3(0f, 12f, 10f));
                if (i == 0) cs.Shake(0.12f);
                yield return Cutscene.Wait(1.3f);
            }
            yield return cs.Say("Archmagister Mire", "That's the Keep's bell.", quiet, 0.4f);

            var runner = Actor(Assault.CapitalLooks.Of(Assault.CapitalLooks.Runner), "Runner", c + new Vector3(-0.6f, 0f, -8f), Color.white);
            AudioDirector.Play(SfxKind.DoorOpen, 1f, 0.85f, runner.position);
            StartCoroutine(cs.Shot(() => c + new Vector3(2.6f, 2.0f, -5.8f), () => c + new Vector3(1.8f, 1.9f, -1.6f), () => runner.position + Up(1.3f), () => c + new Vector3(-0.4f, 1.3f, -3.6f), 42f, 38f, 1.8f, 0.006f));
            yield return Walk(runner, runner.position, c + new Vector3(-0.4f, 0f, -3.6f), 1.2f);
            Face(runner, stroud.position);
            yield return cs.Say("Runner", "My lords! The Iron Gate — it's open! They're inside the second wall!", 1.12f, 0.4f);
            yield return cs.Say("Marshal Stroud", "Open? Who opened it? Where's the garrison?", loud, 0.3f);
            yield return cs.Say("Runner", "Down at the Water Gate, my lord. A man with a greatsword broke it, and the whole garrison ran south to hold him.", 1.12f, 0.6f);
            StartCoroutine(cs.Shot(() => c + new Vector3(-1.0f, 2.3f, -0.9f), () => c + new Vector3(-0.6f, 2.2f, -0.5f), () => mire.position + Up(1.3f), () => mire.position + Up(1.3f), 40f, 38f, 7f, 0.002f));
            yield return cs.Say("Archmagister Mire", "And the ward on the Iron Gate is gone. Undone from the Mage Tower's own roof. That was the Traveller.", quiet, 0.6f);
            yield return cs.Say("Archmagister Mire", "The Towers' ward burns whatever breaks it. The Traveller will not be folding anywhere again.", quiet, 0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.0f, 2.3f, -0.9f), () => c + new Vector3(0.7f, 2.2f, -0.6f), () => graive.position + Up(1.3f), () => graive.position + Up(1.25f), 40f, 38f, 6f, 0.002f));
            yield return cs.Say("Lord Chancellor Graive", "The bell at the Harbour Wall never rang. Someone saw to that, too.", cold, 0.8f);
            StartCoroutine(cs.Shot(() => c + new Vector3(1.7f, 2.4f, -2.4f), () => c + new Vector3(1.4f, 2.3f, -2.0f), () => stroud.position + Up(1.3f), () => stroud.position + Up(1.2f), 36f, 33f, 4f, 0.002f));
            AudioDirector.Play(SfxKind.Thud, 0.9f, 0.7f, stroud.position);
            yield return cs.Say("Marshal Stroud", "Then I'll take the Keep guard down there myself and—", loud * 0.95f, 0.2f);

            StartCoroutine(cs.Shot(() => c + new Vector3(-0.2f, 1.95f, 0.9f), () => c + new Vector3(0.1f, 1.9f, 1.4f), () => her.position + Up(1.45f), () => her.position + Up(1.45f), 36f, 33f, 10f, 0.001f));
            yield return cs.Say("My Lady", "You'll stay where you are, Marshal.", hers, 0.8f);
            yield return cs.Say("My Lady", "Send for the wardens of the Golden Gate. All three.", hers, 0.9f);
            yield return cs.Say("My Lady", "The last wall holds. Whatever comes through the Iron Gate tonight goes no further.", hers, 1.0f);
            Face(runner, her.position);
            yield return cs.Say("Runner", "Yes, my lady!", 1.12f, 0.3f);
            StartCoroutine(Walk(runner, runner.position, c + new Vector3(-0.6f, 0f, -9f), 1.0f));
            yield return Cutscene.Wait(1.0f);
            AudioDirector.Play(SfxKind.DoorOpen, 0.8f, 1.1f, c + new Vector3(0f, 0f, -9f));
            runner.gameObject.SetActive(false);
            AudioDirector.Play(SfxKind.Bell, 0.7f, 0.42f, c + new Vector3(0f, 12f, 10f));
            StartCoroutine(cs.Shot(() => c + new Vector3(0f, 3.4f, -4.2f), () => c + new Vector3(0f, 3.8f, -5.2f), () => c + Up(1.2f), () => c + Up(1.3f), 44f, 46f, 5f, 0.002f));
            yield return Cutscene.Wait(2.6f);
            yield return cs.Fade(Color.black, 1f, 1.6f);
        }

        protected override void Finish()
        {
            AudioDirector.AmbienceOverride = null;
            if (cs != null) cs.DarkSet(false);
            if (!CutsceneGallery.Active && GameSession.Current != null) GameSession.Current.Flags.Set(Assault.AssaultStory.AlarmSeen, true);
            var t = then; then = null;
            if (!CutsceneGallery.Active) t?.Invoke();
        }
    }

    /// <summary>Who wears what in Chapter XI's government scenes (stand-ins until the user approves the new models).</summary>
    public static class GovernmentLooks
    {
        /// <summary>The ruler: her own model once made (Resources/Visuals/V5_c11_ruler), the silhouette's until then.</summary>
        public const float LampIntensity = 2.2f;

        /// <summary>The warm light she stands in when she steps out of the dark (off until <see cref="Brighten"/>).</summary>
        public static Light LampOn(Transform parent, Vector3 foot)
        {
            var l = new GameObject("Lamp On Her").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.position = foot + new Vector3(-0.4f, 2.4f, -0.9f);
            l.type = LightType.Point; l.range = 4.5f; l.intensity = 0f; l.color = new Color(1f, 0.78f, 0.52f); l.shadows = LightShadows.None;
            return l;
        }

        public static IEnumerator Brighten(Light l, float seconds)
        {
            for (float t = 0f; t < seconds && l != null; t += Time.deltaTime) { l.intensity = LampIntensity * Mathf.SmoothStep(0f, 1f, t / seconds); yield return null; }
            if (l != null) l.intensity = LampIntensity;
        }

        public static string Ruler => Resources.Load<GameObject>("Visuals/V5_c11_ruler") != null ? "V5_c11_ruler" : "V5_c10_silhouette";
    }
}
