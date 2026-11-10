# Chapter VII, the Wildwood's animals (2026-10-29, build plan step C9): the hound, the bear and the boar. The wolf,
# the snakes (Cobra, GiantSnake) and the spider already exist and are reused.
#   Hound  the trackers' dogs and Varek Thorne's big grey dog: the wolf (Homestead_Animals.blend) made heavier, a
#          broader head, ears dropped, a thick leather collar with an iron ring; its fur is tinted in game per enemy
#   Bear   a brown bear: a heavy body with a shoulder hump, a broad head, round ears, a pale muzzle, thick legs, claws
#   Boar   a wild boar: a deep wedge of a body, a bristle ridge down the back, a long snout with a flat disc, tusks
# Conventions (ch2_creatures.py, exec'd below): an empty root named after the creature; "Body"; legs "Leg_L0", "Leg_L1",
# "Leg_R0", "Leg_R1" (front, back; pivot at the hip, swung about x by the game's walk); "Tail" (pivot at its base).
# Front is -Y, up is Z, feet on Z = 0. Materials whose names start with Fur / Hide are tinted with the enemy's colour.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch7_animals.py -- build render  (-- export after approval)
import bpy, bmesh, math, os, sys
from mathutils import Vector

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Creatures"
SAVE = ROOT + r"\Blender\Ch7_Animals.blend"

# ============================================================== the hound (from the wolf)

def hound(at):
    c = collection("C_Hound")
    src = bpy.data.objects["Wolf"]
    objs = {}
    for o in [src] + list(src.children):
        k = o.copy()
        if o.type == 'MESH': k.data = o.data.copy()
        c.objects.link(k); objs[o.name.split(".")[0]] = k
    r = objs["Wolf"]; r.name = "Hound"; r.location = V(*at)
    for n, o in objs.items():
        if o is r: continue
        o.parent = r
    bpy.context.view_layer.update()
    collar = mat("Collar_Leather", (0.22, 0.13, 0.08), 0.7)
    ring = mat("Collar_Iron", (0.3, 0.3, 0.32), 0.45, 0.8)
    rinv = r.matrix_world.inverted()
    body = objs["Body"]; me = body.data
    mw = rinv @ body.matrix_world
    zs = [(mw @ v.co).z for v in me.vertices]; ys = [(mw @ v.co).y for v in me.vertices]
    ztop, yfront = max(zs), min(ys)
    zmid = (ztop + min(zs)) / 2
    for v in me.vertices:
        rel = mw @ v.co
        v.co.x *= 1.3                                    # a heavier, broader dog: a mastiff's chest
        v.co.z = v.co.z + (v.co.z - (mw.inverted() @ V(0, rel.y, zmid)).z) * 0.12
        if rel.z > ztop - 0.16 and rel.y < -0.35:        # the ears: dropped and folded
            v.co.z -= (rel.z - (ztop - 0.16)) * 0.7
            v.co.x *= 1.15
        if rel.y < yfront + 0.2:                         # a broader, shorter muzzle
            v.co.x *= 1.15
            v.co.y = v.co.y + (yfront + 0.2 - rel.y) * 0.35
    me.update()
    for n in ("Leg_L0", "Leg_L1", "Leg_R0", "Leg_R1"):
        for v in objs[n].data.vertices: v.co.x *= 1.35; v.co.y *= 1.3
    # its own fur (tinted per enemy in game: brown for the trackers' hounds, grey for Varek's)
    fur = mat("Fur_Hound", (0.45, 0.32, 0.2), 0.85)
    for o in objs.values():
        if o.type != 'MESH': continue
        for i, m in enumerate(o.data.materials):
            if m and m.name.startswith("Fur"): o.data.materials[i] = fur
    # the collar round the neck: where the body narrows behind the head
    # the neck: the thinnest slice of the body between the head and the shoulders
    span = max(ys) - yfront
    best = None
    for k in range(30, 46):   # past the head (the snout is thinner still)
        y = yfront + span * k / 100.0
        sl = [mw @ v.co for v in me.vertices if abs((mw @ v.co).y - y) < 0.05]
        if len(sl) < 4: continue
        hgt = max(q.z for q in sl) - min(q.z for q in sl)
        if best is None or hgt < best[0]: best = (hgt, y, sl)
    _, neck_y, neck = best
    zlo, zhi = min(q.z for q in neck), max(q.z for q in neck)
    nz = (zlo + zhi) / 2; nr = max(0.08, (zhi - zlo) / 2 * 0.85)
    m = Mesh("Collar")
    o0 = r.location   # the shapes are built in world space (Mesh.build moves them to the pivot)
    m.tube(collar, [o0 + V(0, neck_y - 0.05, nz), o0 + V(0, neck_y + 0.05, nz)], [nr + 0.025, nr + 0.025], n=14, cap=False, flat=1.0, smooth=False)
    m.ellipsoid(ring, o0 + V(0, neck_y - 0.02, nz - nr - 0.05), (0.04, 0.015, 0.04), seg=(8, 6))
    m.build(r, r.location + V(0, neck_y, nz), c)
    return r

# ============================================================== the bear

def bear(at):
    c = collection("C_Bear")
    ox = V(*at); r = root("Bear", c, ox)
    fur = mat("Fur_Bear", (0.3, 0.2, 0.12), 0.85)
    muzzle = mat("Bear_Muzzle", (0.55, 0.42, 0.3), 0.85)
    dark = mat("Bear_Dark", (0.06, 0.05, 0.05), 0.4)
    claw = mat("Bear_Claw", (0.82, 0.78, 0.68), 0.5)
    b = Mesh("Body")
    b.ellipsoid(fur, ox + V(0, 0.15, 1.05), (0.62, 1.05, 0.55), seg=(14, 10), smooth=False)        # the body
    b.ellipsoid(fur, ox + V(0, -0.45, 1.25), (0.6, 0.55, 0.52), seg=(12, 8), smooth=False)         # the shoulder hump
    b.ellipsoid(fur, ox + V(0, 0.75, 1.0), (0.55, 0.5, 0.5), seg=(12, 8), smooth=False)            # the haunches
    b.tube(fur, [ox + V(0, -0.85, 1.25), ox + V(0, -1.15, 1.2)], [0.4, 0.36], n=10, smooth=False)  # the neck
    b.ellipsoid(fur, ox + V(0, -1.32, 1.22), (0.38, 0.36, 0.34), seg=(12, 8), smooth=False)       # the head
    b.ellipsoid(muzzle, ox + V(0, -1.62, 1.12), (0.19, 0.24, 0.16), seg=(10, 6), smooth=False)     # the muzzle
    b.ellipsoid(dark, ox + V(0, -1.84, 1.16), (0.085, 0.05, 0.06), seg=(8, 5))                    # the nose
    for s in (-1, 1):
        b.ellipsoid(fur, ox + V(s * 0.27, -1.3, 1.53), (0.11, 0.07, 0.11), seg=(8, 6), smooth=False)  # round ears
        b.ellipsoid(dark, ox + V(s * 0.17, -1.6, 1.33), (0.04, 0.03, 0.04), seg=(6, 4))             # eyes
    b.build(r, ox + V(0, 0, 1.0), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, y in ((0, -0.55), (1, 0.7)):
            leg = Mesh("Leg_" + side + str(k))
            hip = ox + V(s * 0.38, y, 1.0)
            leg.tube(fur, [hip, ox + V(s * 0.4, y, 0.45), ox + V(s * 0.4, y - 0.04, 0.1)], [0.24, 0.2, 0.18], n=9, smooth=False)
            leg.ellipsoid(fur, ox + V(s * 0.4, y - 0.12, 0.08), (0.2, 0.26, 0.1), seg=(9, 6), smooth=False)   # the paw
            for t in (-0.1, 0.0, 0.1):
                leg.cone(claw, ox + V(s * 0.4 + t, y - 0.32, 0.06), ox + V(s * 0.4 + t, y - 0.44, 0.02), 0.03, 5)
            leg.build(r, hip, c)
    tail = Mesh("Tail")
    tail.ellipsoid(fur, ox + V(0, 1.2, 1.05), (0.1, 0.1, 0.09), seg=(8, 6), smooth=False)
    tail.build(r, ox + V(0, 1.12, 1.05), c)
    return r

# ============================================================== the boar

def boar(at):
    c = collection("C_Boar")
    ox = V(*at); r = root("Boar", c, ox)
    hide = mat("Hide_Boar", (0.25, 0.19, 0.14), 0.85)
    bristle = mat("Boar_Bristle", (0.09, 0.07, 0.06), 0.9)
    snout = mat("Boar_Snout", (0.45, 0.32, 0.28), 0.7)
    tusk = mat("Boar_Tusk", (0.88, 0.84, 0.72), 0.5)
    dark = mat("Boar_Dark", (0.04, 0.03, 0.03), 0.4)
    b = Mesh("Body")
    b.ellipsoid(hide, ox + V(0, 0.1, 0.62), (0.34, 0.72, 0.36), seg=(12, 9), smooth=False)          # the body
    b.ellipsoid(hide, ox + V(0, -0.38, 0.72), (0.38, 0.4, 0.4), seg=(12, 8), smooth=False)          # the heavy shoulders
    b.tube(hide, [ox + V(0, -0.62, 0.72), ox + V(0, -0.9, 0.6), ox + V(0, -1.08, 0.5)], [0.3, 0.2, 0.12], n=10, smooth=False)   # the head, tapering
    b.tube(snout, [ox + V(0, -1.08, 0.5), ox + V(0, -1.16, 0.48)], [0.11, 0.1], n=10, smooth=False)    # the flat snout disc
    b.ellipsoid(dark, ox + V(0, -1.165, 0.48), (0.07, 0.01, 0.05), seg=(8, 5))
    for s in (-1, 1):
        b.cone(tusk, ox + V(s * 0.1, -0.98, 0.44), ox + V(s * 0.16, -1.08, 0.6), 0.025, 5)               # tusks curling up
        b.cone(hide, ox + V(s * 0.14, -0.66, 0.92), ox + V(s * 0.2, -0.62, 1.1), 0.07, 5)                # pointed ears
        b.ellipsoid(dark, ox + V(s * 0.15, -0.9, 0.7), (0.025, 0.02, 0.025), seg=(6, 4))
    for k in range(9):                                                                                     # the bristle ridge
        y = -0.6 + k * 0.13
        b.cone(bristle, ox + V(0, y, 0.95 - abs(y + 0.2) * 0.12), ox + V(0, y + 0.06, 1.12 - abs(y + 0.2) * 0.2), 0.06, 4)
    b.build(r, ox + V(0, 0, 0.6), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, y in ((0, -0.38), (1, 0.48)):
            leg = Mesh("Leg_" + side + str(k))
            hip = ox + V(s * 0.2, y, 0.55)
            leg.tube(hide, [hip, ox + V(s * 0.21, y, 0.2), ox + V(s * 0.21, y - 0.02, 0.04)], [0.11, 0.07, 0.06], n=8, smooth=False)
            leg.ellipsoid(dark, ox + V(s * 0.21, y - 0.03, 0.03), (0.06, 0.07, 0.04), seg=(6, 4))   # the trotter
            leg.build(r, hip, c)
    tail = Mesh("Tail")
    tail.tube(hide, [ox + V(0, 0.8, 0.72), ox + V(0, 0.9, 0.55), ox + V(0, 0.92, 0.45)], [0.03, 0.02, 0.015], n=6, smooth=False)
    tail.cone(bristle, ox + V(0, 0.92, 0.47), ox + V(0, 0.94, 0.36), 0.04, 4)
    tail.build(r, ox + V(0, 0.8, 0.72), c)
    return r

# ============================================================== the deer (2026-11-10, the rebuild: game to hunt and cook)

def deer(at):
    """a red deer stag: a light body high on thin legs, a long neck carried up, a narrow head, ears out, a pale rump
    and belly, a short tail, a small rack of antlers"""
    c = collection("C_Deer")
    ox = V(*at); r = root("Deer", c, ox)
    hide = mat("Hide_Deer", (0.55, 0.36, 0.2), 0.85)
    pale = mat("Deer_Pale", (0.86, 0.8, 0.66), 0.9)
    dark = mat("Deer_Dark", (0.07, 0.05, 0.04), 0.4)
    antler = mat("Deer_Antler", (0.8, 0.72, 0.56), 0.6)
    b = Mesh("Body")
    b.ellipsoid(hide, ox + V(0, 0.08, 1.0), (0.25, 0.62, 0.28), seg=(12, 9), smooth=False)             # the barrel
    b.ellipsoid(hide, ox + V(0, -0.38, 1.04), (0.24, 0.3, 0.3), seg=(10, 8), smooth=False)             # the chest
    b.ellipsoid(hide, ox + V(0, 0.52, 1.03), (0.25, 0.3, 0.29), seg=(10, 8), smooth=False)             # the haunches
    b.ellipsoid(pale, ox + V(0, 0.1, 0.8), (0.19, 0.5, 0.1), seg=(10, 6), smooth=False)                # the pale belly
    b.ellipsoid(pale, ox + V(0, 0.76, 1.05), (0.17, 0.08, 0.2), seg=(8, 6), smooth=False)              # the rump patch
    b.tube(hide, [ox + V(0, -0.5, 1.12), ox + V(0, -0.72, 1.42), ox + V(0, -0.8, 1.66)], [0.19, 0.13, 0.11], n=9, smooth=False)   # the neck, carried up
    b.ellipsoid(pale, ox + V(0, -0.69, 1.3), (0.09, 0.06, 0.16), seg=(8, 5), smooth=False)             # the throat
    b.tube(hide, [ox + V(0, -0.76, 1.7), ox + V(0, -0.95, 1.66), ox + V(0, -1.12, 1.58)], [0.125, 0.1, 0.055], n=9, smooth=False)  # the head
    b.ellipsoid(dark, ox + V(0, -1.14, 1.585), (0.045, 0.03, 0.04), seg=(8, 5))                        # the nose
    for s in (-1, 1):
        b.cone(hide, ox + V(s * 0.1, -0.76, 1.76), ox + V(s * 0.27, -0.7, 1.86), 0.06, 5)              # ears out to the sides
        b.ellipsoid(dark, ox + V(s * 0.095, -0.93, 1.71), (0.02, 0.025, 0.025), seg=(6, 4))             # eyes
        beam = [ox + V(s * 0.06, -0.78, 1.8), ox + V(s * 0.16, -0.7, 2.02), ox + V(s * 0.26, -0.66, 2.2), ox + V(s * 0.26, -0.74, 2.36)]
        b.tube(antler, beam, [0.03, 0.025, 0.02, 0.008], n=5, smooth=False)                             # the antler's beam
        b.cone(antler, beam[1], beam[1] + V(s * 0.02, -0.2, 0.08), 0.02, 4)                             # and its tines
        b.cone(antler, beam[2], beam[2] + V(s * 0.12, 0.02, 0.14), 0.018, 4)
        b.cone(antler, beam[2], beam[2] + V(-s * 0.04, -0.16, 0.1), 0.016, 4)
    b.build(r, ox + V(0, 0, 1.0), c)
    for side, s in (("L", 1), ("R", -1)):
        for k, y in ((0, -0.4), (1, 0.55)):
            leg = Mesh("Leg_" + side + str(k))
            hip = ox + V(s * 0.15, y, 0.95)
            knee = ox + V(s * 0.15, y + (0.05 if k else -0.02), 0.5)
            leg.tube(hide, [hip, knee, ox + V(s * 0.15, y, 0.07)], [0.1 if k else 0.085, 0.045, 0.035], n=7, smooth=False)
            leg.ellipsoid(dark, ox + V(s * 0.15, y - 0.02, 0.035), (0.04, 0.055, 0.035), seg=(6, 4))    # the hoof
            leg.build(r, hip, c)
    tail = Mesh("Tail")
    tail.ellipsoid(pale, ox + V(0, 0.84, 1.1), (0.05, 0.05, 0.1), seg=(6, 5), smooth=False)
    tail.build(r, ox + V(0, 0.8, 1.18), c)
    return r

# ============================================================== build, render, export

NAMES = ("Hound", "Bear", "Boar", "Deer")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    hound((4, 0, 0)); bear((8, 0, 0)); boar((12, 0, 0)); deer((16, 0, 0))
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

def render():
    """each animal alone, three-quarter from the front, the wolf too for comparison (Blender/previews/ch7_animals.png)"""
    import numpy as np
    sc = bpy.context.scene
    try: sc.view_settings.view_transform = 'AgX'
    except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.5, 0.56, 0.6, 1)
    cam = bpy.data.objects.get("PreviewCam"); sc.camera = cam; cam.data.lens = 50
    w, h = 600, 480
    sc.render.resolution_x, sc.render.resolution_y = w, h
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
        cam.location = c + Vector((-0.55, -0.85, 0.42)).normalized() * rad * 3.0
        cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, "c7a_" + name + ".png")
        bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
    big = np.zeros((h, w * len(files), 4), dtype=np.float32); big[..., 3] = 1
    for k, f in enumerate(files):
        img = bpy.data.images.load(f, check_existing=False)
        big[:, k * w:(k + 1) * w] = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
        bpy.data.images.remove(img); os.remove(f)
    out = bpy.data.images.new("A7", w * len(files), h); out.pixels = big.ravel()
    out.filepath_raw = os.path.join(PREV, "ch7_animals.png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)

def export(only=None):
    folder = OUT
    for name in (only or NAMES):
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
    if "export" in args: export([a[5:] for a in args if a.startswith("only=")] or None)   # e.g. only=Deer
