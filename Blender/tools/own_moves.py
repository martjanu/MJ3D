# The game's own cutscene moves (2026-11-08, backlog 49): keyframed on the KayKit rig for what neither KayKit nor the
# Mixamo set has a move for. Each starts from KayKit's Idle (so the body breathes as everyone else does), turns the
# body where the move needs it (a lean, a bowed head, a swimmer's body flat in the water, kicking legs) and puts both
# hands where they belong with a two-bone reach (shoulder, elbow, hand) solved per frame against targets held in the
# chest's space, so they go with the body.
#   Mx_TakeHand     holding someone's hand at his side (a loop)
#   Mx_Hug          arms round someone in front, the head on a shoulder (a loop)
#   Mx_HoldBehind   arms locked round someone from behind, leaning in (a loop)
#   Mx_HandOverEye  a hand pressed over the left eye, the head bowed (a loop)
#   Mx_CloakOff     both hands to the clasp at the throat, then the cloak flung off behind (one move)
#   Mx_Fish         both hands on a rod held out in front, a slow bob, a tug now and then (a loop)
#   Mx_Carry        carrying something in both arms in front (a loop)
#   Mx_Swim         flat in the water, a breaststroke and a kick (a loop)
#   Mx_ClimbUp      climbing a wall or a ladder: hand over hand, knee after knee (a loop)
# Kneeling (Mx_Kneel*), weeping (Mx_Cry), pulling on a rope (Rope_Tug) and climbing down (Rope_Climb) are already in the
# set. mixamo_retarget.py adds these actions to V_kaykit_extra.fbx beside the Mixamo ones (`build(k)`).
# Previews alone:  blender -b --python own_moves.py -- preview
import bpy, math, os, sys
from mathutils import Matrix, Quaternion, Vector, Euler

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
KAYKIT = ROOT + r"\MJ3D\Assets\_Game\Art\Chapter5\V_c1_elin.fbx"
PREV = ROOT + r"\Blender\previews"
FPS = 30

def V(x, y, z): return Vector((x, y, z))
def rotx(d): return Quaternion((1, 0, 0), math.radians(d))
def roty(d): return Quaternion((0, 1, 0), math.radians(d))
def rotz(d): return Quaternion((0, 0, 1), math.radians(d))
def wave(t, period, amp, phase=0.0): return amp * math.sin(2 * math.pi * (t / period + phase))

# Each move: frames; body(t) -> {bone: local rotation added on top of Idle} (and "hips_lift"); hands(t) -> {"l"/"r": (target
# in rest world space, as if the body stood in rest, elbow pole direction)} or None for a hand left as in Idle.
# Rest (V_c1_elin = V_hero): shoulders at x ±0.21, z 1.11; the arms 0.69 long; the head's front at y -0.52, eyes z 1.62;
# the chest's front at y -0.37. Front is -Y.
def take_hand(t):
    return dict(body={"head": rotz(8)}, hands={"r": (V(-0.42, -0.28, 0.72 + wave(t, 2.0, 0.01)), V(0.3, 0.6, -0.3))})

def hug(t):
    s = wave(t, 2.0, 0.015)
    return dict(body={"spine": rotx(-8), "chest": rotx(-4), "head": rotx(-6) @ rotz(14)},
                hands={"l": (V(0.16, -0.66, 0.98 + s), V(0.5, 0.2, -0.4)), "r": (V(-0.18, -0.64, 0.96 + s), V(-0.5, 0.2, -0.4))})

def hold_behind(t):
    s = wave(t, 1.6, 0.012)
    return dict(body={"spine": rotx(-12), "chest": rotx(-6), "head": rotx(-10)},
                hands={"l": (V(-0.1, -0.68, 0.94 + s), V(0.6, 0.1, -0.3)), "r": (V(0.12, -0.66, 0.98 + s), V(-0.6, 0.1, -0.3))})

def hand_over_eye(t):
    return dict(body={"head": rotx(-14) @ roty(-6), "chest": rotx(-5)},
                hands={"l": (V(0.2, -0.56, 1.62 + wave(t, 2.4, 0.01)), V(0.5, 0.1, -0.6))})

def cloak_off(t):
    # 0–0.6 s up to the clasp, 0.6–0.9 s it gives, 0.9–1.5 s flung off behind, then down to the sides
    def lerp(a, b, k): k = max(0.0, min(1.0, k)); k = k * k * (3 - 2 * k); return a + (b - a) * k
    clasp = {"l": V(0.06, -0.42, 1.28), "r": V(-0.06, -0.42, 1.28)}
    flung = {"l": V(0.62, 0.36, 1.18), "r": V(-0.62, 0.36, 1.18)}
    rest = {"l": V(0.42, -0.08, 0.66), "r": V(-0.42, -0.08, 0.66)}
    out = {}
    for s in ("l", "r"):
        sign = 1 if s == "l" else -1
        if t < 0.6: p = lerp(rest[s], clasp[s], t / 0.6)
        elif t < 0.9: p = clasp[s] + V(0, 0, wave(t, 0.3, 0.01))
        elif t < 1.5: p = lerp(clasp[s], flung[s], (t - 0.9) / 0.6)
        else: p = lerp(flung[s], rest[s], (t - 1.5) / 0.6)
        out[s] = (p, V(sign * 0.6, 0.3, -0.5))
    lean = -6 if t < 0.9 else lerp(-6, 8, (t - 0.9) / 0.5) if t < 1.5 else lerp(8, 0, (t - 1.5) / 0.6)
    return dict(body={"chest": rotx(lean), "head": rotx(-8 if t < 0.9 else 0)}, hands=out)

def fish(t):
    tug = max(0.0, math.sin(2 * math.pi * (t - 1.6) / 1.0)) if 1.6 < t < 2.1 else 0.0
    bob = wave(t, 2.0, 0.015) + tug * 0.12
    return dict(body={"chest": rotx(-3 + tug * 6), "head": rotx(-6)},
                hands={"r": (V(-0.1, -0.5, 0.98 + bob), V(-0.6, 0.3, -0.4)), "l": (V(0.04, -0.58, 1.06 + bob), V(0.6, 0.3, -0.4))})

def carry(t):
    s = wave(t, 2.0, 0.01)
    return dict(body={"spine": rotx(4), "head": rotx(-4)},
                hands={"l": (V(0.24, -0.52, 0.86 + s), V(0.5, 0.4, -0.3)), "r": (V(-0.24, -0.52, 0.86 + s), V(-0.5, 0.4, -0.3))})

def swim(t):
    # breaststroke over 1.6 s: the hands go forward together, sweep out and back to the chest; the legs kick in turn
    ph = (t % 1.6) / 1.6
    reach = math.sin(math.pi * min(1.0, ph / 0.5)) if ph < 0.5 else 0.0
    sweep = math.sin(math.pi * (ph - 0.5) / 0.5) if ph >= 0.5 else 0.0
    out = {}
    for s in ("l", "r"):
        sign = 1 if s == "l" else -1
        p = V(sign * (0.12 + 0.45 * sweep), -0.38 - 0.4 * reach + 0.25 * sweep, 1.38 + 0.12 * reach - 0.18 * sweep)
        out[s] = (p, V(sign * 0.7, 0.2, -0.3))
    kick = wave(t, 0.8, 22)
    return dict(body={"hips": rotx(72), "head": rotx(-70), "upperleg.l": rotx(kick), "upperleg.r": rotx(-kick),
                      "lowerleg.l": rotx(-15 - abs(kick) * 0.5), "lowerleg.r": rotx(-15 - abs(kick) * 0.5)}, hips_lift=0.6, hands=out)

def climb_up(t):
    # hand over hand on a wall in front, 1.2 s a cycle; the knee on the same side comes up with the other hand
    ph = (t % 1.2) / 1.2
    up_l = 0.5 + 0.5 * math.cos(2 * math.pi * ph); up_r = 1 - up_l
    out = {"l": (V(0.5, -0.36, 1.3 + 0.38 * up_l), V(0.6, 0.4, -0.2)), "r": (V(-0.5, -0.36, 1.3 + 0.38 * up_r), V(-0.6, 0.4, -0.2))}
    return dict(body={"upperleg.l": rotx(-60 * up_r), "lowerleg.l": rotx(70 * up_r), "upperleg.r": rotx(-60 * up_l), "lowerleg.r": rotx(70 * up_l),
                      "chest": rotx(-6), "head": rotx(16)}, hands=out)

MOVES = [("Mx_TakeHand", 60, take_hand), ("Mx_Hug", 60, hug), ("Mx_HoldBehind", 48, hold_behind), ("Mx_HandOverEye", 72, hand_over_eye),
         ("Mx_CloakOff", 66, cloak_off), ("Mx_Fish", 75, fish), ("Mx_Carry", 60, carry), ("Mx_Swim", 48, swim), ("Mx_ClimbUp", 36, climb_up)]

# ---------------------------------------------------------------- the solver

ORDER = ["root", "hips", "spine", "chest", "head", "upperarm.l", "lowerarm.l", "wrist.l", "hand.l", "handslot.l",
         "upperarm.r", "lowerarm.r", "wrist.r", "hand.r", "handslot.r",
         "upperleg.l", "lowerleg.l", "foot.l", "toes.l", "upperleg.r", "lowerleg.r", "foot.r", "toes.r"]

def aim(world, head, target):
    """the bone's world matrix turned so its Y axis points from head at target, its head at head"""
    q = world.to_quaternion()
    y = q @ V(0, 1, 0)
    d = (target - head).normalized()
    return Matrix.LocRotScale(head, y.rotation_difference(d) @ q, None)

def two_bone(S, T, L1, L2, pole):
    """the elbow for a shoulder S reaching for T, bending toward pole"""
    d = T - S; dist = min(d.length, (L1 + L2) * 0.999); dn = d.normalized()
    a = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist)
    h = math.sqrt(max(0.0, L1 * L1 - a * a))
    p = (pole - dn * pole.dot(dn)).normalized() if (pole - dn * pole.dot(dn)).length > 1e-5 else V(0, 0, -1)
    return S + dn * a + p * h, S + dn * dist

def find_idle(k):
    for a in bpy.data.actions:
        if a.name.endswith("Idle") or a.name.endswith("|Idle"): return a
    return None

def build_one(k, idle, name, frames, fn):
    kw = k.matrix_world
    pbs = k.pose.bones
    rest = {b.name: kw @ b.matrix_local for b in k.data.bones}
    chest_rest = rest["chest"]
    L = {s: ((rest["lowerarm." + s].translation - rest["upperarm." + s].translation).length,
             (rest["hand." + s].translation - rest["lowerarm." + s].translation).length + 0.06) for s in ("l", "r")}
    idle_len = max(1, int(idle.frame_range[1]))
    sc = bpy.context.scene
    poses = []
    for f in range(frames):
        t = f / FPS
        k.animation_data.action = idle
        sc.frame_set(f % idle_len)
        spec = fn(t)
        for bn, dq in spec.get("body", {}).items():
            pb = pbs[bn]; pb.rotation_mode = 'QUATERNION'
            pb.rotation_quaternion = pb.rotation_quaternion @ dq
        if spec.get("hips_lift"): pbs["hips"].location = pbs["hips"].location + V(0, spec["hips_lift"], 0)
        bpy.context.view_layer.update()
        chest_now = kw @ pbs["chest"].matrix
        for s, (target, pole) in spec.get("hands", {}).items():
            T = chest_now @ (chest_rest.inverted() @ target)
            P = (chest_now.to_quaternion() @ chest_rest.to_quaternion().inverted()) @ pole
            up, lo = pbs["upperarm." + s], pbs["lowerarm." + s]
            S = (kw @ up.matrix).translation
            E, T2 = two_bone(S, T, L[s][0], L[s][1], P)
            up.matrix = kw.inverted() @ aim(kw @ up.matrix, S, E)
            bpy.context.view_layer.update()
            lo.matrix = kw.inverted() @ aim(kw @ lo.matrix, E, T2)
            bpy.context.view_layer.update()
        poses.append({n: (pbs[n].matrix.copy()) for n in ORDER if n in pbs})
    act = bpy.data.actions.new(name)
    k.animation_data.action = act
    for f, pose in enumerate(poses):
        for n in ORDER:
            if n not in pose: continue
            pb = pbs[n]; pb.rotation_mode = 'QUATERNION'
            pb.matrix = pose[n]
            bpy.context.view_layer.update()
            pb.keyframe_insert("rotation_quaternion", frame=f)
            if n == "hips": pb.keyframe_insert("location", frame=f)
    act.use_fake_user = True
    for pb in pbs: pb.matrix_basis = Matrix()
    return act

def build(k):
    """every own move as an action on k (the KayKit rig, its Idle among the actions); returns them"""
    idle = find_idle(k)
    if idle is None: raise RuntimeError("no Idle action on the KayKit rig")
    k.animation_data_create()
    made = [build_one(k, idle, n, fr, fn) for n, fr, fn in MOVES]
    return made

# ---------------------------------------------------------------- previews

def preview():
    """each move on V_c1_elin, a strip of frames: Blender/previews/own_moves.png, and a 3x3 video own_moves.mp4"""
    import subprocess
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=KAYKIT.replace("V_c1_elin", "V_hero"))
    k = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
    for o in list(bpy.data.objects):
        if o.parent == k and o.type == 'MESH' and "Knife" in o.name: bpy.data.objects.remove(o, do_unlink=True)
    img = bpy.data.images.load(os.path.join(ROOT, "Blender", "vellmark", "tex", "hero.png"))
    for o in bpy.data.objects:
        if o.parent == k and o.type == 'MESH':
            for sl in o.material_slots:
                if sl.material and sl.material.use_nodes:
                    for nd in sl.material.node_tree.nodes:
                        if nd.type == 'TEX_IMAGE': nd.image = img
    made = build(k)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = 360, 360
    if sc.world is None: sc.world = bpy.data.worlds.new("W")
    sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.58, 0.62, 1)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 40
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN')); sun.data.energy = 3; sc.collection.objects.link(sun); sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    tmp = os.path.join(PREV, "_own"); os.makedirs(tmp, exist_ok=True)
    for a in made:
        k.animation_data.action = a
        n = a.name
        look = V(0, 0, 0.9)
        pos = V(2.6, -4.2, 1.6) if n != "Mx_Swim" else V(3.2, -3.0, 2.4)
        cam.location = pos; cam.rotation_euler = (look - pos).to_track_quat('-Z', 'Y').to_euler()
        for f in range(0, int(a.frame_range[1]) + 1, 2):
            sc.frame_set(f)
            sc.render.filepath = os.path.join(tmp, "%s_%03d.png" % (n, f // 2))
            bpy.ops.render.render(write_still=True)
    print("PREVIEW", tmp)

if __name__ == "__main__" and "--" in sys.argv and "preview" in sys.argv[sys.argv.index("--"):]:
    preview()
