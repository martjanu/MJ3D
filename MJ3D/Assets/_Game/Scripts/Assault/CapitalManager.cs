using System.Collections;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The Capital on the night of the assault (Scenes/Chapter11 Jungle/Capital.unity; design §4–§8): dusk into night, in
    /// the rain. Arriving at the split, the night's four missions play (<see cref="AssaultNightRunner"/>); a game loaded
    /// half way picks up at the first one not done. All four done: "Through the Iron Gate", Vaelor's death ("The
    /// Traveller's Last Fold"), the governors' bell, the three wardens and their fight (<see cref="WardensFight"/>); won: "The Golden Gate", the chapter's end and its card.
    /// </summary>
    public class CapitalManager : MonoBehaviour
    {
        public static CapitalManager Current { get; private set; }

        [SerializeField] AssaultNightRunner night;
        [SerializeField] WardensFight wardens;
        [SerializeField] AssaultWeather weather;
        [SerializeField] Transform outfall, wardensStart;

        public Vector3 OutfallAt => outfall != null ? outfall.position : CapitalLayout.Polar(CapitalLayout.HarbourR + 22f, 196f);

        Camera cam;
        float farWas = -1f;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (cam != null && farWas > 0f) cam.farClipPlane = farWas;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            Survival.SurvivalNeeds.Paused = false;
        }

        IEnumerator Start()
        {
            yield return null;
            var s = GameSession.Current;
            cam = Camera.main;
            if (cam != null) { farWas = cam.farClipPlane; cam.farClipPlane = Mathf.Max(farWas, 600f); }
            Survival.SurvivalNeeds.Paused = true;   // hunger and thirst stop at the split and start again after the wardens (agreed)
            if (weather != null) weather.target = AssaultStory.Has(AssaultStory.WardensWon) ? 1f : 0.85f;
            // dusk at the split; night by the wardens (the clock holds while the missions rewind)
            if (s != null && s.Clock.Hour < 18.3f && s.Clock.Hour > 6f) s.Clock.AdvanceHours(18.3f - s.Clock.Hour);
            if (s != null) s.Arrived("The Capital", "The night of the assault");
            if (Cinematics.CutsceneGallery.Testing) yield break;
            if (AssaultStory.Has(AssaultStory.Done)) { UI.StoryScreen.ShowChapterElevenEnding(); yield break; }
            if (night != null) night.AllDone += AfterMissions;
            if (AssaultNight.Next() == null) { AfterMissions(); yield break; }
            if (!AssaultStory.Has(AssaultStory.Split)) { AssaultStory.Mark(AssaultStory.Split); if (s != null) { yield return null; s.SaveCheckpoint(); } }
            if (night != null) night.Play();
        }

        void AfterMissions()
        {
            if (AssaultStory.Has(AssaultStory.WardensWon)) { GoldenGate(); return; }
            System.Action fight = () =>
            {
                if (wardensStart != null) GameSession.PlaceHero(wardensStart.position, wardensStart.eulerAngles.y);
                var gs = GameSession.Current;
                if (gs != null) gs.Clock.AdvanceHours((20.5f - gs.Clock.Hour + 24f) % 24f);   // by the wardens it is night
                if (weather != null) weather.target = 1f;   // by now it pours
                if (wardens != null) { wardens.Won += GoldenGate; wardens.Begin(); }
            };
            // a save made before the wardens skips the gate and the bell; one from before Vaelor's death (2026-10-31) sees it first
            if (AssaultStory.Has(AssaultStory.AlarmSeen))
            {
                if (AssaultStory.Has(AssaultStory.VaelorFell)) Cinematics.TheWardensScene.Play(fight);
                else Cinematics.TravellersLastFoldScene.Play(() => Cinematics.TheWardensScene.Play(fight));
                return;
            }
            Cinematics.ThroughTheIronGateScene.Play(() => Cinematics.TravellersLastFoldScene.Play(() => Cinematics.TheBellScene.Play(() => Cinematics.TheWardensScene.Play(fight))));
        }

        void GoldenGate()
        {
            Cinematics.TheGoldenGateScene.Play(() =>
            {
                var s = GameSession.Current;
                Survival.SurvivalNeeds.Paused = false;
                if (s != null) s.SaveAtChapterEnd();
                UI.StoryScreen.ShowChapterElevenEnding();
            });
        }
    }
}
