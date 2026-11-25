using System.Collections.Generic;
using Ashvale.Coast;
using Ashvale.Dialogue;
using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The lighthouse at the end of the breakwater: a round white-and-red tower you can walk into. The hall at the
    /// bottom, a spiral staircase along the wall past the oil store and the log room, and at the top the lamp room
    /// under a glass lantern, where the keeper lives with the great lamp. Click the stairs and the hero climbs all
    /// the way (or comes all the way down). The fishmen never come up here: there is no way for them to.
    /// </summary>
    public static partial class CoastBuilder
    {
        const float LhWallIn = 5.7f, LhWallT = 0.6f, LhStairR = 4.55f, LhStairW = 2.2f, LhDisc = 3.4f, LhFloorH = SaltreachMap.LighthouseStorey;
        const float LhStairStart = 215f, LhStepDeg = 12f;
        const int LhStepsPerFloor = 24, LhFloors = 4;   // hall, oil store, log room, lamp room
        public const string KeeperSpot = "lighthouse_keeper", KeeperBed = "lighthouse_keeper_bed", KeeperShop = "shop_keeper";

        static Material mLhRed;

        static void BuildLighthouse()
        {
            var g = Group("Lighthouse");
            Vector3 C = SaltreachMap.Lighthouse;
            mLhRed = Mat("Lighthouse Red", new Color(0.6f, 0.16f, 0.12f), 0.2f);
            var lamp = Mat("Lamp Flame", new Color(1f, 0.85f, 0.5f), 0.6f);
            lamp.EnableKeyword("_EMISSION"); lamp.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.45f) * 4f);

            // ---- the breakwater out to it
            Vector3 a = new Vector3(134f, 0f, 46f), b = C + new Vector3(0f, 0f, -8f);
            Vector3 mid = (a + b) * 0.5f, d = b - a;
            float bwYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Box("Breakwater", g, new Vector3(mid.x, -1.6f, mid.z), new Vector3(7f, 3.4f, d.magnitude + 4f), mStone, groundLayer, bwYaw);
            Box("Breakwater Kerb L", g, mid + Quaternion.Euler(0f, bwYaw, 0f) * new Vector3(-3.3f, 0.45f, 0f), new Vector3(0.5f, 0.9f, d.magnitude + 4f), mStone, wallLayer, bwYaw);
            Box("Breakwater Kerb R", g, mid + Quaternion.Euler(0f, bwYaw, 0f) * new Vector3(3.3f, 0.45f, 0f), new Vector3(0.5f, 0.9f, d.magnitude + 4f), mStone, wallLayer, bwYaw);

            var tower = new GameObject("Lighthouse Tower").transform; tower.SetParent(g, false); tower.position = C;
            var tl = tower.gameObject.AddComponent<TowerLevels>();
            var parts = new List<Renderer>(); var partF = new List<int>(); var partO = new List<Vector3>();
            var picks = new List<Collider>(); var pickF = new List<int>();
            System.Action<GameObject, int, Vector3> Part = (go, floor, outward) =>
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { parts.Add(r); partF.Add(floor); partO.Add(outward); }
            };
            System.Func<float, float, float, Vector3> P = (r, deg, y) => C + new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
            System.Func<float, Vector3> Out = deg => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad), 0f, Mathf.Cos(deg * Mathf.Deg2Rad));

            // ---- the rock it stands on, and the walkable apron around it
            var rock = Cyl("Lighthouse Rock", tower, C + new Vector3(0f, -3.2f, 0f), new Vector3(19f, 3.2f, 19f), mStone);
            Box("Lighthouse Apron Walk", tower, C + new Vector3(0f, -0.3f, 0f), new Vector3(17f, 0.6f, 17f), null, groundLayer).GetComponent<Renderer>().enabled = false;
            Part(Cyl("Hall Floor", tower, C + new Vector3(0f, 0.02f, 0f), new Vector3(LhWallIn * 2f, 0.02f, LhWallIn * 2f), mPlanks), 0, Vector3.zero);

            // ---- the wall: 24 segments a storey, white with a red band, the top storey glazed
            const int seg = 24;
            float segW = 2f * Mathf.PI * (LhWallIn + LhWallT / 2f) / seg * 1.04f;
            for (int f = 0; f < LhFloors; f++)
            {
                float y0 = f * LhFloorH;
                for (int i = 0; i < seg; i++)
                {
                    float deg = (i + 0.5f) * 360f / seg;
                    Vector3 o = Out(deg);
                    bool door = f == 0 && Mathf.Abs(Mathf.DeltaAngle(deg, 180f)) < 16f;
                    if (f < LhFloors - 1)
                    {
                        var m = f == 1 ? mLhRed : mPlaster;
                        if (door)
                        {
                            Part(Box("Door Lintel", tower, P(LhWallIn + LhWallT / 2f, deg, y0 + (3f + LhFloorH) / 2f), new Vector3(segW, LhFloorH - 3f, LhWallT), m, wallLayer, deg), f, o);
                            continue;
                        }
                        Part(Box("Wall", tower, P(LhWallIn + LhWallT / 2f, deg, y0 + LhFloorH / 2f), new Vector3(segW, LhFloorH, LhWallT), m, wallLayer, deg), f, o);
                        if (f > 0 && i % 6 == 2)
                            Part(Box("Window", tower, P(LhWallIn + LhWallT + 0.02f, deg, y0 + LhFloorH * 0.55f), new Vector3(0.7f, 1.6f, 0.06f), mDark, 0, deg, false), f, o);
                    }
                    else
                    {
                        // the lamp room: a stone sill, then glass between iron posts, all round
                        Part(Box("Sill", tower, P(LhWallIn + LhWallT / 2f, deg, y0 + 0.45f), new Vector3(segW, 0.9f, LhWallT), mStone, wallLayer, deg), f, o);
                        Part(Box("Glass", tower, P(LhWallIn + 0.25f, deg, y0 + 2.35f), new Vector3(segW, 2.9f, 0.08f), mGlass, 0, deg, false), f, o);
                        Part(Box("Post", tower, P(LhWallIn + 0.3f, deg + 360f / seg / 2f, y0 + 2.35f), new Vector3(0.12f, 2.9f, 0.12f), mIron, 0, deg, false), f, o);
                    }
                }
                // a dark band of stone where each storey meets the next (outside)
                if (f > 0)
                    Part(Cyl("Storey Band", tower, C + new Vector3(0f, y0, 0f), new Vector3((LhWallIn + LhWallT + 0.12f) * 2f, 0.12f, (LhWallIn + LhWallT + 0.12f) * 2f), mStone), f, Vector3.zero);
            }
            // the door frame
            foreach (float side in new[] { -1f, 1f })
                Part(Box("Door Post", tower, P(LhWallIn + LhWallT / 2f, 180f + side * 15f, 1.5f), new Vector3(0.35f, 3f, LhWallT + 0.15f), mStone, wallLayer, 180f), 0, Out(180f));

            // ---- the gallery outside the lamp room, the roof and the vane
            float topY = (LhFloors - 1) * LhFloorH;
            for (int i = 0; i < seg; i++)
            {
                float deg = (i + 0.5f) * 360f / seg;
                Part(Box("Gallery Deck", tower, P(LhWallIn + LhWallT + 0.7f, deg, topY - 0.1f), new Vector3(segW * 1.25f, 0.2f, 1.4f), mStone, 0, deg, false), LhFloors - 1, Out(deg));
                Part(Box("Gallery Rail", tower, P(LhWallIn + LhWallT + 1.35f, deg, topY + 0.95f), new Vector3(segW * 1.25f, 0.07f, 0.07f), mIron, 0, deg, false), LhFloors - 1, Out(deg));
                if (i % 2 == 0)
                    Part(Box("Gallery Post", tower, P(LhWallIn + LhWallT + 1.35f, deg, topY + 0.5f), new Vector3(0.07f, 1f, 0.07f), mIron, 0, deg, false), LhFloors - 1, Out(deg));
            }
            float roofY = topY + 3.8f;
            Part(Cyl("Roof Ring", tower, C + new Vector3(0f, roofY, 0f), new Vector3((LhWallIn + 0.9f) * 2f, 0.12f, (LhWallIn + 0.9f) * 2f), mIron), LhFloors, Vector3.zero);
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere); dome.name = "Dome"; Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.SetParent(tower, false); dome.transform.position = C + new Vector3(0f, roofY, 0f); dome.transform.localScale = new Vector3(12.4f, 5.2f, 12.4f);
            dome.GetComponent<Renderer>().sharedMaterial = mLhRed; dome.isStatic = true;
            Part(dome, LhFloors, Vector3.zero);
            Part(Cyl("Vent", tower, C + new Vector3(0f, roofY + 3f, 0f), new Vector3(0.9f, 0.6f, 0.9f), mIron), LhFloors, Vector3.zero);
            Part(Cyl("Vane", tower, C + new Vector3(0f, roofY + 4.2f, 0f), new Vector3(0.08f, 0.8f, 0.08f), mIron), LhFloors, Vector3.zero);

            // ---- floors between: the oil store and the log room (round landings inside the spiral)
            for (int f = 1; f < LhFloors - 1; f++)
                Part(Cyl("Floor " + f, tower, C + new Vector3(0f, f * LhFloorH - 0.08f, 0f), new Vector3(LhDisc * 2f, 0.08f, LhDisc * 2f), mPlanks), f, Vector3.zero);

            // ---- the lamp room floor: a ring of planks with the stairwell open where the steps come up
            float holeFrom = 320f, holeTo = 360f;
            for (int i = 0; i < 18; i++)
            {
                float deg = (i + 0.5f) * 20f;
                if (deg > holeFrom && deg < holeTo) continue;
                var plank = Box("Lamp Room Floor", tower, P((LhDisc + LhWallIn) / 2f, deg, topY - 0.1f), new Vector3(2f * Mathf.PI * ((LhDisc + LhWallIn) / 2f) / 18f * 1.08f, 0.2f, LhWallIn - LhDisc + 0.1f), mPlanks, groundLayer, deg);
                Part(plank, LhFloors - 1, Vector3.zero);
                picks.Add(plank.GetComponent<Collider>()); pickF.Add(LhFloors - 1);
            }
            var centre = Box("Lamp Room Floor (centre)", tower, C + new Vector3(0f, topY - 0.1f, 0f), new Vector3(LhDisc * 1.95f, 0.2f, LhDisc * 1.95f), mPlanks, groundLayer);
            centre.GetComponent<Renderer>().enabled = false;
            picks.Add(centre.GetComponent<Collider>()); pickF.Add(LhFloors - 1);
            Part(Cyl("Lamp Room Floor (centre, look)", tower, C + new Vector3(0f, topY - 0.02f, 0f), new Vector3(LhDisc * 2.02f, 0.02f, LhDisc * 2.02f), mPlanks), LhFloors - 1, Vector3.zero);
            foreach (float edge in new[] { holeFrom, holeTo })
                Part(Box("Stairwell Rail", tower, P((LhDisc + LhWallIn) / 2f, edge, topY + 0.5f), new Vector3(0.08f, 1f, LhWallIn - LhDisc), mWood, wallLayer, edge), LhFloors - 1, Vector3.zero);

            // ---- the spiral staircase along the wall, and the way it's climbed
            var path = new List<Vector3>();
            int steps = LhStepsPerFloor * (LhFloors - 1);
            float rise = LhFloorH / LhStepsPerFloor;
            float tread = LhStairR * LhStepDeg * Mathf.Deg2Rad * 1.06f;
            for (int k = 0; k <= steps; k++)
            {
                float deg = LhStairStart + k * LhStepDeg;
                float y = k * rise;
                path.Add(P(LhStairR, deg, y + 0.05f));
                if (k == steps) break;
                float topOfStep = (k + 1) * rise;
                int floor = Mathf.Clamp(Mathf.FloorToInt(topOfStep / LhFloorH - 0.01f), 0, LhFloors - 1);
                Part(Box("Step", tower, P(LhStairR, deg + LhStepDeg / 2f, topOfStep - (rise + 0.04f) / 2f), new Vector3(tread, rise + 0.04f, LhStairW), mStone, 0, deg + LhStepDeg / 2f, false), floor, Vector3.zero);
                if (topOfStep < 2.3f)   // the low turn of the stairs in the hall: nobody walks under it
                    Box("Stair Blocker", tower, P(LhStairR, deg + LhStepDeg / 2f, topOfStep / 2f), new Vector3(tread, topOfStep, LhStairW), null, wallLayer, deg + LhStepDeg / 2f, true).GetComponent<Renderer>().enabled = false;
            }
            var stairs = new GameObject("Spiral Stairs"); stairs.transform.SetParent(tower, false);
            var sw = stairs.AddComponent<StairWay>();
            sw.bottom = P(2.4f, LhStairStart, 0.05f);
            sw.top = P(2.3f, 340f, topY + 0.05f);
            sw.path = path.ToArray();
            sw.climbSpeed = 7f;
            var footClick = new GameObject("Stairs (click, hall)"); footClick.transform.SetParent(stairs.transform, false);
            footClick.transform.position = P(LhStairR, LhStairStart + 18f, 0.9f); footClick.transform.rotation = Quaternion.Euler(0f, LhStairStart + 18f, 0f);
            footClick.layer = interactLayer; var fc = footClick.AddComponent<BoxCollider>(); fc.size = new Vector3(3.2f, 1.8f, LhStairW + 0.4f);
            picks.Add(fc); pickF.Add(0);
            var topClick = new GameObject("Stairs (click, lamp room)"); topClick.transform.SetParent(stairs.transform, false);
            topClick.transform.position = P(LhStairR, 340f, topY - 0.3f); topClick.transform.rotation = Quaternion.Euler(0f, 340f, 0f);
            topClick.layer = interactLayer; var tc = topClick.AddComponent<BoxCollider>(); tc.size = new Vector3(3.2f, 0.9f, LhStairW + 0.4f);
            picks.Add(tc); pickF.Add(LhFloors - 1);

            // ---- the great lamp, and the keeper's beam over the sea
            var pedestal = Cyl("Lamp Pedestal", tower, C + new Vector3(0f, topY + 0.55f, 0f), new Vector3(1.4f, 0.55f, 1.4f), mIron, true);
            Part(pedestal, LhFloors - 1, Vector3.zero);
            var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere); lens.name = "Lens"; Object.DestroyImmediate(lens.GetComponent<Collider>());
            lens.transform.SetParent(tower, false); lens.transform.position = C + new Vector3(0f, topY + 1.85f, 0f); lens.transform.localScale = new Vector3(1.5f, 1.9f, 1.5f);
            lens.GetComponent<Renderer>().sharedMaterial = mGlass; Part(lens, LhFloors - 1, Vector3.zero);
            var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere); flame.name = "Lamp Flame"; Object.DestroyImmediate(flame.GetComponent<Collider>());
            flame.transform.SetParent(tower, false); flame.transform.position = C + new Vector3(0f, topY + 1.85f, 0f); flame.transform.localScale = Vector3.one * 0.6f;
            flame.GetComponent<Renderer>().sharedMaterial = lamp;
            var lampGo = new GameObject("Great Lamp"); lampGo.transform.SetParent(tower, false); lampGo.transform.position = C + new Vector3(0f, topY + 1.9f, 0f);
            var glow = lampGo.AddComponent<Light>(); glow.type = LightType.Point; glow.range = 52f; glow.intensity = 3.2f; glow.color = new Color(1f, 0.84f, 0.55f); glow.shadows = LightShadows.None;
            var pivot = new GameObject("Beam Pivot").transform; pivot.SetParent(lampGo.transform, false);
            var beamGo = new GameObject("Beam"); beamGo.transform.SetParent(pivot, false); beamGo.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            var beam = beamGo.AddComponent<Light>(); beam.type = LightType.Spot; beam.spotAngle = 16f; beam.range = 140f; beam.intensity = 9f; beam.color = new Color(1f, 0.9f, 0.7f); beam.shadows = LightShadows.None;
            var ll = lampGo.AddComponent<LighthouseLamp>(); ll.glow = glow; ll.beam = beam; ll.beamPivot = pivot; ll.flame = flame.GetComponent<Renderer>();

            // ---- what's in it: the hall, the oil store, the log room, the keeper's quarters around the lamp
            var plan = new HousePlan { name = "Lighthouse", kind = "lighthouse", label = "the lighthouse", c = C, yaw = 0f, w = 12, d = 12 };
            var bt = new Built { p = plan, t = tower };
            System.Action<int, string, float, float, float> Put = (floor, piece, r, deg, faceDeg) =>
            {
                var room = new RoomSpec { role = "lighthouse", r = new Rect(-LhWallIn, -LhWallIn, LhWallIn * 2f, LhWallIn * 2f), level = 2, y = floor * LhFloorH };
                var holder = new GameObject("Furniture F" + floor).transform; holder.SetParent(tower, false);
                bt.furn = holder;
                Vector3 local = new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, floor * LhFloorH, Mathf.Cos(deg * Mathf.Deg2Rad) * r);
                var go = Place(bt, room, piece, local, faceDeg);
                Part(go, floor, Vector3.zero);
            };
            float wallR = LhWallIn - 0.55f;
            // hall: what the keeper hauls up — oil, rope, crates
            Put(0, "SR_Barrel", wallR, 100f, 280f); Put(0, "SR_Barrel", wallR, 118f, 298f); Put(0, "SR_Barrel", wallR - 0.9f, 108f, 288f);
            Put(0, "SR_Crate", wallR - 0.1f, 70f, 250f); Put(0, "SR_Sacks", wallR - 0.2f, 140f, 320f); Put(0, "SR_CoatRack", wallR, 160f, 340f);
            Put(0, "SR_Shelf", wallR, 40f, 220f);
            // the oil store
            Put(1, "SR_Barrel", 1.4f, 30f, 210f); Put(1, "SR_Barrel", 1.4f, 90f, 270f); Put(1, "SR_Crate", 1.6f, 160f, 340f); Put(1, "SR_Sacks", 1.5f, 250f, 70f);
            // the log room: a lifetime of nights written down
            Put(2, "SR_Desk", 1.5f, 60f, 240f); Put(2, "SR_Chair", 0.7f, 60f, 60f); Put(2, "SR_Bookcase", 2.6f, 150f, 330f); Put(2, "SR_Bookcase", 2.6f, 210f, 30f); Put(2, "SR_SeaChest", 2.4f, 290f, 110f);
            // the lamp room: where he lives, all round the great lamp — the stairwell comes up in the north (320°–360°)
            //   bed (east) · kitchen (south-east) · work corner with the log desk (south-west) · books and his armchair by the west window
            Put(3, "SR_Bed", wallR - 0.5f, 90f, 270f); Put(3, "SR_Dresser", wallR - 0.1f, 62f, 242f);
            Put(3, "SR_Stove", wallR - 0.2f, 140f, 320f); Put(3, "SR_Pantry", wallR - 0.1f, 162f, 342f); Put(3, "SR_TableRound", 3.9f, 182f, 0f);
            Put(3, "SR_Desk", wallR - 0.2f, 212f, 32f); Put(3, "SR_Chair", wallR - 1.0f, 212f, 212f);
            Put(3, "SR_Bookcase", wallR - 0.1f, 240f, 60f); Put(3, "SR_Bookcase", wallR - 0.1f, 256f, 76f);
            Put(3, "SR_RockingChair", wallR - 0.6f, 286f, 106f); Put(3, "SR_Rug", 4.2f, 286f, 106f);
            Put(3, "SR_SmallBed", wallR - 0.45f, 38f, 218f);   // the spare cot (sleep here once you've met him) Put(3, "SR_CoatRack", wallR - 0.2f, 306f, 126f);

            var cot = new GameObject("Spare Cot (sleep)"); cot.transform.SetParent(tower, false);
            cot.transform.position = P(wallR - 0.45f, 38f, topY + 0.4f); cot.layer = interactLayer;
            var cotCol = cot.AddComponent<BoxCollider>(); cotCol.size = new Vector3(1.6f, 1f, 2.2f);
            cot.transform.rotation = Quaternion.Euler(0f, 218f, 0f);
            var cotSp = cot.AddComponent<ServicePoint>(); cotSp.serviceId = ServicePoint.LighthouseCot; cotSp.range = 2.4f;
            picks.Add(cotCol); pickF.Add(LhFloors - 1);

            tl.radius = LhWallIn + LhWallT + 0.2f;
            tl.floorY = new float[LhFloors]; for (int f = 0; f < LhFloors; f++) tl.floorY[f] = f * LhFloorH;
            tl.parts = parts.ToArray(); tl.partFloor = partF.ToArray(); tl.partOutward = partO.ToArray();
            tl.picks = picks.ToArray(); tl.pickFloor = pickF.ToArray();

            // ---- the keeper lives up top: by night he potters between the window, his books, the stove, the log desk and the lamp
            NpcSpot RoamSpot(string id, float r, float deg, bool reads, Vector2 stay)
            {
                var go = new GameObject("Spot " + id); go.transform.SetParent(tower, false);
                go.transform.position = P(r, deg, topY + 0.05f);
                go.transform.rotation = Quaternion.LookRotation(Out(deg));   // facing what he's doing, out toward the wall
                var sp = go.AddComponent<NpcSpot>(); sp.id = id; sp.indoors = true; sp.reads = reads; sp.stay = stay;
                return sp;
            }
            var window = RoamSpot("keeper_window", 4.3f, 20f, false, new Vector2(12f, 20f));     // looks out over the sea
            var books = RoamSpot("keeper_books", 3.7f, 248f, true, new Vector2(10f, 18f));       // takes down a book
            var chair = RoamSpot("keeper_armchair", 3.4f, 286f, true, new Vector2(20f, 35f));    // reads in his chair by the window
            var stove = RoamSpot("keeper_stove", 3.5f, 145f, false, new Vector2(12f, 22f));      // something on the stove
            var desk = RoamSpot("keeper_desk", 3.6f, 212f, false, new Vector2(15f, 28f));       // writes up the night in the log
            var lampSpot = RoamSpot("keeper_lamp", 1.5f, 330f, false, new Vector2(10f, 16f));    // trims the wick
            lampSpot.transform.rotation = Quaternion.LookRotation(-Out(330f));                  // facing the lamp
            var spot = new GameObject("Spot " + KeeperSpot); spot.transform.SetParent(tower, false);
            spot.transform.position = P(2.1f, 120f, topY + 0.05f);
            var ns = spot.AddComponent<NpcSpot>(); ns.id = KeeperSpot; ns.indoors = true;
            ns.roam = new[] { window, books, stove, desk, chair, lampSpot };   // the window first, every time he wakes

            // ...and sleeps through the day in the bed by the window (he keeps the light by night)
            var bedSpot = new GameObject("Spot " + KeeperBed); bedSpot.transform.SetParent(tower, false);
            bedSpot.transform.position = P(2.9f, 70f, topY + 0.05f);
            bedSpot.transform.rotation = Quaternion.LookRotation(Out(90f));
            var bs = bedSpot.AddComponent<NpcSpot>(); bs.id = KeeperBed; bs.indoors = true;
            var lie = new GameObject("Lie Here").transform; lie.SetParent(bedSpot.transform, false);
            lie.position = P(3.75f, 90f, topY + 0.62f);
            lie.rotation = Quaternion.LookRotation(-Out(90f));   // feet toward the room, head to the wall
            bs.lieAt = lie;
            bs.sleepMessage = "Zzz... He doesn't stir.";
            var keeper = KeeperNpc();
            var spawner = new GameObject("Residents").AddComponent<NpcSpawner>();
            spawner.transform.SetParent(root, false);
            var sso = new SerializedObject(spawner);
            var arr = sso.FindProperty("residents"); arr.arraySize = 1; arr.GetArrayElementAtIndex(0).objectReferenceValue = keeper;
            sso.FindProperty("includeDatabaseResidents").boolValue = false;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- the keeper ----------------

        const string NpcFolder = "Assets/_Game/Data/Npcs", DlgFolder = "Assets/_Game/Data/Dialogues";

        static NpcDefinition KeeperNpc()
        {
            var dlg = AssetDatabase.LoadAssetAtPath<DialogueGraph>(DlgFolder + "/dlg_keeper.asset");
            if (dlg == null) { dlg = ScriptableObject.CreateInstance<DialogueGraph>(); AssetDatabase.CreateAsset(dlg, DlgFolder + "/dlg_keeper.asset"); }
            dlg.id = "dlg_keeper";
            DialogueCondition[] firstTime = { new DialogueCondition { kind = ConditionKind.FlagNotSet, key = "met_keeper" } };
            DialogueEffect[] met = { new DialogueEffect { kind = EffectKind.SetFlag, key = "met_keeper", value = 1 } };
            DialogueCondition[] QS(string q, Quests.QuestState st) => new[] { new DialogueCondition { kind = ConditionKind.QuestState, key = q, value = (int)st } };
            DialogueEffect Fx(EffectKind k, string key) => new DialogueEffect { kind = k, key = key, value = 0 };
            DialogueCondition[] Fl(string flag, bool set) => new[] { new DialogueCondition { kind = set ? ConditionKind.FlagSet : ConditionKind.FlagNotSet, key = flag } };
            DialogueCondition[] And(DialogueCondition[] a1, DialogueCondition[] a2) { var l = new System.Collections.Generic.List<DialogueCondition>(a1); l.AddRange(a2); return l.ToArray(); }
            DialogueChoice C(string text, string next, DialogueCondition[] when = null, params DialogueEffect[] fx) => new DialogueChoice { text = text, next = next, conditions = when, effects = fx };
            string tide = CoastManager.TideQuest, fish = CoastManager.FishQuest;
            // the window comes first: until he has shown you, every talk leads there
            var show = C("Show me what you mean.", "", QS(tide, Quests.QuestState.Unavailable), Fx(EffectKind.PlayCutscene, Cinematics.StoryCutscenes.KeeperWindow));
            var ask = new[]
            {
                show,
                C("What happened to Saltreach?", "what"),
                C("Do they ever come up here?", "safe"),
                C("Why do you stay?", "why"),
                C("I'll leave you to your light.", ""),
            };
            dlg.nodes = new[]
            {
                // turn-ins first
                new DialogueNode { id = "fish_done", entry = true, entryConditions = QS(fish, Quests.QuestState.Complete), onEnter = new[] { Fx(EffectKind.CompleteQuest, fish) },
                    line = "Thirty! Herring, mackerel, an eel that bit me... I'll salt the lot. I'll eat like a harbourmaster till spring. Mark my words — the weather's turning. When the rain comes in off the sea, so do more of them. Want a sou'wester? I've a spare or two, for a price.", choices = ask },
                new DialogueNode { id = "tide_done", entry = true, entryConditions = QS(tide, Quests.QuestState.Complete), onEnter = new[] { Fx(EffectKind.CompleteQuest, tide) },
                    line = "You've seen them in the black hours, then. Bigger. Meaner. Tricks. So I'm not mad. Ha! ...Good. Then you'll understand why I don't go down there.",
                    choices = new[] { C("What now?", "fish_job") } },
                // he asked, you said "later": the job is still there
                new DialogueNode { id = "fish_ask", entry = true, entryConditions = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(QS(tide, Quests.QuestState.TurnedIn), QS(fish, Quests.QuestState.Unavailable))),
                    line = "Still hungry up here. Thirty fish, any kind, raw — have you thought about it?",
                    choices = new[] { C("Thirty fish. I'll bring them.", "", null, Fx(EffectKind.StartQuest, fish)), C("Not yet.", "") } },
                new DialogueNode { id = "fish_job",
                    line = "Now? Now I'm hungry. I can't leave the lamp, and the pier's no place for an old man after dark. Bring me fish — thirty of them, any kind, raw — and I'll keep you in oil and good advice.",
                    choices = new[] { C("Thirty fish. I'll bring them.", "", null, Fx(EffectKind.StartQuest, fish)), C("Later.", "") } },
                // ---- the lamp, the night in town, the walk home, the ship (latest first)
                new DialogueNode { id = "ship_here", entry = true, entryConditions = Fl(Chapter3Story.ShipHere, true),
                    line = "So she came. A real ship, at my quay. ...Go with them. Don't argue — someone has to keep the light, and it isn't going to be you. I'll be at the window when you sail.", choices = ask },
                new DialogueNode { id = "homeward_on", entry = true, entryConditions = And(Fl(Chapter3Story.Homeward, true), Fl(Chapter3Story.Home, false)),
                    line = "Keep them off me, {lad}! Not far now — not far!", choices = new[] { C("I'm right here.", "") } },
                new DialogueNode { id = "home_done", entry = true, entryConditions = Fl(Chapter3Story.Home, true),
                    line = "Never again. Not for all the fish in the sea. ...Still. What a night, eh? What a sea. Keep an eye out at dawn — a light like ours, somebody's bound to see it.", choices = ask },
                new DialogueNode { id = "stay", entry = true, entryConditions = And(Fl(Chapter3Story.NightDone, true), Fl(Chapter3Story.Homeward, false)),
                    line = "Morning, and we're both still here! I'd like to stay a little longer. Sun on my face, water I can hear. Don't rush me.",
                    choices = new[] { C("It'll be dark soon enough — that's no good.", "stay2"), C("All right. Stay a while.", "") } },
                new DialogueNode { id = "stay2",
                    line = "I know, I know. Let me stay a while. Just a while longer. I'll go in good time, you'll see.", choices = new[] { C("...All right.", "") } },
                new DialogueNode { id = "camp", entry = true, entryConditions = And(Fl(Chapter3Story.AtCamp, true), Fl(Chapter3Story.NightDone, false)),
                    line = "Listen to that fountain. A year I've heard nothing but wind and the lamp ticking. ...Mind the dark tonight. They know I'm down here — I can feel it.", choices = ask },
                new DialogueNode { id = "walking", entry = true, entryConditions = And(Fl(Chapter3Story.Walking, true), Fl(Chapter3Story.AtCamp, false)),
                    line = "Don't rush me! These legs have climbed those stairs every night for forty years. We'll get there. Before dark, mind — before dark.", choices = new[] { C("Take your time.", "") } },
                new DialogueNode { id = "shore_on", entry = true, entryConditions = And(QS(Chapter3Story.ShoreQuest, Quests.QuestState.Active), Fl(Chapter3Story.Walking, false)),
                    line = "First light, then. I'll come down myself — slowly — and walk to your camp in the square. Meet me on the way if you like.", choices = ask },
                new DialogueNode { id = "shore_ask", entry = true, entryConditions = And(Fl(LighthouseLamp.LitFlag, true), QS(Chapter3Story.ShoreQuest, Quests.QuestState.Unavailable)),
                    line = "She burns. Look at her. ...I've a fancy, now she's lit. I haven't set foot in the town in a year. I'd like to sit by your fire in the square, drink from the fountain, sleep one night under the sky. Will you walk me down? I'd leave at first light — and I'm slow. It'd take me all day.",
                    choices = new[] { C("I'll walk with you.", "", null, Fx(EffectKind.StartQuest, Chapter3Story.ShoreQuest)), C("Not yet.", "") } },
                new DialogueNode { id = "oil_done", entry = true, entryConditions = QS(Chapter3Story.OilQuest, Quests.QuestState.Complete), onEnter = new[] { Fx(EffectKind.CompleteQuest, Chapter3Story.OilQuest) },
                    line = "Twenty flasks! She'll drink every drop. Come — let's light her.",
                    choices = new[] { C("Light it.", "", null, Fx(EffectKind.PlayCutscene, Cinematics.StoryCutscenes.LampLit)) } },
                new DialogueNode { id = "light_wait", entry = true, entryConditions = And(QS(Chapter3Story.OilQuest, Quests.QuestState.TurnedIn), Fl(LighthouseLamp.LitFlag, false)),
                    line = "The oil's in. All she needs is a match.", choices = new[] { C("Light it.", "", null, Fx(EffectKind.PlayCutscene, Cinematics.StoryCutscenes.LampLit)), C("Later.", "") } },
                new DialogueNode { id = "oil_on", entry = true, entryConditions = QS(Chapter3Story.OilQuest, Quests.QuestState.Active),
                    line = "Twenty flasks of oil. The chandlery, the warehouses, every lamp in every house — she drinks like a sailor.", choices = ask },
                new DialogueNode { id = "parts_done", entry = true, entryConditions = QS(Chapter3Story.PartsQuest, Quests.QuestState.Complete), onEnter = new[] { Fx(EffectKind.CompleteQuest, Chapter3Story.PartsQuest) },
                    line = "All five! The prism — the burner — and the clockwork, look at it! Come here, help me fit them. Hold this. No, the other way.",
                    choices = new[] { C("Let's mend it.", "", null, Fx(EffectKind.PlayCutscene, Cinematics.StoryCutscenes.LampRepair)) } },
                new DialogueNode { id = "repair_wait", entry = true, entryConditions = And(QS(Chapter3Story.PartsQuest, Quests.QuestState.TurnedIn), QS(Chapter3Story.OilQuest, Quests.QuestState.Unavailable)),
                    line = "The parts are all here. Shall we fit them?", choices = new[] { C("Let's mend it.", "", null, Fx(EffectKind.PlayCutscene, Cinematics.StoryCutscenes.LampRepair)), C("Later.", "") } },
                new DialogueNode { id = "parts_on", entry = true, entryConditions = QS(Chapter3Story.PartsQuest, Quests.QuestState.Active),
                    line = "A prism, a burner, a chimney glass, a reflector and the clockwork. Five pieces. Look at my map — I've circled the houses. People took things home when the light went dim.", choices = ask },
                new DialogueNode { id = "lamp_idea", entry = true, entryConditions = And(QS(fish, Quests.QuestState.TurnedIn), QS(Chapter3Story.PartsQuest, Quests.QuestState.Unavailable)),
                    line = "I've been thinking. Up here, with a full belly, a man thinks. That lamp — she's half blind. The prism cracked years back, the burner's gone, the clockwork's seized. If she burned properly, a passing ship would see her and put in. A ship, {lad}. Five parts — and I know where folk took them. Here, I'll draw you a map.",
                    choices = new[] { C("I'll find them.", "", null, Fx(EffectKind.StartQuest, Chapter3Story.PartsQuest), new DialogueEffect { kind = EffectKind.GiveItem, key = UI.SketchMap.ItemId, value = 1 }), C("Later.", "") } },
                // the first meeting, and coming back before he has shown you
                new DialogueNode { id = "first", entry = true, entryConditions = firstTime, onEnter = met,
                    line = "Footsteps on my stairs — and two legs, not six. Well, well. Tobias Wren. I keep the light. Somebody has to. ...You don't know, do you? What comes out at night.", choices = ask },
                new DialogueNode { id = "not_shown", entry = true, entryConditions = QS(tide, Quests.QuestState.Unavailable),
                    line = "You came back. Good. Come to the window — there's something you need to see before you go walking about after dark.", choices = ask },
                new DialogueNode { id = "tide_on", entry = true, entryConditions = QS(tide, Quests.QuestState.Active),
                    line = "Five at dusk. Three in the dead of night, when it's black as tar. Then come and tell me I'm not mad.", choices = ask },
                new DialogueNode { id = "fish_on", entry = true, entryConditions = QS(fish, Quests.QuestState.Active),
                    line = "Thirty fish, raw, any kind. My stomach's talking louder than the sea.", choices = ask },
                new DialogueNode { id = "again", entry = true,
                    line = "Back up all those stairs? Mind the lamp, it bites. What is it?", choices = ask },
                new DialogueNode { id = "what",
                    line = "The sea came up into them. Not the water — something in it. The night the sky over the hills tore open, violet as a bruise, half the town walked into the surf. The rest crawl back out of it at dusk.", choices = ask },
                new DialogueNode { id = "safe",
                    line = "Never. Four floors of stairs, and they hate the light. Fish don't climb. You can sleep on my spare cot if you like — safest bed in Saltreach.", choices = ask },
                new DialogueNode { id = "why",
                    line = "Ships still pass, far out. If the light goes dark they'll run onto the Teeth. So I light it every dusk, and I write down every night in the log. Forty years. Not stopping now.", choices = ask },
            };
            EditorUtility.SetDirty(dlg);

            string path = NpcFolder + "/npc_keeper.asset";
            var n = AssetDatabase.LoadAssetAtPath<NpcDefinition>(path);
            if (n == null) { n = ScriptableObject.CreateInstance<NpcDefinition>(); AssetDatabase.CreateAsset(n, path); }
            n.id = "npc_keeper"; n.displayName = "Tobias Wren"; n.title = "the lighthouse keeper";
            n.personality = "Half mad, kind, talks to his lamp. Keeps a log of every night. The last man in Saltreach.";
            n.bodyColor = new Color(0.25f, 0.3f, 0.4f); n.height = 0.95f; n.dialogue = dlg; n.runsService = KeeperShop;   // trades: rain gear, oil; buys your odds and ends
            // awake from dusk until sunrise (the coast day: CoastTime), asleep through the day
            n.schedule = new[]
            {
                new ScheduleEntry { startHour = 0f, spot = KeeperSpot, activity = "tending the lamp" },
                new ScheduleEntry { startHour = CoastTime.DayStart, spot = KeeperBed, activity = "asleep" },
                new ScheduleEntry { startHour = CoastTime.DuskStart, spot = KeeperSpot, activity = "tending the lamp" },
            };
            n.appearsWithFlag = ""; n.goneWithFlag = "";
            EditorUtility.SetDirty(n);
            AssetDatabase.SaveAssets();
            return n;
        }
    }
}
