using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Saltreach's and Ashvale's buildings from the approved Blender kits (Blender/Town_Kits.blend, built by
    /// Blender/tools/town_kit.py → Art/Props/Saltreach/Kit/SRK_*, Art/Props/Ashvale/Kit/AVK_*, 2026-10-27).
    /// Every box the builders made stays where it is with its collider (walking, the NavMesh, clicks, the floor
    /// hiding of <see cref="HouseLevels"/> don't change); it only stops drawing — its mesh is taken away, so it keeps
    /// its place in the hide lists. In front of it, under "&lt;building&gt;/Kit": walls of 2 m pieces stretched to fit
    /// each side (ground / upper storeys, windows, the doorway where the gap is), corners, gables, a roof of slate,
    /// tile or thatch courses with a ridge, barge boards and a chimney; floors, partitions, foundations, stairs and
    /// the like are kit pieces fitted to their boxes. The new renderers join every list the old box was in
    /// (<see cref="BuildingInterior"/> walls and roof, <see cref="HouseLevels"/> floors and partitions), so the
    /// cut-away while the hero is inside keeps working. The Kenney wall tiles ("Facade") go.
    /// Idempotent: menu "Ashvale/Dress Towns with the Building Kits", also run by the Coast and Town builders.
    /// </summary>
    public static class TownKitDresser
    {
        const string SR = "Assets/_Game/Art/Props/Saltreach/Kit/", AV = "Assets/_Game/Art/Props/Ashvale/Kit/";
        const string CoastScene = "Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity", TownScene = "Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity";
        const float Pitch = 0.55f, Eave = 0.4f, Th = 0.4f;

        enum Walls { Plaster, Stone, Boards }

        class Spec
        {
            public string kit = "SRK";          // SRK or AVK: which kit's pieces
            public Walls walls = Walls.Plaster;
            public string roof = "RoofSlate", ridge = "Ridge";
            public Material boards, tile;      // per-building colours (null = the kit's own)
            public bool chimney = true;
            public int seed;
        }

        // ================================================================== menu / entry points

        [MenuItem("Ashvale/Dress Towns with the Building Kits")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string back = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            foreach (var path in new[] { CoastScene, TownScene })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = path == CoastScene ? DressCoast() : DressTown();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[TownKit] " + scene.name + ": dressed " + n + " buildings");
            }
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
        }

        /// <summary>Saltreach (the open Coast scene): every house, the warehouses, the hut, the Town Hall, the chapel.</summary>
        public static int DressCoast()
        {
            SetUpMaterials();
            int n = 0;
            foreach (var bi in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                var t = bi.transform;
                int seed = t.name.GetHashCode() & 0x7fffffff;
                var s = new Spec { kit = "SRK", seed = seed, boards = Boards(seed) };
                if (t.name.Contains("(warehouse)") || t.name.StartsWith("Warehouse")) { s.walls = Walls.Stone; s.chimney = false; }
                else if (t.name.Contains("Hut")) { s.walls = Walls.Boards; s.boards = BoardsNamed("grey", new Color(0.30f, 0.31f, 0.32f)); }
                if (DressWalkIn(t, s)) n++;
            }
            var chapel = GameObject.Find("Chapel");
            if (chapel != null && DressSolid(chapel.transform, "Nave", new Spec { kit = "SRK", walls = Walls.Stone, chimney = false, tile = null, seed = 5 }, "Doors")) n++;
            if (chapel != null) DressTower(chapel.transform, "Steeple", "Spire");
            return n;
        }

        /// <summary>Ashvale (the open Town scene): the shops, inn, guild, the homes, the barn and the church.</summary>
        public static int DressTown()
        {
            SetUpMaterials();
            int n = 0;
            foreach (var bi in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                var t = bi.transform;
                var s = new Spec { kit = "AVK", roof = "RoofTile", seed = t.name.GetHashCode() & 0x7fffffff, tile = TileFrom(t) };
                if (t.name.Contains("Guild")) { s.walls = Walls.Stone; s.chimney = false; }
                if (DressWalkIn(t, s)) n++;
            }
            foreach (var name in new[] { "House 1", "House 2", "House 3", "House 4" })
            {
                var g = GameObject.Find(name);
                if (g != null && DressSolid(g.transform, "Walls", new Spec { kit = "AVK", roof = "RoofThatch", ridge = "RidgeThatch", seed = name.GetHashCode() & 0x7fffffff }, "Door")) n++;
            }
            var barn = GameObject.Find("Hobb's Barn");
            if (barn != null && DressSolid(barn.transform, "Walls", new Spec { kit = "AVK", walls = Walls.Boards, roof = "RoofTile", chimney = false, seed = 7,
                boards = BoardsNamed("barn", new Color(0.36f, 0.10f, 0.06f)), tile = TileFrom(barn.transform) }, "Door")) n++;
            var church = GameObject.Find("Church");
            if (church != null && DressSolid(church.transform, "Walls", new Spec { kit = "AVK", walls = Walls.Stone, roof = "RoofTile", chimney = false, seed = 6,
                tile = TileNamed("slate", new Color(0.16f, 0.17f, 0.19f)) }, "Door")) n++;
            var tower = GameObject.Find("Bell Tower");
            if (tower != null) DressTower(tower.transform.parent, "Bell Tower", null);
            return n;
        }

        // ================================================================== materials

        /// <summary>The kits' colours as shared URP materials (Kit/Materials, one per Blender material), every kit FBX
        /// remapped onto them; the per-building colours are variants made from these.</summary>
        static void SetUpMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var kit in new[] { SR, AV })
            {
                string folder = kit + "Materials";
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(kit.TrimEnd('/'), "Materials");
                foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { kit.TrimEnd('/') }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(g);
                    foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                    {
                        if (!(a is Material m)) continue;
                        string mp = folder + "/" + m.name + ".mat";
                        if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                        var nm = new Material(shader) { name = m.name };
                        nm.SetColor("_BaseColor", m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color);
                        nm.SetFloat("_Smoothness", m.name.EndsWith("Glass") ? 0.75f : m.name.EndsWith("Iron") ? 0.45f : 0.12f);
                        if (m.name.EndsWith("Iron")) nm.SetFloat("_Metallic", 0.6f);
                        AssetDatabase.CreateAsset(nm, mp);
                    }
                    var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                    imp.SaveAndReimport();
                }
            }
            AssetDatabase.SaveAssets();
        }

        static readonly (string name, Color c)[] BoardColours =
        {
            ("blue", new Color(0.17f, 0.33f, 0.43f)), ("red", new Color(0.40f, 0.09f, 0.06f)), ("ochre", new Color(0.55f, 0.40f, 0.14f)),
            ("green", new Color(0.12f, 0.30f, 0.22f)), ("grey", new Color(0.30f, 0.31f, 0.32f)), ("cream", new Color(0.62f, 0.56f, 0.42f)),
        };

        /// <summary>A house's weatherboard colour (the palette is in linear colour, like the Blender file).</summary>
        static Material Boards(int seed) { var p = BoardColours[seed % BoardColours.Length]; return BoardsNamed(p.name, p.c); }

        static Material BoardsNamed(string name, Color linear) => Variant(SR + "Materials/SRK_Boards.mat", "SRK_Boards " + name, linear.gamma);

        static Material TileNamed(string name, Color linear) => Variant(AV + "Materials/AVK_Tile.mat", "AVK_Tile " + name, linear.gamma);

        /// <summary>The building's old roof colour (Roof Purple, Roof Blue…) as a tile variant, a little darker.</summary>
        static Material TileFrom(Transform building)
        {
            Material old = null;
            foreach (var r in building.GetComponentsInChildren<Renderer>(true))
                if (r.name == "Roof" && r.sharedMaterial != null) { old = r.sharedMaterial; break; }
            if (old == null) return null;
            var c = old.HasProperty("_BaseColor") ? old.GetColor("_BaseColor") : old.color;
            return Variant(AV + "Materials/AVK_Tile.mat", "AVK_Tile " + old.name.Replace("Roof ", "").Trim(), c * 0.85f);
        }

        static Material Variant(string basePath, string name, Color srgb)
        {
            string path = basePath.Substring(0, basePath.LastIndexOf('/') + 1) + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                var src = AssetDatabase.LoadAssetAtPath<Material>(basePath);
                if (src == null) return null;
                m = new Material(src) { name = name };
                AssetDatabase.CreateAsset(m, path);
            }
            srgb.a = 1f;
            m.SetColor("_BaseColor", srgb);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ================================================================== one building

        /// <summary>The building's frame, in its own local space: floor level, footprint, wall height, the door.</summary>
        class Frame
        {
            public Vector3 c;          // centre of the footprint at floor level
            public float w, d, h;      // outer size along local x, z; wall height
            public Vector3 doorN;      // the side the door is on (outward normal), zero = none
            public float doorAt;       // the door's centre along that side (local, signed along the side's right axis)
            public float gap = 2f, doorH = 2.6f;
            public bool open;          // a doorway you walk through (else a shut door)
        }

        /// <summary>The per-building working state: the kit root, the mapping old box → new renderers, the lists.</summary>
        class Job
        {
            public Transform t, kit;
            public Spec s;
            public System.Random rng;
            public readonly Dictionary<Renderer, List<Renderer>> swap = new Dictionary<Renderer, List<Renderer>>();
            public readonly List<Renderer> walls = new List<Renderer>(), roof = new List<Renderer>();
            public readonly List<Vector3> wallN = new List<Vector3>();
        }

        static Job Begin(Transform t, Spec s)
        {
            var old = t.Find("Kit"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var facade = t.Find("Facade"); if (facade != null) Object.DestroyImmediate(facade.gameObject);
            var kit = new GameObject("Kit").transform; kit.SetParent(t, false);
            return new Job { t = t, kit = kit, s = s, rng = new System.Random(s.seed) };
        }

        /// <summary>A walk-in building with the usual shell (Wall Back/Left/Right, Wall Front L/R, Lintel).</summary>
        static bool DressWalkIn(Transform t, Spec s)
        {
            Transform back = Find(t, "Wall Back"), left = Find(t, "Wall Left"), right = Find(t, "Wall Right"), lintel = Find(t, "Lintel");
            if (back == null || left == null || right == null || lintel == null) { Debug.LogWarning("[TownKit] " + t.name + ": no shell walls"); return false; }
            Vector3 bs = Size(t, back), ls = Size(t, left), lin = Size(t, lintel);
            Vector3 bp = Local(t, back), lp = Local(t, left), rp = Local(t, right), np = Local(t, lintel);
            var f = new Frame
            {
                w = bs.x, h = bs.y, d = ls.z + 2f * bs.z,
                c = new Vector3((lp.x + rp.x) / 2f, bp.y - bs.y / 2f, (bp.z + np.z) / 2f),
                doorN = Vector3.back, gap = lin.x, doorH = bs.y - lin.y, open = true,
            };
            f.doorAt = -(np.x - f.c.x);   // along the front's right axis (which runs toward local -x)
            var j = Begin(t, s);
            foreach (var n in new[] { "Wall Back", "Wall Left", "Wall Right", "Wall Front L", "Wall Front R", "Lintel" })
                foreach (var r in Named(t, n)) Hollow(r);
            Build(j, f);
            Interior(j);
            Commit(j);
            return true;
        }

        /// <summary>A building you can't enter: one solid box (Walls / Nave), a door box on one side.</summary>
        static bool DressSolid(Transform t, string bodyName, Spec s, string doorName)
        {
            var body = Find(t, bodyName);
            if (body == null) { Debug.LogWarning("[TownKit] " + t.name + ": no " + bodyName); return false; }
            Vector3 sz = Size(t, body), p = Local(t, body);
            float bottom = Mathf.Max(0f, p.y - sz.y / 2f);
            var f = new Frame { w = sz.x, d = sz.z, h = p.y + sz.y / 2f - bottom, c = new Vector3(p.x, bottom, p.z), open = false };
            var door = Find(t, doorName);
            if (door != null)
            {
                Vector3 dp = Local(t, door) - f.c, ds = Size(t, door);
                bool zSide = Mathf.Abs(dp.z) / (f.d / 2f) > Mathf.Abs(dp.x) / (f.w / 2f);
                f.doorN = zSide ? new Vector3(0f, 0f, Mathf.Sign(dp.z)) : new Vector3(Mathf.Sign(dp.x), 0f, 0f);
                var right = Vector3.Cross(Vector3.up, f.doorN);
                f.doorAt = Vector3.Dot(new Vector3(dp.x, 0f, dp.z), right);
                float dw = zSide ? ds.x : ds.z;
                f.gap = Mathf.Max(2f, dw + 0.4f);
                f.doorH = Mathf.Max(2.6f, ds.y);
                Hollow(door.GetComponent<Renderer>());
            }
            var j = Begin(t, s);
            Hollow(body.GetComponent<Renderer>());
            foreach (var n in new[] { "Board", "Window", "Rose Window", "Bar", "Big Door", "Door (boarded)" })
                foreach (var r in Named(t, n)) Hollow(r);
            Build(j, f);
            Interior(j);
            Commit(j);
            return true;
        }

        /// <summary>A square stone tower (the chapel's steeple, the town's bell tower): stone walls with windows at
        /// the top, the bell-cote on top in place of the old spire.</summary>
        static void DressTower(Transform parent, string bodyName, string spireName)
        {
            var body = Find(parent, bodyName);
            if (body == null) return;
            var old = body.parent.Find(bodyName + " Kit"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var kit = new GameObject(bodyName + " Kit").transform; kit.SetParent(body.parent, false);
            Vector3 sz = Size(body.parent, body), p = Local(body.parent, body);
            float bottom = Mathf.Max(p.y - sz.y / 2f, 0f), top = p.y + sz.y / 2f, h = top - bottom;
            int storeys = Mathf.Max(1, Mathf.RoundToInt(h / 3f));
            float sh = h / storeys;
            var j = new Job { t = body.parent, kit = kit, s = new Spec { kit = "AVK", walls = Walls.Stone }, rng = new System.Random(3) };
            foreach (var n in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                float len = Mathf.Abs(n.z) > 0.5f ? sz.x : sz.z;
                var face = new Vector3(p.x, bottom, p.z) + new Vector3(n.x * sz.x / 2f, 0f, n.z * sz.z / 2f);
                var rot = Quaternion.LookRotation(n);
                int cols = Mathf.Max(1, Mathf.RoundToInt(len / 2f));
                float seg = len / cols;
                var rightAx = rot * Vector3.right;
                for (int st = 0; st < storeys; st++)
                    for (int i = 0; i < cols; i++)
                    {
                        float a = -len / 2f + seg * (i + 0.5f);
                        string piece = st == storeys - 1 ? "StoneWallWindow" : "StoneWall";
                        Put(j, AV + "AVK_" + piece, face + rightAx * a + Vector3.up * (st * sh), rot, new Vector3(seg / 2f, sh / 3f, 1f));
                    }
            }
            // the bell-cote, scaled to the tower's top
            float k = Mathf.Min(sz.x, sz.z) / 1.9f;
            Put(j, AV + "AVK_Belfry", new Vector3(p.x, top - 0.6f * k + 1.2f * k, p.z), Quaternion.identity, Vector3.one * k);
            Hollow(body.GetComponent<Renderer>());
            if (spireName != null) foreach (var r in Named(body.parent, spireName)) Hollow(r);
            foreach (var r in kit.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
        }

        // ================================================================== the shell

        static void Build(Job j, Frame f)
        {
            var s = j.s;
            // storeys: one up to 4.6 m; taller walls get a 3 m ground floor (at least as tall as the doorway) and
            // upper floors of up to 3.6 m. A stone building stays one tall storey (a church, a warehouse).
            float doorTop = 3f * f.doorH / 2.6f;
            var storeys = new List<float>();
            if (f.h <= 4.6f || s.walls == Walls.Stone) storeys.Add(f.h);
            else
            {
                float g = Mathf.Max(3f, doorTop), rest = f.h - g;
                storeys.Add(g);
                int n = Mathf.Max(1, Mathf.CeilToInt(rest / 3.6f - 0.01f));
                for (int i = 0; i < n; i++) storeys.Add(rest / n);
            }
            bool ridgeX = f.w >= f.d;
            var sides = new[] { Vector3.back, Vector3.right, Vector3.forward, Vector3.left };
            foreach (var n in sides)
            {
                float len = Mathf.Abs(n.z) > 0.5f ? f.w : f.d;
                var face = f.c + new Vector3(n.x * f.w / 2f, 0f, n.z * f.d / 2f);
                bool door = f.doorN.sqrMagnitude > 0.5f && Vector3.Dot(n, f.doorN) > 0.9f;
                Side(j, f, n, len, face, storeys, door);
            }
            // corners, per storey (not on stone: the walls meet in plain masonry)
            if (s.walls != Walls.Stone)
            {
                float y = 0f;
                for (int st = 0; st < storeys.Count; st++)
                {
                    string piece = s.walls == Walls.Boards || st > 0 ? "CornerUpper" : "Corner";
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            var pos = f.c + new Vector3(sx * f.w / 2f, y, sz * f.d / 2f);
                            var r = Put(j, Path(s, piece), pos, CornerRot(sx, sz), new Vector3(1f, storeys[st] / 3f, 1f));
                            AddWall(j, r, new Vector3(sx, 0f, sz).normalized);
                        }
                    y += storeys[st];
                }
            }
            Roof(j, f, ridgeX);
        }

        /// <summary>One side: storeys of 2 m pieces stretched to fit, split around the doorway.</summary>
        static void Side(Job j, Frame f, Vector3 n, float len, Vector3 face, List<float> storeys, bool door)
        {
            var s = j.s;
            var rot = Quaternion.LookRotation(n);
            var right = rot * Vector3.right;
            // the stretches along the side: [from, to] and whether it's the doorway
            var spans = new List<(float a, float b, bool door)>();
            if (door)
            {
                float d0 = Mathf.Clamp(f.doorAt - f.gap / 2f, -len / 2f, len / 2f), d1 = Mathf.Clamp(f.doorAt + f.gap / 2f, -len / 2f, len / 2f);
                if (d0 - (-len / 2f) > 0.05f) spans.Add((-len / 2f, d0, false));
                spans.Add((d0, d1, true));
                if (len / 2f - d1 > 0.05f) spans.Add((d1, len / 2f, false));
            }
            else spans.Add((-len / 2f, len / 2f, false));
            bool front = door, longSide = len >= Mathf.Max(f.w, f.d) - 0.01f;
            float y = 0f;
            for (int st = 0; st < storeys.Count; st++)
            {
                float sh = storeys[st];
                foreach (var sp in spans)
                {
                    float L = sp.b - sp.a;
                    if (sp.door && st == 0)
                    {
                        string dp = f.open ? "WallDoor" : "WallDoorClosed";
                        float ky = f.doorH / 2.6f, top = 3f * ky;
                        var at = face + right * ((sp.a + sp.b) / 2f);
                        AddWall(j, Put(j, Path(s, dp), at, rot, new Vector3(L / 2f, ky, 1f)), n);
                        if (sh - top > 0.05f)
                            AddWall(j, Put(j, Path(s, Fill(s)), at + Vector3.up * top, rot, new Vector3(L / 2f, (sh - top) / 3f, 1f)), n);
                        continue;
                    }
                    int cols = Mathf.Max(1, Mathf.RoundToInt(L / 2f));
                    float seg = L / cols;
                    for (int i = 0; i < cols; i++)
                    {
                        float a = sp.a + seg * (i + 0.5f);
                        bool win = seg > 1.2f && j.rng.NextDouble() < (longSide ? (st == 0 ? 0.5 : 0.6) : 0.35);
                        string piece = WallPiece(s, st, win);
                        AddWall(j, Put(j, Path(s, piece), face + right * a + Vector3.up * y, rot, new Vector3(seg / 2f, sh / 3f, 1f)), n);
                    }
                }
                y += sh;
            }
        }

        static string WallPiece(Spec s, int storey, bool window)
        {
            switch (s.walls)
            {
                case Walls.Stone: return window ? "StoneWallWindow" : "StoneWall";
                case Walls.Boards: return window ? "WallWindowUpper" : "WallUpper";
                default: return (window ? "WallWindow" : "Wall") + (storey > 0 ? "Upper" : "");
            }
        }

        static string Fill(Spec s) => s.walls == Walls.Stone ? "StoneWallFill" : "WallFill";

        /// <summary>The kit a piece comes from: stone walls are each town's own (Saltreach's sea stone for its chapel and
        /// warehouses since 2026-11-09, Ashvale's church stone); weatherboards are Saltreach's (also Ashvale's barn).</summary>
        static string Path(Spec s, string piece)
        {
            if (piece.StartsWith("Stone") || piece == "GableStone") return (s.kit == "SRK" ? SR + "SRK_" : AV + "AVK_") + piece;
            if (s.walls == Walls.Boards && (piece.Contains("Upper") || piece == "Gable")) return SR + "SRK_" + piece;
            return (s.kit == "SRK" ? SR + "SRK_" : AV + "AVK_") + piece;
        }

        /// <summary>The corner piece's outside faces local +x and +z; turn those to the corner's two sides.</summary>
        static Quaternion CornerRot(int sx, int sz)
        {
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, 90f * k, 0f);
                var a = q * Vector3.right; var b = q * Vector3.forward;
                var sum = a + b;
                if (Mathf.Sign(sum.x) == sx && Mathf.Sign(sum.z) == sz) return q;
            }
            return Quaternion.identity;
        }

        // ================================================================== the roof

        static void Roof(Job j, Frame f, bool ridgeX)
        {
            var s = j.s;
            var along = ridgeX ? Vector3.right : Vector3.forward;
            var across = ridgeX ? Vector3.forward : Vector3.right;
            float L = ridgeX ? f.w : f.d, hs = (ridgeX ? f.d : f.w) / 2f;
            float run = hs + Eave;
            int nc = Mathf.Max(1, Mathf.CeilToInt(run / 1f - 0.01f));
            float fr = run / nc;
            float length = L + 0.6f;
            int m = Mathf.Max(1, Mathf.RoundToInt(length / 2f));
            float segL = length / m;
            float baseY = f.c.y + f.h;
            string roofPiece = Path(s, s.roof), ridgePiece = Path(s, s.ridge);
            // the courses: from the eave on each side up to the ridge; the piece rises toward its local -z
            foreach (int side in new[] { 1, -1 })
            {
                var outDir = across * side;
                var rot = Quaternion.LookRotation(outDir);
                for (int c = 0; c < nc; c++)
                    for (int i = 0; i < m; i++)
                    {
                        float a = -length / 2f + segL * (i + 0.5f);
                        var pos = f.c + along * a + outDir * (run - c * fr) + Vector3.up * (f.h - Eave * Pitch + c * fr * Pitch);
                        AddRoof(j, Put(j, roofPiece, pos, rot, new Vector3(segL / 2f, fr, fr), s.tile));
                    }
            }
            float ridgeY = baseY + hs * Pitch;
            for (int i = 0; i < m; i++)
            {
                float a = -length / 2f + segL * (i + 0.5f);
                AddRoof(j, Put(j, ridgePiece, f.c + along * a + Vector3.up * (f.h + hs * Pitch + 0.08f), Quaternion.LookRotation(across), new Vector3(segL / 2f, 1f, 1f), s.tile));
            }
            // the gables on the end walls (they hide with their wall), barge boards up their slopes
            string gable = Path(s, s.walls == Walls.Stone ? "GableStone" : "Gable");
            foreach (int end in new[] { 1, -1 })
            {
                var endOut = along * end;
                var g = Put(j, gable, f.c + endOut * (L / 2f) + Vector3.up * f.h, Quaternion.LookRotation(endOut), new Vector3(hs, hs, 1f), null);
                AddWall(j, g, endOut);
                foreach (int side in new[] { 1, -1 })
                {
                    var u = -across * side;                                  // up the slope, horizontally
                    var yaw = Quaternion.LookRotation(Vector3.Cross(Vector3.up, u));   // local -x -> u
                    var tilt = Quaternion.AngleAxis(Mathf.Atan(Pitch) * Mathf.Rad2Deg, Vector3.Cross(u, Vector3.up));
                    var pos = f.c + endOut * (L / 2f + 0.3f) + across * side * run + Vector3.up * (f.h - Eave * Pitch + 0.12f);
                    AddRoof(j, Put(j, Path(s, "Verge"), pos, tilt * yaw, new Vector3(run, 1f, 1f), null));
                }
            }
            if (s.chimney)
            {
                var pos = f.c + along * (L / 2f - 1.6f) + across * 0.8f + Vector3.up * (f.h + (hs - 0.8f) * Pitch - 0.6f);
                AddRoof(j, Put(j, Path(s, "Chimney"), pos, Quaternion.identity, Vector3.one, null));
            }
            // the old roof box goes (the chapel's is an unnamed cube under its "Roof" holder)
            foreach (var r in Named(j.t, "Roof")) Hollow(r);
            foreach (var holder in j.t.GetComponentsInChildren<Transform>(true))
                if (holder.name == "Roof" && !holder.IsChildOf(j.kit))
                    foreach (var r in holder.GetComponentsInChildren<MeshRenderer>(true)) Hollow(r);
        }

        // ================================================================== inside: floors, partitions, stairs

        static void Interior(Job j)
        {
            var s = j.s;
            foreach (var r in j.t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.transform.IsChildOf(j.kit)) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || (mf.sharedMesh != null && !IsCube(mf.sharedMesh))) continue;
                string n = r.name;
                string mat = r.sharedMaterial != null ? r.sharedMaterial.name : "";
                bool stone = mat.Contains("Stone") || mat.Contains("Flag") || mat.Contains("Cellar");
                var parentName = r.transform.parent != null ? r.transform.parent.name : "";
                if (n == "Floor" || n == "Upper Floor" || n == "Cellar Floor")
                    Fit(j, r, Path(s, stone ? "FloorStone" : "Floor"), FitMode.Slab, 3f);
                else if (n == "Ceiling") Fit(j, r, Path(s, "Floor"), FitMode.SlabDown, 3f);
                else if (n == "Skirt" || n == "Plinth" || n == "Doorstep" || n == "Threshold" || n == "Cellar Wall")
                    Fit(j, r, Path(s, "Foundation"), FitMode.Block, 0f);
                else if (n.StartsWith("Inner Wall") || n.StartsWith("Upper Wall"))
                    Fit(j, r, Path(s, "WallFill"), FitMode.Wall, 0f);
                else if (n == "Stair Rail" || n == "Stair Rail End" || n == "Handrail" || n == "Baluster")
                {
                    if (parentName == "Stairs") Hollow(r);   // the stairs piece has its own
                    else Fit(j, r, Path(s, "Beam"), FitMode.Block, 0f);
                }
                else if (n == "Hatch Lid") Fit(j, r, Path(s, "Floor"), FitMode.Slab, 0f);
                else if (n == "Under Stairs") Fit(j, r, Path(s, "Beam"), FitMode.Block, 0f);
                else if (n == "Step") Hollow(r);
            }
            // the staircases: one kit flight per holder (the steps above are hollowed)
            foreach (var holder in j.t.GetComponentsInChildren<Transform>(true))
            {
                if (holder.name != "Stairs" && holder.name != "Cellar Stairs") continue;
                bool cellar = holder.name == "Cellar Stairs";
                Renderer first = null;
                foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) if (r.name == "Step") { first = r; break; }
                if (first == null) continue;
                // the climb runs from the lowest step to the highest (or down, into the cellar, toward the last)
                Vector3 a = Vector3.zero, b = Vector3.zero; bool any = false;
                foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name != "Step") continue;
                    var lp = holder.InverseTransformPoint(r.transform.position);
                    if (!any) { a = lp; b = lp; any = true; } else b = lp;
                }
                var dir = b - a; dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) continue;
                var piece = cellar ? SR + "SRK_CellarStairs" : Path(s, "Stairs");
                var go = Instance(piece, holder);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.LookRotation(-dir.normalized);   // the flight climbs (or descends) toward its local -z
                go.transform.localScale = Vector3.one;
                var list = new List<Renderer>(go.GetComponentsInChildren<Renderer>());
                foreach (var r in list) r.gameObject.isStatic = true;
                j.swap[first] = list;
                go.transform.SetParent(j.kit, true);
            }
        }

        enum FitMode { Slab, SlabDown, Block, Wall }

        /// <summary>Replace a box by kit pieces fitted to it: slabs tile (up to <paramref name="tile"/> m a piece),
        /// blocks and walls stretch, each turned so the piece's long / thin axes follow the box's.</summary>
        static void Fit(Job j, Renderer box, string piece, FitMode mode, float tile)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(piece + ".fbx");
            if (src == null) { Debug.LogWarning("[TownKit] missing " + piece); return; }
            var mb = src.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            var bt = box.transform;
            Vector3 S = bt.localScale;
            // the piece's axes in the box's frame
            Quaternion r0 = Quaternion.identity;
            if (mode == FitMode.Slab || mode == FitMode.SlabDown)
            {
                // the slab's thin axis (y) goes along the box's thinnest
                if (S.x <= S.y && S.x <= S.z) r0 = Quaternion.Euler(0f, 0f, 90f);
                else if (S.z <= S.y && S.z <= S.x) r0 = Quaternion.Euler(90f, 0f, 0f);
                if (mode == FitMode.SlabDown) r0 = r0 * Quaternion.Euler(180f, 0f, 0f);
            }
            else if (S.z > S.x) r0 = Quaternion.Euler(0f, 90f, 0f);   // the piece's long axis (x) along the box's longer side
            // the box's size seen in the piece's axes
            Vector3 inPiece = Abs(Quaternion.Inverse(r0) * S);
            int nx = 1, nz = 1;
            if (tile > 0f) { nx = Mathf.Max(1, Mathf.CeilToInt(inPiece.x / tile - 0.01f)); nz = Mathf.Max(1, Mathf.CeilToInt(inPiece.z / tile - 0.01f)); }
            var made = new List<Renderer>();
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    var cell = new Vector3(inPiece.x / nx, inPiece.y, inPiece.z / nz);
                    var scale = new Vector3(cell.x / Mathf.Max(0.001f, mb.size.x), cell.y / Mathf.Max(0.001f, mb.size.y), cell.z / Mathf.Max(0.001f, mb.size.z));
                    var offset = new Vector3(-inPiece.x / 2f + cell.x * (ix + 0.5f), 0f, -inPiece.z / 2f + cell.z * (iz + 0.5f));
                    var go = Instance(piece, j.kit);
                    var rot = bt.rotation * r0;
                    go.transform.rotation = rot;
                    go.transform.localScale = Vector3.Scale(scale, Inv(j.kit.lossyScale));
                    // the cell's centre (box centre + offset in the piece's axes), minus the scaled mesh-bounds centre
                    go.transform.position = bt.position + rot * (offset - Vector3.Scale(scale, mb.center));
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.gameObject.isStatic = true; made.Add(r); }
                }
            j.swap[box] = made;
        }

        // ================================================================== helpers

        static Renderer Put(Job j, string piece, Vector3 localPos, Quaternion localRot, Vector3 scale, Material tint = null)
        {
            var go = Instance(piece, j.kit);
            if (go == null) return null;
            go.transform.localPosition = localPos; go.transform.localRotation = localRot; go.transform.localScale = scale;
            var r = go.GetComponentInChildren<Renderer>();
            if (r != null)
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name;
                    if (j.s.boards != null && n == "SRK_Boards") { mats[i] = j.s.boards; changed = true; }
                    else if (tint != null && n == "AVK_Tile") { mats[i] = tint; changed = true; }
                    else if (tint != null && n == "AVK_TileDark") { mats[i] = DarkOf(tint); changed = true; }
                }
                if (changed) r.sharedMaterials = mats;
                r.gameObject.isStatic = true;
            }
            return r;
        }

        static Material DarkOf(Material tile)
        {
            var c = tile.GetColor("_BaseColor");
            return Variant(AV + "Materials/AVK_TileDark.mat", tile.name.Replace("AVK_Tile", "AVK_TileDark"), new Color(c.r * 0.72f, c.g * 0.72f, c.b * 0.72f));
        }

        static GameObject Instance(string piece, Transform parent)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(piece + ".fbx");
            if (src == null) { Debug.LogWarning("[TownKit] missing kit piece " + piece); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.isStatic = true;
            return go;
        }

        static void AddWall(Job j, Renderer r, Vector3 n) { if (r == null) return; j.walls.Add(r); j.wallN.Add(n); }
        static void AddRoof(Job j, Renderer r) { if (r != null) j.roof.Add(r); }

        /// <summary>Stop a box drawing but keep it (and its collider, and its place in the hide lists).</summary>
        static void Hollow(Renderer r)
        {
            if (r == null) return;
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = null;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Hollow the swapped boxes and write the new renderers into the building's lists.</summary>
        static void Commit(Job j)
        {
            foreach (var kv in j.swap) Hollow(kv.Key);
            var bi = j.t.GetComponent<BuildingInterior>();
            var lv = j.t.GetComponent<HouseLevels>();
            bool roofInLevels = lv != null && System.Array.Exists(lv.roof ?? new Renderer[0], r => r != null && r.name == "Roof");
            if (bi != null)
            {
                var w = new List<Renderer>(); var wn = new List<Vector3>();
                for (int i = 0; i < bi.walls.Length; i++)
                {
                    if (bi.walls[i] == null) continue;
                    w.Add(bi.walls[i]); wn.Add(bi.wallNormals[i]);
                    if (j.swap.TryGetValue(bi.walls[i], out var add)) foreach (var r in add) { w.Add(r); wn.Add(bi.wallNormals[i]); }
                }
                w.AddRange(j.walls); wn.AddRange(j.wallN);
                bi.walls = w.ToArray(); bi.wallNormals = wn.ToArray();
                bi.roof = Rewrite(bi.roof, j, roofInLevels ? null : j.roof);
                EditorUtility.SetDirty(bi);
            }
            if (lv != null)
            {
                lv.roof = Rewrite(lv.roof, j, roofInLevels ? j.roof : null);
                lv.upper = Rewrite(lv.upper, j, null);
                lv.ground = Rewrite(lv.ground, j, null);
                lv.cellar = Rewrite(lv.cellar, j, null);
                var p = new List<Renderer>(); var pn = new List<Vector3>(); var pl = new List<int>();
                for (int i = 0; i < lv.partitions.Length; i++)
                {
                    if (lv.partitions[i] == null) continue;
                    p.Add(lv.partitions[i]); pn.Add(lv.partitionNormals[i]); pl.Add(lv.partitionLevels[i]);
                    if (j.swap.TryGetValue(lv.partitions[i], out var add)) foreach (var r in add) { p.Add(r); pn.Add(lv.partitionNormals[i]); pl.Add(lv.partitionLevels[i]); }
                }
                lv.partitions = p.ToArray(); lv.partitionNormals = pn.ToArray(); lv.partitionLevels = pl.ToArray();
                EditorUtility.SetDirty(lv);
            }
        }

        static Renderer[] Rewrite(Renderer[] list, Job j, List<Renderer> extra)
        {
            var o = new List<Renderer>();
            if (list != null)
                foreach (var r in list)
                {
                    if (r == null) continue;
                    o.Add(r);
                    if (j.swap.TryGetValue(r, out var add)) o.AddRange(add);
                }
            if (extra != null) o.AddRange(extra);
            return o.ToArray();
        }

        static bool IsCube(Mesh m) => m.name == "Cube" && AssetDatabase.GetAssetPath(m) == "Library/unity default resources";

        static Transform Find(Transform t, string name)
        {
            var kit = t.Find("Kit");
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
                if (c.name == name && c != t && (kit == null || !c.IsChildOf(kit))) return c;
            return null;
        }

        static List<Renderer> Named(Transform t, string name)
        {
            var l = new List<Renderer>();
            var kit = t.Find("Kit");
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                if (r.name == name && (kit == null || !r.transform.IsChildOf(kit))) l.Add(r);
            return l;
        }

        /// <summary>A box's size in the building's local frame (its scale, turned by its rotation relative to the building).</summary>
        static Vector3 Size(Transform building, Transform box)
        {
            var rel = Quaternion.Inverse(building.rotation) * box.rotation;
            var s = box.lossyScale;
            return Abs(rel * s);
        }

        static Vector3 Local(Transform building, Transform box) => building.InverseTransformPoint(box.position);
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        static Vector3 Inv(Vector3 v) => new Vector3(1f / v.x, 1f / v.y, 1f / v.z);
    }
}
