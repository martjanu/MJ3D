using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Ashvale's curtain wall from the approved Blender pieces (Blender/Town_Walls.blend, built by
    /// Blender/tools/town_walls.py → Art/Props/Ashvale/Walls/AVW_*.fbx, 2026-10-27). What <see cref="TownWallBuilder"/>
    /// made stays — every box, cylinder and the code-made cone keeps its collider — but stops drawing (its mesh is
    /// taken away); under each section, tower and the gate arch a "Kit" child carries the model: AVW_Wall pieces
    /// stretched along the section (outside where the old merlons were), AVW_Tower scaled to each tower, AVW_GateArch
    /// over the gate, and AVW_Gate (the closed leaves) with AVW_GateInfill (the boards up to the arch) in the south gate's box. The OcclusionGroups on each part pick the
    /// new renderers up as children. Idempotent: menu
    /// "Ashvale/Dress Town Walls (Blender kit)"; run it again after Build Town Wall.
    /// </summary>
    public static class TownWallDresser
    {
        const string Dir = "Assets/_Game/Art/Props/Ashvale/Walls/";
        const float PieceLen = 4f, TowerR = 3.2f, TowerH = 11f, ArchW = 7.2f, GateW = 6f, GateH = 3.6f;

        [MenuItem("Ashvale/Dress Town Walls (Blender kit)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var scene = BuilderUtil.OpenScene("Assets/_Game/Scenes/Chapter1 Ashvale/Town.unity");
            int n = Dress();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[TownWalls] dressed " + n + " parts");
        }

        public static int Dress()
        {
            SetUpMaterials();
            var root = GameObject.Find("Town Walls");
            if (root == null) { Debug.LogWarning("[TownWalls] no Town Walls"); return 0; }
            int n = 0;
            foreach (Transform part in root.transform)
            {
                var old = part.Find("Kit"); if (old != null) Object.DestroyImmediate(old.gameObject);
                bool done = part.name == "Wall Section" ? Section(part) : part.name == "Tower" ? Tower(part) : part.name == "Gatehouse Arch" ? Arch(part) : false;
                if (!done) continue;
                foreach (var mf in part.GetComponentsInChildren<MeshFilter>(true))
                    if (!mf.transform.IsChildOf(part.Find("Kit"))) mf.sharedMesh = null;   // stops drawing; colliders keep their own meshes
                n++;
            }
            if (Gate()) n++;
            return n;
        }

        /// <summary>The south gate's closed leaves (AVW_Gate, Blender/tools/town_gate.py, approved 2026-10-28) in place of
        /// the builder's box: the box keeps its collider (and the "Gate Use" doorway beside it), the model fills its size.</summary>
        static bool Gate()
        {
            var south = GameObject.Find("South Gate"); if (south == null) return false;
            var box = south.transform.Find("Gate"); if (box == null) return false;
            var old = box.Find("Kit"); if (old != null) Object.DestroyImmediate(old.gameObject);
            var s = box.lossyScale;
            var p = box.position; p.y -= s.y / 2f;
            var kit = Kit(box);
            if (Put(kit, "AVW_Gate", p, Quaternion.LookRotation(Vector3.back), new Vector3(s.x / GateW, s.y / GateH, 1f)) == null) return false;
            // the oak infill between the leaves' top and the arch (AVW_GateInfill, approved 2026-10-28): made to the arch's
            // 7 m opening, springing 3 m, crown 4.6 m, from the same foot, so it isn't stretched with the box
            Put(kit, "AVW_GateInfill", p, Quaternion.LookRotation(Vector3.back), Vector3.one);
            var mf = box.GetComponent<MeshFilter>(); if (mf != null) mf.sharedMesh = null;   // stops drawing; the BoxCollider stays
            return true;
        }

        static Transform Kit(Transform part)
        {
            var k = new GameObject("Kit").transform; k.SetParent(part, false);
            k.position = Vector3.zero; k.rotation = Quaternion.identity; k.localScale = Vector3.one;
            return k;
        }

        static GameObject Put(Transform kit, string piece, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + piece + ".fbx");
            if (src == null) { Debug.LogWarning("[TownWalls] missing " + piece); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, kit);
            go.transform.position = pos; go.transform.rotation = rot;
            var ps = kit.lossyScale;
            go.transform.localScale = new Vector3(scale.x / ps.x, scale.y / ps.y, scale.z / ps.z);
            go.isStatic = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
            return go;
        }

        /// <summary>A straight run: the "Wall" box gives its line; the merlons say which side is outside.</summary>
        static bool Section(Transform part)
        {
            var wall = part.Find("Wall"); if (wall == null) return false;
            var s = wall.lossyScale; bool alongX = s.x >= s.z;
            float len = alongX ? s.x : s.z;
            var c = wall.position; c.y = wall.position.y - s.y / 2f;
            var along = alongX ? Vector3.right : Vector3.forward;
            // outside: the side the merlons stand on
            Vector3 outward = alongX ? Vector3.back : Vector3.left;
            foreach (Transform m in part)
                if (m.name == "Merlon") { var d = m.position - wall.position; float side = alongX ? d.z : d.x; outward = alongX ? new Vector3(0f, 0f, Mathf.Sign(side)) : new Vector3(Mathf.Sign(side), 0f, 0f); break; }
            var rot = Quaternion.LookRotation(outward);
            var right = rot * Vector3.right;
            int count = Mathf.Max(1, Mathf.RoundToInt(len / PieceLen));
            float seg = len / count;
            var kit = Kit(part);
            for (int i = 0; i < count; i++)
            {
                float t = -len / 2f + seg * (i + 0.5f);
                Put(kit, "AVW_Wall", c + along * t, rot, new Vector3(seg / PieceLen, 1f, 1f));
            }
            return true;
        }

        static bool Tower(Transform part)
        {
            var body = part.Find("Body"); if (body == null) return false;
            var s = body.lossyScale;
            float r = s.x / 2f, h = s.y * 2f;
            var foot = body.position - Vector3.up * h / 2f;
            Put(Kit(part), "AVW_Tower", foot, Quaternion.identity, new Vector3(r / TowerR, h / TowerH, r / TowerR));
            return true;
        }

        static bool Arch(Transform part)
        {
            var arch = part.Find("Gate Arch"); if (arch == null) return false;
            var s = arch.lossyScale;
            var p = arch.position; p.y = 0f;
            // the gate is in the south wall: the outside looks south (-z)
            Put(Kit(part), "AVW_GateArch", p, Quaternion.LookRotation(Vector3.back), new Vector3((s.x - 0.2f) / ArchW, 1f, 1f));
            return true;
        }

        static void SetUpMaterials()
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
                    nm.SetFloat("_Smoothness", m.name.EndsWith("Iron") ? 0.4f : 0.1f);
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
