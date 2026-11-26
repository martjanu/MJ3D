using Ashvale.Homecoming;
using Ashvale.Interaction;
using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX's Ashvale, the user's notes of 2026-11-25 (run by <see cref="BuildRuins"/>):
    /// <list type="bullet">
    /// <item>The south gate is broken open, with a stretch of the road outside it to walk in by. He arrives there, and the
    /// arrival plays as he comes through (<see cref="AshvaleRuins"/>'s gate line). The road's end says there's nothing
    /// back that way.</item>
    /// <item>Her places: the road inside the gate (until they meet), about the square and the guild, a meal at the inn,
    /// the Hollow's mouth at dusk, a bedroll by the inn's wall at night.</item>
    /// <item>The alchemist's and the smithy's counters are hers to open (<see cref="KeptCounter"/>).</item>
    /// </list>
    /// </summary>
    public static partial class HomecomingBuilder
    {
        /// <summary>Where she stands until they meet, the gate's line (north of it is the town), and where he arrives.</summary>
        public static readonly Vector3 HerRoadAt = new Vector3(22f, 0f, -18f), GateLineAt = new Vector3(24f, 0f, -41f), RoadArrivalAt = new Vector3(24f, 0.1f, -58f);
        /// <summary>The road outside the gate: its half width and where it ends (z).</summary>
        const float RoadHalf = 3.4f, RoadEnd = -64f;
        const string RuinsArt = "Assets/_Game/Art/Props/Ashvale/Ruins/";

        /// <summary>The square's well still draws water (the user, 2026-11-26).</summary>
        static void SquareWell(Transform town)
        {
            foreach (var t in town.GetComponentsInChildren<Transform>(true))
                if (t.name == "Well" && t.gameObject.activeInHierarchy) { WildwoodBuilder.WellWater(t); return; }
            Debug.LogWarning("[Homecoming] no Well in the town");
        }

        static void SouthRoad(Transform town, Transform ruins)
        {
            int ground = LayerMask.NameToLayer("Ground"), wall = LayerMask.NameToLayer("Wall");
            var gate = town.Find("South Gate");
            if (gate != null)
            {
                // the leaves torn away: the box that shut the way, and the model on it
                var leaf = gate.Find("Gate"); if (leaf != null) leaf.gameObject.SetActive(false);
                foreach (var mf in gate.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("AVW_Gate") && !mf.sharedMesh.name.Contains("Arch") && !mf.sharedMesh.name.Contains("Infill"))
                        mf.gameObject.SetActive(false);
                // its doorway goes to the road's end: nothing back that way
                var door = gate.GetComponentInChildren<Doorway>(true);
                if (door != null)
                {
                    door.kind = Doorway.Kind.Message; door.message = "Nothing back that way now but two days of road and the people looking for you.";
                    door.transform.position = new Vector3(GateLineAt.x, 0f, RoadEnd + 0.6f);
                    EditorUtility.SetDirty(door);
                }
            }
            else Debug.LogWarning("[Homecoming] no South Gate");
            // what's left of the leaves, either side of the way in
            Piece("AVR_BurntBeam", ruins, GateLineAt + new Vector3(-2.9f, 0f, -3.2f), 70f);
            Piece("AVR_Rubble", ruins, GateLineAt + new Vector3(3.1f, 0f, -2.6f), 200f);

            // the road outside: walkable ground under the painted road (the town's NavMesh is built from its colliders when
            // it wakes), edged and ended by unseen walls
            var road = new GameObject("Road Outside").transform; road.SetParent(town, false);
            float len = GateLineAt.z - RoadEnd, midZ = (GateLineAt.z + RoadEnd) / 2f;
            Block(road, "Road Ground", new Vector3(GateLineAt.x, -0.1f, midZ), new Vector3(RoadHalf * 2f + 1f, 0.2f, len + 2f), ground);
            Block(road, "Road Edge", new Vector3(GateLineAt.x - RoadHalf - 0.6f, 1.5f, midZ - 1f), new Vector3(1f, 3f, len), wall);
            Block(road, "Road Edge", new Vector3(GateLineAt.x + RoadHalf + 0.6f, 1.5f, midZ - 1f), new Vector3(1f, 3f, len), wall);
            Block(road, "Road End", new Vector3(GateLineAt.x, 1.5f, RoadEnd - 0.5f), new Vector3(RoadHalf * 2f + 2.2f, 3f, 1f), wall);
        }

        static void Block(Transform parent, string name, Vector3 at, Vector3 size, int layer)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = at;
            g.layer = layer; g.isStatic = true;
            g.AddComponent<BoxCollider>().size = size;
        }

        static GameObject Piece(string fbx, Transform parent, Vector3 at, float yaw)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(RuinsArt + fbx + ".fbx");
            if (src == null) { Debug.LogWarning("[Homecoming] missing " + fbx); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.position = at; go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.isStatic = true;
            return go;
        }

        static void HerPlaces(Transform parent, Transform buildings)
        {
            var root = new GameObject("Her Places").transform; root.SetParent(parent, false);
            NpcSpot Spot(string id, Vector3 at, float yaw, bool indoors = false, Transform under = null)
            {
                var s = new GameObject("Spot " + id).AddComponent<NpcSpot>();
                s.transform.SetParent(under != null ? under : root, false); s.transform.position = at; s.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                s.id = id; s.indoors = indoors;
                return s;
            }
            var road = Spot(HerRoad, HerRoadAt, 200f);
            var square = Spot(HerSquare, new Vector3(3f, 0f, -3f), 30f);
            var guild = Spot(HerGuild, new Vector3(0f, 0f, 14.5f), 0f);
            var well = Spot("c9_her_well", new Vector3(-4f, 0f, 4f), 120f);
            square.roam = new[] { square, well, guild, road };
            square.stay = new Vector2(20f, 45f);
            Spot(HerHollow, new Vector3(23f, 0f, 25f), Quaternion.LookRotation(new Vector3(-0.45f, 0f, -1f)).eulerAngles.y);

            var inn = buildings != null ? buildings.Find("Inn") : null;
            if (inn == null) { Debug.LogWarning("[Homecoming] no Inn for her table and bed"); return; }
            // (the inn's local frame: door at -z, the hearth at +x; Chapter I's "tavern_4" place by the second table)
            // (under the inn, so the ruins' debris keeps clear of them)
            Spot(HerInnTable, inn.TransformPoint(new Vector3(2.4f, 0f, -3f)), inn.eulerAngles.y - 90f, true, inn);
            // her bedroll along the inn's back wall (Chapter IX's own: the base's bedroll, HB_Bedroll)
            Vector3 bedAt = inn.TransformPoint(new Vector3(4.6f, 0.1f, -3.6f));
            var bed = Spot(HerBed, bedAt, inn.eulerAngles.y, true, inn);   // its forward along the wall
            bed.sleepMessage = "She's asleep by the inn's wall. Let her be till morning.";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Resources/HomeBase/HB_Bedroll.fbx");
            if (src != null)
            {
                var roll = (GameObject)PrefabUtility.InstantiatePrefab(src, inn);
                roll.name = "Her Bedroll";
                // (the bedroll is long along its own x: turned a quarter, it lies along the spot's forward)
                roll.transform.position = bedAt; roll.transform.rotation = Quaternion.Euler(0f, inn.eulerAngles.y - 90f, 0f);
                roll.isStatic = true;
            }
            var lie = new GameObject("Lie At").transform; lie.SetParent(bed.transform, false);
            lie.localPosition = new Vector3(0f, 0.08f, 0.9f); lie.localRotation = Quaternion.identity;   // feet at one end, head toward the other
            bed.lieAt = lie;
        }

        /// <summary>The alchemist's and the smithy's counters: their open shops become hers to open.</summary>
        static void KeepCounters(Transform buildings)
        {
            if (buildings == null) return;
            foreach (var (house, counterName, id, place) in new[] { ("Alchemist", "Alchemist Counter", KeptCounter.Alchemist, "the alchemist's"), ("Blacksmith", "Smith Counter", KeptCounter.Smith, "the smithy") })
            {
                var b = buildings.Find(house);
                Transform c = null;
                if (b != null) foreach (var t in b.GetComponentsInChildren<Transform>(true)) if (t.name == counterName) { c = t; break; }
                if (c == null) { Debug.LogWarning("[Homecoming] no " + counterName); continue; }
                var sp = c.GetComponent<ServicePoint>();
                float range = sp != null ? sp.range : 3f;
                if (sp != null) Object.DestroyImmediate(sp);
                var kept = c.gameObject.AddComponent<KeptCounter>();   // (the scene is a fresh copy of the town)
                kept.shopId = id; kept.place = place; kept.range = range;
                // behind the counter (the customer's side is the counter point; the board is a metre further in)
                var stand = new GameObject("Keeper Stands").transform; stand.SetParent(c.parent, false);
                stand.localPosition = c.localPosition + new Vector3(0f, 0f, 1.8f);
                stand.localRotation = Quaternion.Euler(0f, 180f, 0f);
                kept.standAt = stand;
                EditorUtility.SetDirty(kept);
            }
        }
    }
}
