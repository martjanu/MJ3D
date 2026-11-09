using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter III's own pieces (the interiors audit, backlog 1; the user, 2026-11-09). Runs on the open Coast scene and
    /// can run again:
    /// <list type="bullet">
    /// <item>Warehouses 1 and 2 and the Sea Chapel were walled with Ashvale's church-stone kit (AVK_StoneWall,
    /// AVK_StoneWallWindow, AVK_StoneWallFill, AVK_GableStone). Each piece is swapped for Saltreach's own sea-stone version
    /// (Blender/tools/sr_own_pieces.py → SRK_*) at the same transform; those pieces follow the same conventions. The
    /// walls' hide lists (BuildingInterior, HouseLevels) follow. <see cref="TownKitDresser"/> now picks the SRK stone
    /// pieces for Saltreach's buildings itself.</item>
    /// <item>The Town Hall's long table, benches, notice board, notices and cold hearth were plain boxes. Saltreach models
    /// (SR_LongTable, SR_LongBench, SR_NoticeBoard, SR_Notice, the existing SR_Fireplace) now fill those boxes; each box
    /// keeps its collider and stops drawing.</item>
    /// <item>The houses' fallen chairs were still their cube stand-ins (the boxes sit one level deeper than the other
    /// pieces'): <see cref="FurnitureSwap"/> now finds them and swaps in SR_ChairFallen.</item>
    /// </list>
    /// </summary>
    public static class SaltreachOwnPass
    {
        const string Kit = "Assets/_Game/Art/Props/Saltreach/Kit/", Furn = "Assets/_Game/Art/Saltreach/Furniture/";
        const string OwnTag = " [own]";
        static readonly string[] StonePieces = { "StoneWall", "StoneWallWindow", "StoneWallFill", "GableStone" };

        [MenuItem("Ashvale/Chapter 3/Own pieces: sea-stone walls, the Town Hall, fallen chairs (open Coast)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            Debug.Log("[Saltreach own] " + Run());
        }

        public static string Run()
        {
            var root = GameObject.Find("Saltreach");
            if (root == null) return "open the Coast scene first";
            typeof(TownKitDresser).GetMethod("SetUpMaterials", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.Invoke(null, null);
            FurnitureSwap.SetUpMaterials();
            var map = new Dictionary<Renderer, List<Renderer>>();
            int stone = SwapStone(root.transform, map, out int missing);
            int hall = TownHall(root.transform, map);
            Remap(map);
            int chairs = FurnitureSwap.SwapAll();
            EditorSceneManager.MarkSceneDirty(root.scene);
            return stone + " stone wall pieces swapped (" + missing + " missing), " + hall + " Town Hall pieces, " + chairs + " furniture pieces (re)swapped";
        }

        // ------------------------------------------------------------------ the sea-stone walls

        static int SwapStone(Transform root, Dictionary<Renderer, List<Renderer>> map, out int missing)
        {
            int n = 0; missing = 0;
            var src = new Dictionary<string, GameObject>();
            foreach (var p in StonePieces)
            {
                src[p] = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "SRK_" + p + ".fbx");
                if (src[p] == null) missing++;
            }
            foreach (var t in new List<Transform>(root.GetComponentsInChildren<Transform>(true)))
            {
                if (t == null || !PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                var orig = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject);
                string path = orig != null ? AssetDatabase.GetAssetPath(orig) : null;
                if (path == null || !path.Contains("/Ashvale/Kit/AVK_")) continue;
                string piece = System.IO.Path.GetFileNameWithoutExtension(path).Substring(4);
                if (!src.TryGetValue(piece, out var s) || s == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(s, t.parent);
                go.name = t.name.Replace("AVK_", "SRK_");
                go.transform.SetSiblingIndex(t.GetSiblingIndex());
                go.transform.localPosition = t.localPosition; go.transform.localRotation = t.localRotation; go.transform.localScale = t.localScale;
                go.layer = t.gameObject.layer;
                GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(t.gameObject));
                foreach (var c in t.GetComponents<Collider>()) CopyCollider(c, go);
                var made = new List<Renderer>(go.GetComponentsInChildren<Renderer>(true));
                bool first = true;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { map[r] = first ? made : null; first = false; }
                go.SetActive(t.gameObject.activeSelf);
                Object.DestroyImmediate(t.gameObject);
                n++;
            }
            return n;
        }

        static void CopyCollider(Collider c, GameObject to)
        {
            if (c is BoxCollider b) { var nb = to.AddComponent<BoxCollider>(); nb.center = b.center; nb.size = b.size; nb.isTrigger = b.isTrigger; }
            else if (c is MeshCollider) { var mf = to.GetComponentInChildren<MeshFilter>(); var nm = to.AddComponent<MeshCollider>(); if (mf != null) nm.sharedMesh = mf.sharedMesh; }
        }

        // ------------------------------------------------------------------ the Town Hall

        static int TownHall(Transform root, Dictionary<Renderer, List<Renderer>> map)
        {
            var hall = root.Find("Town Square/Town Hall");
            if (hall == null) return 0;
            foreach (var t in new List<Transform>(hall.GetComponentsInChildren<Transform>(true)))
                if (t != null && t.name.EndsWith(OwnTag) && t.GetComponentInParent<BuildingInterior>(true) != null && PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))
                    Object.DestroyImmediate(t.gameObject);
            var bi = hall.GetComponent<BuildingInterior>();
            int n = 0;
            foreach (var t in new List<Transform>(hall.GetComponentsInChildren<Transform>(true)))
            {
                var mf = t.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || mf.sharedMesh.name != "Cube") continue;
                string model; Vector3 want = Vector3.zero;
                PieceFit.BoxIn(t, hall, out var size, out var centre, out var rot);
                switch (t.name)
                {
                    case "Long Table": model = "SR_LongTable"; break;
                    case "Bench": model = "SR_LongBench"; break;
                    case "Notice Board": model = "SR_NoticeBoard"; want = Inward(centre, bi); break;
                    case "Notice": model = "SR_Notice"; want = Inward(centre, bi); break;
                    case "Cold Hearth": model = "SR_Fireplace"; want = Inward(centre, bi); break;
                    default: continue;
                }
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Furn + model + ".fbx");
                if (src == null) { Debug.LogWarning("[Saltreach own] no " + model); continue; }
                var go = PieceFit.Into(src, t.parent, t.name + " (" + model + ")" + OwnTag, size, t.parent == hall ? centre : t.parent.InverseTransformPoint(hall.TransformPoint(centre)),
                                       t.parent == hall ? rot : Quaternion.Inverse(t.parent.rotation) * hall.rotation * rot, Vector3.forward,
                                       t.parent == hall ? want : Quaternion.Inverse(t.parent.rotation) * hall.rotation * want);
                var r = t.GetComponent<Renderer>();
                if (r != null) { map[r] = new List<Renderer>(go.GetComponentsInChildren<Renderer>()); r.enabled = false; }
                n++;
            }
            return n;
        }

        /// <summary>Away from the nearest wall, into the room (in the hall's frame).</summary>
        static Vector3 Inward(Vector3 p, BuildingInterior bi)
        {
            var half = bi != null ? bi.interiorSize * 0.5f : new Vector3(5f, 0f, 5f);
            float dx = half.x - Mathf.Abs(p.x), dz = half.z - Mathf.Abs(p.z);
            return dx < dz ? new Vector3(-Mathf.Sign(p.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(p.z));
        }

        // ------------------------------------------------------------------ the hide lists follow

        static void Remap(Dictionary<Renderer, List<Renderer>> map)
        {
            if (map.Count == 0) return;
            foreach (var bi in Object.FindObjectsByType<BuildingInterior>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bi.roof = Swap(bi.roof, map, null, out _);
                bi.walls = Swap(bi.walls, map, bi.wallNormals, out var wn); bi.wallNormals = wn;
                EditorUtility.SetDirty(bi);
            }
            foreach (var lv in Object.FindObjectsByType<HouseLevels>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                lv.roof = Swap(lv.roof, map, null, out _); lv.upper = Swap(lv.upper, map, null, out _);
                lv.ground = Swap(lv.ground, map, null, out _); lv.cellar = Swap(lv.cellar, map, null, out _);
                lv.contents = Swap(lv.contents, map, null, out _);
                lv.partitions = Swap(lv.partitions, map, lv.partitionNormals, out var pn, lv.partitionLevels, out var pl);
                lv.partitionNormals = pn; lv.partitionLevels = pl;
                EditorUtility.SetDirty(lv);
            }
        }

        static Renderer[] Swap(Renderer[] list, Dictionary<Renderer, List<Renderer>> map, Vector3[] normals, out Vector3[] outNormals)
            => Swap(list, map, normals, out outNormals, null, out _);

        static Renderer[] Swap(Renderer[] list, Dictionary<Renderer, List<Renderer>> map, Vector3[] normals, out Vector3[] outNormals, int[] levels, out int[] outLevels)
        {
            outNormals = normals; outLevels = levels;
            if (list == null) return list;
            var o = new List<Renderer>(); var on = new List<Vector3>(); var ol = new List<int>();
            for (int i = 0; i < list.Length; i++)
            {
                var r = list[i];
                List<Renderer> add = null;
                bool hasMap = (object)r != null && map.TryGetValue(r, out add);   // (a swapped-out renderer is destroyed by now: compare by reference)
                if (!hasMap && r == null) continue;
                IEnumerable<Renderer> put = hasMap ? (IEnumerable<Renderer>)(add ?? new List<Renderer>()) : new[] { r };
                foreach (var a in put)
                {
                    o.Add(a);
                    if (normals != null && i < normals.Length) on.Add(normals[i]);
                    if (levels != null && i < levels.Length) ol.Add(levels[i]);
                }
            }
            if (normals != null) outNormals = on.ToArray();
            if (levels != null) outLevels = ol.ToArray();
            return o.ToArray();
        }
    }
}
