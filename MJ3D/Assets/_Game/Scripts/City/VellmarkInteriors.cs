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

        /// <summary>People who keep a room and live in it, not in the street: their id → the building (a quest that sends
        /// you to them points at its door). The user, 2026-11-01: a quest's place always has its person.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, string> IndoorHosts = new System.Collections.Generic.Dictionary<string, string>
        {
            { VellmarkStory.Innkeeper, "harbour_inn" },   // Hettie Brine, behind the Drowned Gull's counter
            { VellmarkStory.Clerk, "guild" },             // Odile Sparrow, at the clerk's desk in the Guild's hall (the user: the guild is where you get work)
        };
        public const string InnCounterSpot = "vm_inn_counter", GuildDeskSpot = "vm_guild_desk";

        [System.Serializable]
        public struct Room { public string id, title; public Vector3 centre; public Vector2 size; public VellmarkMap.District district; }
        public Room[] rooms;

        public static VellmarkInteriors Current { get; private set; }
        /// <summary>The room the hero stands in (by position), or -1.</summary>
        public int RoomIndex { get; private set; } = -1;
        /// <summary>The room the hero is in (<c>harbour_inn</c>, <c>cathedral</c>, ...), or null.</summary>
        public string RoomId => RoomIndex >= 0 ? rooms[RoomIndex].id : null;
        public VellmarkMap.District District => RoomIndex >= 0 ? rooms[RoomIndex].district : VellmarkMap.District.OldTown;

        /// <summary>The city's people and where their spots are (baked by the builder from the Vellmark scene), so the
        /// folk indoors can tell you where someone out there is right now.</summary>
        public Npc.NpcDefinition[] cityPeople;
        public string[] spotIds;
        public Vector3[] spotPositions;

        // still Vellmark: its taxes, its talk and its story's dialogue actions hold indoors (Odile registers you in the
        // Guild's hall: without them "Sign me up" did nothing, the user 2026-11-01)
        void Awake() { Current = this; Economy.CityTax.Active = true; TownTalk.Register(); VellmarkStory.Register(); }
        void OnDestroy() { if (Current == this) { Current = null; Economy.CityTax.Active = false; TownTalk.Unregister(); VellmarkStory.Unregister(); } }

        /// <summary>The door in the city of the building you're in (where directions are given from).</summary>
        public Vector3 CityDoor
        {
            get
            {
                if (RoomIndex >= 0)
                    foreach (var l in VellmarkMap.Landmarks)
                        if (l.id == rooms[RoomIndex].id) { var e = VellmarkMap.Entrance(l, out _); return new Vector3(e.x, 0f, e.y); }
                return new Vector3(VellmarkMap.Statue.x, 0f, VellmarkMap.Statue.y);
            }
        }

        /// <summary>Where someone out in the city is at this hour (their schedule's spot), and their name.</summary>
        public bool CityPosition(string npcId, out Vector3 at, out string name)
        {
            at = Vector3.zero; name = null;
            if (cityPeople == null || spotIds == null) return false;
            float hour = GameSession.Current != null ? GameSession.Current.Clock.Hour : 12f;
            foreach (var d in cityPeople)
            {
                if (d == null || d.id != npcId) continue;
                name = d.displayName + (string.IsNullOrEmpty(d.title) ? "" : ", the " + d.title.ToLowerInvariant());
                var spot = d.Current(hour).spot;
                int i = System.Array.IndexOf(spotIds, spot);
                if (i < 0) return false;
                at = spotPositions[i]; return true;
            }
            return false;
        }

        /// <summary>The city door of the room a point inside this scene belongs to.</summary>
        public Vector3 CityDoorOf(Vector3 inside)
        {
            if (rooms != null)
                foreach (var r in rooms)
                    if (Mathf.Abs(inside.x - r.centre.x) <= r.size.x * 0.5f + 3f && Mathf.Abs(inside.z - r.centre.z) <= r.size.y * 0.5f + 3f)
                        foreach (var l in VellmarkMap.Landmarks)
                            if (l.id == r.id) { var e = VellmarkMap.Entrance(l, out _); return new Vector3(e.x, 0f, e.y); }
            return CityDoor;
        }

        /// <summary>Is this one of the room-keepers here (standing right by you, as far as directions go)?</summary>
        public static bool IsIndoors(Npc.NpcBrain n) => Current != null && n != null && n.gameObject.scene == Current.gameObject.scene;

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
            VellmarkStory.CatchUp();
            if (session != null) session.Arrived(RoomIndex >= 0 ? rooms[RoomIndex].title : "Vellmark", "Vellmark");
        }

        void Update()
        {
            Track();
            if (Time.time >= nextVisits) { nextVisits = Time.time + 3f; Visits(); }
        }

        // ---------------------------------------------------------------- the city's people, come in

        readonly System.Collections.Generic.Dictionary<string, Npc.NpcBrain> visitors = new System.Collections.Generic.Dictionary<string, Npc.NpcBrain>();
        float nextVisits;

        /// <summary>Whoever's day has them in one of these buildings right now is in its room (BuildingVisits); when it
        /// takes them out again they go (and turn up in the street).</summary>
        void Visits()
        {
            if (cityPeople == null || rooms == null || GameSession.Current == null) return;
            float hour = GameSession.Current.Clock.Hour;
            foreach (var d in cityPeople)
            {
                if (d == null) continue;
                var entry = d.Current(hour);
                if (Npc.NpcBrain.AdjustSchedule != null) entry = Npc.NpcBrain.AdjustSchedule(d, hour, entry);
                string room = BuildingVisits.GoesIn(d, entry.spot, entry.activity) ? BuildingVisits.RoomOfDoor(entry.spot) : null;
                visitors.TryGetValue(d.id, out var here);
                if (room == null) { if (here != null) { Destroy(here.gameObject); visitors.Remove(d.id); } continue; }
                if (here != null || !d.PresentNow(GameSession.Current.Flags)) continue;
                int ri = System.Array.FindIndex(rooms, r => r.id == room);
                if (ri < 0) continue;
                visitors[d.id] = Npc.NpcSpawner.Spawn(d, transform, PlaceIn(rooms[ri], d.id), true);
            }
        }

        /// <summary>A free place in the room for this person (the same each time: a hash of their id).</summary>
        Vector3 PlaceIn(Room r, string id)
        {
            var rng = new System.Random(TownTalk.Hash(id));
            Vector3 best = r.centre; float bestGap = -1f;
            for (int k = 0; k < 24; k++)
            {
                var p = r.centre + new Vector3(((float)rng.NextDouble() - 0.5f) * r.size.x * 0.8f, 0f, ((float)rng.NextDouble() - 0.5f) * r.size.y * 0.6f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var hit, 0.8f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                // room to stand: as far as can be from everyone already here
                float gap = float.MaxValue;
                foreach (var n in Npc.NpcBrain.All) if (n != null && n.gameObject.scene == gameObject.scene) gap = Mathf.Min(gap, Vector3.Distance(n.transform.position, hit.position));
                if (gap > 1.2f) return hit.position;
                if (gap > bestGap) { bestGap = gap; best = hit.position; }
            }
            return best;
        }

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
