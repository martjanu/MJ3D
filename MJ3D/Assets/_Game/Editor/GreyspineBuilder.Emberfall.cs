using System.Collections.Generic;
using Ashvale.Mountain;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Emberfall on the Snowfields' shelf (Chapter VIII, design "Emberfall"): a ring of sharpened logs with a gate where
    /// the way comes in and one where it goes on; stone and timber houses round a square with a well, lamps and braziers;
    /// the mages' tower; the smithy and the craftspeople's stalls; and the little house the village gives him (bed, hearth,
    /// chest; a roof that keeps the cold out). The people come with step 6.
    /// </summary>
    public static partial class GreyspineBuilder
    {
        public const float VillageRadius = 44f;
        static int wallLayer, interactLayer;
        static readonly Vector3 LonghouseSolid = new Vector3(11.4f, 7f, 6.9f), HallSolid = new Vector3(8.9f, 6.4f, 6.4f);
        /// <summary>Set while the village is built: the doors of its homes and of the tower (local to the square), for the people's nights.</summary>
        static readonly List<Vector3> homeDoors = new List<Vector3>();
        static Vector3 towerDoor;
        /// <summary>The traders' tents (degrees round the square) and how far out they stand.</summary>
        static readonly float[] TentDegrees = { 205f, 240f, 275f };
        const float TentRadius = 15.5f;

        /// <summary>Where Emberfall's square is in the Snowfields (local).</summary>
        public static Vector3 VillageCenter(Shape sh) => new Vector3(sh.shelf.x, sh.shelfY, sh.shelf.y);

        static void Emberfall(Transform region, Shape sh)
        {
            wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            var root = new GameObject("Emberfall").transform; root.SetParent(region, false);
            Vector3 c = VillageCenter(sh);
            root.localPosition = c;
            // the gates: where the way crosses the ring, below and above
            var gateAngles = new List<float>();
            foreach (float dz in new[] { -VillageRadius, VillageRadius })
            {
                float z = c.z + dz * 0.95f, x = sh.WayX(z);
                float a = Mathf.Atan2(z - c.z, x - c.x);
                gateAngles.Add(a);
                var at = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * VillageRadius;
                var gate = Piece("GK_Gate", root, at, Face(at, Vector3.zero) + 180f, sh, c);
                if (gate != null) foreach (float s in new[] { -1f, 1f }) Solid(gate, new Vector3(s * 2.2f, 2f, 0f), new Vector3(1.3f, 4f, 1.3f));
            }
            // the log wall, 4 m at a time, open at the gates
            float step = 4f / VillageRadius;
            for (float a = 0f; a < Mathf.PI * 2f; a += step)
            {
                bool gap = false;
                foreach (var g in gateAngles) if (Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, g * Mathf.Rad2Deg)) < 4.2f / VillageRadius * Mathf.Rad2Deg) gap = true;
                if (gap) continue;
                var at = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * VillageRadius;
                var w = Piece("GK_Palisade", root, at, Face(at, Vector3.zero), sh, c);   // its length (X) along the ring
                if (w != null) Solid(w, new Vector3(0f, 1.4f, 0f), new Vector3(4.1f, 2.8f, 0.5f));
            }
            // the buildings round the square (front towards the well), kept off the way through
            // (bigger houses since 2026-11-17, the user: the kit's northern longhouse and hall, in two rings, fewer of them)
            (string kit, float r, float deg, Vector3 solid)[] plan =
            {
                ("GK_MageTower", 31f, 100f, new Vector3(4.2f, 11f, 4.2f)), ("GK_Smithy", 20f, 112f, new Vector3(6f, 3.2f, 4f)),
                ("GK_Longhouse", 30f, 150f, LonghouseSolid), ("GK_Longhouse", 30f, 218f, LonghouseSolid), ("GK_Hall", 30f, 243f, HallSolid),
                ("GK_Longhouse", 30f, 20f, LonghouseSolid), ("GK_Hall", 30f, 48f, HallSolid), ("GK_Hall", 30f, 340f, HallSolid),
                ("GK_Hall", 38f, 128f, HallSolid), ("GK_Longhouse", 38f, 184f, LonghouseSolid), ("GK_Hall", 38f, 2f, HallSolid), ("GK_Longhouse", 38f, 300f, LonghouseSolid),
                // the east side, beyond the way through (the inner ring there stands on the way and is skipped)
                ("GK_Longhouse", 38f, 338f, LonghouseSolid), ("GK_Hall", 38f, 24f, HallSolid), ("GK_Hall", 38f, 316f, HallSolid), ("GK_Longhouse", 37f, 268f, LonghouseSolid),
            };
            homeDoors.Clear(); towerDoor = Polar(31f - 3.4f, 100f);
            foreach (var b in plan)
            {
                var at = Polar(b.r, b.deg);
                if (NearWay(sh, c + at, 9f + Mathf.Max(b.solid.x, b.solid.z) * 0.5f)) { Debug.Log("[Emberfall] " + b.kit + " at " + b.deg + "° is on the way: skipped"); continue; }
                var go = Piece(b.kit, root, at, Face(at, Vector3.zero), sh, c);
                if (go == null) continue;
                Solid(go, new Vector3(0f, b.solid.y / 2f, 0f), b.solid);
                // a home's door: in front of its porch, toward the square (where its people go in at night)
                if (b.kit == "GK_Longhouse" || b.kit == "GK_Hall")
                {
                    Vector3 door = Polar(b.r - b.solid.z * 0.5f - 2.6f, b.deg);
                    homeDoors.Add(door);
                    // its window light (out from midnight to six) and the voices of whoever is indoors: HomeLife, at the door
                    var life = new GameObject("Home Life").AddComponent<HomeLife>();
                    life.transform.SetParent(root, false);
                    life.transform.localPosition = new Vector3(door.x, sh.HeightAt(c.x + door.x, c.z + door.z) - c.y, door.z);
                    var glow = new GameObject("Window Light").AddComponent<Light>();
                    glow.transform.SetParent(life.transform, false);
                    glow.transform.localPosition = (at - door).normalized * 1.7f + Vector3.up * 1.9f;
                    glow.type = LightType.Point; glow.range = 6.5f; glow.intensity = 1.5f; glow.color = new Color(1f, 0.72f, 0.4f); glow.shadows = LightShadows.None;
                    life.lamp = glow;
                }
            }
            // the guest house: a walk-in northern hall on the west side (a bed for 25 g a night; the root keeps its old name)
            GuestHouse(root, sh, c, Polar(24f, 186f));
            // the square: the well, benches, stalls, lamps and braziers
            var well = Piece("GK_Well", root, Vector3.zero, 0f, sh, c);
            if (well != null) { Solid(well, new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f)); Service(well.transform, ServicePoint.Fountain, 2.6f); }
            foreach (float deg in new[] { 30f, 150f }) Piece("GK_Bench", root, Polar(4.5f, deg), Face(Polar(4.5f, deg), Vector3.zero), sh, c);
            // the traders' tents (hide on an A-frame, a counter across the mouth, a brazier inside): it's too cold to stand at
            // an open stall all day (the user, 2026-11-17)
            for (int ti = 0; ti < TentDegrees.Length; ti++)
            {
                float deg = TentDegrees[ti];
                var at = Polar(TentRadius, deg);
                if (NearWay(sh, c + at, 6f)) continue;
                var tent = Piece("GK_TraderTent", root, at, Face(at, Vector3.zero), sh, c);
                if (tent == null) continue;
                Solid(tent, new Vector3(0f, 0.5f, 1.35f), new Vector3(2.7f, 1f, 0.6f));     // the counter
                Solid(tent, new Vector3(0f, 1.2f, -1.6f), new Vector3(3.6f, 2.4f, 0.2f));    // the back hide
                // the sloping hides: nobody walks through them (the user, 2026-11-17: "you mustn't be able to walk through
                // the tents"). The tent is closed to the walking mesh all round; its trader ducks in under the counter's
                // end by a link only the village's people may take (EmberfallPeople.StaffArea: not the hero's)
                // (thin, at the hides' feet: the floor inside must stay big enough for the walking mesh to keep it, 2 m2 at least)
                foreach (float sx in new[] { -1f, 1f }) Solid(tent, new Vector3(sx * 1.75f, 1.2f, 0f), new Vector3(0.2f, 2.4f, 3.3f));
                var staff = new GameObject("Trader's Way"); staff.transform.SetParent(tent.transform, false);
                var sl = staff.AddComponent<Unity.AI.Navigation.NavMeshLink>();
                sl.startPoint = new Vector3(-0.8f, 0f, 0.4f); sl.endPoint = new Vector3(-0.8f, 0f, 2.35f); sl.width = 0.4f; sl.bidirectional = true;
                sl.area = EmberfallPeople.StaffArea;
                var br = Kit("GK_Brazier", tent.transform, new Vector3(1.05f, 0f, -0.7f), 0f, 0.6f, false);
                if (br != null)
                {
                    Lamp(br.transform, new Vector3(0f, 1.4f, 0f), 6f, 1.6f, true);
                    var w = new GameObject("Warmth"); w.transform.SetParent(br.transform, false); w.AddComponent<WarmthSource>().radius = 3.5f;
                    Fed(br, 0.4f, TentKeepers[ti]);   // (its trader lights it as he comes to work)
                }
            }
            foreach (float deg in new[] { 45f, 135f, 225f, 315f })
            {
                var at = Polar(10f, deg);
                if (NearWay(sh, c + at, 3f)) continue;
                var lp = Piece("GK_LampPost", root, at, deg, sh, c);
                if (lp != null) Lamp(lp.transform, new Vector3(0.45f, 2.45f, 0f), 7f, 1.6f);
            }
            foreach (float deg in new[] { 0f, 180f })
            {
                var at = Polar(12.5f, deg);
                if (NearWay(sh, c + at, 3f)) at = Polar(7f, deg + 40f);
                var br = Piece("GK_Brazier", root, at, 0f, sh, c);
                if (br == null) continue;
                Lamp(br.transform, new Vector3(0f, 1.4f, 0f), 9f, 2.2f, true);
                var w = new GameObject("Warmth"); w.transform.SetParent(br.transform, false); w.AddComponent<WarmthSource>().radius = 3.2f;
                Fed(br, 0.55f, GreyspineStory.RefugeeANpc);   // (Tomas lights the square's on his morning round)
            }
            for (int i = 0; i < 4; i++) { var at = Polar(36f, 140f + i * 40f); if (!NearWay(sh, c + at, 6f)) Piece("GK_Woodpile", root, at, Face(at, Vector3.zero), sh, c); }
            ChopBlock(root, sh, c);
            EmberfallFolk(root, sh, c);
        }

        /// <summary>A brazier the village lets go out at night, that a stick or a piece of firewood brings back
        /// (<see cref="VillageBrazier"/>): something to click, and the rule.</summary>
        /// <summary>Who keeps each trader's tent (the people's day puts Hilde in the first, Gerd in the second, Sefa in the third).</summary>
        static readonly string[] TentKeepers = { GreyspineStory.HildeNpc, GreyspineStory.GerdNpc, GreyspineStory.SefaNpc };

        static void Fed(GameObject brazier, float radius, string keeper)
        {
            brazier.isStatic = false; brazier.layer = interactLayer;
            var col = brazier.AddComponent<CapsuleCollider>(); col.direction = 1; col.radius = radius; col.height = 1.3f; col.center = new Vector3(0f, 0.65f, 0f);
            brazier.AddComponent<VillageBrazier>().keeper = keeper;
        }

        static Vector3 Polar(float r, float deg) { float a = deg * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); }

        /// <summary>Yaw that turns a piece at <paramref name="at"/> so its front (+Z in Unity) looks at <paramref name="to"/>.</summary>
        static float Face(Vector3 at, Vector3 to) { var d = to - at; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        static bool NearWay(Shape sh, Vector3 local, float within) => Mathf.Abs(local.x - sh.WayX(local.z)) < within;

        /// <summary>A kit piece standing on the ground (the village's shelf) at a spot relative to the square.</summary>
        static GameObject Piece(string kit, Transform root, Vector3 at, float yaw, Shape sh, Vector3 c)
        {
            float y = sh.HeightAt(c.x + at.x, c.z + at.z) - c.y;
            return Kit(kit, root, new Vector3(at.x, y - 0.05f, at.z), yaw, 1f);
        }

        static void Solid(GameObject g, Vector3 center, Vector3 size)
        {
            var b = new GameObject("Block"); b.transform.SetParent(g.transform, false); b.transform.localPosition = center;
            b.layer = wallLayer; b.isStatic = true;
            b.AddComponent<BoxCollider>().size = size;
        }

        static void Lamp(Transform parent, Vector3 local, float range, float intensity, bool fire = false)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(parent, false); l.transform.localPosition = local;
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = new Color(1f, 0.68f, 0.35f); l.shadows = LightShadows.None;
            var f = parent.gameObject.AddComponent<LampFlicker>(); f.lamp = l; f.fire = fire;
        }

        static ServicePoint Service(Transform parent, string id, float range)
        {
            var go = new GameObject("Service " + id); go.transform.SetParent(parent, false);
            go.layer = interactLayer;
            var col = go.AddComponent<SphereCollider>(); col.radius = 0.8f; col.center = Vector3.up * 0.6f; col.isTrigger = false;
            var sp = go.AddComponent<ServicePoint>(); sp.serviceId = id; sp.range = range;
            return sp;
        }

        /// <summary>
        /// The guest house (the user, 2026-11-17: "a house where I could sleep for a price, like a guest house, with a hearth";
        /// "then that house is the paid one, and I must be able to walk into it"; "inside, its own design, a northern one"):
        /// a log hall, 9 x 6 m inside, in parts (GK_Guest_*) so its roof and the walls toward the camera lift away while
        /// he's in it (<see cref="BuildingInterior"/>). A long hearth down the middle (warms, cooks), box beds along the
        /// walls (his costs <see cref="GreyspineStory.GuestHouseFee"/> a night; sleeps, saves), a long table, a chest
        /// (the storage). No cold inside. The root is still named "His House": the secret-room scene finds it by that
        /// name (it was the Mornes' house, and the room under its boards is still there).
        /// </summary>
        static void GuestHouse(Transform root, Shape sh, Vector3 c, Vector3 at)
        {
            var house = new GameObject("His House");
            house.transform.SetParent(root, false);
            house.transform.localPosition = new Vector3(at.x, sh.HeightAt(c.x + at.x, c.z + at.z) - c.y + 0.25f, at.z);
            house.transform.localRotation = Quaternion.Euler(0f, Face(at, Vector3.zero), 0f);
            var t = house.transform;
            const float W = 9f, D = 6f, H = 2.7f, T = 0.34f, Door = 1.3f;
            Kit("GK_Guest_Base", t, Vector3.zero, 0f, 1f, false);
            var roof = Kit("GK_Guest_Roof", t, Vector3.zero, 0f, 1f, false);
            // the four walls (Blender's -Y, the door's side, is Unity's +Z) and which way each faces out
            (string kit, Vector3 normal)[] wallKits = { ("GK_Guest_WallBack", Vector3.back), ("GK_Guest_WallFront", Vector3.forward), ("GK_Guest_WallLeft", Vector3.left), ("GK_Guest_WallRight", Vector3.right) };
            var wallRenderers = new List<Renderer>(); var normals = new List<Vector3>();
            foreach (var (kit, normal) in wallKits)
            {
                var w = Kit(kit, t, Vector3.zero, 0f, 1f, false);
                if (w == null) continue;
                foreach (var r in w.GetComponentsInChildren<Renderer>()) { wallRenderers.Add(r); normals.Add(normal); }
            }
            float hz = D / 2f + T / 2f, hx = W / 2f + T / 2f, seg = (W + T * 2f - Door) / 2f;
            foreach (var (pos, size) in new[] { (new Vector3(0f, H / 2f, -hz), new Vector3(W + T * 2f, H, T)), (new Vector3(-hx, H / 2f, 0f), new Vector3(T, H, D)), (new Vector3(hx, H / 2f, 0f), new Vector3(T, H, D)),
                                                (new Vector3(-(Door / 2f + seg / 2f), H / 2f, hz), new Vector3(seg, H, T)), (new Vector3(Door / 2f + seg / 2f, H / 2f, hz), new Vector3(seg, H, T)),
                                                (new Vector3(W / 2f - 0.5f, 0.9f, 0f), new Vector3(1.0f, 1.8f, 2.0f)) })   // ...and the fireplace (the kit's "left" wall is Unity's +X)
                Solid(house, pos, size);
            // (2026-11-17: the long pit in the middle and the four posts are gone, the floor is free to walk; the fire is in a
            // fireplace against the left wall, its chimney in the roof)
            Kit("GK_Guest_Fireplace", t, Vector3.zero, 0f, 1f, false);
            // the door (the user, 2026-11-17: "the guest house must have a door"): a plank leaf on a hinge at the doorway's
            // side, never barred, that swings in as someone comes up (GuestDoor); and the way over the threshold, which
            // the walking mesh can't make by itself (a 1.3 m gap in walls 0.34 m thick, less a man's width on each side:
            // found by the Chapter VII session, the same fault as the eel-catcher's house)
            var hinge = new GameObject("Door"); hinge.transform.SetParent(t, false); hinge.transform.localPosition = new Vector3(Door / 2f - 0.03f, 0.04f, hz);
            var leaf = Kit("GK_Guest_Door", hinge.transform, Vector3.zero, 0f, 1f, false);
            var guestDoor = hinge.AddComponent<GuestDoor>();
            guestDoor.leaf = leaf != null ? leaf.transform : null; guestDoor.openAngle = -100f; guestDoor.threshold = new Vector3(-(Door / 2f - 0.03f), 0f, 0f);
            if (leaf != null) foreach (var r in leaf.GetComponentsInChildren<Renderer>()) { wallRenderers.Add(r); normals.Add(Vector3.forward); }
            else Debug.LogWarning("[Emberfall] the guest house's door has no model (GK_Guest_Door)");
            var way = new GameObject("Way In"); way.transform.SetParent(t, false); way.transform.localPosition = new Vector3(0f, 0f, hz);
            var link = way.AddComponent<Unity.AI.Navigation.NavMeshLink>();
            link.startPoint = new Vector3(0f, 0.05f, -0.8f); link.endPoint = new Vector3(0f, -0.2f, 0.95f); link.width = 0.5f; link.bidirectional = true;
            // the long hearth: warmth, light, cooking
            var hearth = new GameObject("Hearth"); hearth.transform.SetParent(t, false); hearth.transform.localPosition = new Vector3(W / 2f - 0.45f, 0.18f, 0f);
            // (nobody keeps it: it burns on the wood he lays on it, and only then is the hall warm: GuestHearth)
            hearth.layer = interactLayer;
            var hearthClick = hearth.AddComponent<BoxCollider>(); hearthClick.center = new Vector3(-0.35f, 0.6f, 0f); hearthClick.size = new Vector3(1.2f, 1.4f, 2.0f);
            Lamp(hearth.transform, new Vector3(-0.9f, 0.7f, 0f), 10f, 2.4f, true);
            var warm = new GameObject("Warmth"); warm.transform.SetParent(hearth.transform, false); warm.AddComponent<WarmthSource>().radius = 6f;
            var guestHearth = hearth.AddComponent<GuestHearth>();
            // box beds, their heads to the back wall: the left one is the traveller's (paid for by the night)
            // (two beds, not three: the hall wants room to walk) the traveller's by the fire, the other in the far corner
            var bed = Kit("GK_Guest_Bed", t, new Vector3(2.35f, 0.06f, -1.85f), 180f, 1f, false);
            if (bed != null) { Service(bed.transform, GreyspineStory.HouseBedService, 2.2f); Solid(bed, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 2.1f)); }
            foreach (float bx in new[] { -3.65f })
            {
                var other = Kit("GK_Guest_Bed", t, new Vector3(bx, 0.06f, -1.85f), 180f, 1f, false);
                if (other != null) Solid(other, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 2.1f));
            }
            var table = Kit("GK_Guest_Table", t, new Vector3(1.75f, 0.06f, 1.75f), 0f, 1f, false);
            if (table != null) Solid(table, new Vector3(0f, 0.45f, 0f), new Vector3(2.6f, 0.9f, 1.9f));
            var chest = Kit("GK_Guest_Chest", t, new Vector3(-4.1f, 0.06f, -0.05f), 90f, 1f, false);
            if (chest != null) { Service(chest.transform, UI.StorageWindow.ServiceId, 2.2f); Solid(chest, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.7f, 0.65f)); }
            // under its roof: no cold, he dries; and the roof and near walls lift away while he's inside
            var under = new GameObject("Under the Roof"); under.transform.SetParent(t, false); under.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            under.AddComponent<BoxCollider>().size = new Vector3(W - 0.2f, 3f, D - 0.2f);
            under.AddComponent<ShelterZone>().hearth = guestHearth;
            under.layer = LayerMask.NameToLayer("Trigger");
            var bi = house.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(W, H, D);
            bi.roof = roof != null ? roof.GetComponentsInChildren<Renderer>() : new Renderer[0];
            bi.walls = wallRenderers.ToArray(); bi.wallNormals = normals.ToArray();
            bi.hideWhenInside = new GameObject[0];
        }

        const string EmberfallName = "Emberfall";

        /// <summary>
        /// Emberfall rebuilt in the scene as it stands ("Ashvale/Chapter 8/Rebuild Emberfall (scene)"; safe to run again):
        /// the village's root is made anew by <see cref="Emberfall"/> (houses, tents, the guest house, the people and
        /// their days, the chopping block), and the Snowfields' walking mesh is baked again round the new walls.
        /// </summary>
        [MenuItem("Ashvale/Chapter 8/Rebuild Emberfall (scene)")]
        public static void RebuildEmberfall()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            GreyspineKitSetup.Run();
            MakeItems();
            AssetDatabase.SaveAssets();
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            Shape sh = null; foreach (var s in Shapes()) if (s.index == GreyspineStory.Plateau) sh = s;
            GreyspineRegion region = null;
            foreach (var r in scene.GetRootGameObjects()) foreach (var g in r.GetComponentsInChildren<GreyspineRegion>(true)) if (g.index == GreyspineStory.Plateau) region = g;
            if (region == null || sh == null) { Debug.LogWarning("[Greyspine] the Snowfields aren't in the scene"); return; }
            bool was = region.gameObject.activeSelf;
            region.gameObject.SetActive(true);
            var old = region.transform.Find(EmberfallName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            Emberfall(region.transform, sh);
            Physics.SyncTransforms();
            var surf = region.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
            if (surf != null)
            {
                surf.BuildNavMesh();
                string nav = SceneDir + "/NavMesh-Greyspine-" + sh.index + ".asset";
                AssetDatabase.DeleteAsset(nav);
                AssetDatabase.CreateAsset(surf.navMeshData, nav);
            }
            region.gameObject.SetActive(was);
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
            int people = region.GetComponentInChildren<EmberfallPeople>(true) != null ? region.GetComponentsInChildren<Npc.NpcSpot>(true).Length : 0;
            Debug.Log("[Greyspine] Emberfall rebuilt: " + homeDoors.Count + " homes, " + people + " places for its people, walking mesh " + (surf != null ? "baked" : "MISSING"));
        }
    }
}
