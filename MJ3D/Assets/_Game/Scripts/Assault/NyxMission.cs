using System.Collections;
using Ashvale.Core;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.Assault
{
    /// <summary>
    /// Nyx's mission (design §4, stages agreed): 1. along the island's shore to the place under the Harbour Wall where
    /// Vaelor folds her up onto it; 2. along the wall top, past the guards, to the bell tower; 3. the bell guard, quietly —
    /// "The Bell Guard" — then the wave to Ezra. Being seen restarts the stage (<see cref="WatchGuard"/>). Her mission
    /// ends on the wall after the wave.
    /// </summary>
    public class NyxMission : MonoBehaviour
    {
        public MissionRun run;
        public WatchGuard[] guards = new WatchGuard[0];
        public WatchGuard bellGuard;
        public Transform foldUp, waveSpot;

        Vector3[] home;
        Vector3 bellHome;

        void Start()
        {
            home = new Vector3[guards.Length];
            for (int i = 0; i < guards.Length; i++) home[i] = guards[i] != null ? guards[i].transform.position : Vector3.zero;
            if (bellGuard != null) bellHome = bellGuard.transform.position;
            if (run != null) run.StageStarted += OnStage;
            if (bellGuard != null) bellGuard.TakenDown += g => StartCoroutine(BellDone());
        }

        void OnDestroy() { if (run != null) run.StageStarted -= OnStage; }

        void OnStage(int stage)
        {
            for (int i = 0; i < guards.Length; i++) if (guards[i] != null) guards[i].ResetGuard(home[i]);
            if (bellGuard != null) bellGuard.ResetGuard(bellHome);
            if (stage == 1)
            {
                // the crossing: Vaelor's portal opens under her on the shore, and she steps out on the wall
                var hero = Hero.Current;
                if (hero != null) PortalCast.Open(hero.transform.position + Vector3.up * 0.2f, Vector3.up, PortalCast.Fold, 1.4f, 1.2f);
                if (foldUp != null) PortalCast.Open(foldUp.position + Vector3.up * 0.8f, Vector3.up, PortalCast.Fold, 1.4f, 1.2f);
                UIMessageEvent.Show("A violet ring opens under your feet — and you're on the wall top, in the rain. Vaelor, right on time.", new Color(0.82f, 0.72f, 1f));
            }
        }

        IEnumerator BellDone()
        {
            if (run == null || !run.Running || run.StageIndex != 2) yield break;
            yield return Cinematics.AssaultMissionScenes.BellGuard(bellGuard != null ? bellGuard.transform : null);
            UIMessageEvent.Show("You lean out of the bell tower and wave a strip of dark cloth toward the Water Gate. Below, in the reeds, something big starts to move.", new Color(0.7f, 0.8f, 0.85f));
            yield return new WaitForSeconds(2f);
            run.CompleteStage();
        }
    }
}
