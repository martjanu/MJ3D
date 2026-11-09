using System.Collections.Generic;
using Ashvale.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IX's Ashvale is "damaged, not burned" (ashvale-chapter9-design.md). Its five walk-in interiors (a copy of
    /// Chapter I's) get Ashvale's own furniture, the same as the town before (<see cref="AshvaleOwnInteriors"/>; the user,
    /// 2026-11-09), and then this damage:
    /// <list type="bullet">
    /// <item>Some loose pieces are knocked over: chairs, stall benches, pots and bottles. Nothing with a collider moves,
    /// so walking and the NavMesh don't change.</item>
    /// <item>A heap of rubble, a tumble of broken planks and a scorch mark lie on each floor
    /// (Blender/tools/av_ruin_debris.py). They are kept clear of the people's spots, the service points, the door line and
    /// anything solid, and have no colliders.</item>
    /// </list>
    /// Deterministic (seeded by the building's name). Runs on the open AshvaleRuins scene, after AshvaleOwnInteriors, and
    /// can run again.
    /// </summary>
    public static class AshvaleRuinsDamage
    {
        const string Dir = "Assets/_Game/Art/Props/Ashvale/Interiors/Own/";
        const string Knocked = " [knocked]", DebrisName = "Ruin Debris";
        static readonly string[] Loose = { "AV_OwnChair", "AV_OwnStallBench", "AV_OwnPot", "AV_OwnPotion" };
        static readonly string[] Debris = { "AV_RuinRubble", "AV_RuinPlanks", "AV_RuinScorch" };

        [MenuItem("Ashvale/Chapter 9/Ruins: Ashvale's furniture, damaged (open AshvaleRuins)")]
        static void Menu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop play mode first."); return; }
            Debug.Log("[Ruins] " + AshvaleOwnInteriors.Run() + " | " + Run());
        }

        public static string Run()
        {
            var root = GameObject.Find("Town/Buildings");
            if (root == null) return "no Town/Buildings in the open scene";
            int knocked = 0, debris = 0;
            foreach (var bi in root.GetComponentsInChildren<BuildingInterior>(true))
            {
                var rng = new System.Random(bi.name.GetHashCode() & 0x7fffffff);
                knocked += KnockOver(bi, rng);
                debris += Litter(bi, rng);
                EditorUtility.SetDirty(bi);
            }
            EditorSceneManager.MarkSceneDirty(root.scene);
            return knocked + " pieces knocked over, " + debris + " wreckage pieces";
        }

        static int KnockOver(BuildingInterior bi, System.Random rng)
        {
            int n = 0;
            // a re-run leaves the knocking done (a fresh AshvaleOwnInteriors run puts everything back up first)
            foreach (var t in bi.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(Knocked)) return 0;
            foreach (var t in bi.GetComponentsInChildren<Transform>(true))
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject);
                if (src == null || System.Array.IndexOf(Loose, src.name) < 0 || t.GetComponentInChildren<Collider>(true) != null) continue;
                if (rng.NextDouble() > 0.55) continue;
                // onto its side, turned a little, its lowest point back on the floor
                var floorY = t.GetComponentsInChildren<Renderer>()[0].bounds.min.y;
                t.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f) * Quaternion.Euler(rng.NextDouble() < 0.5 ? 90f : -90f, 0f, 0f);   // (a shelf's bottle tips over on its shelf)
                var b = Bounds(t.gameObject);
                t.position += Vector3.up * (floorY - b.min.y);
                t.name += Knocked;
                n++;
            }
            return n;
        }

        static int Litter(BuildingInterior bi, System.Random rng)
        {
            var old = bi.transform.Find(DebrisName); if (old != null) Object.DestroyImmediate(old.gameObject);
            var group = new GameObject(DebrisName).transform; group.SetParent(bi.transform, false);
            // what must stay clear: people's spots, service points, the door line, anything solid inside
            var keep = new List<Vector3>();
            foreach (var s in bi.GetComponentsInChildren<Npc.NpcSpot>(true)) keep.Add(bi.transform.InverseTransformPoint(s.transform.position));
            foreach (var s in bi.GetComponentsInChildren<ServicePoint>(true)) keep.Add(bi.transform.InverseTransformPoint(s.transform.position));
            var solid = new List<Bounds>();
            foreach (var c in bi.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || c.name.StartsWith("Wall") || c.name == "Floor" || c.name == "Lintel") continue;
                var b = c.bounds; if (b.size.y < 0.15f) continue;
                solid.Add(b);
            }
            // and every piece of furniture that stands on the floor (an anvil on its stump has no collider)
            var kit = bi.transform.Find("Kit");
            foreach (var r in bi.GetComponentsInChildren<Renderer>(true))
            {
                if (kit != null && r.transform.IsChildOf(kit)) continue;
                if (r.transform.IsChildOf(group) || System.Array.IndexOf(bi.walls, r) >= 0 || System.Array.IndexOf(bi.roof, r) >= 0) continue;
                var b = r.bounds;
                float bottom = bi.transform.InverseTransformPoint(b.min).y;
                if (b.size.y < 0.2f || bottom > 1.2f || b.size.x > bi.interiorSize.x * 0.8f || b.size.z > bi.interiorSize.z * 0.8f) continue;   // flat, hung up, or the room itself
                solid.Add(b);
            }
            float hx = bi.interiorSize.x / 2f - 0.9f, hz = bi.interiorSize.z / 2f - 0.9f;
            int n = 0;
            foreach (var name in Debris)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + name + ".fbx");
                if (src == null) { Debug.LogWarning("[Ruins] no " + name); continue; }
                for (int tries = 0; tries < 60; tries++)
                {
                    var p = new Vector3(((float)rng.NextDouble() * 2f - 1f) * hx, 0.1f, ((float)rng.NextDouble() * 2f - 1f) * hz);
                    if (Mathf.Abs(p.x) < 1.8f && p.z < -bi.interiorSize.z / 2f + 3.2f) continue;          // the way in
                    bool ok = true;
                    foreach (var k in keep) if (new Vector2(k.x - p.x, k.z - p.z).magnitude < 1.9f) { ok = false; break; }
                    var w = bi.transform.TransformPoint(p);
                    if (ok) foreach (var b in solid) { var e = b; e.Expand(new Vector3(1.6f, 0f, 1.6f)); if (e.Contains(new Vector3(w.x, b.center.y, w.z))) { ok = false; break; } }
                    if (!ok) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(src, group);
                    go.transform.localPosition = p; go.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    go.isStatic = true;
                    n++;
                    keep.Add(p);   // the next piece keeps clear of this one too
                    break;
                }
            }
            return n;
        }

        static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
