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
        void Awake() { Current = this; Economy.CityTax.Active = true; TownTalk.Register(); VellmarkStory.Register(); BonesGame.Register(); }
        void OnDestroy() { if (Current == this) { Current = null; Economy.CityTax.Active = false; TownTalk.Unregister(); VellmarkStory.Unregister(); BonesGame.Unregister(); } }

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
            if (Time.time >= nextWalk) { nextWalk = Time.time + 0.4f; Walk(); }
            if (RoomId == BonesGame.Room) BonesGame.Tick();   // the dawn bells, and the Watch after them
        }

        // ---------------------------------------------------------------- the city's people and the visitors, come in

        /// <summary>People who only ever come in as visitors (npc_c5_vis_*: a sailor for his drink, a petitioner in the
        /// queue): their schedule's "vm_vis_&lt;room&gt;" hours are their visits, <see cref="AwaySpot"/> the rest of the day
        /// (the user, 2026-11-04).</summary>
        public Npc.NpcDefinition[] visitorPeople;

        /// <summary>Someone in a room for a while: walked in through the door to their place, and out again.</summary>
        class Visit { public Npc.NpcBrain brain; public int room; public Npc.NpcSpot place; public Vector3 at; public bool leaving, settled; }

        readonly System.Collections.Generic.Dictionary<string, Visit> visitors = new System.Collections.Generic.Dictionary<string, Visit>();
        float nextVisits, nextWalk;
        bool loaded;   // the first look after the scene loads: whoever is in already stands at their place
        System.Collections.Generic.List<Npc.NpcSpot>[] places;
        Vector3[] doorsIn;

        /// <summary>Whoever's day has them in one of these buildings right now is in its room (BuildingVisits for the
        /// city's people, their own hours for the visitors). Someone who comes while you're here walks in at the door to
        /// a free place (a seat's side, a pew, the queue); when their time is up they walk out again.</summary>
        void Visits()
        {
            if (rooms == null || GameSession.Current == null) return;
            float hour = GameSession.Current.Clock.Hour;
            if (cityPeople != null)
                foreach (var d in cityPeople)
                {
                    if (d == null) continue;
                    var entry = d.Current(hour);
                    if (Npc.NpcBrain.AdjustSchedule != null) entry = Npc.NpcBrain.AdjustSchedule(d, hour, entry);
                    Consider(d, BuildingVisits.GoesIn(d, entry.spot, entry.activity) ? BuildingVisits.RoomOfDoor(entry.spot) : null);
                }
            if (visitorPeople != null)
                foreach (var d in visitorPeople) if (d != null) Consider(d, RoomOfVisit(d.Current(hour).spot));
            loaded = true;
        }

        void Consider(Npc.NpcDefinition d, string room)
        {
            visitors.TryGetValue(d.id, out var v);
            if (v != null && v.brain == null) { visitors.Remove(d.id); v = null; }
            int ri = room == null ? -1 : System.Array.FindIndex(rooms, r => r.id == room);
            if (ri < 0) { if (v != null && !v.leaving) { v.leaving = true; v.settled = false; Release(v); } return; }
            if (v != null) { if (v.leaving && v.room == ri) { v.leaving = false; Take(v, d.id); } return; }
            if (!d.PresentNow(GameSession.Current.Flags)) return;
            v = new Visit { room = ri };
            Take(v, d.id);
            v.brain = Npc.NpcSpawner.Spawn(d, transform, loaded ? DoorIn(ri) : v.at, true);
            v.brain.Direct(true);
            if (!loaded) { v.settled = true; if (v.place != null) v.brain.transform.rotation = v.place.transform.rotation; }
            visitors[d.id] = v;
        }

        /// <summary>A free place in their room: one of its visitors' spots (the same each time: a hash of their id), or
        /// anywhere with room to stand.</summary>
        void Take(Visit v, string id)
        {
            var list = Places(v.room);
            v.place = null;
            if (list.Count > 0)
            {
                int start = Mathf.Abs(TownTalk.Hash(id)) % list.Count;
                for (int k = 0; k < list.Count && v.place == null; k++)
                {
                    var s = list[(start + k) % list.Count]; bool taken = false;
                    foreach (var o in visitors.Values) if (o != v && o.place == s && !o.leaving) taken = true;
                    if (!taken) v.place = s;
                }
            }
            v.at = v.place != null ? v.place.transform.position : PlaceIn(rooms[v.room], id);
            v.settled = false;
        }

        static void Release(Visit v) => v.place = null;

        System.Collections.Generic.List<Npc.NpcSpot> Places(int ri)
        {
            if (places == null)
            {
                places = new System.Collections.Generic.List<Npc.NpcSpot>[rooms.Length];
                for (int i = 0; i < rooms.Length; i++) places[i] = new System.Collections.Generic.List<Npc.NpcSpot>();
                foreach (var s in FindObjectsByType<Npc.NpcSpot>(FindObjectsSortMode.InstanceID))
                    if (s.gameObject.scene == gameObject.scene && s.id != null && s.id.StartsWith(VisitSpotPrefix))
                        for (int i = 0; i < rooms.Length; i++)
                        {
                            string head = VisitSpotPrefix + rooms[i].id + "_";   // "vm_vis_guild_3", never the guild inn's "vm_vis_guild_inn_3"
                            if (s.id.StartsWith(head) && int.TryParse(s.id.Substring(head.Length), out _)) places[i].Add(s);
                        }
            }
            return places[ri];
        }

        /// <summary>The visitors' places in a room: "vm_vis_&lt;room&gt;_&lt;n&gt;" (baked by the builder); "vm_vis_&lt;room&gt;"
        /// alone is the room's way in, and a visitor's schedule naming it means they're in there.</summary>
        public const string VisitSpotPrefix = "vm_vis_";
        /// <summary>A visitor's hours out of the building (nowhere in particular: they aren't in the street).</summary>
        public const string AwaySpot = "vm_vis_away";

        /// <summary>The room a visitor's schedule spot puts them in, or null.</summary>
        public static string RoomOfVisit(string spot)
        {
            if (string.IsNullOrEmpty(spot) || !spot.StartsWith(VisitSpotPrefix)) return null;
            string id = spot.Substring(VisitSpotPrefix.Length);
            return System.Array.IndexOf(BuildingVisits.Rooms, id) >= 0 ? id : null;
        }

        /// <summary>Just inside the room's door (where you arrive too).</summary>
        Vector3 DoorIn(int ri)
        {
            if (doorsIn == null)
            {
                doorsIn = new Vector3[rooms.Length];
                for (int i = 0; i < rooms.Length; i++)
                {
                    var sp = SpawnPoint.Find(InArrival(rooms[i].id));
                    doorsIn[i] = sp != null ? sp.transform.position : rooms[i].centre - new Vector3(0f, 0f, rooms[i].size.y * 0.5f - 1.4f);
                }
            }
            return doorsIn[ri];
        }

        /// <summary>Walk them on: to their place, or out at the door (gone with the door's sound).</summary>
        void Walk()
        {
            System.Collections.Generic.List<string> gone = null;
            foreach (var kv in visitors)
            {
                var v = kv.Value; var b = v.brain;
                if (b == null) { (gone ??= new System.Collections.Generic.List<string>()).Add(kv.Key); continue; }
                if (b.Talking || v.settled) continue;
                var agent = b.Agent;
                Vector3 target = v.leaving ? DoorIn(v.room) : v.at;
                Vector3 d = target - b.transform.position; d.y = 0f;
                if (v.leaving && d.magnitude < 0.9f)
                {
                    Audio.AudioDirector.Play(Audio.SfxKind.DoorOpen, 0.5f, 1.1f, b.transform.position);
                    Destroy(b.gameObject); (gone ??= new System.Collections.Generic.List<string>()).Add(kv.Key); continue;
                }
                if (!v.leaving && d.magnitude < 0.5f)
                {
                    v.settled = true;
                    if (agent != null && agent.isOnNavMesh) agent.ResetPath();
                    if (v.place != null) b.transform.rotation = v.place.transform.rotation;
                    continue;
                }
                if (agent != null && agent.isOnNavMesh && !agent.pathPending && (!agent.hasPath || (agent.destination - target).sqrMagnitude > 0.25f))
                    agent.SetDestination(target);
            }
            if (gone != null) foreach (var k in gone) visitors.Remove(k);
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
