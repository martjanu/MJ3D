# Chapter VIII, the weapons Emberfall makes (2026-10-29), and the two pickaxes: held models in the game's chunky style.
#   item_c8_greyspine_sword   Odran's broadsword: a wide steel blade, a squared guard, leather grip, a blue stone in the pommel
#   item_c8_silver_sabre      a curved silver blade, a shell guard, dark grip
#   item_c8_mountain_axe      a long ash haft, a broad bearded axe head with a back spike
#   item_c8_crystal_staff     the tower's staff: dark wood, iron claws holding a blue crystal
#   item_pickaxe_stone        a grey stone head lashed to a haft
#   item_pickaxe_iron         a curved iron head with two points
# Each is an empty named after the item with its mesh under it; the grip (where the fist closes) is the origin and the
# weapon runs up +Z (Unity +Y), so HeldGear can hang it in the hand as it is (real size, metres).
# Run headless: blender -b Blender/Homestead_Animals.blend --python tools/ch8_weapons.py -- build render export
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
exec(open(ROOT + r"\Blender\tools\ch2_creatures.py").read())
PREV = ROOT + r"\Blender\previews"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\HeldWeapons"
SAVE = ROOT + r"\Blender\Ch8_Weapons.blend"

def mats():
    return dict(
        steel=mat("W_Steel", (0.72, 0.74, 0.78), 0.3, 0.8), iron=mat("W_Iron", (0.45, 0.46, 0.5), 0.45, 0.7),
        silver=mat("W_Silver", (0.74, 0.77, 0.82), 0.25, 0.9), leather=mat("W_Leather", (0.3, 0.18, 0.1), 0.8),
        dark=mat("W_DarkLeather", (0.12, 0.1, 0.1), 0.8), wood=mat("W_Wood", (0.45, 0.3, 0.17), 0.8),
        darkwood=mat("W_DarkWood", (0.24, 0.15, 0.09), 0.8), stone=mat("W_Stone", (0.5, 0.49, 0.47), 0.9),
        rope=mat("W_Rope", (0.62, 0.52, 0.35), 0.9), gem=mat("W_BlueGem", (0.3, 0.55, 1.0), 0.15),
        crystal=mat("W_Crystal", (0.55, 0.8, 1.0), 0.1, 0.0, emit=(0.35, 0.6, 1.0)))

def sword(at, M):
    c = collection("C_c8_sword"); ox = V(*at); r = root("item_c8_greyspine_sword", c, ox)
    m = Mesh("Sword")
    m.tube(M["leather"], [ox + V(0, 0, -0.1), ox + V(0, 0, 0.12)], [0.026, 0.026], n=8)          # the grip
    m.ellipsoid(M["steel"], ox + V(0, 0, -0.13), (0.04, 0.04, 0.035), seg=(10, 6))              # the pommel
    m.ellipsoid(M["gem"], ox + V(0, -0.03, -0.13), (0.018, 0.012, 0.018), seg=(8, 5))           # its blue stone
    m.box(M["steel"], ox + V(0, 0, 0.14), (0.26, 0.05, 0.04))                                  # the squared guard
    m.box(M["steel"], ox + V(0, 0, 0.55), (0.075, 0.016, 0.8))                                  # the wide blade
    m.cone(M["steel"], ox + V(0, 0, 0.95), ox + V(0, 0, 1.05), 0.05, 4)                         # its point
    m.box(M["iron"], ox + V(0, -0.009, 0.5), (0.018, 0.004, 0.62))                              # the fuller
    m.build(r, ox, c); return r

def sabre(at, M):
    c = collection("C_c8_sabre"); ox = V(*at); r = root("item_c8_silver_sabre", c, ox)
    m = Mesh("Sabre")
    m.tube(M["dark"], [ox + V(0, 0, -0.09), ox + V(0, 0, 0.1)], [0.022, 0.022], n=8)
    m.ellipsoid(M["silver"], ox + V(0, 0, -0.11), (0.028, 0.028, 0.025), seg=(8, 5))
    m.ellipsoid(M["silver"], ox + V(0, -0.02, 0.12), (0.07, 0.035, 0.03), seg=(10, 6))         # the shell guard
    n = 8
    for k in range(n):                                                                           # the curved blade, in segments
        t0, t1 = k / n, (k + 1) / n
        a = ox + V(0.16 * t0 * t0, 0, 0.14 + t0 * 0.74); b = ox + V(0.16 * t1 * t1, 0, 0.14 + t1 * 0.74)
        mid = (a + b) / 2; d = b - a
        ang = math.degrees(math.atan2(d.x, d.z))
        m.box(M["silver"], mid, (0.07 * (1 - 0.5 * t1) + 0.014, 0.016, d.length * 1.08), rot=(0, ang, 0))
        m.box(M["iron"], mid + V(0, -0.009, 0), (0.012, 0.004, d.length * 1.0), rot=(0, ang, 0))   # the back edge
    m.build(r, ox, c); return r

def axe(at, M):
    c = collection("C_c8_axe"); ox = V(*at); r = root("item_c8_mountain_axe", c, ox)
    m = Mesh("Axe")
    m.tube(M["wood"], [ox + V(0, 0, -0.2), ox + V(0, 0, 1.0)], [0.03, 0.028], n=8)                # the long haft
    for z in (-0.12, -0.02): m.tube(M["leather"], [ox + V(0, 0, z), ox + V(0, 0, z + 0.06)], [0.034, 0.034], n=8)
    m.box(M["iron"], ox + V(0.05, 0, 0.88), (0.12, 0.05, 0.12))                                   # the eye
    m.box(M["steel"], ox + V(0.13, 0, 0.87), (0.14, 0.03, 0.12))                                   # the head
    m.box(M["steel"], ox + V(0.21, 0, 0.84), (0.06, 0.026, 0.22))                                   # flaring
    m.box(M["steel"], ox + V(0.255, 0, 0.82), (0.04, 0.022, 0.32))                                  # the bearded edge
    m.cone(M["iron"], ox + V(-0.02, 0, 0.88), ox + V(-0.16, 0, 0.88), 0.035, 6)                   # the back spike
    m.build(r, ox, c); return r

def staff(at, M):
    c = collection("C_c8_staff"); ox = V(*at); r = root("item_c8_crystal_staff", c, ox)
    m = Mesh("Staff")
    m.tube(M["darkwood"], [ox + V(0, 0, -0.25), ox + V(0.01, 0, 0.6), ox + V(0, 0, 1.3)], [0.028, 0.026, 0.03], n=8)
    m.tube(M["iron"], [ox + V(0, 0, 1.28), ox + V(0, 0, 1.34)], [0.045, 0.045], n=8)
    for k in range(3):                                                                             # the iron claws
        a = math.radians(k * 120)
        m.cone(M["iron"], ox + V(math.cos(a) * 0.03, math.sin(a) * 0.03, 1.33), ox + V(math.cos(a) * 0.07, math.sin(a) * 0.07, 1.5), 0.014, 5)
    m.ellipsoid(M["crystal"], ox + V(0, 0, 1.47), (0.05, 0.05, 0.11), seg=(6, 4))                 # the blue crystal
    m.build(r, ox, c); return r

def pick(at, M, iron):
    name = "item_pickaxe_iron" if iron else "item_pickaxe_stone"
    c = collection("C_" + name); ox = V(*at); r = root(name, c, ox)
    m = Mesh("Pick")
    m.tube(M["wood"], [ox + V(0, 0, -0.15), ox + V(0, 0, 0.8)], [0.03, 0.03], n=8)
    if iron:
        m.box(M["iron"], ox + V(0, 0, 0.78), (0.07, 0.06, 0.08))
        for s in (-1, 1):
            m.tube(M["iron"], [ox + V(0, 0, 0.78), ox + V(s * 0.16, 0, 0.76), ox + V(s * 0.3, 0, 0.7)], [0.035, 0.028, 0.012], n=6)
    else:
        m.ellipsoid(M["stone"], ox + V(0.04, 0, 0.78), (0.2, 0.05, 0.06), seg=(10, 6), smooth=False)
        m.cone(M["stone"], ox + V(0.2, 0, 0.78), ox + V(0.3, 0, 0.74), 0.04, 5)
        for z in (0.73, 0.83): m.tube(M["rope"], [ox + V(-0.04, 0, z), ox + V(0.04, 0, z)], [0.034, 0.034], n=6)   # the lashing
    m.build(r, ox, c); return r

NAMES = ("item_c8_greyspine_sword", "item_c8_silver_sabre", "item_c8_mountain_axe", "item_c8_crystal_staff", "item_pickaxe_stone", "item_pickaxe_iron")

def build():
    for n in NAMES:
        old = bpy.data.objects.get(n)
        if old:
            for o in [old] + list(old.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
    M = mats()
    sword((20, 0, 0), M); sabre((21, 0, 0), M); axe((22, 0, 0), M); staff((23, 0, 0), M); pick((24, 0, 0), M, False); pick((25, 0, 0), M, True)
    bpy.ops.wm.save_as_mainfile(filepath=SAVE)

def render():
    """all six in a row, from the front and from the side (Blender/previews/ch8_weapons.png)"""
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
            r = bpy.data.objects[name]
            parts = [r] + list(r.children_recursive)
            show = {o.name for o in parts}
            for o in bpy.data.objects:
                if o.type == 'MESH': o.hide_render = o.name not in show
            cs = [o.matrix_world @ Vector(c) for o in parts if o.type == 'MESH' for c in o.bound_box]
            mn = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs))); mx = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
            c = (mn + mx) / 2; rad = (mx - mn).length / 2
            cam.location = c + Vector(vd).normalized() * rad * 3.2
            cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(PREV, "c8w_" + name + str(vi) + ".png")
            bpy.ops.render.render(write_still=True); files.append(sc.render.filepath)
        rows.append(files)
    big = np.zeros((h * len(rows), w * len(rows[0]), 4), dtype=np.float32); big[..., 3] = 1
    for ri, files in enumerate(rows):
        y0 = (len(rows) - 1 - ri) * h
        for k, f in enumerate(files):
            img = bpy.data.images.load(f, check_existing=False)
            big[y0:y0 + h, k * w:(k + 1) * w] = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
            bpy.data.images.remove(img); os.remove(f)
    out = bpy.data.images.new("W8", w * len(rows[0]), h * len(rows)); out.pixels = big.ravel()
    out.filepath_raw = os.path.join(PREV, "ch8_weapons.png"); out.file_format = 'PNG'; out.save(); bpy.data.images.remove(out)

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

if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    if "build" in args: build()
    if "render" in args: render()
    if "export" in args: export()
