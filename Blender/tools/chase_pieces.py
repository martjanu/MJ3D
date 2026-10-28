# Chapter V, Act 4 (the chase over the roofs, 2026-10-28): the walkable pieces of the roof route in Vellmark.
#   CH_Ladder    a roofer's ladder, leaning: foot at the origin, top resting 1 m toward +Y at 5.7 m (a 5.2 m roof + parapet)
#   CH_Plank     a plank bridge between two roofs: three boards on cleats, rope-lashed ends; origin = centre of the top
#                surface, runs along Y, 6.6 m long, 0.9 m wide
#   CH_YardWall  a stone wall closing an alley: 3.6 m long (X), 3 m high, coping and footing; origin at the bottom centre
#   CH_YardGate  the same wall with a barred iron gate under a stone arch, padlocked shut
# Everything faces -Y (Unity +Z), in the Vellmark prop palette (Prop_* materials, remapped in Unity by VellmarkAct2).
# Run in Blender with Blender/Chase_Pieces.blend open: exec(open(r"...\chase_pieces.py").read()); build_all(); render_all()
import bpy, bmesh, math
from mathutils import Vector, Matrix

OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\Vellmark\Chase"
PREV = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"
NAMES = ["CH_Ladder", "CH_Plank", "CH_YardWall", "CH_YardGate"]

def M(name): return bpy.data.materials[name]

def new_obj(name, mats):
    old = bpy.data.objects.get(name)
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new(name + "_Mesh")
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for m in mats: me.materials.append(M(m))
    return ob

def box(bm, c, s, mi, rot=None):
    r = bmesh.ops.create_cube(bm, size=1.0)
    vs = r["verts"]
    bmesh.ops.scale(bm, vec=Vector(s), verts=vs)
    if rot is not None: bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=rot, verts=vs)
    bmesh.ops.translate(bm, vec=Vector(c), verts=vs)
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi
    return vs

def cyl(bm, a, b, r, mi, n=8):
    a, b = Vector(a), Vector(b); d = b - a
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=d.length)
    vs = res["verts"]
    rot = d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=rot, verts=vs)
    bmesh.ops.translate(bm, vec=(a + b) / 2, verts=vs)
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi
    return vs

def finish(ob, bm, bevel=0.012):
    bm.to_mesh(ob.data); bm.free()
    for p in ob.data.polygons: p.use_smooth = False
    if bevel:
        m = ob.modifiers.new("Bevel", 'BEVEL'); m.width = bevel; m.segments = 2; m.limit_method = 'ANGLE'
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        bpy.ops.object.modifier_apply(modifier="Bevel")
    return ob

# ---------------------------------------------------------------- the ladder

def ladder():
    ob = new_obj("CH_Ladder", ["Prop_Wood", "Prop_Rope", "Prop_Iron"])
    bm = bmesh.new()
    foot, top = Vector((0, 0, 0)), Vector((0, 1.0, 5.7))
    up = (top - foot).normalized()
    tilt = Matrix.Rotation(math.atan2(1.0, 5.7), 4, 'X') @ Matrix.Rotation(0, 4, 'Z')
    tilt = Matrix.Rotation(-math.atan2(1.0, 5.7), 4, 'X')
    L = (top - foot).length
    for sx in (-0.27, 0.27):
        c = foot + up * (L / 2) + Vector((sx, 0, 0))
        box(bm, c, (0.075, 0.1, L + 0.1), 0, tilt)
    n = int((L - 0.3) / 0.3)
    for i in range(n):
        p = foot + up * (0.3 + i * 0.3)
        cyl(bm, p + Vector((-0.3, 0, 0)), p + Vector((0.3, 0, 0)), 0.024, 0)
        if i % 4 == 0:   # rope lashings at every fourth rung
            for sx in (-0.27, 0.27): cyl(bm, p + Vector((sx - 0.05, 0, 0)), p + Vector((sx + 0.05, 0, 0)), 0.06, 1)
    # iron hooks over the parapet, and iron shoes at the foot
    for sx in (-0.27, 0.27):
        t = top + Vector((sx, 0, 0))
        box(bm, t + Vector((0, 0.18, 0.05)), (0.04, 0.4, 0.04), 2)
        box(bm, t + Vector((0, 0.38, -0.1)), (0.04, 0.04, 0.3), 2)
        box(bm, Vector((sx, 0, 0.06)), (0.11, 0.14, 0.12), 2)
    return finish(ob, bm, 0.008)

# ---------------------------------------------------------------- the plank bridge

def plank():
    ob = new_obj("CH_Plank", ["Prop_Plank", "Prop_DarkWood", "Prop_Rope"])
    bm = bmesh.new()
    Lp = 6.6
    for i, x in enumerate((-0.3, 0.0, 0.3)):
        box(bm, (x, (i - 1) * 0.04, -0.03), (0.28, Lp - abs(i - 1) * 0.12, 0.06), 0)   # three boards, not quite even
    for y in (-2.9, -1.0, 1.0, 2.9):
        box(bm, (0, y, -0.1), (0.96, 0.12, 0.08), 1)                                    # cleats underneath
    for y in (-3.1, 3.1):
        for x in (-0.45, 0.45):
            cyl(bm, (x, y - 0.06, -0.08), (x, y + 0.06, -0.08), 0.07, 2)                # the lashings round the end cleats
        box(bm, (0, y, -0.08), (0.96, 0.1, 0.1), 2)
    return finish(ob, bm, 0.01)

# ---------------------------------------------------------------- the yard wall and gate

def wall_body(bm, length, height, arch=None):
    """Courses of grey stone, a footing and a coping; arch = (half width, springing height) leaves a round-headed opening."""
    t = 0.5
    course = 0.5
    rows = int(height / course)
    def open_at(x, z):
        if not arch: return False
        hw, spring = arch
        if abs(x) >= hw: return False
        return z < spring or (x * x + (z - spring) ** 2) < hw * hw
    for r in range(rows):
        z0 = r * course
        off = 0.3 if r % 2 else 0.0
        x = -length / 2 - off
        while x < length / 2:
            w = 0.9 if (r + int(x * 3)) % 3 else 0.6
            x0, x1 = max(x, -length / 2), min(x + w, length / 2)
            # cut the block where it meets the opening: keep the parts left and right of it
            segs = [(x0, x1)]
            if arch:
                cuts = [xx / 20.0 for xx in range(int(x0 * 20), int(x1 * 20) + 1)]
                segs, cur = [], None
                for xx in cuts + [x1]:
                    xx = min(max(xx, x0), x1)
                    o = open_at(xx, z0 + 0.05) or open_at(xx, z0 + course - 0.05)
                    if not o and cur is None: cur = xx
                    if o and cur is not None: segs.append((cur, xx)); cur = None
                if cur is not None: segs.append((cur, x1))
            for a, b in segs:
                if b - a > 0.08: box(bm, ((a + b) / 2, 0, z0 + course / 2), (b - a - 0.02, t, course - 0.02), 0)
            x += w
    box(bm, (0, 0, 0.12), (length + 0.12, t + 0.14, 0.24), 0)                 # footing
    box(bm, (0, 0, rows * course + 0.08), (length + 0.1, t + 0.16, 0.16), 0)  # coping
    for sx in (-1, 1):                                                       # end piers
        box(bm, (sx * (length / 2 - 0.2), 0, rows * course / 2 + 0.1), (0.42, t + 0.12, rows * course + 0.2), 0)

def yard_wall():
    ob = new_obj("CH_YardWall", ["Prop_Stone"])
    bm = bmesh.new()
    wall_body(bm, 3.6, 3.0)
    return finish(ob, bm, 0.02)

def yard_gate():
    ob = new_obj("CH_YardGate", ["Prop_Stone", "Prop_Iron"])
    bm = bmesh.new()
    hw, spring = 0.75, 1.8
    wall_body(bm, 3.6, 3.0, arch=(hw, spring))
    # the arch: voussoirs round the half circle, and the jambs below it
    n = 9
    for i in range(n):
        a = math.pi * (i + 0.5) / n
        c = Vector((math.cos(a) * (hw + 0.13), 0, spring + math.sin(a) * (hw + 0.13)))
        box(bm, c, (0.22, 0.58, 0.28), 0, Matrix.Rotation(-(a - math.pi / 2), 4, 'Y'))
    for sx in (-1, 1): box(bm, (sx * (hw + 0.13), 0, spring / 2), (0.26, 0.58, spring), 0)
    # the gate: bars rising to the arch, spear tips, a frame and two rails
    y = -0.02
    box(bm, (0, y, 0.06), (2 * hw, 0.06, 0.06), 1)
    box(bm, (0, y, 0.85), (2 * hw, 0.05, 0.06), 1)
    box(bm, (0, y, spring), (2 * hw, 0.05, 0.06), 1)
    nb = 9
    for i in range(nb):
        x = -hw + 0.09 + i * (2 * hw - 0.18) / (nb - 1)
        top = spring + math.sqrt(max(0.0, (hw - 0.04) ** 2 - x * x)) - 0.08
        cyl(bm, (x, y, 0.0), (x, y, top), 0.018, 1, 6)
        r = bmesh.ops.create_cone(bm, cap_ends=True, segments=4, radius1=0.035, radius2=0.0, depth=0.1)
        bmesh.ops.translate(bm, vec=Vector((x, y, top + 0.05)), verts=r["verts"])
        for f in {f for v in r["verts"] for f in v.link_faces}: f.material_index = 1
    # a hasp across the meeting bars and a padlock hanging from it
    box(bm, (0.0, y - 0.05, 0.95), (0.3, 0.03, 0.05), 1)
    box(bm, (0.0, y - 0.07, 0.86), (0.11, 0.05, 0.13), 1)
    cyl(bm, (-0.035, y - 0.07, 0.93), (0.035, y - 0.07, 0.93), 0.012, 1, 6)
    return finish(ob, bm, 0.015)

def build_all():
    for f in (ladder, plank, yard_wall, yard_gate): f()
    # lay them out for the preview
    for name, x in zip(NAMES, (-4.5, -1.5, 2.0, 6.5)):
        bpy.data.objects[name].location = (x, 0, 0.0 if name != "CH_Plank" else 0.6)
    return {n: len(bpy.data.objects[n].data.polygons) for n in NAMES}

def render_all():
    sc = bpy.context.scene; sc.render.resolution_x = 1400; sc.render.resolution_y = 800
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.55, 0.6, 0.68)
    sun = bpy.data.objects["Sun"]; sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sun.data.energy = 4
    cam = bpy.data.objects["PreviewCam"]; cam.data.lens = 35
    for tag, loc in (("front", (3.0, -13.0, 4.0)), ("back", (-3.0, 12.0, 5.0))):
        cam.location = loc
        d = Vector((1.0, 0, 1.8)) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = PREV + r"\chase_pieces_" + tag + ".png"
        bpy.ops.render.render(write_still=True)

def export_all():
    import os
    os.makedirs(OUT, exist_ok=True)
    for n in NAMES:
        ob = bpy.data.objects[n]; keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        bpy.ops.export_scene.fbx(filepath=OUT + "\\" + n + ".fbx", use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep
