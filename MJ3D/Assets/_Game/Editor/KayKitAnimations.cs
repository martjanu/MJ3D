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
        /// <summary>Moves KayKit has no clip for, retargeted from Mixamo onto the same rig in Blender (Blender/tools/
        /// mixamo_retarget.py, 2026-11-06: Chapter VI's rope): the same V_c1_elin_Rig, its actions named as here.</summary>
        const string ExtraSource = "Assets/_Game/Art/Animations/KayKit/Source/V_kaykit_extra.fbx";
        static readonly string[] ExtraClips = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(new[] { "Rope_Throw", "Rope_Climb", "Rope_Tug" }, Player.CutsceneMoves.All));
        static readonly HashSet<string> Loops = new HashSet<string>(System.Linq.Enumerable.Concat(
            new[] { "Idle", "Walking_A", "Running_A", "Sit_Chair_Idle", "Sit_Floor_Idle", "Lie_Idle", "Rope_Climb" }, Player.CutsceneMoves.Loops));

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

        /// <summary>The shared clips (built on first use). <paramref name="refreshCutscene"/> rebuilds the cutscene moves
        /// from a new V_kaykit_extra.fbx, in place (the same assets, so every controller keeps them).</summary>
        static Dictionary<string, AnimationClip> Library(bool refreshCutscene = false) => Library(LibDir, 1f, refreshCutscene, System.Linq.Enumerable.Concat(Clips, ExtraClips));

        /// <summary>The cutscene moves for a body whose rig was exported at a hundredth of the size (Kael, Mira, Ysolde).</summary>
        static Dictionary<string, AnimationClip> SmallLibrary(bool refreshCutscene = false) => Library(LibDir + "/Small", SmallScale, refreshCutscene, System.Linq.Enumerable.Concat(Clips, ExtraClips));   // (the shared KayKit moves too, 2026-11-08)

        const float SmallScale = 0.01f;

        static Dictionary<string, AnimationClip> Library(string dir, float scale, bool refreshCutscene, IEnumerable<string> names)
        {
            var lib = new Dictionary<string, AnimationClip>();
            var src = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Source))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) src[c.name] = c;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(ExtraSource))   // named "<rig>|<rig>|Rope_Throw" and so on
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) src[c.name.Substring(c.name.LastIndexOf('|') + 1)] = c;
            Directory.CreateDirectory(dir);
            foreach (var n in names)
            {
                string path = dir + "/" + n + ".anim";
                var have = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                bool refresh = refreshCutscene && n.StartsWith("Mx_");
                if (have != null && !refresh) { lib[n] = have; continue; }
                if (!src.TryGetValue(n, out var from)) { Debug.LogWarning("[KayKit animations] the source has no " + n); if (have != null) lib[n] = have; continue; }
                var clip = Convert(from, 0f, scale);
                clip.name = n;
                if (have != null) { EditorUtility.CopySerialized(clip, have); Object.DestroyImmediate(clip); EditorUtility.SetDirty(have); lib[n] = have; }
                else { AssetDatabase.CreateAsset(clip, path); lib[n] = clip; }
            }
            return lib;
        }

        /// <summary>A copy of one of a body's own clips bound to <see cref="RigName"/> instead of
        /// <paramref name="rig"/>: every curve as it was, only the path's root renamed.</summary>
        static AnimationClip Rebind(AnimationClip from, string rig)
        {
            var clip = new AnimationClip { frameRate = from.frameRate };
            foreach (var b in AnimationUtility.GetCurveBindings(from))
            {
                var nb = b;
                if (b.path == rig || b.path.StartsWith(rig + "/")) nb.path = RigName + b.path.Substring(rig.Length);
                AnimationUtility.SetEditorCurve(clip, nb, AnimationUtility.GetEditorCurve(from, b));
            }
            foreach (var b in AnimationUtility.GetObjectReferenceCurveBindings(from))
            {
                var nb = b;
                if (b.path == rig || b.path.StartsWith(rig + "/")) nb.path = RigName + b.path.Substring(rig.Length);
                AnimationUtility.SetObjectReferenceCurve(clip, nb, AnimationUtility.GetObjectReferenceCurve(from, b));
            }
            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(from));
            return clip;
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
        static AnimationClip Convert(AnimationClip from, float hipsShift, float scale = 1f)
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
                bool move = b.propertyName.StartsWith("m_LocalPosition");
                // bone translations stay: the KayKit clips key every bone's offset, the same on every body (times
                // `scale` for a body whose rig was exported at another size)
                var curve = Reduce(AnimationUtility.GetEditorCurve(from, b), isHips && move ? 0.0005f : 0.0008f);
                if (move && !Mathf.Approximately(scale, 1f))
                {
                    var keys = curve.keys;
                    for (int i = 0; i < keys.Length; i++) { keys[i].value *= scale; keys[i].inTangent *= scale; keys[i].outTangent *= scale; }
                    curve.keys = keys;
                }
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
            // RemoveState and RemoveParameter record undo; over ~150 controllers the undo stack overflows and every
            // step crawls (2026-11-08: the editor hung for hours), so the stack is emptied before each controller
            Undo.ClearAll();
            foreach (var p in ac.parameters) ac.RemoveParameter(p);
            var sm = ac.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states) sm.RemoveState(s.state);

            foreach (var p in new[] { "Attack", "Die", "DieB", "LieDown", "Revive", "Interact", "Cheer", "Sit", "SitFloor", "Stand", "Hit", "Cast", "CastLong", "UseItem", "PickUp", "Dodge", "Chop", "RopeThrow", "RopeClimb", "RopeTug" })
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

            // the rope (Chapter VI): throw the hook, climb down (a loop), tug it loose; each ends on Stand, on walking off,
            // or (throw, tug) when its clip runs out
            if (lib.ContainsKey("Rope_Throw"))
            {
                foreach (var (state, clip, trig, loop, y) in new[] { ("RopeThrow", "Rope_Throw", "RopeThrow", false, 570), ("RopeClimb", "Rope_Climb", "RopeClimb", true, 620), ("RopeTug", "Rope_Tug", "RopeTug", false, 670) })
                {
                    var st = S(state, clip, 1100, y);
                    Any(st, trig, false, 0.12f);
                    T(st, idle, 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "Stand");
                    T(st, walk, 0.15f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                    if (!loop) T(st, idle, 0.15f, true, 0.95f);
                }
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

            AddCutsceneMoves(ac, lib);
        }

        // ------------------------------------------------------------------ the cutscene moves (2026-11-06)

        /// <summary>The Mixamo moves (<see cref="Player.CutsceneMoves"/>) as states of the same names, each fired by a
        /// trigger of its name, added to <paramref name="ac"/> beside what it has (any earlier copies are replaced).
        /// Gameplay never fires them. Downs hold on the ground until Revive; loops run until Stand (or walking off);
        /// everything else returns to the controller's default (idle) state.</summary>
        static void AddCutsceneMoves(AnimatorController ac, Dictionary<string, AnimationClip> lib)
        {
            // RemoveState and RemoveParameter record undo; over ~150 controllers the undo stack overflows and every
            // step crawls (2026-11-08: the editor hung for hours), so the stack is emptied before each controller
            Undo.ClearAll();
            var sm = ac.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions)
                if (t.destinationState != null && t.destinationState.name.StartsWith("Mx_")) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states) if (s.state.name.StartsWith("Mx_")) sm.RemoveState(s.state);
            foreach (var p in ac.parameters) if (p.name.StartsWith("Mx_")) ac.RemoveParameter(p);
            foreach (var n in Player.CutsceneMoves.All) ac.AddParameter(n, AnimatorControllerParameterType.Trigger);
            bool HasParam(string n) { foreach (var p in ac.parameters) if (p.name == n) return true; return false; }
            if (!HasParam("Stand")) ac.AddParameter("Stand", AnimatorControllerParameterType.Trigger);
            if (!HasParam("Revive")) ac.AddParameter("Revive", AnimatorControllerParameterType.Trigger);
            bool hasSpeed = HasParam("Speed");

            AnimatorState Named(string n) { foreach (var s in sm.states) if (s.state.name == n) return s.state; return null; }
            var idle = sm.defaultState ?? Named("Idle");
            var walk = Named("Walk");
            var sitUp = Named("SitUp") ?? idle;
            int row = 0;
            AnimatorState S(string n, float x)
            {
                var st = sm.AddState(n, new Vector3(x, 800 + 50 * row++, 0f));
                st.motion = lib.TryGetValue(n, out var c) ? c : idle.motion;
                st.writeDefaultValues = true;
                return st;
            }
            AnimatorStateTransition T(AnimatorState a, AnimatorState b, float dur, bool exit = false, float exitTime = 0.9f)
            {
                var t = a.AddTransition(b); t.hasExitTime = exit; t.exitTime = exitTime; t.duration = dur; return t;
            }
            void Any(AnimatorState b, float dur, bool self = false)
            {
                var t = sm.AddAnyStateTransition(b); t.hasExitTime = false; t.duration = dur; t.canTransitionToSelf = self;
                t.AddCondition(AnimatorConditionMode.If, 0f, b.name);
            }
            void Until(AnimatorState st, AnimatorState to, string trigger, bool walkOff)
            {
                T(st, to, 0.25f).AddCondition(AnimatorConditionMode.If, 0f, trigger);
                if (walkOff && walk != null && hasSpeed) T(st, walk, 0.2f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
            }

            // getting up first: the downs lead into them
            var upBack = S(Player.CutsceneMoves.GetUpBack, 1500); var upFront = S(Player.CutsceneMoves.GetUpFront, 1500);
            foreach (var up in new[] { upBack, upFront }) { Any(up, 0.15f); T(up, idle, 0.3f, true, 0.94f); }
            foreach (var n in Player.CutsceneMoves.Downs)
            {
                var st = S(n, 1300); Any(st, 0.1f);
                Until(st, System.Array.IndexOf(Player.CutsceneMoves.FaceDown, n) >= 0 ? upFront : upBack, "Revive", false);
            }
            foreach (var n in Player.CutsceneMoves.Lying)
            {
                var st = S(n, 1300); Any(st, 0.3f);
                Until(st, upBack, "Revive", false); Until(st, upBack, "Stand", false);
            }
            foreach (var n in Player.CutsceneMoves.Hits) { var st = S(n, 1700); Any(st, 0.05f, true); T(st, idle, 0.25f, true, 0.9f); }
            // kneeling
            var kneelUp = S(Player.CutsceneMoves.KneelUp, 1900); Any(kneelUp, 0.15f); T(kneelUp, idle, 0.25f, true, 0.94f);
            var kneelIdle = S(Player.CutsceneMoves.KneelIdle, 1900);
            var kneelDown = S(Player.CutsceneMoves.KneelDown, 1900); Any(kneelDown, 0.15f); T(kneelDown, kneelIdle, 0.2f, true, 0.95f);
            foreach (var n in Player.CutsceneMoves.Kneeling)
            {
                var st = n == Player.CutsceneMoves.KneelIdle ? kneelIdle : S(n, 1900);
                Any(st, 0.3f); Until(st, kneelUp, "Stand", false);
            }
            // seated: up the way the controller already gets up from a chair
            foreach (var n in Player.CutsceneMoves.Seated) { var st = S(n, 2100); Any(st, 0.3f); Until(st, sitUp, "Stand", true); }
            foreach (var n in Player.CutsceneMoves.StandingLoops) { var st = S(n, 2100); Any(st, 0.25f); Until(st, idle, "Stand", true); }
            foreach (var n in Player.CutsceneMoves.Gestures) { var st = S(n, 2300); Any(st, 0.2f); T(st, idle, 0.3f, true, 0.92f); }
            EditorUtility.SetDirty(ac);
        }

        /// <summary>The bodies left off the shared library: the Chapter IV crew (their own controllers, which gameplay
        /// relies on) and three Chapter V people whose rig was exported at a hundredth of the size. Each keeps its own
        /// states and moves; its clips are rebound to <see cref="RigName"/>, its prefab's rig root renamed to match, and
        /// it gets the cutscene moves.</summary>
        static readonly (string fbx, string controller, string prefab, bool small)[] Others =
        {
            ("Assets/_Game/Art/Chapter4/Ezra.fbx", "Assets/_Game/Art/Chapter4/Ezra.controller", VisualsDir + "/C4_Ezra.prefab", false),
            ("Assets/_Game/Art/Chapter4/BoneCorsair.fbx", "Assets/_Game/Art/Chapter4/BoneCorsair.controller", VisualsDir + "/C4_BoneCorsair.prefab", false),
            ("Assets/_Game/Art/Chapter4/BoneMusketeer.fbx", "Assets/_Game/Art/Chapter4/BoneMusketeer.controller", VisualsDir + "/C4_BoneMusketeer.prefab", false),
            ("Assets/_Game/Art/Chapter4/CaptainLich.fbx", "Assets/_Game/Art/Chapter4/CaptainLich.controller", VisualsDir + "/C4_CaptainLich.prefab", false),
            ("Assets/_Game/Art/Chapter4/PlankCorpse.fbx", "Assets/_Game/Art/Chapter4/PlankCorpse.controller", VisualsDir + "/C4_PlankCorpse.prefab", false),
            (ArtDir + "/V_kael.fbx", ArtDir + "/V_kael.controller", VisualsDir + "/V5_kael.prefab", true),
            (ArtDir + "/V_mira.fbx", ArtDir + "/V_mira.controller", VisualsDir + "/V5_mira.prefab", true),
            (ArtDir + "/V_ysolde.fbx", ArtDir + "/V_ysolde.controller", VisualsDir + "/V5_ysolde.prefab", true),
        };

        /// <summary>Everyone gets the cutscene moves: the clips rebuilt from V_kaykit_extra.fbx, every KayKit person's
        /// controller rebuilt (<see cref="UpgradeAll"/>), then <see cref="Others"/>.</summary>
        [MenuItem("Ashvale/Animation/Add the cutscene moves (Mixamo) to everyone")]
        public static void AddCutsceneMovesToEveryone()
        {
            Library(true); SmallLibrary(true);
            UpgradeAll();
            foreach (var o in Others) UpgradeOther(o.fbx, o.controller, o.prefab, o.small);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ the same, a few bodies per editor call

        /// <summary>Where <see cref="AddCutsceneMovesBatch"/> remembers what it has done (one item per line), so a stop
        /// or a crash carries on where it was. Delete it (or <see cref="ResetCutsceneMovesBatches"/>) to start over.</summary>
        const string BatchDoneFile = "Library/AshvaleCutsceneMovesDone.txt";
        const string BatchLibraryItem = "library";

        /// <summary>Everything <see cref="AddCutsceneMovesToEveryone"/> does, in order: "v:&lt;name&gt;" for each
        /// V_&lt;name&gt;.controller, then "o:&lt;n&gt;" for each of <see cref="Others"/>.</summary>
        static List<string> BatchItems()
        {
            var items = new List<string>();
            var names = new List<string>();
            foreach (var cp in Directory.GetFiles(ArtDir, "V_*.controller")) names.Add(Path.GetFileNameWithoutExtension(cp).Substring(2));
            names.Sort(System.StringComparer.Ordinal);
            foreach (var n in names) items.Add("v:" + n);
            for (int i = 0; i < Others.Length; i++) items.Add("o:" + i);
            return items;
        }

        static HashSet<string> BatchDone()
        {
            var done = new HashSet<string>();
            if (File.Exists(BatchDoneFile))
                foreach (var line in File.ReadAllLines(BatchDoneFile)) { var t = line.Trim(); if (t.Length > 0) done.Add(t.Split('\t')[0]); }
            return done;
        }

        /// <summary>The next <paramref name="size"/> bodies of <see cref="AddCutsceneMovesToEveryone"/> in one editor
        /// call (the whole run in one call held the editor for hours, 2026-11-08). The first call rebuilds the clip
        /// libraries first. Returns a one-line report; "all done" when nothing is left.
        /// (No StartAssetEditing: the shared clips made for the first body of a hips height must be loadable for the next.)</summary>
        public static string AddCutsceneMovesBatch(int size)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return "[Moves] not now: the editor is playing or compiling";
            var items = BatchItems();
            var done = BatchDone();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Undo.ClearAll();
            if (!done.Contains(BatchLibraryItem))
            {
                Library(true); SmallLibrary(true);
                AssetDatabase.SaveAssets();
                File.AppendAllText(BatchDoneFile, BatchLibraryItem + "\n");
                done.Add(BatchLibraryItem);
            }
            var todo = new List<string>();
            foreach (var it in items) if (!done.Contains(it)) todo.Add(it);
            int batches = Mathf.CeilToInt((float)items.Count / Mathf.Max(1, size));
            int batch = (items.Count - todo.Count) / Mathf.Max(1, size) + 1;
            int k = 0, skipped = 0, failed = 0;
            foreach (var it in todo)
            {
                if (k >= size) break;
                string result;
                try
                {
                    if (it.StartsWith("v:")) result = Upgrade(it.Substring(2), false) ? "upgraded" : "skipped";
                    else { var o = Others[int.Parse(it.Substring(2))]; UpgradeOther(o.fbx, o.controller, o.prefab, o.small); result = "upgraded"; }
                }
                catch (System.Exception e) { Debug.LogException(e); result = "failed: " + e.Message.Replace('\n', ' '); failed++; }
                if (result == "skipped") skipped++;
                AssetDatabase.SaveAssets();
                File.AppendAllText(BatchDoneFile, it + "\t" + result + "\n");
                k++;
            }
            Undo.ClearAll();
            int left = todo.Count - k;
            string report = left == 0 && k == 0 ? "[Moves] all done (" + items.Count + " items)"
                : "[Moves] batch " + batch + "/" + batches + " done (" + k + " items, " + skipped + " not KayKit, " + failed + " failed) in "
                  + sw.Elapsed.TotalSeconds.ToString("0.0") + " s; " + left + " left";
            Debug.Log(report);
            return report;
        }

        [MenuItem("Ashvale/Animation/Cutscene moves: next batch of 10")]
        static void AddCutsceneMovesNextBatch() => AddCutsceneMovesBatch(10);

        [MenuItem("Ashvale/Animation/Cutscene moves: start the batches over")]
        public static void ResetCutsceneMovesBatches() { if (File.Exists(BatchDoneFile)) File.Delete(BatchDoneFile); Debug.Log("[Moves] batches start over"); }

        /// <summary>Only the bodies on their own controllers (<see cref="Others"/>): the shared moves and the cutscene moves.</summary>
        [MenuItem("Ashvale/Animation/Give the shared moves to the Chapter IV crew, Kael, Mira and Ysolde")]
        public static void UpgradeOthers()
        {
            foreach (var o in Others) UpgradeOther(o.fbx, o.controller, o.prefab, o.small);
            AssetDatabase.SaveAssets();
        }

        static void UpgradeOther(string fbx, string cp, string prefabPath, bool small)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
            if (model == null || ac == null || AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null) { Debug.LogWarning("[KayKit animations] missing " + fbx); return; }
            Transform rig = RigRoot(model.transform);
            if (rig == null) { Debug.LogWarning("[KayKit animations] no KayKit rig in " + fbx); return; }
            // its own moves, rebound to the common rig name (once: a rebound clip is already in Own/)
            string ownDir = LibDir + "/Own"; Directory.CreateDirectory(ownDir);
            string prefix = Path.GetFileNameWithoutExtension(fbx);
            foreach (var s in ac.layers[0].stateMachine.states)
            {
                if (!(s.state.motion is AnimationClip c) || AssetDatabase.GetAssetPath(c).StartsWith(LibDir)) continue;
                string n = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;
                string path = ownDir + "/" + prefix + "_" + n + ".anim";
                var have = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (have == null) { have = Rebind(c, rig.name); have.name = prefix + "_" + n; AssetDatabase.CreateAsset(have, path); }
                s.state.motion = have;
            }
            var lib = small ? SmallLibrary() : Library();
            AddSharedMoves(ac, lib);
            AddCutsceneMoves(ac, lib);
            FitRig(prefabPath, rig.name, null, Vector3.zero);
        }

        /// <summary>The shared KayKit moves a body on its own controller lacks (2026-11-04, backlog 52): each added only
        /// when the controller has no trigger of that name, as <see cref="Build"/> wires it, beside the body's own states
        /// (its Idle, Walk, Attack and Die stay as gameplay knows them). Earlier copies are replaced.</summary>
        static void AddSharedMoves(AnimatorController ac, Dictionary<string, AnimationClip> lib)
        {
            // RemoveState and RemoveParameter record undo; over ~150 controllers the undo stack overflows and every
            // step crawls (2026-11-08: the editor hung for hours), so the stack is emptied before each controller
            Undo.ClearAll();
            var sm = ac.layers[0].stateMachine;
            const string Tag = "Shared ";
            foreach (var t in sm.anyStateTransitions) if (t.destinationState != null && t.destinationState.name.StartsWith(Tag)) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states) if (s.state.name.StartsWith(Tag)) sm.RemoveState(s.state);
            // a trigger an earlier run added goes too, unless the body's own states use it (so a second run rebuilds the same)
            bool UsedByOwn(string n)
            {
                foreach (var t in sm.anyStateTransitions) foreach (var c in t.conditions) if (c.parameter == n) return true;
                foreach (var s in sm.states) foreach (var t in s.state.transitions) foreach (var c in t.conditions) if (c.parameter == n) return true;
                return false;
            }
            foreach (var n in new[] { "Cheer", "Hit", "Cast", "CastLong", "UseItem", "PickUp", "Dodge", "Chop", "RopeThrow", "RopeClimb", "RopeTug", "Sit", "SitFloor", "DieB", "LieDown" })
                foreach (var p in ac.parameters) if (p.name == n && !UsedByOwn(n)) { ac.RemoveParameter(p); break; }
            bool Has(string n) { foreach (var p in ac.parameters) if (p.name == n) return true; return false; }
            AnimatorState Named(string n) { foreach (var s in sm.states) if (s.state.name == n) return s.state; return null; }
            var idle = sm.defaultState ?? Named("Idle");
            var walk = Named("Walk");
            if (idle == null) return;
            bool hasSpeed = Has("Speed");
            var added = new HashSet<string>();
            void Param(string n) { if (!Has(n)) { ac.AddParameter(n, AnimatorControllerParameterType.Trigger); added.Add(n); } }
            int row = 0;
            AnimatorState S(string n, string clip) { var st = sm.AddState(Tag + n, new Vector3(1600, -300 + 50 * row++, 0f)); st.motion = lib.TryGetValue(clip, out var c) ? c : idle.motion; st.writeDefaultValues = true; return st; }
            AnimatorStateTransition T(AnimatorState a, AnimatorState b, float dur, bool exit = false, float exitTime = 0.9f) { var t = a.AddTransition(b); t.hasExitTime = exit; t.exitTime = exitTime; t.duration = dur; return t; }
            void Any(AnimatorState b, string trigger, bool self = false, float dur = 0.08f) { var t = sm.AddAnyStateTransition(b); t.hasExitTime = false; t.duration = dur; t.canTransitionToSelf = self; t.AddCondition(AnimatorConditionMode.If, 0f, trigger); }
            void OffWalking(AnimatorState st) { if (walk != null && hasSpeed) T(st, walk, 0.15f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed"); }
            foreach (var p in new[] { "Stand", "Revive" }) Param(p);

            // one-off moves, back to standing when done
            foreach (var (trig, clip, self) in new[] { ("Cheer", "Cheer", false), ("Hit", "Hit_A", true), ("Cast", "Spellcast_Shoot", false), ("CastLong", "Spellcast_Long", false),
                                                     ("UseItem", "Use_Item", false), ("PickUp", "PickUp", false), ("Dodge", "Dodge_Backward", false), ("Chop", "1H_Melee_Attack_Chop", true) })
            {
                if (Has(trig)) continue;
                Param(trig);
                var st = S(trig, clip); Any(st, trig, self); T(st, idle, 0.12f, true, 0.92f);
            }
            // the rope (Chapter VI)
            if (lib.ContainsKey("Rope_Throw"))
                foreach (var (trig, clip, loop) in new[] { ("RopeThrow", "Rope_Throw", false), ("RopeClimb", "Rope_Climb", true), ("RopeTug", "Rope_Tug", false) })
                {
                    if (Has(trig)) continue;
                    Param(trig);
                    var st = S(trig, clip); Any(st, trig, false, 0.12f);
                    T(st, idle, 0.15f).AddCondition(AnimatorConditionMode.If, 0f, "Stand"); OffWalking(st);
                    if (!loop) T(st, idle, 0.15f, true, 0.95f);
                }
            // sitting on a chair and on the floor: down, sit, up (Stand, or walking off)
            foreach (var (trig, down, sitClip, up) in new[] { ("Sit", "Sit_Chair_Down", "Sit_Chair_Idle", "Sit_Chair_StandUp"), ("SitFloor", "Sit_Floor_Down", "Sit_Floor_Idle", "Sit_Floor_StandUp") })
            {
                if (Has(trig)) continue;
                Param(trig);
                var d = S(trig + "Down", down); var s = S(trig, sitClip); var u = S(trig + "Up", up);
                Any(d, trig, false, 0.15f); T(d, s, 0.1f, true, 0.95f);
                T(s, u, 0.12f).AddCondition(AnimatorConditionMode.If, 0f, "Stand");
                if (walk != null && hasSpeed) T(s, u, 0.12f).AddCondition(AnimatorConditionMode.Greater, 0.3f, "Speed");
                T(u, idle, 0.15f, true, 0.9f);
            }
            // going down forward, or lying down; Revive gets up off the ground
            AnimatorState getUp = null;
            AnimatorState GetUp() { if (getUp == null) { getUp = S("GetUp", "Lie_StandUp"); T(getUp, idle, 0.2f, true, 0.92f); } return getUp; }
            if (!Has("DieB")) { Param("DieB"); var dieB = S("DieB", "Death_B"); Any(dieB, "DieB"); T(dieB, GetUp(), 0.3f).AddCondition(AnimatorConditionMode.If, 0f, "Revive"); }
            if (!Has("LieDown"))
            {
                Param("LieDown");
                var ld = S("LieDown", "Lie_Down"); var lie = S("Lie", "Lie_Idle");
                Any(ld, "LieDown", false, 0.2f); T(ld, lie, 0.15f, true, 0.95f);
                foreach (var st in new[] { ld, lie }) { T(st, GetUp(), 0.3f).AddCondition(AnimatorConditionMode.If, 0f, "Revive"); T(st, GetUp(), 0.3f).AddCondition(AnimatorConditionMode.If, 0f, "Stand"); }
            }
            EditorUtility.SetDirty(ac);
            if (added.Count > 0) Debug.Log("[KayKit animations] " + ac.name + ": shared moves added: " + string.Join(", ", added));
        }
    }
}
