using System.Collections;
using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Items;
using Ashvale.Player;
using Ashvale.Save;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>One timed stage of a mission: what to do, how long there is, and where it starts.</summary>
    [System.Serializable]
    public class MissionStage
    {
        public string goal;
        public float seconds = 210f;
        public Transform start;
    }

    /// <summary>
    /// One of the four missions of Chapter XI's assault (design §4, §14): played as <see cref="member"/>, in timed
    /// stages. A clock running out, a death, or (Nyx) being seen: that stage starts again, from its start point and as
    /// the body was then. Finished stages stay done. At the end the hero is himself again, the mission's flag is set and
    /// the game saves. The scene's content listens to <see cref="StageStarted"/> to put its stage back (guards, valves,
    /// water) and calls <see cref="CompleteStage"/> and <see cref="FailStage"/>.
    /// </summary>
    public class MissionRun : MonoBehaviour
    {
        public PartyMember member;
        public string doneFlag;
        public List<MissionStage> stages = new List<MissionStage>();

        /// <summary>The mission being played (null between missions).</summary>
        public static MissionRun Current { get; private set; }

        public int StageIndex { get; private set; } = -1;
        public bool Running => Current == this && StageIndex >= 0;
        public StageClock Clock { get; private set; }
        /// <summary>How many times a stage was started again (the achievements count the missions with none).</summary>
        public int Restarts { get; private set; }

        /// <summary>A stage begins (also when it starts again): put its part of the scene back.</summary>
        public event System.Action<int> StageStarted;
        public event System.Action Finished;

        SaveData stageSnap;
        bool restarting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            MissionClock.Hide();
        }

        /// <summary>Start the mission (as the member) at <paramref name="stage"/>.</summary>
        public void Begin(int stage = 0)
        {
            if (stages.Count == 0) { Debug.LogWarning("[MissionRun] " + name + " has no stages."); return; }
            Current = this;
            Restarts = 0;
            if (member != PartyMember.Hero) PartyControl.Become(member);
            else if (PartyControl.Lent) PartyControl.ReturnToHero();
            StartStage(Mathf.Clamp(stage, 0, stages.Count - 1));
        }

        void StartStage(int i)
        {
            StageIndex = i;
            var st = stages[i];
            var hero = Hero.Current;
            if (hero != null && st.start != null)
            {
                if (!hero.IsAlive) hero.Revive(st.start.position);
                else { hero.Movement.Agent.enabled = true; hero.Movement.Warp(st.start.position); }
                hero.transform.rotation = st.start.rotation;
                hero.Movement.AcceptInput = true;
            }
            if (hero != null) stageSnap = GameStateMapper.Capture(hero, null, null, null);   // the body as this stage found it
            if (Clock == null) Clock = new StageClock(st.seconds);
            Clock.Restart(st.seconds);
            var mc = MissionClock.Show(Clock, PartyKit.DisplayName(member), st.goal);
            mc.Expired -= OnExpired;
            mc.Expired += OnExpired;
            StageStarted?.Invoke(i);
        }

        void OnExpired() { if (Running) FailStage("Too slow. The others are counting on you."); }

        /// <summary>The stage's goal is reached: the next stage, or the mission done.</summary>
        public void CompleteStage()
        {
            if (!Running || restarting) return;
            if (member == PartyMember.Hero && Clock.Left < StageClock.WarnSeconds) AssaultStory.Mark(AssaultStory.SewerSlow);
            if (StageIndex + 1 < stages.Count) { StartStage(StageIndex + 1); return; }
            Finish();
        }

        /// <summary>The stage failed (seen, a goal lost): it starts again after a moment's dark.</summary>
        public void FailStage(string why)
        {
            if (!Running || restarting) return;
            StartCoroutine(Restart(why, 1.2f));
        }

        /// <summary>A death during a mission: the stage starts again (GameSession's death handling asks first).</summary>
        public static bool HandleDeath()
        {
            if (Current == null || !Current.Running) return false;
            Current.StartCoroutine(Current.Restart(null, 0.2f));
            return true;
        }

        IEnumerator Restart(string why, float dark)
        {
            restarting = true;
            Clock.Stop();
            if (!string.IsNullOrEmpty(why)) UIMessageEvent.Show(why, new Color(1f, 0.7f, 0.5f));
            EventBus.Publish(new FadeRequestEvent { dark = true });
            yield return new WaitForSeconds(dark);
            Restarts++;
            AssaultStory.Mark(AssaultStory.RestartedKey(member));
            var hero = Hero.Current;
            if (hero != null && stageSnap != null)
            {
                Services.TryGet(out GameDatabase db);
                GameStateMapper.ApplyHero(stageSnap, hero, db);
            }
            restarting = false;
            StartStage(StageIndex);
            EventBus.Publish(new FadeRequestEvent { dark = false });
        }

        /// <summary>The night's achievements, judged as each mission ends (the flags remember slips across loads).</summary>
        void Achieved()
        {
            if (member == PartyMember.Nyx && !AssaultStory.Has(AssaultStory.NyxSeen)) AssaultStory.Mark(AssaultStory.NyxUnseen);
            if (member == PartyMember.Hero && !AssaultStory.Has(AssaultStory.SewerSlow)) AssaultStory.Mark(AssaultStory.SewerSwift);
            bool allDone = AssaultStory.Has(AssaultStory.MissionNyx) && AssaultStory.Has(AssaultStory.MissionEzra) && AssaultStory.Has(AssaultStory.MissionVaelor);
            if (allDone && !AssaultStory.Has(AssaultStory.RestartedKey(PartyMember.Nyx)) && !AssaultStory.Has(AssaultStory.RestartedKey(PartyMember.Ezra))
                && !AssaultStory.Has(AssaultStory.RestartedKey(PartyMember.Vaelor))) AssaultStory.Mark(AssaultStory.ThreeClean);
        }

        void Finish()
        {
            foreach (var w in GetComponentsInChildren<MissionWaves>()) w.Clear();   // nobody of this part of the night left about
            Clock.Stop();
            MissionClock.Hide();
            StageIndex = -1;
            Current = null;
            PartyControl.ReturnToHero();
            if (!string.IsNullOrEmpty(doneFlag)) AssaultStory.Mark(doneFlag);
            Achieved();
            if (GameSession.Current != null) GameSession.Current.SaveGame();
            Finished?.Invoke();
        }
    }
}
