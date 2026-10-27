using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Ashvale's shop, inn and guild interiors (TownInteriorsPass builds them from boxes under each building's
    /// "Interior Decor") as Blender models: every decor group (Forge, Anvil, Bookshelf A…; a lone box is a group of
    /// one) is exported as a layout (<see cref="ExportLayouts"/> → Blender/tools/av_interiors_layout.json), rebuilt
    /// by Blender/tools/furniture.py into Art/Props/Ashvale/Interiors/AV_&lt;building&gt;_&lt;group&gt;.fbx, and
    /// swapped back in (<see cref="SwapAll"/>): the plain boxes go (a box with a collider keeps the collider and only
    /// stops drawing), the model takes their place, and where the boxes were wall decor that hides with its wall
    /// (BuildingInterior.walls) the model's renderers take that place with the same wall. Parts with behaviour of
    /// their own (the forge's flickering coals) stay as they are. 2026-10-27.
    /// </summary>
    public static class InteriorSwap
    {
        const string Dir = "Assets/_Game/Art/Props/Ashvale/Interiors/";
        const string DecorName = "Interior Decor";
        static readonly string[] Builtin = { "Cube", "Sphere", "Cylinder", "Capsule", "Plane", "Quad" };

        static bool IsBuiltin(Mesh m) => m != null && System.Array.IndexOf(Builtin, m.name) >= 0 && AssetDatabase.GetAssetPath(m) == "Library/unity default resources";

        /// <summary>A part that only draws (and maybe collides): no behaviour of its own.</summary>
        static bool Plain(GameObject g)
        {
            foreach (var c in g.GetComponents<Component>())
            {
                if (c is Transform || c is MeshFilter || c is MeshRenderer || c is Collider) continue;
                if (c.GetType().Name == "WorldTiling") continue;
                return false;
            }
            return true;
        }

        struct Group { public string key; public Transform root; public bool lone; public List<MeshFilter> parts; }

        /// <summary>The decor groups of the open scene, each with its model's name (the same names the export used).</summary>
        static List<Group> Groups()
        {
            var o = new List<Group>();
            var seen = new Dictionary<string, int>();
            foreach (var bi in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                var decor = bi.transform.Find(DecorName); if (decor == null) continue;
                string bname = bi.name.Replace("'", "").Replace(" ", "");
                foreach (Transform c in decor)
                {
                    var list = new List<MeshFilter>();
                    foreach (var mf in c.GetComponentsInChildren<MeshFilter>(true))
                        if (IsBuiltin(mf.sharedMesh) && Plain(mf.gameObject)) list.Add(mf);
                    if (list.Count == 0) continue;
                    bool lone = list.Count == 1 && list[0].transform == c;
                    string key = "AV_" + bname + "_" + c.name.Replace(" ", "").Replace("'", "");
                    if (lone) { var s = c.lossyScale; key += "_" + Mathf.RoundToInt(s.x * 100) + "x" + Mathf.RoundToInt(s.y * 100) + "x" + Mathf.RoundToInt(s.z * 100); }
                    if (seen.ContainsKey(key)) { if (!lone) { seen[key]++; key += "_" + seen[key]; } }
                    else seen[key] = 1;
                    o.Add(new Group { key = key, root = c, lone = lone, parts = list });
                }
            }
            return o;
        }

        /// <summary>Swap every decor group of the open Town scene for its model. Returns how many groups.</summary>
        public static int SwapAll()
        {
            SetUpMaterials();
            int n = 0;
            var wallMap = new Dictionary<Renderer, List<Renderer>>();
            var dead = new List<GameObject>();
            var strip = new List<MeshFilter>();   // boxes with a collider (or children): only stop drawing
            foreach (var g in Groups())
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + g.key + ".fbx");
                if (src == null) { Debug.LogWarning("[Interiors] no model " + g.key); continue; }
                var holder = g.lone ? g.root.parent : g.root;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, holder);
                go.name = g.key;
                if (g.lone) { go.transform.localPosition = g.root.localPosition; go.transform.localRotation = g.root.localRotation; }
                else { go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; }
                go.transform.localScale = Vector3.one;
                go.isStatic = true;
                var made = new List<Renderer>(go.GetComponentsInChildren<Renderer>());
                bool first = true;
                foreach (var mf in g.parts)
                {
                    var r = mf.GetComponent<Renderer>();
                    if (first) { wallMap[r] = made; first = false; } else wallMap[r] = null;
                    if (mf.GetComponent<Collider>() != null || mf.transform.childCount > 0) strip.Add(mf);
                    else dead.Add(mf.gameObject);
                }
                n++;
            }
            // the wall decor lists: the boxes' renderers out, the models' in (same wall)
            foreach (var bi in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                var w = new List<Renderer>(); var wn = new List<Vector3>();
                for (int i = 0; i < bi.walls.Length; i++)
                {
                    var r = bi.walls[i];
                    if (r == null) continue;
                    if (wallMap.TryGetValue(r, out var add)) { if (add != null) foreach (var a in add) { w.Add(a); wn.Add(bi.wallNormals[i]); } continue; }
                    w.Add(r); wn.Add(bi.wallNormals[i]);
                }
                bi.walls = w.ToArray(); bi.wallNormals = wn.ToArray();
                EditorUtility.SetDirty(bi);
            }
            foreach (var mf in strip) if (mf != null) { Object.DestroyImmediate(mf.GetComponent<Renderer>()); Object.DestroyImmediate(mf); }
            foreach (var d in dead) if (d != null) Object.DestroyImmediate(d);
            return n;
        }

        /// <summary>The big pieces the shells were built with (counters, the inn's tables and hearth, the guild's desk,
        /// bench and notice board) get the matching Saltreach furniture, fitted to the box (which keeps its collider).
        /// The inn's fire and the forge's coals stay: they are the glow the fire lights hang on.</summary>
        static readonly Dictionary<string, string> ShellPieces = new Dictionary<string, string>
        {
            { "Counter", "SR_Counter" }, { "Desk", "SR_Counter" }, { "Table 1", "SR_Table" }, { "Table 2", "SR_Table" },
            { "Hearth", "SR_Fireplace" }, { "Bench", "SR_Bench" }, { "Notice Board", "SR_Painting" },
        };

        public static int FitShellPieces()
        {
            int n = 0;
            foreach (var bi in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
                foreach (Transform c in bi.transform)
                {
                    if (!ShellPieces.TryGetValue(c.name, out var piece)) continue;
                    var mf = c.GetComponent<MeshFilter>();
                    if (mf == null || !IsBuiltin(mf.sharedMesh)) continue;
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Saltreach/Furniture/" + piece + ".fbx");
                    if (src == null) continue;
                    var mb = src.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                    var size = c.localScale;                       // the box, in the building's frame
                    // turn the piece so its long side follows the box's long side (and a wall piece faces into the room)
                    bool turn = (size.z > size.x) != (mb.size.z > mb.size.x);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(src, bi.transform);
                    go.name = c.name + " (" + piece + ")";
                    var rot = c.localRotation * Quaternion.Euler(0f, turn ? 90f : 0f, 0f);
                    if (piece == "SR_Painting" && Vector3.Dot(rot * Vector3.forward, -c.localPosition) < 0f) rot *= Quaternion.Euler(0f, 180f, 0f);
                    var inPiece = turn ? new Vector3(size.z, size.y, size.x) : size;
                    var scale = new Vector3(inPiece.x / mb.size.x, inPiece.y / mb.size.y, inPiece.z / mb.size.z);
                    go.transform.localRotation = rot;
                    go.transform.localScale = scale;
                    var bottom = c.localPosition - Vector3.up * size.y / 2f;
                    go.transform.localPosition = bottom - rot * Vector3.Scale(scale, new Vector3(mb.center.x, mb.min.y, mb.center.z));
                    go.isStatic = true;
                    Object.DestroyImmediate(c.GetComponent<Renderer>()); Object.DestroyImmediate(mf);   // the collider stays
                    n++;
                }
            return n;
        }

        public static void SetUpMaterials()
        {
            string folder = Dir + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                bool changed = false;
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(a is Material m)) continue;
                    string mp = folder + "/" + m.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = m.name };
                    var col = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                    nm.SetColor("_BaseColor", col);
                    nm.SetFloat("_Smoothness", m.name.Contains("Bottle") || m.name.Contains("Potion") || m.name.Contains("Glass") ? 0.7f : 0.15f);
                    if (m.IsKeywordEnabled("_EMISSION") || (m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0.05f))
                    {
                        nm.EnableKeyword("_EMISSION"); nm.SetColor("_EmissionColor", col * 2.5f);
                        nm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
                    nm.enableInstancing = true;
                    AssetDatabase.CreateAsset(nm, mp);
                    changed = true;
                }
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                if (changed || imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                    imp.SaveAndReimport();
                }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
