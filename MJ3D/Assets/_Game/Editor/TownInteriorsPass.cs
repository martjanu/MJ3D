using System.Collections.Generic;
using Ashvale.Npc;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter I: every walk-in building looks like what it is, inside and at the door. Runs on the saved Town
    /// scene (after the graybox, dresser, walls, homes and guild-storage passes) and can run again (idempotent).
    /// <list type="bullet">
    /// <item>The three shops are rebuilt deeper (13 m instead of 9, the door and the road side unchanged), their
    /// facades re-tiled, counters, keepers' spots, door lamps and name plates carried over.</item>
    /// <item>Blacksmith — soot-dark panelling, a stone forge with glowing coals and a hood, bellows, an anvil on a
    /// stump, quench barrel, grindstone, tool rack, swords and spears on racks, shields on the wall, an armour stand.</item>
    /// <item>Alchemist — deep violet panelling, bookshelves full of books, an enchanting table with a glowing rune
    /// circle, floating book and crystals, a bubbling cauldron, shelves of coloured bottles, herbs drying, candles.</item>
    /// <item>General Trader — warm green panelling, crate stacks, barrels, sacks of grain, shelves of pots and jars,
    /// bolts of cloth, rolled rugs, a display table with coins, scales on the counter, banners.</item>
    /// <item>Inn — red-brown panelling, a bottle shelf and kegs behind the bar, mugs, chairs, a third table with
    /// benches, a rug by the hearth, a pot over the fire, real stairs, hanging lanterns, banners.</item>
    /// <item>Adventurers' Guild — navy panelling, a blue runner, papers pinned on the notice board, banners and a
    /// guild crest with crossed swords, a spider trophy, a map table, shields and spears, a bookcase, a candle ring.</item>
    /// </list>
    /// Decor along a wall hides together with that wall (seen from the camera side) so it never blocks the view.
    /// Menu: Ashvale / Furnish Town Interiors.
    /// </summary>
    public static class TownInteriorsPass
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";
        const string MatDir = "Assets/_Game/Materials/Town/Interiors";
        const string MD = "Assets/_Game/Art/Kenney/MiniDungeon/", FT = "Assets/_Game/Art/Kenney/FantasyTown/", DS = "Assets/_Game/Art/Kenney/Desert/";
        const string DecorName = "Interior Decor";

        // shop shells: local width (across the door) x height x depth (door on local -z)
        const float ShopW = 8f, ShopH = 4.5f, ShopD = 13f, Th = 0.4f, Gap = 2.4f, DoorH = 2.8f;
        const float ShopFrontX = -20.5f;   // the shops' door wall stays on the market road

        static int wallLayer, groundLayer;
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static System.Random rng;
        // decor that sits against a wall: hidden together with it while the hero is inside
        static readonly List<Renderer> hugR = new List<Renderer>();
        static readonly List<Vector3> hugN = new List<Vector3>();

        [MenuItem("Ashvale/Furnish Town Interiors")]
        public static void RunMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Run();
        }

        public static void Run()
        {
            var scene = BuilderUtil.OpenScene(ScenePath);
            wallLayer = LayerMask.NameToLayer("Wall");
            groundLayer = LayerMask.NameToLayer("Ground");
            mats.Clear();
            rng = new System.Random(7);
            var buildings = GameObject.Find("Town/Buildings");
            if (buildings == null) { Debug.LogError("[Interiors] Town/Buildings not found"); return; }
            var b = buildings.transform;

            var smith = RebuildShop(b, "Blacksmith", 7f);
            var alch = RebuildShop(b, "Alchemist", -3.5f);
            var trader = RebuildShop(b, "General Trader", -14f);
            ClearTreesIn(new Rect(ShopFrontX - ShopD - 1.5f, -19.5f, ShopD + 1.5f, 32f));

            Furnish(smith, Smith);
            Furnish(alch, Alchemist);
            Furnish(trader, Trader);
            Furnish(b.Find("Inn"), Inn);
            Furnish(b.Find("Adventurers' Guild"), Guild);
            TownKitDresser.DressTown();   // the rebuilt shops get the building kit again

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Interiors] the town's shops, inn and guild are furnished.");
        }

        // =====================================================================================================
        // shells
        // =====================================================================================================

        /// <summary>Rebuild a shop deeper, keeping its door on the road, its counter, keeper spots, lamp and name plate.</summary>
        static Transform RebuildShop(Transform parent, string name, float cz)
        {
            var old = parent.Find(name);
            if (old == null) { Debug.LogWarning("[Interiors] no " + name); return null; }
            // materials and texture tiling of the old shell
            Material wallM = R(old, "Wall Back"), floorM = R(old, "Floor"), roofM = R(old.Find("Roof"), "Roof"), counterM = R(old, "Counter");
            var tiling = new Dictionary<string, float>();
            foreach (var wt in old.GetComponentsInChildren<WorldTiling>(true))
            {
                var r = wt.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != null) tiling[r.sharedMaterial.name] = wt.metersPerTile;
            }

            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(ShopFrontX - ShopD / 2f, 0f, cz);
            root.rotation = old.rotation;   // door on the east side (yaw -90)
            root.SetSiblingIndex(old.GetSiblingIndex());

            // carried over: the lamp by the door, the name plate, the counter's service point and the NPC spots
            GameObject plate = null;
            foreach (Transform c in new List<Transform>(Children(old)))
            {
                if (c.name == "Lamp") { c.SetParent(root, false); c.localPosition = new Vector3(Gap / 2f + 0.9f, 0f, -ShopD / 2f - 1f); }
                else if (c.name == "Name Plate") { c.SetParent(root, false); plate = c.gameObject; }
                else if (c.GetComponent<ServicePoint>() != null) { c.SetParent(root, false); c.localPosition = new Vector3(0f, c.localPosition.y, -0.8f); }
                else if (c.GetComponent<NpcSpot>() != null)
                {
                    c.SetParent(root, false);
                    var id = c.GetComponent<NpcSpot>().id;
                    if (id == "smith_anvil") { c.localPosition = new Vector3(0.95f, 0f, 2.75f); c.localRotation = Quaternion.identity; }
                    else { c.localPosition = new Vector3(0f, 0f, 1.3f); c.localRotation = Quaternion.Euler(0f, 180f, 0f); }   // behind the counter
                }
            }
            Object.DestroyImmediate(old.gameObject);

            float w = ShopW, d = ShopD, h = ShopH;
            var walls = new List<Renderer>(); var normals = new List<Vector3>();
            System.Action<string, Vector3, Vector3, Vector3> wallPart = (n, pos, sz, normal) =>
            {
                var g = Box(n, root, pos, sz, wallM, true, wallLayer);
                Tile(g, tiling);
                walls.Add(g.GetComponent<Renderer>()); normals.Add(normal);
            };
            wallPart("Wall Back", new Vector3(0f, h / 2f, d / 2f - Th / 2f), new Vector3(w, h, Th), Vector3.forward);
            wallPart("Wall Left", new Vector3(-w / 2f + Th / 2f, h / 2f, 0f), new Vector3(Th, h, d - 2f * Th), Vector3.left);
            wallPart("Wall Right", new Vector3(w / 2f - Th / 2f, h / 2f, 0f), new Vector3(Th, h, d - 2f * Th), Vector3.right);
            float seg = (w - Gap) / 2f;
            wallPart("Wall Front L", new Vector3(-w / 2f + seg / 2f, h / 2f, -d / 2f + Th / 2f), new Vector3(seg, h, Th), Vector3.back);
            wallPart("Wall Front R", new Vector3(w / 2f - seg / 2f, h / 2f, -d / 2f + Th / 2f), new Vector3(seg, h, Th), Vector3.back);
            wallPart("Lintel", new Vector3(0f, DoorH + (h - DoorH) / 2f, -d / 2f + Th / 2f), new Vector3(Gap, h - DoorH, Th), Vector3.back);
            // the counter across the middle of the room: the shop in front, the workshop or storeroom behind
            Box("Counter", root, new Vector3(0f, 0.5f, 0.3f), new Vector3(3.2f, 1f, 0.8f), counterM, true, wallLayer);
            var floor = Box("Floor", root, new Vector3(0f, 0.05f, 0f), new Vector3(w - 0.1f, 0.1f, d - 0.1f), floorM, true, groundLayer);
            Tile(floor, tiling);

            float span = Mathf.Min(w, d) + 0.8f, len = Mathf.Max(w, d) + 0.6f;
            var roofRoot = new GameObject("Roof").transform;
            roofRoot.SetParent(root, false);
            roofRoot.localPosition = new Vector3(0f, h, 0f);
            roofRoot.localRotation = Quaternion.Euler(0f, w >= d ? 90f : 0f, 0f);
            roofRoot.localScale = new Vector3(1f, 0.5f, 1f);
            float s = span / Mathf.Sqrt(2f);
            var roof = Box("Roof", roofRoot, Vector3.zero, new Vector3(s, s, len), roofM, false);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var ceiling = Box("Ceiling", root, new Vector3(0f, h - 0.05f, 0f), new Vector3(w, 0.1f, d), wallM, false);
            Tile(ceiling, tiling);
            if (plate != null) plate.transform.localPosition = new Vector3(0f, h + span * 0.25f + 1.3f, 0f);
            PLight(root, "Light", new Vector3(0f, h - 1f, 0f), new Color(1f, 0.82f, 0.6f), 1.4f, Mathf.Max(w, d) + 2f);

            var bi = root.gameObject.AddComponent<BuildingInterior>();
            bi.interiorSize = new Vector3(w - 2f * Th, h, d - 2f * Th);
            bi.roof = new[] { roof.GetComponent<Renderer>(), ceiling.GetComponent<Renderer>() };
            bi.walls = walls.ToArray();
            bi.wallNormals = normals.ToArray();
            bi.hideWhenInside = plate != null ? new[] { plate } : new GameObject[0];
            TownDresser.DressShell(bi, new System.Random(name.GetHashCode() & 0xffff));
            root.gameObject.isStatic = true;
            return root;
        }

        static IEnumerable<Transform> Children(Transform t) { foreach (Transform c in t) yield return c; }

        static Material R(Transform parent, string child)
        {
            var c = parent != null ? parent.Find(child) : null;
            var r = c != null ? c.GetComponent<Renderer>() : null;
            return r != null ? r.sharedMaterial : null;
        }

        static void Tile(GameObject g, Dictionary<string, float> tiling)
        {
            var r = g.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null || !tiling.TryGetValue(r.sharedMaterial.name, out var m)) return;
            var wt = g.AddComponent<WorldTiling>(); wt.metersPerTile = m; wt.Apply();
        }

        /// <summary>Trees and scatter standing where a shop now reaches.</summary>
        static void ClearTreesIn(Rect area)
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (t == null) continue;
                bool tree = t.name == "Tree", scatter = t.parent != null && t.parent.name == "Scatter";
                if (!tree && !scatter) continue;
                if (!area.Contains(new Vector2(t.position.x, t.position.z))) continue;
                Object.DestroyImmediate(t.gameObject); n++;
            }
            if (n > 0) Debug.Log("[Interiors] cleared " + n + " trees/scatter from the shops' new footprint");
        }

        // =====================================================================================================
        // furnishing
        // =====================================================================================================

        static void Furnish(Transform building, System.Action<Transform, BuildingInterior> fill)
        {
            if (building == null) return;
            var bi = building.GetComponent<BuildingInterior>();
            var old = building.Find(DecorName); if (old != null) Object.DestroyImmediate(old.gameObject);
            var decor = new GameObject(DecorName).transform; decor.SetParent(building, false);
            hugR.Clear(); hugN.Clear();
            fill(decor, bi);
            if (bi == null) return;
            // drop renderers of an earlier run (destroyed), add this run's wall decor
            var wr = new List<Renderer>(); var wn = new List<Vector3>();
            for (int i = 0; i < bi.walls.Length; i++) if (bi.walls[i] != null) { wr.Add(bi.walls[i]); wn.Add(bi.wallNormals[i]); }
            wr.AddRange(hugR); wn.AddRange(hugN);
            bi.walls = wr.ToArray(); bi.wallNormals = wn.ToArray();
            EditorUtility.SetDirty(bi);
        }

        /// <summary>Everything under this object hides with the wall whose outward (local) normal is n.</summary>
        static T Hug<T>(T obj, Vector3 n) where T : Component
        {
            foreach (var r in obj.GetComponentsInChildren<Renderer>()) { hugR.Add(r); hugN.Add(n); }
            return obj;
        }

        static GameObject Hug(GameObject obj, Vector3 n) { Hug(obj.transform, n); return obj; }

        /// <summary>Panelling round the inside of the walls (the room's own colours) with a trim on top.</summary>
        static void Wainscot(Transform decor, BuildingInterior bi, Material panel, Material trim, float height = 1.15f)
        {
            float ix = bi.interiorSize.x / 2f, iz = bi.interiorSize.z / 2f;
            const float t = 0.05f;
            var g = new GameObject("Panelling").transform; g.SetParent(decor, false);
            System.Action<Vector3, Vector3, Vector3> part = (pos, size, n) =>
            {
                Hug(Box("Panel", g, pos, size, panel, false), n);
                Hug(Box("Trim", g, pos + Vector3.up * (height / 2f + 0.03f) + n * 0.01f, size + new Vector3(Mathf.Abs(n.z) > 0.5f ? 0f : 0.04f, -height + 0.06f, Mathf.Abs(n.x) > 0.5f ? 0f : 0.04f), trim, false), n);
            };
            float y = 0.1f + height / 2f;
            part(new Vector3(0f, y, iz - t / 2f), new Vector3(ix * 2f, height, t), Vector3.forward);
            part(new Vector3(-ix + t / 2f, y, 0f), new Vector3(t, height, iz * 2f), Vector3.left);
            part(new Vector3(ix - t / 2f, y, 0f), new Vector3(t, height, iz * 2f), Vector3.right);
            float seg = ix - Gap / 2f;
            part(new Vector3(-ix + seg / 2f, y, -iz + t / 2f), new Vector3(seg, height, t), Vector3.back);
            part(new Vector3(ix - seg / 2f, y, -iz + t / 2f), new Vector3(seg, height, t), Vector3.back);
        }

        // ------------------------------------------------------------------------------------ blacksmith

        static void Smith(Transform d, BuildingInterior bi)
        {
            var soot = M("Soot Panel", 0.17f, 0.15f, 0.14f); var trim = M("Iron Trim", 0.32f, 0.3f, 0.3f, 0.5f);
            var stone = M("Forge Stone", 0.3f, 0.28f, 0.27f); var iron = M("Iron Dark", 0.13f, 0.13f, 0.14f, 0.55f);
            var wood = M("Smith Wood", 0.36f, 0.24f, 0.15f); var leather = M("Leather", 0.4f, 0.24f, 0.13f);
            var coal = M("Coal", 0.06f, 0.06f, 0.06f); var ember = MGlow("Embers", new Color(1f, 0.42f, 0.1f), 3.5f);
            var steel = M("Steel", 0.62f, 0.64f, 0.68f, 0.75f); var water = M("Quench Water", 0.12f, 0.22f, 0.28f, 0.9f);
            Wainscot(d, bi, soot, trim, 1.3f);
            ShopSign(d, bi, "smith");
            Box("Soot Stain", d, new Vector3(-2.2f, 0.105f, 4.4f), new Vector3(3.2f, 0.01f, 2.6f), coal, false);

            // the forge in the back corner: stone hearth, glowing coals, hood and flue, bellows
            var forge = new GameObject("Forge").transform; forge.SetParent(d, false); forge.localPosition = new Vector3(-2.35f, 0f, 4.95f);
            Box("Hearth", forge, new Vector3(0f, 0.55f, 0f), new Vector3(2.3f, 1.1f, 1.7f), stone, true, wallLayer);
            var coals = Box("Coals", forge, new Vector3(0f, 1.13f, -0.05f), new Vector3(1.8f, 0.1f, 1.2f), ember, false);
            Box("Coal Lumps", forge, new Vector3(0.2f, 1.2f, 0.1f), new Vector3(1.2f, 0.08f, 0.8f), coal, false);
            Box("Hood", forge, new Vector3(0f, 2.55f, 0.1f), new Vector3(2.5f, 0.5f, 1.9f), stone, false);
            Box("Flue", forge, new Vector3(0f, 3.5f, 0.35f), new Vector3(1f, 1.6f, 1f), stone, false);
            Box("Hood Rim", forge, new Vector3(0f, 2.3f, -0.85f), new Vector3(2.55f, 0.12f, 0.1f), iron, false);
            var fl = PLight(forge, "Forge Light", new Vector3(0f, 1.6f, -0.9f), new Color(1f, 0.45f, 0.15f), 3f, 7.5f);
            var flick = coals.AddComponent<Desert.FireFlicker>(); flick.fireLight = fl;
            Hug(forge, Vector3.forward);
            var bellows = new GameObject("Bellows").transform; bellows.SetParent(d, false); bellows.localPosition = new Vector3(-0.75f, 0f, 5.4f);
            Box("Bag", bellows, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.32f, 0.9f), leather, false);
            Box("Board", bellows, new Vector3(0f, 1.03f, 0f), new Vector3(0.6f, 0.05f, 0.95f), wood, false);
            Box("Nozzle", bellows, new Vector3(-0.4f, 0.85f, 0f), new Vector3(0.4f, 0.1f, 0.1f), iron, false);
            Box("Stand", bellows, new Vector3(0f, 0.35f, 0f), new Vector3(0.5f, 0.7f, 0.6f), wood, false);
            Hug(bellows, Vector3.forward);
            for (int i = 0; i < 7; i++) Sphere("Coal", d, new Vector3(-3.1f + (float)rng.NextDouble() * 0.7f, 0.15f, 3.3f + (float)rng.NextDouble() * 0.7f), Vector3.one * (0.22f + (float)rng.NextDouble() * 0.15f), coal);

            // the anvil on its stump, a hammer on it
            var anvil = new GameObject("Anvil").transform; anvil.SetParent(d, false); anvil.localPosition = new Vector3(0.95f, 0f, 3.5f); anvil.localRotation = Quaternion.Euler(0f, 15f, 0f);
            Cyl("Stump", anvil, new Vector3(0f, 0.3f, 0f), new Vector3(0.75f, 0.3f, 0.75f), wood);
            Box("Foot", anvil, new Vector3(0f, 0.66f, 0f), new Vector3(0.55f, 0.12f, 0.4f), iron, false);
            Box("Waist", anvil, new Vector3(0f, 0.8f, 0f), new Vector3(0.3f, 0.2f, 0.28f), iron, false);
            Box("Face", anvil, new Vector3(-0.05f, 0.96f, 0f), new Vector3(0.75f, 0.16f, 0.34f), iron, false);
            var horn = Cyl("Horn", anvil, new Vector3(0.45f, 0.97f, 0f), new Vector3(0.16f, 0.17f, 0.16f), iron); horn.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Cyl("Hammer Handle", anvil, new Vector3(-0.1f, 1.08f, 0.05f), new Vector3(0.05f, 0.22f, 0.05f), wood).transform.localRotation = Quaternion.Euler(0f, 30f, 90f);
            Box("Hammer Head", anvil, new Vector3(0.12f, 1.1f, 0.18f), new Vector3(0.1f, 0.1f, 0.2f), steel, false);
            var ac = anvil.gameObject.AddComponent<BoxCollider>(); ac.center = new Vector3(0f, 0.5f, 0f); ac.size = new Vector3(0.8f, 1f, 0.8f); anvil.gameObject.layer = wallLayer;
            // a glowing blade on the anvil, half-forged
            Box("Hot Blade", anvil, new Vector3(-0.15f, 1.06f, -0.06f), new Vector3(0.5f, 0.025f, 0.07f), MGlow("Hot Iron", new Color(1f, 0.35f, 0.08f), 2.2f), false);

            // quench barrel and grindstone by the right wall
            var quench = K(MD + "barrel.fbx", d, new Vector3(2.9f, 0f, 5.2f), 0f, 1.0f, true);
            if (quench != null) { Cyl("Water", quench.transform.parent, new Vector3(2.9f, 1.0f, 5.2f), new Vector3(0.62f, 0.01f, 0.62f), water); Hug(quench, Vector3.right); }
            var grind = new GameObject("Grindstone").transform; grind.SetParent(d, false); grind.localPosition = new Vector3(2.95f, 0f, 2.3f);
            Box("Frame L", grind, new Vector3(0f, 0.4f, -0.25f), new Vector3(0.1f, 0.8f, 0.1f), wood, false);
            Box("Frame R", grind, new Vector3(0f, 0.4f, 0.25f), new Vector3(0.1f, 0.8f, 0.1f), wood, false);
            var wheel = Cyl("Wheel", grind, new Vector3(0f, 0.85f, 0f), new Vector3(0.75f, 0.06f, 0.75f), M("Grindstone", 0.55f, 0.53f, 0.5f)); wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Box("Treadle", grind, new Vector3(-0.35f, 0.08f, 0f), new Vector3(0.6f, 0.05f, 0.25f), wood, false);
            Hug(grind, Vector3.right);

            // tools hung on the back wall
            var tools = new GameObject("Tool Rack").transform; tools.SetParent(d, false); tools.localPosition = new Vector3(1.2f, 0f, 6.0f);
            Box("Board", tools, new Vector3(0f, 2.1f, 0f), new Vector3(2.2f, 1.1f, 0.06f), wood, false);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.85f + i * 0.42f;
                Cyl("Handle", tools, new Vector3(x, 2.05f, -0.08f), new Vector3(0.05f, 0.32f, 0.05f), wood);
                if (i % 2 == 0) Box("Hammer", tools, new Vector3(x, 2.4f, -0.08f), new Vector3(0.22f, 0.1f, 0.1f), iron, false);
                else { Box("Tong A", tools, new Vector3(x - 0.04f, 2.45f, -0.08f), new Vector3(0.03f, 0.3f, 0.04f), iron, false); Box("Tong B", tools, new Vector3(x + 0.04f, 2.45f, -0.08f), new Vector3(0.03f, 0.3f, 0.04f), iron, false); }
            }
            Hug(tools, Vector3.forward);

            // the shop front: a sword rack on the left wall, shields on the right, an armour stand, a barrel of blades
            var rack = new GameObject("Weapon Rack").transform; rack.SetParent(d, false); rack.localPosition = new Vector3(-3.45f, 0f, -3.2f); rack.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Box("Rail Low", rack, new Vector3(0f, 0.35f, 0.05f), new Vector3(3.4f, 0.12f, 0.25f), wood, false);
            Box("Rail High", rack, new Vector3(0f, 1.25f, -0.05f), new Vector3(3.4f, 0.1f, 0.12f), wood, false);
            for (int i = 0; i < 5; i++) K(MD + "weapon-sword.fbx", rack, new Vector3(-1.4f + i * 0.55f, 0.35f, 0.02f), 0f, 1.2f, false);
            for (int i = 0; i < 2; i++) K(MD + "weapon-spear.fbx", rack, new Vector3(1.35f + i * 0.25f, 0f, 0.05f), 0f, 2.3f, false);
            Hug(rack, Vector3.left);
            var shields = new GameObject("Shields").transform; shields.SetParent(d, false);
            string[] sh = { "shield-round.fbx", "shield-rectangle.fbx", "shield-round.fbx", "shield-rectangle.fbx" };
            for (int i = 0; i < sh.Length; i++)
            {
                var g = K(MD + sh[i], shields, new Vector3(3.3f, 1.45f + (i % 2) * 0.15f, -5.1f + i * 1.15f), 90f, 0.85f, false);
                Flush(g, d, Vector3.right, bi.interiorSize.x / 2f - 0.06f);
            }
            Hug(shields, Vector3.right);
            var stand = new GameObject("Armour Stand").transform; stand.SetParent(d, false); stand.localPosition = new Vector3(2.75f, 0f, -0.9f); stand.localRotation = Quaternion.Euler(0f, -120f, 0f);
            Box("Base", stand, new Vector3(0f, 0.05f, 0f), new Vector3(0.6f, 0.1f, 0.6f), wood, false);
            Box("Post", stand, new Vector3(0f, 0.7f, 0f), new Vector3(0.08f, 1.3f, 0.08f), wood, false);
            Box("Breastplate", stand, new Vector3(0f, 1.35f, 0f), new Vector3(0.55f, 0.6f, 0.32f), steel, false);
            Box("Pauldron L", stand, new Vector3(-0.36f, 1.6f, 0f), new Vector3(0.2f, 0.14f, 0.34f), steel, false);
            Box("Pauldron R", stand, new Vector3(0.36f, 1.6f, 0f), new Vector3(0.2f, 0.14f, 0.34f), steel, false);
            Sphere("Helm", stand, new Vector3(0f, 1.88f, 0f), new Vector3(0.36f, 0.34f, 0.38f), steel);
            Box("Visor", stand, new Vector3(0f, 1.86f, 0.17f), new Vector3(0.26f, 0.04f, 0.04f), iron, false);
            Hug(stand, Vector3.right);
            var tub = K(MD + "barrel.fbx", d, new Vector3(-2.75f, 0f, -5.3f), 0f, 0.95f, true);
            if (tub != null) for (int i = 0; i < 3; i++) K(MD + "weapon-sword.fbx", d, new Vector3(-2.85f + i * 0.12f, 0.55f, -5.35f + (i % 2) * 0.12f), i * 25f, 1.0f, false);
            // a crate of bar iron by the counter
            Box("Ingot Crate", d, new Vector3(2.7f, 0.3f, 0.9f), new Vector3(0.8f, 0.6f, 0.6f), wood, true, wallLayer);
            for (int i = 0; i < 6; i++) Box("Ingot", d, new Vector3(2.45f + (i % 3) * 0.24f, 0.65f + (i / 3) * 0.07f, 0.9f), new Vector3(0.2f, 0.07f, 0.45f), i % 2 == 0 ? steel : M("Bronze", 0.66f, 0.42f, 0.2f, 0.6f), false);
        }

        // ------------------------------------------------------------------------------------ alchemist

        static void Alchemist(Transform d, BuildingInterior bi)
        {
            var panel = M("Violet Panel", 0.24f, 0.15f, 0.32f); var gold = M("Gold Trim", 0.72f, 0.56f, 0.24f, 0.6f);
            var wood = M("Dark Wood", 0.24f, 0.15f, 0.12f); var cream = M("Pages", 0.92f, 0.88f, 0.76f);
            var rug = M("Violet Rug", 0.38f, 0.16f, 0.42f); var black = M("Cauldron Iron", 0.08f, 0.08f, 0.09f, 0.5f);
            Wainscot(d, bi, panel, gold, 1.2f);
            ShopSign(d, bi, "alch");
            Box("Rug Border", d, new Vector3(0f, 0.105f, -3.2f), new Vector3(3.4f, 0.01f, 4.6f), gold, false);
            Box("Rug", d, new Vector3(0f, 0.11f, -3.2f), new Vector3(3.1f, 0.012f, 4.3f), rug, false);

            // bookshelves: the back wall either side of the enchanting table, one more on the left wall
            Hug(Bookshelf(d, "Bookshelf A", new Vector3(-2.3f, 0f, 5.75f), 0f, 2.2f, wood), Vector3.forward);
            Hug(Bookshelf(d, "Bookshelf B", new Vector3(-3.35f, 0f, 2.6f), -90f, 2.0f, wood), Vector3.left);

            // the enchanting table: a rune circle glowing violet, a book floating open, crystals hovering
            var ench = new GameObject("Enchanting Table").transform; ench.SetParent(d, false); ench.localPosition = new Vector3(1.4f, 0f, 4.3f);
            Box("Top", ench, new Vector3(0f, 0.8f, 0f), new Vector3(1.6f, 0.12f, 1.0f), wood, false);
            Box("Cloth", ench, new Vector3(0f, 0.865f, 0f), new Vector3(1.3f, 0.01f, 0.8f), M("Night Cloth", 0.1f, 0.08f, 0.22f), false);
            foreach (var p in new[] { new Vector3(-0.7f, 0.37f, -0.42f), new Vector3(0.7f, 0.37f, -0.42f), new Vector3(-0.7f, 0.37f, 0.42f), new Vector3(0.7f, 0.37f, 0.42f) })
                Box("Leg", ench, p, new Vector3(0.1f, 0.74f, 0.1f), wood, false);
            var runeGlow = MGlow("Rune Violet", new Color(0.7f, 0.35f, 1f), 3f);
            Cyl("Rune Circle", ench, new Vector3(0f, 0.88f, 0f), new Vector3(0.75f, 0.005f, 0.75f), runeGlow);
            Cyl("Rune Inner", ench, new Vector3(0f, 0.885f, 0f), new Vector3(0.6f, 0.005f, 0.6f), M("Night Cloth", 0.1f, 0.08f, 0.22f));
            for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; Box("Rune", ench, new Vector3(Mathf.Cos(a) * 0.24f, 0.89f, Mathf.Sin(a) * 0.24f), new Vector3(0.07f, 0.004f, 0.02f), runeGlow, false).transform.localRotation = Quaternion.Euler(0f, -i * 60f, 0f); }
            var book = new GameObject("Floating Book").transform; book.SetParent(ench, false); book.localPosition = new Vector3(0f, 1.3f, 0f); book.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            Box("Page L", book, new Vector3(-0.17f, 0f, 0f), new Vector3(0.32f, 0.02f, 0.42f), cream, false).transform.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Box("Page R", book, new Vector3(0.17f, 0f, 0f), new Vector3(0.32f, 0.02f, 0.42f), cream, false).transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Box("Cover", book, new Vector3(0f, -0.03f, 0f), new Vector3(0.7f, 0.02f, 0.46f), M("Book Purple", 0.35f, 0.12f, 0.4f), false);
            var crystal = MGlow("Crystal Cyan", new Color(0.35f, 0.9f, 1f), 2.4f);
            for (int i = 0; i < 3; i++)
            {
                float a = (90f + i * 120f) * Mathf.Deg2Rad;
                var c = Box("Crystal", ench, new Vector3(Mathf.Cos(a) * 0.55f, 1.5f + i * 0.08f, Mathf.Sin(a) * 0.4f), new Vector3(0.09f, 0.26f, 0.09f), crystal, false);
                c.transform.localRotation = Quaternion.Euler(0f, 45f, 20f * (i - 1));
            }
            PLight(ench, "Rune Light", new Vector3(0f, 1.3f, 0f), new Color(0.7f, 0.4f, 1f), 2.2f, 5f);
            for (int i = 0; i < 2; i++) Candle(ench, new Vector3(-0.62f + i * 1.24f, 0.86f, 0.35f));
            Hug(ench, Vector3.forward);

            // the cauldron: green brew bubbling over a little fire
            var cauld = new GameObject("Cauldron").transform; cauld.SetParent(d, false); cauld.localPosition = new Vector3(-2.45f, 0f, -4.1f);
            Sphere("Pot", cauld, new Vector3(0f, 0.55f, 0f), new Vector3(1.05f, 0.8f, 1.05f), black);
            Cyl("Rim", cauld, new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 0.04f, 0.9f), black);
            var brew = MGlow("Brew Green", new Color(0.35f, 1f, 0.3f), 2.2f);
            Cyl("Brew", cauld, new Vector3(0f, 0.9f, 0f), new Vector3(0.78f, 0.02f, 0.78f), brew);
            for (int i = 0; i < 5; i++) Sphere("Bubble", cauld, new Vector3((float)rng.NextDouble() * 0.5f - 0.25f, 0.95f + (float)rng.NextDouble() * 0.1f, (float)rng.NextDouble() * 0.5f - 0.25f), Vector3.one * (0.06f + (float)rng.NextDouble() * 0.06f), brew);
            for (int i = 0; i < 3; i++) { float a = i * 120f * Mathf.Deg2Rad; Box("Leg", cauld, new Vector3(Mathf.Cos(a) * 0.4f, 0.1f, Mathf.Sin(a) * 0.4f), new Vector3(0.08f, 0.2f, 0.08f), black, false); }
            Box("Fire", cauld, new Vector3(0f, 0.13f, 0f), new Vector3(0.35f, 0.12f, 0.35f), MGlow("Small Fire", new Color(1f, 0.5f, 0.15f), 3f), false);
            PLight(cauld, "Brew Light", new Vector3(0f, 1.3f, 0f), new Color(0.4f, 1f, 0.35f), 1.6f, 4f);
            var cc = cauld.gameObject.AddComponent<BoxCollider>(); cc.center = new Vector3(0f, 0.5f, 0f); cc.size = new Vector3(1.1f, 1f, 1.1f); cauld.gameObject.layer = wallLayer;

            // shelves of coloured bottles along the right wall, by the door
            var bottles = new GameObject("Bottle Shelves").transform; bottles.SetParent(d, false); bottles.localPosition = new Vector3(3.4f, 0f, -3.3f); bottles.localRotation = Quaternion.Euler(0f, -90f, 0f);
            Color[] potion = { new Color(0.9f, 0.15f, 0.2f), new Color(0.2f, 0.4f, 1f), new Color(0.3f, 0.95f, 0.35f), new Color(0.75f, 0.3f, 1f), new Color(1f, 0.8f, 0.2f), new Color(0.2f, 0.9f, 0.9f) };
            for (int s = 0; s < 3; s++)
            {
                float y = 0.75f + s * 0.62f;
                Box("Shelf", bottles, new Vector3(0f, y, 0f), new Vector3(3.2f, 0.06f, 0.4f), wood, false);
                for (int i = 0; i < 9; i++)
                {
                    float x = -1.45f + i * 0.36f + (float)rng.NextDouble() * 0.06f;
                    var col = potion[rng.Next(potion.Length)];
                    if (rng.NextDouble() < 0.3) { K(MD + "potion.fbx", bottles, new Vector3(x, y + 0.03f, 0f), (float)rng.NextDouble() * 360f, 0.36f, false); continue; }
                    Bottle(bottles, new Vector3(x, y + 0.03f, 0f), col, 0.18f + (float)rng.NextDouble() * 0.16f);
                }
            }
            Box("Side A", bottles, new Vector3(-1.62f, 1.3f, 0f), new Vector3(0.06f, 1.9f, 0.4f), wood, false);
            Box("Side B", bottles, new Vector3(1.62f, 1.3f, 0f), new Vector3(0.06f, 1.9f, 0.4f), wood, false);
            Hug(bottles, Vector3.right);

            // herbs drying under the ceiling, a skull and a crystal on the counter, a mortar, candles
            for (int i = 0; i < 7; i++)
            {
                var hx = -2.5f + i * 0.85f; var hz = 1.9f + (i % 2) * 0.5f;
                Cyl("Cord", d, new Vector3(hx, 3.95f, hz), new Vector3(0.015f, 0.25f, 0.015f), wood);
                Box("Herbs", d, new Vector3(hx, 3.55f, hz), new Vector3(0.22f, 0.4f, 0.12f), i % 3 == 0 ? M("Herb Brown", 0.42f, 0.33f, 0.16f) : M("Herb Green", 0.3f, 0.48f, 0.2f), false);
            }
            Sphere("Skull", d, new Vector3(-1.25f, 1.17f, 0.3f), new Vector3(0.26f, 0.24f, 0.3f), M("Bone", 0.9f, 0.87f, 0.78f));
            Box("Crystal Cluster", d, new Vector3(1.25f, 1.2f, 0.3f), new Vector3(0.08f, 0.32f, 0.08f), crystal, false).transform.localRotation = Quaternion.Euler(0f, 30f, 12f);
            Box("Crystal Cluster 2", d, new Vector3(1.35f, 1.15f, 0.25f), new Vector3(0.06f, 0.22f, 0.06f), crystal, false).transform.localRotation = Quaternion.Euler(0f, 10f, -18f);
            Cyl("Mortar", d, new Vector3(0.6f, 1.1f, 0.35f), new Vector3(0.22f, 0.07f, 0.22f), M("Grey Stone", 0.55f, 0.53f, 0.5f));
            Cyl("Pestle", d, new Vector3(0.62f, 1.2f, 0.36f), new Vector3(0.04f, 0.12f, 0.04f), cream).transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            Candle(d, new Vector3(-0.7f, 1.05f, 0.35f));
            Candle(d, new Vector3(-2.9f, 0.1f, 5.3f), 2.4f);
        }

        // ------------------------------------------------------------------------------------ trader

        static void Trader(Transform d, BuildingInterior bi)
        {
            var panel = M("Green Panel", 0.25f, 0.33f, 0.22f); var trim = M("Brass Trim", 0.7f, 0.55f, 0.28f, 0.55f);
            var crate = M("Crate Wood", 0.62f, 0.46f, 0.28f); var band = M("Crate Band", 0.38f, 0.27f, 0.16f);
            var sack = M("Sackcloth", 0.78f, 0.68f, 0.48f); var grain = M("Grain", 0.9f, 0.76f, 0.35f);
            var wood = M("Shelf Wood", 0.42f, 0.29f, 0.18f); var brass = M("Brass", 0.78f, 0.6f, 0.25f, 0.7f);
            Wainscot(d, bi, panel, trim, 1.1f);
            ShopSign(d, bi, "trader");
            Box("Rug", d, new Vector3(0f, 0.11f, -3.3f), new Vector3(2.8f, 0.012f, 4f), M("Red Rug", 0.6f, 0.18f, 0.14f), false);
            Box("Rug Stripe", d, new Vector3(0f, 0.115f, -3.3f), new Vector3(2.2f, 0.012f, 0.3f), M("Gold Cloth", 0.85f, 0.65f, 0.25f), false);

            // the storeroom behind the counter: stacked crates, barrels, sacks, a chest
            var store = new GameObject("Storeroom").transform; store.SetParent(d, false);
            Crate(store, new Vector3(-2.75f, 0f, 5.2f), 1.0f, 15f, crate, band, true);
            Crate(store, new Vector3(-2.75f, 1.0f, 5.2f), 0.85f, 0f, crate, band, false);
            Crate(store, new Vector3(-1.6f, 0f, 5.4f), 0.85f, -10f, crate, band, true);
            Crate(store, new Vector3(-3.0f, 0f, 3.9f), 0.8f, 30f, crate, band, true);
            Hug(store, Vector3.left);
            var barrels = new GameObject("Barrels").transform; barrels.SetParent(d, false);
            K(MD + "barrel.fbx", barrels, new Vector3(2.75f, 0f, 5.25f), 0f, 1.05f, true);
            K(MD + "barrel.fbx", barrels, new Vector3(1.75f, 0f, 5.35f), 40f, 1.05f, true);
            K(MD + "barrel.fbx", barrels, new Vector3(2.9f, 0f, 4.15f), 80f, 1.0f, true);
            Hug(barrels, Vector3.right);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-0.6f + i * 0.55f, 0.32f, 5.5f - (i % 2) * 0.3f);
                Sphere("Sack", d, p, new Vector3(0.55f, 0.65f, 0.5f), sack);
                if (i == 1) Cyl("Grain", d, p + Vector3.up * 0.28f, new Vector3(0.36f, 0.03f, 0.36f), grain);
            }
            K(MD + "chest.fbx", d, new Vector3(2.4f, 0f, 2.1f), -90f, 0.75f, true);

            // shelves of pots, jars and folded cloth on the left wall by the door
            var shelves = new GameObject("Goods Shelves").transform; shelves.SetParent(d, false); shelves.localPosition = new Vector3(-3.4f, 0f, -3.3f); shelves.localRotation = Quaternion.Euler(0f, 90f, 0f);
            Color[] cloth = { new Color(0.65f, 0.15f, 0.15f), new Color(0.2f, 0.35f, 0.6f), new Color(0.85f, 0.7f, 0.25f), new Color(0.3f, 0.5f, 0.25f), new Color(0.55f, 0.3f, 0.55f) };
            for (int s = 0; s < 3; s++)
            {
                float y = 0.6f + s * 0.68f;
                Box("Shelf", shelves, new Vector3(0f, y, 0f), new Vector3(3.4f, 0.06f, 0.45f), wood, false);
                for (int i = 0; i < 6; i++)
                {
                    float x = -1.4f + i * 0.56f;
                    int kind = (s + i) % 3;
                    if (kind == 0) K(MD + "pot.fbx", shelves, new Vector3(x, y + 0.03f, 0f), (float)rng.NextDouble() * 360f, 0.4f, false);
                    else if (kind == 1) Cyl("Jar", shelves, new Vector3(x, y + 0.2f, 0f), new Vector3(0.22f, 0.17f, 0.22f), M("Clay Jar", 0.7f, 0.45f, 0.3f));
                    else
                    {
                        var col = cloth[rng.Next(cloth.Length)];
                        for (int k = 0; k < 3; k++) Box("Cloth", shelves, new Vector3(x, y + 0.06f + k * 0.08f, 0f), new Vector3(0.42f, 0.07f, 0.34f), M("Cloth " + col.ToString(), col.r * (0.85f + k * 0.08f), col.g, col.b), false);
                    }
                }
            }
            Box("Side A", shelves, new Vector3(-1.72f, 1.05f, 0f), new Vector3(0.06f, 2.1f, 0.45f), wood, false);
            Box("Side B", shelves, new Vector3(1.72f, 1.05f, 0f), new Vector3(0.06f, 2.1f, 0.45f), wood, false);
            Hug(shelves, Vector3.left);

            // rolled rugs leaning on the right wall, bolts of cloth
            var rugs = new GameObject("Rolled Rugs").transform; rugs.SetParent(d, false);
            for (int i = 0; i < 4; i++)
            {
                var col = cloth[(i + 1) % cloth.Length];
                var r = Cyl("Rolled Rug", rugs, new Vector3(3.35f, 0.95f, -5.3f + i * 0.4f), new Vector3(0.24f, 0.95f, 0.24f), M("Cloth " + col.ToString(), col.r, col.g, col.b));
                r.transform.localRotation = Quaternion.Euler(0f, 0f, 9f + i * 2f);
            }
            Hug(rugs, Vector3.right);

            // a display table in the shop: coins, a small chest, a lantern; scales on the counter
            K(MD + "table.fbx", d, new Vector3(1.6f, 0f, -3.6f), 0f, 0.8f, true);
            for (int i = 0; i < 8; i++) Cyl("Coin", d, new Vector3(1.35f + (i % 4) * 0.09f, 0.83f + (i / 4) * 0.025f, -3.65f + (i % 2) * 0.05f), new Vector3(0.11f, 0.012f, 0.11f), brass);
            K(MD + "chest.fbx", d, new Vector3(1.95f, 0.8f, -3.55f), -90f, 0.35f, false);
            K(FT + "lantern.fbx", d, new Vector3(1.45f, 0.8f, -3.3f), 0f, 0.4f, false);
            var scales = new GameObject("Scales").transform; scales.SetParent(d, false); scales.localPosition = new Vector3(-0.8f, 1.0f, 0.3f);
            Cyl("Base", scales, new Vector3(0f, 0.03f, 0f), new Vector3(0.22f, 0.03f, 0.22f), brass);
            Cyl("Post", scales, new Vector3(0f, 0.25f, 0f), new Vector3(0.03f, 0.22f, 0.03f), brass);
            Box("Beam", scales, new Vector3(0f, 0.47f, 0f), new Vector3(0.55f, 0.025f, 0.025f), brass, false);
            Cyl("Pan L", scales, new Vector3(-0.26f, 0.3f, 0f), new Vector3(0.18f, 0.01f, 0.18f), brass);
            Cyl("Pan R", scales, new Vector3(0.26f, 0.33f, 0f), new Vector3(0.18f, 0.01f, 0.18f), brass);
            Cyl("Coin Stack", d, new Vector3(0.5f, 1.03f, 0.3f), new Vector3(0.12f, 0.04f, 0.12f), brass);

            // banners over the storeroom
            var banners = new GameObject("Banners").transform; banners.SetParent(d, false);
            Flush(K(FT + "banner-green.fbx", banners, new Vector3(-1.2f, 2.0f, 5.6f), 90f, 1.6f, false), d, Vector3.forward, bi.interiorSize.z / 2f - 0.06f);
            Flush(K(FT + "banner-red.fbx", banners, new Vector3(1.2f, 2.0f, 5.6f), 90f, 1.6f, false), d, Vector3.forward, bi.interiorSize.z / 2f - 0.06f);
            Hug(banners, Vector3.forward);
            PLight(d, "Lantern Light", new Vector3(1.45f, 1.5f, -3.3f), new Color(1f, 0.75f, 0.45f), 0.9f, 4f);
        }

        // ------------------------------------------------------------------------------------ inn

        static void Inn(Transform d, BuildingInterior bi)
        {
            var panel = M("Inn Panel", 0.4f, 0.2f, 0.14f); var trim = M("Inn Trim", 0.28f, 0.16f, 0.1f);
            var wood = M("Inn Wood", 0.45f, 0.3f, 0.18f); var glassG = M("Bottle Green", 0.15f, 0.45f, 0.2f, 0.85f); var glassB = M("Bottle Brown", 0.42f, 0.24f, 0.1f, 0.85f);
            var pewter = M("Pewter", 0.55f, 0.55f, 0.58f, 0.6f);
            Wainscot(d, bi, panel, trim, 1.2f);
            var inn = d.parent;
            // the old graybox stairs box keeps its collider; real steps on top of it
            var stairs = inn.Find("Stairs Up");
            if (stairs != null)
            {
                var r = stairs.GetComponent<Renderer>(); if (r != null) r.enabled = false;
                var sp = stairs.localPosition; var sz = stairs.localScale;
                for (int i = 0; i < 5; i++)
                {
                    float hh = (i + 1) * sz.y / 5f;
                    Box("Step", d, new Vector3(sp.x - sz.x / 2f + (i + 0.5f) * sz.x / 5f, hh / 2f, sp.z), new Vector3(sz.x / 5f, hh, sz.z), wood, false);
                }
                Box("Rail", d, new Vector3(sp.x, sz.y + 0.5f, sp.z - sz.z / 2f), new Vector3(sz.x, 0.06f, 0.06f), wood, false).transform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            }
            // behind the bar: a bottle shelf and kegs on the back wall
            var bar = new GameObject("Bar Shelf").transform; bar.SetParent(d, false); bar.localPosition = new Vector3(-2.5f, 0f, 6.35f);
            for (int s = 0; s < 2; s++)
            {
                float y = 1.5f + s * 0.6f;
                Box("Shelf", bar, new Vector3(0f, y, 0f), new Vector3(3.6f, 0.06f, 0.35f), wood, false);
                for (int i = 0; i < 10; i++) Bottle(bar, new Vector3(-1.6f + i * 0.35f, y + 0.03f, 0f), Color.white, 0.32f, i % 3 == 0 ? glassB : glassG);
            }
            Hug(bar, Vector3.forward);
            var kegs = new GameObject("Kegs").transform; kegs.SetParent(d, false);
            K(MD + "barrel.fbx", kegs, new Vector3(-5.1f, 0f, 5.9f), 0f, 1.1f, true);
            K(MD + "barrel.fbx", kegs, new Vector3(-5.1f, 0f, 4.8f), 30f, 1.1f, true);
            var top = K(MD + "barrel.fbx", kegs, new Vector3(-5.1f, 1.1f, 5.35f), 0f, 0.9f, false);
            if (top != null) top.transform.localRotation = Quaternion.Euler(0f, 90f, 90f);
            Hug(kegs, Vector3.left);
            // mugs on the bar and the tables
            foreach (var p in new[] { new Vector3(-3.6f, 1.1f, 4.3f), new Vector3(-1.4f, 1.1f, 4.5f), new Vector3(-2.7f, 0.8f, -1.3f), new Vector3(-2.2f, 0.8f, -1.8f), new Vector3(1.2f, 0.8f, -2.8f), new Vector3(0.7f, 0.8f, -3.3f) })
                Mug(d, p, pewter);
            // chairs at the open sides of the two tables, a third table with benches
            K(MD + "chair.fbx", d, new Vector3(-2.5f, 0.1f, -2.75f), 0f, 0.95f, false);
            K(MD + "chair.fbx", d, new Vector3(-2.5f, 0.1f, -0.25f), 180f, 0.95f, false);
            K(MD + "chair.fbx", d, new Vector3(1f, 0.1f, -1.75f), 180f, 0.95f, false);
            K(MD + "table.fbx", d, new Vector3(-3.8f, 0.1f, -5.3f), 90f, 0.8f, true);
            K(FT + "stall-bench.fbx", d, new Vector3(-3.8f, 0.1f, -4.3f), 0f, 0.5f, false);
            K(FT + "stall-bench.fbx", d, new Vector3(-3.8f, 0.1f, -6.2f), 0f, 0.5f, false);
            Mug(d, new Vector3(-3.6f, 0.9f, -5.2f), pewter);
            // a rug before the hearth, a pot hung over the fire, banners
            Box("Hearth Rug", d, new Vector3(3.2f, 0.11f, 1.5f), new Vector3(2f, 0.012f, 3f), M("Inn Rug", 0.55f, 0.16f, 0.12f), false);
            Box("Rug Edge", d, new Vector3(3.2f, 0.105f, 1.5f), new Vector3(2.2f, 0.01f, 3.2f), M("Gold Cloth", 0.85f, 0.65f, 0.25f), false);
            Sphere("Fire Pot", d, new Vector3(4.75f, 0.85f, 1.5f), new Vector3(0.45f, 0.38f, 0.45f), M("Cauldron Iron", 0.08f, 0.08f, 0.09f, 0.5f));
            Cyl("Pot Chain", d, new Vector3(4.75f, 1.35f, 1.5f), new Vector3(0.02f, 0.3f, 0.02f), pewter);
            var ban = new GameObject("Banners").transform; ban.SetParent(d, false);
            Flush(K(FT + "banner-red.fbx", ban, new Vector3(5.2f, 2.2f, -2.3f), 0f, 1.7f, false), d, Vector3.right, bi.interiorSize.x / 2f - 0.06f);
            Flush(K(FT + "banner-red.fbx", ban, new Vector3(5.2f, 2.2f, 4.6f), 0f, 1.7f, false), d, Vector3.right, bi.interiorSize.x / 2f - 0.06f);
            Hug(ban, Vector3.right);
            // lanterns hung from the beams
            foreach (var p in new[] { new Vector3(-2.5f, 0f, -1.5f), new Vector3(1f, 0f, -3f), new Vector3(-2.5f, 0f, 3.2f) })
            {
                Cyl("Hook", d, p + Vector3.up * 5.55f, new Vector3(0.02f, 0.4f, 0.02f), pewter);
                K(FT + "lantern.fbx", d, p + Vector3.up * 4.4f, 0f, 0.75f, false);
            }
            PLight(d, "Lantern Glow", new Vector3(-1f, 4.3f, -2f), new Color(1f, 0.7f, 0.4f), 1.1f, 7f);
            // a menu board by the door
            var menu = Box("Menu Board", d, new Vector3(5.55f, 1.7f, -5.2f), new Vector3(0.05f, 0.8f, 0.6f), M("Slate", 0.15f, 0.17f, 0.16f), false);
            Hug(menu, Vector3.right);
            for (int i = 0; i < 4; i++) Hug(Box("Chalk", d, new Vector3(5.52f, 1.95f - i * 0.15f, -5.2f), new Vector3(0.01f, 0.03f, 0.4f - (i % 2) * 0.12f), M("Chalk", 0.9f, 0.9f, 0.85f), false), Vector3.right);
        }

        // ------------------------------------------------------------------------------------ guild

        static void Guild(Transform d, BuildingInterior bi)
        {
            var panel = M("Navy Panel", 0.14f, 0.18f, 0.32f); var gold = M("Gold Trim", 0.72f, 0.56f, 0.24f, 0.6f);
            var wood = M("Guild Wood", 0.36f, 0.25f, 0.16f); var paper = M("Parchment", 0.9f, 0.84f, 0.66f);
            var blue = M("Guild Blue", 0.18f, 0.3f, 0.6f); var steel = M("Steel", 0.62f, 0.64f, 0.68f, 0.75f);
            Wainscot(d, bi, panel, gold, 1.25f);
            // a blue runner from the door to the desk
            Box("Runner Edge", d, new Vector3(0f, 0.105f, -2.4f), new Vector3(2.4f, 0.01f, 4.6f), gold, false);
            Box("Runner", d, new Vector3(0f, 0.11f, -2.4f), new Vector3(2.1f, 0.012f, 4.4f), blue, false);

            // notices pinned on the board
            var board = d.parent.Find("Notice Board");
            if (board != null)
            {
                var notes = new GameObject("Notices").transform; notes.SetParent(d, false);
                var bp = board.localPosition; var bs = board.localScale;
                for (int i = 0; i < 9; i++)
                {
                    float x = bp.x - bs.x / 2f + 0.35f + (i % 4) * 0.72f + (float)rng.NextDouble() * 0.1f;
                    float y = bp.y + 0.55f - (i / 4) * 0.55f + (float)rng.NextDouble() * 0.06f;
                    if (x > bp.x + bs.x / 2f - 0.25f) continue;
                    var n = Box("Notice", notes, new Vector3(x, y, bp.z - 0.07f), new Vector3(0.42f, 0.5f, 0.01f), i % 3 == 2 ? M("Wanted Paper", 0.95f, 0.8f, 0.6f) : paper, false);
                    n.transform.localRotation = Quaternion.Euler(0f, 0f, (float)rng.NextDouble() * 10f - 5f);
                    Sphere("Pin", notes, new Vector3(x, y + 0.2f, bp.z - 0.09f), Vector3.one * 0.04f, M("Pin Red", 0.8f, 0.1f, 0.1f));
                }
                Box("Board Frame", notes, new Vector3(bp.x, bp.y, bp.z + 0.01f), new Vector3(bs.x + 0.16f, bs.y + 0.16f, 0.08f), wood, false);
                Hug(notes, Vector3.forward);
            }

            // banners and the guild crest (crossed swords on a shield) behind the desk
            var crest = new GameObject("Crest").transform; crest.SetParent(d, false);
            Flush(K(MD + "banner.fbx", crest, new Vector3(-2.4f, 1.4f, 4.0f), 0f, 2.4f, false), d, Vector3.forward, bi.interiorSize.z / 2f - 0.06f);
            Flush(K(MD + "banner.fbx", crest, new Vector3(2.0f, 1.4f, 4.0f), 0f, 2.4f, false), d, Vector3.forward, bi.interiorSize.z / 2f - 0.06f);
            var disc = Cyl("Crest Disc", crest, new Vector3(-0.2f, 3.2f, 4.55f), new Vector3(1.1f, 0.03f, 1.1f), gold); disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var inner = Cyl("Crest Field", crest, new Vector3(-0.2f, 3.2f, 4.52f), new Vector3(0.95f, 0.03f, 0.95f), blue); inner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                var s = K(MD + "weapon-sword.fbx", crest, new Vector3(-0.2f, 2.75f, 4.45f), 180f, 1.1f, false);
                if (s != null) s.transform.localRotation = Quaternion.Euler(0f, 180f, i == 0 ? 40f : -40f);
            }
            Hug(crest, Vector3.forward);

            // the Spider Queen's head over the left wall
            var trophy = new GameObject("Spider Trophy").transform; trophy.SetParent(d, false); trophy.localPosition = new Vector3(-6.45f, 2.7f, 0.5f); trophy.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var chit = M("Chitin", 0.12f, 0.1f, 0.12f, 0.5f);
            Box("Plaque", trophy, new Vector3(0f, 0f, -0.05f), new Vector3(1.0f, 0.8f, 0.08f), wood, false);
            Sphere("Head", trophy, new Vector3(0f, 0f, 0.3f), new Vector3(0.6f, 0.5f, 0.55f), chit);
            var eye = MGlow("Spider Eye", new Color(1f, 0.15f, 0.1f), 2.5f);
            for (int i = 0; i < 4; i++) Sphere("Eye", trophy, new Vector3(-0.15f + i * 0.1f, 0.1f + (i % 2) * 0.05f, 0.55f), Vector3.one * 0.06f, eye);
            Box("Fang L", trophy, new Vector3(-0.1f, -0.25f, 0.5f), new Vector3(0.05f, 0.2f, 0.05f), M("Bone", 0.9f, 0.87f, 0.78f), false);
            Box("Fang R", trophy, new Vector3(0.1f, -0.25f, 0.5f), new Vector3(0.05f, 0.2f, 0.05f), M("Bone", 0.9f, 0.87f, 0.78f), false);
            for (int i = 0; i < 4; i++)
            {
                float side = i < 2 ? -1f : 1f;
                var leg = Box("Leg", trophy, new Vector3(side * (0.45f + (i % 2) * 0.1f), 0.1f - (i % 2) * 0.25f, 0.2f), new Vector3(0.5f, 0.05f, 0.05f), chit, false);
                leg.transform.localRotation = Quaternion.Euler(0f, 0f, side * (20f - (i % 2) * 40f));
            }
            Hug(trophy, Vector3.left);

            // a map table with the Hollow's map, markers and a candle
            var map = new GameObject("Map Table").transform; map.SetParent(d, false); map.localPosition = new Vector3(-4.2f, 0f, 2.6f);
            K(MD + "table.fbx", map, Vector3.zero, 0f, 0.85f, true);
            Box("Map", map, new Vector3(0f, 0.87f, 0f), new Vector3(1.1f, 0.01f, 0.8f), paper, false).transform.localRotation = Quaternion.Euler(0f, 8f, 0f);
            Box("Map Ink", map, new Vector3(0.1f, 0.88f, 0.05f), new Vector3(0.5f, 0.005f, 0.04f), M("Ink", 0.25f, 0.18f, 0.12f), false).transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
            Sphere("Marker", map, new Vector3(-0.3f, 0.9f, -0.15f), Vector3.one * 0.06f, M("Pin Red", 0.8f, 0.1f, 0.1f));
            Sphere("Marker", map, new Vector3(0.25f, 0.9f, 0.2f), Vector3.one * 0.06f, blue);
            Candle(map, new Vector3(0.45f, 0.86f, -0.3f));

            // shields and spears on the right wall, a bookcase of ledgers on the left
            var arms = new GameObject("Wall Arms").transform; arms.SetParent(d, false);
            for (int i = 0; i < 3; i++)
            {
                var g = K(MD + (i == 1 ? "shield-rectangle.fbx" : "shield-round.fbx"), arms, new Vector3(6.2f, 2.1f, -2.6f + i * 1.3f), 90f, 0.9f, false);
                Flush(g, d, Vector3.right, bi.interiorSize.x / 2f - 0.06f);
            }
            for (int i = 0; i < 2; i++) K(MD + "weapon-spear.fbx", arms, new Vector3(6.45f, 0.1f, -3.6f + i * 3.9f), -90f, 2.4f, false);
            Hug(arms, Vector3.right);
            Hug(Bookshelf(d, "Ledgers", new Vector3(-6.4f, 0f, -0.4f), -90f, 1.7f, wood), Vector3.left);

            // a ring of candles under the ceiling
            var ring = new GameObject("Candle Ring").transform; ring.SetParent(d, false); ring.localPosition = new Vector3(0f, 4.6f, 0f);
            var iron = M("Iron Dark", 0.13f, 0.13f, 0.14f, 0.55f);
            Cyl("Chain", ring, new Vector3(0f, 0.65f, 0f), new Vector3(0.03f, 0.65f, 0.03f), iron);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                Box("Ring Bar", ring, new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f), new Vector3(0.45f, 0.05f, 0.05f), iron, false).transform.localRotation = Quaternion.Euler(0f, -i * 45f + 90f, 0f);
                Candle(ring, new Vector3(Mathf.Cos(a) * 0.75f, 0.03f, Mathf.Sin(a) * 0.75f), 0f);
            }
            PLight(ring, "Candle Light", new Vector3(0f, -0.3f, 0f), new Color(1f, 0.78f, 0.5f), 1.3f, 8f);
            // candles and a ledger on the desk
            Candle(d, new Vector3(-1.9f, 1.1f, 2.2f));
            Candle(d, new Vector3(1.9f, 1.1f, 2.2f));
            Box("Ledger", d, new Vector3(0.6f, 1.12f, 2.1f), new Vector3(0.5f, 0.05f, 0.36f), M("Book Red", 0.5f, 0.15f, 0.12f), false);
            Box("Quill", d, new Vector3(0.95f, 1.16f, 2.15f), new Vector3(0.02f, 0.02f, 0.3f), paper, false).transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
        }

        // =====================================================================================================
        // little builders
        // =====================================================================================================

        /// <summary>A bookcase full of books of every colour (a few potions and a skull between them).</summary>
        static Transform Bookshelf(Transform parent, string name, Vector3 pos, float yaw, float width, Material wood)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            const float H = 2.4f, D = 0.42f;
            Box("Back", t, new Vector3(0f, H / 2f + 0.1f, D / 2f - 0.03f), new Vector3(width, H, 0.05f), wood, false);
            Box("Side L", t, new Vector3(-width / 2f, H / 2f + 0.1f, 0f), new Vector3(0.06f, H, D), wood, false);
            Box("Side R", t, new Vector3(width / 2f, H / 2f + 0.1f, 0f), new Vector3(0.06f, H, D), wood, false);
            Box("Top", t, new Vector3(0f, H + 0.12f, 0f), new Vector3(width + 0.1f, 0.06f, D + 0.04f), wood, false);
            Color[] cols = { new Color(0.55f, 0.12f, 0.1f), new Color(0.15f, 0.25f, 0.5f), new Color(0.2f, 0.4f, 0.2f), new Color(0.5f, 0.35f, 0.15f), new Color(0.35f, 0.15f, 0.4f), new Color(0.7f, 0.6f, 0.35f), new Color(0.15f, 0.15f, 0.15f) };
            for (int s = 0; s < 4; s++)
            {
                float y = 0.15f + s * 0.6f;
                Box("Shelf", t, new Vector3(0f, y, 0f), new Vector3(width - 0.06f, 0.05f, D - 0.04f), wood, false);
                float x = -width / 2f + 0.08f;
                while (x < width / 2f - 0.12f)
                {
                    if (rng.NextDouble() < 0.08) { x += 0.2f; continue; }   // a gap
                    float bw = 0.05f + (float)rng.NextDouble() * 0.05f, bh = 0.28f + (float)rng.NextDouble() * 0.16f;
                    if (x + bw > width / 2f - 0.08f) break;
                    var c = cols[rng.Next(cols.Length)];
                    var bk = Box("Book", t, new Vector3(x + bw / 2f, y + 0.025f + bh / 2f, -0.02f), new Vector3(bw, bh, 0.24f + (float)rng.NextDouble() * 0.06f), M("Book " + c.ToString(), c.r, c.g, c.b), false);
                    if (rng.NextDouble() < 0.12) bk.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
                    x += bw + 0.005f;
                }
            }
            return t;
        }

        static void Crate(Transform parent, Vector3 pos, float size, float yaw, Material crate, Material band, bool collider)
        {
            var c = Box("Crate", parent, pos + Vector3.up * size / 2f, Vector3.one * size, crate, collider, wallLayer, yaw);
            float b = size * 0.06f;
            foreach (var y in new[] { -0.32f, 0.32f })
                Box("Band", c.transform, new Vector3(0f, y, 0f), new Vector3(1.02f, b / size, 1.02f), band, false);
            Box("Slat", c.transform, Vector3.zero, new Vector3(1.02f, 1.0f, 0.1f), band, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }

        static void Bottle(Transform parent, Vector3 pos, Color col, float height, Material mat = null)
        {
            var m = mat ?? MGlow("Potion " + col.ToString(), col, 0.9f, 0.85f);
            Cyl("Bottle", parent, pos + Vector3.up * height * 0.35f, new Vector3(height * 0.42f, height * 0.35f, height * 0.42f), m);
            Cyl("Neck", parent, pos + Vector3.up * height * 0.82f, new Vector3(height * 0.16f, height * 0.13f, height * 0.16f), m);
            Cyl("Cork", parent, pos + Vector3.up * height * 0.98f, new Vector3(height * 0.13f, height * 0.04f, height * 0.13f), M("Cork", 0.6f, 0.45f, 0.3f));
        }

        static void Mug(Transform parent, Vector3 pos, Material m)
        {
            Cyl("Mug", parent, pos + Vector3.up * 0.08f, new Vector3(0.12f, 0.08f, 0.12f), m);
            Box("Handle", parent, pos + new Vector3(0.08f, 0.09f, 0f), new Vector3(0.03f, 0.09f, 0.03f), m, false);
        }

        static void Candle(Transform parent, Vector3 pos, float holder = 0.06f)
        {
            if (holder > 0.2f) Cyl("Candlestick", parent, pos + Vector3.up * holder / 2f, new Vector3(0.12f, holder / 2f, 0.12f), M("Brass", 0.78f, 0.6f, 0.25f, 0.7f));
            Cyl("Candle", parent, pos + Vector3.up * (holder + 0.09f), new Vector3(0.06f, 0.09f, 0.06f), M("Wax", 0.95f, 0.92f, 0.82f));
            Sphere("Flame", parent, pos + Vector3.up * (holder + 0.21f), new Vector3(0.04f, 0.07f, 0.04f), MGlow("Flame", new Color(1f, 0.75f, 0.3f), 3f));
        }

        /// <summary>Slide a model along the wall's normal (in <paramref name="space"/>) until its far side touches the wall.</summary>
        static GameObject Flush(GameObject go, Transform space, Vector3 n, float wall)
        {
            if (go == null) return null;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return go;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            Vector3 nw = space.TransformDirection(n).normalized;
            float half = Mathf.Abs(nw.x) * b.extents.x + Mathf.Abs(nw.y) * b.extents.y + Mathf.Abs(nw.z) * b.extents.z;
            float far = Vector3.Dot(space.InverseTransformPoint(b.center), n) + half;
            go.transform.position += nw * (wall - far);
            return go;
        }

        /// <summary>A sign board over a shop's door, outside: what's sold here, at a glance.</summary>
        static void ShopSign(Transform decor, BuildingInterior bi, string kind)
        {
            float z = -bi.interiorSize.z / 2f - Th - 0.42f;
            var t = new GameObject("Shop Sign").transform; t.SetParent(decor, false); t.localPosition = new Vector3(0f, 3.55f, z);
            Material board, edge;
            if (kind == "smith") { board = M("Sign Iron", 0.16f, 0.15f, 0.15f, 0.4f); edge = MGlow("Sign Ember", new Color(1f, 0.45f, 0.12f), 0.8f); }
            else if (kind == "alch") { board = M("Sign Violet", 0.28f, 0.14f, 0.36f); edge = M("Gold Trim", 0.72f, 0.56f, 0.24f, 0.6f); }
            else { board = M("Sign Green", 0.2f, 0.36f, 0.22f); edge = M("Brass Trim", 0.7f, 0.55f, 0.28f, 0.55f); }
            Box("Edge", t, Vector3.zero, new Vector3(2.0f, 0.8f, 0.08f), edge, false);
            Box("Board", t, new Vector3(0f, 0f, -0.03f), new Vector3(1.85f, 0.66f, 0.06f), board, false);
            var f = new Vector3(0f, 0f, -0.08f);
            if (kind == "smith")
            {
                var iron = M("Sign Silver", 0.75f, 0.75f, 0.78f, 0.6f);
                Box("Anvil Face", t, f + new Vector3(0f, 0.06f, 0f), new Vector3(0.7f, 0.12f, 0.03f), iron, false);
                Box("Anvil Waist", t, f + new Vector3(0f, -0.06f, 0f), new Vector3(0.22f, 0.14f, 0.03f), iron, false);
                Box("Anvil Foot", t, f + new Vector3(0f, -0.17f, 0f), new Vector3(0.45f, 0.08f, 0.03f), iron, false);
                Box("Horn", t, f + new Vector3(0.42f, 0.08f, 0f), new Vector3(0.18f, 0.06f, 0.03f), iron, false);
                Box("Hammer", t, f + new Vector3(-0.62f, 0.05f, 0f), new Vector3(0.05f, 0.42f, 0.03f), M("Smith Wood", 0.36f, 0.24f, 0.15f), false).transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
                Box("Hammer Head", t, f + new Vector3(-0.72f, 0.21f, 0f), new Vector3(0.22f, 0.1f, 0.03f), iron, false).transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            }
            else if (kind == "alch")
            {
                var glow = MGlow("Sign Potion", new Color(0.4f, 1f, 0.45f), 1.6f);
                Sphere("Flask", t, f + new Vector3(0f, -0.08f, 0f), new Vector3(0.4f, 0.4f, 0.05f), glow);
                Box("Neck", t, f + new Vector3(0f, 0.2f, 0f), new Vector3(0.1f, 0.2f, 0.04f), glow, false);
                Box("Cork", t, f + new Vector3(0f, 0.3f, 0f), new Vector3(0.12f, 0.06f, 0.04f), M("Cork", 0.6f, 0.45f, 0.3f), false);
                Sphere("Star A", t, f + new Vector3(-0.55f, 0.12f, 0f), new Vector3(0.1f, 0.1f, 0.03f), edge);
                Sphere("Star B", t, f + new Vector3(0.55f, -0.1f, 0f), new Vector3(0.08f, 0.08f, 0.03f), edge);
            }
            else
            {
                Sphere("Sack", t, f + new Vector3(-0.15f, -0.05f, 0f), new Vector3(0.42f, 0.45f, 0.05f), M("Sackcloth", 0.78f, 0.68f, 0.48f));
                Box("Tie", t, f + new Vector3(-0.15f, 0.2f, 0f), new Vector3(0.16f, 0.06f, 0.04f), M("Crate Band", 0.38f, 0.27f, 0.16f), false);
                var coin = M("Brass", 0.78f, 0.6f, 0.25f, 0.7f);
                for (int i = 0; i < 3; i++) Cyl("Coin", t, f + new Vector3(0.35f + i * 0.12f, -0.15f + i * 0.1f, -0.01f), new Vector3(0.18f, 0.015f, 0.18f), coin).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Hug(t, Vector3.back);
        }

        static GameObject K(string path, Transform parent, Vector3 localPos, float localYaw, float height, bool collider)
        {
            var go = TownDresser.Place(path, parent, parent.TransformPoint(localPos), parent.eulerAngles.y + localYaw, height, collider);
            return go;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collider, int layer = 0, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>()); else go.layer = layer;
            go.isStatic = true;
            return go;
        }

        static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        static Light PLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var l = go.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        static Material M(string name, float r, float g, float b, float smooth = 0.15f) => Mat(name, new Color(r, g, b), smooth, 0f);
        static Material MGlow(string name, Color c, float emission, float smooth = 0.4f) => Mat(name, c, smooth, emission);

        static Material Mat(string name, Color c, float smooth, float emission)
        {
            string key = Safe(name);
            if (mats.TryGetValue(key, out var cached)) return cached;
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Materials/Town", "Interiors");
            string path = MatDir + "/" + key + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            if (emission > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            mats[key] = m;
            return m;
        }

        static string Safe(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char ch in s) sb.Append(char.IsLetterOrDigit(ch) || ch == ' ' || ch == '_' ? ch : '_');
            return sb.ToString();
        }
    }
}
