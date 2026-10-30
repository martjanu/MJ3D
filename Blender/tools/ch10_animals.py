# Chapter X, the creatures of the branches that had no model (2026-10-30). The rest reuse what exists: the boar the
# Wildwood's, the viper the Wildwood snake, the giant bird the vulture, the bat the Pit's and the spider Chapter I's
# (the user chose reuse for the spider and the bat).
#   HowlerApe   a long-armed ape of the canopy: a stooped, heavy-shouldered body, a pale face with a wide howling
#               mouth, arms longer than its legs, a long curling tail. Walks on all fours: arms front, legs back.
#   GiantMoth   a moth the size of a dog: a furry body, feathered antennae, four broad dusty wings (they are its "legs"
#               for the game's walk cycle, so they beat as it moves), eye-spots on the forewings.
# Conventions as ch8_animals.py (ch2_creatures.py helpers). Run headless:
#   blender -b Blender/Homestead_Animals.blend --python tools/ch10_animals.py -- build render   (after approval: export)
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Creatures"
SAVE = ROOT + r"\Blender\Ch10_Animals.blend"

def ape(at):
    c = collection("C_HowlerApe")
    ox = V(*at); r = root("HowlerApe", c, ox)
    fur = mat("Fur_Ape", (0.36, 0.24, 0.16), 0.95)
    shag = mat("Fur_ApeShag", (0.28, 0.18, 0.12), 0.95)
    skin = mat("Ape_Face", (0.62, 0.5, 0.42), 0.7)
    dark = mat("Ape_Dark", (0.05, 0.04, 0.04), 0.35)
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.0, 0.95), (0.42, 0.55, 0.38), seg=(12, 8), smooth=False)       # the stooped back
    b.ellipsoid(fur, ox + V(0, -0.38, 1.1), (0.48, 0.32, 0.36), seg=(12, 8), smooth=False)      # heavy shoulders
    b.ellipsoid(fur, ox + V(0, -0.72, 1.18), (0.22, 0.22, 0.24), seg=(10, 7), smooth=False)     # the head, low and forward
    b.ellipsoid(skin, ox + V(0, -0.9, 1.15), (0.15, 0.08, 0.16), seg=(10, 6), smooth=False)     # the pale face
    b.ellipsoid(dark, ox + V(0, -0.97, 1.07), (0.08, 0.03, 0.06), seg=(8, 5))                   # the howling mouth
    for s in (-1, 1):
        b.ellipsoid(dark, ox + V(s * 0.06, -0.96, 1.22), (0.025, 0.015, 0.02), seg=(6, 4))
        b.box(fur, ox + V(s * 0.07, -0.94, 1.27), (0.09, 0.04, 0.03), rot=(0, s * -12, 0))
    rng = random.Random(5)
    for k in range(16):
        a = rng.uniform(0, 2 * math.pi); p = ox + V(math.cos(a) * 0.4, -0.2 + math.sin(a) * 0.45, rng.uniform(0.8, 1.15))
        b.cone(shag, p, p + V(0, 0, -0.13), 0.05, 5)
    b.build(r, ox + V(0, 0, 0.95), c)
    for side, s in (("L", 1), ("R", -1)):
        arm = Mesh("Leg_" + side + "0")
        sh_ = ox + V(s * 0.38, -0.45, 1.1)
        arm.tube(fur, [sh_, ox + V(s * 0.44, -0.55, 0.55), ox + V(s * 0.42, -0.6, 0.1)], [0.12, 0.1, 0.08], n=8, smooth=False)
        arm.ellipsoid(skin, ox + V(s * 0.42, -0.62, 0.05), (0.09, 0.11, 0.05), seg=(8, 5), smooth=False)
        arm.build(r, sh_, c)
        leg = Mesh("Leg_" + side + "1")
        hip = ox + V(s * 0.25, 0.4, 0.8)
        leg.tube(fur, [hip, ox + V(s * 0.3, 0.45, 0.4), ox + V(s * 0.28, 0.4, 0.08)], [0.15, 0.12, 0.09], n=8, smooth=False)
        leg.ellipsoid(skin, ox + V(s * 0.28, 0.32, 0.04), (0.08, 0.14, 0.04), seg=(8, 5), smooth=False)
        leg.build(r, hip, c)
    tail = Mesh("Tail")
    base = ox + V(0, 0.52, 0.95)
    tail.tube(fur, [base, ox + V(0, 0.9, 1.2), ox + V(0, 1.15, 1.6), ox + V(0, 1.0, 1.85)], [0.07, 0.06, 0.05, 0.04], n=7, smooth=False)
    tail.build(r, base, c)
    return r

def moth(at):
    c = collection("C_GiantMoth")
    ox = V(*at); r = root("GiantMoth", c, ox)
    fur = mat("Fur_Moth", (0.82, 0.76, 0.6), 0.95)
    wing = mat("Hide_MothWing", (0.78, 0.72, 0.56), 0.9)
    spot = mat("Moth_Spot", (0.15, 0.12, 0.1), 0.6)
    eye = mat("Moth_Eye", (0.08, 0.08, 0.1), 0.25)
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.1, 0.9), (0.18, 0.42, 0.18), seg=(10, 8), smooth=False)        # the furry abdomen
    b.ellipsoid(fur, ox + V(0, -0.32, 0.95), (0.2, 0.2, 0.2), seg=(10, 7), smooth=False)        # the thorax
    b.ellipsoid(fur, ox + V(0, -0.52, 0.97), (0.12, 0.12, 0.12), seg=(8, 6), smooth=False)      # the head
    for s in (-1, 1):
        b.ellipsoid(eye, ox + V(s * 0.08, -0.6, 0.99), (0.05, 0.04, 0.05), seg=(6, 4))
        a0 = ox + V(s * 0.04, -0.6, 1.05)
        b.cone(fur, a0, a0 + V(s * 0.2, -0.25, 0.3), 0.03, 4)                                      # feathered antennae
        for k in range(4):
            p = a0 + V(s * 0.05 * (k + 1), -0.06 * (k + 1), 0.075 * (k + 1))
            b.cone(fur, p, p + V(s * 0.08, -0.02, -0.03), 0.012, 3)
        for k in range(3): b.cone(spot, ox + V(s * 0.12, -0.3 + k * 0.12, 0.8), ox + V(s * 0.25, -0.35 + k * 0.12, 0.45), 0.02, 4)   # the legs, thin and dark
    b.build(r, ox + V(0, 0, 0.9), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, (yy, span, depth) in enumerate(((-0.35, 1.1, 0.55), (0.1, 0.8, 0.45))):
            w = Mesh("Leg_" + side + str(k))
            root_p = ox + V(s * 0.15, yy, 0.98)
            tip = root_p + V(s * span, -0.05 if k == 0 else 0.2, 0.06)
            w.box(wing, (root_p + tip) / 2, (span, depth, 0.02))
            if k == 0: w.ellipsoid(spot, (root_p + tip) / 2 + V(s * 0.15, 0, 0.015), (0.12, 0.12, 0.01), seg=(10, 4))
            w.build(r, root_p, c)
    return r

NAMES = ("HowlerApe", "GiantMoth")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    ape((4, 0, 0)); moth((8, 0, 0))
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

exec(open(ROOT + r"\Blender\tools\ch8_animals.py").read().split("# ============================================================== build, render, export")[1]
     .split("def export():")[0].replace('NAMES = ("Ram", "MountainCat", "Yeti")', "").replace("def build():", "def _unused_build():")
     .replace('"ch8_animals.png"', '"ch10_animals.png"').replace('"c8a_"', '"c10a_"'))

def export():
    for name in NAMES:
        r = bpy.data.objects[name]
        keepl = r.location.copy(); r.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT')
        for o in [r] + list(r.children_recursive): o.select_set(True)
        bpy.context.view_layer.objects.active = r
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        r.location = keepl

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build()
    if "render" in args: render()
    if "export" in args: export()
