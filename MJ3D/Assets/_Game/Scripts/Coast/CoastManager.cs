using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Coast
{
    /// <summary>
    /// Runs Saltreach (Chapter III): places the hero (the dune on the first arrival, loads, waking in the square),
    /// plays the arrival reveal once, starts the first quest and autosaves. Thirst only (no heat or cold here),
    /// and inside the walled town-hall square it doesn't drain, health comes back faster and walking in saves.
    /// </summary>
    public class CoastManager : MonoBehaviour
    {
        public const string ArrivedFlag = "ch3_arrived";
        public const string SurviveQuest = "q_ch3_saltreach";
        /// <summary>Find a survivor: the lighthouse keeper (met_keeper, set by his dialogue).</summary>
        public const string SurvivorQuest = "q_ch3_survivor";
        /// <summary>The keeper's first job: kill fishmen at dusk and in the dead of night.</summary>
        public const string TideQuest = "q_ch3_tide";
        /// <summary>The keeper's second job: thirty fish. Rain comes after it.</summary>
        public const string FishQuest = "q_ch3_fish";
        [SerializeField, Range(1f, 10f)] float regenMultiplier = 4f;

        public static CoastManager Current { get; private set; }
        public bool HeroInSquare { get; private set; }
        bool ready;
        float nextCheck, lastSquareSave = -999f;

        void Awake()
        {
            Current = this;
            Survival.HeroDesertNeeds.ThirstOnly = true;
        }

        void OnEnable() => EventBus.Subscribe<FoodCookedEvent>(OnCooked);
        void OnDisable() => EventBus.Unsubscribe<FoodCookedEvent>(OnCooked);
        /// <summary>The Saltreach quest's "cook it at your camp fire" (was set by any fire, in any chapter).</summary>
        static void OnCooked(FoodCookedEvent e) => GameSession.Mark("ch3_cooked");

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            Survival.HeroDesertNeeds.Sheltered = false;
            Audio.AudioDirector.SeaProximity = 1f;
            if (Hero.Current != null) Hero.Current.RegenMultiplier = 1f;
        }

        public bool InTownHall(Vector3 p) => SaltreachMap.InTownHall(p);

        static Vector3 Ground(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            float y = t != null ? t.SampleHeight(p) + t.transform.position.y : p.y;
            if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(p.x, y + 1f, p.z), out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) return hit.position;
            return new Vector3(p.x, y, p.z);
        }

        IEnumerator Start()
        {
            yield return null;
            if (TitleScene.Active) yield break;   // scenery behind the title menu
            if (GetComponent<WaterFishing>() == null) gameObject.AddComponent<WaterFishing>();   // click the water with the rod in hand
            if (GetComponent<Chapter3Story>() == null) gameObject.AddComponent<Chapter3Story>();   // the keeper's walks, the full moon, the ship
            if (FindAnyObjectByType<SeaFog>() == null) new GameObject("Sea Fog").AddComponent<SeaFog>();
            var sea = GameObject.Find("Sea");   // scenes built before the sea moved
            if (sea != null && sea.GetComponent<SeaSurface>() == null) sea.AddComponent<SeaSurface>();
            var session = GameSession.Current;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : GameSession.ArriveChapter3;
            bool firstArrival = session != null && !session.Flags.Has(ArrivedFlag) && !Cinematics.CutsceneGallery.Testing;
            if (firstArrival) GameSession.PlaceHero(Ground(SaltreachMap.DuneCrest), 0f);
            else if (id == GameSession.ArriveCoastRespawn)
            {
                GameSession.PlaceHero(Ground(SaltreachMap.WakeSpot), 0f);
                UIMessageEvent.Warn(session != null && session.HasDuskSnapshot ? "You wake by the fountain as the light fails... dusk again, as if the night never happened." : "You wake by the fountain, aching all over...");
            }
            else if (id == GameSession.ArriveLoad && session != null)
            {
                // saves from before the dune was moved (or anywhere past the edge of the world): back on the crest
                if (session.LoadPosition.z < SaltreachMap.DuneCrest.z - 2f) GameSession.PlaceHero(Ground(SaltreachMap.DuneCrest), 0f);
                else GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            }
            else
            {
                var spawn = SpawnPoint.Find(id) ?? SpawnPoint.Find(GameSession.ArriveChapter3);
                if (spawn != null) GameSession.PlaceHero(spawn.transform.position, spawn.transform.eulerAngles.y);
            }
            if (session != null && session.HasCamp) Desert.CampTent.Spawn(session.Camp.Value, 180f);   // the tent in the town hall
            if (session != null) session.Arrived("Saltreach", firstArrival ? "The harbour" : "The silent harbour");
            if (session != null && !string.IsNullOrEmpty(session.RewindReason)) { UIMessageEvent.Warn(session.RewindReason); session.RewindReason = null; }
            HeroInSquare = Hero.Current != null && SaltreachMap.InSquare(Hero.Current.transform.position);
            ready = true;
            if (firstArrival) StartCoroutine(FirstArrival(session));
        }

        IEnumerator FirstArrival(GameSession session)
        {
            for (float t = 0f; t < 5f && session.IsTraveling; t += Time.unscaledDeltaTime) yield return null;
            Cinematics.SaltreachReveal.Play();
            while (Cinematics.Cutscene.Active) yield return null;
            session.Flags.Set(ArrivedFlag, true);
            session.Quests.RemoveWhere(q => !q.StartsWith("q_ch3"));
            session.StartQuest(SurviveQuest);
            session.StartQuest(SurvivorQuest);
            yield return new WaitForSeconds(0.5f);
            if (session.SaveGame()) UIMessageEvent.Show("Chapter III — game saved", new Color(0.7f, 0.82f, 0.9f));
            yield return new WaitForSeconds(2.5f);
            UIMessageEvent.Show("No one. Not a soul... Find water first — there should be a fountain in the square.", new Color(0.75f, 0.85f, 0.95f));
        }

        float lastHour = -1f;

        /// <summary>Dusk begins: remember everything (dying tonight puts it back). Dawn: forget it.</summary>
        void WatchDusk(GameSession s)
        {
            if (s == null || s.Clock == null) return;
            float h = s.Clock.Hour;
            bool dark = CoastTime.IsDark(h);
            if (lastHour >= 0f)
            {
                bool wasDark = CoastTime.IsDark(lastHour);
                if (dark && !wasDark) { s.TakeDuskSnapshot(); }
                if (!dark && wasDark) s.ClearDuskSnapshot();
            }
            else if (dark && !s.HasDuskSnapshot) s.TakeDuskSnapshot();   // loaded at night: from here
            lastHour = h;
        }

        void Update()
        {
            if (ready && !Cinematics.Cutscene.Active && Hero.Current != null && Hero.Current.IsAlive) WatchDusk(GameSession.Current);
            if (!ready || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.25f;
            var hero = Hero.Current;
            // in a cutscene the sea is as loud as it is where the camera is, not where the hero was left standing
            var cam = Camera.main;
            if ((Cinematics.Cutscene.Active || hero == null) && cam != null) Audio.AudioDirector.SeaProximity = SeaNearness(cam.transform.position);
            else if (hero != null) Audio.AudioDirector.SeaProximity = SeaNearness(hero.transform.position) * HeightFade(hero.transform.position.y);
            if (hero == null) return;
            bool now = SaltreachMap.InSquare(hero.transform.position);
            Survival.HeroDesertNeeds.Sheltered = now;
            hero.RegenMultiplier = now ? regenMultiplier : 1f;
            if (now != HeroInSquare)
            {
                HeroInSquare = now;
                if (now && !Cinematics.Cutscene.Active && hero.IsAlive)
                {
                    var s = GameSession.Current;
                    if (Time.time - lastSquareSave > 20f && s != null && s.SaveGame())
                    {
                        lastSquareSave = Time.time;
                        UIMessageEvent.Show("The square. Walls, water, your camp — safe. Game saved.", new Color(0.75f, 0.85f, 0.95f));
                    }
                }
            }
            TrackFinds(hero);
        }

        /// <summary>1 at the water's edge, fading to 0 about thirty metres inland (the quay, the west beach, the breakwater).</summary>
        /// <summary>High above the water the wash fades: full up to 2 m, about a quarter at the top of the lighthouse.</summary>
        static float HeightFade(float y) => Mathf.Lerp(1f, 0.22f, Mathf.InverseLerp(2f, SaltreachMap.LighthouseTop, y));

        static float SeaNearness(Vector3 p)
        {
            float d;
            if (p.x > 124f && p.z > 40f) d = 2f;                          // the breakwater and the lighthouse rock
            else if (p.x < -150f) d = Mathf.Max(0f, 56f - p.z);            // the west beach
            else d = Mathf.Max(0f, SaltreachMap.QuayZ - p.z);              // the quay
            return Mathf.Clamp01(1f - (d - 6f) / 28f);
        }

        float nextFind;
        void TrackFinds(Hero hero)
        {
            if (Time.time < nextFind) return;
            nextFind = Time.time + 1f;
            var inv = hero.GetComponent<HeroInventory>();
            if (inv == null) return;
            foreach (var it in inv.AllItems())
            {
                if (it.Definition.refillable) GameSession.Mark("ch3_waterskin");
                if (it.Definition.fishingRod) GameSession.Mark("ch3_rod");
            }
            var s = GameSession.Current;
            if (s != null && s.Flags.Has(ArrivedFlag) && s.Quests.StateOf(SurvivorQuest) == Quests.QuestState.Unavailable)
                s.StartQuest(SurvivorQuest);   // saves from before the quest existed
            if (s != null && s.Quests.StateOf(SurvivorQuest) == Quests.QuestState.Complete && !Cinematics.Cutscene.Active)
            {
                s.CompleteQuest(SurvivorQuest);
                UIMessageEvent.Show("Tobias Wren, the lighthouse keeper. Someone else is alive in Saltreach.", new Color(0.75f, 0.85f, 0.95f));
            }
            if (s != null && s.Quests.StateOf(SurviveQuest) == Quests.QuestState.Complete && !Cinematics.Cutscene.Active)
            {
                s.CompleteQuest(SurviveQuest);
                UIMessageEvent.Show("Water, fish, fire and a roof. You can last here — for a while. But where did everyone go?", new Color(0.75f, 0.85f, 0.95f));
            }
        }
    }
}
