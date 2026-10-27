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

        /// <summary>Chapter II: the Far Oasis, Sunwell village, the Temple of the Sun (Blender/tools/sunwell_pieces.py).</summary>
        public static readonly Dictionary<string, string> FarOasis = new Dictionary<string, string>
        {
            { "Rim Stone", "DS_RimRock_A|DS_RimRock_B|DS_RimRock_C" }, { "Reed", "DS_Reeds" },
        };

        public static readonly Dictionary<string, string> SunwellVillage = new Dictionary<string, string>
        {
            { "Wall", "DS_AdobeWall" }, { "Counter", "DS_Counter" }, { "Awning", "DS_Awning" }, { "Post", "DS_Pole" }, { "Ladder", "DS_Pole" },
            { "Banner Pole", "DS_Pole" }, { "Rung", "DS_Rung" }, { "Kiva Wall", "DS_KivaWall" }, { "Kiva Roof", "DS_KivaRoof" },
            { "Carving", "DS_Drum_A|DS_Drum_B|DS_Drum_C" }, { "Eyes", "DS_Eyes" }, { "Wings", "DS_Wings" }, { "Bowl", "DS_BrazierBowl" },
            { "Stand", "DS_BrazierStand" }, { "Banner", "DS_Banner" }, { "Lamp", "DS_Lamp" },
        };

        public static readonly Dictionary<string, string> Temple = MakeTemple();

        static Dictionary<string, string> MakeTemple()
        {
            var d = new Dictionary<string, string>
            {
                { "Platform", "DS_TempleBase" }, { "Terrace", "DS_TempleBase" }, { "Hall", "DS_TempleHall" }, { "Roof", "DS_TempleRoof" },
                { "Column", "DS_Column" }, { "Door", "DS_TempleDoor" }, { "Sun Disc", "DS_SunDisc" },
            };
            for (int i = 1; i <= 8; i++) { d["Lower Step " + i] = "DS_Step"; d["Upper Step " + i] = "DS_Step"; }
            return d;
        }

        /// <summary>Chapter V: the Bell Tower's belfry walk and the sea-gate chain (Blender/tools/leftover_pieces.py).</summary>
        public static readonly Dictionary<string, string> Belfry = new Dictionary<string, string>
        {
            { "Walk N", "VM_WalkX" }, { "Walk S", "VM_WalkX" }, { "Walk E", "VM_WalkZ" }, { "Walk W", "VM_WalkZ" },
            { "Parapet N", "VM_ParapetX" }, { "Parapet S", "VM_ParapetX" }, { "Parapet E", "VM_ParapetZ" }, { "Parapet W", "VM_ParapetZ" },
            { "Corbel", "VM_Corbel" }, { "Trapdoor", "VM_Trapdoor" },
        };

        public static readonly Dictionary<string, string> SeaGateChain = new Dictionary<string, string> { { "Link", "VM_ChainLink" } };

        /// <summary>Chapter 0: the Homestead's cellar, house floor, garden beds, harness peg and den mouth.</summary>
        public static readonly Dictionary<string, string> Cellar = new Dictionary<string, string>
        {
            { "Cellar Floor", "HS_CellarFloor" }, { "Cellar Wall N", "HS_CellarWallX" }, { "Cellar Wall S", "HS_CellarWallX" },
            { "Cellar Wall E", "HS_CellarWallZ" }, { "Cellar Wall W", "HS_CellarWallZ" }, { "Cellar Roof", "HS_CellarRoof" },
            { "Ladder", "HS_LadderRails" }, { "Rung", "HS_Rung" }, { "Barrels", "HS_Barrel" }, { "Sacks", "HS_Sacks" },
        };

        public static readonly Dictionary<string, string> HomesteadOdds = new Dictionary<string, string>
        {
            { "Harness Peg", "HS_HarnessPeg" }, { "Den Mouth", "HS_DenMouth" }, { "Garden Bed", "HS_GardenBed" }, { "Floor", "HS_Floor" },
        };

        [MenuItem("Ashvale/Remesh Shapes (lighthouse, gate, cemetery, Sunwell, belfry, Homestead)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            SetUpMaterials();
            const string desert = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";
            const string vellmark = "Assets/_Game/Scenes/Chapter5 Vellmark/Vellmark.unity";
            const string homestead = "Assets/_Game/Scenes/Chapter0 Homestead/Homestead.unity";
            foreach (var (path, root, map) in new[] {
                ("Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity", "Lighthouse", Lighthouse),
                ("Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity", "Sea Chapel", Cemetery),
                ("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity", "South Gate", SouthGate),
                (desert, "Far Oasis", FarOasis), (desert, "Sunwell Village", SunwellVillage), (desert, "Temple of the Sun", Temple),
                (vellmark, "Belfry", Belfry), (vellmark, "Sea Gate Chain", SeaGateChain),
                (homestead, "Cellar", Cellar), (homestead, "Stable", HomesteadOdds), (homestead, "Odds", HomesteadOdds),
                (homestead, "Yard", HomesteadOdds), (homestead, "House", HomesteadOdds) })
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
            var cache = new Dictionary<string, (Mesh mesh, Material[] mats)>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!map.TryGetValue(mf.name, out var pieces)) continue;
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled) continue;                         // invisible walk / blocker boxes stay as they are
                var options = pieces.Split('|');
                var at = mf.transform.position;
                string piece = options[Mathf.Abs(Mathf.RoundToInt(at.x * 7f) * 31 + Mathf.RoundToInt(at.y * 7f) * 17 + Mathf.RoundToInt(at.z * 7f)) % options.Length];
                bool shape = mf.sharedMesh != null && System.Array.IndexOf(Builtin, mf.sharedMesh.name) >= 0 && AssetDatabase.GetAssetPath(mf.sharedMesh) == "Library/unity default resources";
                bool ours = mf.sharedMesh != null && System.Array.IndexOf(options, mf.sharedMesh.name) >= 0;
                if (ours) piece = mf.sharedMesh.name;                          // a second run keeps the design it already has
                if (!shape && !ours) continue;
                if (!cache.TryGetValue(piece, out var m))
                {
                    var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + piece + ".fbx");
                    if (src == null) { Debug.LogWarning("[Remesh] missing " + piece); continue; }
                    var smf = src.GetComponentInChildren<MeshFilter>(); var sr = src.GetComponentInChildren<MeshRenderer>();
                    m = (smf.sharedMesh, sr.sharedMaterials);
                    cache[piece] = m;
                }
                // the object's own colour goes where the model has its "RMX_Main_…" slot (not always the first submesh)
                var cur = r.sharedMaterials;
                Material own0 = null;
                if (ours) { foreach (var c in cur) if (c != null && System.Array.IndexOf(m.mats, c) < 0) { own0 = c; break; } }   // the one that isn't the model's
                else if (cur.Length > 0) own0 = cur[0];
                var own = Flat(own0);
                mf.sharedMesh = m.mesh;
                var mats = new Material[m.mats.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = m.mats[i] != null && m.mats[i].name.StartsWith("RMX_Main") ? own : m.mats[i];
                r.sharedMaterials = mats;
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
                    bool metal = mm.name.Contains("Iron") || mm.name.Contains("Brass") || mm.name.Contains("Bronze") || mm.name.Contains("Gold");
                    nm.SetFloat("_Smoothness", metal ? 0.45f : 0.12f);
                    if (metal) nm.SetFloat("_Metallic", 0.55f);
                    if (mm.name.Contains("Ember"))
                    {
                        nm.EnableKeyword("_EMISSION"); nm.SetColor("_EmissionColor", col * 2.5f);
                        nm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    }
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
