using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The approved Saltreach furniture (Blender/Saltreach_Furniture.blend, built by Blender/tools/furniture.py from the
    /// stand-ins' own layouts → Art/Saltreach/Furniture/SR_*.fbx, 2026-10-27) into the already built Coast scene.
    /// A fresh <see cref="CoastBuilder"/> build picks the models up by itself (<c>Place</c> loads the FBX before falling
    /// back to <c>StandIn</c>); this swaps them into the scene as it is: each SR_* piece loses its stand-in boxes and
    /// gets the model (its search spot and collider box are separate children and stay), and the model's renderers
    /// take the boxes' places in <see cref="HouseLevels"/> (the floor lists and the per-floor contents). Idempotent:
    /// menu "Ashvale/Chapter 3/Swap in the Saltreach furniture".
    /// </summary>
    public static class FurnitureSwap
    {
        const string Dir = "Assets/_Game/Art/Saltreach/Furniture/";
        const string CoastScene = "Assets/_Game/Scenes/Chapter3 Saltreach/Coast.unity";

        [MenuItem("Ashvale/Chapter 3/Swap in the Saltreach furniture")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var scene = BuilderUtil.OpenScene(CoastScene);
            SetUpMaterials();
            int n = SwapAll();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Furniture] swapped " + n + " pieces");
        }

        /// <summary>The furniture's shared URP materials (Furniture/Materials, one per Blender material), the FBX remapped.</summary>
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
                    if (!(a is Material m)) continue;
                    string mp = folder + "/" + m.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = m.name };
                    nm.SetColor("_BaseColor", m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color);
                    bool metal = m.name.Contains("Iron") || m.name.Contains("Brass");
                    nm.SetFloat("_Smoothness", metal ? 0.45f : m.name.Contains("Bottle") || m.name.Contains("Ink") ? 0.7f : 0.12f);
                    if (metal) nm.SetFloat("_Metallic", 0.5f);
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

        /// <summary>Swap every SR_* piece in the open scene that still has stand-in boxes. Returns how many.</summary>
        public static int SwapAll()
        {
            int n = 0;
            var levels = new Dictionary<HouseLevels, Dictionary<Renderer, List<Renderer>>>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null || !t.name.StartsWith("SR_")) continue;   // (a model destroyed earlier in this loop)
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + t.name + ".fbx");
                if (src == null) continue;
                if (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;   // already a model (a fresh build)
                var old = new List<Renderer>();
                // the stand-in's boxes: its children, and a group's children (the fallen chair's boxes sit in a "Chair" group,
                // so they were missed until 2026-11-09)
                foreach (Transform c in t)
                {
                    if (c.name == "Model") continue;
                    if (c.GetComponent<MeshFilter>() != null && c.GetComponent<Renderer>() != null) { old.Add(c.GetComponent<Renderer>()); continue; }
                    if (c.GetComponent<Collider>() != null || c.childCount == 0) continue;   // its collider box, its search spot
                    foreach (Transform g in c)
                        if (g.GetComponent<MeshFilter>() != null && g.GetComponent<Renderer>() != null && g.GetComponent<Collider>() == null) old.Add(g.GetComponent<Renderer>());
                }
                // nothing left to swap: the model is in already (before 2026-11-09 a rerun destroyed that model first and,
                // the destroyed reference then reading as null, never put it back)
                if (old.Count == 0) continue;
                var prev = t.Find("Model"); if (prev != null) Object.DestroyImmediate(prev.gameObject);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, t);
                go.name = "Model";
                go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one;
                var made = new List<Renderer>(go.GetComponentsInChildren<Renderer>());
                foreach (var r in made) r.gameObject.isStatic = true;
                var lv = t.GetComponentInParent<HouseLevels>();
                if (lv != null)
                {
                    if (!levels.TryGetValue(lv, out var map)) levels[lv] = map = new Dictionary<Renderer, List<Renderer>>();
                    if (old.Count > 0) map[old[0]] = made;               // the model takes the first box's places
                    else foreach (var r in made) map[r] = null;          // a rerun: it is placed by its floor below
                }
                n++;
                // the boxes go once their places are known (below); keep them until then
                foreach (var r in old) r.gameObject.SetActive(false);
                pending.AddRange(old);
            }
            foreach (var kv in levels) Rewrite(kv.Key, kv.Value);
            foreach (var r in pending) if (r != null) Object.DestroyImmediate(r.gameObject);
            pending.Clear();
            return n;
        }

        static readonly List<Renderer> pending = new List<Renderer>();

        static void Rewrite(HouseLevels lv, Dictionary<Renderer, List<Renderer>> map)
        {
            lv.roof = Swap(lv.roof, map); lv.upper = Swap(lv.upper, map); lv.ground = Swap(lv.ground, map); lv.cellar = Swap(lv.cellar, map);
            // the contents list is every furniture renderer of the house (CoastBuilder sets it so): rebuild it
            var furn = lv.transform.Find("Furniture");
            if (furn != null)
            {
                var l = new List<Renderer>();
                foreach (var r in furn.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.activeSelf && r.GetComponent<MeshFilter>() != null) l.Add(r);
                lv.contents = l.ToArray();
            }
            // a rerun: the models already there aren't in any floor list any more — put each with its floor
            foreach (var kv in map)
            {
                if (kv.Value != null) continue;
                var r = kv.Key; float y = lv.transform.InverseTransformPoint(r.bounds.min).y;
                if (lv.cellarFloorY < -0.1f && y < -1.2f) lv.cellar = Add(lv.cellar, r);
                else if (lv.upperFloorY > 0.1f && y > lv.upperFloorY - 0.6f) lv.upper = Add(lv.upper, r);
                else lv.ground = Add(lv.ground, r);
            }
            EditorUtility.SetDirty(lv);
        }

        static Renderer[] Swap(Renderer[] list, Dictionary<Renderer, List<Renderer>> map)
        {
            if (list == null) return list;
            var o = new List<Renderer>();
            foreach (var r in list)
            {
                if (r == null) continue;
                if (map.TryGetValue(r, out var add) && add != null) { o.AddRange(add); continue; }
                if (pending.Contains(r)) continue;   // the other boxes of a swapped piece
                o.Add(r);
            }
            return o.ToArray();
        }

        static Renderer[] Add(Renderer[] list, Renderer r)
        {
            var o = new List<Renderer>(list ?? new Renderer[0]);
            if (!o.Contains(r)) o.Add(r);
            return o.ToArray();
        }
    }
}
