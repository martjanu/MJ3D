# The ghost galleon's Sea Chapel statues (2026-10-28; the user asked for them on 2026-10-24, "later"): the four of the
# old watch, weathered grey stone sailors on plinths, replacing ChapelStage's capsule figures. Each statue's origin is
# the middle of its plinth on the floor; it faces the front (-Y in Blender = +Z in Unity: toward the compass at facing 0).
# The same footprint as before: plinth 1.3 x 1.3 x 0.6 m, the figure about 2.2 m on top.
#   CS_Lookout   spyglass to his eye, the other hand shading the brow, a knitted cap
#   CS_Gunner    the linstock planted beside him, its match-cord coiled at the fork, a tricorn
#   CS_Helmsman  both hands on a ship's wheel on its post, a captain's coat and a beard
#   CS_Chaplain  a long hooded robe, an open book held in both hands, head bowed
# Lichen grows on the tops (rays down, like the Hollow's moss). Low-poly, flat shaded.
# Run in Blender: exec(open(path).read()); build_all(); export_all(folder)
import bpy, bmesh, math, random, os
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools"
_he = {}
exec(open(os.path.join(_here, "hollow_entrance.py")).read(), _he)
P, mat = _he["P"], _he["mat"]

def mats():
    return {"stone": mat("CS_Stone", (0.34, 0.34, 0.32)), "plinth": mat("CS_Plinth", (0.27, 0.26, 0.25)),
            "lichen": mat("CS_Lichen", (0.22, 0.28, 0.13)), "dark": mat("CS_Dark", (0.12, 0.12, 0.11))}

TOP = 0.6           # plinth height

def frustum(p, m, a, b, r0, r1, n=8, sx=1.0):
    """a capped tapered tube from a (radius r0) to b (radius r1); sx stretches it sideways (a coat is wider than deep)"""
    ax = (b - a).normalized(); side = Vector((1, 0, 0)) if abs(ax.x) < 0.9 else Vector((0, 1, 0))
    u = (side - ax * side.dot(ax)).normalized(); w = ax.cross(u)
    verts = []
    for c, r in ((a, r0), (b, r1)):
        for i in range(n):
            t = 2 * math.pi * i / n
            verts.append(c + u * math.cos(t) * r * sx + w * math.sin(t) * r)
    faces = [tuple(range(n))[::-1], tuple(range(n, 2 * n))]
    for i in range(n):
        j = (i + 1) % n; faces.append((i, j, n + j, n + i))
    p.add(verts, faces, m)

def tricorn(p, S, c, big=1.0):
    """a crown, a round brim and three flaps turned up round it"""
    frustum(p, S, c + Vector((0, 0.01, 0.1)), c + Vector((0, 0.01, 0.25 * big)), 0.15 * big, 0.13 * big, n=8)
    frustum(p, S, c + Vector((0, 0.01, 0.1)), c + Vector((0, 0.01, 0.125)), 0.27 * big, 0.27 * big, n=12)
    for k in range(3):
        a = math.radians(-90 + k * 120)
        mid = c + Vector((math.cos(a) * 0.235 * big, math.sin(a) * 0.235 * big, 0.155 * big))
        p.box(S, mid, (0.4 * big, 0.035, 0.085 * big), rot=(math.radians(28), 0, a + math.pi / 2))

def plinth(p, X):
    p.box(X["plinth"], Vector((0, 0, 0.08)), (1.36, 1.36, 0.16))
    p.box(X["plinth"], Vector((0, 0, 0.36)), (1.2, 1.2, 0.4))
    p.box(X["plinth"], Vector((0, 0, 0.58)), (1.3, 1.3, 0.06))
    p.box(X["dark"], Vector((0, -0.605, 0.36)), (0.7, 0.02, 0.18))                 # the worn name plate's recess

def v(x, y, z): return Vector((x, y, TOP + z))

def body(p, X, robe=False, coat=True):
    S = X["stone"]
    if robe:
        frustum(p, S, v(0, 0, 0.0), v(0, 0, 1.15), 0.46, 0.3, n=10, sx=1.1)          # the robe falling to the floor
    else:
        for s in (-1, 1):
            p.box(S, v(s * 0.13, -0.05, 0.06), (0.17, 0.32, 0.12))                  # boots
            frustum(p, S, v(s * 0.13, 0, 0.1), v(s * 0.13, 0, 0.95), 0.085, 0.11, n=6)   # legs
        if coat:
            frustum(p, S, v(0, 0, 0.42), v(0, 0, 1.08), 0.38, 0.27, n=10, sx=1.12)   # the coat's skirt, flared
    frustum(p, S, v(0, 0, 1.0), v(0, 0, 1.6), 0.26, 0.3, n=10, sx=1.15)              # torso, widening to the chest
    p.ball(S, v(0, -0.02, 1.62), (0.4, 0.22, 0.12))                                   # shoulders
    frustum(p, S, v(0, 0, 0.98), v(0, 0, 1.06), 0.29, 0.29, n=10, sx=1.12)           # belt
    frustum(p, S, v(0, 0, 1.66), v(0, 0, 1.78), 0.075, 0.07, n=6)                    # neck

def head(p, X, look=Vector((0, -1, 0)), bow=0.0):
    S = X["stone"]
    c = v(0, -0.02 - bow * 0.06, 1.9 - bow * 0.04)
    p.ball(S, c, (0.18, 0.19, 0.215), sub=2)
    p.cone(S, c + Vector((0, -0.14, -0.01)), c + Vector((0, -0.21, -0.05)), 0.035, n=4)   # nose
    p.box(X["dark"], c + Vector((-0.055, -0.14, 0.03)), (0.05, 0.02, 0.022))       # deep-cut eyes
    p.box(X["dark"], c + Vector((0.055, -0.14, 0.03)), (0.05, 0.02, 0.022))
    return c

def arm(p, X, side, elbow, hand):
    S = X["stone"]
    sh = v(side * 0.36, 0, 1.58)
    frustum(p, S, sh, elbow, 0.1, 0.085, n=6); frustum(p, S, elbow, hand, 0.085, 0.07, n=6)
    p.ball(S, sh, (0.11, 0.11, 0.11)); p.ball(S, elbow, (0.088, 0.088, 0.088)); p.ball(S, hand, (0.08, 0.08, 0.085))

def lichen(p, X, rng):
    p.bm.normal_update(); tree = BVHTree.FromBMesh(p.bm)
    for gx in range(-12, 13):
        for gy in range(-12, 13):
            x, y = gx * 0.06 + rng.uniform(-0.02, 0.02), gy * 0.06 + rng.uniform(-0.02, 0.02)
            hit, n, idx, dist = tree.ray_cast(Vector((x, y, 5.0)), Vector((0, 0, -1)))
            if hit is None or n.z < 0.6 or hit.z < TOP + 0.2: continue
            if noise.noise(Vector((x * 4, y * 4, hit.z * 3))) < 0.2: continue
            r = rng.uniform(0.03, 0.06)
            bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
            rot = Vector((0, 0, 1)).rotation_difference(n).to_matrix().to_4x4()
            p.merge(bm, X["lichen"], Matrix.Translation(hit + n * 0.005) @ rot @ Matrix.Diagonal((r * 1.4, r, 0.012, 1.0)))
    # and on the plinth's top edge
    for k in range(6):
        a = rng.uniform(0, 6.28); x, y = math.cos(a) * 0.6, math.sin(a) * 0.6
        x, y = max(-0.62, min(0.62, x)), max(-0.62, min(0.62, y))
        bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1.0)
        p.merge(bm, X["lichen"], Matrix.Translation(Vector((x, y, TOP + 0.03))) @ Matrix.Diagonal((0.14, 0.1, 0.02, 1.0)))

def lookout(p, X):
    S = X["stone"]; body(p, X)
    c = head(p, X)
    p.rod(S, c + Vector((0, 0, 0.1)), c + Vector((0, 0, 0.2)), 0.16, n=8)         # a knitted cap
    p.ball(S, c + Vector((0, 0.02, 0.2)), (0.16, 0.16, 0.09))
    eye = c + Vector((0.06, -0.16, 0.03))
    hand = eye + Vector((0.05, -0.2, -0.04))
    arm(p, X, 1, v(0.42, -0.25, 1.55), hand)
    p.rod(S, eye + Vector((0, -0.02, 0)), eye + Vector((0, -0.62, 0.04)), 0.045, n=8)      # the spyglass
    p.rod(S, eye + Vector((0, -0.4, 0.03)), eye + Vector((0, -0.66, 0.045)), 0.06, n=8)
    arm(p, X, -1, v(-0.4, -0.18, 1.72), c + Vector((-0.08, -0.17, 0.14)))          # shading his brow

def gunner(p, X):
    S = X["stone"]; body(p, X)
    c = head(p, X)
    tricorn(p, S, c)
    base = Vector((0.45, -0.05, TOP)); top = v(0.47, -0.05, 2.35)
    p.rod(S, base, top, 0.035, n=6)                                                   # the linstock
    for s in (-1, 1): p.rod(S, top, top + Vector((s * 0.09, 0, 0.14)), 0.025, n=4)    # its fork
    for k in range(5):                                                               # the coiled match-cord
        a0, a1 = k * 1.3, (k + 1) * 1.3
        p.rod(S, top + Vector((math.cos(a0) * 0.06, math.sin(a0) * 0.06, -0.05 - k * 0.03)), top + Vector((math.cos(a1) * 0.06, math.sin(a1) * 0.06, -0.08 - k * 0.03)), 0.015, n=4)
    arm(p, X, 1, v(0.4, 0.0, 1.3), v(0.47, -0.05, 1.42))
    arm(p, X, -1, v(-0.38, 0.02, 1.28), v(-0.34, -0.02, 0.98))                       # the other hand on his belt
    p.box(S, v(-0.22, -0.2, 1.0), (0.16, 0.1, 0.14))                                 # a powder pouch

def helmsman(p, X):
    S = X["stone"]; body(p, X)
    c = head(p, X)
    tricorn(p, S, c, 1.15)
    p.cone(S, c + Vector((0, -0.1, -0.08)), c + Vector((0, -0.16, -0.32)), 0.12, n=6)      # the beard
    for s in (-1, 1): p.box(S, v(s * 0.2, -0.24, 1.25), (0.08, 0.04, 0.5))           # the coat's lapels
    w = v(0, -0.6, 1.08)                                                              # the wheel, on its post
    p.rod(S, Vector((0, -0.52, TOP)), w + Vector((0, 0.08, 0)), 0.07, n=6)
    R = 0.34
    for k in range(12):
        a0, a1 = 2 * math.pi * k / 12, 2 * math.pi * (k + 1) / 12
        p.rod(S, w + Vector((math.cos(a0) * R, 0, math.sin(a0) * R)), w + Vector((math.cos(a1) * R, 0, math.sin(a1) * R)), 0.035, n=4)
    for k in range(8):
        a = 2 * math.pi * k / 8
        p.rod(S, w, w + Vector((math.cos(a) * (R + 0.14), 0, math.sin(a) * (R + 0.14))), 0.025, n=4)
        p.ball(S, w + Vector((math.cos(a) * (R + 0.15), 0, math.sin(a) * (R + 0.15))), (0.035, 0.035, 0.035))
    p.ball(S, w, (0.08, 0.06, 0.08))
    for s in (-1, 1):
        hand = w + Vector((s * R * 0.75, 0.0, R * 0.62))
        arm(p, X, s, v(s * 0.36, -0.22, 1.22), hand)

def chaplain(p, X):
    S = X["stone"]; body(p, X, robe=True)
    c = head(p, X, bow=1.0)
    p.ball(S, c + Vector((0, 0.05, 0.03)), (0.23, 0.25, 0.26), sub=2)               # the hood, the face deep inside it
    p.cone(S, c + Vector((0, 0.12, 0.12)), c + Vector((0, 0.32, 0.3)), 0.12, n=6)   # its peak, falling back
    p.ball(X["dark"], c + Vector((0, -0.17, -0.02)), (0.13, 0.05, 0.17), sub=2)
    frustum(p, S, v(0, 0.08, 1.72), v(0, 0.16, 1.2), 0.22, 0.28, n=8, sx=1.2)      # the cowl over his shoulders
    bk = v(0, -0.36, 1.32)
    for s in (-1, 1):                                                                 # the open book, its pages
        p.box(S, bk + Vector((s * 0.13, 0, 0.02 * s)), (0.25, 0.32, 0.03), rot=(math.radians(-35), math.radians(s * 8), 0))
    p.box(S, bk + Vector((0, 0.02, -0.03)), (0.04, 0.33, 0.04), rot=(math.radians(-35), 0, 0))
    for s in (-1, 1):
        arm(p, X, s, v(s * 0.34, -0.15, 1.2), bk + Vector((s * 0.24, 0.04, -0.05)))
    p.cone(S, v(0, -0.2, 1.48), v(0, -0.23, 1.2), 0.05, n=4)                          # a sun pendant on a cord

STATUES = [("CS_Lookout", lookout), ("CS_Gunner", gunner), ("CS_Helmsman", helmsman), ("CS_Chaplain", chaplain)]

def build_all():
    coll = bpy.data.collections.get("ChapelStatues")
    if coll is None:
        coll = bpy.data.collections.new("ChapelStatues"); bpy.context.scene.collection.children.link(coll)
    for ob in list(coll.objects): bpy.data.objects.remove(ob, do_unlink=True)
    X = mats(); out = []
    for i, (name, fn) in enumerate(STATUES):
        p = P(name); plinth(p, X); fn(p, X); lichen(p, X, random.Random(200 + i))
        ob = p.build(coll); ob.location.x = (i - 1.5) * 2.2
        out.append(ob)
    return out

def export_all(folder):
    os.makedirs(folder, exist_ok=True)
    for ob in bpy.data.collections["ChapelStatues"].objects:
        loc = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, embed_textures=False)
        ob.location = loc
