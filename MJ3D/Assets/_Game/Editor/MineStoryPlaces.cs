using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The old mine's story places (Chapter VIII, the hand-drawn levels in <see cref="Dungeon.MineFloors"/>, 2026-10-30):
    /// the materials of the new mine pieces (Blender/tools/mine_pieces.py, approved 2026-10-30: crystal cluster, pipes,
    /// scaffold, charge crates, glowing fungi, trough, lift cage) and one prefab per kind of place in
    /// Resources/Mountain/Place_*.prefab, put together from those, the Greyspine kit, the Pit kit and the home base's
    /// props. <see cref="Mountain.MineFeatures"/> puts each in the middle of its room.
    /// Menu "Ashvale/Chapter 8/Build the mine's story places" (safe to run again).
    /// </summary>
    public static class MineStoryPlaces
    {
        const string MineDir = "Assets/_Game/Art/Props/Mine", Out = "Assets/_Game/Art/Resources/Mountain";
        const string GK = "Assets/_Game/Art/GreyspineKit/", PK = "Assets/_Game/Art/Resources/PitKit/", HB = "Assets/_Game/Art/Resources/HomeBase/", MK = MineDir + "/";

        struct P { public string model; public float x, z, yaw, scale; public Material mat; }
        static P M(string model, float x, float z, float yaw = 0f, float scale = 1f, Material mat = null) => new P { model = model, x = x, z = z, yaw = yaw, scale = scale, mat = mat };

        [MenuItem("Ashvale/Chapter 8/Build the mine's story places")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MK + "MK_LiftCage.fbx") == null) { Debug.LogWarning("[Mine] export mine_pieces.py first"); return; }
            var dead = Materials();
            var warm = new Color(1f, 0.72f, 0.42f); var violet = new Color(0.65f, 0.3f, 0.95f); var green = new Color(0.45f, 0.9f, 0.35f); var teal = new Color(0.4f, 0.95f, 0.85f);

            // 1: the old works
            Place("Place_ShaftFoot", warm, new[] { M(MK + "MK_LiftCage", 0, 1.5f), M(GK + "GK_Crates", 3f, -1f, 20), M(GK + "GK_MineSupport", -3f, 1.5f, 90), M(GK + "GK_HangingLamp", 2f, 2.5f) });
            Place("Place_LampRoom", warm, new[] { M(PK + "PK_GuardTable", 0, 0), M(GK + "GK_HangingLamp", -1.2f, 0.5f), M(GK + "GK_HangingLamp", 1.2f, -0.5f), M(PK + "PK_KeysBoard", 0, 2f, 180) });
            Place("Place_TimberYard", warm, new[] { M(GK + "GK_StickBundle", -2.5f, 1f, 10, 1.4f), M(GK + "GK_StickBundle", 2.5f, -1f, -15, 1.4f), M(GK + "GK_StickBundle", 0, 2.5f, 40), M(GK + "GK_MineSupport", 0, -2.5f, 0), M(PK + "PK_Boxes", 2.8f, 2f, 20) });   // (the kit's woodpile is snowed on)
            Place("Place_Stables", warm, new[] { M(MK + "MK_Trough", -1.5f, 1.5f), M(MK + "MK_Trough", 2f, -1.5f, 180), M(PK + "PK_StrawBed", -2.5f, -2f, 30), M(GK + "GK_Chains", 2.5f, 2f, 0) });
            Place("Place_Weighing", warm, new[] { M(GK + "GK_MineCart", -1.5f, 0, 90), M(GK + "GK_MineCart", 1.8f, 1.2f, 80), M(GK + "GK_Rail", 0, -1.5f, 90), M(GK + "GK_Crates", 2.5f, -2f, 10) });
            Place("Place_Office", warm, new[] { M(PK + "PK_GuardTable", 0, 0, 90), M(HB + "HB_MapBoard", 0, 2f, 180), M(GK + "GK_Crates", -2f, -1.5f), M(PK + "PK_Candles", 0.3f, 0.2f) });
            Place("Place_Workings", warm, new[] { M(GK + "GK_MineSupport", -1.5f, 0, 0), M(GK + "GK_MineSupport", 1.5f, 0, 0), M(GK + "GK_MineCart", 0, -2f, 30), M(PK + "PK_Bucket", 1.2f, 1.5f) });
            Place("Place_Sump", green, new[] { M(PK + "PK_Puddle", 0, 0, 0, 2.2f), M(PK + "PK_Bucket", 2f, 1.5f), M(PK + "PK_DripStone", -1.5f, 2f) });
            // 2: the prisoners' barracks
            Place("Place_Barracks", warm, new[] { M(GK + "GK_Bunk", -3.5f, 1.5f, 90), M(GK + "GK_Bunk", -1.2f, 1.5f, 90), M(GK + "GK_Bunk", 1.2f, 1.5f, 90), M(GK + "GK_Bunk", 3.5f, 1.5f, 90),
                                                  M(PK + "PK_RagBed", -2.5f, -1.5f, 10), M(PK + "PK_StrawBed", 0.5f, -1.8f, -5), M(GK + "GK_Chains", 3f, -1.5f, 30), M(PK + "PK_Belongings", -0.5f, -0.3f) });
            Place("Place_Guards", warm, new[] { M(PK + "PK_GuardTable", 0, 0), M(PK + "PK_KeysBoard", 0, 1.8f, 180), M(GK + "GK_HangingLamp", 1f, 0.5f), M(PK + "PK_Jug", 0.3f, -0.2f) });
            Place("Place_Mess", warm, new[] { M(PK + "PK_KitchenTable", -1.8f, 0, 90), M(PK + "PK_KitchenTable", 1.8f, 0, 90), M(GK + "GK_Bench", -1.8f, 1.6f, 90), M(GK + "GK_Bench", 1.8f, 1.6f, 90), M(PK + "PK_BowlSpoon", 1.6f, 0.2f), M(PK + "PK_JugBroken", -1.4f, -0.4f) });
            Place("Place_Kitchen", warm, new[] { M(PK + "PK_Oven", 0, 1.5f, 180), M(PK + "PK_PotsShelf", -2f, 1.2f, 180), M(PK + "PK_Sacks", 2f, 0.5f), M(PK + "PK_Bucket", 1f, -1f) });
            Place("Place_Cells", warm, new[] { M(PK + "PK_Shackles", -3f, 1f), M(PK + "PK_Shackles", 0, 1f), M(PK + "PK_Shackles", 3f, 1f), M(PK + "PK_WallRing", -1.5f, 1.4f), M(PK + "PK_RagBed", 1.5f, -0.8f) });
            Place("Place_Infirmary", warm, new[] { M(HB + "HB_Bedroll", -2f, 0.8f, 90), M(HB + "HB_Bedroll", 0, 0.8f, 90), M(HB + "HB_Bedroll", 2f, 0.8f, 90), M(PK + "PK_Vial_Green", 0.5f, -1.2f), M(PK + "PK_SheetBody", -2f, -1.6f, 10), M(PK + "PK_Bucket", 2.2f, -1.2f) });
            Place("Place_Burial", new Color(0.55f, 0.6f, 0.75f), new[] { M(PK + "PK_BonePile", 0, 0, 0, 2.4f), M(PK + "PK_BonePile", -2.5f, 1.5f, 70, 1.8f), M(PK + "PK_BonePile", 2.4f, 1.8f, 140, 1.6f), M(PK + "PK_Bones", 2f, -1.5f, 20, 1.5f),
                                                  M(PK + "PK_Skull", 1.2f, 1.8f, 0, 1.3f), M(PK + "PK_SheetBody", -1.5f, -2f, -30), M(PK + "PK_SheetBody", 0.5f, -2.6f, 15) });
            Place("Place_Warden", warm, new[] { M(PK + "PK_GuardTable", 0, 0, 90), M(HB + "HB_MapSpread", 0, 0.1f), M(HB + "HB_Crates", -2.5f, 1.5f), M(PK + "PK_Chest", 2.2f, 1.6f, 180), M(PK + "PK_Candles", 0.6f, -0.3f) });
            Place("Place_ChainStore", warm, new[] { M(GK + "GK_Chains", -1.5f, 0.8f), M(GK + "GK_Chains", 1.5f, -0.8f, 60), M(PK + "PK_ChainEnd", 0, 1.8f), M(PK + "PK_Chain", -0.5f, -1.5f, 30), M(PK + "PK_ChainMachine", 2f, 1.5f, 180) });
            Place("Place_EscapeTunnel", null, new[] { M(PK + "PK_Shiv", 0.2f, 0.3f, 30), M(PK + "PK_BoneClub", -0.6f, -0.4f), M(PK + "PK_RagLine", 1f, 1f, 70), M(PK + "PK_Bones", -1f, 1.2f) });
            // 3: the crystal shafts
            Place("Place_Crystals", violet, new[] { M(MK + "MK_CrystalCluster", 0, 0, 0, 1.3f), M(MK + "MK_CrystalCluster", -2.8f, 1.5f, 70, 0.8f), M(MK + "MK_CrystalCluster", 2.5f, -1.8f, 140, 0.9f), M(MK + "MK_CrystalCluster", 1.8f, 2.4f, 200, 0.6f) });
            Place("Place_Cathedral", violet, new[] { M(MK + "MK_CrystalCluster", 0, 0, 0, 2.2f), M(MK + "MK_CrystalCluster", -6f, 3f, 40, 1.4f), M(MK + "MK_CrystalCluster", 6f, -3f, 160, 1.5f), M(MK + "MK_CrystalCluster", -4f, -6f, 250, 1.1f),
                                                    M(MK + "MK_CrystalCluster", 5f, 6f, 300, 1.2f), M(MK + "MK_CrystalCluster", -8f, -1f, 100, 0.9f), M(MK + "MK_CrystalCluster", 8.5f, 1.5f, 210, 0.8f), M(MK + "MK_Scaffold", 0, -8f) });
            Place("Place_DeadCrystals", new Color(0.35f, 0.3f, 0.45f), new[] { M(MK + "MK_CrystalCluster", 0, 0, 0, 1.2f, dead), M(MK + "MK_CrystalCluster", -2.5f, 1.8f, 90, 0.9f, dead), M(MK + "MK_CrystalCluster", 2.6f, -1.2f, 200, 0.8f, dead) });
            Place("Place_Blasting", warm, new[] { M(MK + "MK_ChargeCrates", 0, 0.8f), M(MK + "MK_ChargeCrates", -2f, -0.6f, 30), M(GK + "GK_Crates", 2f, -0.8f), M(PK + "PK_LampDying", 0.8f, -1.6f) });
            Place("Place_Drill", warm, new[] { M(GK + "GK_MineCart", -2f, 0, 90), M(GK + "GK_Rail", 0, 0, 90), M(MK + "MK_Scaffold", 2.5f, 1f, 90), M(GK + "GK_Crates", 0, -2.5f) });
            Place("Place_Sorting", warm, new[] { M(GK + "GK_MineCart", -2.5f, 1f, 0), M(GK + "GK_Crates", 0, 2f), M(PK + "PK_Boxes", 2.5f, 1.5f), M(MK + "MK_CrystalCluster", 2f, -1.5f, 30, 0.45f), M(MK + "MK_CrystalCluster", -1f, -2f, 120, 0.4f) });
            Place("Place_Survey", warm, new[] { M(PK + "PK_GuardTable", 0, 0), M(HB + "HB_MapSpread", 0, 0.05f), M(PK + "PK_Scroll", -1.5f, 1f), M(PK + "PK_Candles", 0.5f, 0.3f) });
            Place("Place_Washing", violet, new[] { M(PK + "PK_Puddle", 0, 0, 0, 2f), M(PK + "PK_Bucket", 2f, 1f), M(PK + "PK_Bucket", -2f, -1.5f), M(GK + "GK_Crates", 2.5f, -2f) });
            // 4: the poisoned lakes
            Place("Place_DeadGarden", green, new[] { M(GK + "GK_WitheredTree", 0, 0), M(GK + "GK_WitheredShrub", -2.5f, 1.5f), M(GK + "GK_WitheredShrub", 2.2f, -1.6f, 80), M(GK + "GK_DeadGrass", 1.5f, 2f), M(GK + "GK_DeadGrass", -2f, -2f, 60), M(PK + "PK_Moss", 0.5f, -2.5f) });
            Place("Place_Pumps", warm, new[] { M(MK + "MK_Pipes", 0, 1.5f), M(MK + "MK_Pipes", 0, -1.5f, 180), M(PK + "PK_ChainMachine", 2.8f, 0, 270) });
            Place("Place_Valves", warm, new[] { M(MK + "MK_Pipes", 0, 0), M(MK + "MK_Pipes", 0, 2f, 0), M(PK + "PK_Bucket", 2f, -1f) });
            Place("Place_Fungus", teal, new[] { M(MK + "MK_GlowFungus", 0, 0, 0, 1.6f), M(MK + "MK_GlowFungus", -2f, 1.2f, 80, 1.2f), M(MK + "MK_GlowFungus", 1.8f, -1.5f, 160), M(PK + "PK_GlowFungus", 1.5f, 1.8f), M(PK + "PK_Mushrooms", -1.4f, -1.6f) });
            Place("Place_Stores", warm, new[] { M(PK + "PK_Sacks", -1.5f, 0.8f), M(PK + "PK_Barrels", 1.5f, 0.8f), M(PK + "PK_FoodHeap", 0, -1.2f), M(PK + "PK_RatNest", 2f, -1.5f) });
            // 5: the deep shaft
            Place("Place_Scaffold", warm, new[] { M(MK + "MK_Scaffold", -2f, 0, 0), M(MK + "MK_Scaffold", 2f, 0.4f, 0), M(GK + "GK_HangingLamp", 0, -1.6f) });
            Place("Place_Ropes", warm, new[] { M(HB + "HB_Sacks", -1.2f, 0.6f), M(GK + "GK_Crates", 1.2f, 0.8f), M(PK + "PK_Chain", 0, -1f) });
            Place("Place_LastCamp", warm, new[] { M(HB + "HB_Bedroll", -1.5f, 1f, 70), M(HB + "HB_Bedroll", 1.5f, 1.2f, -60), M(GK + "GK_StickBundle", 0, -0.2f), M(PK + "PK_Belongings", 2f, -1.4f), M(PK + "PK_Skull", -1.8f, -1.6f), M(PK + "PK_LampDying", 0.4f, 1.8f) });
            Place("Place_Charges", warm, new[] { M(MK + "MK_ChargeCrates", 0, 0.5f), M(MK + "MK_ChargeCrates", 1.8f, -0.8f, -40), M(MK + "MK_ChargeCrates", -1.8f, -0.6f, 25) });
            Place("Place_Bones", null, new[] { M(PK + "PK_BonePile", 0, 0, 0, 1.5f), M(PK + "PK_Bones", -2f, 1f, 60), M(PK + "PK_Shackles", 2f, 1.2f), M(PK + "PK_Skull", 1f, -1.6f) });
            Place("Place_Hall", violet, Ring());
            AssetDatabase.SaveAssets();
            Debug.Log("[Mine] story places built in " + Out);
        }

        /// <summary>The golem's great hall: crystals all round the walls, a few big ones in, the middle clear for the fight.</summary>
        static P[] Ring()
        {
            var list = new List<P>();
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f, r = 18f + (i % 3) * 1.6f;
                list.Add(M(MK + "MK_CrystalCluster", Mathf.Cos(a) * r, Mathf.Sin(a) * r, i * 47f, 1.3f + (i % 4) * 0.35f));
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + 0.6f;
                list.Add(M(MK + "MK_CrystalCluster", Mathf.Cos(a) * 11f, Mathf.Sin(a) * 11f, i * 90f, 2f));
            }
            return list.ToArray();
        }

        static Material Materials()
        {
            string folder = MineDir + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(MineDir, "Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            BlenderPropMaterials.Make(folder, "MK_Crystal", lit, new Color(0.55f, 0.25f, 0.85f), 0.85f, 0.1f, new Color(0.45f, 0.15f, 0.8f) * 0.9f);
            BlenderPropMaterials.Make(folder, "MK_CrystalDeep", lit, new Color(0.32f, 0.12f, 0.55f), 0.8f, 0.1f, new Color(0.3f, 0.08f, 0.55f) * 0.6f);
            BlenderPropMaterials.Make(folder, "MK_Rock", lit, new Color(0.36f, 0.34f, 0.33f), 0.1f, 0f, null);
            BlenderPropMaterials.Make(folder, "MK_Timber", lit, new Color(0.4f, 0.29f, 0.17f), 0.15f, 0f, null);
            BlenderPropMaterials.Make(folder, "MK_TimberDark", lit, new Color(0.26f, 0.18f, 0.1f), 0.15f, 0f, null);
            BlenderPropMaterials.Make(folder, "MK_PipeIron", lit, new Color(0.24f, 0.2f, 0.17f), 0.45f, 0.6f, null);
            BlenderPropMaterials.Make(folder, "MK_Rust", lit, new Color(0.2f, 0.12f, 0.08f), 0.3f, 0.5f, null);
            BlenderPropMaterials.Make(folder, "MK_RedSeal", lit, new Color(0.6f, 0.08f, 0.06f), 0.4f, 0f, null);
            BlenderPropMaterials.Make(folder, "MK_Fuse", lit, new Color(0.18f, 0.16f, 0.13f), 0.1f, 0f, null);
            BlenderPropMaterials.Make(folder, "MK_FungusCap", lit, new Color(0.7f, 0.88f, 0.82f), 0.5f, 0f, new Color(0.3f, 0.85f, 0.7f) * 1.2f);
            BlenderPropMaterials.Make(folder, "MK_FungusStem", lit, new Color(0.85f, 0.84f, 0.76f), 0.3f, 0f, null);
            BlenderPropMaterials.Make(folder, "MK_Hay", lit, new Color(0.75f, 0.62f, 0.3f), 0.05f, 0f, null);
            BlenderPropMaterials.Make(folder, "CP_Iron", lit, new Color(0.16f, 0.15f, 0.15f), 0.45f, 0.6f, null);
            BlenderPropMaterials.Make(folder, "CP_Rope", lit, new Color(0.55f, 0.45f, 0.3f), 0.08f, 0f, null);
            var dead = BlenderPropMaterials.Make(folder, "MK_CrystalDead", lit, new Color(0.24f, 0.21f, 0.27f), 0.6f, 0.05f, null);
            BlenderPropMaterials.Remap(MineDir);
            return dead;
        }

        static void Place(string name, Color? light, P[] parts)
        {
            var root = new GameObject(name);
            foreach (var p in parts)
            {
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(p.model + ".fbx");
                if (src == null) { Debug.LogWarning("[Mine] missing " + p.model); continue; }
                var m = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
                PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                m.transform.localPosition = new Vector3(p.x, 0f, p.z);
                m.transform.localRotation = Quaternion.Euler(0f, p.yaw, 0f);
                m.transform.localScale = Vector3.one * p.scale;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                if (p.mat != null) foreach (var r in m.GetComponentsInChildren<Renderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = p.mat; r.sharedMaterials = ms; }
            }
            if (light.HasValue)
            {
                var l = new GameObject("Glow").AddComponent<Light>();
                l.transform.SetParent(root.transform, false); l.transform.localPosition = Vector3.up * 2.4f;
                l.type = LightType.Point; l.color = light.Value; l.shadows = LightShadows.None;
                l.range = name == "Place_Hall" ? 30f : name == "Place_Cathedral" ? 18f : 9f;
                l.intensity = name == "Place_Hall" || name == "Place_Cathedral" ? 2.2f : 1.2f;
            }
            PrefabUtility.SaveAsPrefabAsset(root, Out + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
        }
    }
}
