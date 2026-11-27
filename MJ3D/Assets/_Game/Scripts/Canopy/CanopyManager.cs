using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's scene (the camp in the canopy): where the hero arrives, the story saves, the light falling off as he
    /// goes down into the low branches, the camera seeing a kilometre down. The phases, errands and the fire night
    /// hang off this (see <see cref="CanopyStory"/>).
    /// </summary>
    public class CanopyManager : MonoBehaviour
    {
        public static CanopyManager Current { get; private set; }

        [Tooltip("How far the camera sees (the jungle floor is a kilometre down).")]
        [SerializeField] float viewDistance = 2600f;
        [SerializeField] AI.EnemyAI enemyPrefab;
        [Tooltip("The Three as sparring partners (Ezra, Nyx, Vaelor).")]
        [SerializeField] AI.EnemyDefinition sparEzra, sparNyx, sparVaelor;

        public AI.EnemyAI EnemyPrefab => enemyPrefab;
        public AI.EnemyDefinition SparDef(string npc) => npc == CanopyStory.Ezra ? sparEzra : npc == CanopyStory.Nyx ? sparNyx : npc == CanopyStory.Vaelor ? sparVaelor : null;
        Transform staging;
        float nextErrands;

        /// <summary>A fighter of the canopy (a spar partner, a creature of the branches), under this scene.</summary>
        public AI.EnemyAI Spawn(AI.EnemyDefinition def, Vector3 at, float yaw)
        {
            if (enemyPrefab == null || def == null) return null;
            if (staging == null) { var st = new GameObject("Staging"); st.SetActive(false); st.transform.SetParent(transform, false); staging = st.transform; }
            return Dungeon.EnemyFactory.Spawn(enemyPrefab, def, at, yaw, transform, staging);
        }

        float oldFar = -1f;
        Camera cam;

        void Awake() { Current = this; CanopyErrands.Register(); }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            CanopyErrands.Unregister();
            DayNightLighting.Underground = 0f;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            if (cam != null && oldFar > 0f) cam.farClipPlane = oldFar;
        }

        IEnumerator Start()
        {
            yield return null;   // the hero rig and UI finish their Start
            var s = GameSession.Current;
            Survival.HeroDesertNeeds.ThirstOnly = true;   // food and water count (rain barrels in the camp); no heat or cold up here
            cam = Camera.main;
            if (cam != null) { oldFar = cam.farClipPlane; cam.farClipPlane = viewDistance; }
            var hero = Hero.Current;
            if (hero != null) LinkJumper.Ensure(hero.gameObject);
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else GameSession.PlaceHero(CanopyMap.ArrivalSpot, 270f);
            if (s == null) yield break;
            if (s.Quests.StateOf(CanopyStory.QuestCamp) == Quests.QuestState.Unavailable) s.StartQuest(CanopyStory.QuestCamp);
            s.Arrived("The Camp in the Canopy", CanopyStory.Has(CanopyStory.Arrived) ? "The rebels' camp" : "A kilometre up");
            if (Cinematics.CutsceneGallery.Testing) yield break;
            // a save made at the chapter's end: its card again; one made at the fall's checkpoint: the fall again
            if (CanopyStory.Has(CanopyStory.Done)) { UI.StoryScreen.ShowChapterTenEnding(); yield break; }
            if (CanopyStory.Has(CanopyStory.FallStarted)) { FireNight.Begin(true); yield break; }
            if (!loading) { yield return null; s.SaveCheckpoint(); }
            if (!CanopyStory.Has(CanopyStory.Arrived)) StartCoroutine(Opening());
        }

        /// <summary>The chapter's first steps: the War Council (for a game that ended IX before it existed), then the
        /// arrival out of Vaelor's teleport.</summary>
        IEnumerator Opening()
        {
            if (!CanopyStory.Has(Cinematics.WarCouncilScene.SeenFlag))
            {
                bool done = false;
                Cinematics.WarCouncilScene.Play(() => done = true);
                while (!done && Cinematics.Cutscene.Active) yield return null;
                yield return null;
            }
            Cinematics.CanopyScenes.Arrival();
        }

        void Update()
        {
            if (Time.time >= nextErrands)
            {
                nextErrands = Time.time + 0.4f;
                CanopyErrands.Tick();
                var gs = GameSession.Current; var h0 = Hero.Current;
                if (gs != null && !FireNight.Running && !Cinematics.Cutscene.Active && !Cinematics.CutsceneGallery.Testing && FireNight.Due(gs.Clock.Hour)
                    && !(h0 != null && h0.TryGetComponent(out Survival.HeroRest rest) && rest.IsBusy)) FireNight.Begin(false);
            }
            var h = Hero.Current;
            if (h == null) return;
            // the deeper into the branches, the less daylight gets down through the leaves
            float shade = TreeFall.Running ? 0f : DarkRoom.HeroInside ? 1f : CanopyMap.Shade(h.transform.position.y);   // (the fall is lit by the fire)
            DayNightLighting.Underground = Mathf.MoveTowards(DayNightLighting.Underground, shade, Time.deltaTime * 0.6f);
        }
    }
}
