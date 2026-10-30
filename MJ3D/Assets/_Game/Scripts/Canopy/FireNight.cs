using System.Collections;
using System.Collections.Generic;
using Ashvale.Audio;
using Ashvale.Core;
using Ashvale.Player;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Canopy
{
    /// <summary>
    /// Chapter X's end (the design's §6): the night after the war council. A storm that dies down, then the horn, the
    /// saws and fire climbing the trunks from below ("The Night"); about a minute running through the burning camp to
    /// the Training Tree, where the Three are (fire on the decks hurts, burning boards fall); "The Tree Leans" (the
    /// checkpoint, saved); the fall (<see cref="TreeFall"/>); "The River"; the chapter's card.
    /// A save made at the checkpoint starts again at the fall.
    /// </summary>
    public class FireNight : MonoBehaviour
    {
        public const float StartHour = 23f, FireTick = 0.5f, FireShare = 0.05f, FireRadius = 2.6f;

        public static bool Running { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Running = false;

        /// <summary>The night has come: after the war council, from 23:00 until before dawn.</summary>
        public static bool Due(float hour) => CanopyStory.Has(CanopyStory.CouncilHeld) && CanopyStory.GateChosen && !CanopyStory.Has(CanopyStory.FireNight) && (hour >= StartHour || hour < 4f);

        public static void Begin(bool atFall)
        {
            if (Running || CanopyManager.Current == null) return;
            var f = CanopyManager.Current.gameObject.AddComponent<FireNight>();
            f.atFall = atFall;
        }

        bool atFall;
        readonly List<Vector3> fires = new List<Vector3>();
        readonly List<GameObject> flames = new List<GameObject>();

        IEnumerator Start()
        {
            Running = true;
            var creatures = FindFirstObjectByType<CanopyCreatures>();
            if (creatures != null) creatures.ClearAll();
            if (!atFall)
            {
                CanopyStory.Mark(CanopyStory.FireNight);
                CanopyWeather.ForceStorm = 1f;
                bool done = false;
                Cinematics.FireNightScenes.TheNight(() => done = true);
                while (!done) yield return null;
                CanopyWeather.ForceStorm = 0.25f;   // the storm dies down; the wind fans the flames
                yield return BurningCamp();
                done = false;
                Cinematics.FireNightScenes.TheTreeLeans(() => done = true);
                while (!done) yield return null;
                CanopyStory.Mark(CanopyStory.FallStarted);
                var s = GameSession.Current;
                if (s != null && !Cinematics.CutsceneGallery.Testing) s.SaveCheckpoint();
            }
            CanopyWeather.ForceStorm = 0.25f;
            bool landed = false;
            TreeFall.Begin(() => landed = true);
            while (!landed) yield return null;
            CanopyStory.Mark(CanopyStory.FallDone);
            Running = false;   // (the river is quiet: the fire night's music ends here)
            CanopyWeather.ForceStorm = 0f;
            Cinematics.FireNightScenes.TheRiver(EndChapter);
        }

        void OnDestroy()
        {
            Running = false;
            CanopyWeather.ForceStorm = -1f;
            foreach (var g in flames) if (g != null) Destroy(g);
        }

        /// <summary>From the hammocks across the Command deck to the Training Tree, through fire.</summary>
        IEnumerator BurningCamp()
        {
            var hero = Hero.Current;
            if (hero == null) yield break;
            GameSession.PlaceHero(CanopyMap.Hammock, 180f);
            Vector3 goal = CanopyMap.Training.Point(90f, 4f);
            // fires along the way and on every deck
            var rnd = new System.Random(10);
            foreach (var t in CanopyMap.Camp)
                for (int i = 0; i < 4; i++) Flame(t.Point((float)rnd.NextDouble() * 360f, 2f + (float)rnd.NextDouble() * (t.deck - 3f)));
            UIMessageEvent.Show("Fire! Get to the Training Tree — the others are there. Keep out of the flames.", new Color(1f, 0.6f, 0.3f));
            hero.Damageable.HealthFloor = 1f;
            float nextTick = 0f, nextBoard = Time.time + 4f, start = Time.time;
            AudioDirector.Play(SfxKind.FireRoar, 0.9f, 1f, hero.transform.position);
            while (true)
            {
                if (hero == null) yield break;
                Vector3 p = hero.transform.position;
                if (new Vector2(p.x - goal.x, p.z - goal.z).magnitude < 5f && Mathf.Abs(p.y - goal.y) < 3f) break;
                if (Time.time >= nextTick)
                {
                    nextTick = Time.time + FireTick;
                    foreach (var f in fires)
                        if ((f - p).sqrMagnitude < FireRadius * FireRadius) { hero.Damageable.ApplyDamage(Combat.DamageInfo.Simple(hero.Damageable.Health.Max * FireShare, Combat.DamageType.Fire, null)); break; }
                }
                if (Time.time >= nextBoard) { nextBoard = Time.time + Random.Range(3f, 5f); StartCoroutine(Board(p + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)))); }
                if (hero.Damageable.Health.Current <= 1.5f || Time.time - start > 240f)
                {
                    // overcome by the smoke: up again at the hammocks, the fire as it was
                    UIMessageEvent.Warn("The smoke takes you... You come to by the hammocks. Again — the Training Tree!");
                    hero.RestoreAll();
                    GameSession.PlaceHero(CanopyMap.Hammock, 180f);
                    start = Time.time;
                }
                yield return null;
            }
            hero.Damageable.HealthFloor = 0f;
        }

        void Flame(Vector3 at)
        {
            fires.Add(at);
            flames.Add(CanopyFire.Add(null, at, 1.1f, 1.4f, true, flames.Count % 3 == 0).gameObject);
        }

        /// <summary>A burning board falls: a red ring, then the hit.</summary>
        IEnumerator Board(Vector3 at)
        {
            AI.BossTelegraphs.Circle(at + Vector3.up * 0.05f, 0.8f, TreeFall.DebrisWarn, new Color(1f, 0.15f, 0.05f));
            yield return new WaitForSeconds(TreeFall.DebrisWarn);
            // a burning board from the deck above crashes down where the ring was
            var src = Resources.Load<GameObject>("Canopy/CK_BranchBurnt");
            if (src != null)
            {
                var board = Instantiate(src, at + Vector3.up * 0.2f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                board.transform.localScale = new Vector3(0.35f, 0.4f, 0.2f);
                CanopyFire.Add(board.transform, at + Vector3.up * 0.3f, 0.3f, 0.5f, false, false);
                flames.Add(board);
            }
            AudioDirector.Play(SfxKind.WoodSnap, 0.9f, 0.9f, at);
            var hero = Hero.Current;
            if (hero != null && (hero.transform.position - at).sqrMagnitude < 0.9f * 0.9f + 0.4f)
            {
                hero.Damageable.ApplyDamage(Combat.DamageInfo.Simple(hero.Damageable.Health.Max * 0.22f, Combat.DamageType.Fire, null));
                UIMessageEvent.Warn("A burning board hits you!");
            }
        }

        static void EndChapter()
        {
            var s = GameSession.Current;
            if (s == null) return;
            CanopyStory.Mark(CanopyStory.Done);
            if (s.Quests.StateOf(CanopyStory.QuestEvening) == Quests.QuestState.Active) s.CompleteQuest(CanopyStory.QuestEvening);
            s.SaveAtChapterEnd();
            UI.StoryScreen.ShowChapterTenEnding();
        }
    }
}
