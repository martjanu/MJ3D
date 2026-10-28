# Ruler's Day festival props for Vellmark (Chapter V, Act 3; 2026-10-28). Low-poly, flat shaded, in the city's palette
# (the Vellmark kit's warm wood, red and blue banner cloth, iron). Origins on the ground at the piece's middle, front
# toward -Y (Blender) = +Z (Unity).
#   FP_ArcheryTarget   a straw butt on an A-frame stand, painted rings, two arrows stuck in it
#   FP_WrestlingTable  a heavy trestle table with two stools, a chalk tally and a coin dish
#   FP_Bunting         two poles 6 m apart, a sagging rope between them hung with red / blue / gold pennants
#   FP_WantedPoster    a notice board on two legs with three of Vaelor Morne's posters (a face sketch, a big reward)
#   FP_OddsBoard       the bookmaker's chalkboard on an easel, columns of odds and a little roof
# Run in Blender: exec(open(path).read()); build_all(); export_all(folder)
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

_here = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\tools"
_he = {}
exec(open(os.path.join(_here, "hollow_entrance.py")).read(), _he)
P, mat = _he["P"], _he["mat"]

def mats():
    return {"wood": mat("FP_Wood", (0.42, 0.3, 0.18)), "woodDark": mat("FP_WoodDark", (0.25, 0.17, 0.1)),
            "straw": mat("FP_Straw", (0.78, 0.66, 0.36)), "red": mat("FP_Red", (0.6, 0.12, 0.12)), "blue": mat("FP_Blue", (0.15, 0.25, 0.55)),
            "gold": mat("FP_Gold", (0.85, 0.65, 0.2), 0.4, 0.6), "white": mat("FP_Paint", (0.9, 0.87, 0.78)),
            "paper": mat("FP_Paper", (0.86, 0.8, 0.64)), "ink": mat("FP_Ink", (0.12, 0.1, 0.09)), "iron": mat("FP_Iron", (0.16, 0.16, 0.17), 0.5, 0.6),
            "rope": mat("FP_Rope", (0.55, 0.45, 0.3)), "slate": mat("FP_Slate", (0.12, 0.14, 0.13)), "chalk": mat("FP_Chalk", (0.85, 0.85, 0.82))}

def disc(p, m, c, r, depth, n=20, axis='Y'):
    """a flat round slab facing -Y (or up)"""
    a = c + Vector((0, -depth / 2, 0)) if axis == 'Y' else c
    b = c + Vector((0, depth / 2, 0)) if axis == 'Y' else c + Vector((0, 0, depth))
    p.rod(m, a, b, r, n=n)

def archery_target(p, X):
    # the A-frame stand
    for s in (-1, 1):
        p.rod(X["wood"], Vector((s * 0.55, 0.25, 0)), Vector((s * 0.35, 0.0, 1.55)), 0.045)
        p.rod(X["wood"], Vector((s * 0.5, 0.65, 0)), Vector((s * 0.35, 0.05, 1.45)), 0.04)
    p.rod(X["wood"], Vector((-0.5, 0.1, 0.55)), Vector((0.5, 0.1, 0.55)), 0.035)
    # the butt: a thick straw boss, rings painted on its face
    c = Vector((0, -0.05, 1.15))
    disc(p, X["straw"], c, 0.55, 0.24)
    for i, (r, m) in enumerate(((0.47, "white"), (0.37, "blue"), (0.27, "red"), (0.12, "gold"))):
        disc(p, X[m], c + Vector((0, -0.125 - i * 0.008, 0)), r, 0.012, n=24)   # each ring a hair in front of the last
    # two arrows in it
    for (x, z, tilt) in ((0.08, 0.06, 6), (-0.2, -0.14, -9)):
        a = c + Vector((x, -0.12, z)); b = a + Vector((math.sin(math.radians(tilt)) * 0.1, -0.55, 0.04))
        p.rod(X["woodDark"], a, b, 0.012, n=4)
        p.box(X["white"], b + Vector((0, 0.06, 0)), (0.004, 0.12, 0.05))

def wrestling_table(p, X):
    p.box(X["wood"], Vector((0, 0, 0.8)), (1.5, 0.75, 0.09))
    for sx in (-1, 1):
        p.box(X["woodDark"], Vector((sx * 0.6, 0, 0.4)), (0.1, 0.62, 0.78))
        p.box(X["woodDark"], Vector((sx * 0.6, 0, 0.1)), (0.14, 0.7, 0.08))
    p.box(X["woodDark"], Vector((0, 0, 0.32)), (1.2, 0.06, 0.06))
    # two stools, one each side
    for sx in (-1, 1):
        c = Vector((sx * 1.15, 0, 0))
        p.rod(X["wood"], c + Vector((0, 0, 0.44)), c + Vector((0, 0, 0.5)), 0.22, n=10)
        for k in range(3):
            a = math.radians(90 + k * 120)
            p.rod(X["woodDark"], c + Vector((math.cos(a) * 0.15, math.sin(a) * 0.15, 0)), c + Vector((math.cos(a) * 0.08, math.sin(a) * 0.08, 0.44)), 0.025, n=4)
    # elbow pads, a coin dish, a chalk tally board
    for sx in (-1, 1): p.box(X["red"], Vector((sx * 0.22, 0, 0.86)), (0.22, 0.22, 0.03))
    p.rod(X["iron"], Vector((0, 0.28, 0.85)), Vector((0, 0.28, 0.88)), 0.09, n=10)
    for k in range(4): p.rod(X["gold"], Vector((0.02 * k - 0.03, 0.28 + 0.01 * k, 0.88)), Vector((0.02 * k - 0.03, 0.28 + 0.01 * k, 0.895)), 0.025, n=8)
    p.box(X["slate"], Vector((0, 0.37, 1.05)), (0.5, 0.03, 0.34), rot=(math.radians(-12), 0, 0))
    for k in range(5): p.box(X["chalk"], Vector((-0.15 + k * 0.06, 0.35, 1.06)), (0.012, 0.01, 0.18), rot=(math.radians(-12), 0, 0))

def bunting(p, X):
    for s in (-1, 1):
        p.rod(X["wood"], Vector((s * 3, 0, 0)), Vector((s * 3, 0, 4.2)), 0.07)
        p.rod(X["gold"], Vector((s * 3, 0, 4.2)), Vector((s * 3, 0, 4.32)), 0.1, n=8)
    cols = ["red", "blue", "gold"]
    prev = None
    for k in range(25):
        t = k / 24.0
        x = -3 + 6 * t; z = 4.0 - 0.7 * math.sin(math.pi * t)
        pt = Vector((x, 0, z))
        if prev is not None: p.rod(X["rope"], prev, pt, 0.012, n=4)
        prev = pt
        if 0 < k < 24 and k % 2 == 0:
            m = X[cols[(k // 2) % 3]]
            p.add([pt + Vector((-0.13, 0, 0)), pt + Vector((0.13, 0, 0)), pt + Vector((0, 0, -0.36))], [(0, 1, 2), (2, 1, 0)], m)

def wanted_poster(p, X):
    for s in (-1, 1): p.rod(X["woodDark"], Vector((s * 0.6, 0.05, 0)), Vector((s * 0.6, 0.05, 2.0)), 0.05)
    p.box(X["wood"], Vector((0, 0, 1.45)), (1.45, 0.06, 0.95))
    p.box(X["woodDark"], Vector((0, -0.01, 1.95)), (1.6, 0.16, 0.08))
    rng = random.Random(5)
    for i, x in enumerate((-0.42, 0.0, 0.42)):
        tilt = rng.uniform(-6, 6)
        c = Vector((x, -0.04, 1.45 + rng.uniform(-0.05, 0.05)))
        p.box(X["paper"], c, (0.36, 0.01, 0.5), rot=(0, math.radians(tilt), 0))
        # the sketch of a face: an oval, two eyes, the beard; "WANTED" and the reward as bars of ink
        p.ball(X["ink"], c + Vector((0, -0.007, 0.06)), (0.08, 0.003, 0.1))
        p.box(X["ink"], c + Vector((0, -0.008, 0.2)), (0.26, 0.004, 0.035), rot=(0, math.radians(tilt), 0))
        p.box(X["ink"], c + Vector((0, -0.008, -0.13)), (0.2, 0.004, 0.025), rot=(0, math.radians(tilt), 0))
        p.box(X["red"], c + Vector((0, -0.008, -0.19)), (0.24, 0.004, 0.035), rot=(0, math.radians(tilt), 0))
        p.ball(X["iron"], c + Vector((0, -0.012, 0.23)), (0.015, 0.01, 0.015))

def odds_board(p, X):
    # an easel and a slate with columns of chalk numbers, under a little roof
    p.rod(X["wood"], Vector((-0.45, 0.25, 0)), Vector((-0.4, 0.05, 1.68)), 0.04)
    p.rod(X["wood"], Vector((0.45, 0.25, 0)), Vector((0.4, 0.05, 1.68)), 0.04)
    p.rod(X["wood"], Vector((0, 0.6, 0)), Vector((0, 0.12, 1.6)), 0.04)
    for sx in (-1, 1): p.rod(X["woodDark"], Vector((sx * 0.45, 0.04, 1.66)), Vector((sx * 0.45, 0.06, 1.94)), 0.025, n=4)   # the roof's posts
    p.box(X["woodDark"], Vector((0, 0, 1.3)), (1.0, 0.05, 0.9), rot=(math.radians(-8), 0, 0))
    p.box(X["slate"], Vector((0, -0.03, 1.3)), (0.9, 0.02, 0.8), rot=(math.radians(-8), 0, 0))
    for row in range(5):
        for col in range(3):
            w = 0.18 if col == 0 else 0.1
            p.box(X["chalk"], Vector((-0.28 + col * 0.25, -0.05, 1.58 - row * 0.13)), (w, 0.005, 0.03), rot=(math.radians(-8), 0, 0))
    p.box(X["red"], Vector((0, 0.02, 1.95)), (1.15, 0.5, 0.05), rot=(math.radians(-20), 0, 0))
    p.box(X["chalk"], Vector((0, -0.05, 1.04)), (0.12, 0.04, 0.03))

PROPS = [("FP_ArcheryTarget", archery_target), ("FP_WrestlingTable", wrestling_table), ("FP_Bunting", bunting),
         ("FP_WantedPoster", wanted_poster), ("FP_OddsBoard", odds_board)]

def build_all():
    coll = bpy.data.collections.get("FestivalProps")
    if coll is None:
        coll = bpy.data.collections.new("FestivalProps"); bpy.context.scene.collection.children.link(coll)
    for ob in list(coll.objects): bpy.data.objects.remove(ob, do_unlink=True)
    X = mats(); out = []
    for i, (name, fn) in enumerate(PROPS):
        p = P(name); fn(p, X)
        ob = p.build(coll); ob.location.x = [-7.0, -4.0, 0.0, 4.0, 6.5][i]
        out.append(ob)
    return out

def export_all(folder):
    os.makedirs(folder, exist_ok=True)
    for ob in bpy.data.collections["FestivalProps"].objects:
        loc = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 mesh_smooth_type='FACE', add_leaf_bones=False, embed_textures=False)
        ob.location = loc
