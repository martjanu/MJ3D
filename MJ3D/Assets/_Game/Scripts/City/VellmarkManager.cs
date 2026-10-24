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
    /// lamplighter walks them at dusk through his schedule). No story yet: the city is a place to walk and look.
    /// </summary>
    public class VellmarkManager : MonoBehaviour
    {
        public const string ArrivedFlag = "ch5_arrived";
        public static VellmarkManager Current { get; private set; }
        public VellmarkMap.District HeroDistrict { get; private set; } = VellmarkMap.District.None;
        float nextCheck;

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; }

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
            if (id == GameSession.ArriveLoad && session != null) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else
            {
                var spawn = SpawnPoint.Find(id) ?? SpawnPoint.Find(GameSession.ArriveChapter5);
                if (spawn != null) GameSession.PlaceHero(Ground(spawn.transform.position), spawn.transform.eulerAngles.y);
            }
            bool first = session != null && !session.Flags.Has(ArrivedFlag);
            if (session != null) session.Arrived("Vellmark", first ? "The City of Adventurers" : VellmarkMap.DistrictName(DistrictOf(Hero.Current)));
            if (session != null) session.Flags.Set(ArrivedFlag, true);
            HeroDistrict = DistrictOf(Hero.Current);
        }

        static VellmarkMap.District DistrictOf(Hero h) => h != null ? VellmarkMap.DistrictAt(new Vector2(h.transform.position.x, h.transform.position.z)) : VellmarkMap.District.None;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var d = DistrictOf(Hero.Current);
            if (d == HeroDistrict || d == VellmarkMap.District.None) return;
            HeroDistrict = d;
            UIMessageEvent.Show(VellmarkMap.DistrictName(d), new Color(0.9f, 0.85f, 0.7f));
        }
    }
}
