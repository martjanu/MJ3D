using Ashvale.Npc;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.Homecoming
{
    /// <summary>
    /// The three of them about the homestead (the user, 2026-11-27: "they mustn't stand in one place for 24 hours").
    /// Before the talk they sit at the table; after it each keeps a day of his own, through the farm's spots that
    /// <see cref="Places"/> sets out (and their bedrolls), given to the villager brain by <see cref="Adjust"/>:
    /// <list type="bullet">
    /// <item>Vaelor: the yard by day (his lessons), meals at the table, the fire pit at dusk, his bed (the hero's).</item>
    /// <item>Ezra: the woodpile, a meal, the pier all afternoon, the yard, dice at the table, a bedroll in the stable.</item>
    /// <item>Nyx: the farm's edges by day, a meal in her corner, the gate at night, a few hours' sleep in the stable.</item>
    /// </list>
    /// </summary>
    public static class HomeDay
    {
        public const string Vaelor = "npc_c9_vaelor", Ezra = "npc_c9_ezra", Nyx = "npc_c9_nyx";
        const string SeatVaelor = "c9_seat_vaelor", SeatEzra = "c9_seat_ezra", SeatNyx = "c9_seat_nyx";
        const string Yard = "c9_yard", Wood = "c9_wood", Pier = "c9_pier", Fire = "c9_fire", Edges = "c9_edges", Gate = "c9_gate";
        const string BedVaelor = "c9_bed_vaelor", BedEzra = "c9_bed_ezra", BedNyx = "c9_bed_nyx";

        static readonly (float hour, string spot, string what)[] VaelorDay =
        {
            (0f, BedVaelor, "asleep"), (6.5f, Yard, "in the yard"), (12f, SeatVaelor, "eating"), (13.5f, Yard, "in the yard"),
            (18.5f, Fire, "by the fire pit"), (21f, SeatVaelor, "at the table"), (23f, BedVaelor, "asleep"),
        };
        static readonly (float hour, string spot, string what)[] EzraDay =
        {
            (0f, BedEzra, "asleep"), (7.5f, Wood, "splitting wood"), (12f, SeatEzra, "eating"), (13f, Pier, "fishing off the pier"),
            (17f, Yard, "in the yard"), (20f, SeatEzra, "dicing at the table"), (23.5f, BedEzra, "asleep"),
        };
        static readonly (float hour, string spot, string what)[] NyxDay =
        {
            (0f, Gate, "keeping watch"), (2f, BedNyx, "asleep"), (8f, Edges, "walking the edges"), (12.5f, SeatNyx, "eating"),
            (13.5f, Edges, "walking the edges"), (19f, Gate, "keeping watch"),
        };

        /// <summary>The spot one of the three should be at, at this hour (plain rule, for the tests): their seat until the
        /// talk is done.</summary>
        public static string SpotFor(string npcId, float hour, bool talked)
        {
            var day = npcId == Vaelor ? VaelorDay : npcId == Ezra ? EzraDay : npcId == Nyx ? NyxDay : null;
            if (day == null) return null;
            if (!talked) return npcId == Vaelor ? SeatVaelor : npcId == Ezra ? SeatEzra : SeatNyx;
            var best = day[day.Length - 1];
            foreach (var e in day) if (hour >= e.hour) best = e;
            return best.spot;
        }

        /// <summary>The villager brain's schedule hook while the base is loaded.</summary>
        public static ScheduleEntry Adjust(NpcDefinition def, float hour, ScheduleEntry entry)
        {
            if (def == null) return entry;
            string spot = SpotFor(def.id, hour, HomecomingStory.Has(HomecomingStory.Talked));
            if (spot == null) return entry;
            var day = def.id == Vaelor ? VaelorDay : def.id == Ezra ? EzraDay : NyxDay;
            string what = "about the place";
            foreach (var e in day) if (e.spot == spot) what = e.what;
            return new ScheduleEntry { startHour = 0f, spot = spot, activity = what };
        }

        /// <summary>The spots and bedrolls (once per visit).</summary>
        public static void Places(Transform parent)
        {
            var root = new GameObject("Their Days").transform; root.SetParent(parent, false);
            NpcSpot Spot(string id, Vector3 at, float yaw, bool indoors = false, float stay = 0f)
            {
                if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
                var s = new GameObject("Spot " + id).AddComponent<NpcSpot>();
                s.transform.SetParent(root, false); s.transform.position = at; s.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                s.id = id; s.indoors = indoors;
                if (stay > 0f) s.stay = new Vector2(stay, stay * 1.6f);
                return s;
            }
            Spot(SeatVaelor, HomeBase.VaelorSeat, 270f, true); Spot(SeatEzra, HomeBase.EzraSeat, 90f, true); Spot(SeatNyx, HomeBase.NyxCorner, 45f, true);
            // Vaelor's yard (his lessons): the yard, the old dummy, the well
            var yard = Spot(Yard, HomeBase.YardSpot, 200f);
            yard.roam = new[] { yard, Spot("c9_yard_dummy", Homestead.HomesteadMap.Dummy + new Vector3(-1f, 0f, -1.2f), 40f), Spot("c9_yard_well", Homestead.HomesteadMap.Well + new Vector3(0f, 0f, -1.8f), 0f) };
            yard.stay = new Vector2(25f, 50f);
            var wood = Spot(Wood, Homestead.HomesteadMap.Woodpile + new Vector3(0f, 0f, -1.5f), 0f, false, 40f);
            wood.roam = new[] { wood, Spot("c9_wood_gate", Homestead.HomesteadMap.YardGate + new Vector3(0f, 0f, -1.5f), 180f), Spot("c9_wood_fire", Homestead.HomesteadMap.FirePit + new Vector3(1.5f, 0f, 1.5f), 225f) };
            Spot(Pier, Homestead.HomesteadMap.PierEnd + (Homestead.HomesteadMap.PierRoot - Homestead.HomesteadMap.PierEnd).normalized * 0.8f,
                 Quaternion.LookRotation(Homestead.HomesteadMap.PierEnd - Homestead.HomesteadMap.PierRoot).eulerAngles.y);
            Spot(Fire, Homestead.HomesteadMap.FirePit + new Vector3(1.6f, 0f, 0f), 270f);
            var edges = Spot(Edges, new Vector3(-14f, 0f, 9.5f), 0f, false, 30f);
            edges.roam = new[] { edges, Spot("c9_edge_berries", new Vector3(-17.5f, 0f, 3f), 270f), Spot("c9_edge_garden", Homestead.HomesteadMap.Garden + new Vector3(1.5f, 0f, 0f), 0f),
                                 Spot("c9_edge_meadow", Homestead.HomesteadMap.MeadowGate + new Vector3(-1.5f, 0f, 0f), 90f) };
            var gate = Spot(Gate, Homestead.HomesteadMap.YardGate + new Vector3(0f, 0f, -2.5f), 180f, false, 60f);
            gate.roam = new[] { gate, Spot("c9_gate_road", Homestead.HomesteadMap.YardGate + new Vector3(3.5f, 0f, -9f), 180f) };
            // beds: Vaelor took the hero's (his bedroll lies on it); Ezra and Nyx sleep in the stable's empty stall
            Bed(root, BedVaelor, Homestead.HomesteadMap.Bed + new Vector3(0f, 0.6f, 0.8f), 0f, false);   // (the pillow at the bed's north end)
            var stable = GameObject.Find("Stable (model)");
            if (stable != null)
            {
                Bed(root, BedEzra, stable.transform.TransformPoint(new Vector3(3.4f, 0.05f, -0.6f)), stable.transform.eulerAngles.y, true);
                Bed(root, BedNyx, stable.transform.TransformPoint(new Vector3(3.4f, 0.05f, 3.6f)), stable.transform.eulerAngles.y, true);
            }
        }

        /// <summary>A sleeping place: the spot by it, and the bedroll he lies on (feet at the spot, head along its forward).</summary>
        static void Bed(Transform root, string id, Vector3 head, float yaw, bool roll)
        {
            var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 feet = head - dir * 1.8f;
            Vector3 stand = feet - dir * 0.8f; stand.y = 0f;
            if (NavMesh.SamplePosition(stand, out var hit, 2f, NavMesh.AllAreas)) stand = hit.position;
            var s = new GameObject("Spot " + id).AddComponent<NpcSpot>();
            s.transform.SetParent(root, false); s.transform.position = stand; s.transform.rotation = Quaternion.Euler(0f, yaw + 180f, 0f);
            s.id = id; s.indoors = true; s.sleepMessage = "Asleep. Let him be.";
            var lie = new GameObject("Lie At").transform; lie.SetParent(s.transform, true);
            // the brain lays him feet at this point, head away from its forward
            lie.position = feet; lie.rotation = Quaternion.LookRotation(-dir);
            s.lieAt = lie;
            if (!roll) return;
            var src = Resources.Load<GameObject>("HomeBase/HB_Bedroll");
            if (src == null) return;
            var r = Object.Instantiate(src, (head + feet) * 0.5f, Quaternion.Euler(0f, yaw - 90f, 0f), root);   // (long along its own x)
            r.name = "Bedroll " + id;
        }
    }
}
