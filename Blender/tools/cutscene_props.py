# Cutscene props that were still primitive shapes (cc-fork's check, 2026-10-28), built to the sizes the game uses:
#   CP_BoardingPlank  the ghost galleon's boarding plank (3,9 and the voyage fight): four weathered black boards on
#                     cleats, iron spikes under the far end that bite into the rail; 2 m wide, 8 m long (the game
#                     stretches it to the gap), origin the middle of its top
#   CP_Boat           the scene boat (4,8 and 4,9): clinker strakes, keel, stem post, transom, three thwarts, thole pins;
#                     1.25 m beam, 3.2 m long, bow toward -Y (Unity +Z), origin on the keel's middle
#   CP_Oar            one oar: origin at the pivot (the thole pin), the handle 0.35 m up (+Z), the loom down to -1.5 m and
#                     a flat blade to -2.2 m (as RowingPose expects)
#   CP_Bundle         the survivor's canvas bundle (4,1): canvas wrapped and roped round an iron-bound box, a small cask's
#                     end showing; 0.9 x 0.5 x 0.7 m, origin its middle
#   CP_Debris_A/B/C   Sunwell's falling debris: a block of mud bricks, a broken roof beam (viga) with its end splintered,
#                     a lump of adobe; about 1 m, origin their middle
# Run in Blender with Blender/Cutscene_Props.blend open: exec(...); build_all(); render_all(); after approval export_all()
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

ROOT = r"C:\Users\Administrator\Documents\GitHub\MJ3D"
OUT = ROOT + r"\MJ3D\Assets\_Game\Art\Resources\CutsceneProps"
PREV = ROOT + r"\Blender\previews"
NAMES = ["CP_BoardingPlank", "CP_Boat", "CP_Oar", "CP_Bundle", "CP_Debris_A", "CP_Debris_B", "CP_Debris_C"]

def mat(name, c, rough=0.75, metal=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = tuple(c) + (1,)
    return m

def mats():
    return {
        "ghostwood": mat("CP_GhostWood", (0.2, 0.19, 0.16), 0.9), "ghostdark": mat("CP_GhostWoodDark", (0.12, 0.11, 0.1), 0.9),
        "iron": mat("CP_Iron", (0.16, 0.15, 0.15), 0.5, 0.6), "wood": mat("CP_Wood", (0.42, 0.3, 0.18), 0.8),
        "wooddark": mat("CP_WoodDark", (0.27, 0.18, 0.1), 0.8), "canvas": mat("CP_Canvas", (0.62, 0.55, 0.42), 0.95),
        "rope": mat("CP_Rope", (0.55, 0.45, 0.3), 0.9), "adobe": mat("CP_Adobe", (0.72, 0.55, 0.38), 0.95),
        "adobedark": mat("CP_AdobeDark", (0.55, 0.4, 0.27), 0.95), "barnacle": mat("CP_Barnacle", (0.55, 0.57, 0.5), 0.9),
    }

def new_obj(name, mlist):
    old = bpy.data.objects.get(name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name + "_Mesh"); ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for m in mlist: me.materials.append(m)
    return ob

def tag(vs, mi):
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi

def box(bm, c, s, mi, rot=None):
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=Vector(s), verts=vs)
    if rot is not None: bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=rot, verts=vs)
    bmesh.ops.translate(bm, vec=Vector(c), verts=vs); tag(vs, mi)
    return vs

def cyl(bm, a, b, r, mi, n=10, r2=None):
    a, b = Vector(a), Vector(b); d = b - a
    vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=d.length)["verts"]
    bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(bm, vec=(a + b) / 2, verts=vs); tag(vs, mi)
    return vs

def lump(bm, c, r, mi, seed, rough=0.25, sub=2):
    rnd = random.Random(seed)
    vs = bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=1.0)["verts"]
    for v in vs:
        k = 1 + rnd.uniform(-rough, rough)
        v.co = Vector((v.co.x * r[0] * k, v.co.y * r[1] * k, v.co.z * r[2] * k))
    bmesh.ops.translate(bm, vec=Vector(c), verts=vs); tag(vs, mi)
    return vs

def finish(ob, bm, bevel=0.012):
    bm.to_mesh(ob.data); bm.free()
    for p in ob.data.polygons: p.use_smooth = False
    if bevel:
        m = ob.modifiers.new("Bevel", 'BEVEL'); m.width = bevel; m.segments = 1; m.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        bpy.ops.object.modifier_apply(modifier="Bevel")
    return ob

# ---------------------------------------------------------------- the boarding plank

def boarding_plank(M):
    ob = new_obj("CP_BoardingPlank", [M["ghostwood"], M["ghostdark"], M["iron"], M["barnacle"]])
    bm = bmesh.new(); rnd = random.Random(3)
    L = 8.0
    for i in range(4):
        x = -0.75 + i * 0.5
        trim = rnd.uniform(0.0, 0.25)
        box(bm, (x, (trim - 0.1) / 2, -0.07), (0.47, L - trim - 0.1, 0.12), i % 2)            # four boards, ragged ends
    for k in range(9):
        y = -L / 2 + 0.5 + k * (L - 1.0) / 8
        box(bm, (0, y, -0.18), (2.05, 0.14, 0.1), 1)                                            # cleats under, every metre
        for x in (-0.7, -0.25, 0.25, 0.7): cyl(bm, (x, y, -0.005), (x, y, 0.015), 0.025, 2, 6)  # nail heads
    for x in (-0.85, -0.3, 0.3, 0.85):                                                          # spikes at the far end
        cyl(bm, (x, -L / 2 + 0.25, -0.12), (x, -L / 2 + 0.25, -0.5), 0.05, 2, 6, r2=0.005)
    for k in range(14):                                                                         # barnacles crusting the underside
        lump(bm, (rnd.uniform(-0.9, 0.9), rnd.uniform(-L / 2, L / 2), -0.14), (0.05, 0.05, 0.03), 3, k, 0.2, 1)
    return finish(ob, bm, 0.01)

# ---------------------------------------------------------------- the boat and its oar

def boat(M):
    ob = new_obj("CP_Boat", [M["wood"], M["wooddark"], M["iron"]])
    bm = bmesh.new()
    L, B = 3.2, 1.25
    # the strakes: four overlapping rows a side, each a ring of segments bent to the hull's plan
    rows = 4
    for side in (-1, 1):
        for r in range(rows):
            z0 = 0.06 + r * 0.12
            segs = 12; pts = []
            for i in range(segs + 1):
                t = i / segs; y = -L / 2 + t * L
                k = math.sin(math.pi * t) ** 0.6                     # full amidships, fine at the ends
                half = 0.18 + (B / 2 - 0.18) * k * (0.75 + 0.25 * r / (rows - 1))
                if t < 0.12: half *= t / 0.12 * 0.8 + 0.2            # the bow comes to the stem
                pts.append(Vector((side * half, y, z0 + 0.02 * (1 - k) * 4)))
            for i in range(segs):
                a, b = pts[i], pts[i + 1]
                c = (a + b) / 2; d = b - a
                rot = Matrix.Rotation(math.atan2(d.x, d.y) * -1, 4, 'Z') @ Matrix.Rotation(side * math.radians(14 + r * 4), 4, 'Y')
                box(bm, c, (0.035, d.length + 0.02, 0.15), r % 2, rot)
    box(bm, (0, 0, 0.03), (0.3, L - 0.3, 0.07), 1)                                        # keel / bottom board
    box(bm, (0, -L / 2 + 0.02, 0.3), (0.1, 0.12, 0.62), 1, Matrix.Rotation(math.radians(-18), 4, 'X'))   # stem post
    box(bm, (0, L / 2 - 0.08, 0.3), (0.62, 0.07, 0.5), 1)                                 # transom
    for t in (-0.9, 0.0, 0.9): box(bm, (0, t, 0.36), (1.15 - abs(t) * 0.35, 0.22, 0.05), 0)   # thwarts
    for side in (-1, 1):
        box(bm, (side * 0.6, 0, 0.52), (0.06, L * 0.8, 0.05), 1)                          # gunwales
        for dy in (0.0, 0.2): cyl(bm, (side * 0.6, 0.1 + dy - 0.1, 0.52), (side * 0.6, 0.1 + dy - 0.1, 0.68), 0.018, 0, 6)   # thole pins
    return finish(ob, bm, 0.008)

def oar(M):
    ob = new_obj("CP_Oar", [M["wood"], M["wooddark"]])
    bm = bmesh.new()
    cyl(bm, (0, 0, 0.35), (0, 0, 0.15), 0.028, 1, 8)            # the grip, worn dark
    cyl(bm, (0, 0, 0.15), (0, 0, -1.5), 0.034, 0, 8, r2=0.028)  # the loom
    blade = box(bm, (0, 0, -1.85), (0.04, 0.2, 0.72), 0)        # the blade, flat
    for v in blade:                                              # tapering into the loom
        if v.co.z > -1.6: v.co.y *= 0.4
    return finish(ob, bm, 0.006)

# ---------------------------------------------------------------- the bundle

def bundle(M):
    ob = new_obj("CP_Bundle", [M["canvas"], M["rope"], M["iron"], M["wooddark"]])
    bm = bmesh.new()
    lump(bm, (0, 0, 0), (0.45, 0.25, 0.33), 0, 7, 0.08, 2)                       # the canvas, lumpy over what's in it
    # the box inside shows at one end: its wooden corner and iron edge straps pushing the canvas out
    box(bm, (0.33, -0.06, 0.1), (0.16, 0.2, 0.2), 3)
    for dz in (-0.1, 0.1): box(bm, (0.33, -0.06, 0.1 + dz), (0.17, 0.21, 0.025), 2)
    for dy in (-0.16, 0.04): box(bm, (0.33, dy, 0.1), (0.17, 0.025, 0.21), 2)
    cyl(bm, (-0.36, 0.0, -0.08), (-0.5, 0.0, -0.08), 0.15, 3, 12)              # the cask's end showing
    cyl(bm, (-0.495, 0.0, -0.08), (-0.505, 0.0, -0.08), 0.155, 2, 12)          # its hoop
    for x in (-0.2, 0.15):                                                       # two ropes round it, tight on the canvas
        k = math.sqrt(max(0.0, 1 - (x / 0.45) ** 2))
        ry, rz = 0.25 * k + 0.012, 0.33 * k + 0.012
        for a in range(16):
            t0 = 2 * math.pi * a / 16; t1 = 2 * math.pi * (a + 1) / 16
            p0 = Vector((x, math.cos(t0) * ry, math.sin(t0) * rz)); p1 = Vector((x, math.cos(t1) * ry, math.sin(t1) * rz))
            cyl(bm, p0, p1, 0.018, 1, 5)
    return finish(ob, bm, 0)

# ---------------------------------------------------------------- the debris

def debris(M):
    # A: a block of mud bricks still mortared together, broken across
    a = new_obj("CP_Debris_A", [M["adobe"], M["adobedark"]]); bm = bmesh.new(); rnd = random.Random(11)
    for row in range(3):
        for i in range(3 - (row == 2)):
            box(bm, (-0.3 + i * 0.32 + (0.16 if row % 2 else 0), rnd.uniform(-0.02, 0.02), -0.18 + row * 0.17),
                (0.3, 0.42, 0.15), (i + row) % 2, Matrix.Rotation(rnd.uniform(-0.06, 0.06), 4, 'Y'))
    lump(bm, (0.0, 0.0, -0.1), (0.42, 0.18, 0.2), 1, 12, 0.3, 1)                # the mortar and crumble behind
    finish(a, bm, 0.02)
    # B: a roof beam (viga), the round log end and the other end splintered
    b = new_obj("CP_Debris_B", [M["wooddark"], M["wood"], M["adobe"]]); bm = bmesh.new()
    cyl(bm, (0, -0.6, 0), (0, 0.45, 0), 0.13, 0, 10)
    for k in range(7):
        ang = 2 * math.pi * k / 7
        cyl(bm, (math.cos(ang) * 0.07, 0.44, math.sin(ang) * 0.07), (math.cos(ang) * 0.06, 0.6 + (k % 3) * 0.08, math.sin(ang) * 0.06), 0.04, 1, 5, r2=0.005)
    lump(bm, (0.05, -0.2, 0.12), (0.16, 0.22, 0.07), 2, 21, 0.3, 1)              # a slab of roof mud still stuck on it
    finish(b, bm, 0.01)
    # C: a lump of adobe, cracked
    c = new_obj("CP_Debris_C", [M["adobe"], M["adobedark"]]); bm = bmesh.new()
    lump(bm, (0, 0, 0), (0.45, 0.38, 0.3), 0, 31, 0.28, 2)
    lump(bm, (0.2, -0.15, 0.15), (0.2, 0.18, 0.14), 1, 32, 0.3, 1)
    finish(c, bm, 0)
    return a, b, c

def build_all():
    M = mats()
    boarding_plank(M); boat(M); oar(M); bundle(M); debris(M)
    layout = {"CP_BoardingPlank": (-5, 0, 0.6), "CP_Boat": (0, 0, 0), "CP_Oar": (1.6, 0, 1.0), "CP_Bundle": (3.4, 0, 0.4),
              "CP_Debris_A": (5.2, -1, 0.3), "CP_Debris_B": (6.6, -0.5, 0.2), "CP_Debris_C": (5.6, 0.9, 0.35)}
    for n, p in layout.items(): bpy.data.objects[n].location = p
    return {n: len(bpy.data.objects[n].data.polygons) for n in NAMES}

def render_all():
    sc = bpy.context.scene; sc.render.resolution_x = 1400; sc.render.resolution_y = 800
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.55, 0.6, 0.68)
    cam = bpy.data.objects.get("PrevCam")
    if cam is None:
        cam = bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam")); sc.collection.objects.link(cam)
    sun = bpy.data.objects.get("PrevSun")
    if sun is None:
        sun = bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN')); sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 4
    sc.camera = cam; cam.data.lens = 32
    for tag_, loc, tgt in (("all", (1.0, -13.0, 6.5), (0.8, 0, 0.4)), ("boat", (2.6, -4.2, 2.6), (0.4, 0, 0.4)),
                           ("plank", (-2.0, -6.5, 3.0), (-5, 0, 0.5)), ("small", (6.6, -4.0, 2.0), (4.9, 0, 0.4))):
        cam.location = loc; d = Vector(tgt) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, "cutscene_props_" + tag_ + ".png")
        bpy.ops.render.render(write_still=True)

def export_all():
    os.makedirs(OUT, exist_ok=True)
    for n in NAMES:
        ob = bpy.data.objects[n]; keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, n + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep
