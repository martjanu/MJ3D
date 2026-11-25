using System.Collections;
using Ashvale.Core;
using Ashvale.Npc;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// Chapter IX's Ashvale (the scene AshvaleRuins: Chapter I's town, damaged and empty). Places the hero by his
    /// arrival (the road outside the south gate, back up out of the Hollow, a load), keeps hunger and thirst on, brings
    /// her out (Elin or Lira, whoever the save loved) until the betrayal: on the road inside the gate until they meet,
    /// then about the town on her own day (<see cref="HerErrands"/>, the shops' keys with her). The arrival plays the
    /// first time he walks in through the gate (the user, 2026-11-25: "only when you really come into the town"), the
    /// meeting when he comes near her. Story saves: arriving, and once she's sent him down (the dungeon's mouth).
    /// </summary>
    public class AshvaleRuins : MonoBehaviour
    {
        [SerializeField] NpcDefinition elin, lira;
        [SerializeField] Transform herSpot;
        [Tooltip("At the Hollow's mouth, where the betrayal happens (her spot until 2026-11-25).")]
        [SerializeField] Transform hollowSpot;
        [Tooltip("The south gate's line: walking north past it, he's in the town (the arrival plays the first time).")]
        [SerializeField] Transform gateLine;
        [Header("The betrayal and the assault")]
        [SerializeField] NpcDefinition vaelor;
        [SerializeField] AI.EnemyAI enemyPrefab;
        [SerializeField] AI.EnemyDefinition soldier, archer, mage, commander, herElin, herLira;
        [Tooltip("Where the army's squads come into town.")]
        [SerializeField] Transform[] armyEntries;
        [SerializeField] Transform commanderSpot, gateSpot, gateHeroSpot;
        /// <summary>How near her the meeting starts (m).</summary>
        [SerializeField] float meetRange = 11f;

        public static AshvaleRuins Current { get; private set; }
        public Transform HerSpot => herSpot;
        /// <summary>The Hollow's mouth (the betrayal's place); her spot in a scene built before it had its own.</summary>
        public Transform HollowSpot => hollowSpot != null ? hollowSpot : herSpot;
        /// <summary>She, standing at the Hollow (null once she's gone).</summary>
        public NpcBrain Her { get; private set; }
        bool ready, meeting, arrivalPending;

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Survival.HeroDesertNeeds.ThirstOnly = false;
        }

        IEnumerator Start()
        {
            yield return null;   // the hero rig finishes its Start first
            if (TitleScene.Active) yield break;   // scenery behind the title menu (Chapter IX's backdrop)
            var s = GameSession.Current;
            string id = s != null && !string.IsNullOrEmpty(s.ArrivalId) ? s.ArrivalId : HomecomingStory.ArriveFromRoad;
            if (id == GameSession.ArriveLoad && s != null) GameSession.PlaceHero(s.LoadPosition, s.LoadYaw);
            else
            {
                var sp = SpawnPoint.Find(id) ?? SpawnPoint.Find(HomecomingStory.ArriveFromRoad);
                if (sp != null) GameSession.PlaceHero(sp.transform.position, sp.transform.eulerAngles.y);
            }
            Survival.HeroDesertNeeds.ThirstOnly = true;   // food and water count; no heat or cold down here
            if (s == null) yield break;
            Cinematics.Romance.Choose(s.Flags, s.WorldSeed != 0 ? s.WorldSeed : 1);
            if (s.Quests.StateOf(HomecomingStory.QuestHome) == Quests.QuestState.Unavailable) s.StartQuest(HomecomingStory.QuestHome);
            if (!HomecomingStory.Has(HomecomingStory.TalkedToVaelor)) SpawnHer();
            else if (!HomecomingStory.Has(HomecomingStory.Invited)) VaelorCompanion.Join(vaelor, transform);   // up out of the Hollow with him
            s.Arrived("Ashvale", "Empty, and half in ruins");
            if (id != GameSession.ArriveLoad)
            {
                yield return null;
                if (s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
            }
            // the arrival waits at the gate (a save made outside it still has it to come)
            arrivalPending = !HomecomingStory.Has(HomecomingStory.ReachedAshvale) && !Cinematics.CutsceneGallery.Testing;
            if (arrivalPending && InTown(Hero.Current)) Arrive();
            ready = true;
            if (Cinematics.CutsceneGallery.Testing || !HomecomingStory.Has(HomecomingStory.TalkedToVaelor)) yield break;
            // up from the Hollow with Vaelor: the betrayal, the assault, her, the invitation (each resumes where it was)
            if (!HomecomingStory.Has(HomecomingStory.Betrayed)) Cinematics.BetrayalScene.Play();
            else if (!HomecomingStory.Has(HomecomingStory.BrokeOut)) StartAssault();
            else if (!HomecomingStory.Has(HomecomingStory.HerDead)) StartHerFight();
            else if (!HomecomingStory.Has(HomecomingStory.Invited)) Cinematics.InvitationScene.Play();
        }

        void SpawnHer()
        {
            var def = Cinematics.Romance.IsLira ? lira : elin;
            if (def == null || herSpot == null) return;
            Her = NpcSpawner.Spawn(def, transform, herSpot.position, false);
            if (Her == null) return;
            Her.transform.rotation = herSpot.rotation;
            Her.gameObject.AddComponent<HerErrands>().Begin(herSpot);
        }

        /// <summary>North of the gate's line: inside the walls.</summary>
        bool InTown(Hero h) => h != null && (gateLine == null || gateLine.InverseTransformPoint(h.transform.position).z > 0f);

        void Arrive()
        {
            arrivalPending = false;
            HomecomingStory.Mark(HomecomingStory.ReachedAshvale);
            Cinematics.AshvaleArrivalScene.Play();
        }

        void Update()
        {
            if (!ready || Cinematics.Cutscene.Active || Cinematics.CutsceneGallery.Testing) return;
            if (arrivalPending)
            {
                var hero = Hero.Current;
                if (hero != null && hero.IsAlive && InTown(hero)) Arrive();
                return;   // (nobody to meet before he's through the gate)
            }
            if (meeting || Her == null) return;
            if (HomecomingStory.Has(HomecomingStory.MetHer)) return;
            var h = Hero.Current;
            if (h == null || !h.IsAlive) return;
            if ((h.transform.position - herSpot.position).sqrMagnitude > meetRange * meetRange) return;
            meeting = true;
            Cinematics.MeetHerScene.Play();
        }

        /// <summary>The betrayal's end: the army comes in (Vaelor at his side).</summary>
        public void StartAssault()
        {
            VaelorCompanion.Join(vaelor, transform);
            var go = new GameObject("The Assault");
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AshvaleAssault>();
            var pts = new Vector3[armyEntries != null ? armyEntries.Length : 0];
            for (int i = 0; i < pts.Length; i++) pts[i] = armyEntries[i].position;
            var sp = SpawnPoint.Find(GameSession.ArriveFromDungeon);
            Vector3 restart = sp != null ? sp.transform.position : herSpot.position;
            a.Configure(enemyPrefab, soldier, archer, mage, commander, pts, commanderSpot.position, restart, () => { Destroy(go, 1f); StartHerFight(); });
            a.Begin();
        }

        /// <summary>The army broken: she stands in the way at the south gate.</summary>
        public void StartHerFight()
        {
            VaelorCompanion.Join(vaelor, transform);
            var go = new GameObject("Her Fight");
            go.transform.SetParent(transform, false);
            var f = go.AddComponent<HerFight>();
            f.Configure(enemyPrefab, herElin, herLira, gateSpot.position, gateHeroSpot.position);
            var h = Hero.Current;
            if (h != null && (h.transform.position - gateHeroSpot.position).sqrMagnitude > 64f) GameSession.PlaceHero(gateHeroSpot.position, 180f);
            f.Open();
        }

        /// <summary>The invitation's end: out of Ashvale into the flight — the Ashwood's edge, five stars, three days.</summary>
        public static void BeginFlight()
        {
            var s = GameSession.Current;
            if (s == null) return;
            HomecomingStory.Mark(HomecomingStory.Invited);
            if (s.Quests.StateOf(HomecomingStory.QuestEscape) == Quests.QuestState.Unavailable) s.StartQuest(HomecomingStory.QuestEscape);
            if (!Application.CanStreamedLevelBeLoaded(GameSession.WestlandsScene)) { UIMessageEvent.Show("The way on isn't built yet.", new Color(0.9f, 0.8f, 0.6f)); return; }
            s.Travel(GameSession.WestlandsScene, HomecomingStory.ArriveFlight);
        }

        /// <summary>The meeting's end: she's asked him to go down (her quest), and the game saves at the Hollow's mouth.</summary>
        public static void SentDown()
        {
            var s = GameSession.Current;
            if (s == null) return;
            HomecomingStory.Mark(HomecomingStory.MetHer);
            if (s.Quests.StateOf(HomecomingStory.QuestBelow) == Quests.QuestState.Unavailable) s.StartQuest(HomecomingStory.QuestBelow);
            HomecomingStory.Mark(HomecomingStory.DownTheHollow);
            if (!Cinematics.CutsceneGallery.Testing && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
        }
    }
}
