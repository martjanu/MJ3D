using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Ashvale.EditorTools
{
    /// <summary>
    /// The KayKit people's moves (2026-11-04). Every character under Art/Chapter5 was exported from Blender with its own
    /// handful of clips (12–14 for most, the full 76 for 33), bound to its own rig root ("V_&lt;name&gt;_Rig"), and got one
    /// 9-state controller, so most actions fell back to a wrong or missing clip.
    ///
    /// This builds one shared clip library from the full KayKit set (V_c1_elin), bound to a common rig root named
    /// <see cref="RigName"/>: bone rotations, bone translations (the same curves on every
    /// KayKit body, whatever its rest pose), no props, no scale, keys thinned. Then, per character, it renames
    /// the rig root in its V5 prefab to
    /// <see cref="RigName"/> and rebuilds its controller in place (same asset, so every reference survives) with the
    /// states <see cref="Player.CharacterAnimator"/> and the cutscenes drive: walk and run at the speed the body moves,
    /// the attack the weapon calls for, sitting down and getting up (on a chair or the ground), falling (back or
    /// forward), lying down, getting up from the ground, flinching, casting, using an item, picking up, a dodge.
    /// Characters whose rig is not the KayKit medium rig (the goblin and skeleton bodies) are left as they are.
    /// </summary>
    public static class KayKitAnimations
    {
        const string ArtDir = "Assets/_Game/Art/Chapter5";
        const string VisualsDir = "Assets/_Game/Prefabs/Resources/Visuals";
        const string LibDir = "Assets/_Game/Art/Animations/KayKit";
        const string Source = ArtDir + "/V_c1_elin.fbx";
        const string SourceRig = "V_c1_elin_Rig";
        /// <summary>The rig root's name in every upgraded character (the shared clips are bound to it).</summary>
        public const string RigName = "Rig";

        static readonly string[] Clips =
        {
            "Idle", "Walking_A", "Running_A", "Interact", "Cheer", "Hit_A", "Hit_B", "Death_A", "Death_B",
            "Lie_Down", "Lie_Idle", "Lie_StandUp", "Sit_Chair_Down", "Sit_Chair_Idle", "Sit_Chair_StandUp",
            "Sit_Floor_Down", "Sit_Floor_Idle", "Sit_Floor_StandUp", "PickUp", "Use_Item", "Spellcast_Shoot", "Spellcast_Long",
            "Dodge_Backward", "Throw", "Block",
            "1H_Melee_Attack_Slice_Diagonal", "1H_Melee_Attack_Slice_Horizontal", "1H_Melee_Attack_Chop", "1H_Melee_Attack_Stab",
            "2H_Melee_Attack_Chop", "2H_Melee_Attack_Slice", "2H_Melee_Attack_Stab", "Dualwield_Melee_Attack_Slice",
            "Dualwield_Melee_Attack_Stab", "Dualwield_Melee_Attack_Chop", "1H_Ranged_Shoot", "2H_Ranged_Shoot",
            "Unarmed_Melee_Attack_Punch_A", "Unarmed_Melee_Attack_Kick",
        };
        static readonly HashSet<string> Loops = new HashSet<string> { "Idle", "Walking_A", "Running_A", "Sit_Chair_Idle", "Sit_Floor_Idle", "Lie_Idle" };

        /// <summary>The attack clip for each <see cref="Player.CharacterAnimator.AttackKind"/> above 0 (0 is the character's own).</summary>
        static readonly string[] KindClips = { null, "1H_Melee_Attack_Slice_Diagonal", "1H_Melee_Attack_Stab", "2H_Melee_Attack_Chop", "2H_Melee_Attack_Stab", "Spellcast_Shoot", "2H_Ranged_Shoot", "Dualwield_Melee_Attack_Slice" };

        [MenuItem("Ashvale/Animation/Upgrade every KayKit character")]
        public static void UpgradeAll()
        {
            int done = 0, skipped = 0;
            var skippedNames = new List<string>();
            // no StartAssetEditing: the shared clips made for the first body of a hips height must be loadable for the next
            foreach (var cp in Directory.GetFiles(ArtDir, "V_*.controller"))
            {
                string name = Path.GetFileNameWithoutExtension(cp).Substring(2);
                if (Upgrade(name, false)) done++; else { skipped++; skippedNames.Add(name); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[KayKit animations] upgraded " + done + ", left as they are " + skipped + ": " + string.Join(", ", skippedNames));
        }

        /// <summary>Upgrade one character (V_&lt;name&gt;.fbx / .controller, V5_&lt;name&gt;.prefab). False when it isn't a KayKit medium rig.</summary>
        public static bool Upgrade(string name, bool save = true)
        {
            string fbx = ArtDir + "/V_" + name + ".fbx", cp = ArtDir + "/V_" + name + ".controller", prefabPath = VisualsDir + "/V5_" + name + ".prefab";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
            if (model == null || ac == null || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) return false;
            Transform rig = RigRoot(model.transform);
            Transform hips = rig != null ? Find(rig, "hips") : null;
            if (hips == null || hips.localPosition.y < 0.1f) return false;   // not the KayKit medium rig

            var lib = Library();
            string attack = OwnAttack(ac);
            Build(ac, lib, lib.ContainsKey(attack) ? attack : "Unarmed_Melee_Attack_Punch_A");
            EditorUtility.SetDirty(ac);
            // a safety net: if the shared Idle ever stands a body higher or lower than its own Idle did, the root bone
            // makes up the difference
            var rootBone = hips.parent;
            float gap = rootBone != null && lib.TryGetValue("Idle", out var libIdle) ? ToeGap(fbx, libIdle) : 0f;
            FitRig(prefabPath, rig.name, rootBone != null ? rootBone.name : null, rootBone != null ? RestOf(fbx, rootBone.name) + Vector3.up * gap : Vector3.zero);
            if (save) AssetDatabase.SaveAssets();
            return true;
        }

        static Transform RigRoot(Transform model)
        {
            foreach (Transform c in model) if ((c.name == RigName || c.name.EndsWith("_Rig")) && Find(c, "hips") != null) return c;
            return null;
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
            return null;
        }

        /// <summary>How much higher the character's own Idle puts its toes than the shared Idle does (model units).</summary>
        static float ToeGap(string fbx, AnimationClip shared)
        {
            AnimationClip own = null;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is AnimationClip c && (c.name == "Idle" || c.name.EndsWith("|Idle"))) own = c;
            if (own == null) return 0f;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));
            try
            {
                go.transform.position = Vector3.down * 300f;
                own.SampleAnimation(go, 0.5f); float a = Toes(go);
                var rig = RigRoot(go.transform); string was = rig.name; rig.name = RigName;
                shared.SampleAnimation(go, 0.5f); float b = Toes(go);
                rig.name = was;
                return Mathf.Abs(a - b) > 0.002f ? a - b : 0f;
            }
            finally { Object.DestroyImmediate(go); }
        }

        static Vector3 RestOf(string fbx, string bone)
        {
            var t = Find(AssetDatabase.LoadAssetAtPath<GameObject>(fbx).transform, bone);
            return t != null ? t.localPosition : Vector3.zero;
        }

        static float Toes(GameObject go)
        {
            float m = float.MaxValue;
            foreach (var t in go.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("toes")) m = Mathf.Min(m, t.position.y);
            return m;
        }

        /// <summary>The attack clip the character's controller already used (its own, from the builders' table).</summary>
        static string OwnAttack(AnimatorController ac)
        {
            foreach (var s in ac.layers[0].stateMachine.states)
                if (s.state.name == "Attack" && s.state.motion != null)
                {
                    string n = s.state.motion.name;
                    return n.Contains("|") ? n.Substring(n.LastIndexOf('|') + 1) : n;
                }
            return "Unarmed_Melee_Attack_Punch_A";
        }

        /// <summary>The prefab's rig root named <see cref="RigName"/>, and its root bone (the hips' parent) at
        /// <paramref name="rootRest"/>.</summary>
        static void FitRig(string prefabPath, string current, string rootBone, Vector3 rootRest)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var model = root.transform.Find("Model");
                var rig = model != null ? (model.Find(RigName) ?? model.Find(current)) : null;
                if (rig == null) { Debug.LogWarning("[KayKit animations] no " + current + " in " + prefabPath); return; }
                bool changed = false;
                if (rig.name != RigName) { rig.name = RigName; changed = true; }
                var rb = rootBone != null ? Find(rig, rootBone) : null;
                if (rb != null && (rb.localPosition - rootRest).sqrMagnitude > 1e-10f) { rb.localPosition = rootRest; changed = true; }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ------------------------------------------------------------------ the shared clips

        /// <summary>The shared clips (built on first use).</summary>
        static Dictionary<string, AnimationClip> Library()
        {
            string dir = LibDir;
            var lib = new Dictionary<string, AnimationClip>();
            var src = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Source))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) src[c.name] = c;
            Directory.CreateDirectory(dir);
            foreach (var n in Clips)
            {
                string path = dir + "/" + n + ".anim";
                var have = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (have != null) { lib[n] = have; continue; }
                if (!src.TryGetValue(n, out var from)) { Debug.LogWarning("[KayKit animations] the source has no " + n); continue; }
                var clip = Convert(from, 0f);
                clip.name = n;
                AssetDatabase.CreateAsset(clip, path);
                lib[n] = clip;
            }
            return lib;
        }

        /// <summary>The exported clips carry a key on every frame. Drop each key the straight line between its neighbours
        /// already gives to within <paramref name="tolerance"/> (a quaternion component, or metres for the hips), then
        /// let the tangents follow the keys that are left: the same motion at a fraction of the size.</summary>
        static AnimationCurve Reduce(AnimationCurve c, float tolerance)
        {
            var k = c.keys;
            if (k.Length <= 2) return c;
            var kept = new List<Keyframe> { k[0] };
            int last = 0;
            for (int i = 1; i < k.Length - 1; i++)
            {
                // can the segment from the last kept key to the next one stand in for every key between?
                var a = k[last]; var b = k[i + 1]; bool ok = true;
                for (int j = last + 1; j <= i && ok; j++)
                {
                    float t = (k[j].time - a.time) / Mathf.Max(1e-6f, b.time - a.time);
                    if (Mathf.Abs(Mathf.Lerp(a.value, b.value, t) - k[j].value) > tolerance) ok = false;
                }
                if (!ok) { kept.Add(k[i]); last = i; }
            }
            kept.Add(k[k.Length - 1]);
            var outCurve = new AnimationCurve(kept.ToArray());
            for (int i = 0; i < outCurve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(outCurve, i, AnimationUtility.TangentMode.Linear);
                AnimationUtility.SetKeyRightTangentMode(outCurve, i, AnimationUtility.TangentMode.Linear);
            }
            return outCurve;
        }

        /// <summary>A copy bound to <see cref="RigName"/>: every bone's rotation and translation (the hips raised by
        /// <paramref name="hipsShift"/>); no props, no scale.</summary>
        static AnimationClip Convert(AnimationClip from, float hipsShift)
        {
            var clip = new AnimationClip { frameRate = from.frameRate };
            foreach (var b in AnimationUtility.GetCurveBindings(from))
            {
                if (b.type != typeof(Transform) || !b.path.StartsWith(SourceRig)) continue;
                string path = RigName + b.path.Substring(SourceRig.Length);
                string bone = path.Substring(path.LastIndexOf('/') + 1);
                if (bone.StartsWith("V_")) continue;   // the source's own props (basket, herbs, scarf)
                bool isHips = bone == "hips";
                if (b.propertyName.StartsWith("m_LocalScale")) continue;
                // bone translations stay: the KayKit clips key every bone's offset, the same on every body
                var curve = Reduce(AnimationUtility.GetEditorCurve(from, b), isHips && b.propertyName.StartsWith("m_LocalPosition") ? 0.0005f : 0.0008f);
                if (isHips && b.propertyName == "m_LocalPosition.y" && Mathf.Abs(hipsShift) > 0.0001f)
                {
                    var keys = curve.keys;
                    for (int i = 0; i < keys.Length; i++) keys[i].value += hipsShift;
                    curve.keys = keys;
                }
                var nb = EditorCurveBinding.FloatCurve(path, typeof(Transform), b.propertyName);
                AnimationUtility.SetEditorCurve(clip, nb, curve);
            }
            var settings = AnimationUtility.GetAnimationClipSettings(from);
            settings.loopTime = Loops.Contains(from.name.Contains("|") ? from.name.Substring(from.name.LastIndexOf('|') + 1) : from.name);
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            clip.EnsureQuaternionContinuity();
            return clip;
        }

        // ------------------------------------------------------------------ the controller

        static void Build(AnimatorController ac, Dictionary<string, AnimationClip> lib, string attack)
        {
            foreach (var p in ac.parameters) ac.RemoveParameter(p);
            var sm = ac.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states) sm.RemoveState(s.state);

            foreach (var p in new[] { "Attack", "Die", "DieB", "LieDown", "Revive", "Interact", "Cheer", "Sit", "SitFloor", "Stand", "Hit", "Cast", "CastLong", "UseItem", "PickUp", "Dodge", "Chop" })
                ac.AddParameter(p, AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter(new AnimatorControllerParameter { name = "MoveScale", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            ac.AddParameter("AttackKind", AnimatorControllerParameterType.Int);

            AnimationClip C(string n) => lib.TryGetValue(n, out var c) ? c : lib["Idle"];
            AnimatorState S(string n, string clip, float x, float y)
            {
                var st = sm.AddState(n, new Vector3(x, y, 0f)); st.motion = C(clip); st.writeDefaultValues = true; return st;
            }
            AnimatorStateTransition T(AnimatorState a, AnimatorState b, float dur, bool exit = false, float exitTime = 0.9f)
            {
                var t = a.AddTransition(b); t.hasExitTime = exit; t.exitTime = exitTime; t.duration = dur; return t;
            }
            AnimatorStateTransition Any(AnimatorState b, string trigger, bool self = false, float dur = 0.08f)
            {
                var t = sm.AddAnyStateTransition(b); t.hasExitTime = false; t.duration = dur; t.canTransitionToSelf = self;
                t.AddCondition(AnimatorConditionMode.If, 0f, trigger); return t;
            }

            // moving: the clip runs as fast as the body moves (MoveScale, set by CharacterAnimator)
            var idle = S("Idle", "Idle", 300, 0);
            var walk = S("Walk", "Walking_A", 550, -80); walk.speedParameterActive = true; walk.speedParameter = "MoveScale";
            var run = S("Run", "Running_A", 800, -80); run.speedParameterActive = true; run.speedParameter = "MoveScale";
            sm.defaultState = idle;
            T(idle, walk, 0.15f).AddCondition(AnimatorConditionMode.Greater, Player.CharacterAnimator.WalkFrom, "Speed");
            T(walk, idle, 0.15f).AddCondition(AnimatorConditionMode.Less, Player.CharacterAnimator.WalkFrom, "Speed");
            T(walk, run, 0.2f).AddCondition(AnimatorConditionMode.Greater, Player.CharacterAnimator.RunFrom, "Speed");
            T(run, walk, 0.2f).AddCondition(AnimatorConditionMode.Less, Player.CharacterAnimator.RunFrom - 0.15f, "Speed");
            T(run, idle, 0.15f).AddCondition(AnimatorConditionMode.Less, Player.CharacterAnimator.WalkFrom, "Speed");

            // attacks: the character's own (kind 0) or the one its weapon calls for
            for (int k = 0; k < KindClips.Length; k++)
            {
                var st = S(k == 0 ? "Attack" : "Attack" + k, k == 0 ? attack : KindClips[k], 1100, -300 + k * 50);
                var t = Any(st, "Attack", true, 0.05f); t.AddCondition(AnimatorConditionMode.Equals, k, "AttackKind");
                T(st, idle, 0.12f, true, 0.9f);
            }

            // one-off moves, back to standing when done
            foreach (var (state, clip, trig, self, y) in new[]
            {
                ("Interact", "Interact", "Interact", false, 120), ("Cheer", "Cheer", "Cheer", false, 170), ("Hit", "Hit_A", "Hit", true, 220),
                ("Cast", "Spellcast_Shoot", "Cast", false, 270), ("CastLong", "Spellcast_Long", "CastLong", false, 320),
                ("UseItem", "Use_Item", "UseItem", false, 370), ("PickUp", "PickUp", "PickUp", false, 420), ("Dodge", "Dodge_Backward", "Dodge", false, 470),
                ("Chop", "1H_Melee_Attack_Chop", "Chop", true, 520),   // a tool at work: a pickaxe, an axe, a hammer
            })
            {
                var st = S(state, clip, 1100, y);
                Any(st, trig, self);
                T(st, idle, 0.12f, true, 0.92f);
            }

            // sitting: down, sit, up (Stand, or walking off)
            var sitDown = S("SitDown", "Sit_Chair_Down", 0, 200); var sit = S("Sit", "Sit_Chair_Idle", 0, 260); var sitUp = S("SitUp", "Sit_Chair_StandUp", 0, 320);
            Any(sitDown, "Sit", false, 0.15f); T(sitDown, sit, 0.1f, true, 0.95f);
            T(sit, sitUp, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "Stand");
            T(sit, sitUp, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
            T(sitUp, idle, 0.15f, true, 0.9f);
            var floorDown = S("FloorDown", "Sit_Floor_Down", 250, 200); var floor = S("SitFloor", "Sit_Floor_Idle", 250, 260); var floorUp = S("FloorUp", "Sit_Floor_StandUp", 250, 320);
            Any(floorDown, "SitFloor", false, 0.15f); T(floorDown, floor, 0.1f, true, 0.95f);
            T(floor, floorUp, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "Stand");
            T(floor, floorUp, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
            T(floorUp, idle, 0.15f, true, 0.9f);

            // going down: a fall back (Die), a fall forward (DieB), lying down (LieDown); Revive gets up off the ground
            var die = S("Die", "Death_A", 500, 300); var dieB = S("DieB", "Death_B", 500, 360);
            var lieDown = S("LieDown", "Lie_Down", 500, 420); var lie = S("Lie", "Lie_Idle", 500, 480);
            var getUp = S("GetUp", "Lie_StandUp", 750, 400);
            Any(die, "Die"); Any(dieB, "DieB"); Any(lieDown, "LieDown", false, 0.2f);
            T(lieDown, lie, 0.15f, true, 0.95f);
            foreach (var down in new[] { die, dieB, lieDown, lie }) T(down, getUp, 0.3f).AddCondition(AnimatorConditionMode.If, 0f, "Revive");
            T(getUp, idle, 0.2f, true, 0.92f);
        }
    }
}
