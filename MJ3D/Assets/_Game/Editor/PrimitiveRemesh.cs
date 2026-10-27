using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Gives objects built from Unity's shapes a real model's mesh without replacing the objects (2026-10-27): the
    /// meshes (Blender/Remesh_Pieces.blend, built by Blender/tools/remesh_pieces.py → Art/Props/Remesh/*.fbx) are
    /// authored in the unit space of the shape they stand in for (cube ±0.5, cylinder r 0.5 × y ±1, sphere r 0.5), so
    /// the object's own transform still sizes them. The renderer, its colour (material slot 0), the collider and every
    /// reference to it (floor hiding, the lamp's flame, cut-aways) stay as they were; the model's other materials
    /// (mortar, iron, brass…) follow in the further slots. Per place, a name → mesh map. First: the Saltreach
    /// lighthouse and breakwater, Ashvale's south gate; then the cemetery behind the Sea Chapel (gravestones in four
    /// designs, open graves, the wall). Idempotent: menu "Ashvale/Remesh Shapes (lighthouse, gate, cemetery)".
    /// </summary>
    public static class PrimitiveRemesh
    {
        const string Dir = "Assets/_Game/Art/Props/Remesh/";
        static readonly string[] Builtin = { "Cube", "Sphere", "Cylinder", "Capsule" };

        public static readonly Dictionary<string, string> Lighthouse = new Dictionary<string, string>
        {
            { "Wall", "LH_Wall" }, { "Door Lintel", "LH_Wall" }, { "Window", "LH_Window" }, { "Sill", "LH_Sill" }, { "Glass", "LH_Glass" },
            { "Post", "LH_Post" }, { "Storey Band", "LH_Band" }, { "Gallery Deck", "LH_Deck" }, { "Gallery Rail", "LH_Bar" },
            { "Gallery Post", "LH_GalleryPost" }, { "Roof Ring", "LH_RoofRing" }, { "Dome", "LH_Dome" }, { "Vent", "LH_Vent" },
            { "Vane", "LH_Vane" }, { "Hall Floor", "LH_PlankDisc" }, { "Floor 1", "LH_PlankDisc" }, { "Floor 2", "LH_PlankDisc" },
            { "Lamp Room Floor (centre, look)", "LH_PlankDisc" }, { "Lamp Room Floor", "LH_Planks" }, { "Step", "LH_Step" },
            { "Stairwell Rail", "LH_StairRail" }, { "Door Post", "LH_DoorPost" }, { "Lighthouse Rock", "LH_Rock" },
            { "Lamp Pedestal", "LH_Pedestal" }, { "Lens", "LH_Lens" }, { "Lamp Flame", "LH_Flame" }, { "Breakwater", "LH_Breakwater" },
            { "Breakwater Kerb L", "LH_Kerb" }, { "Breakwater Kerb R", "LH_Kerb" },
        };

        public static readonly Dictionary<string, string> SouthGate = new Dictionary<string, string> { { "Gate", "AV_Gate" } };

        /// <summary>The cemetery behind the Sea Chapel. "A|B|…" = variants, picked per object from its position.</summary>
        public static readonly Dictionary<string, string> Cemetery = new Dictionary<string, string>
        {
            { "Gravestone", "SC_Grave_A|SC_Grave_B|SC_Grave_C|SC_Grave_D" }, { "Open Grave", "SC_OpenGrave" }, { "Cemetery Wall", "SC_CemeteryWall" },
        };

        [MenuItem("Ashvale/Remesh Shapes (lighthouse, gate, cemetery)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            SetUpMaterials();
            foreach (var (path, root, map) in new[] {
                ("Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity", "Lighthouse", Lighthouse),
                ("Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity", "Sea Chapel", Cemetery),
                ("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", "South Gate", SouthGate) })
            {
                var scene = BuilderUtil.OpenScene(path);
                var r = GameObject.Find(root);
                int n = r != null ? Apply(r.transform, map) : 0;
                if (r != null && map == Cemetery) SettleOnTerrain(r.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Remesh] " + scene.name + " / " + root + ": " + n);
            }
        }

        /// <summary>Remesh every shape under <paramref name="root"/> whose name is in the map. Returns how many.</summary>
        public static int Apply(Transform root, Dictionary<string, string> map)
        {
            int n = 0;
            var cache = new Dictionary<string, (Mesh mesh, Material[] extra)>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!map.TryGetValue(mf.name, out var pieces)) continue;
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled) continue;                         // invisible walk / blocker boxes stay as they are
                var options = pieces.Split('|');
                var at = mf.transform.position;
                string piece = options[Mathf.Abs(Mathf.RoundToInt(at.x * 7f) * 31 + Mathf.RoundToInt(at.z * 7f)) % options.Length];
                bool shape = mf.sharedMesh != null && System.Array.IndexOf(Builtin, mf.sharedMesh.name) >= 0 && AssetDatabase.GetAssetPath(mf.sharedMesh) == "Library/unity default resources";
                bool ours = mf.sharedMesh != null && System.Array.IndexOf(options, mf.sharedMesh.name) >= 0;
                if (!shape && !ours) continue;
                if (!cache.TryGetValue(piece, out var m))
                {
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + piece + ".fbx");
                    if (src == null) { Debug.LogWarning("[Remesh] missing " + piece); continue; }
                    var smf = src.GetComponentInChildren<MeshFilter>(); var sr = src.GetComponentInChildren<MeshRenderer>();
                    var extra = new List<Material>();
                    for (int i = 1; i < sr.sharedMaterials.Length; i++) extra.Add(sr.sharedMaterials[i]);
                    m = (smf.sharedMesh, extra.ToArray());
                    cache[piece] = m;
                }
                var own = Flat(r.sharedMaterials.Length > 0 ? r.sharedMaterials[0] : null);
                mf.sharedMesh = m.mesh;
                var mats = new List<Material> { own }; mats.AddRange(m.extra);
                r.sharedMaterials = mats.ToArray();
                // a world-tiled texture would sample the model's (unwrapped) faces oddly: the tiling helper goes
                foreach (var c in mf.GetComponents<Component>()) if (c != null && c.GetType().Name == "WorldTiling") Object.DestroyImmediate(c);
                n++;
            }
            return n;
        }

        /// <summary>The cemetery was laid out before the hill was reshaped: some graves sank under it, some float. Gravestones
        /// stand with their foot a little in the ground; open graves lie on the slope.</summary>
        public static void SettleOnTerrain(Transform root)
        {
            var ter = Terrain.activeTerrain; if (ter == null) return;
            foreach (Transform t in root)
            {
                var p = t.position;
                float h = ter.SampleHeight(p) + ter.transform.position.y;
                if (t.name == "Gravestone") t.position = new Vector3(p.x, h + t.lossyScale.y / 2f - 0.08f, p.z);
                else if (t.name == "Open Grave")
                {
                    var tp = p - ter.transform.position;
                    var normal = ter.terrainData.GetInterpolatedNormal(tp.x / ter.terrainData.size.x, tp.z / ter.terrainData.size.z);
                    float yaw = t.eulerAngles.y;
                    t.SetPositionAndRotation(new Vector3(p.x, h + 0.02f, p.z), Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, yaw, 0f));
                }
            }
        }

        /// <summary>A textured (world-tiled) material as a flat one in its texture's average colour: the models carry their
        /// detail in geometry and have no texture layout to sample.</summary>
        static Material Flat(Material m)
        {
            if (m == null || !m.HasProperty("_BaseMap") || m.GetTexture("_BaseMap") == null) return m;
            string path = Dir + "Materials/" + m.name + " (flat).mat";
            var flat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (flat != null) return flat;
            var tex = m.GetTexture("_BaseMap");
            var rt = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var small = new Texture2D(8, 8, TextureFormat.RGBA32, false); small.ReadPixels(new Rect(0, 0, 8, 8), 0, 0); small.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            Color avg = Color.black; foreach (var c in small.GetPixels()) avg += c; avg /= 64f;
            Object.DestroyImmediate(small);
            flat = new Material(m) { name = m.name + " (flat)" };
            flat.SetTexture("_BaseMap", null);
            var baseC = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            flat.SetColor("_BaseColor", new Color(baseC.r * avg.r, baseC.g * avg.g, baseC.b * avg.b, baseC.a));
            if (flat.HasProperty("_BumpMap")) flat.SetTexture("_BumpMap", null);
            AssetDatabase.CreateAsset(flat, path);
            return flat;
        }

        public static void SetUpMaterials()
        {
            string folder = Dir + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Dir.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Dir.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(a is Material mm)) continue;
                    string mp = folder + "/" + mm.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = mm.name };
                    var col = mm.HasProperty("_BaseColor") ? mm.GetColor("_BaseColor") : mm.color;
                    nm.SetColor("_BaseColor", col);
                    bool metal = mm.name.Contains("Iron") || mm.name.Contains("Brass");
                    nm.SetFloat("_Smoothness", metal ? 0.45f : 0.12f);
                    if (metal) nm.SetFloat("_Metallic", 0.55f);
                    nm.enableInstancing = true;
                    AssetDatabase.CreateAsset(nm, mp);
                }
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }
    }
}
