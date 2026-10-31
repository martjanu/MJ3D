using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// The shore of the Crown Mere (Scenes/Chapter11 Jungle/Shore.unity; design §9): the second night, cold in the reeds
    /// (no fire: they'd see it from the walls; the talk; Nyx brews the fever herb for everyone), then day 3 — a short
    /// scouting day: three spyglass spots on the shore, each watching one of the patrols on the walls (watched long
    /// enough, it's drawn on the maps book for the missions); small talk with the Three; wait for dusk at the camp. At
    /// dusk the rain comes ("The Rain"), and they go to the outfall pipe: the Capital scene, the split.
    /// </summary>
    public class ShoreManager : MonoBehaviour
    {
        public static ShoreManager Current { get; private set; }

        [SerializeField] Transform camp, outfall, capital;
        [SerializeField] JungleWalker vaelor, ezra, nyx;
        [SerializeField] Transform[] campSpots = new Transform[3];

        public Vector3 CapitalView => capital != null ? capital.position : transform.position + Vector3.forward * 600f;
        public Vector3 Outfall => outfall != null ? outfall.position : transform.position;
        /// <summary>Day 3 (after the night in the reeds): scouting, small talk, waiting for dusk.</summary>
        public static bool Day3 => AssaultStory.Has(AssaultStory.ReedNightDone);
        public const float DuskHour = 18f;

        bool going;

        void Awake() => Current = this;

        Camera cam;
        float farWas = -1f;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (cam != null && farWas > 0f) cam.farClipPlane = farWas;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            HeroFever.Active = false;
            SpeechBubble.ClearAll();
        }

        IEnumerator Start()
        {
            yield return null;
            var s = GameSession.Current;
            var hero = Hero.Current;
            Survival.HeroDesertNeeds.ThirstOnly = true;
            HeroFever.Active = true;
            cam = Camera.main;
            if (cam != null) { farWas = cam.farClipPlane; cam.farClipPlane = Mathf.Max(farWas, 1600f); }   // the island across the water
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else if (camp != null) GameSession.PlaceHero(camp.position + camp.forward * 2.5f, camp.eulerAngles.y);
            JungleWalker[] three = { vaelor, ezra, nyx };
            for (int i = 0; i < three.Length; i++) if (three[i] != null) three[i].AtCamp(null, i < campSpots.Length ? campSpots[i] : null);
            if (s == null) yield break;
            s.Arrived("The Crown Mere", Day3 ? "The shore, day three" : "The reeds, the last night");
            if (Cinematics.CutsceneGallery.Testing) yield break;
            if (!loading && !Day3)
            {
                // out of the jungle: "Not a Scratch" if nobody died on the way
                if (!AssaultStory.Has(AssaultStory.JungleFell)) AssaultStory.Mark(AssaultStory.JungleUnharmed);
                // the reed camp: no fire; Nyx brews the herb for everyone (the hero starts the missions healthy)
                if (hero != null) HeroFever.On(hero).Cure();
                UIMessageEvent.Show("No fire tonight; they'd see it from the walls. Nyx brews something bitter for all of you on a flame no bigger than a candle, under a cloak.", new Color(0.8f, 0.85f, 0.75f));
                yield return null;
                s.SaveCheckpoint();
            }
        }

        void Update()
        {
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (s == null || hero == null || going || Cinematics.Cutscene.Active) return;
            float hour = s.Clock.Hour;
            // the night in the reeds ends at first light: day 3
            if (!Day3 && hour >= MarchDay.Dawn && hour < 12f)
            {
                AssaultStory.Mark(AssaultStory.ReedNightDone);
                UIMessageEvent.Show("Day three. Watch the walls from the shore: three spyglass spots along the water. Then wait for dusk at the camp.", new Color(0.9f, 0.85f, 0.6f));
                if (vaelor != null) SpeechBubble.Say(vaelor.transform, "Vaelor", "Today we watch. Tonight we go.", JungleWalker.Colour(JungleWalker.Who.Vaelor));
                return;
            }
            // dusk on day 3: the rain, and they go
            if (Day3 && hour >= DuskHour && hour < 23f) StartCoroutine(Go());
        }

        IEnumerator Go()
        {
            going = true;
            AssaultStory.Mark(AssaultStory.Scouted);
            bool done = false;
            Cinematics.TheRainScene.Play(() => done = true);
            while (!done && Cinematics.Cutscene.Active) yield return null;
            var s = GameSession.Current;
            if (s == null) yield break;
            if (s.Quests.StateOf(AssaultStory.QuestNight) == Quests.QuestState.Unavailable) s.StartQuest(AssaultStory.QuestNight);
            if (Application.CanStreamedLevelBeLoaded(GameSession.CapitalScene)) s.Travel(GameSession.CapitalScene, AssaultStory.ArriveSplit);
            else UIMessageEvent.Show("The Capital isn't built yet.", new Color(0.9f, 0.8f, 0.6f));
        }
    }
}
