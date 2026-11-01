using System.Collections;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Throne
{
    /// <summary>
    /// The end of the story (Scenes/Chapter12 Keep/Epilogue.unity; design: the epilogue; build plan §9): the news travels
    /// (compact sets of Vellmark, Saltreach, Emberfall, the Pit and Sunwell, built from each chapter's own kit), the
    /// cemetery (the named graves, Ezra's and Vaelor's apart, Wren), the two of them on a cliff at sunset, the credits,
    /// and every chapter's numbers. Nothing is saved here (the save before the epilogue holds the game); after the credits
    /// that save is marked as finished ("The End"), and the game goes back to the title.
    /// </summary>
    public class EpilogueManager : MonoBehaviour
    {
        public static EpilogueManager Current { get; private set; }

        [Header("The montage's sets")]
        public Transform vellmark, saltreach, emberfall, pit, sunwell, rebels;
        [Header("The cemetery")]
        public Transform cemeteryGate, cemeteryPath, ezraGrave, vaelorGrave, wrenAt, horizon;
        [Header("The cliff")]
        public Transform cliff, cliffView;
        [Header("Lights for each part")]
        public Light sun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void Awake() => Current = this;
        void OnDestroy() { if (Current == this) Current = null; Audio.AudioDirector.MusicOverride = null; Core.GameInput.GameplayBlocked = false; }

        IEnumerator Start()
        {
            yield return null;
            var s = GameSession.Current;
            if (s != null && Player.Hero.Current != null)
            {
                var sp = SpawnPoint.Find(ThroneStory.ArriveEpilogue);
                if (sp != null) GameSession.PlaceHero(sp.transform.position, sp.transform.eulerAngles.y);
            }
            if (s != null) s.Arrived("Aldane", "After");
            if (Cinematics.CutsceneGallery.Testing || s == null || World.TitleScene.Active) yield break;   // (the title's backdrop: a set, nothing more)
            Core.GameInput.GameplayBlocked = true;
            TakeTheLight();
            var hero = Player.Hero.Current;
            if (hero != null) hero.gameObject.SetActive(false);   // the story plays itself out from here
            yield return Scene(next => Cinematics.TheNewsScene.Play(next));
            yield return Scene(next => Cinematics.TheCemeteryScene.Play(next));
            yield return Scene(next => Cinematics.TheCliffScene.Play(next));   // (the credits roll inside it, over the last shot)
            ThroneStory.Mark(ThroneStory.CreditsSeen);
            ThroneStory.Mark(ThroneStory.Done);
            GameEnd.MarkSlotComplete();
            if (hero != null) hero.gameObject.SetActive(true);
            Core.GameInput.GameplayBlocked = false;
            UI.StoryScreen.ShowGameComplete();
        }

        /// <summary>The epilogue's own light: the day/night cycle steps aside (its parts are noon, an afternoon, sunset).</summary>
        public void TakeTheLight()
        {
            foreach (var dn in FindObjectsByType<DayNightLighting>(FindObjectsSortMode.None)) dn.enabled = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        }

        /// <summary>Set the light for a part of the epilogue: the sun's colour, strength and angle, the sky behind.</summary>
        public void Light(Color colour, float intensity, float pitch, float yaw, Color? sky = null)
        {
            TakeTheLight();
            if (sun != null)
            {
                sun.enabled = true;
                sun.color = colour; sun.intensity = intensity;
                sun.transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            }
            Color s = sky ?? Color.Lerp(colour, new Color(0.55f, 0.7f, 0.9f), 0.5f);
            RenderSettings.ambientLight = Color.Lerp(colour, s, 0.5f) * 0.55f;
            RenderSettings.fogColor = s;
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = s; }
        }

        static IEnumerator Scene(System.Action<System.Action> play)
        {
            bool done = false;
            play(() => done = true);
            for (float t = 0f; !done; t += Time.unscaledDeltaTime)
            {
                if (t > 2f && !Cinematics.Cutscene.Active) break;
                yield return null;
            }
        }
    }
}
