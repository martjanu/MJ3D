using System.Collections.Generic;
using Ashvale.Homestead;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter 0's Blender props (Blender/Homestead_Props.blend → Art/Props/Homestead/*.fbx) over the builder's stand-in
    /// boxes. A box keeps its collider and its click target (walls for the NavMesh, things to use, the dummy to hit) but
    /// stops drawing; the model is placed where the box stood. Run after "Build Chapter 0", or on the saved scene from
    /// the menu. Safe to run twice; a missing model leaves its box as it was.
    /// </summary>
    public static class HomesteadDressing
    {
        const string Folder = "Assets/_Game/Art/Props/Homestead", MatFolder = Folder + "/Materials";

        /// <summary>The palette authored in Blender, as Unity (sRGB) colours: FBX colours alone import too light.</summary>
        static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color>
        {
            { "Prop_Wood", new Color(0.38f, 0.26f, 0.14f) }, { "Prop_DarkWood", new Color(0.22f, 0.14f, 0.08f) }, { "Prop_Plank", new Color(0.50f, 0.36f, 0.20f) },
            { "Prop_Stone", new Color(0.40f, 0.39f, 0.37f) }, { "Prop_Iron", new Color(0.12f, 0.12f, 0.13f) }, { "Prop_Straw", new Color(0.75f, 0.62f, 0.32f) },
            { "Prop_Sack", new Color(0.60f, 0.50f, 0.35f) }, { "Prop_Cloth", new Color(0.55f, 0.13f, 0.09f) }, { "Prop_Linen", new Color(0.85f, 0.80f, 0.68f) },
            { "Prop_Water", new Color(0.20f, 0.35f, 0.45f) }, { "Prop_Rope", new Color(0.55f, 0.45f, 0.30f) }, { "Prop_Dirt", new Color(0.30f, 0.20f, 0.12f) },
            { "Prop_Shingle", new Color(0.30f, 0.12f, 0.07f) }, { "Prop_Fire", new Color(1f, 0.45f, 0.1f) },
            // Grandmother's chest (HS_GranChest, 2026-11-25): faded green-blue paint, folk flowers, iron and brass
            { "HS_ChestFoot", new Color(0.30f, 0.20f, 0.12f) }, { "HS_ChestPaint", new Color(0.32f, 0.45f, 0.44f) }, { "HS_ChestSeam", new Color(0.20f, 0.28f, 0.28f) },
            { "HS_ChestPetal", new Color(0.72f, 0.28f, 0.22f) }, { "HS_ChestLeaf", new Color(0.40f, 0.50f, 0.25f) }, { "HS_ChestBrass", new Color(0.75f, 0.58f, 0.28f) },
            { "HS_ChestIron", new Color(0.14f, 0.14f, 0.15f) },
        };

        [MenuItem("Ashvale/Chapter 0/Dress the homestead with the Blender props")]
        static void DressOpenScene()
        {
            var root = GameObject.Find("Homestead");
            if (root == null) { Debug.LogError("[Homestead] Open the Homestead scene first."); return; }
            Apply(root.transform);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
        }

        /// <summary>Unity materials for the palette, mapped into every prop FBX in the folder.</summary>
        public static void SetupMaterials()
        {
            if (!AssetDatabase.IsValidFolder(MatFolder)) AssetDatabase.CreateFolder(Folder, "Materials");
            var mats = new Dictionary<string, Material>();
            foreach (var kv in Palette)
            {
                string p = MatFolder + "/" + kv.Key + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
                m.SetColor("_BaseColor", kv.Value);
                m.SetFloat("_Smoothness", kv.Key == "Prop_Water" ? 0.85f : kv.Key == "Prop_Iron" || kv.Key == "HS_ChestIron" ? 0.35f : kv.Key == "HS_ChestBrass" ? 0.45f : 0.12f);
                if (kv.Key == "Prop_Fire") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", kv.Value * 2.5f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
                EditorUtility.SetDirty(m); mats[kv.Key] = m;
            }
            AssetDatabase.SaveAssets();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder }))
            {
                var imp = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var kv in mats) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                imp.SaveAndReimport();
            }
        }

        /// <summary>Every prop: the boxes it replaces (under <paramref name="area"/>), where it stands, which way it faces.</summary>
        public static int Apply(Transform root)
        {
            SetupMaterials();
            int n = 0;
            var house = root.Find("House");
            if (house != null)
            {
                n += Dress(house.Find("Bed"), new[] { "Frame", "Mattress", "Pillow" }, "Bed", HomesteadMap.Bed, 0f);
                n += Dress(house, new[] { "Pantry" }, "Pantry", HomesteadMap.Pantry, 180f);      // its doors to the room
                n += Dress(house, new[] { "Stove" }, "Stove", HomesteadMap.Stove, -90f);        // the firebox to the room
                n += Dress(house, new[] { "Table", "Table Leg" }, "Table", HomesteadMap.Table, 0f);
            }
            var yard = root.Find("Yard");
            if (yard != null)
            {
                n += Dress(yard, new[] { "Well", "Well Post", "Well Use" }, "Well", HomesteadMap.Well, 0f);
                n += Dress(yard.Find("Training Dummy"), new[] { "Post", "Body", "Arms", "Head" }, "Dummy", HomesteadMap.Dummy, -90f);
            }
            n += Dress(root, new[] { "Hatch" }, "Hatch", HomesteadMap.Hatch, 0f);
            var meadow = root.Find("Meadow");
            if (meadow != null) n += Dress(meadow, new[] { "Trough", "Trough Water" }, "Trough", HomesteadMap.Trough, 0f);
            var pond = root.Find("Pond");
            if (pond != null)
            {
                Vector3 a = HomesteadMap.PierRoot, b = HomesteadMap.PierEnd, d = b - a;
                n += Dress(pond, new[] { "Pier Deck", "Pile" }, "Pier", (a + b) / 2f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
            }
            var stable = root.Find("Stable");
            if (stable != null)
            {
                var roofBox = stable.Find("Roof");   // carries the stable's OcclusionGroup: the model's roof goes under it and fades with it
                n += Dress(stable, new[] { "Floor", "Back", "Side L", "Side R", "Roof", "Stall", "Hay" }, "Stable", HomesteadMap.Stable, HomesteadMap.StableYaw, roofBox);
                WalkInStable(stable);
            }
            n += AddChores(root);
            return n;
        }

        /// <summary>The stable as a walk-in building (2026-11-26, the Chapter IX session; the user: "the little house by the
        /// paddock: I should be able to go inside"): the model's back wall (toward the house) has a doorway, so the back
        /// box's collider is cut in two with a lintel over the gap; inside, the walls toward the camera and the roof lift
        /// away (<see cref="BuildingInterior"/> on the model). The NavMesh is baked again afterwards by the caller.</summary>
        public static void WalkInStable(Transform stable)
        {
            var model = stable.Find("Stable (model)");
            if (model == null) return;
            const float Gap = 1.6f, DoorH = 2.45f;
            var back = stable.Find("Back");
            if (back != null && stable.Find("Back L") == null)
            {
                Vector3 right = back.rotation * Vector3.right;
                float w = back.localScale.x, h = back.localScale.y, seg = (w - Gap) / 2f;
                foreach (var (name, offset, size, y) in new[] { ("Back L", -(Gap + seg) / 2f, seg, h / 2f), ("Back R", (Gap + seg) / 2f, seg, h / 2f) })
                {
                    var part = Object.Instantiate(back.gameObject, stable).transform;
                    part.name = name; part.rotation = back.rotation;
                    part.position = new Vector3(back.position.x, y, back.position.z) + right * offset;
                    part.localScale = new Vector3(size, h, back.localScale.z);
                }
                var lintel = Object.Instantiate(back.gameObject, stable).transform;
                lintel.name = "Lintel"; lintel.rotation = back.rotation;
                lintel.position = new Vector3(back.position.x, DoorH + (h - DoorH) / 2f, back.position.z);
                lintel.localScale = new Vector3(Gap + 0.1f, h - DoorH, back.localScale.z);
                Object.DestroyImmediate(back.gameObject);
            }
            var bi = model.GetComponent<Ashvale.World.BuildingInterior>();
            if (bi == null) bi = model.gameObject.AddComponent<Ashvale.World.BuildingInterior>();
            bi.interiorSize = new Vector3(HomesteadMap.StableW - 0.4f, HomesteadMap.StableH, HomesteadMap.StableD - 0.4f);
            Renderer R(Transform t) => t != null ? t.GetComponent<Renderer>() : null;
            var walls = new List<Renderer>(); var normals = new List<Vector3>();
            foreach (var (n, normal) in new[] { ("Wall_Back", Vector3.forward), ("Wall_L", Vector3.right), ("Wall_R", Vector3.left) })
            { var r = R(model.Find(n)); if (r != null) { walls.Add(r); normals.Add(normal); } }
            bi.walls = walls.ToArray(); bi.wallNormals = normals.ToArray();
            var roof = stable.Find("Roof/Roof");   // the model's roof, under the box that carries the occlusion group
            bi.roof = roof != null && R(roof) != null ? new[] { R(roof) } : new Renderer[0];
            EditorUtility.SetDirty(bi);
        }

        /// <summary>The optional chores: a broken section of the yard fence to mend, the woodpile to split. Each is a
        /// HomesteadThing on the Interactable layer; the fence holds both looks ("Fence Broken" shown, "Fence Mended" hidden),
        /// the manager swaps them.</summary>
        static int AddChores(Transform root)
        {
            int n = 0, interact = LayerMask.NameToLayer("Interactable");
            var yard = root.Find("Yard");
            if (yard != null && yard.Find("Chore Fence") == null)
            {
                // the west fence, level with the house: a section the hero passes on the way to the garden
                Transform pick = null; float best = float.MaxValue; var near = new Vector3(-11f, 0f, -3f);
                foreach (Transform c in yard)
                    if (c.name.StartsWith("fence_simple")) { float d = (c.position - near).sqrMagnitude; if (d < best) { best = d; pick = c; } }
                if (pick != null)
                {
                    var chore = new GameObject("Chore Fence"); chore.layer = interact;
                    chore.transform.SetParent(yard, false); chore.transform.position = pick.position; chore.transform.rotation = pick.rotation;
                    var broken = Object.Instantiate(pick.gameObject, chore.transform); broken.name = "Fence Broken";
                    broken.transform.position = pick.position + Vector3.down * 0.12f; broken.transform.rotation = pick.rotation * Quaternion.Euler(0f, 0f, 24f);
                    pick.SetParent(chore.transform, true); pick.name = "Fence Mended"; pick.gameObject.SetActive(false);
                    var col = chore.AddComponent<BoxCollider>(); col.size = new Vector3(2.2f, 1.2f, 0.6f); col.center = new Vector3(0f, 0.6f, 0f);
                    var t = chore.AddComponent<HomesteadThing>(); t.id = "fence"; t.label = "A broken fence section"; t.range = 2.4f;
                    n++;
                }
            }
            if (yard != null && yard.Find("Chore Woodpile") == null)
            {
                var chore = new GameObject("Chore Woodpile"); chore.layer = interact;
                chore.transform.SetParent(yard, false); chore.transform.position = HomesteadMap.Woodpile;
                var col = chore.AddComponent<BoxCollider>(); col.size = new Vector3(2.8f, 1.4f, 1.6f); col.center = new Vector3(0f, 0.7f, 0f);
                var t = chore.AddComponent<HomesteadThing>(); t.id = "woodpile"; t.label = "The woodpile"; t.range = 2.6f;
                n++;
            }
            return n;
        }

        /// <summary>Hide the named boxes' renderers under <paramref name="area"/> (direct children) and place the model.
        /// Returns 1 if a model was placed.</summary>
        static int Dress(Transform area, string[] boxes, string model, Vector3 at, float yaw, Transform roofParent = null)
        {
            if (area == null) return 0;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/" + model + ".fbx");
            if (prefab == null) { Debug.LogWarning("[Homestead] No model " + model + ".fbx — its boxes stay."); return 0; }
            string name = model + " (model)";
            if (area.Find(name) != null) return 0;
            foreach (Transform c in area)
                if (System.Array.IndexOf(boxes, c.name) >= 0 && c.TryGetComponent(out Renderer r)) r.enabled = false;
            if (System.Array.IndexOf(boxes, area.name) >= 0 && area.TryGetComponent(out Renderer self)) self.enabled = false;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, area);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = name;
            inst.transform.position = at; inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (roofParent != null) { var roof = inst.transform.Find("Roof"); if (roof != null) roof.SetParent(roofParent, true); }
            foreach (var r in inst.GetComponentsInChildren<Renderer>()) { r.gameObject.isStatic = true; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
            return 1;
        }
    }
}
