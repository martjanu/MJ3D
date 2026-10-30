# Chapter IX, the Hollow's new tier (levels 80-90; 2026-10-30): held models in the game's chunky style, and their icons.
#   item_c9_runeblade         Runeblade of the Deep: a long straight dark-steel blade, blue runes glowing down the fuller,
#                             a guard with down-turned ends, a wrapped grip, a ring pommel
#   item_c9_mossfang          Mossfang: a curved knife ground from a great tooth, moss green in its groove, a bone grip
#   item_c9_bone_maul         Bone Golem Maul: a great knuckle of fused bone banded with iron on a long iron haft
#   item_c9_rootheart_staff   Rootheart Staff: a twisted living root whose tendrils cradle a green crystal heart
# As ch8_weapons.py: each is an empty named after the item with its mesh under it, the grip at the origin, the weapon
# up +Z (Unity +Y), real size. Icons: white silhouettes with a dark outline (the game tints them), 128 px, into
# Art/Resources/Icons/<item>.png.
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch9_weapons.py -- build render export icons
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\HeldWeapons"
ICONS = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\Icons"
SAVE = ROOT + r"\Blender\Ch9_Weapons.blend"

def mats():
    return dict(
        dsteel=mat("W9_DarkSteel", (0.32, 0.34, 0.4), 0.3, 0.85), iron=mat("W_Iron", (0.45, 0.46, 0.5), 0.45, 0.7),
        rune=mat("W9_Rune", (0.4, 0.7, 1.0), 0.2, 0.0, emit=(0.3, 0.6, 1.0)), leather=mat("W_Leather", (0.3, 0.18, 0.1), 0.8),
        dark=mat("W_DarkLeather", (0.12, 0.1, 0.1), 0.8), tooth=mat("W9_Tooth", (0.86, 0.82, 0.68), 0.6),
        moss=mat("W9_Moss", (0.35, 0.55, 0.25), 0.9), bone=mat("W9_Bone", (0.88, 0.84, 0.72), 0.7),
        root=mat("W9_Root", (0.36, 0.26, 0.16), 0.85), green=mat("W9_GreenCrystal", (0.45, 0.95, 0.55), 0.1, 0.0, emit=(0.3, 0.9, 0.45)))

def runeblade(at, M):
    c = collection("C_c9_runeblade"); ox = V(*at); r = root("item_c9_runeblade", c, ox)
    m = Mesh("Runeblade")
    m.tube(M["dark"], [ox + V(0, 0, -0.12), ox + V(0, 0, 0.12)], [0.024, 0.024], n=8)          # the wrapped grip
    for z in (-0.08, -0.02, 0.04, 0.1): m.tube(M["leather"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.02)], [0.028, 0.028], n=8)
    m.tube(M["dsteel"], [ox + V(0, 0, -0.17), ox + V(0, 0, -0.13)], [0.04, 0.035], n=10)         # the ring pommel
    m.box(M["dsteel"], ox + V(0, 0, 0.145), (0.24, 0.045, 0.035))                               # the guard
    for s in (-1, 1): m.box(M["dsteel"], ox + V(s * 0.125, 0, 0.115), (0.03, 0.04, 0.08))       # its down-turned ends
    m.box(M["dsteel"], ox + V(0, 0, 0.62), (0.06, 0.014, 0.92))                                 # the long blade
    m.cone(M["dsteel"], ox + V(0, 0, 1.08), ox + V(0, 0, 1.18), 0.042, 4)                       # its point
    for k in range(6): m.box(M["rune"], ox + V(0, -0.008, 0.28 + k * 0.13), (0.016, 0.004, 0.06 if k % 2 else 0.035))   # the runes
    m.build(r, ox, c); return r

def mossfang(at, M):
    c = collection("C_c9_mossfang"); ox = V(*at); r = root("item_c9_mossfang", c, ox)
    m = Mesh("Mossfang")
    m.tube(M["bone"], [ox + V(0, 0, -0.1), ox + V(0, 0, 0.08)], [0.026, 0.022], n=8)            # the bone grip
    for z in (-0.06, 0.0): m.tube(M["leather"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.025)], [0.029, 0.029], n=8)
    n = 10
    pts = [ox + V(0.12 * (k / n) ** 2, 0, 0.08 + (k / n) * 0.36) for k in range(n + 1)]
    m.tube(M["tooth"], pts, [0.038 * (1 - 0.85 * (k / n)) + 0.004 for k in range(n + 1)], n=8)   # the curved tooth, tapering
    m.tube(M["moss"], [p_ + V(-0.012 * (1 - k / n), -0.03 * (1 - k / n), 0) for k, p_ in enumerate(pts[1:8])],
           [0.01 * (1 - k / 8) + 0.003 for k in range(7)], n=5)                                       # moss in its groove
    m.build(r, ox, c); return r

def bone_maul(at, M):
    c = collection("C_c9_maul"); ox = V(*at); r = root("item_c9_bone_maul", c, ox)
    m = Mesh("Maul")
    m.tube(M["iron"], [ox + V(0, 0, -0.25), ox + V(0, 0, 0.95)], [0.03, 0.03], n=8)              # the iron haft
    for z in (-0.18, -0.06): m.tube(M["leather"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.07)], [0.035, 0.035], n=8)
    m.ellipsoid(M["bone"], ox + V(0, 0, 1.05), (0.17, 0.13, 0.15), seg=(12, 8))                 # the great knuckle
    for dx, dz, s in ((0.15, 1.12, 0.07), (-0.14, 1.0, 0.08), (0.05, 1.18, 0.06), (-0.06, 0.95, 0.06)):
        m.ellipsoid(M["bone"], ox + V(dx, 0.02, dz), (s, s * 0.9, s), seg=(8, 6))               # fused lumps
    for dz in (0.97, 1.13): m.tube(M["iron"], [ox + V(-0.19, 0, dz), ox + V(0.19, 0, dz)], [0.03, 0.03], n=8)   # the iron bands
    m.build(r, ox, c); return r

def rootstaff(at, M):
    c = collection("C_c9_rootstaff"); ox = V(*at); r = root("item_c9_rootheart_staff", c, ox)
    m = Mesh("Rootstaff")
    pts = [ox + V(0.015 * math.sin(k * 1.3), 0.012 * math.cos(k * 1.7), -0.28 + k * 0.13) for k in range(13)]
    m.tube(M["root"], pts, [0.03 - 0.004 * (k / 12) for k in range(13)], n=8)                     # the twisted root
    for k in range(4):                                                                             # tendrils cradling the heart
        a = math.radians(k * 90 + 20)
        m.tube(M["root"], [ox + V(0, 0, 1.28), ox + V(math.cos(a) * 0.07, math.sin(a) * 0.07, 1.38), ox + V(math.cos(a) * 0.05, math.sin(a) * 0.05, 1.5)], [0.016, 0.012, 0.005], n=5)
    m.ellipsoid(M["green"], ox + V(0, 0, 1.4), (0.055, 0.055, 0.075), seg=(6, 4))                  # the green crystal heart
    m.build(r, ox, c); return r

NAMES = ("item_c9_runeblade", "item_c9_mossfang", "item_c9_bone_maul", "item_c9_rootheart_staff")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    M = mats()
    runeblade((30, 0, 0), M); mossfang((31, 0, 0), M); bone_maul((32, 0, 0), M); rootstaff((33, 0, 0), M)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

def _frame(cam, name, vd, k=3.2):
    r = bpy.data.objects[name]
    parts = [r] + list(r.children_recursive)
    show = {o.name for o in parts}
    for o in bpy.data.objects:
        if o.type == 'MESH': o.hide_render = o.name not in show
    cs = [o.matrix_world @ Vector(c) for o in parts if o.type == 'MESH' for c in o.bound_box]
    mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    c = (mn + mx) / 2; rad = (mx - mn).length / 2
    cam.location = c + Vector(vd).normalized() * rad * k
    cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
    return c, rad

def render():
    """the four from the front and from the side: Blender/previews/ch9_weapons.png"""
    import numpy as np
    sc = bpy.context.scene
    try: sc.view_settings.view_transform = 'AgX'
    except Exception: pass
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True; sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.5, 0.56, 0.6, 1)
    cam = bpy.data.objects.get("PreviewCam"); sc.camera = cam; cam.data.lens = 50
    w, h = 300, 480
    sc.render.resolution_x, sc.render.resolution_y = w, h
    rows = []
    for vi, vd in enumerate(((0, -1, 0.15), (1, -0.4, 0.2))):
        files = []
        for name in NAMES:
            _frame(cam, name, vd)
            sc.render.filepath = os.path.join(PREV, "c9w_" + name + str(vi) + ".png")
            bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
        rows.append(files)
    big = np.zeros((h * len(rows), w * len(rows[0]), 4), dtype=np.float32); big[..., 3] = 1
    for ri, files in enumerate(rows):
        y0 = (len(rows) - 1 - ri) * h
        for k, f in enumerate(files):
            img = bpy.data.images.load(f, check_existing=False)
            big[y0:y0 + h, k * w:(k + 1) * w] = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
            bpy.data.images.remove(img); os.remove(f)
    out = bpy.data.images.new("W9", w * len(rows[0]), h * len(rows)); out.pixels = big.ravel()
    out.filepath_raw = os.path.join(PREV, "ch9_weapons.png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)

def export():
    os.makedirs(OUT, exist_ok=True)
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

def icons(size=128):
    """the game's item icons: the weapon lying diagonal (grip low left, tip up right), a white silhouette with soft grey
    shading and a dark outline, on clear"""
    import numpy as np
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading
    sh.light = 'STUDIO'; sh.color_type = 'SINGLE'; sh.single_color = (1, 1, 1); sh.show_object_outline = False
    sc.render.film_transparent = True
    try: sc.view_settings.view_transform = 'Standard'
    except Exception: pass
    big = size * 2
    sc.render.resolution_x = sc.render.resolution_y = big
    cam = bpy.data.objects.get("PreviewCam"); sc.camera = cam
    cam.data.type = 'ORTHO'
    os.makedirs(ICONS, exist_ok=True)
    for name in NAMES:
        r = bpy.data.objects[name]
        keep = r.rotation_euler.copy()
        r.rotation_euler = (0, math.radians(-45), 0)                       # tip toward the upper right
        bpy.context.view_layer.update()
        c, rad = _frame(cam, name, (0, -1, 0), 4.0)
        cam.data.ortho_scale = rad * 1.5
        tmp = os.path.join(PREV, "icon_tmp.png")
        sc.render.filepath = tmp
        bpy.ops.render.render(write_still=True)
        r.rotation_euler = keep
        img = bpy.data.images.load(tmp, check_existing=False)
        px = np.array(img.pixels[:], dtype=np.float32).reshape(big, big, 4); bpy.data.images.remove(img); os.remove(tmp)
        a = (px[..., 3] > 0.5).astype(np.float32)
        lum = px[..., :3].mean(axis=2)
        shade = 0.72 + 0.28 * np.clip((lum - lum[a > 0].min()) / max(1e-4, float(np.ptp(lum[a > 0]))), 0, 1) if a.any() else lum
        def dilate(m, r):
            g = m.copy()
            for dy in range(-r, r + 1):
                for dx in range(-r, r + 1):
                    if dx * dx + dy * dy <= r * r: g = np.maximum(g, np.roll(np.roll(m, dy, 0), dx, 1))
            return g
        fill = dilate(a, 6)                                                  # chunky, like the game's other icons
        grow = dilate(fill, 6)                                               # and a dark outline round it
        out = np.zeros((big, big, 4), dtype=np.float32)
        out[..., 3] = grow
        out[..., 0] = out[..., 1] = out[..., 2] = np.where(a > 0, shade, np.where(fill > 0, 0.82, 0.13))
        # down to the icon's size (2x2 box filter)
        out = out.reshape(size, 2, size, 2, 4).mean(axis=(1, 3))
        o = bpy.data.images.new("I9", size, size, alpha=True); o.pixels = out.ravel()
        o.filepath_raw = os.path.join(ICONS, name + ".png"); o.file_format = 'PNG'; o.save(); bpy.data.images.remove(o)
    cam.data.type = 'PERSP'

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build()
    if "render" in args: render()
    if "export" in args: export()
    if "icons" in args: icons()
