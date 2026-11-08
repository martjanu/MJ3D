using System.Collections.Generic;
using Ashvale.Npc;
using Ashvale.Quests;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.City
{
    /// <summary>
    /// Where a quest sends you next (the user, 2026-11-01): click a quest in the log (J) to track it, and while you hold
    /// a map of the place, an arrow at the screen's edge points the way (<see cref="UI.QuestCompass"/>); a gold star marks
    /// it on the Tab map. Several can be tracked at once; click again to stop. Tracking is saved as a flag per quest.
    /// For now the places are Vellmark's (Chapter V): each step's flag → the person, job site or spot it happens at;
    /// a finished quest → whoever takes it back. Other chapters get theirs later.
    /// </summary>
    public static class QuestWaypoint
    {
        public const string TrackPrefix = "qtrack_";

        // the step's flag → "npc:<id>", "site:<JobSite id>", "spot:<NpcSpot id>", "inn" or "statue"
        static readonly Dictionary<string, string> Steps = new Dictionary<string, string>
        {
            // Act 1: arrival
            { VellmarkStory.HarbourPaid, "npc:" + VellmarkStory.HarbourMaster },
            { VellmarkStory.InnNight, "npc:" + VellmarkStory.Innkeeper },   // Hettie rents the beds, inside the Drowned Gull
            { VellmarkStory.Registered, "npc:" + VellmarkStory.Clerk },
            { BonesGame.VisitedFlag, "spot:vm_bones_door" },   // Bones: the cellar door in the Rookery (and its tables inside)
            { BonesGame.PlayedFlag, "spot:vm_bones_door" },
            { VellmarkStory.BoardSeen, "board" },   // the job board in the Guild yard
            { "ch5_trial_won", "npc:" + VellmarkStory.Mira },
            // guild jobs
            { FogRunnersJob.Beaten, "spot:" + FogRunnersJob.LandingSpot },
            { FogRunnersJob.Resolved, "npc:npc_c5_ada_rook|spot:" + FogRunnersJob.LandingSpot },   // she's there only once her lookouts are down
            { BellTowerJob.Cleared, "site:" + BellTowerJob.DoorSite },
            { CatacombsJob.Cleared, "site:" + CatacombsJob.GateSite },
            { RiverJob.EelsDone, "spot:" + RiverJob.DockSpot },
            { RiverJob.Source, "site:" + RiverJob.GrateSite },
            { LedgerJob.Briefed, "npc:npc_c5_lord_varne" },
            { LedgerJob.ThievesBeaten, "site:" + LedgerJob.HideoutSite },
            { LedgerJob.Found, "site:" + LedgerJob.BoxSite },
            { LedgerJob.Resolved, "npc:npc_c5_lord_varne" },
            { MissingJob.Briefed, "npc:npc_c5_bettany" },
            { MissingJob.Door, "site:" + MissingJob.DoorSite },
            { MissingJob.Buckle, "site:" + MissingJob.BuckleSite },
            { MissingJob.Tally, "site:" + MissingJob.TallySite },
            { MissingJob.SentToYsolde, "npc:npc_c5_bettany" },
            { MissingJob.Heard, "npc:npc_c5_ysolde" },
            { GreyWagonsJob.Beaten, "site:" + GreyWagonsJob.WagonSite },
            { GreyWagonsJob.Resolved, "npc:npc_c5_corra_flint|site:" + GreyWagonsJob.WagonSite },
            { Duels.KaelWonFlag, "npc:" + UnbeatenJob.Kael },
            // Ruler's Day
            { RulersDay.EnteredFlag, "npc:" + VellmarkStory.Clerk },
            { RulersDay.SpeechFlag, "statue" },
            { RulersDay.Round1Flag, "npc:npc_c5_herald" },
            { RulersDay.Round2Flag, "npc:npc_c5_herald" },
            { RulersDay.Round3Flag, "npc:npc_c5_herald" },
            { RulersDay.FinalFlag, "npc:npc_c5_herald" },
        };

        static GameSession S => GameSession.Current;

        public static bool IsTracked(string questId) => S != null && !string.IsNullOrEmpty(questId) && S.Flags.Has(TrackPrefix + questId);

        public static void SetTracked(string questId, bool on)
        {
            if (S == null || string.IsNullOrEmpty(questId)) return;
            S.Flags.Set(TrackPrefix + questId, on);
        }

        /// <summary>Only places this city's map knows: Vellmark, with its map in the bag.</summary>
        public static bool ArrowsHere => VellmarkManager.Current != null && VellmarkChart.HeroHasMap();

        /// <summary>Tracked quests still open (active, or done and waiting to be handed in).</summary>
        public static List<QuestProgress> TrackedHere()
        {
            var list = new List<QuestProgress>();
            var s = S; if (s == null || VellmarkManager.Current == null) return list;
            foreach (var q in s.Quests.All)
                if (q.Def != null && (q.State == QuestState.Active || q.State == QuestState.Complete) && IsTracked(q.Def.id)) list.Add(q);
            return list;
        }

        /// <summary>Where this quest wants you now; false when the game can't say (or not here).</summary>
        public static bool Where(QuestProgress q, out Vector3 at, out string what)
        {
            at = Vector3.zero; what = null;
            var s = S; if (s == null || q == null || q.Def == null || VellmarkManager.Current == null) return false;
            string target = null;
            if (q.State == QuestState.Active && q.Def.objectives != null)
                for (int i = 0; i < q.Def.objectives.Length && i < q.Counts.Length; i++)
                {
                    if (s.Quests.ObjectiveDone(q, i)) continue;
                    var o = q.Def.objectives[i];
                    if (o.kind == ObjectiveKind.Talk && !string.IsNullOrEmpty(o.key)) target = "npc:" + o.key;
                    else if (o.key != null) Steps.TryGetValue(o.key, out target);
                    break;
                }
            if (target == null && !string.IsNullOrEmpty(q.Def.giver)) target = "npc:" + q.Def.giver;   // done: hand it in (or nothing better known)
            return Resolve(target, out at, out what);
        }

        /// <summary>A target, or a few separated by '|' tried in turn (a person not there yet → their place).</summary>
        static bool Resolve(string target, out Vector3 at, out string what)
        {
            at = Vector3.zero; what = null;
            if (string.IsNullOrEmpty(target)) return false;
            if (target.IndexOf('|') >= 0)
            {
                foreach (var part in target.Split('|')) if (ResolveOne(part, out at, out what)) return true;
                return false;
            }
            return ResolveOne(target, out at, out what);
        }

        static bool ResolveOne(string target, out Vector3 at, out string what)
        {
            at = Vector3.zero; what = null;
            if (string.IsNullOrEmpty(target)) return false;
            var hero = Player.Hero.Current;
            if (target == "inn") return TownTalk.Where(TownTalk.Inn, hero != null ? hero.transform.position : Vector3.zero, out at, out what);
            if (target == "board") { if (GuildBoard.Current == null) return false; at = GuildBoard.Current.transform.position; what = "the job board"; return true; }
            if (target == "statue") { at = Ground(VellmarkMap.Statue); what = "the Market Square"; return true; }
            int c = target.IndexOf(':');
            string kind = target.Substring(0, c), id = target.Substring(c + 1);
            switch (kind)
            {
                case "npc":
                    foreach (var n in NpcBrain.All)
                        if (n != null && n.isActiveAndEnabled && n.Definition != null && n.Definition.id == id)
                        {
                            what = n.DisplayName;
                            // gone into one of the big buildings: the middle of it (the way shown is its door)
                            string room = n.Inside ? BuildingVisits.RoomOfDoor(n.Activity.spot) : null;
                            if (room != null) foreach (var l in VellmarkMap.Landmarks) if (l.id == room) { at = Ground(l.at); return true; }
                            at = n.transform.position; return true;
                        }
                    // someone who keeps a room indoors: the middle of their building (the way shown is its door)
                    if (VellmarkInteriors.IndoorHosts.TryGetValue(id, out var building))
                        foreach (var l in VellmarkMap.Landmarks)
                            if (l.id == building) { at = Ground(l.at); what = l.name; return true; }
                    return false;
                case "spot":
                    var spot = NpcSpot.Find(id);
                    if (spot == null) return false;
                    at = spot.transform.position; what = null; return true;
                case "site":
                    var site = Site(id);
                    if (site == null) return false;
                    at = site.transform.position; what = null; return true;
            }
            return false;
        }

        /// <summary>
        /// Where to show the way and walk to: a place inside one of the city's big buildings is reached by its door, so
        /// while you're outside that building it's the entrance; inside (or for anyone out in the street) the place itself.
        /// </summary>
        public static Vector3 Approach(Vector3 target, Vector3 from, out bool entrance)
        {
            entrance = false;
            var t = new Vector2(target.x, target.z); var f = new Vector2(from.x, from.z);
            foreach (var l in VellmarkMap.Landmarks)
            {
                if (!VellmarkMap.InFootprint(l, t, 0.5f) || VellmarkMap.InFootprint(l, f, 1.5f)) continue;
                entrance = true;
                var door = Door(l.id);   // the building's own door (the Guild's hall stands back in its yard)
                return door != null ? door.position : Ground(VellmarkMap.Entrance(l, out _));
            }
            return target;
        }

        static readonly Dictionary<string, Transform> doors = new Dictionary<string, Transform>();
        static readonly HashSet<string> doorMisses = new HashSet<string>();

        /// <summary>The door into a building's room ("Door &lt;landmark&gt;" under the city's Interior Doors), or null.</summary>
        static Transform Door(string landmark)
        {
            if (doors.TryGetValue(landmark, out var t) && t != null) return t;
            int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if (doorMisses.Contains(scene + "/" + landmark)) return null;   // looked already in this scene (a building with no room)
            var go = GameObject.Find("Door " + landmark);
            if (go == null) { doorMisses.Add(scene + "/" + landmark); return null; }
            doors[landmark] = go.transform;
            return go.transform;
        }

        static readonly List<JobSite> sites = new List<JobSite>();

        static JobSite Site(string id)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var j in sites) if (j != null && j.id == id) return j;
                if (pass == 0 && (sites.Count == 0 || sites[0] == null || sites[0].gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene()))
                {   // the scene changed or it's the first look: gather them again (not on every miss: that scan is costly)
                    sites.Clear();
                    sites.AddRange(Object.FindObjectsByType<JobSite>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
                }
            }
            return null;
        }

        static Vector3 Ground(Vector2 p)
        {
            var t = Terrain.activeTerrain;
            return new Vector3(p.x, t != null ? t.SampleHeight(new Vector3(p.x, 0f, p.y)) + t.transform.position.y : 0f, p.y);
        }
    }
}
