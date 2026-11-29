using System.Collections.Generic;
using Ashvale.Canopy;
using Ashvale.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter X's scene, the camp in the canopy (ashvale-chapter10-build-plan.md §2): six giant trees with round decks
    /// a kilometre up, rope bridges between them, the lookout in the crown above, the rope lift down to the middle
    /// branches, and the deep, dark branches below that; the jungle's other trees all round and its floor far down.
    /// Branch gaps carry "Jump" links (the hero leaps by himself), trunks "Ladder" links, the lift a "Lift" link
    /// (<see cref="LinkJumper"/>). Plain shapes stand in for the Blender canopy kit until it is approved; a piece found
    /// in Art/Resources/Canopy (CK_*.fbx) is used instead.
    /// </summary>
    public static partial class CanopyBuilder
    {
        public const string SceneDir = "Assets/_Game/Scenes/Chapter10 Canopy";
        public const string ScenePath = SceneDir + "/Canopy.unity";
        const string MatDir = "Assets/_Game/Art/Resources/Canopy/Materials";

        static int ground, wall;
        static Material bark, plank, rope, leaf, leafDark, thatch, floorMat, glow;
        static readonly List<(Vector3 a, Vector3 b, string kind)> links = new List<(Vector3, Vector3, string)>();

        [MenuItem("Ashvale/Chapter 10/Build Canopy (scene)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[Canopy] stop play mode first"); return; }
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets/_Game/Scenes", "Chapter10 Canopy");
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/Resources/Canopy")) AssetDatabase.CreateFolder("Assets/_Game/Art", "Canopy");
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/_Game/Art/Resources/Canopy", "Materials");
            ground = LayerMask.NameToLayer("Ground"); wall = LayerMask.NameToLayer("Wall");
            Materials();
            BuildData();
            if (HasKit) CanopyKitSetup.Run();
            links.Clear();

            var scene = BuilderUtil.NewEmptyScene();
            Lighting();
            var root = new GameObject("Canopy");
            root.AddComponent<CanopyManager>();
            new GameObject("Weather").AddComponent<CanopyWeather>().transform.SetParent(root.transform, false);
            var walk = new GameObject("Walkable").transform; walk.SetParent(root.transform, false);
            var deco = new GameObject("Jungle").transform; deco.SetParent(root.transform, false);

            foreach (var t in CanopyMap.Camp) CampTree(walk, deco, t);
            leaving.Clear();
            for (int i = 0; i < CanopyMap.Bridges.GetLength(0); i++)
            {
                CanopyMap.Tree a = CanopyMap.Camp[CanopyMap.Bridges[i, 0]], b = CanopyMap.Camp[CanopyMap.Bridges[i, 1]];
                Vector3 d = new Vector3(b.at.x - a.at.x, 0f, b.at.y - a.at.y);
                Leaves(a.id + CanopyMap.DeckY, d); Leaves(b.id + CanopyMap.DeckY, -d);
                Bridge(walk, a, b);
            }
            Crown(walk);
            LowBranches(walk, deco);
            FarJungle(deco);
            Camp(root.transform, walk);
            Ways(walk);
            WireManager(root);
            Spawn(root.transform, CanopyStory.ArriveCamp, CanopyMap.ArrivalSpot, 270f);

            var surface = walk.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = 1 << ground | 1 << wall;
            Physics.SyncTransforms();
            surface.BuildNavMesh();
            string nav = SceneDir + "/NavMesh-Canopy.asset";
            AssetDatabase.DeleteAsset(nav);
            AssetDatabase.CreateAsset(surface.navMeshData, nav);
            Links(walk, surface.agentTypeID);
            ZipLinks(walk, surface.agentTypeID);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(sc => sc.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Canopy] scene built: " + ScenePath + " (" + links.Count + " links)");
        }

        // ---------------------------------------------------------------- look

        static void Materials()
        {
            bark = BuilderUtil.LitMaterial(MatDir + "/CK_Bark.mat", new Color(0.33f, 0.25f, 0.18f), 0.05f);
            plank = BuilderUtil.LitMaterial(MatDir + "/CK_Plank.mat", new Color(0.52f, 0.38f, 0.24f), 0.1f);
            rope = BuilderUtil.LitMaterial(MatDir + "/CK_Rope.mat", new Color(0.62f, 0.52f, 0.34f), 0.05f);
            leaf = BuilderUtil.LitMaterial(MatDir + "/CK_Leaf.mat", new Color(0.24f, 0.5f, 0.2f), 0.15f);
            leafDark = BuilderUtil.LitMaterial(MatDir + "/CK_LeafDark.mat", new Color(0.1f, 0.24f, 0.12f), 0.1f);
            thatch = BuilderUtil.LitMaterial(MatDir + "/CK_Thatch.mat", new Color(0.36f, 0.42f, 0.18f), 0.05f);
            floorMat = BuilderUtil.LitMaterial(MatDir + "/CK_Floor.mat", new Color(0.06f, 0.12f, 0.06f), 0f);
            glow = BuilderUtil.SetEmission(BuilderUtil.LitMaterial(MatDir + "/CK_Glow.mat", new Color(0.4f, 0.9f, 0.7f), 0.4f), new Color(0.3f, 1.2f, 0.9f));
            AssetDatabase.SaveAssets();
        }

        static void Lighting()
        {
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.25f; sun.color = new Color(1f, 0.97f, 0.88f); sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(50f, 140f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.56f, 0.48f);
            RenderSettings.fog = false;   // the user: no fog in this chapter
            var dn = sunGo.AddComponent<DayNightLighting>();
            var dso = new SerializedObject(dn);
            dso.FindProperty("sun").objectReferenceValue = sun;
            dso.FindProperty("sunYaw").floatValue = 140f;
            dso.FindProperty("dayIntensity").floatValue = 1.25f;
            dso.FindProperty("ambientDay").colorValue = new Color(0.5f, 0.56f, 0.48f);
            dso.FindProperty("ambientNight").colorValue = new Color(0.03f, 0.05f, 0.06f);
            dso.FindProperty("skyDay").colorValue = new Color(0.62f, 0.78f, 0.9f);
            dso.FindProperty("skyDusk").colorValue = new Color(0.86f, 0.58f, 0.42f);
            dso.FindProperty("skyNight").colorValue = new Color(0.02f, 0.03f, 0.05f);
            dso.FindProperty("driveFog").boolValue = false;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- shapes

        static GameObject Solid(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material m, int layer, Quaternion? rot = null)
        {
            var g = BuilderUtil.Shape(type, name, parent, pos, size, m, true, rot);
            g.layer = layer;
            if (type == PrimitiveType.Cylinder)
            {
                // a cylinder's own collider is a capsule: on a flat deck that would be a ball as wide as the deck
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.AddComponent<MeshCollider>().sharedMesh = g.GetComponent<MeshFilter>().sharedMesh;
            }
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            return g;
        }

        static GameObject Look(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null)
        {
            var g = BuilderUtil.Shape(type, name, parent, pos, size, m, false, rot);
            var r = g.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            return g;
        }

        /// <summary>A piece of the approved canopy kit (Art/Resources/Canopy/CK_*.fbx); null if not exported.</summary>
        static GameObject Kit(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Resources/Canopy/" + name + ".fbx");
            if (src == null) return null;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = scale;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            // roofs and huts: the camera's occlusion fader fades what has a Wall-layer collider between it and the hero
            if (name.Contains("Thatch") || name.Contains("MessHall"))
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
                {
                    mf.gameObject.layer = wall;
                    if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
            return g;
        }

        /// <summary>The kit piece where a plain shape stood: the shape keeps its collider and stops being drawn.</summary>
        static void Skin(GameObject shape, string kit, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var k = Kit(kit, shape.transform.parent, pos, rot, scale);
            if (k == null) return;
            if (shape.TryGetComponent(out Renderer rd)) rd.enabled = false;
            if (shape.layer != wall) return;
            // the camera's fader fades what its ray hits (the hidden shape's collider): group the kit piece with it so the
            // visible model is what fades (a trunk between the camera and the hero)
            var group = new GameObject(shape.name + " (fades)").transform;
            group.SetParent(shape.transform.parent, false);
            shape.transform.SetParent(group, true); k.transform.SetParent(group, true);
            group.gameObject.AddComponent<OcclusionGroup>();
        }

        /// <summary>A kit piece for decoration, or the plain shape when the kit isn't there.</summary>
        static GameObject LookOr(string kit, Vector3 kitScale, PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material m, Quaternion? rot = null)
        {
            var k = Kit(kit, parent, pos, rot ?? Quaternion.identity, kitScale);
            return k != null ? k : Look(type, name, parent, pos, size, m, rot);
        }

        static bool HasKit => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Resources/Canopy/CK_Deck.fbx") != null;

        /// <summary>A plank walkway from <paramref name="a"/> to <paramref name="b"/> (their tops), solid and walkable.</summary>
        static GameObject Walkway(Transform parent, string name, Vector3 a, Vector3 b, float width, Material m, float thick = 0.35f)
        {
            Vector3 d = b - a;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            return Solid(PrimitiveType.Cube, name, parent, (a + b) / 2f - rot * Vector3.up * (thick / 2f), new Vector3(width, thick, d.magnitude), m, ground, rot);
        }

        /// <summary>Kit planks (CK_Boardwalk, about 1 m a tile) over a plank walk's shape from <paramref name="a"/> to
        /// <paramref name="b"/> (its top): the shape keeps its collider and stops being drawn.</summary>
        static void Boards(GameObject shape, Vector3 a, Vector3 b, float width)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Resources/Canopy/CK_Boardwalk.fbx") == null) return;
            Vector3 d = b - a;
            int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude));
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            for (int i = 0; i < n; i++)
                Kit("CK_Boardwalk", shape.transform.parent, a + d * ((i + 0.5f) / n), rot * Quaternion.Euler(0f, (i % 2) * 180f, 0f), new Vector3(width, 1f, d.magnitude / n));
            if (shape.TryGetComponent(out Renderer rd)) rd.enabled = false;
        }

        /// <summary>A rope from <paramref name="a"/> to <paramref name="b"/>: the kit's 10 m rope stretched, or a thin cylinder.</summary>
        static void Rope(Transform parent, string name, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            var rot = Quaternion.FromToRotation(Vector3.up, d.normalized);
            if (Kit("CK_Rope", parent, a, rot, new Vector3(thick, d.magnitude / 10f, thick)) == null)
                Look(PrimitiveType.Cylinder, name, parent, (a + b) / 2f, new Vector3(0.08f * thick, d.magnitude / 2f, 0.08f * thick), rope, rot);
        }

        static void Trunk(Transform parent, CanopyMap.Tree t, float top)
        {
            var g = Solid(PrimitiveType.Cylinder, t.id + " Trunk", parent, new Vector3(t.at.x, top / 2f, t.at.y), new Vector3(t.trunk * 2f, top / 2f, t.trunk * 2f), bark, wall);
            Skin(g, "CK_Trunk", new Vector3(t.at.x, 0f, t.at.y), Quaternion.Euler(0f, t.at.x * 7f, 0f), new Vector3(t.trunk, top / 10f, t.trunk));
        }

        /// <summary>A round deck round a trunk, at height <paramref name="y"/>, a rail of posts and rope at its edge.</summary>
        static void Ring(Transform parent, CanopyMap.Tree t, float y, float radius, string name, bool rail = true)
        {
            var deck = Solid(PrimitiveType.Cylinder, name, parent, new Vector3(t.at.x, y - 0.15f, t.at.y), new Vector3(radius * 2f, 0.15f, radius * 2f), plank, ground);
            Skin(deck, "CK_Deck", new Vector3(t.at.x, y - 0.05f, t.at.y), Quaternion.identity, Vector3.one * (radius / 10f));
            if (!rail) return;
            if (HasKit)
            {
                int n = Mathf.Max(8, Mathf.RoundToInt(2f * Mathf.PI * (radius - 0.3f) / 3f));
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f) * 360f / n;
                    Vector3 at = t.Point(a, radius - 0.3f, y);
                    Kit("CK_Rail", parent, at, Quaternion.LookRotation(at - new Vector3(t.at.x, y, t.at.y)), Vector3.one);
                }
                return;
            }
            int posts = Mathf.Max(10, Mathf.RoundToInt(radius * 2.2f));
            for (int i = 0; i < posts; i++)
            {
                float a = i * 360f / posts;
                Look(PrimitiveType.Cylinder, "Post", parent, t.Point(a, radius - 0.2f, y + 0.55f), new Vector3(0.14f, 0.55f, 0.14f), plank);
            }
        }

        static void CampTree(Transform walk, Transform deco, CanopyMap.Tree t)
        {
            Trunk(walk, t, CanopyMap.DeckY + 40f);
            Ring(walk, t, CanopyMap.DeckY, t.deck, t.name + " Deck");
            // the crown above the camp: big leaf clusters, never in the way
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + t.at.x;
                LookOr("CK_Crown", Vector3.one, PrimitiveType.Sphere, "Crown", deco, t.Point(a, t.deck * 0.7f, CanopyMap.DeckY + 32f + (i % 3) * 3f), new Vector3(16f, 7f, 16f), leaf, Quaternion.Euler(0f, a, 0f));
            }
            // the trunk's own leaves below the deck (the dark green under the camp)
            for (int i = 0; i < 4; i++)
                LookOr("CK_CrownDark", Vector3.one, PrimitiveType.Sphere, "Under Leaves", deco, t.Point(i * 90f + 45f, t.deck + 4f, CanopyMap.DeckY - 20f - i * 7f), new Vector3(14f, 6f, 14f), leafDark, Quaternion.Euler(0f, i * 90f, 0f));
        }

        /// <summary>A rope bridge from deck edge to deck edge: planks, two rope rails on posts, a little sag.</summary>
        static void Bridge(Transform walk, CanopyMap.Tree a, CanopyMap.Tree b)
        {
            Vector3 dir = (b.Deck - a.Deck); dir.y = 0f; dir.Normalize();
            Vector3 s = a.Deck + dir * (a.deck - 0.6f), e = b.Deck - dir * (b.deck - 0.6f);
            var root = new GameObject("Bridge " + a.id + "-" + b.id).transform; root.SetParent(walk, false);
            root.position = (s + e) / 2f;
            root.gameObject.AddComponent<BridgeSway>();
            int n = Mathf.Max(4, Mathf.RoundToInt(Vector3.Distance(s, e) / 4f));
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            for (int i = 0; i < n; i++)
            {
                float k0 = i / (float)n, k1 = (i + 1f) / n;
                Vector3 p0 = Vector3.Lerp(s, e, k0) + Vector3.down * Sag(k0), p1 = Vector3.Lerp(s, e, k1) + Vector3.down * Sag(k1);
                var planks = Walkway(root, "Planks", p0, p1, 2.2f, plank, 0.18f);
                Vector3 seg = p1 - p0;
                Skin(planks, "CK_Bridge", (p0 + p1) / 2f, Quaternion.LookRotation(seg.normalized), new Vector3(1f, 1f, seg.magnitude / 4f));
                if (HasKit) continue;
                for (int r = -1; r <= 1; r += 2)
                {
                    Vector3 q0 = p0 + side * r * 1.15f + Vector3.up * 1f, q1 = p1 + side * r * 1.15f + Vector3.up * 1f;
                    Look(PrimitiveType.Cylinder, "Rope", root, (q0 + q1) / 2f, new Vector3(0.06f, Vector3.Distance(q0, q1) / 2f, 0.06f), rope, Quaternion.FromToRotation(Vector3.up, (q1 - q0).normalized));
                    Look(PrimitiveType.Cylinder, "Post", root, p0 + side * r * 1.15f + Vector3.up * 0.5f, new Vector3(0.1f, 0.5f, 0.1f), plank);
                }
            }
        }

        static float Sag(float k) => 0.9f * 4f * k * (1f - k);

        /// <summary>The lookout up in the Sleeping Tree's crown, a ladder up the trunk, the signal fire's brazier.</summary>
        static void Crown(Transform walk)
        {
            var t = CanopyMap.Huts;
            Ring(walk, t, CanopyMap.CrownY, 5f, "The Lookout");
            var brazier = Solid(PrimitiveType.Cylinder, "Signal Fire Brazier", walk, t.Point(200f, 3f, CanopyMap.CrownY + 0.45f), new Vector3(1f, 0.45f, 1f), bark, wall);
            Skin(brazier, "CK_Brazier", t.Point(200f, 3f, CanopyMap.CrownY), Quaternion.identity, Vector3.one);
            Kit("CK_Lookout", walk, new Vector3(t.at.x, CanopyMap.CrownY, t.at.y), Quaternion.identity, Vector3.one);
            Vector3 foot = t.Point(180f, t.trunk + 1.1f), top = t.Point(180f, t.trunk + 1.1f, CanopyMap.CrownY);
            links.Add((foot, top, "Ladder"));
            if (Kit("CK_Ladder", walk, t.Point(180f, t.trunk + 0.3f), Quaternion.LookRotation(foot - t.Deck), new Vector3(1f, (CanopyMap.CrownY - CanopyMap.DeckY) / 5f, 1f)) == null)
                Look(PrimitiveType.Cube, "Ladder", walk, (foot + top) / 2f + (t.Point(180f, t.trunk + 0.35f) - t.Point(180f, t.trunk + 1.1f)), new Vector3(0.7f, CanopyMap.CrownY - CanopyMap.DeckY, 0.12f), plank, Quaternion.LookRotation(t.Deck - foot));
        }

        // ---------------------------------------------------------------- the low branches

        static readonly Dictionary<string, float> ringR = new Dictionary<string, float>();
        /// <summary>Which ways (degrees, as <see cref="CanopyMap.Tree.Point"/> counts them) branches and bridges leave each
        /// ring or deck, keyed by tree id + height: the spiral stairs keep their ends clear of them.</summary>
        static readonly Dictionary<string, List<float>> leaving = new Dictionary<string, List<float>>();

        static void Leaves(string ring, Vector3 dir)
        {
            if (!leaving.TryGetValue(ring, out var list)) leaving[ring] = list = new List<float>();
            list.Add(Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
        }

        static IEnumerable<float> LeavingAt(CanopyMap.Tree t, float y) => leaving.TryGetValue(t.id + y, out var l) ? l : new List<float>();

        static void LowRing(Transform walk, CanopyMap.Tree t, float y, float radius)
        {
            ringR[t.id + y] = radius;
            if (t.deck <= 0f) Trunk(walk, t, CanopyMap.DeckY + 30f);
            Ring(walk, t, y, radius, t.name + " (" + (y >= CanopyMap.MidY - 2f ? "middle" : "deep") + ")", false);
        }

        /// <summary>A branch from one tree's ring at <paramref name="ya"/> toward another's at <paramref name="yb"/>, broken
        /// by a gap in the middle that the hero leaps.</summary>
        static void Branch(Transform walk, CanopyMap.Tree a, float ya, CanopyMap.Tree b, float yb, float gap = 3.2f)
        {
            Vector3 dir = new Vector3(b.at.x - a.at.x, 0f, b.at.y - a.at.y).normalized;
            Leaves(a.id + ya, dir); Leaves(b.id + yb, -dir);
            Vector3 s = new Vector3(a.at.x, ya, a.at.y) + dir * (ringR[a.id + ya] - 0.8f);
            Vector3 e = new Vector3(b.at.x, yb, b.at.y) - dir * (ringR[b.id + yb] - 0.8f);
            Vector3 mid = (s + e) / 2f;
            Vector3 g0 = mid - dir * gap / 2f, g1 = mid + dir * gap / 2f;
            g0.y = Mathf.Lerp(s.y, e.y, 0.45f) + 0.5f; g1.y = Mathf.Lerp(s.y, e.y, 0.55f) - 0.3f;
            var w0 = Walkway(walk, "Branch", s, g0, 2.6f, bark, 0.8f);
            var w1 = Walkway(walk, "Branch", g1, e, 2.6f, bark, 0.8f);
            Skin(w0, "CK_Branch", s, Quaternion.LookRotation(s - g0), new Vector3(1f, 1f, Vector3.Distance(s, g0) / 10f));
            Skin(w1, "CK_Branch", g1, Quaternion.LookRotation(g1 - e), new Vector3(1f, 1f, Vector3.Distance(g1, e) / 10f));
            links.Add((g0 - dir * 0.6f, g1 + dir * 0.6f, "Jump"));
        }

        static void LowBranches(Transform walk, Transform deco)
        {
            float mid = CanopyMap.MidY, deep = CanopyMap.DeepY;
            // the middle band: the camp trunks' own rings and four other trees, branches between them
            LowRing(walk, CanopyMap.Kitchen, mid, 6.5f);
            LowRing(walk, CanopyMap.Command, mid - 3f, 6.5f);
            LowRing(walk, CanopyMap.Armoury, mid - 1f, 6f);
            LowRing(walk, CanopyMap.Mess, mid + 1f, 6f);
            LowRing(walk, CanopyMap.ApeTree, mid + 4f, 8f);
            LowRing(walk, CanopyMap.BoarTree, mid - 2f, 8.5f);
            LowRing(walk, CanopyMap.BatTree, mid - 6f, 7f);
            LowRing(walk, CanopyMap.Hollow, mid - 4f, 7.5f);
            Branch(walk, CanopyMap.Kitchen, mid, CanopyMap.ApeTree, mid + 4f);
            Branch(walk, CanopyMap.Kitchen, mid, CanopyMap.Command, mid - 3f);
            Branch(walk, CanopyMap.Command, mid - 3f, CanopyMap.Armoury, mid - 1f);
            Branch(walk, CanopyMap.Armoury, mid - 1f, CanopyMap.BoarTree, mid - 2f);
            Branch(walk, CanopyMap.Command, mid - 3f, CanopyMap.Hollow, mid - 4f);
            Branch(walk, CanopyMap.Kitchen, mid, CanopyMap.Mess, mid + 1f);
            Branch(walk, CanopyMap.Mess, mid + 1f, CanopyMap.BatTree, mid - 6f);
            // the rope lift from the kitchen deck to the middle band
            links.Add((CanopyMap.LiftTop, CanopyMap.LiftFoot, "Lift"));
            Kit("CK_LiftBasket", walk, CanopyMap.LiftTop, Quaternion.identity, Vector3.one);
            Vector3 liftMid = (CanopyMap.LiftTop + CanopyMap.LiftFoot) / 2f + Vector3.up * 1.5f, liftHalf = Vector3.up * ((CanopyMap.DeckY - mid) / 2f + 1.5f);
            Rope(walk, "Lift Rope", liftMid - liftHalf, liftMid + liftHalf, 1f);
            // the dark storeroom by the lift's foot: a closed hut with one doorway
            Storeroom(walk);
            // the deep band, down a vine ladder in the Dark Hollow: two fungus rings
            var fungusA = CanopyMap.GlowRoots;
            var fungusB = CanopyMap.WebbedFork;
            LowRing(walk, CanopyMap.Hollow, deep, 7.5f);
            LowRing(walk, fungusA, deep - 2f, 6.5f);
            LowRing(walk, fungusB, deep + 1f, 6.5f);
            Branch(walk, CanopyMap.Hollow, deep, fungusA, deep - 2f);
            Branch(walk, CanopyMap.Hollow, deep, fungusB, deep + 1f);
            var h = CanopyMap.Hollow;
            Vector3 vTop = h.Point(30f, h.trunk + 1.1f, mid - 4f), vFoot = h.Point(30f, h.trunk + 1.1f, deep);
            links.Add((vTop, vFoot, "Ladder"));
            LookOr("CK_Vines", new Vector3(1f, (vTop.y - vFoot.y) / 8f, 1f), PrimitiveType.Cylinder, "Vines", walk, HasKit ? vFoot : (vTop + vFoot) / 2f, new Vector3(0.35f, (vTop.y - vFoot.y) / 2f, 0.35f), leafDark);
            foreach (var f in new[] { fungusA, fungusB })
                for (int i = 0; i < 5; i++)
                    LookOr("CK_GlowFungus", Vector3.one * 1.6f, PrimitiveType.Sphere, "Glow-fungus", deco, f.Point(i * 72f, f.trunk + 0.3f, deep + 0.4f + (i % 2) * 1.4f), new Vector3(0.7f, 0.35f, 0.7f), glow);
            // the dense leaves of the low canopy, between the bands (decoration only)
            var rnd = new System.Random(1010);
            for (int i = 0; i < 70; i++)
            {
                var at = new Vector3((float)(rnd.NextDouble() * 180 - 90), (float)(rnd.NextDouble() * 70 + 885), (float)(rnd.NextDouble() * 180 - 110));
                if (NearWalk(at, 9f)) continue;
                LookOr("CK_CrownDark", Vector3.one * 0.9f, PrimitiveType.Sphere, "Low Leaves", deco, at, new Vector3(12f, 5f, 12f), leafDark, Quaternion.Euler(0f, i * 37f, 0f));
            }
        }

        /// <summary>Too close to a walked ring for a leaf cluster (it would sit on the path).</summary>
        static bool NearWalk(Vector3 p, float clear)
        {
            foreach (var t in new[] { CanopyMap.Kitchen, CanopyMap.Command, CanopyMap.Armoury, CanopyMap.Mess, CanopyMap.ApeTree, CanopyMap.BoarTree, CanopyMap.BatTree, CanopyMap.Hollow })
                if (new Vector2(p.x - t.at.x, p.z - t.at.y).magnitude < clear + 10f) return true;
            return false;
        }

        static void Storeroom(Transform walk)
        {
            var t = CanopyMap.Kitchen;
            Vector3 c = CanopyMap.Storeroom;
            var room = new GameObject("Storeroom").transform; room.SetParent(walk, false); room.position = c;
            Vector3 outDir = (c - new Vector3(t.at.x, c.y, t.at.y)).normalized;
            var rot = Quaternion.LookRotation(outDir);
            // three walls and half of the fourth (the doorway faces the trunk side path), a roof
            void W(Vector3 lp, Vector3 size) => Solid(PrimitiveType.Cube, "Storeroom Wall", room, c + rot * lp, size, plank, wall, rot);
            W(new Vector3(0f, 1.3f, 2.2f), new Vector3(4.4f, 2.6f, 0.2f));
            W(new Vector3(-2.2f, 1.3f, 0f), new Vector3(0.2f, 2.6f, 4.4f));
            W(new Vector3(2.2f, 1.3f, 0f), new Vector3(0.2f, 2.6f, 4.4f));
            W(new Vector3(-1.7f, 1.3f, -2.2f), new Vector3(1.0f, 2.6f, 0.2f));
            W(new Vector3(1.7f, 1.3f, -2.2f), new Vector3(1.0f, 2.6f, 0.2f));
            var roof = Solid(PrimitiveType.Cube, "Storeroom Roof", room, c + Vector3.up * 2.7f, new Vector3(4.8f, 0.2f, 4.8f), thatch, wall, rot);
            if (Kit("CK_HutSquare", room, c, rot * Quaternion.Euler(0f, 180f, 0f), new Vector3(1.22f, 1.18f, 1.57f)) != null)
                foreach (var rd in room.GetComponentsInChildren<Renderer>()) if (rd.name.StartsWith("Storeroom")) rd.enabled = false;
            var floor = Solid(PrimitiveType.Cube, "Storeroom Floor", room, c - Vector3.up * 0.1f, new Vector3(4.4f, 0.2f, 4.4f), plank, ground, rot);
            Boards(floor, c - rot * Vector3.forward * 2.2f, c + rot * Vector3.forward * 2.2f, 4.4f);
            // its doorway joins the lift's ring by a short plank walk
            Vector3 door = c + rot * new Vector3(0f, 0f, -2.6f);
            Vector3 ring = new Vector3(t.at.x, c.y, t.at.y) + outDir * 5.6f;
            var sw = Walkway(walk, "Storeroom Walk", ring - outDir * 0.6f, door + outDir * 1.2f, 2.2f, plank, 0.25f);
            Boards(sw, ring - outDir * 0.6f, door + outDir * 1.2f, 2.2f);
            var trig = new GameObject("Storeroom Dark").AddComponent<BoxCollider>();
            trig.transform.SetParent(room, false); trig.transform.SetPositionAndRotation(c + Vector3.up * 1.2f, rot);
            trig.size = new Vector3(4f, 2.4f, 4f); trig.isTrigger = true;
            trig.gameObject.layer = LayerMask.NameToLayer("Trigger");
            trig.gameObject.AddComponent<DarkRoom>();
        }

        // ---------------------------------------------------------------- the rest of the jungle

        static void FarJungle(Transform deco)
        {
            // the forest floor a kilometre down: 5 x 5 tiles of the kit's 200 m floor at 4x (4 km, as wide as the plane it
            // replaced), each turned a quarter more than the last so they don't read as a repeat (their edges are flat, so they meet)
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Resources/Canopy/CK_JungleFloor.fbx") != null)
            {
                var floor = new GameObject("Jungle Floor").transform; floor.SetParent(deco, false);
                for (int x = -2; x <= 2; x++)
                    for (int z = -2; z <= 2; z++)
                        Kit("CK_JungleFloor", floor, new Vector3(x * 800f, 0f, z * 800f), Quaternion.Euler(0f, ((x + 2) * 5 + z + 2) * 90f, 0f), Vector3.one * 4f);
            }
            else Look(PrimitiveType.Plane, "Jungle Floor", deco, Vector3.zero, new Vector3(400f, 1f, 400f), floorMat);
            var rnd = new System.Random(1000);
            for (int i = 0; i < 70; i++)
            {
                float a = (float)(rnd.NextDouble() * Mathf.PI * 2), r = 110f + (float)(rnd.NextDouble() * 420f);
                var at = new Vector3(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                float top = 960f + (float)(rnd.NextDouble() * 80f), w = 5f + (float)(rnd.NextDouble() * 4f);
                LookOr("CK_Trunk", new Vector3(w / 2f, top / 10f, w / 2f), PrimitiveType.Cylinder, "Far Trunk", deco, HasKit ? at : at + Vector3.up * top / 2f, new Vector3(w, top / 2f, w), bark);
                for (int k = 0; k < 3; k++)
                    LookOr(k == 1 ? "CK_Crown" : "CK_CrownDark", Vector3.one * 1.8f, PrimitiveType.Sphere, "Far Crown", deco, at + new Vector3((k - 1) * 9f, top - 4f + k * 3f, (k % 2) * 7f), new Vector3(30f, 12f, 30f), k == 1 ? leaf : leafDark);
            }
        }

        // ---------------------------------------------------------------- checks

        /// <summary>From the arrival spot, can every place of the chapter be walked to (links and all)? One line per place,
        /// and every link end that misses the NavMesh.</summary>
        public static string CheckReach()
        {
            var sb = new System.Text.StringBuilder();
            if (!UnityEngine.AI.NavMesh.SamplePosition(CanopyMap.ArrivalSpot, out var h0, 1.5f, -1)) return "the arrival spot is off the NavMesh";
            var targets = new Dictionary<string, Vector3>();
            foreach (var t in CanopyMap.Camp) targets[t.id] = t.Point(45f, t.deck - 2f);
            targets["lookout"] = CanopyMap.Lookout;
            targets["liftFoot"] = CanopyMap.LiftFoot;
            targets["storeroom"] = CanopyMap.Storeroom;
            targets["apes"] = CanopyMap.ApeTree.Point(90f, 6f, CanopyMap.MidY + 4f);
            targets["boars"] = CanopyMap.BoarTree.Point(90f, 6f, CanopyMap.MidY - 2f);
            targets["bats"] = CanopyMap.BatTree.Point(90f, 5.5f, CanopyMap.MidY - 6f);
            targets["hollowMid"] = CanopyMap.Hollow.Point(200f, 6f, CanopyMap.MidY - 4f);
            targets["hollowDeep"] = CanopyMap.Hollow.Point(200f, 6f, CanopyMap.DeepY);
            foreach (var kv in targets)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(kv.Value, out var h, 2f, -1)) { sb.Append(kv.Key + ": OFF; "); continue; }
                var p = new UnityEngine.AI.NavMeshPath();
                UnityEngine.AI.NavMesh.CalculatePath(h0.position, h.position, -1, p);
                sb.Append(kv.Key + ": " + (p.status == UnityEngine.AI.NavMeshPathStatus.PathComplete ? "ok" : p.status.ToString()) + "; ");
            }
            // every tread of the spiral stairs must be on the NavMesh and joined to the next
            foreach (var t in new[] { CanopyMap.Command, CanopyMap.Mess })
            {
                var stairs = GameObject.Find(t.name + " Stairs");
                if (stairs == null) continue;
                int off = 0, broken = 0; bool have = false; var prev = new UnityEngine.AI.NavMeshHit();
                foreach (var bc in stairs.GetComponentsInChildren<BoxCollider>())
                {
                    Vector3 top = bc.transform.TransformPoint(bc.center + Vector3.up * bc.size.y * 0.5f);
                    if (!UnityEngine.AI.NavMesh.SamplePosition(top, out var h, 0.4f, -1)) { off++; have = false; continue; }
                    if (have)
                    {
                        var p = new UnityEngine.AI.NavMeshPath();
                        UnityEngine.AI.NavMesh.CalculatePath(prev.position, h.position, -1, p);
                        if (p.status != UnityEngine.AI.NavMeshPathStatus.PathComplete) broken++;
                    }
                    prev = h; have = true;
                }
                sb.Append(t.name + " stairs: " + (off + broken == 0 ? "ok" : off + " treads off the NavMesh, " + broken + " not joined") + "; ");
            }
            foreach (var l in Object.FindObjectsByType<NavMeshLink>(FindObjectsSortMode.None))
            {
                Vector3 a = l.transform.TransformPoint(l.startPoint), b = l.transform.TransformPoint(l.endPoint);
                if (!UnityEngine.AI.NavMesh.SamplePosition(a, out _, 0.6f, -1)) sb.Append(" | " + l.name + " start off " + a);
                if (!UnityEngine.AI.NavMesh.SamplePosition(b, out _, 0.6f, -1)) sb.Append(" | " + l.name + " end off " + b);
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- links and spawns

        static void Links(Transform walk, int agent)
        {
            var parent = new GameObject("Links").transform; parent.SetParent(walk, false);
            foreach (var (a, b, kind) in links)
            {
                var g = new GameObject(kind); g.transform.SetParent(parent, false);
                g.transform.SetPositionAndRotation((a + b) / 2f, Quaternion.identity);
                var l = g.AddComponent<NavMeshLink>();
                l.agentTypeID = agent; l.startPoint = a - g.transform.position; l.endPoint = b - g.transform.position;
                l.width = kind == "Jump" ? 1.6f : 0.8f; l.bidirectional = true; l.area = 0;
            }
        }

        static void Spawn(Transform parent, string id, Vector3 at, float yaw)
        {
            var sp = new GameObject("Spawn " + id).AddComponent<SpawnPoint>();
            sp.transform.SetParent(parent, false);
            sp.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            sp.id = id;
        }
    }
}
