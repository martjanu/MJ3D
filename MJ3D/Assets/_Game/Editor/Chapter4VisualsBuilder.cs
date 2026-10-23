using System.Collections.Generic;
using Ashvale.AI;
using Ashvale.Npc;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Chapter IV models (Blender/Chapter4_Hauntings.blend → Art/Chapter4/*.fbx) into game visuals:
    ///  - the rigged undead (KayKit CC0 skeletons re-dressed for the drowned galleon) and Ezra: a prefab under
    ///    Resources/Visuals with an Animator that speaks CharacterAnimator's language (Speed, Attack, Die, Revive, Interact);
    ///  - the ghosts, the Rag Man and the bone hound: models under Resources/Creatures that CreatureVisual picks up
    ///    (a "Body" pivot for the bob, Leg_L0.. pivots for the hound's legs, Ecto materials swapped for the ghost shader);
    ///  - URP Lit materials by name (textured bone, tarred cloth, glowing eyes…) remapped onto every FBX;
    ///  - the enemy and NPC definitions pointed at them.
    /// </summary>
    public static class Chapter4VisualsBuilder
    {
        const string ArtDir = "Assets/_Game/Art/Chapter4", MatDir = ArtDir + "/Materials", TexDir = ArtDir + "/Textures";
        const string VisualsDir = "Assets/_Game/Prefabs/Resources/Visuals", CreaturesDir = "Assets/_Game/Art/Resources/Creatures";
        const string EnemyDir = "Assets/_Game/Data/Enemies";

        [MenuItem("Ashvale/Build Chapter IV visuals (models → prefabs)")]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[C4 visuals] stop play mode first"); return; }
            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(ArtDir, "Materials");
            if (!AssetDatabase.IsValidFolder(CreaturesDir)) AssetDatabase.CreateFolder("Assets/_Game/Art/Resources", "Creatures");
            var mats = Materials();
            foreach (var n in new[] { "BoneCorsair", "BoneMusketeer", "PlankCorpse", "CaptainLich", "Ezra", "SilentGhost", "GreatGhost", "RagMan", "BoneHound" })
                Import(ArtDir + "/" + n + ".fbx", mats, rigged: n != "SilentGhost" && n != "GreatGhost" && n != "RagMan" && n != "BoneHound");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();

            // the rigged ones: animator + prefab
            var corsair = Rigged("BoneCorsair", "Idle", "Walking_A", "1H_Melee_Attack_Slice_Diagonal", "Death_A", "Spawn_Ground_Skeletons");
            var musketeer = Rigged("BoneMusketeer", "Idle", "Walking_A", "1H_Ranged_Shoot", "Death_A", "Hit_A");
            var plank = Rigged("PlankCorpse", "Idle", "Walking_D_Skeletons", "Unarmed_Melee_Attack_Punch_A", "Death_A", "Skeletons_Awaken_Floor");
            var lich = Rigged("CaptainLich", "Idle", "Walking_A", "Spellcast_Shoot", "Death_A", "Spellcast_Raise");
            var ezra = Rigged("Ezra", "Idle", "Walking_A", "Hit_A", "Lie_Idle", "Interact");
            // the creatures: Body pivots etc.
            Creature("SilentGhost", "Ghost", ghost: true);
            Creature("GreatGhost", "GreatGhost", ghost: true);
            Creature("RagMan", "RagMan", ghost: false);
            Hound();

            AssignDefinitions();
            AssetDatabase.SaveAssets();
            Debug.Log("[C4 visuals] built: 5 rigged visuals, 4 creature models, materials remapped, definitions assigned.");
        }

        /// <summary>Point the Chapter IV definitions at the built visuals (HoldBuilder calls this too, since it rewrites the definitions).</summary>
        public static void AssignDefinitions()
        {
            GameObject V(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(VisualsDir + "/C4_" + n + ".prefab");
            if (V("BoneCorsair") == null) return;   // not built yet
            Assign("enemy_bone_corsair", V("BoneCorsair")); Assign("enemy_bone_musketeer", V("BoneMusketeer")); Assign("enemy_plank_corpse", V("PlankCorpse")); Assign("enemy_captain_lich", V("CaptainLich"));
            Assign("enemy_bone_hound", null, CreatureKind.Jackal, "BoneHound");
            Assign("enemy_rag_man", null, CreatureKind.RagMan, "RagMan");
            // the shades, the phantom and the shadow use the Ghost model through CreatureKind.Ghost (Resources/Creatures/Ghost)
            var ezraDef = AssetDatabase.LoadAssetAtPath<NpcDefinition>("Assets/_Game/Data/Npcs/npc_c4_ezra.asset");
            if (ezraDef != null) { ezraDef.visualPrefab = V("Ezra"); EditorUtility.SetDirty(ezraDef); }
        }

        // ---------------- materials ----------------

        static Material Lit(string name, Color c, float smooth, float metal = 0f, Texture2D tex = null, Color? emission = null)
        {
            string p = MatDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else m.DisableKeyword("_EMISSION");
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Dictionary<string, Material> Materials()
        {
            var bone = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/drowned_bone_texture.png");
            var ezra = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/ezra_texture.png");
            foreach (var t in new[] { bone, ezra })
            {
                if (t == null) continue;
                var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
                if (ti != null && (ti.filterMode != FilterMode.Point || ti.mipmapEnabled)) { ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false; ti.SaveAndReimport(); }
            }
            var d = new Dictionary<string, Material>
            {
                ["C4_skeleton"] = Lit("C4_DrownedBone_Tex", Color.white, 0.25f, 0f, bone),
                ["C4_Ezra_rogue_texture"] = Lit("C4_Ezra_Tex", Color.white, 0.2f, 0f, ezra),
                ["C4_Glow"] = Lit("C4_EyeGlow", new Color(0.4f, 1f, 0.6f), 0.3f, 0f, null, new Color(0.3f, 1f, 0.5f) * 3f),
                ["C4_TarredCloth"] = Lit("C4_TarredCloth", new Color(0.07f, 0.08f, 0.09f), 0.1f),
                ["C4_SaltCrust"] = Lit("C4_SaltCrust", new Color(0.78f, 0.80f, 0.76f), 0.4f),
                ["C4_Weed"] = Lit("C4_Weed", new Color(0.10f, 0.22f, 0.14f), 0.2f),
                ["C4_Brass"] = Lit("C4_Brass", new Color(0.55f, 0.42f, 0.2f), 0.6f, 0.8f),
                ["C4_FadedRed"] = Lit("C4_FadedRed", new Color(0.32f, 0.10f, 0.09f), 0.1f),
                ["C4_WetWood"] = Lit("C4_WetWood", new Color(0.18f, 0.13f, 0.09f), 0.3f),
                ["C4_RustIron"] = Lit("C4_RustIron", new Color(0.22f, 0.17f, 0.14f), 0.4f, 0.7f),
                ["C4_CaptainCoat"] = Lit("C4_CaptainCoat", new Color(0.06f, 0.09f, 0.14f), 0.15f),
                ["C4_TarnishedGold"] = Lit("C4_TarnishedGold", new Color(0.45f, 0.36f, 0.18f), 0.5f, 0.8f),
                ["C4_LichGlow"] = Lit("C4_LichGlow", new Color(0.2f, 0.9f, 0.45f), 0.6f, 0f, null, new Color(0.2f, 1f, 0.5f) * 4f),
                ["C4_Frost"] = Lit("C4_Frost", new Color(0.80f, 0.90f, 0.97f), 0.75f, 0f, null, new Color(0.3f, 0.5f, 0.7f) * 0.4f),
                ["C4_GreyHair"] = Lit("C4_GreyHair", new Color(0.30f, 0.32f, 0.33f), 0.05f),
                ["C4_EctoShroud"] = Lit("C4_EctoShroud", new Color(0.42f, 0.58f, 0.62f), 0.45f, 0f, null, new Color(0.08f, 0.22f, 0.28f) * 0.5f),
                ["C4_Ecto"] = Lit("C4_Ecto", new Color(0.70f, 0.85f, 0.88f), 0.6f, 0f, null, new Color(0.2f, 0.5f, 0.6f) * 0.8f),
                ["C4_GhostVoid"] = Lit("C4_GhostVoid", new Color(0.01f, 0.02f, 0.03f), 0.1f),
                ["C4_GhostEyes"] = Lit("C4_GhostEyes", new Color(0.8f, 1f, 1f), 0.7f, 0f, null, new Color(0.6f, 1f, 1f) * 6f),
                ["C4_GhostRope"] = Lit("C4_GhostRope", new Color(0.40f, 0.48f, 0.48f), 0.1f),
                ["C4_ChaplainCassock"] = Lit("C4_EctoCassock", new Color(0.30f, 0.40f, 0.46f), 0.4f, 0f, null, new Color(0.05f, 0.15f, 0.22f) * 0.5f),
                ["C4_ChaplainEyes"] = Lit("C4_ChaplainEyes", new Color(1f, 0.95f, 0.7f), 0.7f, 0f, null, new Color(1f, 0.8f, 0.4f) * 8f),
                ["C4_ChaplainStole"] = Lit("C4_ChaplainStole", new Color(0.80f, 0.80f, 0.74f), 0.3f),
                ["C4_BoneBead"] = Lit("C4_BoneBead", new Color(0.85f, 0.84f, 0.76f), 0.5f),
                ["C4_SackCloth"] = Lit("C4_SackCloth", new Color(0.46f, 0.42f, 0.33f), 0.05f),
                ["C4_Oilskin"] = Lit("C4_Oilskin", new Color(0.12f, 0.13f, 0.12f), 0.45f),
                ["C4_Straw"] = Lit("C4_Straw", new Color(0.62f, 0.52f, 0.28f), 0.1f),
                ["C4_RopeTan"] = Lit("C4_RopeTan", new Color(0.50f, 0.42f, 0.30f), 0.05f),
                ["C4_DrownedBone"] = Lit("C4_DrownedBone", new Color(0.55f, 0.62f, 0.66f), 0.4f),
            };
            return d;
        }

        static void Import(string path, Dictionary<string, Material> mats, bool rigged)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[C4 visuals] missing " + path); return; }
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            imp.importBlendShapes = false; imp.importCameras = false; imp.importLights = false;
            imp.useFileScale = true; imp.globalScale = 1f;
            imp.animationType = rigged ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            imp.importAnimation = rigged;
            if (rigged)
            {
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips)
                {
                    bool loop = c.name.Contains("Idle") || c.name.Contains("Walking") || c.name.Contains("Running") || c.name.Contains("Lie_Idle") || c.name.Contains("Pose");
                    c.loopTime = loop; c.loopPose = false;
                    c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true; c.keepOriginalPositionXZ = true; c.keepOriginalOrientation = true; c.keepOriginalPositionY = true;
                    c.name = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                }
                imp.clipAnimations = clips;
            }
            // remap the Blender materials to ours by name
            foreach (var kv in mats)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            // KayKit's own material names (skeleton / Glow / rogue_texture) come through with our C4_ prefix already; a few FBX material names
            // keep a numeric suffix from Blender — map those too
            foreach (var kv in mats) for (int i = 1; i <= 3; i++)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key + "." + i.ToString("000")), kv.Value);
            imp.SaveAndReimport();
        }

        // ---------------- rigged visuals ----------------

        static AnimationClip Clip(string model, string name)
        {
            AnimationClip best = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(model))
                if (o is AnimationClip c && !c.name.StartsWith("__preview") && (c.name == name || c.name.EndsWith("|" + name))) best = c;
            if (best == null) Debug.LogWarning("[C4 visuals] " + model + " has no clip " + name);
            return best;
        }

        static GameObject Rigged(string name, string idle, string walk, string attack, string die, string interact)
        {
            string model = ArtDir + "/" + name + ".fbx";
            string cp = ArtDir + "/" + name + ".controller";
            var old = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
            if (old != null) AssetDatabase.DeleteAsset(cp);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(cp);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Revive", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = Clip(model, idle);
            var sWalk = sm.AddState("Walk"); sWalk.motion = Clip(model, walk);
            var sAttack = sm.AddState("Attack"); sAttack.motion = Clip(model, attack);
            var sDie = sm.AddState("Die"); sDie.motion = Clip(model, die);
            var sInteract = sm.AddState("Interact"); sInteract.motion = Clip(model, interact);
            sm.defaultState = sIdle;
            var toWalk = sIdle.AddTransition(sWalk); toWalk.hasExitTime = false; toWalk.duration = 0.12f; toWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
            var toIdle = sWalk.AddTransition(sIdle); toIdle.hasExitTime = false; toIdle.duration = 0.12f; toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");
            var anyAttack = sm.AddAnyStateTransition(sAttack); anyAttack.hasExitTime = false; anyAttack.duration = 0.05f; anyAttack.canTransitionToSelf = true; anyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            var attackDone = sAttack.AddTransition(sIdle); attackDone.hasExitTime = true; attackDone.exitTime = 0.9f; attackDone.duration = 0.1f;
            var anyInteract = sm.AddAnyStateTransition(sInteract); anyInteract.hasExitTime = false; anyInteract.duration = 0.05f; anyInteract.canTransitionToSelf = false; anyInteract.AddCondition(AnimatorConditionMode.If, 0f, "Interact");
            var interactDone = sInteract.AddTransition(sIdle); interactDone.hasExitTime = true; interactDone.exitTime = 0.95f; interactDone.duration = 0.1f;
            var anyDie = sm.AddAnyStateTransition(sDie); anyDie.hasExitTime = false; anyDie.duration = 0.05f; anyDie.canTransitionToSelf = false; anyDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            var revive = sDie.AddTransition(sIdle); revive.hasExitTime = false; revive.duration = 0.2f; revive.AddCondition(AnimatorConditionMode.If, 0f, "Revive");

            string path = VisualsDir + "/C4_" + name + ".prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            var root = new GameObject("C4_" + name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(root.transform, false); inst.name = "Model";
            var animator = inst.GetComponent<Animator>(); if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = ac; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------- creature models ----------------

        static GameObject Creature(string fbx, string resourceName, bool ghost)
        {
            string model = ArtDir + "/" + fbx + ".fbx";
            string path = CreaturesDir + "/" + resourceName + ".prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            var root = new GameObject(resourceName);
            var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(body.transform, false); inst.name = "Model";
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ghost ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = !ghost; }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>The hound: the leg bones get pivots at the hip so CreatureVisual swings them as it runs.</summary>
        static GameObject Hound()
        {
            string model = ArtDir + "/BoneHound.fbx", path = CreaturesDir + "/BoneHound.prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            var root = new GameObject("BoneHound");
            var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.SetParent(body.transform, false); inst.name = "Model";
            // legs: F*1 → Leg_L0, B*1 → Leg_L1, F*0 → Leg_R0, B*0 → Leg_R1 (Blender's sx>0 → "1" is +X = left in Unity's mirrored import? no: the FBX keeps X, so "1" is the hero's right-hand side — the swing only needs pairs)
            foreach (var (prefix, pivotName) in new[] { ("Hound_F", "Leg_L0"), ("Hound_B", "Leg_L1") })
                for (int side = 0; side < 2; side++)
                {
                    string pv = side == 1 ? pivotName : pivotName.Replace("Leg_L", "Leg_R");
                    var parts = new List<Transform>();
                    foreach (var t in inst.GetComponentsInChildren<Transform>())
                        if (t.name.StartsWith(prefix) && (t.name.Contains("Upper" + side) || t.name.Contains("Lower" + side) || t.name.Contains("Paw" + side) || t.name.Contains("Claw" + side + "_")) && t != inst.transform) parts.Add(t);
                    if (parts.Count == 0) continue;
                    Transform upper = parts.Find(t => t.name.Contains("Upper"));
                    var pivot = new GameObject(pv).transform; pivot.SetParent(inst.transform, false);
                    pivot.position = upper != null ? upper.position + Vector3.up * 0.12f : parts[0].position;
                    foreach (var t in parts) t.SetParent(pivot, true);
                }
            var tail = new GameObject("Tail").transform; tail.SetParent(inst.transform, false);
            foreach (var t in inst.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Hound_Tail") && t.parent == inst.transform) { tail.position = t.position; }
            foreach (var t in new List<Transform>(inst.GetComponentsInChildren<Transform>())) if (t.name.StartsWith("Hound_Tail") && t.parent == inst.transform) t.SetParent(tail, true);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void Assign(string id, GameObject visual, CreatureKind kind = CreatureKind.None, string creatureModel = null)
        {
            EnemyDefinition def = null;
            foreach (var g in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { EnemyDir }))
            {
                var d = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(g));
                if (d != null && d.id == id) { def = d; break; }
            }
            if (def == null) { Debug.LogWarning("[C4 visuals] no definition " + id); return; }
            def.visualPrefab = visual; def.visualTint = Color.white;
            if (visual == null) { def.creature = kind; def.creatureModel = creatureModel; }
            EditorUtility.SetDirty(def);
        }
    }
}
