using System.Collections.Generic;
using Ashvale.Wildwood;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// What stands in Chapter VII's four forest regions since the rebuild of 2026-11-10: the old content moved onto the
    /// hills (patrols, animals, campfires, hiding places, huts, the road and its carts, the fen's fire, the hidden door
    /// and Varek's clearing), spread over the bigger ground. The tasks' own pieces are in WildwoodBuilder.Tasks.cs.
    /// </summary>
    public static partial class WildwoodBuilder
    {
        static Vector2 XZ(float x, float z) => new Vector2(x, z);

        /// <summary>Each region's hidden campfires (the save spots), hiding places and huts. Local x, z.
        /// The first six hiding places and the first hut of a region keep the ids the old layout gave them.</summary>
        static readonly Vector2[][] HillFires =
        {
            new[] { XZ(-150f, -268f), XZ(188f, -250f), XZ(-288f, -38f), XZ(226f, 44f), XZ(-120f, 268f), XZ(210f, 300f) },
            new[] { XZ(-200f, -262f), XZ(232f, -150f), XZ(-262f, -10f), XZ(170f, 60f), XZ(-110f, 282f), XZ(150f, 290f) },
            new[] { XZ(-250f, -282f), XZ(246f, -276f), XZ(-292f, 210f), XZ(250f, 236f) },
            new[] { XZ(-190f, -262f), XZ(188f, -80f), XZ(-290f, 30f), XZ(60f, 60f), XZ(280f, 190f), XZ(-130f, 190f) },
        };
        static readonly Vector2[][] HillHides =
        {
            new[] { XZ(-120f, -230f), XZ(-150f, 52f), XZ(90f, -250f), XZ(280f, -230f), XZ(-300f, -110f), XZ(-20f, -80f), XZ(150f, -60f), XZ(300f, 20f), XZ(-250f, 120f), XZ(120f, 110f), XZ(-200f, 260f), XZ(200f, 250f) },
            new[] { XZ(-110f, -260f), XZ(110f, -280f), XZ(-280f, -160f), XZ(270f, -230f), XZ(-150f, -20f), XZ(120f, -20f), XZ(290f, -20f), XZ(-300f, 100f), XZ(90f, 110f), XZ(-90f, 110f), XZ(-220f, 250f), XZ(230f, 260f) },
            new[] { XZ(-110f, -280f), XZ(170f, -160f), XZ(-290f, -230f), XZ(290f, -120f), XZ(-90f, -60f), XZ(210f, -64f), XZ(-250f, 250f), XZ(170f, 260f), XZ(-60f, 290f), XZ(300f, 300f) },
            new[] { XZ(-130f, -270f), XZ(140f, -280f), XZ(-290f, -220f), XZ(300f, -100f), XZ(-110f, -60f), XZ(120f, -20f), XZ(-300f, 60f), XZ(300f, 20f), XZ(-80f, 100f), XZ(100f, 190f), XZ(-260f, 190f), XZ(250f, 200f) },
        };
        /// <summary>Huts: x, z, yaw, and which stash (<see cref="HutLoot"/>'s index + 1).</summary>
        static readonly Vector4[][] HillHuts =
        {
            new[] { new Vector4(WildwoodMap.RopeHut.x, WildwoodMap.RopeHut.y, 47f, 1f), new Vector4(206f, -44f, 200f, 5f), new Vector4(-230f, 262f, 120f, 9f) },
            new[] { new Vector4(-152f, -190f, 94f, 2f), new Vector4(204f, 118f, 250f, 6f), new Vector4(-250f, 250f, 30f, 10f) },
            new[] { new Vector4(-150f, -252f, 141f, 3f), new Vector4(-230f, 266f, 60f, 7f) },
            new[] { new Vector4(-142f, -62f, 188f, 4f), new Vector4(190f, -250f, 300f, 8f), new Vector4(-240f, 110f, 20f, 11f) },
        };
        static readonly string[] HutIds = { "", "hut_r1", "hut_r2", "hut_r3", "hut_r4", "hut_r1b", "hut_r2b", "hut_r3b", "hut_r4b", "hut_r1c", "hut_r2c", "hut_r4c" };

        /// <summary>Before the terrain is shaped: level ground for whatever needs it, and spots kept clear of trees.</summary>
        static void HillPlan(int index, WildwoodMap.Shape s, List<Vector4> clear)
        {
            foreach (var f in HillFires[index - 1]) { s.Pad(f.x, f.y, 4f); clear.Add(new Vector4(f.x, f.y, 5f, 0f)); }
            foreach (var h in HillHides[index - 1]) { s.Pad(h.x, h.y, 3.5f); clear.Add(new Vector4(h.x, h.y, 4f, 0f)); }
            foreach (var h in HillHuts[index - 1]) { s.Pad(h.x, h.y, 7f); clear.Add(new Vector4(h.x, h.y, 8f, 0f)); }
            switch (index)
            {
                case WildwoodStory.Road:
                    s.Pad(WildwoodMap.Crossroads.x + 22f, WildwoodMap.Crossroads.y + 7f, 9f);   // the watch's post and the poster
                    clear.Add(new Vector4(WildwoodMap.Crossroads.x + 22f, WildwoodMap.Crossroads.y + 7f, 10f, 0f));
                    clear.Add(new Vector4(WildwoodMap.BridgePost.x, WildwoodMap.BridgePost.y, 12f, 0f));
                    break;
                case WildwoodStory.Pines:
                    clear.Add(new Vector4(WildwoodMap.PlankCamp.x, WildwoodMap.PlankCamp.y, 11f, 0f));
                    clear.Add(new Vector4(WildwoodMap.BigCamp.x, WildwoodMap.BigCamp.y, 15f, 0f));
                    break;
                case WildwoodStory.Marsh:
                    s.Pad(WildwoodMap.FireCamp.x, WildwoodMap.FireCamp.y, 7f);
                    clear.Add(new Vector4(WildwoodMap.FireCamp.x, WildwoodMap.FireCamp.y, 7f, 0f));
                    clear.Add(new Vector4(WildwoodMap.EelHut.x, WildwoodMap.EelHut.y, 11f, 0f));   // (her house, 10 x 8 m)
                    break;
                case WildwoodStory.OldForest:
                    clear.Add(new Vector4(WildwoodMap.VarekClearing.x, WildwoodMap.VarekClearing.y, 26f, 0f));
                    break;
            }
        }

        /// <summary>A path's points every few metres, on the ground (carts and walkers follow the hills).</summary>
        static Vector3[] OnGround(WildwoodMap.Shape s, float step, params Vector2[] line)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i + 1 < line.Length; i++)
            {
                float len = (line[i + 1] - line[i]).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len / step));
                for (int k = 0; k < n; k++) { var q = Vector2.Lerp(line[i], line[i + 1], k / (float)n); pts.Add(G(s, q)); }
            }
            pts.Add(G(s, line[line.Length - 1]));
            return pts.ToArray();
        }

        static Vector3[] Route(WildwoodMap.Shape s, params Vector2[] pts) => System.Array.ConvertAll(pts, q => G(s, q));

        /// <summary>After the terrain: the region's places, on the ground.</summary>
        static void HillContent(int index, Transform t, WildwoodMap.Shape s, WildwoodRegion region, List<Vector4> clear)
        {
            // the hidden campfires (save at 0–1 stars), the hiding places, the huts
            var fires = HillFires[index - 1];
            for (int i = 0; i < fires.Length; i++) Campfire(t, G(s, fires[i]), index * 10 + i + 1);
            var hides = HillHides[index - 1];
            for (int i = 0; i < hides.Length; i++)
            {
                var kind = index == WildwoodStory.Road && i == 1 ? HidingPlace.Kind.OverturnedCart : i % 2 == 0 ? HidingPlace.Kind.UnderRock : HidingPlace.Kind.HollowTree;
                HidingSpot(t, G(s, hides[i]), "r" + index + "_" + i, kind);
            }
            foreach (var h in HillHuts[index - 1]) Hut(t, G(s, h.x, h.y), h.z, HutIds[(int)h.w], (int)h.w);

            switch (index)
            {
                case WildwoodStory.Road: RoadPlaces(t, s); break;
                case WildwoodStory.Pines: PinesPlaces(t, s); break;
                case WildwoodStory.Marsh: FenPlaces(t, s, clear); break;
                case WildwoodStory.OldForest: OldWoodPlaces(t, s); break;
            }
            Forage(index, t, s, clear);
            Supplies(index, t, s);
            HillTasks(index, t, s, region);
            Crowd(index, t, s);   // the hunt, everywhere: up to 60 people a region (WildwoodBuilder.Crowd)
        }

        // ----------------------------------------------------------------- 1: the river and the great road

        static void RoadPlaces(Transform t, WildwoodMap.Shape s)
        {
            Vector2 x = WildwoodMap.Crossroads, post = WildwoodMap.BridgePost, bridge = WildwoodMap.Bridge;
            // the crossroads: the watch's post, the wanted poster, the signpost; a culvert under the road to the west
            Solid(Kit("FK_GuardPost", t, G(s, x.x + 26f, x.y + 9f), 200f, 1f), new Vector3(3.4f, 2.4f, 2.4f));
            Solid(Kit("FK_Poster", t, G(s, x.x + 18f, x.y + 8f), 190f, 1f), new Vector3(1.6f, 2f, 0.3f));
            Kit("FK_Signpost", t, G(s, x.x - 4f, x.y - 6f), 30f, 1f);
            Kit("FK_Culvert", t, G(s, -130f, 48f, -0.6f), 8f, 1f);
            for (int k = 0; k < 6; k++) Kit("FK_Fence", t, G(s, -300f + k * 3.1f, 36f), 6f, 1f);
            for (int k = 0; k < 5; k++) Kit("FK_Fence", t, G(s, 150f + k * 3.1f, 262f), 12f, 1f);
            // the bridge over the Cleft: the kit's bridge (10 m, stretched to the Cleft's lips), a deck to walk on
            Vector3 a = G(s, 39.3f, bridge.y - 6.2f), b = G(s, 40.9f, bridge.y + 6.2f);
            var span = Kit("FK_Bridge", t, (a + b) * 0.5f + Vector3.down * 0.85f, Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, 1f);
            if (span != null) span.transform.localScale = new Vector3(1f, 1f, 1.3f);
            var deck = BuilderUtil.Shape(PrimitiveType.Cube, "Bridge Deck", t, (a + b) * 0.5f + Vector3.down * 0.15f, new Vector3(3.6f, 0.3f, (b - a).magnitude + 1.5f), null, true, Quaternion.LookRotation(b - a), true);
            deck.GetComponent<Renderer>().enabled = false; deck.layer = groundLayer; deck.isStatic = true;
            // (no unseen walls along its rails: they stood on the Wall layer from the boards' level up, so nobody off the
            // bridge had a line of sight to a man on it and no archer ever loosed at him: the user, 2026-11-10. What keeps
            // anyone from stepping off its sides onto the Cleft's banks, and so round the bar at its north end, is a strip of
            // "not walkable" along each side instead: no collider, nothing in an arrow's or an eye's way.)
            foreach (float side in new[] { -3.5f, 3.5f })
            {
                var strip = new GameObject("No Walking bridge side").AddComponent<Unity.AI.Navigation.NavMeshModifierVolume>();
                strip.gameObject.layer = groundLayer;   // (a surface skips modifier volumes whose layer isn't in its mask)
                strip.transform.SetParent(t, false);
                strip.transform.localPosition = (a + b) * 0.5f + Quaternion.LookRotation(b - a) * new Vector3(side, 0f, 0f);
                strip.transform.localRotation = Quaternion.LookRotation(b - a);
                strip.size = new Vector3(3.2f, 8f, (b - a).magnitude + 5f); strip.center = Vector3.zero;
                strip.area = 1;   // Not Walkable
            }
            // the post at the bridge's south end: its hut, two wardens who stand there day and night
            Solid(Kit("FK_GuardPost", t, G(s, post.x + 7f, post.y - 3f), 270f, 1f), new Vector3(3.4f, 2.4f, 2.4f));
            Solid(Kit("FK_Poster", t, G(s, post.x - 5f, post.y - 2f), 150f, 1f), new Vector3(1.6f, 2f, 0.3f));
            Patrol(t, new[] { HunterKind.Guard }, true, false, G(s, post.x - 1.8f, post.y + 4f), G(s, post.x - 2.2f, post.y - 6f));
            Patrol(t, new[] { HunterKind.Guard }, true, false, G(s, post.x + 2.6f, post.y + 4f), G(s, post.x + 2.2f, post.y - 6f));
            // the watch at the crossroads, a pair walking the road, wardens on the far side, the villages' volunteers by day
            Patrol(t, new[] { HunterKind.Guard }, true, false, G(s, x.x + 22f, x.y + 5f), G(s, x.x, x.y));
            Patrol(t, new[] { HunterKind.Guard, HunterKind.Guard }, false, false, Route(s, XZ(-280f, 30f), XZ(-200f, 40f), XZ(-62f, 70f), XZ(18f, 116f), XZ(-62f, 70f), XZ(-200f, 40f)));
            Patrol(t, new[] { HunterKind.Guard, HunterKind.Guard }, false, false, Route(s, XZ(60f, 212f), XZ(120f, 242f), XZ(260f, 262f), XZ(120f, 242f)));
            Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer }, false, true, Route(s, XZ(30f, -250f), XZ(120f, -210f), XZ(40f, -190f), XZ(-60f, -230f)));
            Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer }, false, true, Route(s, XZ(-260f, -70f), XZ(-160f, -40f), XZ(-90f, -90f), XZ(-200f, -110f)));
            Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer, HunterKind.Volunteer }, false, true, Route(s, XZ(160f, -80f), XZ(260f, -40f), XZ(200f, 60f), XZ(110f, 20f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(-120f, 120f), XZ(-240f, 110f), XZ(-180f, 150f), XZ(-60f, 140f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(-80f, 262f), XZ(40f, 290f), XZ(180f, 300f)));
            // the great road's traffic: two carts between the west and the bridge's post, travellers on foot by day
            var road = OnGround(s, 8f, XZ(-340f, 23f), XZ(-200f, 40f), XZ(x.x, x.y), XZ(20f, 120f), XZ(post.x - 1f, post.y - 14f));
            Cart(t, road, 0.15f, false); Cart(t, road, 0.7f, true);
            Patrol(t, new[] { HunterKind.Traveller }, false, true, Route(s, XZ(-330f, 25f), XZ(-200f, 41.5f), XZ(x.x, x.y + 1.5f), XZ(18f, 118f), XZ(x.x, x.y + 1.5f), XZ(-200f, 41.5f)));
            Patrol(t, new[] { HunterKind.Traveller, HunterKind.Traveller }, false, true, Route(s, XZ(18f, 114f), XZ(x.x, x.y - 1.5f), XZ(-200f, 38.5f), XZ(-330f, 21f), XZ(-200f, 38.5f), XZ(x.x, x.y - 1.5f)));
            // animals: boars in the east, wolves by night in the west and north
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(250f, -200f), XZ(300f, -260f), XZ(210f, -280f)));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(250f, 100f), XZ(300f, 140f), XZ(220f, 150f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(-260f, 80f), XZ(-300f, 150f), XZ(-220f, 140f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(240f, 300f), XZ(300f, 240f), XZ(180f, 320f)));
            // deer (2026-11-10): a herd that waters at its ford on the Alder, another in the south-west
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(230f, -175f), XZ(258f, -150f), XZ(195f, -160f)));
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(-185f, -112f), XZ(-150f, -120f), XZ(-230f, -100f)));   // (its first point, (-200, -160), could not be reached from the others: moved, 2026-11-13)
        }

        // ----------------------------------------------------------------- 2: the pinewood

        static void PinesPlaces(Transform t, WildwoodMap.Shape s)
        {
            // the woodcutters' camps: their folk are out by day and shout for the hunters if they see him
            foreach (var camp in new[] { WildwoodMap.PlankCamp, WildwoodMap.BigCamp })
            {
                WoodcutterCamp(t, G(s, camp));
                Patrol(t, new[] { HunterKind.Traveller }, true, true, G(s, camp.x + 1.6f, camp.y + 1.6f), G(s, camp.x + 4f, camp.y + 2f));
            }
            Solid(Kit("FK_Tent", t, G(s, WildwoodMap.BigCamp.x + 8f, WildwoodMap.BigCamp.y - 5f), 40f, 1f), new Vector3(2.2f, 1.4f, 2.6f));
            Solid(Kit("FK_LogPile", t, G(s, WildwoodMap.BigCamp.x - 9f, WildwoodMap.BigCamp.y + 4f), 10f, 1.2f), new Vector3(2.6f, 1.3f, 3.1f));
            Patrol(t, new[] { HunterKind.Traveller }, true, true, G(s, WildwoodMap.BigCamp.x - 6f, WildwoodMap.BigCamp.y + 2f), G(s, WildwoodMap.BigCamp.x - 9f, WildwoodMap.BigCamp.y + 4f));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Adventurer }, false, false, Route(s, XZ(-160f, -250f), XZ(-60f, -180f), XZ(-170f, -140f), XZ(-260f, -200f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, Route(s, XZ(110f, -130f), XZ(230f, -110f), XZ(190f, -230f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(-120f, -10f), XZ(-60f, 70f), XZ(-190f, 110f), XZ(-260f, 30f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(90f, 20f), XZ(180f, 100f), XZ(70f, 130f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(-60f, 260f), XZ(80f, 280f), XZ(0f, 310f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, Route(s, XZ(-180f, 250f), XZ(-60f, 300f), XZ(-250f, 300f)));
            Animals(t, new[] { HunterKind.Bear }, true, false, G(s, WildwoodMap.BearDen));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(250f, -260f), XZ(300f, -190f), XZ(210f, -200f)));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(-280f, 60f), XZ(-300f, 130f), XZ(-230f, 120f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(-260f, -112f), XZ(-300f, -150f), XZ(-210f, -128f)));   // (south of Splitrock, all of it: the old line crossed the ravine, and a wolf asking the way over searched the whole region's NavMesh, 2026-11-13)
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(240f, 240f), XZ(300f, 290f), XZ(200f, 300f)));
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(-190f, 10f), XZ(-240f, -20f), XZ(-170f, -40f)));   // deer in the hive meadow's south
            // along the trail he walks (2026-11-12, the user: "I walked the pine forest and met not one person or creature":
            // the parties above keep to the flanks, and the trail's first 450 m had nobody within a hundred metres)
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(-70f, -285f), XZ(30f, -245f), XZ(-25f, -185f), XZ(45f, -130f), XZ(-25f, -185f), XZ(30f, -245f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(-90f, -115f), XZ(10f, -105f), XZ(95f, -150f)));
            Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer }, false, true, Route(s, XZ(35f, -300f), XZ(85f, -250f), XZ(25f, -215f)));   // cutters' lads fetching wood, by day
            Patrol(t, new[] { HunterKind.Traveller, HunterKind.Traveller }, false, true, Route(s, XZ(20f, -230f), XZ(80f, -215f), XZ(WildwoodMap.PlankCamp.x - 8f, WildwoodMap.PlankCamp.y), XZ(80f, -215f)));   // woodcutters on the camp's track
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Adventurer }, false, false, Route(s, XZ(-10f, -35f), XZ(-30f, 25f), XZ(10f, 95f), XZ(-30f, 25f)));   // on the trail north of Splitrock
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, Route(s, XZ(60f, -40f), XZ(120f, 10f), XZ(40f, 40f)));
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(55f, -275f), XZ(100f, -300f), XZ(70f, -235f)));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(-75f, -215f), XZ(-110f, -260f), XZ(-45f, -250f)));
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(-70f, 60f), XZ(-110f, 100f), XZ(-50f, 110f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(50f, -170f), XZ(-40f, -150f), XZ(20f, -200f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(-60f, 30f), XZ(40f, 70f), XZ(-20f, 110f)));
        }

        // ----------------------------------------------------------------- 3: the fen

        static void FenPlaces(Transform t, WildwoodMap.Shape s, List<Vector4> clear)
        {
            // every pool: lilies on it, cattails and reeds at its edge (the mere too, more of them)
            var rng = new System.Random(3301);
            foreach (var p in s.ponds)
            {
                int n = p.island > 0f ? 14 : 3;
                for (int i = 0; i < n; i++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = p.island > 0f ? p.island + 6f + (float)rng.NextDouble() * (p.radius - p.island - 10f) : (float)rng.NextDouble() * p.radius * 0.6f;
                    Kit("FK_Lilypads", t, new Vector3(p.at.x + Mathf.Cos(a) * r, p.water + 0.01f, p.at.y + Mathf.Sin(a) * r), i * 40f, 1f);
                    float e = (float)rng.NextDouble() * Mathf.PI * 2f;
                    Kit(i % 2 == 0 ? "FK_Cattails" : "FK_Reeds", t, G(s, p.at.x + Mathf.Cos(e) * (p.radius + 0.6f), p.at.y + Mathf.Sin(e) * (p.radius + 0.6f)), i * 70f, 1f);
                }
            }
            FenFireCampAt(t, s);
            FenBandTrees(t, s, clear);
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(-90f, -250f), XZ(60f, -190f), XZ(180f, -280f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(220f, -60f), XZ(280f, 40f), XZ(200f, 120f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(-40f, 230f), XZ(120f, 260f), XZ(40f, 310f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, Route(s, XZ(-250f, -200f), XZ(-300f, -40f), XZ(-280f, -260f)));
            // adders on the mere's island and in the reeds, spiders in the west
            Vector2 isle = WildwoodMap.SnakeIsland;
            foreach (var sp in new[] { XZ(isle.x + 6f, isle.y + 4f), XZ(isle.x - 8f, isle.y - 3f), XZ(isle.x + 1f, isle.y - 10f), XZ(180f, -120f), XZ(-60f, -200f), XZ(250f, 180f), XZ(-200f, 200f) })
                Animals(t, new[] { HunterKind.Snake }, true, false, G(s, sp));
            Animals(t, new[] { HunterKind.Spider, HunterKind.Spider, HunterKind.Spider }, false, false, Route(s, XZ(-280f, 60f), XZ(-300f, 130f), XZ(-240f, 120f)));
            Animals(t, new[] { HunterKind.Spider, HunterKind.Spider }, false, false, Route(s, XZ(280f, -220f), XZ(310f, -160f)));
            // along the way he walks (2026-11-12, the same look as the pinewood's: from the fire camp on, nobody came
            // within 70 m of the path). South of the bog and north of it only: the bog's belt keeps its own silence, the
            // ground takes whoever walks it
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(45f, -125f), XZ(62f, -62f), XZ(-50f, -55f), XZ(-72f, -120f)));   // round the camp and the reeds north of it
            Patrol(t, new[] { HunterKind.Traveller, HunterKind.Traveller }, false, true, Route(s, XZ(40f, -268f), XZ(100f, -240f), XZ(62f, -212f)));   // fen folk on the hut's track, by day
            Patrol(t, new[] { HunterKind.Volunteer, HunterKind.Volunteer }, false, true, Route(s, XZ(-40f, -290f), XZ(-70f, -232f), XZ(-12f, -240f)));   // reed cutters
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(22f, 205f), XZ(110f, 215f), XZ(92f, 300f), XZ(32f, 282f)));   // on the firm ground past the bog
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(-90f, -170f), XZ(-120f, -112f), XZ(-72f, -92f)));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(92f, -62f), XZ(140f, -92f), XZ(112f, -48f)));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(120f, 200f), XZ(160f, 250f), XZ(112f, 280f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(-70f, -100f), XZ(50f, -95f), XZ(0f, -55f)));
        }

        /// <summary>The fen fire: the night party's camp on the way north, and the fire's band across the firm ground
        /// between the camp and the bog (<see cref="FenFire"/>; the wind from the south).</summary>
        static void FenFireCampAt(Transform t, WildwoodMap.Shape s)
        {
            Vector2 c = WildwoodMap.FireCamp;
            Kit("FK_CampRing", t, G(s, c), 0f, 1f);
            Solid(Kit("FK_LogPile", t, G(s, c.x + 3f, c.y - 2.2f), 70f, 0.9f), new Vector3(2.2f, 1.1f, 2.6f));
            Solid(Kit("FK_Tent", t, G(s, c.x - 3.5f, c.y + 2.5f), 150f, 1f), new Vector3(2.2f, 1.4f, 2.6f));
            for (int i = 0; i < 3; i++) { var o = Quaternion.Euler(0f, 30f + i * 110f, 0f) * new Vector3(0f, 0f, 2.2f); Kit("FK_Stump", t, G(s, c.x + o.x, c.y + o.z), i * 60f, 0.8f); }
            var f = new GameObject("Fen Fire").AddComponent<FenFire>();
            f.transform.SetParent(t, false);
            f.camp = new Vector3(c.x, 0f, c.y);
            // the fire's own band runs right across the fen (nobody walks round it); the band of real trees it burns one
            // by one is still the middle of it (FireBandMin, FireBandMax)
            f.bandMin = new Vector2(-WildwoodMap.FireHalfWidth, WildwoodMap.FireBandMin.y); f.bandMax = new Vector2(WildwoodMap.FireHalfWidth, WildwoodMap.FireNorth);
        }

        /// <summary>The fire's band keeps real trees and bushes (the fire burns each of them, one by one, and leaves its
        /// charred twin standing): the rest of the fen's are the stand's.</summary>
        static void FenBandTrees(Transform t, WildwoodMap.Shape s, List<Vector4> clear)
        {
            var f = new GameObject("Trees").transform; f.SetParent(t, false);
            var rng = new System.Random(7003);
            Vector2 lo = WildwoodMap.FireBandMin, hi = WildwoodMap.FireBandMax;
            float Rx() => lo.x + (float)rng.NextDouble() * (hi.x - lo.x);
            float Rz() => lo.y + (float)rng.NextDouble() * (hi.y - lo.y);
            bool Bad(float x, float z, float margin)
            {
                foreach (var k in clear) { float dx = x - k.x, dz = z - k.y; if (dx * dx + dz * dz < k.z * k.z) return true; }
                return s.PathDistance(x, z) < margin;
            }
            for (int i = 0, n = 0; i < 600 && n < 62; i++)
            {
                float x = Rx(), z = Rz();
                if (Bad(x, z, 1.8f)) continue;
                var kind = PickTree(rng, WildwoodStory.Marsh);
                var tree = Kit(kind.name, f, G(s, x, z, -0.04f), (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.45f);
                if (tree == null) continue;
                var trunk = new GameObject("Trunk"); trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = Vector3.up * 1.5f;
                trunk.layer = wallLayer; trunk.isStatic = true;
                var cc = trunk.AddComponent<CapsuleCollider>(); cc.radius = kind.trunk + 0.15f; cc.height = 3f;
                Canopy(tree, kind.name);
                string charred = "FK_Charred" + kind.name.Substring(3);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(ForestKitSetup.Dir + "/" + charred + ".fbx") != null)
                {
                    var twin = Kit(charred, tree.transform, Vector3.zero, 0f, 1f, false);
                    if (twin != null) { twin.name = "Charred"; twin.SetActive(false); }
                }
                n++;
            }
            string[] cover = { "FK_Reeds", "FK_Bush", "FK_TallGrass", "FK_BushThick", "FK_Cattails", "FK_Reeds" };
            for (int i = 0, n = 0; i < 900 && n < 70; i++)
            {
                float x = Rx(), z = Rz();
                if (Bad(x, z, 1.3f)) continue;
                string k = cover[rng.Next(cover.Length)];
                float sc = 0.9f + (float)rng.NextDouble() * 0.35f;
                if (Kit(k, f, G(s, x, z), (float)rng.NextDouble() * 360f, sc) == null) continue;
                n++;
                var c = new GameObject("Cover").AddComponent<WildwoodCover>();
                c.transform.SetParent(f, false); c.transform.localPosition = G(s, x, z);
                c.thick = k == "FK_BushThick";
                c.radius = (c.thick ? 2.0f : k == "FK_Bush" ? 1.1f : k == "FK_Cattails" ? 0.7f : 1.0f) * sc;
                if (c.thick)
                {
                    c.gameObject.layer = interactLayer;
                    var s2 = c.gameObject.AddComponent<SphereCollider>(); s2.radius = c.radius * 0.8f; s2.center = Vector3.up * 0.6f;
                }
            }
            for (int i = 0, n = 0; i < 400 && n < 40; i++)
            {
                float x = Rx(), z = Rz();
                if (Bad(x, z, 1.2f)) continue;
                if (Kit(rng.NextDouble() < 0.6 ? "FK_Reeds" : "FK_Fern", f, G(s, x, z), (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.5f) != null) n++;
            }
        }

        // ----------------------------------------------------------------- 4: the old wood

        static void OldWoodPlaces(Transform t, WildwoodMap.Shape s)
        {
            // the hidden door: the hill at the north, its mouth toward the way he comes; the clearing before it, where
            // Varek Thorne catches up with him
            HiddenDoorAt(t, G(s, WildwoodMap.DoorHill));
            VarekArena(t, G(s, WildwoodMap.VarekClearing));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(-150f, -200f), XZ(-40f, -120f), XZ(60f, -210f), XZ(-60f, -270f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(200f, -160f), XZ(280f, -60f), XZ(160f, -40f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(-220f, 0f), XZ(-120f, 60f), XZ(-260f, 110f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(80f, 60f), XZ(180f, 130f), XZ(60f, 170f)));
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, true, Route(s, XZ(-60f, 180f), XZ(60f, 200f), XZ(0f, 150f)));
            Animals(t, new[] { HunterKind.Bear }, true, false, G(s, 270f, -230f));
            Animals(t, new[] { HunterKind.Bear }, true, false, G(s, -290f, 160f));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(-260f, -40f), XZ(-300f, 30f), XZ(-200f, 40f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(260f, 40f), XZ(300f, 110f), XZ(200f, 150f)));
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(150f, -150f), XZ(200f, -110f), XZ(120f, -90f)));   // deer under the old trees
            Animals(t, new[] { HunterKind.Spider, HunterKind.Spider }, false, false, Route(s, XZ(40f, -280f), XZ(90f, -300f)));
            Animals(t, new[] { HunterKind.Spider, HunterKind.Spider }, false, false, Route(s, XZ(-120f, 130f), XZ(-160f, 170f)));
            // the trail's middle (2026-11-12: 150 m of it had nobody within 70 m). The dell at the end stays quiet on
            // purpose: Varek's snares and bells are what waits there
            Patrol(t, new[] { HunterKind.Adventurer, HunterKind.Archer }, false, false, Route(s, XZ(15f, -70f), XZ(-20f, 10f), XZ(5f, 90f), XZ(-20f, 10f)));
            Patrol(t, new[] { HunterKind.Tracker, HunterKind.Hound }, false, false, Route(s, XZ(-70f, -40f), XZ(40f, -20f), XZ(60f, 60f), XZ(-50f, 50f)));
            Animals(t, new[] { HunterKind.Deer, HunterKind.Deer, HunterKind.Deer }, false, false, Route(s, XZ(40f, 20f), XZ(80f, -10f), XZ(60f, 50f)));
            Animals(t, new[] { HunterKind.Boar, HunterKind.Boar }, false, false, Route(s, XZ(-60f, -70f), XZ(-100f, -30f), XZ(-50f, 0f)));
            Animals(t, new[] { HunterKind.Wolf, HunterKind.Wolf }, false, true, Route(s, XZ(-50f, -10f), XZ(30f, 40f), XZ(-30f, 80f)));
        }
    }
}
