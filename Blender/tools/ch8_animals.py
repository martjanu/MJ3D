# Chapter VIII, the Greyspine's animals (2026-10-29): the ram, the mountain cat and the yeti. The snow wolf is the
# wolf (tinted white in game), the bear the Chapter VII bear (tinted grey), the poisoned mouse the giant rat.
#   Ram    a wild mountain ram: a deep woolly body, a short neck, a narrow face, great horns curling back and round
#          past the cheeks, thin legs with dark hooves, a stub of a tail
#   Cat    a mountain cat (a snow leopard's kind): long and low, a small round head, short ears, a heavy tail as long
#          as its body, dark rosettes on pale fur
#   Yeti   the thing that walks the high crossing: upright, huge and shaggy, a sloped head, long arms to its knees,
#          a bare grey face and palms, heavy feet. Walks on two legs: its arms are the front "legs" (they swing as it
#          walks), its legs the back ones.
# Conventions (ch2_creatures.py, exec'd below): an empty root named after the creature; "Body"; legs "Leg_L0", "Leg_L1",
# "Leg_R0", "Leg_R1" (front, back; pivot at the hip, swung about x by the game's walk); "Tail" (pivot at its base).
# Front is -Y, up is Z, feet on Z = 0. Materials whose names start with Fur / Hide are tinted with the enemy's colour.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch8_animals.py -- build render export
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Creatures"
SAVE = ROOT + r"\Blender\Ch8_Animals.blend"

# ============================================================== the ram

def _horn(b, m, base, s):
    """a ram's horn: from the top of the head back, down and round past the cheek, thinning, in ridged segments"""
    pts, rad = [], []
    for k in range(13):
        t = k / 12
        a = math.radians(-60 + t * 300)           # round, about 300 degrees of a spiral
        rr = 0.17 * (1 - 0.35 * t)
        pts.append(base + V(s * (0.05 + t * 0.12), math.cos(a) * rr + 0.12, math.sin(a) * rr - 0.02))
        rad.append(0.075 * (1 - 0.7 * t) + 0.012)
    b.tube(m, pts, rad, n=8, smooth=False)

def ram(at):
    c = collection("C_Ram")
    ox = V(*at); r = root("Ram", c, ox)
    wool = mat("Fur_Ram", (0.78, 0.72, 0.6), 0.95)
    face = mat("Ram_Face", (0.42, 0.34, 0.26), 0.85)
    horn = mat("Ram_Horn", (0.62, 0.55, 0.42), 0.6)
    dark = mat("Ram_Dark", (0.05, 0.04, 0.04), 0.4)
    b = Mesh("Body")
    b.ellipsoid(wool, ox + V(0, 0.1, 0.9), (0.36, 0.68, 0.38), seg=(14, 10), smooth=False)          # the woolly body
    b.ellipsoid(wool, ox + V(0, -0.42, 0.98), (0.33, 0.32, 0.36), seg=(12, 8), smooth=False)        # the chest
    b.tube(wool, [ox + V(0, -0.62, 1.05), ox + V(0, -0.78, 1.18)], [0.2, 0.16], n=10, smooth=False)  # a short neck
    b.tube(face, [ox + V(0, -0.8, 1.26), ox + V(0, -0.98, 1.16), ox + V(0, -1.1, 1.04)], [0.15, 0.11, 0.075], n=10, smooth=False)   # the long face
    b.ellipsoid(dark, ox + V(0, -1.14, 1.03), (0.04, 0.02, 0.03), seg=(6, 4))                        # the nose
    for s in (-1, 1):
        _horn(b, horn, ox + V(s * 0.08, -0.82, 1.36), s)
        b.ellipsoid(face, ox + V(s * 0.17, -0.76, 1.27), (0.08, 0.03, 0.04), seg=(6, 4), smooth=False)  # ears out sideways
        b.ellipsoid(dark, ox + V(s * 0.1, -0.94, 1.25), (0.022, 0.018, 0.022), seg=(6, 4))
    b.build(r, ox + V(0, 0, 0.9), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, y in ((0, -0.42), (1, 0.48)):
            leg = Mesh("Leg_" + side + str(k))
            hip = ox + V(s * 0.18, y, 0.75)
            leg.tube(wool, [hip, ox + V(s * 0.19, y, 0.55)], [0.1, 0.07], n=8, smooth=False)
            leg.tube(face, [ox + V(s * 0.19, y, 0.55), ox + V(s * 0.19, y, 0.12)], [0.05, 0.04], n=7, smooth=False)
            leg.ellipsoid(dark, ox + V(s * 0.19, y - 0.02, 0.05), (0.05, 0.06, 0.05), seg=(6, 4), smooth=False)   # the hoof
            leg.build(r, hip, c)
    tail = Mesh("Tail")
    tail.ellipsoid(wool, ox + V(0, 0.8, 0.95), (0.08, 0.07, 0.1), seg=(8, 6), smooth=False)
    tail.build(r, ox + V(0, 0.76, 0.98), c)
    return r

# ============================================================== the mountain cat

def cat(at):
    c = collection("C_MountainCat")
    ox = V(*at); r = root("MountainCat", c, ox)
    fur = mat("Fur_Cat", (0.8, 0.76, 0.66), 0.9)
    spot = mat("Cat_Spots", (0.22, 0.2, 0.18), 0.9)
    pale = mat("Cat_Pale", (0.92, 0.9, 0.86), 0.9)
    dark = mat("Cat_Dark", (0.05, 0.05, 0.05), 0.35)
    eye = mat("Cat_Eye", (0.55, 0.65, 0.4), 0.3)
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.05, 0.5), (0.2, 0.6, 0.2), seg=(14, 9), smooth=False)               # long and low
    b.ellipsoid(pale, ox + V(0, -0.05, 0.38), (0.15, 0.48, 0.1), seg=(12, 6), smooth=False)           # the pale belly
    b.ellipsoid(fur, ox + V(0, -0.45, 0.55), (0.19, 0.2, 0.2), seg=(12, 8), smooth=False)             # the shoulders
    b.tube(fur, [ox + V(0, -0.58, 0.6), ox + V(0, -0.72, 0.66)], [0.13, 0.11], n=10, smooth=False)    # the neck
    b.ellipsoid(fur, ox + V(0, -0.82, 0.68), (0.13, 0.13, 0.11), seg=(12, 8), smooth=False)           # a small round head
    b.ellipsoid(pale, ox + V(0, -0.93, 0.64), (0.07, 0.06, 0.05), seg=(8, 5), smooth=False)           # the muzzle
    b.ellipsoid(dark, ox + V(0, -0.985, 0.66), (0.02, 0.012, 0.015), seg=(6, 4))
    for s in (-1, 1):
        b.cone(fur, ox + V(s * 0.08, -0.8, 0.77), ox + V(s * 0.1, -0.79, 0.84), 0.035, 5)              # short round ears
        b.ellipsoid(eye, ox + V(s * 0.055, -0.93, 0.71), (0.02, 0.012, 0.014), seg=(6, 4))
    import random
    rng = random.Random(8)
    for k in range(26):                                                                                 # dark rosettes, set into the fur
        y = -0.45 + rng.random() * 0.9; s = rng.choice((-1, 1)); ang = rng.uniform(0.2, 1.4)
        f = math.sqrt(max(0.0, 1 - ((y - 0.05) / 0.6) ** 2)) * 0.2 * 0.9
        b.ellipsoid(spot, ox + V(s * math.sin(ang) * f, y, 0.5 + math.cos(ang) * f), (0.035, 0.042, 0.035), seg=(8, 5))
    b.build(r, ox + V(0, 0, 0.5), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, y in ((0, -0.42), (1, 0.42)):
            leg = Mesh("Leg_" + side + str(k))
            hip = ox + V(s * 0.12, y, 0.45)
            leg.tube(fur, [hip, ox + V(s * 0.13, y, 0.2), ox + V(s * 0.13, y - 0.03, 0.05)], [0.075, 0.055, 0.05], n=8, smooth=False)
            leg.ellipsoid(pale, ox + V(s * 0.13, y - 0.05, 0.035), (0.06, 0.08, 0.035), seg=(7, 5), smooth=False)   # big paws for the snow
            leg.build(r, hip, c)
    tail = Mesh("Tail")
    tpts = [ox + V(0, 0.62, 0.55), ox + V(0, 0.8, 0.48), ox + V(0, 0.98, 0.44), ox + V(0, 1.16, 0.42), ox + V(0, 1.34, 0.45), ox + V(0, 1.5, 0.52), ox + V(0, 1.62, 0.62)]
    tail.tube(fur, tpts, [0.07, 0.075, 0.075, 0.075, 0.075, 0.072, 0.06], n=8, smooth=False, mats=[fur, spot, fur, spot, fur, spot])   # the heavy tail, banded
    tail.build(r, ox + V(0, 0.6, 0.55), c)
    return r

# ============================================================== the yeti

def yeti(at):
    c = collection("C_Yeti")
    ox = V(*at); r = root("Yeti", c, ox)
    fur = mat("Fur_Yeti", (0.9, 0.9, 0.92), 0.95)
    shag = mat("Fur_YetiShag", (0.78, 0.8, 0.84), 0.95)
    skin = mat("Yeti_Skin", (0.36, 0.38, 0.42), 0.7)
    dark = mat("Yeti_Dark", (0.04, 0.04, 0.05), 0.35)
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.05, 1.45), (0.62, 0.48, 0.62), seg=(14, 10), smooth=False)          # the great barrel chest
    b.ellipsoid(fur, ox + V(0, 0.1, 0.98), (0.5, 0.4, 0.42), seg=(12, 8), smooth=False)              # the belly and hips
    b.ellipsoid(fur, ox + V(0, 0.12, 1.92), (0.7, 0.42, 0.28), seg=(12, 8), smooth=False)            # hunched shoulders
    b.ellipsoid(fur, ox + V(0, -0.12, 2.12), (0.28, 0.3, 0.32), seg=(12, 8), smooth=False)           # the sloped head, low
    b.ellipsoid(skin, ox + V(0, -0.36, 2.07), (0.19, 0.12, 0.2), seg=(10, 6), smooth=False)          # the bare grey face
    b.ellipsoid(skin, ox + V(0, -0.45, 2.0), (0.09, 0.07, 0.07), seg=(8, 5), smooth=False)           # the muzzle
    b.box(dark, ox + V(0, -0.5, 1.95), (0.1, 0.02, 0.025))                                           # the mouth
    for s in (-1, 1):
        b.ellipsoid(dark, ox + V(s * 0.08, -0.46, 2.12), (0.03, 0.02, 0.025), seg=(6, 4))               # small deep eyes
        b.box(fur, ox + V(s * 0.1, -0.46, 2.17), (0.12, 0.05, 0.035), rot=(0, s * -15, 0))              # a heavy brow
    import random
    rng = random.Random(11)
    for k in range(30):                                                                                 # shaggy tufts hanging off it
        a = rng.uniform(0, 2 * math.pi); z = rng.uniform(0.85, 1.95)
        rad = 0.5 if z < 1.2 else 0.6
        p = ox + V(math.cos(a) * rad, 0.05 + math.sin(a) * rad * 0.78, z)
        b.cone(shag, p + V(0, 0, 0.1), p + V(0, 0, -0.14), 0.06, 5)
    b.build(r, ox + V(0, 0, 1.4), c)
    # the arms (front "legs", pivot at the shoulder): long, to the knees, bare grey palms
    for side, s in (("L", 1), ("R", -1)):
        arm = Mesh("Leg_" + side + "0")
        sh_ = ox + V(s * 0.72, 0.0, 1.95)
        arm.tube(fur, [sh_, ox + V(s * 0.8, -0.05, 1.35), ox + V(s * 0.78, -0.1, 0.8)], [0.18, 0.15, 0.12], n=10, smooth=False)
        arm.ellipsoid(skin, ox + V(s * 0.78, -0.12, 0.66), (0.12, 0.1, 0.15), seg=(8, 6), smooth=False)   # the hand
        for t in (-0.06, 0.0, 0.06): arm.cone(dark, ox + V(s * 0.78 + t, -0.19, 0.55), ox + V(s * 0.78 + t, -0.24, 0.47), 0.022, 5)
        for k in range(3):                                                                              # long hair off the forearm
            arm.cone(shag, ox + V(s * 0.9, 0.0, 1.55 - k * 0.22), ox + V(s * 0.93, 0.04, 1.36 - k * 0.22), 0.045, 5)
        arm.build(r, sh_, c)
        leg = Mesh("Leg_" + side + "1")
        hip = ox + V(s * 0.28, 0.12, 0.85)
        leg.tube(fur, [hip, ox + V(s * 0.3, 0.1, 0.45), ox + V(s * 0.3, 0.08, 0.14)], [0.24, 0.2, 0.17], n=9, smooth=False)
        leg.ellipsoid(skin, ox + V(s * 0.3, -0.06, 0.07), (0.17, 0.3, 0.08), seg=(9, 6), smooth=False)   # the great flat foot
        leg.build(r, hip, c)
    return r

# ============================================================== build, render, export

NAMES = ("Ram", "MountainCat", "Yeti")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    ram((4, 0, 0)); cat((8, 0, 0)); yeti((12, 0, 0))
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

def render(views=((-0.55, -0.85, 0.42), (0.8, 0.25, 0.3))):
    """each animal alone from two angles (front three-quarter, back side), the wolf for scale (Blender/previews/ch8_animals.png)"""
    import numpy as np
    sc = bpy.context.scene
    try: sc.view_settings.view_transform = 'AgX'
    except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.5, 0.56, 0.6, 1)
    cam = bpy.data.objects.get("PreviewCam"); sc.camera = cam; cam.data.lens = 50
    w, h = 480, 400
    sc.render.resolution_x, sc.render.resolution_y = w, h
    rows = []
    for vi, vd in enumerate(views):
        files = []
        for name in ("Wolf",) + NAMES:
            r = bpy.data.objects[name]
            parts = [r] + list(r.children_recursive)
            show = {o.name for o in parts}
            for o in bpy.data.objects:
                if o.type == 'MESH': o.hide_render = o.name not in show
            cs = [o.matrix_world @ Vector(c) for o in parts if o.type == 'MESH' for c in o.bound_box]
            mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
            c = (mn + mx) / 2; rad = (mx - mn).length / 2
            cam.location = c + Vector(vd).normalized() * rad * 3.0
            cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(PREV, "c8a_" + name + str(vi) + ".png")
            bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
        rows.append(files)
    big = np.zeros((h * len(rows), w * len(rows[0]), 4), dtype=np.float32); big[..., 3] = 1
    for ri, files in enumerate(rows):
        y0 = (len(rows) - 1 - ri) * h
        for k, f in enumerate(files):
            img = bpy.data.images.load(f, check_existing=False)
            big[y0:y0 + h, k * w:(k + 1) * w] = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
            bpy.data.images.remove(img); os.remove(f)
    out = bpy.data.images.new("A8", w * len(rows[0]), h * len(rows)); out.pixels = big.ravel()
    out.filepath_raw = os.path.join(PREV, "ch8_animals.png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)

def export():
    folder = OUT
    for name in NAMES:
        r = bpy.data.objects[name]
        for o in r.children_recursive:
            base = o.name.split(".")[0]
            if o.name == base: continue
            other = bpy.data.objects.get(base)
            if other is not None: other.name = base + "~" + (other.parent.name if other.parent else "x")
            o.name = base
        keepl = r.location.copy(); r.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT')
        for o in [r] + list(r.children_recursive): o.select_set(True)
        bpy.context.view_layer.objects.active = r
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={'EMPTY', 'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        r.location = keepl

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build()
    if "render" in args: render()
    if "export" in args: export()
