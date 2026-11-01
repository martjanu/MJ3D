using Ashvale.Core;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Inside Vellmark's big buildings (the user, 2026-11-01): one scene holding a room for each of the eleven (the three
    /// inns, the Sovereign Hotel, Rook's Rest, the Cathedral, City Hall, the Magistracy, the warehouses, the smithy and the
    /// Guild's hall), built by VellmarkInteriorsBuilder. A building's door in the city takes you to its room
    /// (<see cref="InArrival"/>), the room's door back out in front of it (<see cref="OutArrival"/>). Places the hero,
    /// names the room on arrival and tells the music which district's air to keep.
    /// </summary>
    public class VellmarkInteriors : MonoBehaviour
    {
        public const string Scene = "VellmarkInteriors";
        public static string InArrival(string landmark) => "in_" + landmark;
        public static string OutArrival(string landmark) => "out_" + landmark;

        [System.Serializable]
        public struct Room { public string id, title; public Vector3 centre; public Vector2 size; public VellmarkMap.District district; }
        public Room[] rooms;

        public static VellmarkInteriors Current { get; private set; }
        /// <summary>The room the hero stands in (by position), or -1.</summary>
        public int RoomIndex { get; private set; } = -1;
        public VellmarkMap.District District => RoomIndex >= 0 ? rooms[RoomIndex].district : VellmarkMap.District.OldTown;

        void Awake() { Current = this; Economy.CityTax.Active = true; }   // still Vellmark: its taxes hold indoors
        void OnDestroy() { if (Current == this) { Current = null; Economy.CityTax.Active = false; } }

        System.Collections.IEnumerator Start()
        {
            yield return null;
            if (TitleScene.Active) yield break;
            var session = GameSession.Current;
            string id = session != null ? session.ArrivalId : null;
            if (id == GameSession.ArriveLoad && session != null) GameSession.PlaceHero(session.LoadPosition, session.LoadYaw);
            else
            {
                var spawn = !string.IsNullOrEmpty(id) ? SpawnPoint.Find(id) : null;
                if (spawn == null && rooms != null && rooms.Length > 0) spawn = SpawnPoint.Find(InArrival(rooms[0].id));
                if (spawn != null) GameSession.PlaceHero(spawn.transform.position, spawn.transform.eulerAngles.y);
            }
            Track();
            if (session != null) session.Arrived(RoomIndex >= 0 ? rooms[RoomIndex].title : "Vellmark", "Vellmark");
        }

        void Update() => Track();

        void Track()
        {
            var hero = Player.Hero.Current;
            if (hero == null || rooms == null) return;
            Vector3 p = hero.transform.position;
            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                if (Mathf.Abs(p.x - r.centre.x) <= r.size.x * 0.5f + 3f && Mathf.Abs(p.z - r.centre.z) <= r.size.y * 0.5f + 3f) { RoomIndex = i; return; }
            }
        }
    }
}
