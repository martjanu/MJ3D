# Mixamo clips onto the KayKit rig (2026-11-06, Chapter VI's rope: throwing the hook, climbing down, tugging it loose).
# The game's people share one clip library made from V_c1_elin's KayKit rig (Editor/KayKitAnimations); a Mixamo clip
# has its own skeleton, so each mapped bone is given the same change from its rest pose, in world space, as its Mixamo
# bone has (the shoulders and the extra spine bones fold into the bones below them), and the hips move by the same
# amount scaled to the KayKit legs (or not at all, for a clip the game moves the body through itself).
# The result is V_c1_elin_Rig with the new actions only, exported like the rest (export_v.py's settings) to
# Art/Animations/KayKit/Source/V_kaykit_extra.fbx; KayKitAnimations turns them into library clips.
# Run headless:  blender -b --python mixamo_retarget.py -- <mixamo dir>
import bpy, math, os, sys
from mathutils import Matrix, Quaternion, Vector

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
KAYKIT = ROOT + r"\MJ3D\Assets\_Game\Art\Chapter5\V_c1_elin.fbx"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Animations\KayKit\Source\V_kaykit_extra.fbx"

# the clips: Mixamo file, the action's name in the game, whether the hips may travel
CLIPS = [("Throwing.fbx", "Rope_Throw", True), ("Climbing Down Wall.fbx", "Rope_Climb", False), ("Pulling A Rope.fbx", "Rope_Tug", True)]
# the cutscene moves (2026-11-06): every Ashvale_Mixamo/Mx_<name>.fbx under the Mixamo folder becomes the action Mx_<name>,
# hips free (deaths, falls and getting up carry the body down and back)
CUTSCENE_DIR = "Ashvale_Mixamo"


def all_clips(mixamo_dir):
    clips = list(CLIPS)
    d = os.path.join(mixamo_dir, CUTSCENE_DIR)
    if os.path.isdir(d):
        for f in sorted(os.listdir(d)):
            if f.startswith("Mx_") and f.lower().endswith(".fbx"):
                clips.append((os.path.join(CUTSCENE_DIR, f), f[:-4], True))
    return clips

# KayKit bone <- Mixamo bone, parents first
MAP = [("hips", "Hips"), ("spine", "Spine1"), ("chest", "Spine2"), ("head", "Head"),
       ("upperarm.l", "LeftArm"), ("lowerarm.l", "LeftForeArm"), ("wrist.l", "LeftHand"),
       ("upperarm.r", "RightArm"), ("lowerarm.r", "RightForeArm"), ("wrist.r", "RightHand"),
       ("upperleg.l", "LeftUpLeg"), ("lowerleg.l", "LeftLeg"), ("foot.l", "LeftFoot"), ("toes.l", "LeftToeBase"),
       ("upperleg.r", "RightUpLeg"), ("lowerleg.r", "RightLeg"), ("foot.r", "RightFoot"), ("toes.r", "RightToeBase")]


def arm_named(prefix_bone):
    for o in bpy.data.objects:
        if o.type == 'ARMATURE' and prefix_bone in o.data.bones: return o
    return None


# part of a Mixamo clip only (frames from its start): the get-ups lie still for seconds, then hold a boxer's guard
TRIM = {"Mx_GetUpBack": (120, 192), "Mx_GetUpFront": (54, 182)}
# the KayKit head is far bigger than a Mixamo one: a hand at the face, the brow or the chin (a salute, crying, a
# boxer's guard) ends up inside it. Each frame, an arm whose hand or forearm is inside the head (the head mesh's box,
# rounded: a superellipsoid, grown by the fist's thickness) swings at the shoulder, a few degrees at a time, until they
# rest on its surface.
HEAD_MARGIN = 1.18
HEAD_ROUND = 4.0   # 2 is an ellipsoid; higher is boxier, like the KayKit heads
# arms that reach too low on the short chibi arms: the upper arm turned once (the same turn, relative to the chest, on
# every frame, so the motion is kept) so the wrist goes where it should, in the head's rest space in units of its
# half-sizes (x: the body's left, y: up, z: forward). A wave beside the head, not at the mouth.
ARM_LIFT = {"Mx_Wave": [("r", (-1.45, 0.45, 0.35))]}


def head_shape(k):
    """The head mesh's box in the head bone's rest space: its centre and half-sizes."""
    inv = (k.matrix_world @ k.data.bones["head"].matrix_local).inverted()
    lo, hi = Vector((1e9, 1e9, 1e9)), Vector((-1e9, -1e9, -1e9))
    for o in bpy.data.objects:
        if o.type != 'MESH' or o.parent != k or "head" not in o.vertex_groups: continue
        gi = o.vertex_groups["head"].index
        for v in o.data.vertices:
            if max((g.weight for g in v.groups if g.group == gi), default=0.0) < 0.5: continue
            p = inv @ (o.matrix_world @ v.co)
            lo = Vector(map(min, lo, p)); hi = Vector(map(max, hi, p))
    return (lo + hi) * 0.5, (hi - lo) * 0.5


def turn_about(k, pb, pivot, q):
    """Turn a pose bone (and so its children) by world rotation q about the world point pivot."""
    kw = k.matrix_world
    turn = Matrix.Translation(pivot) @ q.to_matrix().to_4x4() @ Matrix.Translation(-pivot)
    pb.matrix = kw.inverted() @ (turn @ (kw @ pb.matrix))
    bpy.context.view_layer.update()


def arm_lifts(k, shape, name):
    """The chest-relative turns of ARM_LIFT for this clip, measured on its current (first) frame."""
    kw = k.matrix_world
    c, r = shape
    hm = kw @ k.pose.bones["head"].matrix
    chest = (kw @ k.pose.bones["chest"].matrix).to_quaternion()
    lifts = []
    for side, goal in ARM_LIFT.get(name, []):
        ua, wr = k.pose.bones["upperarm." + side], k.pose.bones["wrist." + side]
        sh = kw @ ua.head
        want = hm @ (c + Vector((goal[0] * r.x, goal[1] * r.y, goal[2] * r.z)))
        q = ((kw @ wr.head) - sh).rotation_difference(want - sh)
        lifts.append((side, chest.inverted() @ q @ chest))
    return lifts


def apply_lifts(k, lifts):
    kw = k.matrix_world
    chest = (kw @ k.pose.bones["chest"].matrix).to_quaternion()
    for side, local in lifts:
        ua = k.pose.bones["upperarm." + side]
        turn_about(k, ua, kw @ ua.head, chest @ local @ chest.inverted())


def keep_hands_out(k, shape, frame):
    kw = k.matrix_world
    c, r = shape
    hm = kw @ k.pose.bones["head"].matrix
    hinv, centre = hm.inverted(), hm @ c

    def depth(p):   # under 1: inside the rounded box
        q = hinv @ p - c
        return (abs(q.x / r.x) ** HEAD_ROUND + abs(q.y / r.y) ** HEAD_ROUND + abs(q.z / r.z) ** HEAD_ROUND) ** (1.0 / HEAD_ROUND)

    for side in ("l", "r"):
        ua, la, wr = (k.pose.bones[b + "." + side] for b in ("upperarm", "lowerarm", "wrist"))
        hand = k.pose.bones.get("hand." + side)
        for _ in range(70):
            probes = [kw @ wr.head, kw @ wr.tail, kw @ ((la.head + la.tail) * 0.5), kw @ la.tail]
            if hand is not None: probes += [kw @ hand.head, kw @ hand.tail]
            p = min(probes, key=depth)
            if depth(p) >= HEAD_MARGIN: break
            sh = kw @ ua.head
            axis = (p - sh).cross((p - centre).normalized())
            if axis.length < 1e-6: axis = (p - sh).cross(Vector((0.0, 0.0, 1.0)))
            turn_about(k, ua, sh, Quaternion(axis.normalized(), math.radians(2.0)))
        # keyed every frame (the lift may have turned it too), so no frame keeps a stale key
        ua.keyframe_insert("rotation_quaternion", frame=frame)


def retarget(k, m, name, travel, shape=None):
    src = m.animation_data.action
    f0, f1 = int(src.frame_range[0]), int(src.frame_range[1])
    if name in TRIM: f0, f1 = f0 + TRIM[name][0], min(f1, f0 + TRIM[name][1])
    act = bpy.data.actions.new(name)
    k.animation_data_create(); k.animation_data.action = act
    for pb in k.pose.bones: pb.rotation_mode = 'QUATERNION'
    sc = bpy.context.scene
    mw, kw = m.matrix_world, k.matrix_world
    rest_src = {b: (mw @ m.data.bones["mixamorig:" + b].matrix_local) for _, b in MAP}
    rest_tgt = {t: (kw @ k.data.bones[t].matrix_local) for t, _ in MAP}
    hips_ratio = rest_tgt["hips"].translation.z / max(0.001, rest_src["Hips"].translation.z)
    for f in range(f0, f1 + 1):
        sc.frame_set(f)
        for t, s in MAP:
            spb = m.pose.bones["mixamorig:" + s]
            src_world = mw @ spb.matrix
            delta = src_world.to_quaternion() @ rest_src[s].to_quaternion().inverted()
            want = delta @ rest_tgt[t].to_quaternion()
            pos = rest_tgt[t].translation.copy()
            if t == "hips" and travel: pos = pos + (src_world.translation - rest_src[s].translation) * hips_ratio
            tpb = k.pose.bones[t]
            if t != "hips": pos = (kw @ tpb.matrix).translation   # the bone stays where its parent puts it
            tpb.matrix = kw.inverted() @ Matrix.LocRotScale(pos, want, None)
            bpy.context.view_layer.update()
            tpb.keyframe_insert("rotation_quaternion", frame=f - f0)
            if t == "hips": tpb.keyframe_insert("location", frame=f - f0)
        if shape is not None:
            if f == f0: lifts = arm_lifts(k, shape, name)
            apply_lifts(k, lifts)
            keep_hands_out(k, shape, f - f0)
    return act


def main(mixamo_dir):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=KAYKIT)
    k = arm_named("hips")
    # the source's own 76 go (the library has them already), all but Idle: the game's own moves start from it
    idle = next((a for a in bpy.data.actions if a.name.endswith("Idle")), None)
    for a in list(bpy.data.actions):
        if a != idle: bpy.data.actions.remove(a)
    made = []
    shape = head_shape(k)
    print("HEAD", tuple(round(x, 3) for x in shape[0]), tuple(round(x, 3) for x in shape[1]))
    for file, name, travel in all_clips(mixamo_dir):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(mixamo_dir, file))
        m = arm_named("mixamorig:Hips")
        made.append(retarget(k, m, name, travel, shape if name.startswith("Mx_") else None))   # the rope clips stay as approved
        for o in set(bpy.data.objects) - before: bpy.data.objects.remove(o, do_unlink=True)
        for a in list(bpy.data.actions):
            if a not in made and a != idle: bpy.data.actions.remove(a)
        for pb in k.pose.bones: pb.matrix_basis = Matrix()
    # the game's own moves (own_moves.py, 2026-11-08): keyframed from Idle on this rig
    exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "own_moves.py")).read().split("# ---------------------------------------------------------------- previews")[0], globals())
    made.extend(build(k))
    if idle is not None: bpy.data.actions.remove(idle)
    for a in made: a.use_fake_user = True
    k.animation_data.action = made[0]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    k.select_set(True); bpy.context.view_layer.objects.active = k
    for o in bpy.data.objects:
        if o.type == 'MESH' and o.parent == k: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, object_types={'ARMATURE', 'MESH'}, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', bake_space_transform=False, use_mesh_modifiers=True, mesh_smooth_type='FACE',
                             add_leaf_bones=False, primary_bone_axis='Y', secondary_bone_axis='X', bake_anim=True,
                             bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True)
    print("RETARGET done", [(a.name, int(a.frame_range[1])) for a in made], OUT)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    main(args[0] if args else os.path.join(os.path.expanduser("~"), "Downloads"))
