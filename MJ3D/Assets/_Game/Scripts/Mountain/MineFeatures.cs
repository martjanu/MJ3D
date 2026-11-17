using System.Collections.Generic;
using Ashvale.Core;
using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Mountain
{
    /// <summary>
    /// The old mine's own things on each level (Chapter VIII), put in once a level is built: ore veins against the walls
    /// (iron and glowstone up top, silver and the crystal's last shards deeper down), seeded so a level always has the
    /// same ones; pockets of bad air deeper down (<see cref="GasPocket"/>), and the roof that comes down now and then
    /// (<see cref="RockFalls"/>). Lives in the mine scene beside the <see cref="DungeonManager"/>.
    /// </summary>
    public class MineFeatures : MonoBehaviour
    {
        const string Prefix = "Mountain/Vein_";

        readonly List<GameObject> placed = new List<GameObject>();

        void Awake() { if (GetComponent<RockFalls>() == null) gameObject.AddComponent<RockFalls>(); }   // the rotten roof

        void OnEnable() => EventBus.Subscribe<FloorEnteredEvent>(OnFloor);
        void OnDisable() => EventBus.Unsubscribe<FloorEnteredEvent>(OnFloor);

        /// <summary>What each level's veins are: (kind, how many).</summary>
        public static (string kind, int count)[] VeinsFor(int floor)
        {
            // more the deeper he goes (the user, 2026-11-17: "going deeper into the dungeon there are more and more veins"):
            // 17, 24, 32, 38, 44 on the five levels
            switch (floor)
            {
                case 1: return new[] { ("Iron", 11), ("Glowstone", 6) };   // (the levels are big: 2026-10-29)
                case 2: return new[] { ("Iron", 11), ("Silver", 6), ("Glowstone", 7) };
                case 3: return new[] { ("Iron", 10), ("Silver", 8), ("Crystal", 6), ("Glowstone", 8) };
                case 4: return new[] { ("Iron", 6), ("Silver", 13), ("Crystal", 10), ("Glowstone", 9) };
                default: return new[] { ("Iron", 4), ("Silver", 14), ("Crystal", 16), ("Glowstone", 10) };
            }
        }

        public static int GasPocketsFor(int floor) => floor <= 1 ? 0 : (floor - 1) * 2;

        const string Lake = "lake";

        /// <summary>What stands in each of <see cref="MineFloors"/>' rooms (Resources/Mountain/Place_*; "lake" = a poisoned
        /// pool sized to the cavern). Rooms not listed are bare rock: junctions and long drifts.</summary>
        static readonly Dictionary<string, string> Places = new Dictionary<string, string>
        {
            // 1: the old works
            { "Shaft Foot", "Place_ShaftFoot" }, { "Lamp Room", "Place_LampRoom" }, { "Timber Yard", "Place_TimberYard" },
            { "First Face", "Place_Workings" }, { "Pony Stables", "Place_Stables" }, { "North Iron Face", "Place_Workings" },
            { "Collapsed Gallery", "Place_Workings" }, { "Weighing Room", "Place_Weighing" }, { "Flooded Sump", "Place_Sump" },
            { "Old Workings", "Place_Workings" }, { "Foreman's Office", "Place_Office" }, { "Glowstone Grotto", "Place_Fungus" },
            { "Ore Chute", "Place_Weighing" }, { "Abandoned Face", "Place_Workings" }, { "The Winze", "Place_ShaftFoot" },
            // 2: the prisoners' barracks
            { "Winze Landing", "Place_ShaftFoot" }, { "Guard Post", "Place_Guards" }, { "Barracks A", "Place_Barracks" },
            { "Barracks B", "Place_Barracks" }, { "Barracks C", "Place_Barracks" }, { "Mess Hall", "Place_Mess" },
            { "Kitchen", "Place_Kitchen" }, { "Punishment Cells", "Place_Cells" }, { "Infirmary", "Place_Infirmary" },
            { "Burial Pit", "Place_Burial" }, { "Warden's Quarters", "Place_Warden" }, { "Chain Store", "Place_ChainStore" },
            { "Escape Tunnel", "Place_EscapeTunnel" }, { "Work Face", "Place_Workings" }, { "Silver Face", "Place_Workings" },
            { "Lift Cage", "Place_ShaftFoot" },
            // 3: the crystal shafts
            { "Lift Bottom", "Place_ShaftFoot" }, { "Sorting Hall", "Place_Sorting" }, { "The Crystal Cathedral", "Place_Cathedral" },
            { "Shard Gallery", "Place_Crystals" }, { "Guard Gallery", "Place_Guards" }, { "The Vein", "Place_Crystals" },
            { "Blasting Store", "Place_Blasting" }, { "Drill Hall", "Place_Drill" }, { "Crystal Shaft A", "Place_Crystals" },
            { "Survey Room", "Place_Survey" }, { "Crystal Shaft B", "Place_Crystals" }, { "Collapsed Shaft", "Place_Workings" },
            { "Washing Pits", "Place_Washing" }, { "Spoil Heap", "Place_Workings" }, { "Dead Crystal Grove", "Place_DeadCrystals" },
            { "Incline Down", "Place_Scaffold" },
            // 4: the poisoned lakes
            { "Incline Foot", "Place_Workings" }, { "Pump House", "Place_Pumps" }, { "Settling Pond", Lake },
            { "The Dead Garden", "Place_DeadGarden" }, { "The Green Lake", Lake }, { "The Leak", "Place_Valves" },
            { "Drowned Face", "Place_Workings" }, { "The Black Lake", Lake }, { "Rotting Stores", "Place_Stores" },
            { "Fungus Hollow", "Place_Fungus" }, { "Pipe Gallery", "Place_Pumps" }, { "Valve Room", "Place_Valves" },
            { "Still Pool", Lake }, { "Shaft Head", "Place_ShaftFoot" },
            // 5: the deep shaft
            { "Shaft Bottom", "Place_ShaftFoot" }, { "Scaffold Gallery", "Place_Scaffold" }, { "Rope Store", "Place_Ropes" },
            { "Hanging Platforms", "Place_Scaffold" }, { "The Crack", "Place_DeadCrystals" }, { "The Last Camp", "Place_LastCamp" },
            { "Charge Store", "Place_Charges" }, { "Crystal Throat", "Place_Crystals" }, { "Shades' Gallery", "Place_Bones" },
            { "Bone Gallery", "Place_Bones" }, { "Last Survey Room", "Place_Survey" }, { "Antechamber", "Place_Crystals" },
            { "The Great Hall", "Place_Hall" },
        };

        /// <summary>The rooms that have a story place, and what it is (the tests check them against the levels).</summary>
        public static IEnumerable<KeyValuePair<string, string>> StoryPlaces => Places;

        /// <summary>A poisoned pool <paramref name="radius"/> metres across its middle, its poison and wading sized with it.</summary>
        GameObject PoisonLake(Vector3 at, float radius)
        {
            var prefab = Resources.Load<GameObject>("Mountain/Mine_PoisonPool");
            if (prefab == null) return null;
            var go = Instantiate(prefab, at, Quaternion.identity, transform);
            float k = radius / 4f;   // the pool is built 4 m across its poison
            go.transform.localScale = new Vector3(k, 1f, k);
            foreach (var p in go.GetComponentsInChildren<PoisonWater>()) p.radius *= k;
            foreach (var w in go.GetComponentsInChildren<Wildwood.WildwoodWater>()) w.halfSize *= k;
            foreach (var l in go.GetComponentsInChildren<Light>()) l.range *= Mathf.Max(1f, k * 0.7f);
            return go;
        }

        void OnFloor(FloorEnteredEvent e)
        {
            foreach (var g in placed) if (g != null) Destroy(g);
            placed.Clear();
            var dm = DungeonManager.Current;
            if (dm == null || dm.Layout == null) return;
            var L = dm.Layout;
            var rng = new System.Random(dm.State != null ? dm.State.MasterSeed ^ (e.floor * 7919) : e.floor);
            // open cells against a wall, away from the stairs
            var spots = new List<(Vector2Int cell, Vector2Int wall)>();
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int y = 1; y < L.height - 1; y++)
                for (int x = 1; x < L.width - 1; x++)
                {
                    var c = new Vector2Int(x, y);
                    if (!L.IsOpen(c) || (c - L.stairsUp).sqrMagnitude < 16 || (c - L.stairsDown).sqrMagnitude < 16) continue;
                    foreach (var d in dirs) if (!L.IsOpen(c + d)) { spots.Add((c, d)); break; }
                }
            // the veins dug out on this floor stay dug for good (the user, 2026-11-17: "the veins don't come back"): each is
            // known by its place in the floor's list (the list is laid out the same way every visit)
            var diff = dm.State != null ? dm.State.Floor(e.floor) : null;
            int veinNo = 0, woodNo = 0;
            foreach (var (kind, count) in VeinsFor(e.floor))
            {
                var prefab = Resources.Load<GameObject>(Prefix + kind);
                if (prefab == null) continue;
                for (int i = 0; i < count && spots.Count > 0; i++)
                {
                    int k = rng.Next(spots.Count);
                    var (cell, wall) = spots[k];
                    spots.RemoveAt(k);
                    // no two veins side by side
                    spots.RemoveAll(s => (s.cell - cell).sqrMagnitude < 9);
                    Vector3 p = L.CellToWorld(cell) + new Vector3(wall.x, 0f, wall.y) * (L.cellSize * 0.35f);
                    int no = veinNo++;
                    if (diff != null && diff.dugVeins.Contains(no)) continue;
                    var go = Instantiate(prefab, p, Quaternion.LookRotation(new Vector3(-wall.x, 0f, -wall.y)), transform);
                    placed.Add(go);
                    if (go.TryGetComponent(out OreVein ov)) { ov.floor = e.floor; ov.index = no; }
                }
            }
            // each level's story places (MineFloors draws the rooms; MineStoryPlaces builds what stands in them)
            var plan = MineFloors.PlanOf(e.floor);
            foreach (var room in plan.rooms)
            {
                if (!Places.TryGetValue(room.name, out var place)) continue;
                var at = L.CellToWorld(room.Centre);
                if (place == Lake) { placed.Add(PoisonLake(at, room.Radius * L.cellSize * 0.55f)); continue; }
                var prefab = Resources.Load<GameObject>("Mountain/" + place);
                if (prefab == null) continue;
                // square-cut rooms lie along their long side; caverns are turned by their name, so a level looks the same every time
                float yaw = room.cut ? (room.w >= room.h ? 0f : 90f) : (StableHash.Fnv1a(room.name) & 3) * 90f;
                var placedGo = Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), transform);
                placed.Add(placedGo);
                // the grottos' glowing fungus is picked by hand (2026-11-17)
                var wood = new List<GameObject>();
                foreach (Transform part in placedGo.transform)
                {
                    if (part.name.Contains("GlowFungus")) GlowcapPatch.Make(part.gameObject, part.localScale.x > 1.3f ? 3 : 2);
                    else if (SmashableWood.YieldOf(part.name) > 0) wood.Add(part.gameObject);
                }
                // its woodwork smashed for firewood (2026-11-18): numbered in the order the places are laid out, the same every visit
                foreach (var w in wood)
                {
                    int no = woodNo++;
                    if (SmashableWood.WasSmashed(e.floor, no)) w.SetActive(false);
                    else SmashableWood.Make(w, e.floor, no);
                }
            }
            // bad air on the deeper levels: 2, 4, 6, 8 pockets (the gas mask keeps it out)
            for (int i = 0; i < GasPocketsFor(e.floor) && spots.Count > 0; i++)
            {
                int k = rng.Next(spots.Count);
                var (cell, _) = spots[k];
                spots.RemoveAll(s => (s.cell - cell).sqrMagnitude < 36);
                var gas = new GameObject("Bad Air");
                gas.transform.SetParent(transform, false);
                gas.transform.position = L.CellToWorld(cell);
                gas.AddComponent<GasPocket>();
                placed.Add(gas);
            }
        }
    }
}
