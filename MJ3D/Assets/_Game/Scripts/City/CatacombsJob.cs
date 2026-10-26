using Ashvale.Player;
using Ashvale.Quests;
using Ashvale.World;

namespace Ashvale.City
{
    /// <summary>
    /// Guild job "Below the Graves" (Lowtown): the gravediggers' gate into the catacombs ("catacombs_gate" in the
    /// graveyard) opens for the job, and stays open once you've been down. The catacombs are an expedition scene (two
    /// floors of ghouls, the Gravewight at the bottom — its fall completes the job; deep inside, the resistance's hidden
    /// shrine, <see cref="ShrineOfThree"/>). Added to the Vellmark manager at runtime.
    /// </summary>
    public class CatacombsJob : UnityEngine.MonoBehaviour
    {
        public const string Quest = "q_ch5_job_below_graves", Cleared = "catacombs_cleared", ShrineSeen = "ch5_shrine_seen";
        public const string Scene = "Catacombs", GateSite = "catacombs_gate", ExitArrival = "catacombs_exit", Arrival = "expedition";

        void OnEnable() => JobSite.Handlers[GateSite] = Gate;
        void OnDisable() => JobSite.Handlers.Remove(GateSite);

        static bool Gate(Hero hero)
        {
            var s = GameSession.Current; if (s == null) return false;
            bool open = s.Quests.StateOf(Quest) == QuestState.Active || s.Flags.Has(Cleared);
            if (!open) return false;   // the idle message: the gravediggers keep it locked
            if (!UnityEngine.Application.CanStreamedLevelBeLoaded(Scene)) { UnityEngine.Debug.LogError("[Catacombs] scene not in the build."); return true; }
            s.Travel(Scene, Arrival);
            return true;
        }
    }
}
