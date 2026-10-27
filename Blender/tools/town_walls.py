# Ashvale's town walls (2026-10-27): a wall section, a round tower and the gate arch, in the dressed stone of the
# Ashvale building kit. Run in Blender: exec(open(path).read()); build_all()
# Conventions (as the building kits): X along the wall, outside = -Y (the export turns it to Unity +Z), Z up, origin
# at the bottom centre. AVW_Wall: 4 m of wall, 1.8 m thick, 7 m to the walk + cap + merlons on the outer edge (the
# dresser stretches it along the wall). AVW_Tower: radius 3.2 m, 11 m to the walk, cone roof (the dresser scales it to
# each tower). AVW_GateArch: over a 7.2 m opening, the arch's underside at 4.6 m, 2.2 m thick.
import bpy, bmesh, math
from mathutils import Vector, Matrix

def mat(name, c, rough=0.85, metal=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = tuple(c) + (1,); b.inputs["Roughness"].default_value = rough; b.inputs["Metallic"].default_value = metal
    m.diffuse_color = tuple(c) + (1,)
    return m

class P:
    def __init__(s, name): s.name, s.bm, s.mats = name, bmesh.new(), []
    def mi(s, m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def tag(s, vs, m):
        k = s.mi(m)
        for f in {f for v in vs for f in v.link_faces}: f.material_index = k
    def box(s, m, x0, x1, y0, y1, z0, z1, rotz=0.0):
        r = bmesh.ops.create_cube(s.bm, size=1.0)
        M = Matrix.Rotation(rotz, 4, 'Z') @ Matrix.Translation(((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)) @ Matrix.Diagonal((x1 - x0, y1 - y0, z1 - z0, 1))
        bmesh.ops.transform(s.bm, matrix=M, verts=r["verts"]); s.tag(r["verts"], m)
    def boxm(s, m, size, M):
        r = bmesh.ops.create_cube(s.bm, size=1.0)
        bmesh.ops.transform(s.bm, matrix=M @ Matrix.Diagonal(tuple(size) + (1,)), verts=r["verts"]); s.tag(r["verts"], m)
    def cyl(s, m, r, z0, z1, n=20, r1=None):
        res = bmesh.ops.create_cone(s.bm, cap_ends=True, cap_tris=False, segments=n, radius1=r, radius2=r if r1 is None else r1, depth=z1 - z0)
        bmesh.ops.translate(s.bm, vec=Vector((0, 0, (z0 + z1) / 2)), verts=res["verts"]); s.tag(res["verts"], m)
    def build(s, coll, bevel=0.03):
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        me = bpy.data.meshes.new(s.name); s.bm.to_mesh(me); s.bm.free()
        for m in s.mats: me.materials.append(m)
        ob = bpy.data.objects.new(s.name, me); coll.objects.link(ob)
        if bevel:
            bv = ob.modifiers.new("Bevel", 'BEVEL'); bv.width = bevel; bv.segments = 1; bv.limit_method = 'ANGLE'; bv.angle_limit = math.radians(35)
        return ob

def mats():
    return {"stone": mat("AVW_Stone", (0.42, 0.40, 0.36)), "dark": mat("AVW_StoneDark", (0.26, 0.25, 0.22)),
            "slate": mat("AVW_Slate", (0.14, 0.15, 0.17)), "wood": mat("AVW_Wood", (0.25, 0.14, 0.07)),
            "iron": mat("AVW_Iron", (0.06, 0.06, 0.06), 0.4, 0.6)}

def coursing(p, M, x0, x1, face_y, z0, z1, out=-1, course=0.75, block=1.0):
    """Dark mortar lines on a flat face at y = face_y (out: which way the face looks): courses and staggered joints."""
    t = 0.025
    z = z0 + course
    row = 0
    while z < z1 - 0.05:
        p.box(M["dark"], x0, x1, face_y + out * t, face_y, z - 0.02, z + 0.02)
        z += course; row += 1
    row = 0; z = z0
    while z < z1 - 0.05:
        zt = min(z1, z + course)
        x = x0 + (block / 2 if row % 2 else 0) + block
        while x < x1 - 0.1:
            p.box(M["dark"], x - 0.02, x + 0.02, face_y + out * t, face_y, z, zt)
            x += block
        z = zt; row += 1

def wall(coll, M):
    p = P("AVW_Wall")
    L, T, H = 4.0, 1.8, 7.0
    # a battered plinth, the wall, a cap, merlons along the outer edge, a low parapet on the inner edge
    p.box(M["stone"], -L / 2, L / 2, -T / 2 - 0.35, T / 2 + 0.35, 0.0, 0.6)
    p.box(M["stone"], -L / 2, L / 2, -T / 2 - 0.18, T / 2 + 0.18, 0.6, 1.2)
    p.box(M["stone"], -L / 2, L / 2, -T / 2, T / 2, 1.2, H)
    p.box(M["dark"], -L / 2, L / 2, -T / 2 - 0.15, T / 2 + 0.15, H, H + 0.35)
    for x in (-1.0, 1.0):
        p.box(M["stone"], x - 0.52, x + 0.52, -T / 2 - 0.12, -T / 2 + 0.5, H + 0.35, H + 1.45)
        p.box(M["dark"], x - 0.55, x + 0.55, -T / 2 - 0.15, -T / 2 + 0.53, H + 1.45, H + 1.55)
    p.box(M["stone"], -L / 2, L / 2, T / 2 - 0.35, T / 2 + 0.12, H + 0.35, H + 0.85)
    # an arrow slit in each merlon
    for x in (-1.0, 1.0): p.box(M["iron"], x - 0.05, x + 0.05, -T / 2 - 0.14, -T / 2 - 0.1, H + 0.6, H + 1.2)
    coursing(p, M, -L / 2, L / 2, -T / 2, 1.2, H, out=-1)
    coursing(p, M, -L / 2, L / 2, T / 2, 1.2, H, out=1)
    return p.build(coll)

def tower(coll, M):
    p = P("AVW_Tower")
    R, H = 3.2, 11.0
    p.cyl(M["stone"], R + 0.45, 0.0, 1.0, 24, R + 0.25)        # a battered foot
    p.cyl(M["stone"], R, 1.0, H, 24)
    for z in (2.6, 4.6, 6.6, 8.6): p.cyl(M["dark"], R + 0.03, z - 0.03, z + 0.03, 24)   # course lines
    # arrow slits round the shaft
    for k in range(6):
        a = k * math.pi / 3 + 0.3
        for z in (4.0, 7.6):
            p.box(M["iron"], -0.06, 0.06, R - 0.05, R + 0.04, z, z + 0.9, rotz=a - math.pi / 2)
    # corbels and the overhanging ring, crenellations on it
    for k in range(16):
        a = 2 * math.pi * k / 16
        p.box(M["stone"], -0.22, 0.22, R - 0.1, R + 0.5, H - 0.7, H, rotz=a - math.pi / 2)
    p.cyl(M["dark"], R + 0.6, H, H + 0.4, 24)
    for k in range(10):
        a = 2 * math.pi * k / 10
        p.box(M["stone"], -0.48, 0.48, R + 0.05, R + 0.6, H + 0.4, H + 1.5, rotz=a - math.pi / 2)
    # the slate cone with a ring of eaves and an iron finial
    p.cyl(M["slate"], R + 0.8, H + 1.55, H + 1.8, 24)
    p.cyl(M["slate"], R + 0.6, H + 1.8, H + 1.8 + (R + 0.5) * 1.7, 24, 0.05)
    tip = H + 1.8 + (R + 0.5) * 1.7
    p.cyl(M["iron"], 0.06, tip - 0.2, tip + 1.0, 6)
    p.cyl(M["iron"], 0.16, tip + 0.5, tip + 0.62, 8)
    return p.build(coll)

def gate_arch(coll, M):
    p = P("AVW_GateArch")
    W, T, H = 7.2, 2.2, 7.0
    spring = 3.0       # where the arch starts curving
    under = 4.6        # the arch's crown (underside), as the game's box
    rx, rz = W / 2, under - spring
    # one solid mass over the gate: its outline runs up one side, across the top, down the other side and back along
    # the arch (an elliptical curve from the right springing to the left)
    out = [(-W / 2 - 0.1, spring - 0.3), (-W / 2 - 0.1, H), (W / 2 + 0.1, H), (W / 2 + 0.1, spring - 0.3)]
    curve = [(math.cos(a) * rx, spring + math.sin(a) * rz) for a in [k * math.pi / 16 for k in range(17)]]
    pts = out + curve
    k = p.mi(M["stone"])
    v0 = [p.bm.verts.new((x, -T / 2, z)) for x, z in pts]; v1 = [p.bm.verts.new((x, T / 2, z)) for x, z in pts]
    n = len(pts)
    for i2 in range(n):
        j2 = (i2 + 1) % n
        f = p.bm.faces.new((v0[i2], v0[j2], v1[j2], v1[i2])); f.material_index = k
    # front and back faces: triangulate as a fan from points on the top edge (the outline is star-shaped from there)
    for vs, flip in ((v0, True), (v1, False)):
        mid = p.bm.verts.new(((0.0), vs[0].co.y, H))
        seq = [vs[2], vs[3]] + vs[4:] + [vs[0], vs[1]]
        for a in range(len(seq) - 1):
            tri = (mid, seq[a], seq[a + 1]) if not flip else (mid, seq[a + 1], seq[a])
            f = p.bm.faces.new(tri); f.material_index = k
    # the arch stones: radial mortar lines on both faces, a keystone
    for a in [kk * math.pi / 9 for kk in range(1, 9)]:
        x0, z0 = math.cos(a) * rx, spring + math.sin(a) * rz
        x1, z1 = math.cos(a) * (rx + 0.75), spring + math.sin(a) * (rz + 0.75)
        L = math.hypot(x1 - x0, z1 - z0); ang = math.atan2(z1 - z0, x1 - x0)
        for y in (-T / 2 - 0.02, T / 2 + 0.02):
            p.boxm(M["dark"], (L, 0.04, 0.05), Matrix.Translation(((x0 + x1) / 2, y, (z0 + z1) / 2)) @ Matrix.Rotation(-ang, 4, 'Y'))
    p.box(M["dark"], -0.3, 0.3, -T / 2 - 0.08, T / 2 + 0.08, under - 0.05, under + 0.85)
    # the cap and the merlons on the outer face
    p.box(M["dark"], -W / 2 - 0.25, W / 2 + 0.25, -T / 2 - 0.2, T / 2 + 0.2, H, H + 0.35)
    for x in (-2.7, -0.9, 0.9, 2.7):
        p.box(M["stone"], x - 0.5, x + 0.5, -T / 2 - 0.15, -T / 2 + 0.5, H + 0.35, H + 1.45)
    # the portcullis, raised, its teeth showing under the arch
    for x in [(-2.8 + i2 * 0.5) for i2 in range(12)]:
        top = spring + math.sqrt(max(0.0, 1 - (x / rx) ** 2)) * rz
        p.box(M["iron"], x - 0.04, x + 0.04, -0.06, 0.06, top - 0.45, top + 0.05)
    coursing(p, M, -W / 2, W / 2, -T / 2, under + 0.9, H, out=-1)
    return p.build(coll, bevel=0.0)

def build_all():
    c = bpy.data.collections.get("TownWalls") or bpy.data.collections.new("TownWalls")
    if c.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(c)
    for o in list(c.objects): bpy.data.objects.remove(o, do_unlink=True)
    M = mats()
    w = wall(c, M); t = tower(c, M); g = gate_arch(c, M)
    w.location = (0, 0, 0); t.location = (9, 0, 0); g.location = (-9, 0, 0)
    return [w.name, t.name, g.name]

def export_all(folder):
    import os
    os.makedirs(folder, exist_ok=True)
    out = []
    for ob in bpy.data.collections["TownWalls"].objects:
        keep = ob.location.copy(); ob.location = (0, 0, 0)
        bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=os.path.join(folder, ob.name + ".fbx"), use_selection=True, object_types={'MESH'},
                                 apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                                 use_mesh_modifiers=True, mesh_smooth_type='FACE', add_leaf_bones=False)
        ob.location = keep; out.append(ob.name)
    return out
