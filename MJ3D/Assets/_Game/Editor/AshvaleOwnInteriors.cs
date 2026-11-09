using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter I's own interior furniture (backlog 1, the interiors audit; the user, 2026-11-09). The town's five walk-in
    /// buildings borrowed other sets: Saltreach's counter, tables, fireplace, bench and painting
    /// (<see cref="InteriorSwap.FitShellPieces"/>) and Kenney's chairs, barrels, chests, pots, potions, shields, swords,
    /// spears, tables, banners, lanterns and benches (<see cref="TownInteriorsPass"/>). This puts Ashvale's own models
    /// (Blender/tools/av_interiors_own.py → Art/Props/Ashvale/Interiors/Own/AV_Own*.fbx) in their places:
    /// <list type="bullet">
    /// <item>The big pieces are fitted to the boxes the shells were built with (which keep their colliders), each one
    /// turned to face the room: every building its own counter, the Inn's tables and hearth, the Guild's bench and board.</item>
    /// <item>Each Kenney piece is replaced by its Ashvale counterpart fitted into the same bounds. The Kenney object
    /// stays in the scene switched off and tagged EditorOnly, so a re-run can fit again; builds strip it. A collider it
    /// had moves to the new piece. Wall decor that hides with its wall keeps doing so (BuildingInterior.walls).</item>
    /// </list>
    /// Runs on the open Town scene and can run again. Chapter IX's ruins (a copy of the town) get their own set later.
    /// </summary>
    public static class AshvaleOwnInteriors
    {
        const string Dir = "Assets/_Game/Art/Props/Ashvale/Interiors/Own/";
        const string KenneyRoot = "Assets/_Game/Art/Kenney/";
        const string OwnTag = " [own]", KenneyTag = " [kenney]";
        static readonly string[] Buildings = { "Inn", "Adventurers' Guild", "Blacksmith", "Alchemist", "General Trader" };

        /// <summary>A shell box's own model and the direction its front (model +z, or +x for the bench) should face.</summary>
        struct Fit { public string model; public Vector3 modelFront; public string face; }

        static Fit? ShellPiece(string building, string box)
        {
            var z = new Vector3(0f, 0f, 1f); var x = new Vector3(1f, 0f, 0f);
            switch (box)
            {
                case "Counter":
                    string m = building == "Inn" ? "AV_OwnInnBar" : building == "Blacksmith" ? "AV_OwnSmithCounter" : building == "Alchemist" ? "AV_OwnAlchCounter" : "AV_OwnTraderCounter";
                    return new Fit { model = m, modelFront = z, face = "door" };
                case "Desk": return new Fit { model = "AV_OwnGuildDesk", modelFront = z, face = "door" };
                case "Table 1": case "Table 2": return new Fit { model = "AV_OwnInnTable", modelFront = z, face = "none" };
                case "Hearth": return new Fit { model = "AV_OwnInnHearth", modelFront = z, face = "room" };
                case "Bench": return new Fit { model = "AV_OwnGuildBench", modelFront = x, face = "room" };
                case "Notice Board": return new Fit { model = "AV_OwnNoticeBoard", modelFront = z, face = "room" };
            }
            return null;
        }

        static readonly Dictionary<string, string> KenneyToOwn = new Dictionary<string, string>
        {
            { "MiniDungeon/barrel", "AV_OwnBarrel" }, { "MiniDungeon/chair", "AV_OwnChair" }, { "MiniDungeon/chest", "AV_OwnChest" },
            { "MiniDungeon/pot", "AV_OwnPot" }, { "MiniDungeon/potion", "AV_OwnPotion" }, { "MiniDungeon/shield-rectangle", "AV_OwnShieldRect" },
            { "MiniDungeon/shield-round", "AV_OwnShieldRound" }, { "MiniDungeon/table", "AV_OwnTable" }, { "MiniDungeon/weapon-spear", "AV_OwnSpear" },
            { "MiniDungeon/weapon-sword", "AV_OwnSword" }, { "MiniDungeon/banner", "AV_OwnBannerGuild" }, { "FantasyTown/banner-red", "AV_OwnBannerRed" },
            { "FantasyTown/banner-green", "AV_OwnBannerGreen" }, { "FantasyTown/lantern", "AV_OwnLantern" }, { "FantasyTown/stall-bench", "AV_OwnStallBench" },
        };

        [MenuItem("Ashvale/Chapter 1/Own interiors: replace the borrowed furniture in the open Town")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            var r = Run();
            Debug.Log("[Own interiors] " + r);
        }

        public static string Run()
        {
            InteriorSwap.SetUpMaterials();
            var root = GameObject.Find("Town/Buildings");
            if (root == null) return "open the Town scene first";
            int shells = 0, kenney = 0, missing = 0;
            foreach (var name in Buildings)
            {
                var b = root.transform.Find(name);
                var bi = b != null ? b.GetComponent<BuildingInterior>() : null;
                if (bi == null) { Debug.LogWarning("[Own interiors] no " + name); continue; }
                shells += FitShells(bi, name, ref missing);
                kenney += SwapKenney(bi, ref missing);
                EditorUtility.SetDirty(bi);
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            return shells + " shell pieces fitted, " + kenney + " Kenney pieces replaced, " + missing + " models missing";
        }

        // ------------------------------------------------------------------ the shell boxes

        static int FitShells(BuildingInterior bi, string building, ref int missing)
        {
            int n = 0;
            var kids = new List<Transform>(); foreach (Transform c in bi.transform) kids.Add(c);
            // what an earlier pass put on the boxes: Saltreach's pieces, or ours from an earlier run
            foreach (var c in kids)
                if (c.name.Contains("(SR_") || c.name.EndsWith(OwnTag)) Object.DestroyImmediate(c.gameObject);
            kids.Clear(); foreach (Transform c in bi.transform) kids.Add(c);
            foreach (var c in kids)
            {
                if (c == null || c.name.EndsWith(OwnTag)) continue;
                var fit = ShellPiece(building, c.name);
                if (fit == null || c.GetComponent<BoxCollider>() == null && c.name != "Notice Board") continue;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + fit.Value.model + ".fbx");
                if (src == null) { missing++; Debug.LogWarning("[Own interiors] no model " + fit.Value.model); continue; }
                var mb = LocalBounds(src.transform, src);
                var size = c.localScale;
                // the face it should show: toward the door (-z), into the room (away from its wall), or either
                Vector3 want = Vector3.zero;
                if (fit.Value.face == "door") want = Vector3.back;
                else if (fit.Value.face == "room")
                {
                    var p = c.localPosition; p.y = 0f;
                    want = Mathf.Abs(p.x) / Mathf.Max(0.01f, bi.interiorSize.x) > Mathf.Abs(p.z) / Mathf.Max(0.01f, bi.interiorSize.z) ? new Vector3(-Mathf.Sign(p.x), 0f, 0f) : new Vector3(0f, 0f, -Mathf.Sign(p.z));
                }
                // of the four quarter turns, those that lay the model's long side along the box's; then the one facing best
                float bestScore = float.MinValue; Quaternion best = Quaternion.identity;
                for (int k = 0; k < 4; k++)
                {
                    var q = Quaternion.Euler(0f, 90f * k, 0f);
                    var rs = Abs(q * mb.size);
                    bool alongOk = (rs.x >= rs.z) == (size.x >= size.z) || Mathf.Abs(size.x - size.z) < 0.05f;
                    float score = (alongOk ? 10f : 0f) + (want == Vector3.zero ? (k == 0 ? 1f : 0f) : Vector3.Dot(q * fit.Value.modelFront, want));
                    if (score > bestScore) { bestScore = score; best = q; }
                }
                var rot = c.localRotation * best;
                var inModel = Abs(Quaternion.Inverse(best) * size);       // the box, seen in the model's own axes
                var scale = new Vector3(inModel.x / mb.size.x, inModel.y / mb.size.y, inModel.z / mb.size.z);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(src, bi.transform);
                go.name = c.name + " (" + fit.Value.model + ")" + OwnTag;
                go.transform.localRotation = rot;
                go.transform.localScale = scale;
                var bottom = c.localPosition - Vector3.up * size.y / 2f;
                go.transform.localPosition = bottom - rot * Vector3.Scale(scale, new Vector3(mb.center.x, mb.min.y, mb.center.z));
                go.isStatic = true;
                foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                var r = c.GetComponent<Renderer>(); if (r != null) r.enabled = false;   // a box still drawing (none should)
                n++;
            }
            return n;
        }

        // ------------------------------------------------------------------ Kenney's pieces

        static int SwapKenney(BuildingInterior bi, ref int missing)
        {
            int n = 0;
            var wallMap = new Dictionary<Renderer, List<Renderer>>();
            // a re-run: our earlier pieces go, the switched-off Kenney ones are fitted again
            var all = new List<Transform>(bi.GetComponentsInChildren<Transform>(true));
            foreach (var t in all) if (t != null && (t.name.EndsWith(OwnTag) || t.name.EndsWith(OwnTag + " [knocked]")) && t.parent != bi.transform && t.GetComponentInParent<BuildingInterior>(true) == bi)
                {
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true)) wallMap[r] = null;
                    Object.DestroyImmediate(t.gameObject);
                }
            all = new List<Transform>(bi.GetComponentsInChildren<Transform>(true));
            foreach (var t in all)
            {
                if (t == null) continue;
                var go = t.gameObject;
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) continue;
                var srcAsset = PrefabUtility.GetCorrespondingObjectFromOriginalSource(go);
                string path = srcAsset != null ? AssetDatabase.GetAssetPath(srcAsset) : null;
                if (path == null || !path.StartsWith(KenneyRoot)) continue;
                string key = path.Substring(KenneyRoot.Length).Replace(".fbx", "");
                if (!KenneyToOwn.TryGetValue(key, out var own)) { Debug.LogWarning("[Own interiors] no counterpart for " + key); continue; }
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + own + ".fbx");
                if (src == null) { missing++; continue; }

                var kb = LocalBounds(t, go);                                 // the Kenney piece, in its own space
                var ob = LocalBounds(src.transform, src);
                var s = new Vector3(Ratio(kb.size.x, ob.size.x), Ratio(kb.size.y, ob.size.y), Ratio(kb.size.z, ob.size.z));
                var piece = (GameObject)PrefabUtility.InstantiatePrefab(src, t.parent);
                string baseName = t.name.EndsWith(KenneyTag) ? t.name.Substring(0, t.name.Length - KenneyTag.Length) : t.name;
                piece.name = baseName + OwnTag;
                piece.transform.SetSiblingIndex(t.GetSiblingIndex() + 1);
                piece.transform.localRotation = t.localRotation;
                piece.transform.localScale = Vector3.Scale(t.localScale, s);
                piece.transform.localPosition = t.localPosition + t.localRotation * Vector3.Scale(t.localScale, kb.center - Vector3.Scale(s, ob.center));
                piece.layer = go.layer;
                foreach (var tr in piece.GetComponentsInChildren<Transform>()) { tr.gameObject.isStatic = go.isStatic; tr.gameObject.layer = go.layer; }
                if (go.GetComponent<Collider>() != null)
                {
                    var bc = piece.AddComponent<BoxCollider>(); bc.center = ob.center; bc.size = ob.size;
                }
                // its renderers take the Kenney ones' places in the wall lists
                var made = new List<Renderer>(piece.GetComponentsInChildren<Renderer>());
                bool first = true;
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { wallMap[r] = first ? made : null; first = false; }
                // the Kenney piece stays, off and editor-only, so a re-run can fit again
                go.name = baseName + KenneyTag;
                go.SetActive(false);
                go.tag = "EditorOnly";
                n++;
            }
            if (wallMap.Count > 0)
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
            }
            return n;
        }

        // ------------------------------------------------------------------ helpers

        static float Ratio(float a, float b) => b > 1e-4f ? a / b : 1f;
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>The bounds of everything that draws under go, in the space of <paramref name="space"/>.</summary>
        static Bounds LocalBounds(Transform space, GameObject go)
        {
            bool any = false; var b = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var m = space.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var mbb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mbb.center + Vector3.Scale(mbb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }
    }
}
