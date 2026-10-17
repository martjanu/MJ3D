using System.Collections.Generic;
using Ashvale.Player;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// Turns the Kenney mini characters (CC0) into game visuals: loops the locomotion clips, builds one
    /// shared Animator controller, makes HeroVisual / VillagerVisual / OrcVisual prefabs and wires the
    /// hero visual into the GameRoot prefab. Menu: Ashvale / Build Character Visuals.
    /// </summary>
    public static class CharacterVisualsBuilder
    {
        const string Human = "Assets/_Game/Art/Kenney/MiniDungeon/character-human.fbx";
        const string Orc = "Assets/_Game/Art/Kenney/MiniDungeon/character-orc.fbx";
        const string Sword = "Assets/_Game/Art/Kenney/MiniDungeon/weapon-sword.fbx";
        const string Controller = "Assets/_Game/Art/Animators/MiniCharacter.controller";
        const string VisualsDir = "Assets/_Game/Prefabs/Resources/Visuals";
        public const float CharacterScale = 2.3f;

        [MenuItem("Ashvale/Build Character Visuals")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Art/Animators")) AssetDatabase.CreateFolder("Assets/_Game/Art", "Animators");
            if (!AssetDatabase.IsValidFolder(VisualsDir)) AssetDatabase.CreateFolder("Assets/_Game/Prefabs/Resources", "Visuals");
            LoopClips(Human); LoopClips(Orc);
            var controller = BuildController();
            var hero = BuildVisual("HeroVisual", Human, controller, true);
            BuildVisual("VillagerVisual", Human, controller, false);
            BuildVisual("OrcVisual", Orc, controller, true);
            WireHero(hero);
            AssetDatabase.SaveAssets();
            Debug.Log("[CharacterVisualsBuilder] Done.");
        }

        static void LoopClips(string path)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            if (imp == null) { Debug.LogWarning("No importer for " + path); return; }
            var clips = imp.defaultClipAnimations;
            if (imp.clipAnimations != null && imp.clipAnimations.Length > 0) clips = imp.clipAnimations;
            bool changed = false;
            foreach (var c in clips)
            {
                bool loop = c.name == "idle" || c.name == "walk" || c.name == "sprint" || c.name == "static";
                if (c.loopTime != loop) { c.loopTime = loop; c.loopPose = false; changed = true; }
            }
            if (changed || imp.clipAnimations == null || imp.clipAnimations.Length == 0)
            {
                imp.clipAnimations = clips;
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.SaveAndReimport();
            }
        }

        static AnimationClip Clip(string model, string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(model))
                if (o is AnimationClip c && c.name == name) return c;
            return null;
        }

        static AnimatorController BuildController()
        {
            var old = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            if (old != null) AssetDatabase.DeleteAsset(Controller);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(Controller);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Revive", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            var sm = ac.layers[0].stateMachine;

            var idle = sm.AddState("Idle"); idle.motion = Clip(Human, "idle");
            var walk = sm.AddState("Walk"); walk.motion = Clip(Human, "walk");
            var attack = sm.AddState("Attack"); attack.motion = Clip(Human, "attack-melee-right");
            var die = sm.AddState("Die"); die.motion = Clip(Human, "die");
            var interact = sm.AddState("Interact"); interact.motion = Clip(Human, "interact-right");
            sm.defaultState = idle;

            var toWalk = idle.AddTransition(walk); toWalk.hasExitTime = false; toWalk.duration = 0.12f; toWalk.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
            var toIdle = walk.AddTransition(idle); toIdle.hasExitTime = false; toIdle.duration = 0.12f; toIdle.AddCondition(AnimatorConditionMode.Less, 0.15f, "Speed");

            var anyAttack = sm.AddAnyStateTransition(attack); anyAttack.hasExitTime = false; anyAttack.duration = 0.05f; anyAttack.canTransitionToSelf = true; anyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            var attackDone = attack.AddTransition(idle); attackDone.hasExitTime = true; attackDone.exitTime = 0.9f; attackDone.duration = 0.1f;

            var anyInteract = sm.AddAnyStateTransition(interact); anyInteract.hasExitTime = false; anyInteract.duration = 0.05f; anyInteract.canTransitionToSelf = false; anyInteract.AddCondition(AnimatorConditionMode.If, 0f, "Interact");
            var interactDone = interact.AddTransition(idle); interactDone.hasExitTime = true; interactDone.exitTime = 0.9f; interactDone.duration = 0.1f;

            var anyDie = sm.AddAnyStateTransition(die); anyDie.hasExitTime = false; anyDie.duration = 0.05f; anyDie.canTransitionToSelf = false; anyDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");
            var revive = die.AddTransition(idle); revive.hasExitTime = false; revive.duration = 0.2f; revive.AddCondition(AnimatorConditionMode.If, 0f, "Revive");
            return ac;
        }

        static GameObject BuildVisual(string name, string model, AnimatorController controller, bool sword)
        {
            string path = VisualsDir + "/" + name + ".prefab";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            var root = new GameObject(name);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localScale = Vector3.one * CharacterScale;
            inst.name = "Model";
            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (sword)
            {
                var arm = FindDeep(inst.transform, "arm-right");
                var swordSrc = AssetDatabase.LoadAssetAtPath<GameObject>(Sword);
                if (arm != null && swordSrc != null)
                {
                    var s = (GameObject)PrefabUtility.InstantiatePrefab(swordSrc);
                    s.name = "Sword";
                    s.transform.SetParent(arm, false);
                    s.transform.localPosition = new Vector3(0f, -0.15f, 0.05f);
                    s.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }
            }
            foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; }
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) AssetDatabase.DeleteAsset(path);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
            return null;
        }

        static void WireHero(GameObject heroVisual)
        {
            const string rootPath = "Assets/_Game/Prefabs/Resources/GameRoot.prefab";
            var root = PrefabUtility.LoadPrefabContents(rootPath);
            var hero = root.transform.Find("Hero");
            foreach (var n in new[] { "Body", "FacingMarker" })
            {
                var c = hero.Find(n);
                if (c != null && c.TryGetComponent(out MeshRenderer mr)) mr.enabled = false;
            }
            var torch = hero.Find("Torch Light");
            if (torch != null) Object.DestroyImmediate(torch.gameObject);
            var old = hero.Find("Visual");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(heroVisual, hero);
            vis.name = "Visual";
            vis.transform.localPosition = Vector3.zero;
            vis.transform.localRotation = Quaternion.identity;
            if (hero.GetComponent<CharacterAnimator>() == null) hero.gameObject.AddComponent<CharacterAnimator>();
            PrefabUtility.SaveAsPrefabAsset(root, rootPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
