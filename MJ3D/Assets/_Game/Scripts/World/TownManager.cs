using System.Collections;
using Ashvale.Player;
using UnityEngine;

namespace Ashvale.World
{
    /// <summary>
    /// Runs the Ashvale village scene: places the hero at the right spawn point (new game, or back from
    /// the dungeon), and makes HP/mana/stamina regenerate faster while in town.
    /// </summary>
    public class TownManager : MonoBehaviour
    {
        [SerializeField, Range(1f, 10f)] float regenMultiplier = 4f;
        [SerializeField] string defaultSpawn = GameSession.ArriveNewGame;

        public static TownManager Current { get; private set; }

        void Awake() => Current = this;

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Hero.Current != null) Hero.Current.RegenMultiplier = 1f;
        }

        IEnumerator Start()
        {
            yield return null;   // the NavMesh is built in Awake; let the hero rig finish its Start too
            var session = GameSession.Current;
            string id = session != null && !string.IsNullOrEmpty(session.ArrivalId) ? session.ArrivalId : defaultSpawn;
            if (id == GameSession.ArriveLoad && session != null) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else
            {
                var spawn = SpawnPoint.Find(id) ?? SpawnPoint.Find(defaultSpawn);
                if (spawn != null) GameSession.PlaceHero(spawn.transform.position, spawn.transform.eulerAngles.y);
            }
            if (Hero.Current != null) Hero.Current.RegenMultiplier = regenMultiplier;
            if (session != null) Cinematics.Romance.Choose(session.Flags, session.WorldSeed != 0 ? session.WorldSeed : 1);   // older saves get a partner too
            bool incident = id == Cinematics.QueenDeathCutscene.IncidentArrival;
            if (incident) Cinematics.IncidentCutscene.Play();   // opens on white: the teleport light
            if (session != null) session.Arrived("Ashvale", "Village");
            // autosave whenever the hero walks into the village (not right after loading that very save)
            if (session != null && id != GameSession.ArriveLoad && !incident)
            {
                yield return null;
                if (session.SaveGame()) Core.UIMessageEvent.Show("Game saved", new Color(0.8f, 0.9f, 0.7f));
            }
        }
    }
}
