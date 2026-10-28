using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Sunwell's terraced adobe houses from the approved Blender kit (Blender/Sunwell_Houses.blend → Art/Props/Sunwell,
    /// 2026-10-27). The houses <see cref="DesertBuilder"/> lays out keep their "Tier n" boxes as colliders (so walking
    /// and the NavMesh don't change) but stop drawing, with every graybox detail (lip, vigas, door, windows, ladders,
    /// cloth); each terrace is then built from the kit at its real size under "&lt;house&gt;/Adobe Kit": 2 m wall pieces
    /// stretched to fill each side, the door and windows where the old ones were, rounded corners, a parapet along each
    /// side, roof-beam ends on the front, water spouts on the sides, the ladders and an awning over the door.
    /// Idempotent: run again after a rebuild or a kit change.
    /// </summary>
    public static class SunwellDresser
    {
        const string Kit = "Assets/_Game/Art/Props/Sunwell/";
        const string DesertScene = "Assets/_Game/Scenes/Chapter2 Sunscar/Desert.unity";
        const float TierH = 3.4f, Seg = 2f, CornerInset = 0.24f;
        public static readonly string[] Houses = { "Great House", "West House", "East House", "Healer's House", "Weaver's House", "Trader's House", "Southeast House" };
        static readonly string[] Graybox = { "Lip", "Viga", "Door", "Lintel", "Window", "Rail", "Rung", "Cloth" };

        [MenuItem("Ashvale/Chapter 2/Dress Sunwell houses (adobe kit)")]
        static void DressMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var scene = BuilderUtil.OpenScene(DesertScene);
            SetUpMaterials();
            int n = DressAll();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Sunwell] dressed " + n + " houses with the adobe kit");
        }

        /// <summary>Dress every Sunwell house found in the open scene. Returns how many.</summary>
        public static int DressAll()
        {
            int n = 0;
            foreach (var name in Houses)
            {
                var go = GameObject.Find(name);
                if (go != null && Dress(go.transform)) n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- materials

        /// <summary>The kit's colours as shared, editable URP materials (Art/Props/Sunwell/Materials, one per Blender
        /// material name), and every kit FBX remapped onto them.</summary>
        public static void SetUpMaterials()
        {
            string folder = Kit + "Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Kit.TrimEnd('/'), "Materials");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Kit.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(a is Material m)) continue;
                    string mp = folder + "/" + m.name + ".mat";
                    if (AssetDatabase.LoadAssetAtPath<Material>(mp) != null) continue;
                    var nm = new Material(shader) { name = m.name };
                    nm.SetColor("_BaseColor", m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color);
                    nm.SetFloat("_Smoothness", 0.15f);
                    AssetDatabase.CreateAsset(nm, mp);
                }
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.SearchAndRemapMaterials(ModelImporterMaterialName.BasedOnMaterialName, ModelImporterMaterialSearch.Local);
                imp.SaveAndReimport();
            }
            // the roof isn't a kit piece (a slab sized per terrace): its packed-earth colour from the Blender file
            if (AssetDatabase.LoadAssetAtPath<Material>(folder + "/SW_RoofEarth.mat") == null)
            {
                var roof = new Material(shader) { name = "SW_RoofEarth" };
                roof.SetColor("_BaseColor", new Color(0.42f, 0.24f, 0.10f).gamma);
                roof.SetFloat("_Smoothness", 0.05f);
                AssetDatabase.CreateAsset(roof, folder + "/SW_RoofEarth.mat");
            }
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- one house

        struct Tier { public Transform box; public float w, d, y, z; }

        public static bool Dress(Transform house)
        {
            var tiers = new List<Tier>();
            foreach (Transform c in house)
                if (c.name.StartsWith("Tier "))
                    tiers.Add(new Tier { box = c, w = c.localScale.x, d = c.localScale.z, y = c.localPosition.y - c.localScale.y / 2f, z = c.localPosition.z });
            if (tiers.Count == 0 || AssetDatabase.LoadAssetAtPath<GameObject>(Kit + "SW_Wall.fbx") == null) return false;
            tiers.Sort((a, b) => a.y.CompareTo(b.y));

            var old = house.Find("Adobe Kit");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject("Adobe Kit").transform;
            root.SetParent(house, false);

            // what the graybox had: the door's x, the front windows' x per terrace, the ladders' feet
            float doorX = 0f; bool hasDoor = false;
            var windowsX = new List<Vector2>();   // (x, y)
            var ladders = new List<Vector3>();
            foreach (Transform c in house)
            {
                if (c.name == "Door") { doorX = c.localPosition.x; hasDoor = true; }
                else if (c.name == "Window") windowsX.Add(new Vector2(c.localPosition.x, c.localPosition.y));
                else if (c.name == "Rail" && c.localPosition.x > 0f) ladders.Add(c.localPosition);
            }
            // the graybox stops drawing (the tiers keep their colliders)
            foreach (Transform c in house)
            {
                if (c == root) continue;
                bool gray = c.name.StartsWith("Tier ") || System.Array.IndexOf(Graybox, c.name) >= 0;
                if (gray) foreach (var r in c.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }

            var rng = new System.Random(house.name.GetHashCode());
            for (int t = 0; t < tiers.Count; t++)
            {
                var tr = tiers[t];
                var front = new List<float>();
                foreach (var wv in windowsX) if (Mathf.Abs(wv.y - (tr.y + 2.2f)) < 0.5f) front.Add(wv.x);
                BuildTier(root, tr, t == 0 && hasDoor ? doorX : (float?)null, front, rng, t == tiers.Count - 1);
            }
            // ladders up to the next terrace: the foot a little out from the wall, leaning back onto it
            for (int i = 0; i < ladders.Count; i += 2)
            {
                var foot = ladders[i];
                float y0 = 0f; foreach (var tr in tiers) if (tr.y < foot.y) y0 = tr.y;
                Place("SW_Ladder", root, new Vector3(foot.x - 0.32f, y0, foot.z - 0.45f), Quaternion.Euler(14f, 0f, 0f), Vector3.one);
            }
            // an awning over the door
            if (hasDoor)
            {
                var tr = tiers[0];
                string[] cloths = { "SW_AwningRed", "SW_AwningTeal", "SW_AwningGold" };
                Place(cloths[rng.Next(cloths.Length)], root, new Vector3(doorX, tr.y, tr.z - tr.d / 2f), Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            }
            foreach (var r in root.GetComponentsInChildren<Transform>()) r.gameObject.isStatic = true;
            Unbatch(house);
            return true;
        }

        /// <summary>Everything static except batching, on a building the worms can bring down: a static-batched mesh
        /// never moves, so the house would sink and cave in while you still saw it standing (2026-10-28).</summary>
        static void Unbatch(Transform t)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true))
            {
                var f = GameObjectUtility.GetStaticEditorFlags(c.gameObject);
                if ((f & StaticEditorFlags.BatchingStatic) != 0) GameObjectUtility.SetStaticEditorFlags(c.gameObject, f & ~StaticEditorFlags.BatchingStatic);
            }
        }

        /// <summary>Clears static batching on every breakable thing in Sunwell (<see cref="Desert.SiegeChaos.Breakable"/>)
        /// in the saved Desert scene: houses, kivas, palms, walls, stalls, totems, braziers, crops. Safe to run again.</summary>
        [MenuItem("Ashvale/Chapter 2/Unbatch Sunwell's breakable buildings")]
        public static void UnbatchBreakables()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var scene = BuilderUtil.OpenScene(DesertScene);
            var village = GameObject.Find("Sunwell Village");
            int n = 0;
            if (village != null)
                foreach (Transform c in village.transform)
                    if (Desert.SiegeChaos.Breakable(c.name)) { Unbatch(c); n++; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Sunwell] " + n + " breakable buildings no longer static-batched");
        }

        /// <summary>One terrace: walls round all four sides, corners, parapet, roof, beam ends, spouts.</summary>
        static void BuildTier(Transform root, Tier tr, float? doorX, List<float> windowsFront, System.Random rng, bool top)
        {
            float w = tr.w, d = tr.d, y = tr.y, z = tr.z;
            // (outside normal, yaw that turns the kit's outside (+Z) that way, length)
            var sides = new[] { (n: new Vector3(0, 0, -1), yaw: 180f, len: w), (n: new Vector3(1, 0, 0), yaw: 90f, len: d), (n: new Vector3(0, 0, 1), yaw: 0f, len: w), (n: new Vector3(-1, 0, 0), yaw: -90f, len: d) };
            foreach (var s in sides)
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(s.len / Seg));
                float seg = s.len / count, stretch = seg / Seg;
                var along = Vector3.Cross(Vector3.up, s.n);   // runs along the side
                var mid = new Vector3(0f, y, z) + new Vector3(s.n.x * w / 2f, 0f, s.n.z * d / 2f);
                var rot = Quaternion.Euler(0f, s.yaw, 0f);
                int doorSeg = -1, spoutSeg = count / 2;
                var windowSegs = new HashSet<int>();
                if (s.yaw == 180f)
                {
                    if (doorX.HasValue) doorSeg = Nearest(doorX.Value, count, seg, along, w);
                    foreach (var wx in windowsFront) { int k = Nearest(wx, count, seg, along, w); if (k != doorSeg) windowSegs.Add(k); }
                }
                else if (count >= 3) windowSegs.Add(1 + rng.Next(count - 2));   // a window on each longer side
                for (int i = 0; i < count; i++)
                {
                    var p = mid + along * (-s.len / 2f + seg * (i + 0.5f));
                    string piece = i == doorSeg ? "SW_WallDoor" : windowSegs.Contains(i) ? "SW_WallWindow" : "SW_Wall";
                    Place(piece, root, p, rot, new Vector3(stretch, 1f, 1f));
                    if (s.yaw == 180f) Place("SW_Viga", root, p + Vector3.up * (TierH - 0.32f), rot, Vector3.one);
                    if ((s.yaw == 90f || s.yaw == -90f) && i == spoutSeg && count >= 2) Place("SW_Spout", root, p + Vector3.up * (TierH + 0.05f), rot, Vector3.one);
                }
                Place("SW_Parapet", root, mid + Vector3.up * TierH, rot, new Vector3(Mathf.Max(0.5f, s.len - 0.4f), 1f, 1f));
            }
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                    Place("SW_Corner", root, new Vector3(sx * (w / 2f - CornerInset), y, z + sz * (d / 2f - CornerInset)), Quaternion.identity, Vector3.one);
            // the roof: packed earth between the parapets
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(roof.GetComponent<Collider>());
            roof.name = "Roof"; roof.transform.SetParent(root, false);
            roof.transform.localPosition = new Vector3(0f, y + TierH - 0.05f, z);
            roof.transform.localScale = new Vector3(w - 0.4f, 0.2f, d - 0.4f);
            var rm = AssetDatabase.LoadAssetAtPath<Material>(Kit + "Materials/SW_RoofEarth.mat");
            if (rm != null) roof.GetComponent<Renderer>().sharedMaterial = rm;
        }

        static int Nearest(float x, int count, float seg, Vector3 along, float len)
        {
            // segment i's centre is at along * (-len/2 + seg*(i+0.5)); along the front runs -X, so t = -x
            float t = x * Mathf.Sign(along.x == 0f ? 1f : along.x);
            int k = Mathf.FloorToInt((t + len / 2f) / seg);
            return Mathf.Clamp(k, 0, count - 1);
        }

        static GameObject Place(string piece, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Kit + piece + ".fbx");
            if (src == null) { Debug.LogWarning("[Sunwell] missing kit piece " + piece); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = localPos; go.transform.localRotation = localRot; go.transform.localScale = scale;
            return go;
        }
    }
}
