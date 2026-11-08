using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Runs Vellmark (Chapter V): places the hero (the arrival pier, loads, spawn points), names the district on the
    /// HUD as he walks from one to the next, and keeps the city's day going (lamps are DayNightLighting's; the
    /// lamplighter walks them at dusk through his schedule). Act 1's quests and actions: <see cref="VellmarkStory"/>.
    /// </summary>
    public class VellmarkManager : MonoBehaviour
    {
        public const string ArrivedFlag = "ch5_arrived";
        public static VellmarkManager Current { get; private set; }
        public VellmarkMap.District HeroDistrict { get; private set; } = VellmarkMap.District.None;
        /// <summary>The district whose music plays: follows <see cref="HeroDistrict"/> once you've been there 3 s, so
        /// walking along a border doesn't flip the music back and forth.</summary>
        public VellmarkMap.District MusicDistrict { get; private set; } = VellmarkMap.District.OldTown;
        float enteredAt;
        float nextCheck;
        /// <summary>Chapter V duels: the enemy body to spawn and the duellists' definitions (wired by the builder).</summary>
        public AI.EnemyAI enemyPrefab;
        public AI.EnemyDefinition[] duelists;
        /// <summary>Act 2: the guild jobs' enemies (smugglers, gargoyles, river eels; wired by the builder).</summary>
        public AI.EnemyDefinition[] jobEnemies;

        public AI.EnemyDefinition JobEnemy(string id)
        {
            if (jobEnemies != null) foreach (var d in jobEnemies) if (d != null && d.id == id) return d;
            return null;
        }

        void Awake()
        {
            Current = this; OcclusionFader.OnlyMarked = true; VellmarkStory.Register();
            Economy.CityTax.Active = true;   // every price in the city carries its tax (2026-10-31)
            TownTalk.Register();
            Dialogue.DialogueActions.Register(RulersDay.NextFightAction, RulersDay.NextFight);
            FestivalGames.Register();
            MarketHours.Register();
            BuildingVisits.Register();   // folk bound for an inn, the Cathedral... go in at the door   // the stallholders keep their stalls (all of them in the festival)
            OpeningHours.Register();     // City Hall, the Smithy... shut outside their hours (the inns never)
            BonesGame.Register();        // the dice den's rumour and the boss's table
            // Act 2's guild jobs (runtime parts: they watch the clock and the hero, nothing saved on them)
            gameObject.AddComponent<FogRunnersJob>(); gameObject.AddComponent<BellTowerJob>(); gameObject.AddComponent<RiverJob>(); gameObject.AddComponent<CatacombsJob>();
            gameObject.AddComponent<LedgerJob>(); gameObject.AddComponent<MissingJob>(); gameObject.AddComponent<GreyWagonsJob>(); gameObject.AddComponent<UnbeatenJob>();
            gameObject.AddComponent<HarbourGate>();   // no way off the arrival pier till the harbour fee is settled
            gameObject.AddComponent<UI.QuestCompass>();   // the arrows to the quests you track (J)
        }   // buildings stay solid in the city (turn the camera with Z / X); trees still ghost
        void OnDestroy() { if (Current == this) { Current = null; OcclusionFader.OnlyMarked = false; VellmarkStory.Unregister(); Economy.CityTax.Active = false; TownTalk.Unregister(); Dialogue.DialogueActions.Unregister(RulersDay.NextFightAction); FestivalGames.Unregister(); MarketHours.Unregister(); BuildingVisits.Unregister(); OpeningHours.Unregister(); BonesGame.Unregister(); } }

        static Vector3 Ground(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            float y = t != null ? t.SampleHeight(p) + t.transform.position.y : p.y;
            if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(p.x, y + 1f, p.z), out var hit, 6f, UnityEngine.AI.NavMesh.AllAreas)) return hit.position;
            return new Vector3(p.x, y, p.z);
        }

        IEnumerator Start()
        {
            yield return null;
            if (TitleScene.Active) yield break;
            var session = GameSession.Current;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : GameSession.ArriveChapter5;
            if (id == GameSession.ArriveLoad && session != null)
            {
                // a save from before the wide streets (2026-11-01) may have stood where a house stands now: the nearest street
                var at = session.LoadPosition;
                if (!UnityEngine.AI.NavMesh.SamplePosition(at, out _, 3f, UnityEngine.AI.NavMesh.AllAreas))
                {
                    if (UnityEngine.AI.NavMesh.SamplePosition(at, out var near, 25f, UnityEngine.AI.NavMesh.AllAreas)) at = near.position;
                    else { var sp = SpawnPoint.Find(GameSession.ArriveChapter5); if (sp != null) at = Ground(sp.transform.position); }
                }
                GameSession.PlaceHero(at, session.LoadYaw);
            }
            else
            {
                var spawn = SpawnPoint.Find(id) ?? SpawnPoint.Find(GameSession.ArriveChapter5);
                if (spawn != null) GameSession.PlaceHero(Ground(spawn.transform.position), spawn.transform.eulerAngles.y);
            }
            placed = true;   // the city's clock-driven story may run now (it must not start the chase before the hero stands here)
            // rowed in from the galleon: the chapter's last scene plays here, in the real city
            if (id == Cinematics.HarbourCutscene.Arrival) { if (session != null) session.Arrived(null, null); yield return null; Cinematics.HarbourCutscene.Play(); yield break; }
            bool first = session != null && !session.Flags.Has(ArrivedFlag);
            if (session != null) session.Arrived("Vellmark", first ? "The City of Adventurers" : VellmarkMap.DistrictName(DistrictOf(Hero.Current)));
            if (session != null) session.Flags.Set(ArrivedFlag, true);
            // straight off the boat from the galleon: the three of you part on the pier first (2026-10-31). A game that
            // was already in the city before this scene existed sees it once on its next load (the user, 2026-10-31).
            if (Cinematics.PartingCutscene.Wanted(session))
            {
                yield return new WaitForSeconds(0.4f);
                Cinematics.PartingCutscene.Play();
                yield return null;
                while (Cinematics.Cutscene.Active) yield return null;
            }
            VellmarkStory.OnArrived();
            HeroDistrict = DistrictOf(Hero.Current);
            if (HeroDistrict != VellmarkMap.District.None) MusicDistrict = HeroDistrict;   // arriving: the music of where you stand, no wait
            // the chapter's first step ashore: a save here, so a load starts Chapter V at the pier (not on the galleon)
            if (first && session.Flags.Has("chapter5_started"))
            {
                yield return new WaitForSeconds(0.5f);
                if (session.SaveGame()) UIMessageEvent.Show("Chapter V — game saved", new Color(0.7f, 0.82f, 0.9f));
            }
        }

        static VellmarkMap.District DistrictOf(Hero h) => h != null ? VellmarkMap.DistrictAt(new Vector2(h.transform.position.x, h.transform.position.z)) : VellmarkMap.District.None;

        /// <summary>The hero has been put where he arrives (or where the save had him). Until then the ticks wait: on a
        /// load, RulersDay.Tick ran a frame before this and began the chase, then the load moved the hero away (2026-11-05).</summary>
        bool placed;

        void Update()
        {
            if (!placed || Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            GuildJobs.Tick();
            RulersDay.Tick();
            if (HeroDistrict != VellmarkMap.District.None && HeroDistrict != MusicDistrict && Time.time - enteredAt >= 3f) MusicDistrict = HeroDistrict;
            var d = DistrictOf(Hero.Current);
            if (d == HeroDistrict || d == VellmarkMap.District.None) return;
            HeroDistrict = d; enteredAt = Time.time;
            UIMessageEvent.Show(VellmarkMap.DistrictName(d), new Color(0.9f, 0.85f, 0.7f));
        }
    }
}
