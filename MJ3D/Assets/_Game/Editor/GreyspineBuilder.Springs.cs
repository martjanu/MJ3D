using System.Collections.Generic;
using Ashvale.Mountain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The Greyspine's springs (the user, 2026-11-16: "the mountains must have springs to fill up with water"; some clean,
    /// some poisoned): three by the way in every region (<see cref="MountainSpring"/>, the kit's GK_Spring and
    /// GK_SpringPoisoned). The crystal's runoff comes down from the mine, so the lower the region the more of its
    /// springs are spoiled; above the mine they all run clean. Built with the scene, and
    /// "Ashvale/Chapter 8/Add the springs (scene)" puts them into the scene as it stands (safe to run again).
    /// </summary>
    public static partial class GreyspineBuilder
    {
        const string SpringsRoot = "Springs";

        /// <summary>Along the way (0 south .. 1 north), which side of it, and whether the crystal has got into it.</summary>
        static (float along, float side, bool poisoned)[] SpringsFor(int region)
        {
            switch (region)
            {
                case GreyspineStory.Foothills: return new[] { (0.22f, -1f, true), (0.5f, 1f, false), (0.78f, -1f, true) };
                case GreyspineStory.HighPass: return new[] { (0.2f, 1f, false), (0.48f, -1f, true), (0.8f, 1f, false) };
                // (the Snowfields' middle is Emberfall's shelf, with its well: the springs are below and above it)
                case GreyspineStory.Plateau: return new[] { (0.06f, -1f, false), (0.26f, 1f, true), (0.86f, -1f, false) };
                default: return new[] { (0.2f, 1f, false), (0.52f, -1f, false), (0.8f, 1f, false) };
            }
        }

        static void Springs(Transform region, Shape sh)
        {
            wallLayer = LayerMask.NameToLayer("Wall"); interactLayer = LayerMask.NameToLayer("Interactable");
            // what already stands in the region (trees, rocks, houses): a spring keeps clear of it
            var taken = new List<Vector2>();
            foreach (var r in region.GetComponentsInChildren<MeshRenderer>(true))
            {
                var size = r.localBounds.size;
                if (Mathf.Max(size.x, size.z) < 0.9f && size.y < 0.9f) continue;   // grass and twigs don't count
                Vector3 l = region.InverseTransformPoint(r.transform.position);
                taken.Add(new Vector2(l.x, l.z));
            }
            var f = new GameObject(SpringsRoot).transform; f.SetParent(region, false);
            var rng = new System.Random(4700 + sh.index);
            float H = RegionHalf;
            foreach (var (along, side, poisoned) in SpringsFor(sh.index))
            {
                float z0 = Mathf.Lerp(-H + 60f, H - 60f, along);
                bool placed = false;
                for (int i = 0; i < 400 && !placed; i++)
                {
                    // at the way's edge, where the slope comes down to it (further off the ground is too steep to stand a
                    // basin on): the outcrop backs into the slope, the basin opens onto the way; within 25 m of its place
                    float z = z0 + (i == 0 ? 0f : (float)(rng.NextDouble() * 2 - 1) * Mathf.Min(25f, 4f + i * 0.2f));
                    float x = sh.WayX(z) + (i < 300 ? side : -side) * (5.6f + (float)rng.NextDouble() * 1.6f);
                    if (sh.shelfR > 0f && new Vector2(x - sh.shelf.x, z - sh.shelf.y).magnitude < sh.shelfR + 4f) continue;
                    if (sh.OnPond(x, z, 6f)) continue;
                    bool atWall = false; foreach (var wz in sh.walls) if (Mathf.Abs(z - wz) < 8f) atWall = true;
                    if (atWall) continue;
                    float dx = sh.HeightAt(x + 1.5f, z) - sh.HeightAt(x - 1.5f, z), dz = sh.HeightAt(x, z + 1.5f) - sh.HeightAt(x, z - 1.5f);
                    if (Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz) / 3f) * Mathf.Rad2Deg > 24f) continue;
                    bool clear = true;
                    foreach (var t in taken) if ((t - new Vector2(x, z)).sqrMagnitude < 3.2f * 3.2f) { clear = false; break; }
                    if (!clear) continue;
                    // it stands at the height of its basin's ground (half a metre toward the way)
                    float bx = x + Mathf.Sign(sh.WayX(z) - x) * 0.45f;
                    Spring(f, sh, new Vector3(x, sh.HeightAt(bx, z), z), poisoned);
                    taken.Add(new Vector2(x, z));
                    placed = true;
                }
                if (!placed) Debug.LogWarning("[Greyspine] no place for a spring in region " + sh.index + " at " + along);
            }
        }

        static void Spring(Transform parent, Shape sh, Vector3 at, bool poisoned)
        {
            var go = new GameObject(poisoned ? "Spring (poisoned)" : "Spring");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at + Vector3.down * 0.06f;
            // its open side (the basin, +Z) toward the way
            go.transform.localRotation = Quaternion.Euler(0f, Face(at, new Vector3(sh.WayX(at.z), at.y, at.z)), 0f);
            go.layer = interactLayer;
            var c = go.AddComponent<SphereCollider>(); c.radius = 1.1f; c.center = new Vector3(0f, 0.4f, 0.45f); c.isTrigger = false;
            go.AddComponent<MountainSpring>().poisoned = poisoned;
            var model = Kit(poisoned ? "GK_SpringPoisoned" : "GK_Spring", go.transform, Vector3.zero, 0f, 1f, false);
            // the outcrop behind the basin is solid, and the walking mesh goes round it
            var block = new GameObject("Block"); block.transform.SetParent(go.transform, false);
            block.transform.localPosition = new Vector3(0f, 0.7f, -0.7f); block.layer = wallLayer;
            block.AddComponent<BoxCollider>().size = new Vector3(2.7f, 1.4f, 1.5f);
            var ob = block.AddComponent<NavMeshObstacle>(); ob.shape = NavMeshObstacleShape.Box; ob.size = new Vector3(2.7f, 1.4f, 1.5f); ob.carving = true;
            // running water is heard (a small sound: a trickle, not a river)
            var sound = new GameObject("Trickle"); sound.transform.SetParent(go.transform, false);
            sound.transform.localPosition = new Vector3(0f, 0.2f, 0.45f);
            var ws = sound.AddComponent<Audio.WaterSound>(); ws.half = new Vector2(0.6f, 0.6f); ws.inner = 1.5f; ws.outer = 15f; ws.loud = 0.32f;
            if (model == null) Debug.LogWarning("[Greyspine] the spring's model is missing: run gk_spring.py -- build export");
        }

        [MenuItem("Ashvale/Chapter 8/Add the springs (scene)")]
        public static void AddSprings()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Greyspine] stop play mode first"); return; }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var shapes = Shapes();
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var region in root.GetComponentsInChildren<GreyspineRegion>(true))
                {
                    var old = region.transform.Find(SpringsRoot);
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    foreach (var sh in shapes) if (sh.index == region.index) { Springs(region.transform, sh); n += region.transform.Find(SpringsRoot).childCount; }
                }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Greyspine] " + n + " springs in " + ScenePath);
        }
    }
}
