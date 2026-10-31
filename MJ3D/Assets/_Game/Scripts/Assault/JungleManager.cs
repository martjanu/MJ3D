using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Chapter XI's jungle (Scenes/Chapter11 Jungle/Jungle.unity; design §2, §3, §13, §15): two regions, one a day, only
    /// the hero's switched on. The chapter opens here: the governors ("My Lady"), then out of the river onto a sandbank at
    /// night; the player walks the four to dry ground and makes camp (it saves). At first light the march: the Three
    /// walk the route, the day's clock runs (<see cref="JungleDay"/>), and the exit is the next camp — dusk, a save. Day
    /// 2 has the ridge over the lake (the maps book), and its exit leads down to the shore (the Shore scene's reed camp).
    /// A death on the march loads the last save: the last camp, the day again.
    /// </summary>
    public class JungleManager : MonoBehaviour
    {
        public static JungleManager Current { get; private set; }

        [SerializeField] AI.EnemyAI enemyPrefab;
        [Tooltip("The Capital on its island, far over the lake (the ridge scene looks at it).")]
        [SerializeField] Transform capital;
        [SerializeField] JungleWalker vaelor, ezra, nyx;

        public JungleRegion ActiveRegion { get; private set; }
        public Vector3 CapitalView => capital != null ? capital.position : transform.position + Vector3.forward * 600f;
        public int Region => GameSession.Current != null ? Mathf.Max(AssaultStory.Lowlands, GameSession.Current.Flags.Number(AssaultStory.RegionKey)) : AssaultStory.Lowlands;
        /// <summary>The camp fire's quiet guitar: at a camp, at night.</summary>
        public static bool AtCampByNight => Current != null && !AssaultStory.Has(AssaultStory.Marching) && GameSession.Current != null && GameSession.Current.Clock.IsNight && Current.CampMade;
        /// <summary>Rain over the jungle (none on the march days; the shore's dusk brings it).</summary>
        public static bool Raining => false;

        /// <summary>The first night's camp was made (the river bank); every later camp is made on arrival.</summary>
        public const string CampMadeFlag = "ch11_camp1_made";
        public bool CampMade => Region > AssaultStory.Lowlands || AssaultStory.Has(CampMadeFlag);

        JungleRegion[] regions;
        bool changing, opening;

        void Awake()
        {
            Current = this;
            regions = GetComponentsInChildren<JungleRegion>(true);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            HeroFever.Active = false;
            GameSession.ClockSpeed = 1f;
            Survival.HeroDesertNeeds.ThirstOnly = false;
            JungleCamp.Unsharpen(Hero.Current);
            SpeechBubble.ClearAll();
        }

        public AI.EnemyAI Spawn(AI.EnemyDefinition def, Vector3 at, float yaw)
        {
            if (enemyPrefab == null || def == null || ActiveRegion == null) return null;
            return Dungeon.EnemyFactory.Spawn(enemyPrefab, def, at, yaw, ActiveRegion.transform, null);
        }

        IEnumerator Start()
        {
            yield return null;   // the hero rig and UI finish their Start
            var s = GameSession.Current;
            var hero = Hero.Current;
            Survival.HeroDesertNeeds.ThirstOnly = true;   // food and water count; no heat or cold in the jungle
            HeroFever.Active = true;
            if (hero != null) { HeroFever.On(hero); Canopy.LinkJumper.Ensure(hero.gameObject); }
            JungleCompass.Ensure();
            Activate(Region);
            CampFire();
            bool loading = s != null && s.ArrivalId == GameSession.ArriveLoad;
            string arrival = s != null ? s.ArrivalId : AssaultStory.ArriveRiver;
            if (loading) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else if (arrival == AssaultStory.ArriveRiver && ActiveRegion != null && ActiveRegion.sandbank != null) GameSession.PlaceHero(ActiveRegion.sandbank.position, ActiveRegion.sandbank.eulerAngles.y);
            else PlaceAtCamp();
            PlaceWalkers();
            if (s == null) yield break;
            if (s.Quests.StateOf(AssaultStory.QuestRiver) == Quests.QuestState.Unavailable) s.StartQuest(AssaultStory.QuestRiver);
            s.Arrived("The Jungle", RegionName(Region));
            if (Cinematics.CutsceneGallery.Testing) yield break;
            if (!AssaultStory.Has(AssaultStory.CouncilSeen) && !loading)
            {
                opening = true;
                Cinematics.MyLadyScene.Play(() => Cinematics.OutOfTheRiverScene.Play(() => { opening = false; AfterOpening(); }));
            }
        }

        void AfterOpening()
        {
            if (ActiveRegion != null && ActiveRegion.sandbank != null) GameSession.PlaceHero(ActiveRegion.sandbank.position, ActiveRegion.sandbank.eulerAngles.y);
            PlaceWalkers();
            UIMessageEvent.Show("Find dry ground away from the river, and make camp.", new Color(0.85f, 0.9f, 0.75f));
        }

        public static string RegionName(int r) => r == AssaultStory.HighForest ? "The High Forest" : "The River Lowlands";

        void Activate(int region)
        {
            ActiveRegion = null;
            foreach (var r in regions)
            {
                bool on = r.index == region;
                if (r.gameObject.activeSelf != on) r.gameObject.SetActive(on);
                if (on) ActiveRegion = r;
            }
        }

        /// <summary>The camp's fire burns once the camp is made (always, on day 2's high ground).</summary>
        void CampFire()
        {
            if (ActiveRegion == null || ActiveRegion.camp == null) return;
            var fire = ActiveRegion.camp.GetComponentInChildren<Canopy.CanopyFire>(true);
            if (fire != null) fire.gameObject.SetActive(CampMade);
        }

        void PlaceAtCamp()
        {
            if (ActiveRegion == null || ActiveRegion.camp == null) return;
            GameSession.PlaceHero(ActiveRegion.camp.position + ActiveRegion.camp.forward * 2.5f, ActiveRegion.campYaw);
        }

        /// <summary>The Three: at their camp spots once the camp is made; before that (the first night) beside the hero.</summary>
        void PlaceWalkers()
        {
            var r = ActiveRegion;
            var hero = Hero.Current;
            JungleWalker[] three = { vaelor, ezra, nyx };
            for (int i = 0; i < three.Length; i++)
            {
                if (three[i] == null) continue;
                three[i].gameObject.SetActive(true);
                Transform spot = r != null && r.campSpots != null && i < r.campSpots.Length ? r.campSpots[i] : null;
                if (!CampMade && hero != null) { three[i].AtCamp(r, null); three[i].Warp(hero.transform.position + Quaternion.Euler(0f, 120f * i, 0f) * Vector3.forward * 2.5f); }
                else three[i].AtCamp(r, spot);
            }
        }

        void Update()
        {
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (s == null || hero == null || !hero.IsAlive || changing || opening || Cinematics.Cutscene.Active || ActiveRegion == null) return;
            var r = ActiveRegion;
            // the first night: walk to dry ground and make camp
            if (!CampMade)
            {
                JungleWalker[] three = { vaelor, ezra, nyx };
                foreach (var w in three) if (w != null) w.Follow(hero.transform);
                if (r.camp != null && Flat(hero.transform.position - r.camp.position) < 9f) StartCoroutine(MakeCamp());
                return;
            }
            bool marching = AssaultStory.Has(AssaultStory.Marching);
            float hour = s.Clock.Hour;
            // first light: they set off (once the day's camp is behind them)
            if (!marching && hour >= MarchDay.Dawn && hour < MarchDay.Dawn + 3f && !DayDone(r.index))
            {
                AssaultStory.Mark(AssaultStory.Marching);
                if (s.Quests.StateOf(AssaultStory.QuestMarch) == Quests.QuestState.Unavailable) s.StartQuest(AssaultStory.QuestMarch);
                if (vaelor != null) SpeechBubble.Say(vaelor.transform, "Vaelor", r.index == AssaultStory.Lowlands ? "First light. We go. Stay close." : "Up. The ridge today, and the shore by dusk.", JungleWalker.Colour(JungleWalker.Who.Vaelor));
                UIMessageEvent.Show(r.index == AssaultStory.Lowlands ? "Day one: through the river lowlands. Reach the next camp before dusk." : "Day two: through the high forest to the shore. Reach it before dusk.", new Color(0.9f, 0.85f, 0.6f));
                return;
            }
            if (!marching) return;
            if (r.ridge != null && !AssaultStory.Has(AssaultStory.RidgeSeen) && Flat(hero.transform.position - r.ridge.position) < JungleRegion.RidgeRadius)
            {
                Cinematics.RidgeScene.Play(() => Give(AssaultStory.MapsBook));
                return;
            }
            if (r.exit != null && Flat(hero.transform.position - r.exit.position) < JungleRegion.ExitRadius) StartCoroutine(ReachCamp(r.index));
        }

        static float Flat(Vector3 d) { d.y = 0f; return d.magnitude; }

        static bool DayDone(int region) => region == AssaultStory.Lowlands ? AssaultStory.Has(AssaultStory.Day1Done) : AssaultStory.Has(Day2Done);
        public const string Day2Done = "ch11_day2_done";

        /// <summary>The first night: the fire lit on dry ground, the Three sit down, the game saves.</summary>
        IEnumerator MakeCamp()
        {
            changing = true;
            AssaultStory.Mark(CampMadeFlag);
            var camp = ActiveRegion.camp.GetComponent<JungleCamp>();
            Audio.AudioDirector.Play(Audio.SfxKind.Fire, 0.8f, 1f, ActiveRegion.camp.position);
            var fire = ActiveRegion.camp.GetComponentInChildren<Canopy.CanopyFire>(true);
            if (fire != null) fire.gameObject.SetActive(true);
            PlaceWalkers();
            UIMessageEvent.Show("Dry ground, a fire from wet wood. Sit with the Three by it, then sleep until first light.", new Color(0.85f, 0.9f, 0.75f));
            yield return null;
            if (GameSession.Current != null) GameSession.Current.SaveCheckpoint();
            changing = false;
        }

        /// <summary>The day's exit reached: the next camp, at dusk; a save there. Day 2's leads down to the shore.</summary>
        IEnumerator ReachCamp(int region)
        {
            changing = true;
            var s = GameSession.Current;
            var hero = Hero.Current;
            if (hero != null) { hero.Movement.Stop(); hero.Movement.AcceptInput = false; }
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(1.2f);
            s.Flags.Set(AssaultStory.Marching, false);
            GameSession.ClockSpeed = 1f;
            if (s.Clock.Hour < MarchDay.Dusk && s.Clock.Hour >= MarchDay.Dawn) s.Clock.AdvanceHours(MarchDay.Dusk - s.Clock.Hour);   // they make camp at dusk
            JungleCamp.Unsharpen(hero);
            if (region == AssaultStory.Lowlands)
            {
                AssaultStory.Mark(AssaultStory.Day1Done);
                s.Flags.SetNumber(AssaultStory.RegionKey, AssaultStory.HighForest);
                Activate(AssaultStory.HighForest);
                CampFire();
                PlaceAtCamp();
                PlaceWalkers();
                yield return null;
                if (hero != null) hero.Movement.AcceptInput = true;
                EventBus.Publish(new FadeRequestEvent { dark = false });
                s.Arrived("The Jungle", RegionName(AssaultStory.HighForest));
                UIMessageEvent.Show("Camp at dusk, on high ground. Eat, rest; at first light, the high forest.", new Color(0.85f, 0.9f, 0.75f));
                s.SaveCheckpoint();
                changing = false;
                yield break;
            }
            AssaultStory.Mark(Day2Done);
            if (!Application.CanStreamedLevelBeLoaded(GameSession.ShoreScene))
            {
                if (hero != null) hero.Movement.AcceptInput = true;
                EventBus.Publish(new FadeRequestEvent { dark = false });
                UIMessageEvent.Show("The shore isn't built yet.", new Color(0.9f, 0.8f, 0.6f));
                changing = false;
                yield break;
            }
            s.Travel(GameSession.ShoreScene, AssaultStory.ArriveReeds);
        }

        /// <summary>One of a story item into the bag, unless he has it already.</summary>
        public static void Give(string id)
        {
            var hero = Hero.Current;
            var inv = hero != null ? hero.GetComponent<HeroInventory>() : null;
            if (inv == null || !Services.TryGet(out Items.GameDatabase db)) return;
            var def = db.FindItem(id);
            if (def == null) return;
            foreach (var it in inv.AllItems()) if (it.Definition == def) return;
            inv.Add(new Items.ItemInstance(def, 1));
            UIMessageEvent.Show("Received: " + def.displayName, new Color(0.9f, 0.85f, 0.6f));
        }
    }
}
