using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Core;
using Ashvale.Interaction;
using Ashvale.Items;
using Ashvale.World;
using UnityEngine;

namespace Ashvale.Dungeon
{
    /// <summary>
    /// The Temple of the Sun's own furniture on top of the generated floors:
    /// - five SUN-SEALED CHESTS (gold, glowing) each holding one temple spell tome: floor 1 one, floors 2 and 3 two
    ///   each, in the far side chambers. A looted chest is gone for good (story flag per tome);
    /// - the TOMB WARDEN, an archer mini-boss guarding the stairs down on its floor (until killed);
    /// - the SUN HALL around the Mummy Priest on the top floor: a golden sun disc in the floor, a ring of
    ///   sandstone columns, fire braziers and a stepped altar behind the priest.
    /// </summary>
    public static class TempleFeatures
    {
        /// <summary>The five tomes, in the order the chests hand them out (floor 1, 2, 2, 3, 3).</summary>
        public static readonly string[] Tomes =
        {
            "item_book_skill_fireball_2", "item_book_skill_chainlightning_2", "item_book_skill_meteor",
            "item_book_skill_life_drain", "item_book_skill_frost_lance",
        };
        static readonly int[][] PerFloor = { new[] { 0 }, new[] { 1, 2 }, new[] { 3, 4 } };
        public static string TomeFlag(int i) => "temple_tome_" + i;
        public const string WardenDeadFlag = "temple_warden_dead";

        static readonly Color Gold = new Color(1f, 0.78f, 0.32f), Stone = new Color(0.86f, 0.74f, 0.55f), DarkStone = new Color(0.6f, 0.48f, 0.34f);

        // ------------------------------------------------------------ chests

        public static void SunChests(FloorLayout layout, Transform props, int floor)
        {
            if (floor < 1 || floor > PerFloor.Length) return;
            var s = GameSession.Current;
            Services.TryGet(out GameDatabase db);
            if (db == null) return;
            var cells = FarChambers(layout, PerFloor[floor - 1].Length);
            for (int k = 0; k < PerFloor[floor - 1].Length && k < cells.Count; k++)
            {
                int tome = PerFloor[floor - 1][k];
                if (s != null && s.Flags.Has(TomeFlag(tome))) continue;
                var book = db.FindItem(Tomes[tome]);
                if (book == null) continue;
                var root = PropFactory.InteractableRoot("Sun-sealed Chest", props, layout.CellToWorld(cells[k]), new Vector3(1.4f, 1.1f, 1f));
                Chest(root.transform);
                var loot = root.AddComponent<Corpse>();
                loot.SetTitle("Sun-sealed Chest");
                loot.AddItem(new ItemInstance(book, 1));
                int id = tome;
                loot.Changed += () =>
                {
                    if (!loot.IsEmpty) return;
                    var ss = GameSession.Current;
                    if (ss != null) ss.Flags.Set(TomeFlag(id), true);
                };
            }
        }

        /// <summary>Chamber centres far from the stairs up (dead ends first), not the stairs chambers.</summary>
        static List<Vector2Int> FarChambers(FloorLayout layout, int count)
        {
            var list = new List<int>();
            for (int i = 0; i < layout.chambers.Count; i++)
            {
                if (i == layout.arrivalChamber || i == layout.departureChamber || i == layout.safeZoneChamber) continue;
                if (!layout.IsOpen(layout.chambers[i].center) || layout.Distance(layout.chambers[i].center) < 0) continue;
                list.Add(i);
            }
            list.Sort((a, b) =>
            {
                var ca = layout.chambers[a]; var cb = layout.chambers[b];
                int da = layout.Distance(ca.center) + (ca.IsDeadEnd ? 1000 : 0), dbb = layout.Distance(cb.center) + (cb.IsDeadEnd ? 1000 : 0);
                return dbb.CompareTo(da);
            });
            var used = new HashSet<Vector2Int>();
            foreach (var c in layout.chests) used.Add(c.cell);
            var r = new List<Vector2Int>();
            foreach (var i in list)
            {
                var c = layout.chambers[i].center;
                if (used.Contains(c)) c += new Vector2Int(1, 1);
                if (!layout.IsOpen(c)) continue;
                r.Add(c);
                if (r.Count >= count) break;
            }
            return r;
        }

        static void Chest(Transform root)
        {
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.38f, 0f), new Vector3(1.25f, 0.76f, 0.85f), Mat(new Color(0.55f, 0.36f, 0.16f)), true);
            Part(PrimitiveType.Cube, root, new Vector3(0f, 0.82f, 0f), new Vector3(1.32f, 0.16f, 0.92f), Mat(Gold, 0.7f, 0.85f), true);
            for (int s = -1; s <= 1; s += 2) Part(PrimitiveType.Cube, root, new Vector3(0.48f * s, 0.42f, 0f), new Vector3(0.1f, 0.84f, 0.9f), Mat(Gold, 0.7f, 0.85f), true);
            var sun = Part(PrimitiveType.Cylinder, root, new Vector3(0f, 0.45f, 0.44f), new Vector3(0.36f, 0.02f, 0.36f), Glow(Gold, 2.2f), true);
            sun.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var lg = new GameObject("Glow"); lg.transform.SetParent(root, false); lg.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = Gold; l.range = 6f; l.intensity = 2f; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------ warden

        public static EnemyAI SpawnWarden(EnemyAI prefab, EnemyDefinition warden, FloorLayout layout, Transform parent, Transform staging)
        {
            var s = GameSession.Current;
            if (warden == null || prefab == null || (s != null && s.Flags.Has(WardenDeadFlag))) return null;
            // just before the stairs down, facing the way you come in
            Vector3 stairs = layout.CellToWorld(layout.stairsDown);
            Vector3 pos = stairs + new Vector3(2.5f, 0f, 2.5f);
            if (UnityEngine.AI.NavMesh.SamplePosition(pos, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) pos = hit.position;
            var e = EnemyFactory.Spawn(prefab, warden, pos, 180f, parent, staging);
            e.Damageable.Died += () =>
            {
                var ss = GameSession.Current;
                if (ss != null) ss.Flags.Set(WardenDeadFlag, true);
                UIMessageEvent.Show("The Tomb Warden crumbles. The way up is open.", new Color(1f, 0.85f, 0.5f));
            };
            return e;
        }

        // ------------------------------------------------------------ the sun hall

        /// <summary>Cells of open floor around the priest: a great round hall as big as the Spider Queen's arena.</summary>
        public const float HallRadiusCells = 10f;

        /// <summary>
        /// Before the floor mesh is built: open a wide round hall around the stairs-down chamber (where the priest
        /// waits) so the giant has room to fight. Only opens cells (connectivity can't break), one wall cell kept at
        /// the map edge.
        /// </summary>
        public static void CarveHall(FloorLayout layout)
        {
            var c = layout.stairsDown;
            int r = Mathf.CeilToInt(HallRadiusCells);
            for (int y = c.y - r; y <= c.y + r; y++)
                for (int x = c.x - r; x <= c.x + r; x++)
                {
                    if (x < 1 || y < 1 || x >= layout.width - 1 || y >= layout.height - 1) continue;
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    if (d > HallRadiusCells) continue;
                    int i = y * layout.width + x;
                    if (!layout.open[i]) { layout.open[i] = true; layout.distance[i] = Mathf.Max(0, layout.Distance(c)); }
                }
            if (layout.departureChamber >= 0 && layout.departureChamber < layout.chambers.Count)
                layout.chambers[layout.departureChamber].radius = Mathf.Max(layout.chambers[layout.departureChamber].radius, HallRadiusCells);
        }

        public static void BossHall(FloorLayout layout, Transform props)
        {
            var root = new GameObject("Sun Hall").transform;
            root.SetParent(props, false);
            Vector3 c = layout.CellToWorld(layout.stairsDown);
            float r = 9f;
            if (layout.departureChamber >= 0 && layout.departureChamber < layout.chambers.Count)
                r = Mathf.Clamp(layout.chambers[layout.departureChamber].radius * layout.cellSize, 6f, 24f);

            // the sun disc in the floor: rings of gold and stone, rays
            var stoneM = Mat(Stone); var darkM = Mat(DarkStone); var goldM = Mat(Gold, 0.75f, 0.9f);
            float disc = Mathf.Min(r * 0.45f, 9f);
            Part(PrimitiveType.Cylinder, root, c + Vector3.up * 0.02f, new Vector3(disc * 2f, 0.02f, disc * 2f), darkM);
            Part(PrimitiveType.Cylinder, root, c + Vector3.up * 0.035f, new Vector3(disc * 1.8f, 0.02f, disc * 1.8f), goldM);
            Part(PrimitiveType.Cylinder, root, c + Vector3.up * 0.05f, new Vector3(disc * 1.55f, 0.02f, disc * 1.55f), stoneM);
            Part(PrimitiveType.Cylinder, root, c + Vector3.up * 0.065f, new Vector3(disc * 0.6f, 0.02f, disc * 0.6f), Glow(Gold, 1.4f));
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                var ray = Part(PrimitiveType.Cube, root, c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (disc * 0.55f) + Vector3.up * 0.07f, new Vector3(0.18f, 0.02f, disc * 0.42f), goldM);
                ray.transform.rotation = Quaternion.Euler(0f, a, 0f);
            }

            // columns round the hall, only where the floor is open
            int columns = 14;
            for (int i = 0; i < columns; i++)
            {
                float a = (i + 0.5f) / columns * Mathf.PI * 2f;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 0.82f);
                if (!OpenAround(layout, p, 1)) continue;
                Column(root, p, stoneM, darkM, goldM);
            }

            // braziers on the diagonals
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r * 0.58f);
                if (!OpenAround(layout, p, 0)) continue;
                Brazier(root, p, darkM, goldM);
            }

            // a stepped altar behind the priest (away from the way in)
            Vector3 inDir = layout.CellToWorld(layout.stairsUp) - c; inDir.y = 0f;
            Vector3 back = inDir.sqrMagnitude > 0.01f ? -inDir.normalized : Vector3.forward;
            Vector3 altar = c + back * (r * 0.62f);
            if (OpenAround(layout, altar, 1))
            {
                var a = new GameObject("Altar").transform; a.SetParent(root, false); a.position = altar; a.rotation = Quaternion.LookRotation(-back);
                for (int s = 0; s < 3; s++) Part(PrimitiveType.Cube, a, new Vector3(0f, 0.15f + s * 0.3f, -s * 0.35f), new Vector3(4.2f - s * 0.9f, 0.3f, 2.2f - s * 0.5f), s % 2 == 0 ? stoneM : darkM, true);
                var sun = Part(PrimitiveType.Cylinder, a, new Vector3(0f, 2.6f, -0.9f), new Vector3(1.8f, 0.08f, 1.8f), Glow(Gold, 2.5f), true);
                sun.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                for (int i = 0; i < 8; i++)
                {
                    var spike = Part(PrimitiveType.Cube, a, new Vector3(0f, 2.6f, -0.92f), new Vector3(0.14f, 2.7f, 0.05f), goldM, true);
                    spike.transform.localRotation = Quaternion.Euler(0f, 0f, i * 22.5f);
                }
                var lg = new GameObject("Altar Light"); lg.transform.SetParent(a, false); lg.transform.localPosition = new Vector3(0f, 3f, 0.6f);
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = Gold; l.range = 12f; l.intensity = 2.4f; l.shadows = LightShadows.None;
            }
        }

        static bool OpenAround(FloorLayout layout, Vector3 world, int margin)
        {
            var cell = new Vector2Int(Mathf.FloorToInt(world.x / layout.cellSize), Mathf.FloorToInt(world.z / layout.cellSize));
            for (int dx = -margin; dx <= margin; dx++)
                for (int dy = -margin; dy <= margin; dy++)
                    if (!layout.IsOpen(cell.x + dx, cell.y + dy)) return false;
            return true;
        }

        static void Column(Transform root, Vector3 p, Material stone, Material dark, Material gold)
        {
            var col = new GameObject("Sun Column").transform; col.SetParent(root, false); col.position = p;
            Part(PrimitiveType.Cube, col, new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.4f, 1.2f), dark, true);
            Part(PrimitiveType.Cylinder, col, new Vector3(0f, 2.1f, 0f), new Vector3(0.8f, 1.7f, 0.8f), stone, true);
            Part(PrimitiveType.Cylinder, col, new Vector3(0f, 3.0f, 0f), new Vector3(0.86f, 0.06f, 0.86f), gold, true);
            Part(PrimitiveType.Cube, col, new Vector3(0f, 3.95f, 0f), new Vector3(1.3f, 0.3f, 1.3f), dark, true);
        }

        static void Brazier(Transform root, Vector3 p, Material dark, Material gold)
        {
            var b = new GameObject("Brazier").transform; b.SetParent(root, false); b.position = p;
            Part(PrimitiveType.Cylinder, b, new Vector3(0f, 0.5f, 0f), new Vector3(0.25f, 0.5f, 0.25f), dark, true);
            Part(PrimitiveType.Cylinder, b, new Vector3(0f, 1.05f, 0f), new Vector3(0.9f, 0.12f, 0.9f), gold, true);
            var fire = Part(PrimitiveType.Sphere, b, new Vector3(0f, 1.3f, 0f), new Vector3(0.6f, 0.5f, 0.6f), Glow(new Color(1f, 0.5f, 0.15f), 3.5f), true);
            var lg = new GameObject("Fire Light"); lg.transform.SetParent(b, false); lg.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.25f); l.range = 9f; l.intensity = 2f; l.shadows = LightShadows.None;
            fire.AddComponent<Desert.FireFlicker>().fireLight = l;
        }

        // ------------------------------------------------------------ helpers

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

        static Material Mat(Color c, float smooth = 0.2f, float metal = 0f)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + smooth + metal;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            mats[key] = m;
            return m;
        }

        static Material Glow(Color c, float strength)
        {
            string key = "glow" + ColorUtility.ToHtmlStringRGB(c) + strength;
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * strength);
            mats[key] = m;
            return m;
        }

        /// <summary>A collider-free primitive (world position when <paramref name="local"/> is false).</summary>
        static GameObject Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, bool local = false)
        {
            var g = GameObject.CreatePrimitive(type);
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            if (local) g.transform.localPosition = pos; else g.transform.position = pos;
            g.transform.localScale = scale;
            var rd = g.GetComponent<Renderer>(); rd.sharedMaterial = m;
            return g;
        }
    }
}
