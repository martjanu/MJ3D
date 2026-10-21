using System.Collections;
using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Desert
{
    /// <summary>
    /// Chapter II's story beats, played as short cutscenes once the main quests are handed in (polled from the
    /// desert, so a boss handed in down in the temple or the canyon plays its scene when you're back in the sand):
    /// <list type="bullet">
    /// <item>"The Lay of the Land" handed in → the storm rolls in, and from then on never really stops.</item>
    /// <item>"The Mummy Priest" handed in → a first, small tremor; the villagers don't know what to make of it.</item>
    /// <item>"The Serpent Below" handed in → the storm thickens and a far bigger quake shakes Sunwell.</item>
    /// <item>The crossing outfit gathered (all but the tent) → the Elder fetches her tent… and the worms come out
    /// of the storm (<see cref="VillageSiege"/>), then the finale: escape, three days of sand, the port.</item>
    /// </list>
    /// Only the newest unplayed beat plays (an old save past several of them doesn't get a marathon).
    /// </summary>
    public static class Chapter2Story
    {
        public const string QLand = "q_ch2_land", QPriest = "q_ch2_mummy_priest", QSerpent = "q_ch2_giant_snake";
        public const string BeatStorm = "ch2_beat_storm", BeatQuake1 = "ch2_beat_quake1", BeatQuake2 = "ch2_beat_quake2";
        /// <summary>Everything for the crossing but the tent (the Elder's) — ticks the first Return Home objective.</summary>
        public const string ReadyFlag = "ch2_outfit_but_kit";
        public const string CrossingTold = "ch2_crossing_told", SiegeGo = "ch2_siege_go", SiegeDone = "ch2_siege_done", ChapterDone = "chapter2_done";
        public const float CalmDayChance = 0.12f, Haze = 0.55f;

        public static bool FinaleRunning { get; private set; }
        static float nextCheck, settledAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { FinaleRunning = false; nextCheck = 0f; settledAt = -1f; }

        static GameSession S => GameSession.Current;

        /// <summary>From "The Lay of the Land" to the end of the chapter, the Sunscar is one long storm.</summary>
        public static bool StormSeason
        {
            get
            {
                var s = S;
                return s != null && s.Quests.StateOf(QLand) == QuestState.TurnedIn && !s.Flags.Has(ChapterDone);
            }
        }

        /// <summary>Called by the desert every frame (cheap): outfit flag, waiting story beats, the siege.</summary>
        public static void Tick(Hero hero)
        {
            var s = S;
            if (s == null || hero == null || TitleScene.Active || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 0.5f;
            UpdateReadyFlag(s, hero);
            if (Cinematics.CutsceneGallery.Testing) return;
            bool busy = Cinematics.Cutscene.Active || UI.DialogueWindow.IsOpen || UI.StoryScreen.IsOpen || s.IsTraveling || !hero.IsAlive
                        || VillageSiege.Active || FinaleRunning || SandwormFight.AnyActive || UI.LoadingScreen.IsShowing;
            if (busy) { settledAt = -1f; return; }
            if (settledAt < 0f) { settledAt = Time.unscaledTime; return; }
            if (Time.unscaledTime - settledAt < 1.2f) return;   // let the arrival / the dialogue settle first

            if (s.Flags.Has(SiegeGo) && !s.Flags.Has(SiegeDone)) { VillageSiege.Begin(); return; }

            string beat = null;
            if (s.Quests.StateOf(QSerpent) == QuestState.TurnedIn && !s.Flags.Has(BeatQuake2)) beat = BeatQuake2;
            else if (s.Quests.StateOf(QPriest) == QuestState.TurnedIn && !s.Flags.Has(BeatQuake1)) beat = BeatQuake1;
            else if (s.Quests.StateOf(QLand) == QuestState.TurnedIn && !s.Flags.Has(BeatStorm)) beat = BeatStorm;
            if (beat == null) return;
            if (beat != BeatStorm && AI.EnemyAI.AwakeEnemyNear(hero.transform.position, 16f)) return;   // not in the middle of a fight
            // the newest beat plays; the older ones are history now
            s.Flags.Set(BeatStorm, true);
            if (beat != BeatStorm) s.Flags.Set(BeatQuake1, true);
            if (beat == BeatQuake2) s.Flags.Set(BeatQuake2, true);
            if (beat == BeatStorm) Cinematics.StormRollsIn.Play();
            else Cinematics.Tremor.Play(beat == BeatQuake2);
        }

        static void UpdateReadyFlag(GameSession s, Hero hero)
        {
            if (s.Flags.Has(SiegeDone)) return;
            bool ready = true;
            foreach (var n in TravelKitGate.Checklist(hero)) if (!n.done && !n.kit) { ready = false; break; }
            if (ready == s.Flags.Has(ReadyFlag)) return;
            s.Flags.Set(ReadyFlag, ready);
            if (ready)
            {
                s.Quests.OnKeyEvent(ObjectiveKind.Flag, ReadyFlag);
                if (s.Quests.StateOf(DesertManager.ReturnHomeQuest) == QuestState.Active)
                    Core.UIMessageEvent.Show("Everything for the crossing but a tent. Elder Oshane promised you hers.", new Color(1f, 0.85f, 0.55f));
            }
        }

        // ---------------- the finale ----------------

        /// <summary>The siege is won: the Elder's farewell, the escape, the crossing, the port, the end of the chapter.</summary>
        public static void BeginFinale(Transform elder)
        {
            FinaleRunning = true;
            Cinematics.SunwellFalls.Play(elder);
        }

        /// <summary>Open ground at a spot: the walkable floor near the bottom, never a roof or a wall top.</summary>
        public static Vector3 FlatGround(Vector3 p)
        {
            var t = Terrain.activeTerrain;
            float ty = t != null ? t.SampleHeight(p) + t.transform.position.y : 0f;
            if (UnityEngine.AI.NavMesh.SamplePosition(new Vector3(p.x, ty + 0.3f, p.z), out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas) && hit.position.y < ty + 1.2f)
                return hit.position;
            return new Vector3(p.x, ty, p.z);
        }

        /// <summary>Each finale scene calls this from its end (watched or skipped).</summary>
        public static void FinaleNext(int step)
        {
            if (Cinematics.CutsceneGallery.Testing) { FinaleRunning = false; return; }   // the gallery plays each scene on its own
            var runner = DesertManager.Current;
            if (runner == null) { FinaleRunning = false; return; }
            runner.StartCoroutine(NextSoon(step));
        }

        static IEnumerator NextSoon(int step)
        {
            yield return null;
            yield return null;
            if (step == 1) Cinematics.CrossingMontage.Play();
            else   // after the crossing: the chapter ends; the port itself is Chapter III's first scene (Saltreach)
            {
                var s = S;
                if (s != null)
                {
                    s.Flags.Set(ChapterDone, true); s.Flags.Set(TravelKitGate.DepartureFlag, true); s.Flags.Set(TravelKitGate.OutfitFlag, true);
                    s.Quests.OnKeyEvent(ObjectiveKind.Flag, TravelKitGate.DepartureFlag);
                }
                UI.StoryScreen.ShowChapterTwoEnding();
                FinaleRunning = false;
            }
        }

        /// <summary>A sandworm for show: bursts out of the sand, roars, sinks (can't be hurt).</summary>
        public static Sandworm DecorWorm(Vector3 at)
        {
            var w = SandwormFight.Spawn(at);
            w.Damageable.Invulnerable = true;
            w.name = "Sandworm (scenery)";
            return w;
        }
    }
}
