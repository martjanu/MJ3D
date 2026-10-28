# Ashvale's south gate (2026-10-28, left from the town walls): the closed gate leaves under AVW_GateArch, replacing the
# builder's box (Town/South Gate/Gate, 6 x 3.6 x 0.4 m). Two oak leaves of vertical planks meeting in the middle, three
# iron bands with strap hinges ending in curls, rows of studs, a ring pull on each leaf outside; Z-braces and a drop bar
# in its brackets inside. Origin at the bottom centre, outside = -Y (Unity +Z). Iron uses AVW_Iron (the town walls'
# material, remapped in Unity onto Walls/Materials).
# Run in Blender with Blender/Town_Gate.blend open: exec(open(r"...\town_gate.py").read()); build(); render()
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = r"C:\Users\Administrator\Documents\GitHub\MJ3D\MJ3D\Assets\_Game\Art\Props\Ashvale\Walls"
PREV = r"C:\Users\Administrator\Documents\GitHub\MJ3D\Blender\previews"
W, H, T = 6.0, 3.6, 0.22

def mat(name, c, rough=0.8, metal=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = tuple(c) + (1,)
    return m

def tag(vs, mi):
    for f in {f for v in vs for f in v.link_faces}: f.material_index = mi

def box(bm, c, s, mi, rot=None):
    vs = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=Vector(s), verts=vs)
    if rot is not None: bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=rot, verts=vs)
    bmesh.ops.translate(bm, vec=Vector(c), verts=vs); tag(vs, mi)
    return vs

def cyl(bm, a, b, r, mi, n=8):
    a, b = Vector(a), Vector(b); d = b - a
    vs = bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r, depth=d.length)["verts"]
    bmesh.ops.rotate(bm, cent=Vector((0, 0, 0)), matrix=d.normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4(), verts=vs)
    bmesh.ops.translate(bm, vec=(a + b) / 2, verts=vs); tag(vs, mi)
    return vs

def torus(bm, c, R, r, mi, n=14, m=6):
    ring = []
    for i in range(n):
        a = 2 * math.pi * i / n
        row = []
        for j in range(m):
            b = 2 * math.pi * j / m
            p = Vector(((R + r * math.cos(b)) * math.cos(a), r * math.sin(b), (R + r * math.cos(b)) * math.sin(a)))
            row.append(bm.verts.new(c + p))
        ring.append(row)
    for i in range(n):
        for j in range(m):
            f = bm.faces.new((ring[i][j], ring[(i + 1) % n][j], ring[(i + 1) % n][(j + 1) % m], ring[i][(j + 1) % m]))
            f.material_index = mi

def build():
    old = bpy.data.objects.get("AVW_Gate")
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new("AVW_Gate"); ob = bpy.data.objects.new("AVW_Gate", me)
    bpy.context.scene.collection.objects.link(ob)
    for m in (mat("AVG_Oak", (0.36, 0.24, 0.14)), mat("AVG_OakDark", (0.24, 0.16, 0.09)), mat("AVW_Iron", (0.14, 0.14, 0.15), 0.5, 0.7)):
        me.materials.append(m)
    bm = bmesh.new()
    leaf = W / 2 - 0.02
    for side in (-1, 1):
        cx = side * (leaf / 2 + 0.01)
        # planks, a little uneven in length; edge to edge (the bevel and the two oaks mark the seams) so no light
        # shows through
        n = 7
        for k in range(n):
            pw = leaf / n
            x = cx - leaf / 2 + pw * (k + 0.5)
            box(bm, (x, 0, H / 2 - (0.02 if k % 3 == 1 else 0)), (pw, T, H - (0.04 if k % 3 == 1 else 0)), k % 2)
        # inside (+Y): rails and a Z-brace
        for z in (0.45, H - 0.45):
            box(bm, (cx, T / 2 + 0.04, z), (leaf - 0.1, 0.08, 0.22), 1)
        ang = math.atan2(H - 0.9, leaf - 0.3)
        # (low at the hinge side, the outer edge, rising to the meeting edge: it holds the leaf up)
        box(bm, (cx, T / 2 + 0.04, H / 2), (math.hypot(leaf - 0.3, H - 0.9), 0.08, 0.2), 1, Matrix.Rotation(side * ang, 4, 'Y'))
        # outside (-Y): three iron bands with strap hinges ending in curls at the outer edge, and studs
        for z in (0.55, H / 2, H - 0.55):
            box(bm, (cx, -T / 2 - 0.012, z), (leaf - 0.06, 0.025, 0.11), 2)
            ex = cx + side * (leaf / 2 - 0.05)
            torus(bm, Vector((ex - side * 0.02, -T / 2 - 0.02, z + 0.11)), 0.07, 0.016, 2)
            for k in range(7):
                x = cx - leaf / 2 + 0.2 + k * (leaf - 0.4) / 6
                cyl(bm, (x, -T / 2 - 0.02, z), (x, -T / 2 - 0.05, z), 0.022, 2, 6)
        # the ring pull near the meeting edge
        rx = side * 0.35
        cyl(bm, (rx, -T / 2, 1.35), (rx, -T / 2 - 0.05, 1.35), 0.06, 2, 10)
        torus(bm, Vector((rx, -T / 2 - 0.07, 1.22)), 0.11, 0.018, 2)
        # inside brackets for the drop bar
        for bx in (cx - side * 0.6, cx + side * 0.9):
            box(bm, (bx, T / 2 + 0.12, H * 0.55), (0.08, 0.16, 0.24), 2)
    # the drop bar across both leaves, inside
    box(bm, (0, T / 2 + 0.16, H * 0.55 + 0.04), (W * 0.62, 0.12, 0.14), 1)
    # iron edge cap where the leaves meet
    box(bm, (0, -T / 2 - 0.01, H / 2), (0.06, 0.03, H - 0.1), 2)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    mod = ob.modifiers.new("Bevel", 'BEVEL'); mod.width = 0.01; mod.segments = 1; mod.limit_method = 'ANGLE'
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier="Bevel")
    return len(me.polygons)

ARCH_RX, ARCH_SPRING, ARCH_CROWN = 3.5, 3.0, 4.6

def arch_half(z):
    """half the arch opening's width at height z"""
    k = (z - ARCH_SPRING) / (ARCH_CROWN - ARCH_SPRING)
    return ARCH_RX * math.sqrt(max(0.0, 1 - k * k)) if z > ARCH_SPRING else ARCH_RX

def arch_z(x):
    """the arch opening's height above x"""
    k = min(1.0, abs(x) / ARCH_RX)
    return ARCH_SPRING + (ARCH_CROWN - ARCH_SPRING) * math.sqrt(1 - k * k)

def build_infill():
    old = bpy.data.objects.get("AVW_GateInfill")
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new("AVW_GateInfill"); ob = bpy.data.objects.new("AVW_GateInfill", me)
    bpy.context.scene.collection.objects.link(ob)
    for m in (mat("AVG_Oak", (0.36, 0.24, 0.14)), mat("AVG_OakDark", (0.24, 0.16, 0.09)), mat("AVW_Iron", (0.14, 0.14, 0.15), 0.5, 0.7)):
        me.materials.append(m)
    bm = bmesh.new()
    # the lintel beam over the leaves, into the arch's sides
    z0 = H - 0.08   # overlaps the leaves' uneven top so no light shows between them
    box(bm, (0, 0, z0 + 0.13), (2 * arch_half(z0 + 0.26) + 0.1, T + 0.1, 0.26), 1)
    # vertical planks like the leaves' below, standing on the lintel; each top follows the arch's curve and runs
    # 8 cm on into the stone so no sky shows along it
    zb = z0 + 0.26; pw = 0.4; n = int(math.ceil(2 * ARCH_RX / pw))
    for i in range(n):
        x0 = -n * pw / 2 + i * pw; x1 = x0 + pw   # edge to edge (the two oaks mark the seams): light shouldn't show through
        if arch_z(min(abs(x0), abs(x1))) + 0.08 <= zb + 0.05: continue
        vs = box(bm, ((x0 + x1) / 2, 0.02, zb + 0.5), (x1 - x0, T - 0.04, 1.0), i % 2)
        for v in vs:
            if v.co.z > zb + 0.5: v.co.z = max(zb + 0.05, arch_z(v.co.x) + 0.08)
    # outside: a vertical iron strap down the middle and two slanted ones, studs along the lintel
    box(bm, (0, -T / 2 - 0.01, (z0 + ARCH_CROWN - 0.12) / 2), (0.1, 0.025, ARCH_CROWN - 0.12 - z0), 2)
    for side in (-1, 1):
        a = math.radians(32)
        box(bm, (side * 1.3, -T / 2 - 0.01, z0 + 0.55), (0.09, 0.025, 1.0), 2, Matrix.Rotation(side * a, 4, 'Y'))
    for i in range(9):
        x = -2.8 + i * 0.7
        cyl(bm, (x, -T / 2 - 0.06, z0 + 0.13), (x, -T / 2 - 0.09, z0 + 0.13), 0.025, 2, 6)
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = False
    mod = ob.modifiers.new("Bevel", 'BEVEL'); mod.width = 0.01; mod.segments = 1; mod.limit_method = 'ANGLE'
    bpy.context.view_layer.objects.active = ob; bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier="Bevel")
    return len(me.polygons)

def arch_outline():
    """a thin stand-in of the arch's opening for the preview only (not exported)"""
    old = bpy.data.objects.get("PREVIEW_Arch")
    if old: bpy.data.objects.remove(old, do_unlink=True)
    me = bpy.data.meshes.new("PREVIEW_Arch"); ob = bpy.data.objects.new("PREVIEW_Arch", me)
    bpy.context.scene.collection.objects.link(ob)
    me.materials.append(mat("PREVIEW_Stone", (0.55, 0.53, 0.5)))
    bm = bmesh.new()
    pts = [(math.cos(a) * ARCH_RX, ARCH_SPRING + math.sin(a) * (ARCH_CROWN - ARCH_SPRING)) for a in [k * math.pi / 24 for k in range(25)]]
    for i in range(len(pts) - 1):
        (x0, z0), (x1, z1) = pts[i], pts[i + 1]
        c = ((x0 + x1) / 2, 0, (z0 + z1) / 2 + 0.25); L = math.hypot(x1 - x0, z1 - z0); ang = math.atan2(z1 - z0, x1 - x0)
        box(bm, c, (L + 0.05, 1.0, 0.5), 0, Matrix.Rotation(-ang, 4, 'Y'))
    for side in (-1, 1): box(bm, (side * (ARCH_RX + 0.25), 0, ARCH_SPRING / 2), (0.5, 1.0, ARCH_SPRING), 0)
    bm.to_mesh(me); bm.free()
    return ob

def render():
    sc = bpy.context.scene; sc.render.resolution_x = 1300; sc.render.resolution_y = 800
    if sc.world is None: sc.world = bpy.data.worlds.new("World")
    sc.world.color = (0.55, 0.6, 0.68)
    cam = bpy.data.objects.get("PrevCam") or bpy.data.objects.new("PrevCam", bpy.data.cameras.new("PrevCam"))
    if cam.name not in sc.collection.objects: sc.collection.objects.link(cam)
    sun = bpy.data.objects.get("PrevSun") or bpy.data.objects.new("PrevSun", bpy.data.lights.new("PrevSun", 'SUN'))
    if sun.name not in sc.collection.objects: sc.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(55), 0, math.radians(-25)); sun.data.energy = 4
    sc.camera = cam; cam.data.lens = 35
    for tag_, loc in (("front", (2.5, -9.0, 2.4)), ("back", (-3.0, 8.0, 2.6)), ("close", (1.2, -3.2, 1.6))):
        sun.rotation_euler = (math.radians(55), 0, math.radians(-25 if tag_ != "back" else 155))
        cam.location = loc; d = Vector((0, 0, 1.6)) - cam.location; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREV, "town_gate_" + tag_ + ".png"); bpy.ops.render.render(write_still=True)

def export(names=("AVW_Gate",)):
    os.makedirs(OUT, exist_ok=True)
    for n in names:
        ob = bpy.data.objects[n]
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
        bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, n + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
