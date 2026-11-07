using Ashvale.Dungeon;
using UnityEngine;

namespace Ashvale.Pit
{
    /// <summary>
    /// One floor of the Pit, built at runtime from the Blender kit (<see cref="PitKit"/>; plain boxes if it is missing):
    /// the flagstones round the rectangular hole, four walls, the floor's number scratched big into the back wall in
    /// rough strokes (no two alike), a lamp on some floors (fewer the deeper), the zone's dressing (<see cref="PitDressing"/>),
    /// and the living prisoners standing about (on the floors seen through the hole). Walking and the NavMesh use the
    /// room's own invisible boxes. Floor 1's surface is at y = 0; each floor below is <see cref="PitManager.FloorHeight"/> lower.
    /// </summary>
    public class PitRoom : MonoBehaviour
    {
        public int Floor { get; private set; }

        /// <summary>The room is RoomHalf × 2 square (11.4 since 2026-11-06, the user: the walls twice as far from the hole;
        /// it was 7). The hole and the platform kept their size.</summary>
        public const float RoomHalf = 11.4f, HoleHalfX = 2.2f, HoleHalfZ = 3f, Slab = 0.5f, WallThick = 0.6f;
        /// <summary>The room's half-size when its spots were first laid out.</summary>
        const float LaidOutHalf = 7f;

        /// <summary>A spot laid out for the old 14 m room, spread out to the room as it is now (its height kept).</summary>
        public static Vector3 Spread(Vector3 v) => new Vector3(v.x * RoomHalf / LaidOutHalf, v.y, v.z * RoomHalf / LaidOutHalf);

        public struct Look
        {
            public Material stone, rim, scratch, lamp, figure;
            public int groundLayer, wallLayer, interactLayer;
            public PitManager manager;
        }

        Look look;
        Transform items;

        public static PitRoom Build(Transform parent, PitWorld world, int floor, Look look)
        {
            var go = new GameObject("Floor " + floor);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, PitManager.FloorY(floor), 0f);
            var room = go.AddComponent<PitRoom>();
            room.Floor = floor; room.look = look;
            room.Make(world, look);
            return room;
        }

        void Make(PitWorld world, Look look)
        {
            var rng = new SeededRandom(world.Data.seed, "pit/room:" + Floor);
            kit = PitKit.Ready;
            bool bottom = floor0 ? false : Floor >= world.Bottom;
            // the floor around the hole (the Bottom has no hole: the platform comes to rest on it)
            float y = -Slab / 2f;
            if (bottom)
                Box("Ground", new Vector3(0f, y, 0f), new Vector3(RoomHalf * 2f, Slab, RoomHalf * 2f), look.stone, look.groundLayer, true);
            else
            {
                float sideW = RoomHalf - HoleHalfX, endD = RoomHalf - HoleHalfZ;
                Box("Ground W", new Vector3(-(HoleHalfX + sideW / 2f), y, 0f), new Vector3(sideW, Slab, RoomHalf * 2f), look.stone, look.groundLayer, true);
                Box("Ground E", new Vector3(HoleHalfX + sideW / 2f, y, 0f), new Vector3(sideW, Slab, RoomHalf * 2f), look.stone, look.groundLayer, true);
                Box("Ground S", new Vector3(0f, y, -(HoleHalfZ + endD / 2f)), new Vector3(HoleHalfX * 2f, Slab, endD), look.stone, look.groundLayer, true);
                Box("Ground N", new Vector3(0f, y, HoleHalfZ + endD / 2f), new Vector3(HoleHalfX * 2f, Slab, endD), look.stone, look.groundLayer, true);
                // the hole's edge, worn smooth: a dark lip a hand high (also keeps the NavMesh off the drop)
                const float lip = 0.12f, lipW = 0.18f;
                Box("Rim W", new Vector3(-HoleHalfX - lipW / 2f, lip / 2f, 0f), new Vector3(lipW, lip, HoleHalfZ * 2f + lipW * 2f), look.rim, look.wallLayer, true);
                Box("Rim E", new Vector3(HoleHalfX + lipW / 2f, lip / 2f, 0f), new Vector3(lipW, lip, HoleHalfZ * 2f + lipW * 2f), look.rim, look.wallLayer, true);
                Box("Rim S", new Vector3(0f, lip / 2f, -HoleHalfZ - lipW / 2f), new Vector3(HoleHalfX * 2f, lip, lipW), look.rim, look.wallLayer, true);
                Box("Rim N", new Vector3(0f, lip / 2f, HoleHalfZ + lipW / 2f), new Vector3(HoleHalfX * 2f, lip, lipW), look.rim, look.wallLayer, true);
            }
            // walls
            float h = PitManager.FloorHeight, wy = h / 2f - Slab;
            float span = RoomHalf * 2f + WallThick * 2f;
            Box("Wall N", new Vector3(0f, wy, RoomHalf + WallThick / 2f), new Vector3(span, h, WallThick), look.stone, look.wallLayer, true);
            Box("Wall S", new Vector3(0f, wy, -RoomHalf - WallThick / 2f), new Vector3(span, h, WallThick), look.stone, look.wallLayer, true);
            Box("Wall E", new Vector3(RoomHalf + WallThick / 2f, wy, 0f), new Vector3(WallThick, h, RoomHalf * 2f), look.stone, look.wallLayer, true);
            Box("Wall W", new Vector3(-RoomHalf - WallThick / 2f, wy, 0f), new Vector3(WallThick, h, RoomHalf * 2f), look.stone, look.wallLayer, true);
            if (kit)
            {
                PitKit.Put(transform, bottom ? "PK_FloorSolid" : "PK_Floor", Vector3.zero, 0f);
                PitKit.Put(transform, "PK_Wall", new Vector3(0f, 0f, RoomHalf), 180f);
                PitKit.Put(transform, "PK_Wall", new Vector3(0f, 0f, -RoomHalf), 0f);
                PitKit.Put(transform, "PK_Wall", new Vector3(RoomHalf, 0f, 0f), -90f);
                PitKit.Put(transform, "PK_Wall", new Vector3(-RoomHalf, 0f, 0f), 90f);
            }
            if (floor0) { Kitchen(look); return; }
            ShowFloorItems(world);
            ShowBodies(world);
            if (bottom) { BottomDressing(world, look); PitFloors.Diary(transform, world, Floor, look); return; }
            ScratchNumber(Floor, rng, look.scratch);
            WallWriting(world, look);
            // a wall lamp: most floors of the Ledge, fewer and weaker going down, none in the Hungry (there, at most a
            // dying lamp on the floor in a corner: PitDressing); the light from above fades too (PitScenes.LightAt)
            var zone = world.Zone(Floor);
            float lampChance = zone == PitZone.Ledge ? 0.9f : zone == PitZone.Drip ? 0.5f : zone == PitZone.Rot ? 0.25f : 0f;
            float lampPower = zone == PitZone.Ledge ? 1f : zone == PitZone.Drip ? 0.65f : 0.4f;
            bool lit = rng.Chance(lampChance);
            if (lit)
            {
                var at = new Vector3(rng.Chance(0.5f) ? -RoomHalf + 0.25f : RoomHalf - 0.25f, 2.6f, rng.Range(-(RoomHalf - 3f), RoomHalf - 3f));
                if (kit) PitKit.Put(transform, "PK_Sconce", new Vector3(at.x < 0 ? -RoomHalf + 0.12f : RoomHalf - 0.12f, 2.45f, at.z), at.x < 0 ? 90f : -90f);
                else Box("Lamp", at, new Vector3(0.25f, 0.4f, 0.25f), look.lamp, 0, false);
                var l = new GameObject("Lamp Light").AddComponent<Light>();
                l.transform.SetParent(transform, false); l.transform.localPosition = at + new Vector3(at.x < 0 ? 0.6f : -0.6f, 0f, 0f);
                l.type = LightType.Point; l.color = new Color(1f, 0.72f, 0.42f); l.intensity = 2.4f * lampPower; l.range = 11f * Mathf.Lerp(0.6f, 1f, lampPower); l.shadows = LightShadows.None;
            }
            if (kit) PitDressing.Dress(this, world, zone, lit, look);
            PitFloors.Dress(transform, world, Floor, look);   // a special floor, the first prisoner's diary (2026-11-07)
            // a tap on some floors' walls (2026-11-06): water, and rust with it
            if (!floor0 && !bottom && world.HasTap(Floor)) { var tap = world.TapSpot(Floor); PitTap.Make(transform, look.manager, tap.east, tap.z, look.stone, look.interactLayer); }
            // and a real bed on some (2026-11-06): somewhere to sleep, if nobody comes for you in it
            if (!floor0 && !bottom && world.HasBed(Floor)) PitBed.Make(transform, look.manager, world.BedX(Floor), look.stone, look.interactLayer);
            if (kit) PitLights.Dress(transform, world, Floor, zone);   // lamps, glowing fungus, candle flames (2026-11-07)
            // the living, standing about (only on floors seen through the hole: the hero's own floor is played out)
            figures = new GameObject("Figures").transform; figures.SetParent(transform, false);
            int k = 0;
            foreach (var p in world.Data.prisoners)
            {
                if (!p.alive || p.floor != Floor) continue;
                float a = (k++ * 2.4f + rng.Range(0f, 0.6f));
                var fig = Instantiate(PitLooks.Visual(p.look, out _), figures, false);
                fig.name = "Prisoner " + p.id;
                foreach (var c in fig.GetComponentsInChildren<Collider>()) Destroy(c);
                fig.transform.localPosition = Spread(new Vector3(Mathf.Cos(a) * 5f, 0f, Mathf.Sin(a) * 5f));
                fig.transform.localRotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                if (kit && PitLights.CarriesLamp(world, p)) PitLights.GiveLamp(fig);   // a little light moving about down there
            }
        }

        bool kit;

        Transform figures;

        public void ShowFigures(bool on) { if (figures != null) figures.gameObject.SetActive(on); }

        /// <summary>The dead of this floor, lying where the guards will find them at the next gassing: food for the starving.</summary>
        void ShowBodies(PitWorld world)
        {
            if (look.manager == null) return;
            var rng = new SeededRandom(world.Data.seed, "pit/bodies:" + Floor);
            foreach (var p in world.Data.prisoners)
            {
                if (p.alive || p.floor != Floor || p.corpseMeat <= 0.001f) continue;
                // the prisoner as he fell (his own look, the death pose held), a box round him to click
                var g = new GameObject("Body " + p.id) { layer = look.interactLayer };
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(rng.Range(-(RoomHalf - 1.5f), RoomHalf - 1.5f), 0f, rng.Chance(0.5f) ? rng.Range(-(RoomHalf - 1.5f), -(HoleHalfZ + 1f)) : rng.Range(HoleHalfZ + 1f, RoomHalf - 1.5f));
                g.transform.localRotation = Quaternion.Euler(0f, rng.Range(0f, 360f), 0f);
                var col = g.AddComponent<BoxCollider>(); col.size = new Vector3(1.4f, 0.5f, 1.4f); col.center = new Vector3(0f, 0.25f, 0f);
                var body = Instantiate(PitLooks.Visual(p.look, out _), g.transform, false);
                foreach (var c in body.GetComponentsInChildren<Collider>()) Destroy(c);
                var anim = body.GetComponentInChildren<Animator>();
                if (anim != null) anim.Play("Die", 0, 1f);
                PitBody.Attach(g, look.manager, p, 0f, world.Tuning.corpsePoison);
            }
        }

        /// <summary>What lies on this floor (put down, dropped, left by the dead), each clickable to pick up.</summary>
        public void ShowFloorItems(PitWorld world)
        {
            if (items != null) Destroy(items.gameObject);
            items = new GameObject("Floor Items").transform;
            items.SetParent(transform, false);
            if (look.manager == null) return;
            foreach (var fi in world.Data.floorItems)
                if (fi.floor == Floor && !PitItems.IsEmpty(fi.item)) PitFloorItem.Make(items, look.manager, fi, look.figure, look.interactLayer);
        }

        /// <summary>Floor 0, the staff's level: the kitchen's ovens and table, the guard post, the chain machine's drum over
        /// the hole, and in the back wall the staff door — the way out (Nyx kicks it open: <see cref="Cinematics.PitEscapeScene"/>).</summary>
        void Kitchen(Look look)
        {
            var warm = new Color(0.45f, 0.3f, 0.2f);
            for (int i = 0; i < 3; i++) Prop("Oven", new Vector3(-RoomHalf + 1.4f, 0.9f, -4f + i * 2.4f), new Vector3(1.6f, 1.8f, 1.8f), look, new Color(0.25f, 0.22f, 0.2f));
            Prop("Kitchen Table", Spread(new Vector3(-3f, 0.45f, 4.5f)), new Vector3(2.6f, 0.9f, 1.2f), look, warm);
            Prop("Guard Post Table", Spread(new Vector3(4.6f, 0.45f, -4.6f)), new Vector3(1.8f, 0.9f, 1.2f), look, warm);
            Prop("Chain Drum", new Vector3(0f, 3.6f, 0f), new Vector3(1.2f, 1.2f, 6.4f), look, new Color(0.2f, 0.19f, 0.18f), false);
            if (kit) PitDressing.Kitchen(this);
            var l = new GameObject("Kitchen Light").AddComponent<Light>();
            l.transform.SetParent(transform, false); l.transform.localPosition = Spread(new Vector3(-4.5f, 2.6f, 0f));
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.35f); l.intensity = 3f; l.range = 12f; l.shadows = LightShadows.None;
            // the staff door: a stone porch out of the back wall, the door hung in its front (the porch blocks the way)
            Prop("Staff Door Porch", new Vector3(StaffDoor.x, 1.4f, StaffDoor.z - 0.65f), new Vector3(2f, 2.8f, 1.3f), look, new Color(0.3f, 0.29f, 0.27f));
            if (kit)
            {
                PitKit.Put(transform, "PK_StaffDoor", StaffDoor, 180f);
                // the leaf turns on its hinge, at the porch's front (its own space: +x across the door, +z its face)
                PitKit.Put(transform, "PK_StaffDoorLeaf", StaffDoor + Quaternion.Euler(0f, 180f, 0f) * new Vector3(-0.6f, 0f, 1.3f), 180f);
            }
        }

        /// <summary>Where the staff door's porch meets the back wall (room space, floor 0).</summary>
        public static readonly Vector3 StaffDoor = new Vector3(3.5f, 0f, RoomHalf - 0.1f);

        /// <summary>The Bottom (stand-ins until step G): black pools where the blind fish live, and Nyx's nest of rags.</summary>
        void BottomDressing(PitWorld world, Look look)
        {
            if (kit) { Pools = PitDressing.Bottom(this, world); return; }
            var rng = new SeededRandom(world.Data.seed, "pit/bottom");
            Pools = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < 4; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(g.GetComponent<Collider>());
                g.name = "Black Pool"; g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(rng.Range(-(RoomHalf - 2f), RoomHalf - 2f), 0.01f, rng.Range(-(RoomHalf - 2f), RoomHalf - 2f));
                Pools.Add(g.transform.localPosition);
                g.transform.localScale = new Vector3(rng.Range(1.2f, 2.4f), 0.01f, rng.Range(1.2f, 2.2f));
                var r = g.GetComponent<Renderer>(); r.sharedMaterial = look.figure;
                var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.04f)); r.SetPropertyBlock(mpb);
            }
            Prop("Nest of Rags", NyxNest + new Vector3(0f, 0.15f, 0f), new Vector3(1.8f, 0.3f, 1.4f), look, new Color(0.22f, 0.2f, 0.2f), false);
        }

        /// <summary>The Bottom's black pools (room space), where the blind fish live; null on other floors.</summary>
        public System.Collections.Generic.List<Vector3> Pools { get; private set; }

        /// <summary>Where Nyx lies at the Bottom, in the room's own space.</summary>
        public static readonly Vector3 NyxNest = new Vector3(RoomHalf - 1.3f, 0f, RoomHalf - 1.3f);   // in the far corner, her back to the walls

        GameObject Prop(string name, Vector3 local, Vector3 size, Look look, Color c, bool collide = true)
        {
            var g = Box(name, local, size, look.figure, collide ? look.wallLayer : 0, collide);
            if (kit) { g.GetComponent<Renderer>().enabled = false; return g; }   // the kit's model stands there instead
            var mpb = new MaterialPropertyBlock(); mpb.SetColor("_BaseColor", c); g.GetComponent<Renderer>().SetPropertyBlock(mpb);
            return g;
        }

        /// <summary>Floor 0 above floor 1: the staff's level, built whole (it is seen from below only as its slab).</summary>
        bool floor0;
        public static PitRoom BuildCeiling(Transform parent, PitWorld world, PitRoom.Look look)
        {
            var go = new GameObject("Floor 0 (slab)");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, PitManager.FloorY(0), 0f);
            var room = go.AddComponent<PitRoom>();
            room.Floor = 0; room.floor0 = true; room.look = look;
            room.Make(world, look);
            return room;
        }

        GameObject Box(string name, Vector3 local, Vector3 size, Material m, int layer, bool collide)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.layer = layer;
            g.transform.SetParent(transform, false);
            g.transform.localPosition = local; g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!collide) Destroy(g.GetComponent<Collider>());
            if (kit && (name.StartsWith("Ground") || name.StartsWith("Rim") || name.StartsWith("Wall "))) g.GetComponent<Renderer>().enabled = false;   // the kit draws them
            return g;
        }

        // ------------------------------------------------------------------ the scratched number

        /// <summary>Strokes of each digit in a 0..1 box (x right, y up), like a hand scratching segments into stone.</summary>
        static readonly float[][] Digit =
        {
            new[] { 0f, 1f, 1f, 1f,  1f, 1f, 1f, 0f,  1f, 0f, 0f, 0f,  0f, 0f, 0f, 1f },   // 0
            new[] { 0.3f, 0.8f, 0.6f, 1f,  0.6f, 1f, 0.6f, 0f },                              // 1
            new[] { 0f, 1f, 1f, 1f,  1f, 1f, 1f, 0.5f,  1f, 0.5f, 0f, 0.5f,  0f, 0.5f, 0f, 0f,  0f, 0f, 1f, 0f },   // 2
            new[] { 0f, 1f, 1f, 1f,  1f, 1f, 1f, 0f,  0.15f, 0.5f, 1f, 0.5f,  0f, 0f, 1f, 0f },   // 3
            new[] { 0f, 1f, 0f, 0.5f,  0f, 0.5f, 1f, 0.5f,  1f, 1f, 1f, 0f },                     // 4
            new[] { 1f, 1f, 0f, 1f,  0f, 1f, 0f, 0.5f,  0f, 0.5f, 1f, 0.5f,  1f, 0.5f, 1f, 0f,  1f, 0f, 0f, 0f },   // 5
            new[] { 1f, 1f, 0f, 1f,  0f, 1f, 0f, 0f,  0f, 0f, 1f, 0f,  1f, 0f, 1f, 0.5f,  1f, 0.5f, 0f, 0.5f },   // 6
            new[] { 0f, 1f, 1f, 1f,  1f, 1f, 0.35f, 0f },                                       // 7
            new[] { 0f, 1f, 1f, 1f,  1f, 1f, 1f, 0f,  1f, 0f, 0f, 0f,  0f, 0f, 0f, 1f,  0f, 0.5f, 1f, 0.5f },   // 8
            new[] { 1f, 0.5f, 0f, 0.5f,  0f, 0.5f, 0f, 1f,  0f, 1f, 1f, 1f,  1f, 1f, 1f, 0f,  1f, 0f, 0f, 0f },   // 9
        };

        /// <summary>The floor's number, big, scratched into the back wall's face: every stroke a little off, a few doubled,
        /// the whole number a little crooked.</summary>
        void ScratchNumber(int number, SeededRandom rng, Material m)
        {
            string s = number.ToString();
            const float digitW = 1.3f, digitH = 2.2f, gap = 0.45f;
            float total = s.Length * digitW + (s.Length - 1) * gap;
            float tilt = rng.Range(-6f, 6f);
            var root = new GameObject("Floor Number").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(rng.Range(-1.5f, 1.5f), 2.1f, RoomHalf - 0.02f);
            root.localRotation = Quaternion.Euler(0f, 0f, tilt);   // strokes are thin boxes: read the right way from inside
            for (int i = 0; i < s.Length; i++)
            {
                var strokes = Digit[s[i] - '0'];
                float x0 = -total / 2f + i * (digitW + gap);
                float dx = rng.Range(-0.08f, 0.08f), dy = rng.Range(-0.1f, 0.1f);
                for (int k = 0; k + 3 < strokes.Length; k += 4)
                {
                    var a = new Vector2(x0 + dx + strokes[k] * digitW, dy + (strokes[k + 1] - 0.5f) * digitH);
                    var b = new Vector2(x0 + dx + strokes[k + 2] * digitW, dy + (strokes[k + 3] - 0.5f) * digitH);
                    a += new Vector2(rng.Range(-0.1f, 0.1f), rng.Range(-0.1f, 0.1f));
                    b += new Vector2(rng.Range(-0.1f, 0.1f), rng.Range(-0.1f, 0.1f));
                    Stroke(root, a, b, rng.Range(0.07f, 0.12f), m);
                    if (rng.Chance(0.35f)) Stroke(root, a + new Vector2(0.06f, -0.05f), b + new Vector2(0.05f, 0.06f), 0.04f, m);   // scratched twice
                }
            }
        }

/// <summary>About one floor in five: a spell scratched into a side wall long ago (which one depends on the zone).</summary>
        void WallWriting(PitWorld world, Look look)
        {
            var rng = new SeededRandom(world.Data.seed, "pit/writing:" + Floor);
            bool has = rng.Chance(0.22f);
            if (look.manager == null) return;
            var zone = world.Zone(Floor);
            string[] pool = zone == PitZone.Ledge ? new[] { "ember", "purge" } : zone == PitZone.Drip ? new[] { "stillness", "purge" }
                          : zone == PitZone.Rot ? new[] { "ratsense", "stillness" } : new[] { "ratsense", "ember" };
            string pick = has ? rng.Pick(pool) : null;
            // the second floor of the gas's order always has Ember cut into its wall: a mage gets his one fighting spell
            // there (2026-11-07, the user: "I'm a mage and everyone beats me")
            // — but only once the gas has brought him there (the user: "only after the gas, when I wake on 30")
            if (Floor == PitWorld.EmberFloor && world.GassedTo(PitWorld.EmberFloor)) pick = "ember";
            if (pick == null) return;
            string spell = "skill_pit_" + pick;
            var root = new GameObject("Wall Writing").transform;
            root.SetParent(transform, false);
            bool east = rng.Chance(0.5f);
            root.localPosition = new Vector3(east ? RoomHalf - 0.03f : -RoomHalf + 0.03f, 1.6f, rng.Range(-(RoomHalf - 2.5f), RoomHalf - 2.5f));
            root.localRotation = Quaternion.Euler(0f, east ? 90f : -90f, 0f);   // local +z into the wall, x along it
            for (int i = 0; i < 26; i++)
            {
                var a = new Vector2(rng.Range(-0.9f, 0.9f), rng.Range(-0.55f, 0.55f));
                var b = a + new Vector2(rng.Range(-0.25f, 0.25f), rng.Range(-0.2f, 0.2f));
                Stroke(root, a, b, rng.Range(0.025f, 0.05f), look.scratch);
            }
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(2f, 1.3f, 0.3f);
            root.gameObject.layer = look.interactLayer;
            root.gameObject.AddComponent<PitWallWriting>().Init(look.manager, spell);
        }

                static void Stroke(Transform root, Vector2 a, Vector2 b, float width, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = "Scratch";
            g.transform.SetParent(root, false);
            var d = b - a;
            g.transform.localPosition = new Vector3((a.x + b.x) / 2f, (a.y + b.y) / 2f, 0f);
            g.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            g.transform.localScale = new Vector3(d.magnitude + width * 0.6f, width, 0.3f);   // deep enough to show over the rough blocks
            g.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}
