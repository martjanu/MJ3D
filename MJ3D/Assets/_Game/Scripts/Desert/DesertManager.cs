using System.Collections;
using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// Runs the Sunscar (Chapter II): places the hero (the teleport arrival beside the village, loads, returns),
    /// starts the "Return Home" quest on the first arrival, faster regen inside the village, and autosaves when the
    /// hero walks in. Points of interest are discovered by walking near them (saved as flags "poi_&lt;id&gt;").
    /// </summary>
    public class DesertManager : MonoBehaviour
    {
        public const string ReturnHomeQuest = "q_ch2_return_home";
        /// <summary>The first thing to do in Chapter II: find people (the Sunwell village POI).</summary>
        public const string FindVillageQuest = "q_ch2_find_village";
        [SerializeField, Range(1f, 10f)] float regenMultiplier = 4f;

        public static DesertManager Current { get; private set; }
        readonly List<DesertPoi> pois = new List<DesertPoi>();
        float nextCheck;
        bool wasInVillage = true;
        bool ready;   // Start has placed the hero (until then he may still stand where the last scene left him)

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Hero.Current != null) Hero.Current.RegenMultiplier = 1f;
        }

        public void Register(DesertPoi p) { if (!pois.Contains(p)) pois.Add(p); }
        public IReadOnlyList<DesertPoi> Pois => pois;

        IEnumerator Start()
        {
            yield return null;
            if (World.TitleScene.Active) { VillageTrailOnly(); yield break; }   // scenery behind the title menu: no hero, no saving
            var session = GameSession.Current;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : GameSession.ArriveChapter2;
            // also true when loading the chapter-start autosave (made just before the opening)
            bool firstArrival = session != null && !session.Flags.Has("ch2_arrived");
            if (firstArrival) GameSession.PlaceHero(Sandworm.Ground(SandwormFight.WakeSpot), 170f);   // straight to the dunes, far from Sunwell
            else if (id == GameSession.ArriveCampRespawn)
            {
                GameSession.PlaceHero(session.RespawnPosition, 0f);
                UIMessageEvent.Warn("You wake in your tent, aching. The desert nearly had you...");
            }
            else if (id == GameSession.ArriveVillageRespawn)
            {
                GameSession.PlaceHero(Sandworm.Ground(VillageWakeSpot), 0f);
                UIMessageEvent.Warn("You wake in Sunwell. Someone found you out in the sand and carried you back...");
            }
            else if (id == GameSession.ArriveScrollSunwell)
            {
                GameSession.PlaceHero(Sandworm.Ground(VillageWakeSpot), 0f);
                UIMessageEvent.Show("Light folds around you — and you stand in Sunwell, by the pool.", new Color(0.75f, 0.85f, 1f));
            }
            else if (id == GameSession.ArriveLoad && session != null) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else
            {
                var spawn = SpawnPoint.Find(id) ?? SpawnPoint.Find(GameSession.ArriveChapter2);
                if (spawn != null) GameSession.PlaceHero(spawn.transform.position, spawn.transform.eulerAngles.y);
            }
            if (session != null && session.HasCamp) CampTent.Spawn(session.Camp.Value, 0f);   // the pitched tent is still where you left it
            var climate = DesertClimate.Current;
            VillageTrail.Build(climate != null ? climate.villageCenter : Vector3.zero, climate != null ? climate.villageRadius : 58f);
            if (session != null) session.Arrived("The Sunscar", "Far from home");
            wasInVillage = InVillageNow();   // inside or out right now (a loaded save keeps its own village-exit snapshot)
            nextWormRoll = Time.time + 30f;
            if (session != null && session.Flags.Has(SandwormFight.EscapedFlag) && !session.Flags.Has(SandwormFight.DoneFlag) && !wasInVillage) wormComesBack = true;
            ready = true;
            if (firstArrival) StartCoroutine(FirstArrival(session));
            else if (session != null && session.Flags.Has("ch2_arrived") && !SandwormFight.Resolved(session) && Hero.Current != null && !InSafeZone())
                StartCoroutine(ResumeWorm());   // saved in the middle of the worm fight
        }

        IEnumerator ResumeWorm()
        {
            yield return new WaitForSeconds(1.5f);
            if (Hero.Current != null) SandwormFight.Resume(Hero.Current.transform.position);
        }

        /// <summary>The worm is dead: Chapter II proper begins (the village, the way home).</summary>
        /// <summary>The opening is over: killed, or (escaped) the hero reached Sunwell with the worm still alive.</summary>
        public void AfterSandworm(bool escaped)
        {
            StartCoroutine(AfterSandwormRoutine(escaped));
        }

        /// <summary>Close enough to Sunwell that no worm will follow.</summary>
        bool InSafeZone()
        {
            var hero = Hero.Current; var climate = DesertClimate.Current;
            if (hero == null) return false;
            Vector3 d = hero.transform.position - (climate != null ? climate.villageCenter : Vector3.zero); d.y = 0f;
            return d.magnitude < SandwormFight.VillageSafe;
        }

        /// <summary>Where the hero wakes after dying outside the village: the plaza by the pool.</summary>
        public static readonly Vector3 VillageWakeSpot = new Vector3(-2f, 0f, -6f);

        bool InVillageNow()
        {
            var hero = Hero.Current; var climate = DesertClimate.Current;
            if (hero == null) return false;
            Vector3 c = climate != null ? climate.villageCenter : Vector3.zero;
            Vector3 d = hero.transform.position - c; d.y = 0f;
            return d.magnitude < (climate != null ? climate.villageRadius : 58f);
        }

        IEnumerator AfterSandwormRoutine(bool escaped)
        {
            yield return new WaitForSeconds(3f);
            var session = GameSession.Current;
            if (escaped) { if (session != null) session.StartQuest(ReturnHomeQuest); yield break; }
            UIMessageEvent.Show("Sand, everywhere. The light took you far from Ashvale... There are houses to the north.", new Color(1f, 0.9f, 0.7f));
            if (session != null) session.StartQuest(ReturnHomeQuest);
            // dying on the way to the village (before it was ever reached) also wakes you in Sunwell
            if (session != null && !session.HasVillageExitSnapshot) session.MarkLeftVillage();
        }

        IEnumerator FirstArrival(GameSession session)
        {
            // chapter start: clean log (in case of an old save), the first quest, and an autosave to come back to
            session.Quests.RemoveWhere(q => !q.StartsWith("q_ch2") && !q.StartsWith("q_ch3"));
            session.StartQuest(FindVillageQuest);
            if (session.Flags.Has("poi_village"))   // already knew the way (older save): done at once
            {
                session.Quests.OnKeyEvent(Quests.ObjectiveKind.Flag, "poi_village");
                session.CompleteQuest(FindVillageQuest);
            }
            for (float t = 0f; t < 5f && session.IsTraveling; t += Time.unscaledDeltaTime) yield return null;
            if (session.SaveGame()) UIMessageEvent.Show("Chapter II — game saved", new Color(0.8f, 0.9f, 0.7f));
            session.Flags.Set("ch2_arrived", true);
            session.Statistics.MarkChapter2(session.Clock.Day);
            session.Flags.Set("chapter2_started", true);
            var hero = Hero.Current;
            if (hero != null)
            {
                hero.RestoreAll();
                if (hero.TryGetComponent(out Survival.HeroDesertNeeds dn)) dn.Restore(0f, 0.8f);
            }
            // the hero wakes in the sand — and something big is already coming (cutscene, then the fight)
            yield return null;
            var h = Hero.Current;
            if (h != null) SandwormFight.Opening(h.transform.position, h.transform.eulerAngles.y);
        }

        // ---------------- roaming sandworms ----------------

        bool wormComesBack;
        float nextWormRoll, wormCooldownUntil;

        /// <summary>
        /// Out in the open desert a sandworm can always pick up the hero's scent (and the one you escaped from at the start
        /// comes looking for you once you leave Sunwell). None follows you near the village: it turns back and sinks away.
        /// </summary>
        void Worms(Hero hero, GameSession session)
        {
            if (session == null || hero == null || !hero.IsAlive) return;
            if (VillageSiege.Active || Chapter2Story.FinaleRunning) { if (SandwormFight.Roamer != null) SandwormFight.SendRoamerAway(); return; }
            bool safe = InSafeZone();
            if (SandwormFight.InProgress) { if (safe) SandwormFight.Escape(); return; }
            var roamer = SandwormFight.Roamer;
            if (roamer != null)
            {
                Vector3 d = roamer.transform.position - hero.transform.position; d.y = 0f;
                if (safe) { SandwormFight.SendRoamerAway(); UIMessageEvent.Show("The worm turns back at the edge of Sunwell and sinks into the sand.", new Color(1f, 0.9f, 0.7f)); wormCooldownUntil = Time.time + 120f; }
                else if (d.magnitude > 140f) { SandwormFight.SendRoamerAway(); wormCooldownUntil = Time.time + 120f; }
                return;
            }
            if (!SandwormFight.Resolved(session) || safe || SandwormFight.AnyActive) return;
            if (Time.time < wormCooldownUntil || Time.time < nextWormRoll) return;
            bool atCamp = session.HasCamp && (session.Camp.Value - hero.transform.position).magnitude < 25f;
            if (atCamp || NearPoi(hero.transform.position, 40f)) { nextWormRoll = Time.time + 5f; return; }
            Vector3 v = hero.transform.position - (DesertClimate.Current != null ? DesertClimate.Current.villageCenter : Vector3.zero); v.y = 0f;
            if (v.magnitude < SandwormFight.VillageSafe + 15f) return;   // a little way out first
            float chance = wormComesBack ? 0.55f : 0.08f;
            nextWormRoll = Time.time + (wormComesBack ? 20f : 40f);
            if (Random.value > chance) return;
            wormComesBack = false;
            wormCooldownUntil = Time.time + 240f;
            SandwormFight.SpawnRoamer(hero.transform.position);
        }

        bool NearPoi(Vector3 p, float r)
        {
            foreach (var poi in pois)
            {
                if (poi == null) continue;
                Vector3 d = poi.transform.position - p; d.y = 0f;
                if (d.magnitude < r) return true;
            }
            return false;
        }

        void VillageTrailOnly()
        {
            var c = DesertClimate.Current;
            VillageTrail.Build(c != null ? c.villageCenter : Vector3.zero, c != null ? c.villageRadius : 58f);
        }

        void Update()
        {
            if (World.TitleScene.Active) return;
            var hero = Hero.Current;
            var climate = DesertClimate.Current;
            if (ready && hero != null) Chapter2Story.Tick(hero);   // story beats, the outfit, the siege
            if (!ready || hero == null || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            bool inVillage = climate != null && climate.InVillage;
            hero.RegenMultiplier = inVillage ? regenMultiplier : 1f;
            if (inVillage && !wasInVillage)
            {
                UIMessageEvent.Show("Sunwell village: shade, water and a cool breeze.", new Color(0.85f, 0.95f, 0.75f));
                var s = GameSession.Current;
                if (s != null && s.SaveGame()) UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
            }
            var session = GameSession.Current;
            if (session != null && inVillage != wasInVillage && !Cinematics.Cutscene.Active)
            {
                if (inVillage) session.MarkInVillage();
                else if (SandwormFight.Resolved(session)) session.MarkLeftVillage();   // everything from here on is undone by dying out there
                if (!inVillage && session.Flags.Has(SandwormFight.EscapedFlag) && !session.Flags.Has(SandwormFight.DoneFlag))
                { wormComesBack = true; nextWormRoll = Time.time + 25f; }   // the worm you ran from is still out there
            }
            wasInVillage = inVillage;
            if (!Cinematics.Cutscene.Active) Worms(hero, session);
            if (!Cinematics.Cutscene.Active)   // the camera tour isn't the hero walking there
                foreach (var p in pois) if (p != null) p.CheckDiscovered(hero.transform.position);
        }
    }

}

