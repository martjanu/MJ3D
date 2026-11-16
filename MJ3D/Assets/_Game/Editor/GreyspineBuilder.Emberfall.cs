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
            (string kit, float r, float deg, Vector3 solid)[] plan =
            {
                ("GK_MageTower", 31f, 100f, new Vector3(4.2f, 11f, 4.2f)),
                ("GK_House", 28f, 140f, new Vector3(7f, 6f, 5f)), ("GK_HouseSmall", 27f, 165f, new Vector3(5f, 5f, 4f)),
                ("GK_House", 29f, 205f, new Vector3(7f, 6f, 5f)), ("GK_HouseSmall", 27f, 232f, new Vector3(5f, 5f, 4f)),
                ("GK_House", 29f, 258f, new Vector3(7f, 6f, 5f)), ("GK_Smithy", 20f, 112f, new Vector3(6f, 3.2f, 4f)),
                ("GK_HouseSmall", 33f, 120f, new Vector3(5f, 5f, 4f)), ("GK_House", 34f, 220f, new Vector3(7f, 6f, 5f)),
                ("GK_House", 34f, 8f, new Vector3(7f, 6f, 5f)), ("GK_HouseSmall", 34f, 338f, new Vector3(5f, 5f, 4f)),
                ("GK_House", 34f, 35f, new Vector3(7f, 6f, 5f)), ("GK_HouseSmall", 33f, 62f, new Vector3(5f, 5f, 4f)),
                ("GK_HouseSmall", 33f, 312f, new Vector3(5f, 5f, 4f)),
            };
            foreach (var b in plan)
            {
                var at = Polar(b.r, b.deg);
                if (NearWay(sh, c + at, 9f + Mathf.Max(b.solid.x, b.solid.z) * 0.5f)) { Debug.Log("[Emberfall] " + b.kit + " at " + b.deg + "° is on the way: skipped"); continue; }
                var go = Piece(b.kit, root, at, Face(at, Vector3.zero), sh, c);
                if (go != null) Solid(go, new Vector3(0f, b.solid.y / 2f, 0f), b.solid);
            }
            // his house: a walk-in cabin on the west side
            HeroHouse(root, sh, c, Polar(24f, 186f));
            // the square: the well, benches, stalls, lamps and braziers
            var well = Piece("GK_Well", root, Vector3.zero, 0f, sh, c);
            if (well != null) { Solid(well, new Vector3(0f, 0.5f, 0f), new Vector3(2f, 1f, 2f)); Service(well.transform, ServicePoint.Fountain, 2.6f); }
            foreach (float deg in new[] { 30f, 150f }) Piece("GK_Bench", root, Polar(4.5f, deg), Face(Polar(4.5f, deg), Vector3.zero), sh, c);
            foreach (float deg in new[] { 205f, 240f, 275f })
            {
                var at = Polar(15f, deg);
                if (NearWay(sh, c + at, 6f)) continue;
                var st = Piece("GK_Stall", root, at, Face(at, Vector3.zero), sh, c);
                if (st != null) Solid(st, new Vector3(0f, 0.5f, -0.5f), new Vector3(2.6f, 1f, 0.8f));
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
            }
            for (int i = 0; i < 4; i++) { var at = Polar(36f, 140f + i * 40f); if (!NearWay(sh, c + at, 6f)) Piece("GK_Woodpile", root, at, Face(at, Vector3.zero), sh, c); }
            ChopBlock(root, sh, c);
            EmberfallFolk(root, sh, c);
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

        /// <summary>His house: Emberfall's own walk-in cabin (GK_Cabin; until 2026-11-09 the forest kit's hut), its door to the square; a bed (sleep, save), a hearth that
        /// warms and cooks, a chest (the storage), and a roof that keeps the weather out.</summary>
        static void HeroHouse(Transform root, Shape sh, Vector3 c, Vector3 at)
        {
            var hut = Piece("GK_Cabin", root, at, Face(at, Vector3.zero), sh, c);
            if (hut == null) return;
            hut.name = "His House";
            var t = hut.transform;
            // the cabin's walls (5 x 4 m inside, the door gap at +Z)
            foreach (var (pos, size) in new[] { (new Vector3(0f, 1.3f, -2.1f), new Vector3(5.6f, 2.6f, 0.4f)), (new Vector3(-2.6f, 1.3f, 0f), new Vector3(0.4f, 2.6f, 4.6f)),
                                                (new Vector3(2.6f, 1.3f, 0f), new Vector3(0.4f, 2.6f, 4.6f)), (new Vector3(-1.75f, 1.3f, 2.1f), new Vector3(2.1f, 2.6f, 0.4f)),
                                                (new Vector3(1.75f, 1.3f, 2.1f), new Vector3(2.1f, 2.6f, 0.4f)) })
                Solid(hut, pos, size);
            var bed = Kit("GK_CabinBed", t, new Vector3(-1.55f, 0.1f, -0.9f), 0f, 1f, false);
            if (bed != null) Service(bed.transform, GreyspineStory.HouseBedService, 2.2f);
            var hearth = Kit("GK_CabinHearth", t, new Vector3(1.6f, 0.1f, -1.4f), 0f, 1f, false);
            if (hearth != null)
            {
                Service(hearth.transform, ServicePoint.Hearth, 2.2f);
                Lamp(hearth.transform, new Vector3(0f, 0.8f, 0.3f), 6f, 1.8f, true);
                var w = new GameObject("Warmth"); w.transform.SetParent(hearth.transform, false); w.AddComponent<WarmthSource>().radius = 3f;
            }
            var chest = Kit("GK_CabinChest", t, new Vector3(1.8f, 0.1f, 0.9f), -90f, 1f, false);
            if (chest != null) Service(chest.transform, UI.StorageWindow.ServiceId, 2.2f);
            var roof = new GameObject("Under the Roof"); roof.transform.SetParent(t, false); roof.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            roof.AddComponent<BoxCollider>().size = new Vector3(4.8f, 3f, 3.8f);
            roof.AddComponent<ShelterZone>();
            roof.layer = LayerMask.NameToLayer("Trigger");
        }
    }
}
